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

    /// <summary>
    /// Allows a Host runtime to acquire exclusive mutation capability over an empty
    /// match-membership registry. The registry's ordinary mutators must reject writes
    /// while the capability is held.
    /// </summary>
    public interface IMatchMembershipOwnerProvider
    {
        /// <summary>
        /// Attempts to reserve exclusive mutation capability over an empty registry.
        /// Returns false when the registry is non-empty or already owned.
        /// </summary>
        bool TryAcquireOwner(out IMatchMembershipOwner? owner);
    }
}
