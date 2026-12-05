namespace CostOfStaying.Server.Runtime.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using NUnit.Framework;

    /// <summary>
    /// Test-only in-memory implementation of the transport boundary.
    /// It deliberately models bounded outbound queues and deterministic lifecycle events;
    /// latency/loss/reordering simulation belongs to the separate #33 harness.
    /// </summary>
    internal sealed class FakeTransportAdapter : ITransportAdapter
    {
        private readonly Dictionary<ulong, Queue<byte[]>> _outbound =
            new Dictionary<ulong, Queue<byte[]>>();
        private readonly int _queueCapacity;
        private readonly int _maxFrameBytes;

        public FakeTransportAdapter(int queueCapacity, int maxFrameBytes)
        {
            if (queueCapacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(queueCapacity));
            if (maxFrameBytes <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxFrameBytes));

            _queueCapacity = queueCapacity;
            _maxFrameBytes = maxFrameBytes;
        }

        public bool IsRunning { get; private set; }

        public event EventHandler<TransportConnectionOpenedEventArgs>? ConnectionOpened;
        public event EventHandler<TransportFrameReceivedEventArgs>? FrameReceived;
        public event EventHandler<TransportConnectionClosedEventArgs>? ConnectionClosed;

        public ValueTask StartAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            IsRunning = true;
            return ValueTask.CompletedTask;
        }

        public ValueTask StopAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!IsRunning)
                return ValueTask.CompletedTask;

            IsRunning = false;
            var activeConnections = new List<ulong>(_outbound.Keys);
            foreach (ulong connectionId in activeConnections)
                CloseConnection(connectionId, TransportDisconnectReason.LocalClosed);

            return ValueTask.CompletedTask;
        }

        public TransportSendResult TrySend(ulong connectionId, ReadOnlyMemory<byte> frame)
        {
            if (!IsRunning)
                return TransportSendResult.AdapterStopped;
            if (connectionId == 0UL)
                return TransportSendResult.InvalidConnection;
            if (!_outbound.TryGetValue(connectionId, out Queue<byte[]>? queue))
                return TransportSendResult.ConnectionNotFound;
            if (frame.Length > _maxFrameBytes)
                return TransportSendResult.FrameTooLarge;
            if (queue.Count >= _queueCapacity)
                return TransportSendResult.Backpressure;

            queue.Enqueue(frame.ToArray());
            return TransportSendResult.Accepted;
        }

        public void OpenConnection(ulong connectionId)
        {
            if (!IsRunning)
                throw new InvalidOperationException("The adapter must be running before opening a connection.");
            if (connectionId == 0UL)
                throw new ArgumentOutOfRangeException(nameof(connectionId));
            if (_outbound.ContainsKey(connectionId))
                throw new InvalidOperationException("The connection is already open.");

            _outbound.Add(connectionId, new Queue<byte[]>());
            ConnectionOpened?.Invoke(this, new TransportConnectionOpenedEventArgs(connectionId));
        }

        public void ReceiveFrame(ulong connectionId, ReadOnlyMemory<byte> frame)
        {
            if (!IsRunning || !_outbound.ContainsKey(connectionId))
                throw new InvalidOperationException("The connection is not active.");

            FrameReceived?.Invoke(this, new TransportFrameReceivedEventArgs(connectionId, frame));
        }

        public bool CloseConnection(ulong connectionId, TransportDisconnectReason reason)
        {
            if (!_outbound.Remove(connectionId))
                return false;

            ConnectionClosed?.Invoke(this, new TransportConnectionClosedEventArgs(connectionId, reason));
            return true;
        }

        public bool TryTakeOutbound(ulong connectionId, out ReadOnlyMemory<byte> frame)
        {
            if (_outbound.TryGetValue(connectionId, out Queue<byte[]>? queue) && queue.Count > 0)
            {
                frame = queue.Dequeue();
                return true;
            }

            frame = ReadOnlyMemory<byte>.Empty;
            return false;
        }
    }

    [TestFixture]
    public sealed class FakeTransportAdapterTests
    {
        [Test]
        public async Task ReceiveFrame_RaisesEventWithCopiedBuffer()
        {
            var adapter = new FakeTransportAdapter(queueCapacity: 2, maxFrameBytes: 16);
            TransportFrameReceivedEventArgs? received = null;
            adapter.FrameReceived += (_, args) => received = args;

            await adapter.StartAsync();
            adapter.OpenConnection(7UL);
            byte[] source = { 1, 2, 3 };
            adapter.ReceiveFrame(7UL, source);
            source[0] = 99;

            Assert.That(received, Is.Not.Null);
            Assert.That(received!.ConnectionId, Is.EqualTo(7UL));
            Assert.That(received.Frame.ToArray(), Is.EqualTo(new byte[] { 1, 2, 3 }));
        }

        [Test]
        public async Task TrySend_EnforcesFrameSizeAndBoundedQueue()
        {
            var adapter = new FakeTransportAdapter(queueCapacity: 1, maxFrameBytes: 3);
            await adapter.StartAsync();
            adapter.OpenConnection(7UL);

            Assert.That(adapter.TrySend(7UL, new byte[] { 1, 2, 3 }), Is.EqualTo(TransportSendResult.Accepted));
            Assert.That(adapter.TrySend(7UL, new byte[] { 4 }), Is.EqualTo(TransportSendResult.Backpressure));
            Assert.That(adapter.TrySend(7UL, new byte[] { 1, 2, 3, 4 }), Is.EqualTo(TransportSendResult.FrameTooLarge));
            Assert.That(adapter.TrySend(0UL, new byte[] { 1 }), Is.EqualTo(TransportSendResult.InvalidConnection));
            Assert.That(adapter.TrySend(8UL, new byte[] { 1 }), Is.EqualTo(TransportSendResult.ConnectionNotFound));

            Assert.That(adapter.TryTakeOutbound(7UL, out ReadOnlyMemory<byte> sent), Is.True);
            Assert.That(sent.ToArray(), Is.EqualTo(new byte[] { 1, 2, 3 }));
            Assert.That(adapter.TryTakeOutbound(7UL, out _), Is.False);
        }

        [Test]
        public async Task StopAsync_ClosesEveryActiveConnectionBeforeReturning()
        {
            var adapter = new FakeTransportAdapter(queueCapacity: 2, maxFrameBytes: 16);
            var closed = new List<ulong>();
            adapter.ConnectionClosed += (_, args) => closed.Add(args.ConnectionId);

            await adapter.StartAsync();
            adapter.OpenConnection(7UL);
            adapter.OpenConnection(8UL);
            await adapter.StopAsync();

            Assert.That(adapter.IsRunning, Is.False);
            Assert.That(closed, Is.EquivalentTo(new[] { 7UL, 8UL }));
            Assert.That(adapter.TrySend(7UL, new byte[] { 1 }), Is.EqualTo(TransportSendResult.AdapterStopped));
            Assert.That(adapter.TrySend(8UL, new byte[] { 1 }), Is.EqualTo(TransportSendResult.AdapterStopped));
        }

        [Test]
        public async Task CloseConnection_RaisesExactlyOneCloseEvent()
        {
            var adapter = new FakeTransportAdapter(queueCapacity: 1, maxFrameBytes: 8);
            int closeCount = 0;
            adapter.ConnectionClosed += (_, _) => closeCount++;

            await adapter.StartAsync();
            adapter.OpenConnection(7UL);

            Assert.That(adapter.CloseConnection(7UL, TransportDisconnectReason.RemoteClosed), Is.True);
            Assert.That(adapter.CloseConnection(7UL, TransportDisconnectReason.RemoteClosed), Is.False);
            Assert.That(closeCount, Is.EqualTo(1));
        }
    }
}
