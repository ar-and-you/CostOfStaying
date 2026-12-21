namespace CostOfStaying.Host
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Trusted Host/Application-owned translation boundary between Core's typed numeric
    /// identities and Domain's Guid identities. Mappings are match-scoped and process-local.
    /// Mutations for a live match are reserved to its Host runtime owner capability.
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
        private readonly Dictionary<MatchId, object> _ownerTokensByCoreMatch =
            new Dictionary<MatchId, object>();
        private readonly Dictionary<Guid, object> _ownerTokensByDomainMatch =
            new Dictionary<Guid, object>();

        /// <summary>
        /// Registers an unowned match scope. A live Host-owned scope rejects aliased writes.
        /// </summary>
        public void RegisterMatch(MatchId coreMatchId, Guid domainMatchId)
        {
            ValidateMatchIdentities(coreMatchId, domainMatchId);

            lock (_sync)
            {
                if (_ownerTokensByCoreMatch.ContainsKey(coreMatchId) ||
                    _ownerTokensByDomainMatch.ContainsKey(domainMatchId))
                    throw new InvalidOperationException("A Core or Domain match identity is exclusively owned by a Host runtime.");

                RegisterMatchCore(coreMatchId, domainMatchId);
            }
        }

        /// <summary>
        /// Registers a player in an unowned match scope. Live Host-owned scopes reject
        /// registration through external aliases.
        /// </summary>
        public void RegisterPlayer(MatchId coreMatchId, ActorId coreActorId, Guid domainPlayerId)
        {
            ValidatePlayerIdentities(coreMatchId, coreActorId, domainPlayerId);

            lock (_sync)
            {
                if (_ownerTokensByCoreMatch.ContainsKey(coreMatchId))
                    throw new InvalidOperationException("The Core match identity is exclusively owned by a Host runtime.");

                RegisterPlayerCore(coreMatchId, coreActorId, domainPlayerId);
            }
        }

        /// <summary>Resolves a Core match identity to its registered Domain match Guid.</summary>
        public bool TryResolveDomainMatch(MatchId coreMatchId, out Guid domainMatchId)
        {
            lock (_sync)
                return _domainMatchesByCore.TryGetValue(coreMatchId, out domainMatchId);
        }

        /// <summary>Resolves a Domain match Guid to its registered Core match identity.</summary>
        public bool TryResolveCoreMatch(Guid domainMatchId, out MatchId coreMatchId)
        {
            lock (_sync)
                return _coreMatchesByDomain.TryGetValue(domainMatchId, out coreMatchId);
        }

        /// <summary>Resolves a match-scoped Core ActorId to its Domain player Guid.</summary>
        public bool TryResolveDomainPlayer(MatchId coreMatchId, ActorId coreActorId, out Guid domainPlayerId)
        {
            lock (_sync)
                return _domainPlayersByActor.TryGetValue((coreMatchId, coreActorId), out domainPlayerId);
        }

        /// <summary>Resolves a match-scoped Domain player Guid to its Core ActorId.</summary>
        public bool TryResolveCoreActor(MatchId coreMatchId, Guid domainPlayerId, out ActorId coreActorId)
        {
            lock (_sync)
                return _actorsByDomainPlayer.TryGetValue((coreMatchId, domainPlayerId), out coreActorId);
        }

        /// <summary>
        /// Removes a player mapping only when its match scope is not owned by a live Host runtime.
        /// </summary>
        public bool RemovePlayer(MatchId coreMatchId, ActorId coreActorId)
        {
            lock (_sync)
            {
                if (_ownerTokensByCoreMatch.ContainsKey(coreMatchId))
                    return false;

                return RemovePlayerCore(coreMatchId, coreActorId);
            }
        }

        /// <summary>
        /// Removes a match mapping only when its scope is not owned by a live Host runtime.
        /// </summary>
        public bool RemoveMatch(MatchId coreMatchId)
        {
            lock (_sync)
            {
                if (_ownerTokensByCoreMatch.ContainsKey(coreMatchId))
                    return false;

                return RemoveMatchCore(coreMatchId);
            }
        }

        /// <summary>
        /// Acquires the Host-only mutation capability for an empty match scope. Both identity
        /// keys are reserved atomically so another Core MatchId cannot claim the Domain Guid.
        /// </summary>
        internal bool TryAcquireOwner(
            MatchId coreMatchId,
            Guid domainMatchId,
            out IIdentityMappingOwner? owner)
        {
            ValidateMatchIdentities(coreMatchId, domainMatchId);

            lock (_sync)
            {
                if (_domainMatchesByCore.ContainsKey(coreMatchId) ||
                    _coreMatchesByDomain.ContainsKey(domainMatchId) ||
                    _ownerTokensByCoreMatch.ContainsKey(coreMatchId) ||
                    _ownerTokensByDomainMatch.ContainsKey(domainMatchId))
                {
                    owner = null;
                    return false;
                }

                var token = new object();
                var acquiredOwner = new IdentityMappingOwner(this, coreMatchId, domainMatchId, token);
                _ownerTokensByCoreMatch.Add(coreMatchId, token);
                _ownerTokensByDomainMatch.Add(domainMatchId, token);
                owner = acquiredOwner;
                return true;
            }
        }

        private void RegisterMatchOwned(
            MatchId coreMatchId,
            Guid domainMatchId,
            object ownerToken)
        {
            lock (_sync)
            {
                EnsureOwner(coreMatchId, domainMatchId, ownerToken);
                RegisterMatchCore(coreMatchId, domainMatchId);
            }
        }

        private void RegisterPlayerOwned(
            MatchId coreMatchId,
            Guid domainMatchId,
            ActorId coreActorId,
            Guid domainPlayerId,
            object ownerToken)
        {
            ValidatePlayerIdentities(coreMatchId, coreActorId, domainPlayerId);

            lock (_sync)
            {
                EnsureOwner(coreMatchId, domainMatchId, ownerToken);
                if (!_domainMatchesByCore.TryGetValue(coreMatchId, out Guid currentDomainMatchId) ||
                    currentDomainMatchId != domainMatchId)
                    throw new InvalidOperationException("The Host-owned match mapping is not registered.");

                RegisterPlayerCore(coreMatchId, coreActorId, domainPlayerId);
            }
        }

        private bool RemovePlayerOwned(
            MatchId coreMatchId,
            Guid domainMatchId,
            ActorId coreActorId,
            object ownerToken)
        {
            lock (_sync)
            {
                EnsureOwner(coreMatchId, domainMatchId, ownerToken);
                return RemovePlayerCore(coreMatchId, coreActorId);
            }
        }

        private bool RemoveMatchOwned(
            MatchId coreMatchId,
            Guid domainMatchId,
            object ownerToken)
        {
            lock (_sync)
            {
                EnsureOwner(coreMatchId, domainMatchId, ownerToken);
                if (!_domainMatchesByCore.TryGetValue(coreMatchId, out Guid currentDomainMatchId) ||
                    currentDomainMatchId != domainMatchId)
                    return false;

                return RemoveMatchCore(coreMatchId);
            }
        }

        private void ReleaseOwner(MatchId coreMatchId, Guid domainMatchId, object ownerToken)
        {
            lock (_sync)
            {
                if (!IsCurrentOwner(coreMatchId, domainMatchId, ownerToken))
                    return;

                // Disposal is a final safety net: never release the reservation while
                // leaving the owner's mappings behind.
                RemoveMatchCore(coreMatchId);
                _ownerTokensByCoreMatch.Remove(coreMatchId);
                _ownerTokensByDomainMatch.Remove(domainMatchId);
            }
        }

        private void EnsureOwner(MatchId coreMatchId, Guid domainMatchId, object ownerToken)
        {
            if (!IsCurrentOwner(coreMatchId, domainMatchId, ownerToken))
                throw new InvalidOperationException("The identity mapping owner capability is stale or has been disposed.");
        }

        private bool IsCurrentOwner(MatchId coreMatchId, Guid domainMatchId, object ownerToken)
        {
            return _ownerTokensByCoreMatch.TryGetValue(coreMatchId, out object? coreToken) &&
                ReferenceEquals(coreToken, ownerToken) &&
                _ownerTokensByDomainMatch.TryGetValue(domainMatchId, out object? domainToken) &&
                ReferenceEquals(domainToken, ownerToken);
        }

        private void RegisterMatchCore(MatchId coreMatchId, Guid domainMatchId)
        {
            if (_domainMatchesByCore.ContainsKey(coreMatchId) ||
                _coreMatchesByDomain.ContainsKey(domainMatchId))
                throw new InvalidOperationException("A Core or Domain match identity is already mapped.");

            _domainMatchesByCore.Add(coreMatchId, domainMatchId);
            _coreMatchesByDomain.Add(domainMatchId, coreMatchId);
        }

        private void RegisterPlayerCore(MatchId coreMatchId, ActorId coreActorId, Guid domainPlayerId)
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

        private bool RemovePlayerCore(MatchId coreMatchId, ActorId coreActorId)
        {
            var actorKey = (coreMatchId, coreActorId);
            if (!_domainPlayersByActor.TryGetValue(actorKey, out Guid domainPlayerId))
                return false;

            _domainPlayersByActor.Remove(actorKey);
            _actorsByDomainPlayer.Remove((coreMatchId, domainPlayerId));
            return true;
        }

        private bool RemoveMatchCore(MatchId coreMatchId)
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

        private static void ValidateMatchIdentities(MatchId coreMatchId, Guid domainMatchId)
        {
            if (!coreMatchId.IsValid)
                throw new ArgumentException("Core match identity must be non-zero.", nameof(coreMatchId));
            if (domainMatchId == Guid.Empty)
                throw new ArgumentException("Domain match identity must not be empty.", nameof(domainMatchId));
        }

        private static void ValidatePlayerIdentities(MatchId coreMatchId, ActorId coreActorId, Guid domainPlayerId)
        {
            if (!coreMatchId.IsValid)
                throw new ArgumentException("Core match identity must be non-zero.", nameof(coreMatchId));
            if (!coreActorId.IsValid)
                throw new ArgumentException("Core actor identity must be non-zero.", nameof(coreActorId));
            if (domainPlayerId == Guid.Empty)
                throw new ArgumentException("Domain player identity must not be empty.", nameof(domainPlayerId));
        }

        private sealed class IdentityMappingOwner : IIdentityMappingOwner
        {
            private readonly IdentityMappingRegistry _registry;
            private readonly MatchId _coreMatchId;
            private readonly Guid _domainMatchId;
            private readonly object _ownerToken;
            private int _disposed;

            public IdentityMappingOwner(
                IdentityMappingRegistry registry,
                MatchId coreMatchId,
                Guid domainMatchId,
                object ownerToken)
            {
                _registry = registry;
                _coreMatchId = coreMatchId;
                _domainMatchId = domainMatchId;
                _ownerToken = ownerToken;
            }

            public void RegisterMatch()
            {
                ThrowIfDisposed();
                _registry.RegisterMatchOwned(_coreMatchId, _domainMatchId, _ownerToken);
            }

            public void RegisterPlayer(ActorId coreActorId, Guid domainPlayerId)
            {
                ThrowIfDisposed();
                _registry.RegisterPlayerOwned(
                    _coreMatchId,
                    _domainMatchId,
                    coreActorId,
                    domainPlayerId,
                    _ownerToken);
            }

            public bool RemovePlayer(ActorId coreActorId)
            {
                return Volatile.Read(ref _disposed) == 0 &&
                    _registry.RemovePlayerOwned(_coreMatchId, _domainMatchId, coreActorId, _ownerToken);
            }

            public bool RemoveMatch()
            {
                return Volatile.Read(ref _disposed) == 0 &&
                    _registry.RemoveMatchOwned(_coreMatchId, _domainMatchId, _ownerToken);
            }

            public void Dispose()
            {
                if (Interlocked.Exchange(ref _disposed, 1) == 0)
                    _registry.ReleaseOwner(_coreMatchId, _domainMatchId, _ownerToken);
            }

            private void ThrowIfDisposed()
            {
                if (Volatile.Read(ref _disposed) != 0)
                    throw new InvalidOperationException("The identity mapping owner capability has been disposed.");
            }
        }
    }
}
