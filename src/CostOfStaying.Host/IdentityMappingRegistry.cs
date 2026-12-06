namespace CostOfStaying.Host
{
    using System;
    using System.Collections.Generic;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Trusted Host/Application-owned translation boundary between Core's typed numeric
    /// identities and Domain's Guid identities. Mappings are match-scoped and process-local.
    /// Only trusted server-side lifecycle code may populate this registry.
    /// </summary>
    public sealed class IdentityMappingRegistry
    {
        private readonly object _sync = new object();
        private readonly Dictionary<MatchId, Guid> _domainMatchesByCore = new Dictionary<MatchId, Guid>();
        private readonly Dictionary<Guid, MatchId> _coreMatchesByDomain = new Dictionary<Guid, MatchId>();
        private readonly Dictionary<(MatchId MatchId, ActorId ActorId), Guid> _domainPlayersByActor =
            new Dictionary<(MatchId MatchId, ActorId ActorId), Guid>();
        private readonly Dictionary<(MatchId MatchId, Guid PlayerId), ActorId> _actorsByDomainPlayer =
            new Dictionary<(MatchId MatchId, Guid PlayerId), ActorId>();

        public void RegisterMatch(MatchId coreMatchId, Guid domainMatchId)
        {
            if (!coreMatchId.IsValid)
                throw new ArgumentException("Core match identity must be non-zero.", nameof(coreMatchId));
            if (domainMatchId == Guid.Empty)
                throw new ArgumentException("Domain match identity must not be empty.", nameof(domainMatchId));

            lock (_sync)
            {
                if (_domainMatchesByCore.ContainsKey(coreMatchId) ||
                    _coreMatchesByDomain.ContainsKey(domainMatchId))
                    throw new InvalidOperationException("A Core or Domain match identity is already mapped.");

                _domainMatchesByCore.Add(coreMatchId, domainMatchId);
                _coreMatchesByDomain.Add(domainMatchId, coreMatchId);
            }
        }

        public void RegisterPlayer(MatchId coreMatchId, ActorId coreActorId, Guid domainPlayerId)
        {
            if (!coreMatchId.IsValid)
                throw new ArgumentException("Core match identity must be non-zero.", nameof(coreMatchId));
            if (!coreActorId.IsValid)
                throw new ArgumentException("Core actor identity must be non-zero.", nameof(coreActorId));
            if (domainPlayerId == Guid.Empty)
                throw new ArgumentException("Domain player identity must not be empty.", nameof(domainPlayerId));

            lock (_sync)
            {
                if (!_domainMatchesByCore.ContainsKey(coreMatchId))
                    throw new InvalidOperationException("The Core match has no trusted Domain match binding.");

                var actorKey = (coreMatchId, coreActorId);
                var playerKey = (coreMatchId, domainPlayerId);
                if (_domainPlayersByActor.ContainsKey(actorKey) || _actorsByDomainPlayer.ContainsKey(playerKey))
                    throw new InvalidOperationException("A Core actor or Domain player identity is already mapped in this match.");

                _domainPlayersByActor.Add(actorKey, domainPlayerId);
                _actorsByDomainPlayer.Add(playerKey, coreActorId);
            }
        }

        public bool TryResolveDomainMatch(MatchId coreMatchId, out Guid domainMatchId)
        {
            lock (_sync)
                return _domainMatchesByCore.TryGetValue(coreMatchId, out domainMatchId);
        }

        public bool TryResolveCoreMatch(Guid domainMatchId, out MatchId coreMatchId)
        {
            lock (_sync)
                return _coreMatchesByDomain.TryGetValue(domainMatchId, out coreMatchId);
        }

        public bool TryResolveDomainPlayer(MatchId coreMatchId, ActorId coreActorId, out Guid domainPlayerId)
        {
            lock (_sync)
                return _domainPlayersByActor.TryGetValue((coreMatchId, coreActorId), out domainPlayerId);
        }

        public bool TryResolveCoreActor(MatchId coreMatchId, Guid domainPlayerId, out ActorId coreActorId)
        {
            lock (_sync)
                return _actorsByDomainPlayer.TryGetValue((coreMatchId, domainPlayerId), out coreActorId);
        }

        public bool RemovePlayer(MatchId coreMatchId, ActorId coreActorId)
        {
            lock (_sync)
            {
                var actorKey = (coreMatchId, coreActorId);
                if (!_domainPlayersByActor.TryGetValue(actorKey, out Guid domainPlayerId))
                    return false;

                _domainPlayersByActor.Remove(actorKey);
                _actorsByDomainPlayer.Remove((coreMatchId, domainPlayerId));
                return true;
            }
        }

        public bool RemoveMatch(MatchId coreMatchId)
        {
            lock (_sync)
            {
                if (!_domainMatchesByCore.TryGetValue(coreMatchId, out Guid domainMatchId))
                    return false;

                var actorKeys = new List<(MatchId MatchId, ActorId ActorId)>();
                foreach (var entry in _domainPlayersByActor)
                {
                    if (entry.Key.MatchId == coreMatchId)
                        actorKeys.Add(entry.Key);
                }

                foreach (var key in actorKeys)
                {
                    Guid playerId = _domainPlayersByActor[key];
                    _domainPlayersByActor.Remove(key);
                    _actorsByDomainPlayer.Remove((coreMatchId, playerId));
                }

                _domainMatchesByCore.Remove(coreMatchId);
                _coreMatchesByDomain.Remove(domainMatchId);
                return true;
            }
        }
    }
}
