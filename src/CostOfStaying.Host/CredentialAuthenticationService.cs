namespace CostOfStaying.Host
{
    using System;
    using CostOfStaying;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Verifies an opaque credential for a server-bound transport connection, then associates
    /// the verifier's server-assigned ActorId with that connection's pending Core session.
    /// The service is invoked only by TrustedMatchRuntime's single-consumer mailbox; it is
    /// not a transport listener or identity provider.
    /// </summary>
    public sealed class CredentialAuthenticationService
    {
        private readonly ICredentialVerifier _verifier;
        private readonly SessionRegistry _sessions;
        private readonly ConnectionSessionRegistry _connections;
        private readonly object _ownerToken;

        internal CredentialAuthenticationService(
            ICredentialVerifier verifier,
            ISessionRegistry sessions,
            IConnectionSessionRegistry connections,
            int maximumCredentialPayloadBytes,
            object ownerToken)
        {
            ArgumentNullException.ThrowIfNull(verifier);
            ArgumentNullException.ThrowIfNull(sessions);
            ArgumentNullException.ThrowIfNull(connections);
            ArgumentNullException.ThrowIfNull(ownerToken);

            if (maximumCredentialPayloadBytes <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(maximumCredentialPayloadBytes),
                    "The maximum credential payload size must be positive.");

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
            MaximumCredentialPayloadBytes = maximumCredentialPayloadBytes;
            _ownerToken = ownerToken;
        }

        /// <summary>The match scope owned by this authentication service.</summary>
        public MatchId MatchId => _sessions.MatchId;

        /// <summary>Configured bound applied before credential bytes are queued/copied.</summary>
        public int MaximumCredentialPayloadBytes { get; }

        internal bool IsOwnedBy(object ownerToken)
        {
            return ReferenceEquals(_ownerToken, ownerToken);
        }

        /// <summary>
        /// Creates an immutable-by-ownership snapshot of the request before mailbox admission.
        /// The payload is copied so the caller cannot mutate the verifier input after enqueue.
        /// </summary>
        internal CredentialVerificationRequest SnapshotRequest(in CredentialVerificationRequest request)
        {
            if (!request.MatchId.IsValid || request.EncryptedPayload.IsEmpty)
                throw new ArgumentException("Credential request must contain a valid MatchId and non-empty payload.", nameof(request));
            if (request.MatchId != MatchId)
                throw new ArgumentException("Credential request MatchId must match the owning Host runtime.", nameof(request));
            if (request.EncryptedPayload.Length > MaximumCredentialPayloadBytes)
                throw new ArgumentOutOfRangeException(
                    nameof(request),
                    $"Credential payload exceeds the configured maximum of {MaximumCredentialPayloadBytes} bytes.");

            return new CredentialVerificationRequest(MatchId, request.EncryptedPayload.ToArray());
        }

        /// <summary>
        /// Creates a server-owned Pending session and binds it to a server-issued connection.
        /// This method must run inside the owning TrustedMatchRuntime mailbox. Both identifiers
        /// are allocated by trusted server infrastructure, never accepted from client payload.
        /// </summary>
        internal Result<SessionId> CreatePendingSessionOnOwner(
            TransportConnectionId connectionId,
            SessionId sessionId)
        {
            if (!connectionId.IsValid || !sessionId.IsValid)
                return Result<SessionId>.Failure(CoreErrorCode.InvalidArgument);

            return _connections.TryCreateAndBindPendingSession(connectionId, sessionId);
        }

        /// <summary>
        /// Runs only inside the TrustedMatchRuntime mailbox. It resolves the session solely
        /// from the server-issued connection ID and takes ActorId only from the verifier.
        /// The binding and pending state are rechecked after verification before mutation.
        /// </summary>
        internal Result<ActorId> AuthenticateConnectionOnOwner(
            TransportConnectionId connectionId,
            in CredentialVerificationRequest request)
        {
            if (!connectionId.IsValid)
                return Result<ActorId>.Failure(CoreErrorCode.InvalidArgument);
            if (!request.MatchId.IsValid || request.EncryptedPayload.IsEmpty || request.MatchId != MatchId)
                return Result<ActorId>.Failure(CoreErrorCode.InvalidArgument);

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

            CredentialVerificationResult decision;
            try
            {
                decision = _verifier.Verify(request);
            }
            catch (Exception)
            {
                // Provider failures are authentication failures, not gameplay mutations.
                // Do not expose exception text, which may contain sensitive provider details.
                return Result<ActorId>.Failure(CoreErrorCode.Unavailable);
            }

            if (!IsWellFormed(decision) || !decision.IsAuthenticated)
                return Result<ActorId>.Failure(CoreErrorCode.Unauthorized);

            // Revalidate after the verifier returns; a detached/replaced connection must
            // never authenticate a stale session binding.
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

        /// <summary>
        /// Resolves an already authenticated ActorId from the server-bound connection.
        /// This read is intended to run inside the owning TrustedMatchRuntime mailbox.
        /// It does not create or change session state.
        /// </summary>
        internal Result<ActorId> ResolveAuthenticatedActorOnOwner(TransportConnectionId connectionId)
        {
            if (!connectionId.IsValid)
                return Result<ActorId>.Failure(CoreErrorCode.InvalidArgument);

            Result<SessionId> binding = _connections.GetSessionId(connectionId);
            if (binding.IsFailure)
                return Result<ActorId>.Failure(binding.ErrorCode);

            Result<ISessionLifecycle> lookup = _sessions.Get(binding.Value);
            if (lookup.IsFailure)
                return Result<ActorId>.Failure(lookup.ErrorCode);

            ISessionLifecycle session = lookup.Value;
            if (session.State != SessionState.Authenticated ||
                !session.ActorId.HasValue ||
                !session.ActorId.Value.IsValid)
            {
                return Result<ActorId>.Failure(CoreErrorCode.Unauthorized);
            }

            return Result<ActorId>.Success(session.ActorId.Value);
        }

        /// <summary>
        /// Detaches a server-issued connection through the existing Core lifecycle contract.
        /// The caller must invoke this inside the owning TrustedMatchRuntime mailbox.
        /// Pending sessions are closed; authenticated sessions become Disconnected.
        /// No reconnect, roster or vote policy is applied here.
        /// </summary>
        internal Result<SessionId> DetachConnectionOnOwner(TransportConnectionId connectionId)
        {
            return _connections.TryDetach(connectionId);
        }

        private static bool IsWellFormed(CredentialVerificationResult decision)
        {
            return decision.IsAuthenticated
                ? decision.Actor.IsValid && decision.FailureReason is null
                : !decision.Actor.IsValid && !string.IsNullOrWhiteSpace(decision.FailureReason);
        }
    }
}
