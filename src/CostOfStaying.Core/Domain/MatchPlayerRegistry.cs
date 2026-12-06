namespace CostOfStaying.Core.Domain
{
    using System;
    using System.Collections.Generic;
    using CostOfStaying;
    using CostOfStaying.Core.Contracts;

    /// <summary>
    /// Match-scoped, bounded technical membership registry. Membership is keyed only by
    /// ActorId and registration order is deterministic. Legacy account storage is isolated
    /// as a temporary migration bridge and is never consulted by membership admission.
    /// Single-writer/server-serialized.
    /// </summary>
    public sealed class MatchPlayerRegistry : IMatchPlayerRegistry
    {
        private readonly HashSet<ActorId> _members = new HashSet<ActorId>();
        private readonly Dictionary<ActorId, IVitalityAccount> _legacyAccounts =
            new Dictionary<ActorId, IVitalityAccount>();
        private readonly List<ActorId> _orderedIds = new List<ActorId>();

        internal MatchPlayerRegistry(MatchId matchId, int capacity)
        {
            if (!matchId.IsValid)
                throw new ArgumentException("Match identity must be non-zero.", nameof(matchId));
            if (capacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(capacity), "Player capacity must be positive.");

            MatchId = matchId;
            Capacity = capacity;
        }

        public MatchId MatchId { get; }
        public int Capacity { get; }
        public int Count => _members.Count;

        public Result Register(ActorId actorId)
        {
            if (!actorId.IsValid)
                return Result.Failure(CoreErrorCode.InvalidArgument);

            if (_members.Contains(actorId))
                return Result.Failure(CoreErrorCode.Conflict);

            if (_members.Count >= Capacity)
                return Result.Failure(CoreErrorCode.CapacityExceeded);

            _members.Add(actorId);
            _orderedIds.Add(actorId);
            return Result.Success();
        }

        [Obsolete("Register ActorId directly. Core membership must not depend on IVitalityAccount.")]
        public Result Register(IVitalityAccount account)
        {
            if (account is null || !account.PlayerId.IsValid || account.MatchId != MatchId)
                return Result.Failure(CoreErrorCode.InvalidArgument);

            Result registered = Register(account.PlayerId);
            if (registered.IsFailure)
                return registered;

            _legacyAccounts.Add(account.PlayerId, account);
            return Result.Success();
        }

        public bool Contains(ActorId actorId)
        {
            return actorId.IsValid && _members.Contains(actorId);
        }

        [Obsolete("Use Contains for technical membership; gameplay state belongs to Domain.Match.")]
        public Result<IVitalityAccount> Get(ActorId actorId)
        {
            if (!actorId.IsValid)
                return Result<IVitalityAccount>.Failure(CoreErrorCode.InvalidArgument);

            return _legacyAccounts.TryGetValue(actorId, out IVitalityAccount? account)
                ? Result<IVitalityAccount>.Success(account!)
                : Result<IVitalityAccount>.Failure(CoreErrorCode.NotFound);
        }

        public Result Remove(ActorId actorId)
        {
            if (!actorId.IsValid)
                return Result.Failure(CoreErrorCode.InvalidArgument);

            if (!_members.Remove(actorId))
                return Result.Failure(CoreErrorCode.NotFound);

            _legacyAccounts.Remove(actorId);
            _orderedIds.Remove(actorId);
            return Result.Success();
        }

        public IReadOnlyList<ActorId> GetPlayerIdsSnapshot()
        {
            return Array.AsReadOnly(_orderedIds.ToArray());
        }
    }
}