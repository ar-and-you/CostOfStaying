namespace CostOfStaying.Core.Contracts
{
    using System.Collections.Generic;
    using CostOfStaying;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Match-scoped technical membership registry. Membership is an ActorId fact only;
    /// it does not establish gameplay eligibility, player lifecycle, or vitality.
    /// </summary>
    public interface IMatchPlayerRegistry
    {
        MatchId MatchId { get; }
        int Capacity { get; }
        int Count { get; }

        /// <summary>Registers a server-resolved actor as a member of this match.</summary>
        Result Register(ActorId actorId);

        /// <summary>Checks technical membership without resolving a gameplay account.</summary>
        bool Contains(ActorId actorId);

        /// <summary>
        /// Legacy compatibility bridge for callers being migrated away from Core-owned
        /// gameplay accounts. New code must register ActorId directly.
        /// </summary>
        [System.Obsolete("Register ActorId directly. Core membership must not depend on IVitalityAccount.")]
        Result Register(IVitalityAccount account);

        /// <summary>
        /// Legacy compatibility bridge. New admission and membership code must use Contains.
        /// </summary>
        [System.Obsolete("Use Contains for technical membership; gameplay state belongs to Domain.Match.")]
        Result<IVitalityAccount> Get(ActorId actorId);

        Result Remove(ActorId actorId);
        IReadOnlyList<ActorId> GetPlayerIdsSnapshot();
    }
}