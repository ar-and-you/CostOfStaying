namespace CostOfStaying.Server.Runtime
{
    using System;
    using System.Runtime.ExceptionServices;
    using System.Threading;
    using System.Threading.Channels;
    using System.Threading.Tasks;

    /// <summary>The result of attempting to enqueue a message into a match mailbox.</summary>
    public enum MailboxPostResult : byte
    {
        Accepted = 0,
        Full = 1,
        Completed = 2,
        ResourceLimit = 3
    }

    /// <summary>
    /// A bounded, single-consumer FIFO intended to serialize work for one match.
    /// It is a host primitive, not a transport, scheduler, or match registry.
    /// The host must ensure all mutable state for a match is accessed only by its consumer.
    /// </summary>
    public sealed class MatchMailbox<TMessage>
    {
        private readonly object _gate = new object();
        private readonly Channel<QueuedMessage> _channel;
        private readonly ServerResourceBudget? _resourceBudget;
        private bool _completed;
        private int _consumerStarted;
        private readonly TaskCompletionSource<bool> _consumerStopped =
            new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        public MatchMailbox(int capacity, ServerResourceBudget? resourceBudget = null)
        {
            if (capacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(capacity), "Mailbox capacity must be positive.");

            Capacity = capacity;
            _resourceBudget = resourceBudget;
            _channel = Channel.CreateBounded<QueuedMessage>(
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
        /// Attempts to enqueue without waiting. Full mailboxes and exhausted process-wide
        /// pending-command budgets reject explicitly; callers must apply backpressure.
        /// </summary>
        public MailboxPostResult TryPost(TMessage message)
        {
            if (message is null)
                throw new ArgumentNullException(nameof(message));

            lock (_gate)
            {
                if (_completed)
                    return MailboxPostResult.Completed;

                ServerResourceBudget.ResourceLease? lease = null;
                if (_resourceBudget is not null &&
                    !_resourceBudget.TryAcquirePendingCommand(out lease))
                {
                    return MailboxPostResult.ResourceLimit;
                }

                if (_channel.Writer.TryWrite(new QueuedMessage(message, lease)))
                    return MailboxPostResult.Accepted;

                lease?.Dispose();
                return MailboxPostResult.Full;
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
            return RunAsync(handler, onAbandoned: null, cancellationToken);
        }

        /// <summary>
        /// Runs the only consumer and notifies the host for every accepted message
        /// abandoned after cancellation or an unhandled handler fault. The callback
        /// must be non-blocking and must not throw; callback failures are isolated so
        /// all remaining resource leases are still released.
        /// </summary>
        public Task RunAsync(
            Func<TMessage, CancellationToken, ValueTask> handler,
            Action<TMessage, Exception>? onAbandoned,
            CancellationToken cancellationToken = default)
        {
            if (handler is null)
                throw new ArgumentNullException(nameof(handler));

            if (Interlocked.CompareExchange(ref _consumerStarted, 1, 0) != 0)
                throw new InvalidOperationException("A match mailbox supports exactly one consumer.");

            return ConsumeAsync(handler, onAbandoned, cancellationToken);
        }

        private async Task ConsumeAsync(
            Func<TMessage, CancellationToken, ValueTask> handler,
            Action<TMessage, Exception>? onAbandoned,
            CancellationToken cancellationToken)
        {
            Exception? terminalError = null;
            try
            {
                await foreach (QueuedMessage queued in _channel.Reader
                    .ReadAllAsync(cancellationToken)
                    .ConfigureAwait(false))
                {
                    // Once dequeued, this message no longer consumes pending-queue capacity.
                    queued.Lease?.Dispose();
                    await handler(queued.Message, cancellationToken).ConfigureAwait(false);
                }
            }
            catch (Exception exception)
            {
                terminalError = exception;
            }
            finally
            {
                // A cancelled or faulted consumer must not leave an apparently writable mailbox.
                Complete();
                Exception abandonmentReason = terminalError ??
                    new OperationCanceledException("The mailbox consumer stopped before processing the accepted message.");
                while (_channel.Reader.TryRead(out QueuedMessage? queued))
                {
                    queued?.Lease?.Dispose();
                    if (queued is not null && onAbandoned is not null)
                    {
                        try
                        {
                            onAbandoned(queued.Message, abandonmentReason);
                        }
                        catch (Exception)
                        {
                            // Continue draining so one faulty notification cannot leak later leases.
                            System.Diagnostics.Trace.TraceError(
                                "A match mailbox abandonment callback failed while draining pending work.");
                        }
                    }
                }
                _consumerStopped.TrySetResult(true);
            }

            if (terminalError is not null)
                ExceptionDispatchInfo.Capture(terminalError).Throw();
        }

        private sealed class QueuedMessage
        {
            public QueuedMessage(TMessage message, ServerResourceBudget.ResourceLease? lease)
            {
                Message = message;
                Lease = lease;
            }

            public TMessage Message { get; }

            public ServerResourceBudget.ResourceLease? Lease { get; }
        }
    }
}
