namespace CostOfStaying.Core.Services
{
    using System;
    using System.Threading;
    using CostOfStaying;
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

        /// <summary>Runs a host-owned operation such as Match.Tick under the match writer guard.</summary>
        public Result TryExecute(Action operation)
        {
            if (operation is null)
                throw new ArgumentNullException(nameof(operation));

            if (Interlocked.CompareExchange(ref _isExecuting, 1, 0) != 0)
                return Result.Failure(CoreErrorCode.Conflict);

            try
            {
                operation();
                return Result.Success();
            }
            catch (Exception)
            {
                return Result.Failure(CoreErrorCode.Unavailable);
            }
            finally
            {
                Volatile.Write(ref _isExecuting, 0);
            }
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
            if (handler is null)
                throw new ArgumentNullException(nameof(handler));

            return TryExecute(() => handler(command));
        }
    }
}
