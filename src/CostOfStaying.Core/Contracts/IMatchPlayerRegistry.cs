namespace CostOfStaying.Core.Contracts
{
    using System.Collections.Generic;
    using CostOfStaying;
    using CostOfStaying.Core.Domain;

    /// <summary>Match-scoped player membership registry; it does not own gameplay authority.</summary>
    public interface IMatchPlayerRegistry
    {
        MatchId MatchId { get; }
        int Capacity { get; }
        int Count { get; }

        /// <summary>Registers the server-resolved identity of a member.</summary>
        Result Register(IVitalityAccount account);

        /// <summary>Legacy account projection retained while gameplay consumers are migrated.</summary>
        Result<IVitalityAccount> Get(ActorId actorId);

        /// <summary>
        /// Checks membership using identity only. Callers performing technical admission
        /// must use this member and must not inspect gameplay/account state.
        /// </summary>
        bool Contains(ActorId actorId);

        Result Remove(ActorId actorId);
        IReadOnlyList<ActorId> GetPlayerIdsSnapshot();
    }
}
