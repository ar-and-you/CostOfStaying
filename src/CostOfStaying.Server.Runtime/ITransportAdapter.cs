namespace CostOfStaying.Server.Runtime
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Transport boundary only. Implementations own sockets/protocol framing but must not
    /// authenticate actors, mutate Core/Domain state, or invoke gameplay handlers.
    /// </summary>
    public interface ITransportAdapter
    {
        bool IsRunning { get; }

        /// <summary>
        /// Raised once a server-side connection identity has been allocated. The adapter
        /// must use the host's process-wide MonotonicConnectionIdSource and never accept a
        /// client-supplied numeric ID. The host wraps this value in Core's TransportConnectionId when creating a session binding.
        /// </summary>
        event EventHandler<TransportConnectionOpenedEventArgs>? ConnectionOpened;

        /// <summary>
        /// Raised for an inbound frame after transport-level framing limits have been
        /// enforced. Callbacks may run on I/O threads; subscribers must copy/route the
        /// immutable frame to a host-owned queue and must not call Core or Domain here.
        /// </summary>
        event EventHandler<TransportFrameReceivedEventArgs>? FrameReceived;

        /// <summary>
        /// Raised after the adapter has stopped delivering frames for this connection.
        /// Host cleanup and Core detach must be serialized through the owning match/session
        /// coordinator; this event is not permission to mutate Core on the callback thread.
        /// </summary>
        event EventHandler<TransportConnectionClosedEventArgs>? ConnectionClosed;

        ValueTask StartAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Stops accepting connections, closes active connections, and raises the
        /// corresponding ConnectionClosed events before completing.
        /// </summary>
        ValueTask StopAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Attempts to enqueue a frame into a bounded outbound queue. Accepted means
        /// queued, not delivered. Implementations must not wait indefinitely or grow
        /// memory without bound; callers must handle every non-Accepted result.
        /// </summary>
        TransportSendResult TrySend(ulong connectionId, ReadOnlyMemory<byte> frame);
    }

    public enum TransportSendResult : byte
    {
        Accepted = 0,
        AdapterStopped = 1,
        InvalidConnection = 2,
        ConnectionNotFound = 3,
        FrameTooLarge = 4,
        Backpressure = 5
    }

    public sealed class TransportConnectionOpenedEventArgs : EventArgs
    {
        public TransportConnectionOpenedEventArgs(ulong connectionId)
        {
            if (connectionId == 0UL)
                throw new ArgumentException("Connection identity must be non-zero.", nameof(connectionId));

            ConnectionId = connectionId;
        }

        public ulong ConnectionId { get; }
    }

    public enum TransportDisconnectReason : byte
    {
        RemoteClosed = 0,
        LocalClosed = 1,
        Timeout = 2,
        ProtocolError = 3,
        ResourceLimit = 4,
        TransportFailure = 5
    }

    public sealed class TransportConnectionClosedEventArgs : EventArgs
    {
        public TransportConnectionClosedEventArgs(
            ulong connectionId,
            TransportDisconnectReason reason)
        {
            if (connectionId == 0UL)
                throw new ArgumentException("Connection identity must be non-zero.", nameof(connectionId));
            if (!Enum.IsDefined(typeof(TransportDisconnectReason), reason))
                throw new ArgumentOutOfRangeException(nameof(reason));

            ConnectionId = connectionId;
            Reason = reason;
        }

        public ulong ConnectionId { get; }

        public TransportDisconnectReason Reason { get; }
    }

    public sealed class TransportFrameReceivedEventArgs : EventArgs
    {
        private readonly byte[] _frame;

        public TransportFrameReceivedEventArgs(ulong connectionId, ReadOnlyMemory<byte> frame)
        {
            if (connectionId == 0UL)
                throw new ArgumentException("Connection identity must be non-zero.", nameof(connectionId));

            ConnectionId = connectionId;
            _frame = frame.ToArray();
        }

        public ulong ConnectionId { get; }

        /// <summary>
        /// Read-only view over an adapter-owned copy. Subscribers must treat it as
        /// immutable and copy it again if retaining it beyond the callback.
        /// </summary>
        public ReadOnlyMemory<byte> Frame => _frame;
    }
}
