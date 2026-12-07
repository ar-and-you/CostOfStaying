namespace CostOfStaying.Core.Contracts
{
    using System.Collections.Generic;
    using CostOfStaying;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Match-scoped technical membership. This contract contains identity only and
    /// deliberately exposes no player vitality, lifecycle, or gameplay phase.
    /// </summary>
    public interface IMatchMembershipRegistry
    {
        MatchId MatchId { get; }
        int Capacity { get; }
        int Count { get; }
        Result Register(ActorId actorId);
        bool Contains(ActorId actorId);
        Result Remove(ActorId actorId);
        IReadOnlyList<ActorId> GetPlayerIdsSnapshot();
    }
}
