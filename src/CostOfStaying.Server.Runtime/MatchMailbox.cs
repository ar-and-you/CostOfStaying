namespace CostOfStaying.Server.Runtime
{
    using System;
    using System.Threading;
    using System.Threading.Channels;
    using System.Threading.Tasks;

    /// <summary>The result of attempting to enqueue a message into a match mailbox.</summary>
    public enum MailboxPostResult : byte
    {
        Accepted = 0,
        Full = 1,
        Completed = 2
    }

    /// <summary>
    /// A bounded, single-consumer FIFO intended to serialize work for one match.
    /// It is a host primitive, not a transport, scheduler, or match registry.
    /// The host must ensure all mutable state for a match is accessed only by its consumer.
    /// </summary>
    public sealed class MatchMailbox<TMessage>
    {
        private readonly object _gate = new object();
        private readonly Channel<TMessage> _channel;
        private bool _completed;
        private int _consumerStarted;
        private readonly TaskCompletionSource<bool> _consumerStopped =
            new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        public MatchMailbox(int capacity)
        {
            if (capacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(capacity), "Mailbox capacity must be positive.");

            Capacity = capacity;
            _channel = Channel.CreateBounded<TMessage>(
                new BoundedChannelOptions(capacity)
                {
                    AllowSynchronousContinuations = false,
                    FullMode = BoundedChannelFullMode.Wait,
                    SingleReader = true,
                    SingleWriter = false
                });
        }

        public int Capacity { get; }

        /// <summary>Number of accepted messages waiting to be read (excludes the active handler).</summary>
        public int PendingCount => _channel.Reader.Count;

        /// <summary>Completes when the consumer has exited after finishing or abandoning its active handler.</summary>
        public Task ConsumerStopped => _consumerStopped.Task;

        /// <summary>Whether the mailbox's single consumer has been started.</summary>
        public bool IsConsumerStarted => Volatile.Read(ref _consumerStarted) != 0;

        /// <summary>
        /// Attempts to enqueue without waiting. Full mailboxes reject explicitly;
        /// callers must apply backpressure rather than accumulating unbounded work.
        /// </summary>
        public MailboxPostResult TryPost(TMessage message)
        {
            if (message is null)
                throw new ArgumentNullException(nameof(message));

            lock (_gate)
            {
                if (_completed)
                    return MailboxPostResult.Completed;

                return _channel.Writer.TryWrite(message)
                    ? MailboxPostResult.Accepted
                    : MailboxPostResult.Full;
            }
        }

        /// <summary>
        /// Completes the writer. Already accepted messages remain readable and are
        /// drained before the consumer completes. Returns false after the first call.
        /// </summary>
        public bool Complete()
        {
            lock (_gate)
            {
                if (_completed)
                    return false;

                _completed = true;
                return _channel.Writer.TryComplete();
            }
        }

        /// <summary>
        /// Runs the only consumer. The handler is awaited to completion before the
        /// next message is delivered. This guarantees sequential handling, not
        /// thread affinity; callers must not mutate match state outside this consumer.
        /// A mailbox cannot be restarted after its consumer exits or is cancelled.
        /// </summary>
        public Task RunAsync(
            Func<TMessage, CancellationToken, ValueTask> handler,
            CancellationToken cancellationToken = default)
        {
            if (handler is null)
                throw new ArgumentNullException(nameof(handler));

            if (Interlocked.CompareExchange(ref _consumerStarted, 1, 0) != 0)
                throw new InvalidOperationException("A match mailbox supports exactly one consumer.");

            return ConsumeAsync(handler, cancellationToken);
        }

        private async Task ConsumeAsync(
            Func<TMessage, CancellationToken, ValueTask> handler,
            CancellationToken cancellationToken)
        {
            try
            {
                await foreach (TMessage message in _channel.Reader
                    .ReadAllAsync(cancellationToken)
                    .ConfigureAwait(false))
                {
                    await handler(message, cancellationToken).ConfigureAwait(false);
                }
            }
            finally
            {
                // A cancelled or faulted consumer must not leave an apparently writable mailbox.
                Complete();
                while (_channel.Reader.TryRead(out _))
                {
                    // Release queued messages; this mailbox cannot be restarted.
                }
                _consumerStopped.TrySetResult(true);
            }
        }
    }
}
