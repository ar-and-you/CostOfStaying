namespace CostOfStaying.Host
{
    using System;
    using CostOfStaying;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Verifies an opaque credential for a server-bound transport connection, then associates
    /// the verifier's server-assigned ActorId with that connection's pending Core session.
    /// This is a Host-only authentication seam, not a transport listener or identity provider.
    /// All calls must be made by the single writer that owns the supplied session registries.
    /// </summary>
    public sealed class CredentialAuthenticationService
    {
        private readonly ICredentialVerifier _verifier;
        private readonly SessionRegistry _sessions;
        private readonly ConnectionSessionRegistry _connections;

        public CredentialAuthenticationService(
            ICredentialVerifier verifier,
            ISessionRegistry sessions,
            IConnectionSessionRegistry connections)
        {
            ArgumentNullException.ThrowIfNull(verifier);
            ArgumentNullException.ThrowIfNull(sessions);
            ArgumentNullException.ThrowIfNull(connections);

            if (sessions is not SessionRegistry canonicalSessions)
                throw new ArgumentException(
                    "Credential authentication requires the canonical Core SessionRegistry.",
                    nameof(sessions));

            if (connections is not ConnectionSessionRegistry canonicalConnections ||
                !canonicalConnections.IsBackedBy(canonicalSessions))
            {
                throw new ArgumentException(
                    "Connection registry must use the exact SessionRegistry instance supplied to Host.",
                    nameof(connections));
            }

            if (!canonicalSessions.MatchId.IsValid)
                throw new ArgumentException("Session registry must have a valid match scope.", nameof(sessions));

            _verifier = verifier;
            _sessions = canonicalSessions;
            _connections = canonicalConnections;
        }

        /// <summary>The match scope owned by this authentication service.</summary>
        public MatchId MatchId => _sessions.MatchId;

        /// <summary>
        /// Authenticates the pending session currently bound to a server-issued connection.
        /// The caller supplies no SessionId or ActorId: the connection registry resolves the
        /// pending session, and only the credential verifier supplies the ActorId.
        ///
        /// The connection/session binding and pending state are checked both before and after
        /// verification. This prevents a stale or detached connection from authenticating a
        /// session after the verifier returns. The method is synchronous and single-writer;
        /// it must not be called concurrently with session/connection lifecycle mutations.
        /// </summary>
        public Result<ActorId> TryAuthenticateConnection(
            TransportConnectionId connectionId,
            in CredentialVerificationRequest request)
        {
            if (!connectionId.IsValid ||
                !request.MatchId.IsValid ||
                request.EncryptedPayload.IsEmpty)
            {
                return Result<ActorId>.Failure(CoreErrorCode.InvalidArgument);
            }

            if (request.MatchId != MatchId)
                return Result<ActorId>.Failure(CoreErrorCode.Unauthorized);

            Result<SessionId> initialBinding = _connections.GetSessionId(connectionId);
            if (initialBinding.IsFailure)
                return Result<ActorId>.Failure(initialBinding.ErrorCode);

            SessionId sessionId = initialBinding.Value;
            Result<ISessionLifecycle> initialLookup = _sessions.Get(sessionId);
            if (initialLookup.IsFailure)
                return Result<ActorId>.Failure(initialLookup.ErrorCode);

            ISessionLifecycle session = initialLookup.Value;
            if (session.State != SessionState.Pending || session.ActorId.HasValue)
                return Result<ActorId>.Failure(CoreErrorCode.InvalidState);

            CredentialVerificationResult decision = _verifier.Verify(request);
            if (!IsWellFormed(decision) || !decision.IsAuthenticated)
                return Result<ActorId>.Failure(CoreErrorCode.Unauthorized);

            // Revalidate after verification; provider callbacks or future integration code
            // must not turn a detached/replaced connection into an authenticated session.
            Result<SessionId> currentBinding = _connections.GetSessionId(connectionId);
            if (currentBinding.IsFailure || currentBinding.Value != sessionId)
                return Result<ActorId>.Failure(CoreErrorCode.Unauthorized);

            Result<ISessionLifecycle> currentLookup = _sessions.Get(sessionId);
            if (currentLookup.IsFailure ||
                !ReferenceEquals(currentLookup.Value, session) ||
                currentLookup.Value.State != SessionState.Pending ||
                currentLookup.Value.ActorId.HasValue)
            {
                return Result<ActorId>.Failure(CoreErrorCode.Unauthorized);
            }

            Result authenticated = currentLookup.Value.TryAuthenticate(decision.Actor);
            if (authenticated.IsFailure)
                return Result<ActorId>.Failure(authenticated.ErrorCode);

            return Result<ActorId>.Success(decision.Actor);
        }

        private static bool IsWellFormed(CredentialVerificationResult decision)
        {
            return decision.IsAuthenticated
                ? decision.Actor.IsValid && decision.FailureReason is null
                : !decision.Actor.IsValid && !string.IsNullOrWhiteSpace(decision.FailureReason);
        }
    }
}
