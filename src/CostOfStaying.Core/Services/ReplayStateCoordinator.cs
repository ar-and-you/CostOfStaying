namespace CostOfStaying.Core.Services
{
    using System.Runtime.CompilerServices;
    using CostOfStaying;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;

    internal interface ISessionReplayStateQueue
    {
        object QueueIdentity { get; }
        bool HasPending(SessionId sessionId);
        Result ResetReplayState(SessionId sessionId);
    }

    internal sealed class ReplayStateQueueAdapter<TCommand> : ISessionReplayStateQueue
    {
        private readonly CommandAdmissionQueue<TCommand> _queue;

        internal ReplayStateQueueAdapter(CommandAdmissionQueue<TCommand> queue)
        {
            _queue = queue;
        }

        public object QueueIdentity => _queue;
        public bool HasPending(SessionId sessionId) => _queue.HasPending(sessionId);
        public Result ResetReplayState(SessionId sessionId) => _queue.ResetSession(sessionId);
    }

    /// <summary>
    /// Coordinates replay cleanup across every command queue registered against the exact
    /// same SessionRegistry object. Core mutation is single-writer/server-serialized:
    /// no admission or dequeue may interleave between preflight and reset.
    /// </summary>
    internal sealed class ReplayStateCoordinator
    {
        private static readonly ConditionalWeakTable<ISessionRegistry, ReplayStateCoordinator> Coordinators =
            new ConditionalWeakTable<ISessionRegistry, ReplayStateCoordinator>();

        private readonly ISessionRegistry _sessions;
        private readonly System.Collections.Generic.List<ISessionReplayStateQueue> _queues =
            new System.Collections.Generic.List<ISessionReplayStateQueue>();

        private ReplayStateCoordinator(ISessionRegistry sessions)
        {
            _sessions = sessions;
        }

        internal static ReplayStateCoordinator GetFor(ISessionRegistry sessions)
        {
            if (sessions is null)
                throw new System.ArgumentNullException(nameof(sessions));

            return Coordinators.GetValue(sessions, key => new ReplayStateCoordinator(key));
        }

        internal bool RegisterQueue<TCommand>(CommandAdmissionQueue<TCommand> queue)
        {
            if (queue is null || !queue.TryBindTo(_sessions))
                return false;

            foreach (ISessionReplayStateQueue registered in _queues)
            {
                if (ReferenceEquals(registered.QueueIdentity, queue))
                    return true;
            }

            _queues.Add(new ReplayStateQueueAdapter<TCommand>(queue));
            return true;
        }

        internal Result ResetSession(SessionId sessionId)
        {
            if (!sessionId.IsValid)
                return Result.Failure(CoreErrorCode.InvalidArgument);

            // Preflight every queue before mutating any replay tracker. This prevents
            // partial cleanup when a different command type still has queued work.
            foreach (ISessionReplayStateQueue queue in _queues)
            {
                if (queue.HasPending(sessionId))
                    return Result.Failure(CoreErrorCode.InvalidState);
            }

            // NotFound means this queue never tracked the session and is not an error.
            // Under the documented single-writer contract, these resets cannot race
            // with admission/dequeue between the preflight and this loop.
            foreach (ISessionReplayStateQueue queue in _queues)
            {
                Result reset = queue.ResetReplayState(sessionId);
                if (reset.IsFailure && reset.ErrorCode != CoreErrorCode.NotFound)
                    return reset;
            }

            return Result.Success();
        }
    }
}
