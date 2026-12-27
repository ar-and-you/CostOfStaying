namespace CostOfStaying.Core.Domain
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using CostOfStaying;
    using CostOfStaying.Core.Contracts;

    /// <summary>
    /// Match-scoped bounded technical membership stored only by ActorId.
    /// No vitality, lifecycle, or gameplay state is retained by this registry.
    /// Direct mutation is disabled while an exclusive Host owner capability is held.
    /// </summary>
    public sealed class MatchPlayerRegistry : IMatchPlayerRegistry, IMatchMembershipOwnerProvider
    {
        private readonly object _sync = new object();
        private readonly HashSet<ActorId> _memberIds = new HashSet<ActorId>();
        private readonly List<ActorId> _orderedIds = new List<ActorId>();
        private readonly object? _compositionScopeToken;
        private object? _ownerToken;

        internal MatchPlayerRegistry(MatchId matchId, int capacity)
            : this(matchId, capacity, null)
        {
        }

        internal MatchPlayerRegistry(MatchId matchId, int capacity, object? compositionScopeToken)
        {
            if (!matchId.IsValid)
                throw new ArgumentException("Match identity must be non-zero.", nameof(matchId));
            if (capacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(capacity), "Player capacity must be positive.");

            MatchId = matchId;
            Capacity = capacity;
            _compositionScopeToken = compositionScopeToken;
        }

        public MatchId MatchId { get; }
        public int Capacity { get; }

        /// <summary>
        /// Returns whether the supplied session registry was created by the same
        /// CoreComposition instance as this membership registry.
        /// The opaque composition token is never exposed to callers.
        /// </summary>
        public bool SharesCompositionScope(SessionRegistry sessions)
        {
            return sessions is not null &&
                sessions.IsFromComposition(_compositionScopeToken);
        }

        public int Count
        {
            get
            {
                lock (_sync)
                    return _memberIds.Count;
            }
        }

        /// <summary>
        /// Registers membership only before a Host acquires exclusive ownership.
        /// After ownership is acquired, callers must use the returned owner capability.
        /// </summary>
        public Result Register(ActorId actorId)
        {
            lock (_sync)
            {
                if (_ownerToken is not null)
                    return Result.Failure(CoreErrorCode.Unauthorized);

                return RegisterCore(actorId);
            }
        }

        public bool Contains(ActorId actorId)
        {
            lock (_sync)
                return actorId.IsValid && _memberIds.Contains(actorId);
        }

        /// <summary>
        /// Removes membership only before a Host acquires exclusive ownership.
        /// After ownership is acquired, callers must use the returned owner capability.
        /// </summary>
        public Result Remove(ActorId actorId)
        {
            lock (_sync)
            {
                if (_ownerToken is not null)
                    return Result.Failure(CoreErrorCode.Unauthorized);

                return RemoveCore(actorId);
            }
        }

        public IReadOnlyList<ActorId> GetPlayerIdsSnapshot()
        {
            lock (_sync)
                return Array.AsReadOnly(_orderedIds.ToArray());
        }

        /// <summary>
        /// Acquires exclusive mutation capability only for an empty, currently unowned
        /// registry. The operation is atomic with direct Register/Remove calls.
        /// </summary>
        public bool TryAcquireOwner(out IMatchMembershipOwner? owner)
        {
            lock (_sync)
            {
                if (_ownerToken is not null || _memberIds.Count != 0)
                {
                    owner = null;
                    return false;
                }

                var token = new object();
                var acquiredOwner = new MatchMembershipOwner(this, token);
                _ownerToken = token;
                owner = acquiredOwner;
                return true;
            }
        }

        private Result RegisterOwned(object ownerToken, ActorId actorId)
        {
            lock (_sync)
            {
                if (!ReferenceEquals(_ownerToken, ownerToken))
                    return Result.Failure(CoreErrorCode.Unauthorized);

                return RegisterCore(actorId);
            }
        }

        private Result RemoveOwned(object ownerToken, ActorId actorId)
        {
            lock (_sync)
            {
                if (!ReferenceEquals(_ownerToken, ownerToken))
                    return Result.Failure(CoreErrorCode.Unauthorized);

                return RemoveCore(actorId);
            }
        }

        private void ReleaseOwner(object ownerToken)
        {
            lock (_sync)
            {
                if (ReferenceEquals(_ownerToken, ownerToken))
                    _ownerToken = null;
            }
        }

        private Result RegisterCore(ActorId actorId)
        {
            if (!actorId.IsValid)
                return Result.Failure(CoreErrorCode.InvalidArgument);
            if (_memberIds.Contains(actorId))
                return Result.Failure(CoreErrorCode.Conflict);
            if (_memberIds.Count >= Capacity)
                return Result.Failure(CoreErrorCode.CapacityExceeded);

            _memberIds.Add(actorId);
            _orderedIds.Add(actorId);
            return Result.Success();
        }

        private Result RemoveCore(ActorId actorId)
        {
            if (!actorId.IsValid)
                return Result.Failure(CoreErrorCode.InvalidArgument);
            if (!_memberIds.Remove(actorId))
                return Result.Failure(CoreErrorCode.NotFound);

            _orderedIds.Remove(actorId);
            return Result.Success();
        }

        private sealed class MatchMembershipOwner : IMatchMembershipOwner
        {
            private readonly MatchPlayerRegistry _registry;
            private readonly object _ownerToken;
            private int _disposed;

            public MatchMembershipOwner(MatchPlayerRegistry registry, object ownerToken)
            {
                _registry = registry;
                _ownerToken = ownerToken;
            }

            public Result Register(ActorId actorId)
            {
                return Volatile.Read(ref _disposed) == 0
                    ? _registry.RegisterOwned(_ownerToken, actorId)
                    : Result.Failure(CoreErrorCode.Unauthorized);
            }

            public Result Remove(ActorId actorId)
            {
                return Volatile.Read(ref _disposed) == 0
                    ? _registry.RemoveOwned(_ownerToken, actorId)
                    : Result.Failure(CoreErrorCode.Unauthorized);
            }

            public void Dispose()
            {
                if (Interlocked.Exchange(ref _disposed, 1) == 0)
                    _registry.ReleaseOwner(_ownerToken);
            }
        }
    }
}
