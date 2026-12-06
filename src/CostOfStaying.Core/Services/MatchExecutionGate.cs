namespace CostOfStaying.Core.Services
{
    using System;
    using System.Threading;
    using CostOfStaying;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Match-scoped single-writer guard for synchronous aggregate operations.
    /// Route both Tick and authenticated command handlers through the same instance.
    /// Concurrent or reentrant entry is rejected instead of running against the aggregate.
    ///
    /// This guard is not a transaction: it cannot roll back mutations if an operation
    /// throws after changing state. Handlers must validate before mutation and keep their
    /// mutation section exception-safe. It also does not provide a queue or retry policy.
    /// </summary>
    public sealed class MatchExecutionGate
    {
        private int _isExecuting;

        internal MatchExecutionGate(MatchId matchId)
        {
            if (!matchId.IsValid)
                throw new ArgumentException("Match identity must be non-zero.", nameof(matchId));

            MatchId = matchId;
        }

        public MatchId MatchId { get; }

        /// <summary>
        /// Raised after the writer guard has been released when a protected operation throws.
        /// Subscribers should forward the exception to trusted diagnostics. Subscriber failures
        /// are isolated from gate execution and cannot hold the match writer guard.
        /// </summary>
        public event Action<Exception>? ExecutionFaulted;

        /// <summary>Runs a host-owned operation such as Match.Tick under the match writer guard.</summary>
        public Result TryExecute(Action operation)
        {
            ThrowIfNull(operation, nameof(operation));

            if (Interlocked.CompareExchange(ref _isExecuting, 1, 0) != 0)
                return Result.Failure(CoreErrorCode.Conflict);

            Exception? executionException = null;
            try
            {
                operation();
            }
            catch (Exception exception)
            {
                executionException = exception;
            }
            finally
            {
                Volatile.Write(ref _isExecuting, 0);
            }

            if (executionException is not null)
            {
                NotifyExecutionFault(executionException);
                return Result.Failure(CoreErrorCode.Unavailable);
            }

            return Result.Success();
        }

        /// <summary>
        /// Hands an already-authenticated command to the application handler while holding
        /// the same writer guard used for Tick. The command's actor/session binding is preserved.
        /// </summary>
        public Result TryExecute<TCommand>(
            AuthenticatedCommand<TCommand> command,
            Action<AuthenticatedCommand<TCommand>> handler)
        {
            if (!command.ActorId.IsValid || !command.Envelope.IsValid)
                return Result.Failure(CoreErrorCode.InvalidArgument);
            ThrowIfNull(handler, nameof(handler));

            return TryExecute(() => handler(command));
        }

        /// <summary>
        /// Dequeues and revalidates the next match member command inside the writer guard,
        /// then hands it to the handler before releasing the guard. This serializes dequeue,
        /// handler execution and Tick when the host shares this gate instance.
        /// </summary>
        public Result TryTakeNextAndExecute<TCommand>(
            IMatchCommandAdmissionService<TCommand> admission,
            Func<AuthenticatedCommand<TCommand>, Result> handler)
        {
            ThrowIfNull(admission, nameof(admission));

            return TryTakeNextAndExecute(admission.MatchId, admission.TryTakeNext, handler);
        }

        /// <summary>
        /// Dequeues and revalidates the next authorized gameplay command inside the writer
        /// guard, then hands it to the handler before releasing the guard.
        /// </summary>
        public Result TryTakeNextAndExecute<TCommand>(
            IMatchCommandAuthorizationService<TCommand> authorization,
            Func<AuthenticatedCommand<TCommand>, Result> handler)
        {
            ThrowIfNull(authorization, nameof(authorization));

            return TryTakeNextAndExecute(authorization.MatchId, authorization.TryTakeNext, handler);
        }

        private Result TryTakeNextAndExecute<TCommand>(
            MatchId sourceMatchId,
            Func<Result<AuthenticatedCommand<TCommand>>> takeNext,
            Func<AuthenticatedCommand<TCommand>, Result> handler)
        {
            if (sourceMatchId != MatchId)
                return Result.Failure(CoreErrorCode.InvalidArgument);
            ThrowIfNull(handler, nameof(handler));

            Result handlerResult = Result.Failure(CoreErrorCode.Unavailable);
            Result execution = TryExecute(() =>
            {
                Result<AuthenticatedCommand<TCommand>> next = takeNext();
                if (next.IsFailure)
                {
                    handlerResult = Result.Failure(next.ErrorCode);
                    return;
                }

                handlerResult = handler(next.Value);
            });

            return execution.IsFailure ? execution : handlerResult;
        }

        private void NotifyExecutionFault(Exception exception)
        {
            Action<Exception>? handlers = ExecutionFaulted;
            if (handlers is null)
                return;

            foreach (Delegate subscriber in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<Exception>)subscriber)(exception);
                }
                catch (Exception)
                {
                    // A diagnostics subscriber must never change gameplay execution semantics.
                }
            }
        }

        private static void ThrowIfNull(object? value, string parameterName)
        {
#pragma warning disable CA1510 // ThrowIfNull is unavailable on the netstandard2.1 target.
            if (value is null)
                throw new ArgumentNullException(parameterName);
#pragma warning restore CA1510
        }
    }
}
