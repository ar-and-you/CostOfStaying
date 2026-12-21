namespace CostOfStaying.Core.Contracts
{
    using System;
    using CostOfStaying;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// A match-membership mutation capability owned by one Host runtime.
    /// The capability is valid only until it is disposed or superseded.
    /// </summary>
    public interface IMatchMembershipOwner : IDisposable
    {
        /// <summary>Registers an ActorId under the exclusive Host ownership capability.</summary>
        Result Register(ActorId actorId);

        /// <summary>Removes an ActorId under the exclusive Host ownership capability.</summary>
        Result Remove(ActorId actorId);
    }
}
