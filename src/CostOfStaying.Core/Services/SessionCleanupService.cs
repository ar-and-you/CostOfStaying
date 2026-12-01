namespace CostOfStaying.Core.Services
{
    using System;
    using CostOfStaying;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Removes a closed session only after its queued commands have drained and its
    /// sequence/replay state has been released. The caller must invoke this after any
    /// dequeued command for the session has finished processing. Single-writer/server-serialized.
    /// </summary>
    public sealed class SessionCleanupService<TCommand> : ISessionCleanupService<TCommand>
    {
        private readonly SessionRegistry _sessions;
        private readonly ReplayStateCoordinator _replayState;

        internal SessionCleanupService(SessionRegistry sessions, CommandAdmissionQueue<TCommand> queue)
            : this(sessions, ReplayStateCoordinator.GetFor(sessions), queue)
        {
        }

        private SessionCleanupService(SessionRegistry sessions, ReplayStateCoordinator replayState)
        {
            _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
            _replayState = replayState ?? throw new ArgumentNullException(nameof(replayState));
        }

        internal static SessionCleanupService<TCommand> CreateCoordinated(
            SessionRegistry sessions,
            ReplayStateCoordinator replayState)
        {
            return new SessionCleanupService<TCommand>(sessions, replayState);
        }

        private SessionCleanupService(
            SessionRegistry sessions,
            ReplayStateCoordinator replayState,
            CommandAdmissionQueue<TCommand> queue)
            : this(sessions, replayState)
        {
            if (!replayState.RegisterQueue(queue ?? throw new ArgumentNullException(nameof(queue))))
                throw new ArgumentException("Queue is already bound to another SessionRegistry.", nameof(queue));
        }

        public Result TryRemoveClosedSession(SessionId sessionId)
        {
            if (!sessionId.IsValid)
                return Result.Failure(CoreErrorCode.InvalidArgument);

            Result<ISessionLifecycle> lookup = _sessions.Get(sessionId);
            if (lookup.IsFailure)
                return Result.Failure(lookup.ErrorCode);

            if (lookup.Value.State != SessionState.Closed)
                return Result.Failure(CoreErrorCode.InvalidState);

            Result reset = _replayState.ResetSession(sessionId);
            if (reset.IsFailure && reset.ErrorCode != CoreErrorCode.NotFound)
                return reset;

            return _sessions.RemoveClosedSession(sessionId);
        }
    }
}
