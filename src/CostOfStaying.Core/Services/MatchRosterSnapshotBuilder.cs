namespace CostOfStaying.Core.Services
{
    using System;
    using System.Collections.Generic;
    using CostOfStaying;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Creates a deterministic snapshot from technical membership and the Domain-derived
    /// gameplay projection. The caller supplies the authoritative tick and revision; this
    /// builder never advances either. Gameplay values are consumed read-only from the
    /// projection; Core owns no parallel gameplay-state mirror.
    /// Single-writer/server-serialized.
    /// </summary>
    public sealed class MatchRosterSnapshotBuilder : IMatchRosterSnapshotBuilder
    {
        private readonly IMatchMembershipRegistry _membership;
        private readonly IMatchGameplayProjection _gameplay;

        internal MatchRosterSnapshotBuilder(IMatchMembershipRegistry membership, IMatchGameplayProjection gameplay)
        {
            _membership = membership ?? throw new ArgumentNullException(nameof(membership));
            _gameplay = gameplay ?? throw new ArgumentNullException(nameof(gameplay));

            if (!_membership.MatchId.IsValid || _membership.MatchId != _gameplay.MatchId)
                throw new ArgumentException("Membership registry and gameplay projection must refer to the same valid MatchId.");
        }

        public Result<MatchRosterSnapshot> Build(ServerTick serverTick, StateRevision revision)
        {
            MatchPhase phase = _gameplay.Phase;
            if (!Enum.IsDefined(typeof(MatchPhase), phase))
                return Result<MatchRosterSnapshot>.Failure(CoreErrorCode.InvalidState);

            IReadOnlyList<ActorId> ids = _membership.GetPlayerIdsSnapshot();
            if (ids is null || _gameplay.PlayerCount < 0 || _gameplay.PlayerCount != ids.Count)
                return Result<MatchRosterSnapshot>.Failure(CoreErrorCode.InvalidState);

            var seen = new HashSet<ActorId>();
            var snapshots = new List<PlayerStateSnapshot>(ids.Count);

            for (int index = 0; index < ids.Count; index++)
            {
                ActorId actorId = ids[index];
                if (!actorId.IsValid || !seen.Add(actorId))
                    return Result<MatchRosterSnapshot>.Failure(CoreErrorCode.InvalidState);

                if (!_gameplay.TryGet(actorId, out PlayerGameplayState state))
                    return Result<MatchRosterSnapshot>.Failure(CoreErrorCode.InvalidState);

                var player = new PlayerStateSnapshot(
                    actorId,
                    state.State,
                    state.CurrentVitality,
                    state.MaximumVitality);

                if (!player.IsValid)
                    return Result<MatchRosterSnapshot>.Failure(CoreErrorCode.InvalidState);

                snapshots.Add(player);
            }

            return Result<MatchRosterSnapshot>.Success(
                new MatchRosterSnapshot(_membership.MatchId, phase, serverTick, revision, snapshots.ToArray()));
        }
    }
}
