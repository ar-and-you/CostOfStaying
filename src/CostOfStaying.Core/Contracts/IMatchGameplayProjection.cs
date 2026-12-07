namespace CostOfStaying.Core.Contracts
{
    using CostOfStaying;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Read-only gameplay projection derived from the Domain match aggregate by the Host.
    /// Core consumes it for snapshot building only and must never derive gameplay phase,
    /// vitality, or lifecycle from Core technical state. Eligibility authority remains
    /// with the Domain aggregate.
    /// </summary>
    public interface IMatchGameplayProjection
    {
        MatchId MatchId { get; }
        MatchPhase Phase { get; }
        int PlayerCount { get; }

        /// <summary>Returns Domain-derived gameplay values for one roster member.</summary>
        bool TryGet(ActorId actorId, out PlayerGameplayState state);
    }
}
