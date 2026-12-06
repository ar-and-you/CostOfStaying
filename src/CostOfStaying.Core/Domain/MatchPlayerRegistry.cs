namespace CostOfStaying.Core.Domain
{
    using System;
    using System.Collections.Generic;
    using CostOfStaying;
    using CostOfStaying.Core.Contracts;

    /// <summary>
    /// Match-scoped bounded membership with a temporary account projection for legacy
    /// gameplay consumers. Technical membership is stored independently by ActorId.
    /// Single-writer/server-serialized; removal changes membership only.
    /// </summary>
    public sealed class MatchPlayerRegistry : IMatchPlayerRegistry
    {
        private readonly HashSet<ActorId> _memberIds = new HashSet<ActorId>();
        private readonly Dictionary<ActorId, IVitalityAccount> _accounts =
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
        public int Count => _memberIds.Count;

        public Result Register(ActorId actorId)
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

        public Result Register(IVitalityAccount account)
        {
            if (account is null || !account.PlayerId.IsValid || account.MatchId != MatchId)
                return Result.Failure(CoreErrorCode.InvalidArgument);
            if (_accounts.ContainsKey(account.PlayerId) || _memberIds.Contains(account.PlayerId))
                return Result.Failure(CoreErrorCode.Conflict);

            Result membership = Register(account.PlayerId);
            if (membership.IsFailure)
                return membership;

            _accounts.Add(account.PlayerId, account);
            return Result.Success();
        }

        public Result<IVitalityAccount> Get(ActorId actorId)
        {
            if (!actorId.IsValid)
                return Result<IVitalityAccount>.Failure(CoreErrorCode.InvalidArgument);

            return _accounts.TryGetValue(actorId, out IVitalityAccount? account)
                ? Result<IVitalityAccount>.Success(account!)
                : Result<IVitalityAccount>.Failure(CoreErrorCode.NotFound);
        }

        public bool Contains(ActorId actorId)
        {
            return actorId.IsValid && _memberIds.Contains(actorId);
        }

        public Result Remove(ActorId actorId)
        {
            if (!actorId.IsValid)
                return Result.Failure(CoreErrorCode.InvalidArgument);
            if (!_memberIds.Remove(actorId))
                return Result.Failure(CoreErrorCode.NotFound);

            _accounts.Remove(actorId);
            _orderedIds.Remove(actorId);
            return Result.Success();
        }

        public IReadOnlyList<ActorId> GetPlayerIdsSnapshot()
        {
            return Array.AsReadOnly(_orderedIds.ToArray());
        }
    }
}
