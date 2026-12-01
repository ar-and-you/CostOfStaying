namespace CostOfStaying.Core.Services
{
    using System;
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

    internal interface IRetirableReplayStateQueue
    {
        bool IsAlive { get; }
    }

    internal sealed class ReplayStateQueueAdapter<TCommand> : ISessionReplayStateQueue, IRetirableReplayStateQueue
    {
        private readonly WeakReference<CommandAdmissionQueue<TCommand>> _queueReference;

        internal ReplayStateQueueAdapter(CommandAdmissionQueue<TCommand> queue)
        {
            _queueReference = new WeakReference<CommandAdmissionQueue<TCommand>>(queue);
        }

        public object QueueIdentity => _queueReference.TryGetTarget(out CommandAdmissionQueue<TCommand>? queue)
            ? queue
            : this;
        public bool IsAlive => _queueReference.TryGetTarget(out _);
        public bool HasPending(SessionId sessionId) =>
            _queueReference.TryGetTarget(out CommandAdmissionQueue<TCommand>? queue) && queue.HasPending(sessionId);
        public Result ResetReplayState(SessionId sessionId) =>
            _queueReference.TryGetTarget(out CommandAdmissionQueue<TCommand>? queue)
                ? queue.ResetSession(sessionId)
                : Result.Failure(CoreErrorCode.NotFound);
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

            PruneRetiredQueues();
            foreach (ISessionReplayStateQueue registered in _queues)
            {
                if (ReferenceEquals(registered.QueueIdentity, queue))
                    return true;
            }

            _queues.Add(new ReplayStateQueueAdapter<TCommand>(queue));
            return true;
        }

        private void PruneRetiredQueues()
        {
            for (int index = _queues.Count - 1; index >= 0; index--)
            {
                if (_queues[index] is IRetirableReplayStateQueue retirable && !retirable.IsAlive)
                    _queues.RemoveAt(index);
            }
        }

        internal Result RetireQueue<TCommand>(CommandAdmissionQueue<TCommand> queue)
        {
            if (queue is null)
                return Result.Failure(CoreErrorCode.InvalidArgument);

            if (!queue.TryRetireFrom(_sessions))
                return Result.Failure(CoreErrorCode.InvalidState);

            for (int index = _queues.Count - 1; index >= 0; index--)
            {
                if (ReferenceEquals(_queues[index].QueueIdentity, queue))
                    _queues.RemoveAt(index);
            }

            return Result.Success();
        }

        internal Result ResetSession(SessionId sessionId)
        {
            PruneRetiredQueues();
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
