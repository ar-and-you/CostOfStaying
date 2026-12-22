namespace CostOfStaying.Host
{
    using System;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Host-internal mutation capability scoped to one Core match and its Domain match.
    /// Callers outside the Host assembly cannot acquire or use this capability.
    /// </summary>
    internal interface IIdentityMappingOwner : IDisposable
    {
        /// <summary>Registers the reserved Core-to-Domain match identity pair.</summary>
        void RegisterMatch();

        /// <summary>Registers one ActorId-to-player Guid mapping inside the owned match.</summary>
        void RegisterPlayer(ActorId coreActorId, Guid domainPlayerId);

        /// <summary>Removes one player mapping inside the owned match.</summary>
        bool RemovePlayer(ActorId coreActorId);

        /// <summary>Removes the match mapping and every player mapping in the owned scope.</summary>
        bool RemoveMatch();
    }
}
