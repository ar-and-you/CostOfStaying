namespace CostOfStaying.Core.Domain
{
    using System;
    using System.Collections.Generic;
    using CostOfStaying;
    using CostOfStaying.Core.Contracts;

    /// <summary>
    /// Bounded FIFO for trusted server-side command envelopes.
    /// Match-created queues are bound to exactly one MatchId.
    /// Single-writer/server-serialized; gameplay validation occurs after dequeue.
    /// </summary>
    public sealed class CommandAdmissionQueue<TCommand>
    {
        private ISessionRegistry? _ownerSessions;
        private bool _isRetired;
        private readonly Queue<CommandEnvelope<TCommand>> _pending;
        private readonly CommandSequenceTracker _sequenceTracker;

        internal CommandAdmissionQueue(
            ulong maximumSequenceJump,
            int maximumTrackedSessions,
            int capacity)
            : this(null, maximumSequenceJump, maximumTrackedSessions, capacity)
        {
        }

        internal CommandAdmissionQueue(
            MatchId matchId,
            ulong maximumSequenceJump,
            int maximumTrackedSessions,
            int capacity)
            : this((MatchId?)matchId, maximumSequenceJump, maximumTrackedSessions, capacity)
        {
        }

        private CommandAdmissionQueue(
            MatchId? matchId,
            ulong maximumSequenceJump,
            int maximumTrackedSessions,
            int capacity)
        {
            if (matchId.HasValue && !matchId.Value.IsValid)
                throw new System.ArgumentException("Match identity must be non-zero.", nameof(matchId));
            if (capacity <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(capacity), "Queue capacity must be positive.");

            MatchId = matchId.GetValueOrDefault();
            _sequenceTracker = new CommandSequenceTracker(maximumSequenceJump, maximumTrackedSessions);
            _pending = new Queue<CommandEnvelope<TCommand>>(capacity);
            Capacity = capacity;
        }

        /// <summary>
        /// Match scope assigned by CoreComposition. Default means an unbound queue
        /// created only for isolated low-level tests; it cannot enter a composition pipeline.
        /// </summary>
        public MatchId MatchId { get; }

        public int Capacity { get; }
        public int PendingCount => _pending.Count;

        /// <summary>
        /// Enqueues only a valid envelope with a newly admitted sequence.
        /// A full queue rejects before consuming the sequence so the sender may retry after backpressure clears.
        /// Once admitted, the sequence is consumed even if later gameplay validation rejects the command.
        /// </summary>
        internal Result TryEnqueue(CommandEnvelope<TCommand> envelope)
        {
            if (!envelope.IsValid)
                return Result.Failure(CoreErrorCode.InvalidArgument);

            if (_isRetired)
                return Result.Failure(CoreErrorCode.InvalidState);

            if (_pending.Count >= Capacity)
                return Result.Failure(CoreErrorCode.CapacityExceeded);

            Result sequenceResult = _sequenceTracker.TryAccept(envelope.SessionId, envelope.SequenceId);
            if (sequenceResult.IsFailure)
                return sequenceResult;

            _pending.Enqueue(envelope);
            return Result.Success();
        }

        internal bool TryBindTo(ISessionRegistry sessions)
        {
            if (sessions is null || _isRetired)
                return false;

            if (_ownerSessions is null)
            {
                _ownerSessions = sessions;
                return true;
            }

            return ReferenceEquals(_ownerSessions, sessions);
        }

        internal bool TryRetireFrom(ISessionRegistry sessions)
        {
            if (_isRetired || !ReferenceEquals(_ownerSessions, sessions) || _pending.Count != 0)
                return false;

            _isRetired = true;
            _ownerSessions = null;
            return true;
        }

        internal bool HasPending(SessionId sessionId)
        {
            foreach (CommandEnvelope<TCommand> pending in _pending)
            {
                if (pending.SessionId == sessionId)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Releases replay state after a session is permanently removed.
        /// Reset is refused while commands from that session remain queued.
        /// </summary>
        internal Result ResetSession(SessionId sessionId)
        {
            if (!sessionId.IsValid)
                return Result.Failure(CoreErrorCode.InvalidArgument);

            if (HasPending(sessionId))
                return Result.Failure(CoreErrorCode.InvalidState);

            return _sequenceTracker.Reset(sessionId)
                ? Result.Success()
                : Result.Failure(CoreErrorCode.NotFound);
        }

        /// <summary>Removes the oldest pending command. Returns false and default when the queue is empty.</summary>
        internal bool TryDequeue(out CommandEnvelope<TCommand> envelope)
        {
            if (_pending.Count == 0)
            {
                envelope = default;
                return false;
            }

            envelope = _pending.Dequeue();
            return true;
        }
    }
}