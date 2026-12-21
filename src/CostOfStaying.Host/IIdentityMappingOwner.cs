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
        void RegisterMatch();

        void RegisterPlayer(ActorId coreActorId, Guid domainPlayerId);

        bool RemovePlayer(ActorId coreActorId);

        bool RemoveMatch();
    }
}
