namespace CostOfStaying.Host
{
    using System;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Decision-only credential verification seam for a future ingress path (ADR-111).
    /// Implementations receive an opaque, already-encrypted credential payload and return
    /// an authentication decision; they never accept plaintext secrets and never expose
    /// credential material to Core or Domain.
    /// Wiring a verifier into a live ingress and selecting a real provider (JWT/OAuth/App token)
    /// are separate decisions recorded in their own ADRs.
    /// </summary>
    /// <remarks>
    /// Implementations must reject requests where <see cref="CredentialVerificationRequest.IsWellFormed"/>
    /// is false. Consumers must reject results where <see cref="CredentialVerificationResult.IsWellFormed"/>
    /// is false and must not treat a default-initialized result as an authentication decision.
    /// </remarks>
    public interface ICredentialVerifier
    {
        /// <summary>Returns an authentication decision for the supplied credential payload.</summary>
        CredentialVerificationResult Verify(in CredentialVerificationRequest request);
    }

    /// <summary>
    /// Opaque verification request. <see cref="EncryptedPayload"/> is ciphertext owned by the
    /// transport layer; this seam does not define its format and must never log or store it.
    /// </summary>
    public readonly struct CredentialVerificationRequest
    {
        public CredentialVerificationRequest(MatchId matchId, ReadOnlyMemory<byte> encryptedPayload)
        {
            MatchId = matchId;
            EncryptedPayload = encryptedPayload;
        }

        /// <summary>Match scope the credential is being presented for.</summary>
        public MatchId MatchId { get; }

        /// <summary>Encrypted credential bytes; opaque to Host and never persisted.</summary>
        public ReadOnlyMemory<byte> EncryptedPayload { get; }

        /// <summary>
        /// True only when the request has a valid match scope and a non-empty credential payload.
        /// A default-initialized request is not well-formed.
        /// </summary>
        public bool IsWellFormed => MatchId.IsValid && !EncryptedPayload.IsEmpty;
    }

    /// <summary>Authentication decision. A denied result never carries a usable identity.</summary>
    public readonly struct CredentialVerificationResult
    {
        public CredentialVerificationResult(bool isAuthenticated, ActorId actor, string? failureReason)
        {
            if (isAuthenticated)
            {
                if (!actor.IsValid)
                    throw new ArgumentException("An authenticated result requires a valid server-assigned actor.", nameof(actor));
                if (failureReason is not null)
                    throw new ArgumentException("An authenticated result cannot carry a failure reason.", nameof(failureReason));
            }
            else
            {
                if (actor.IsValid)
                    throw new ArgumentException("A denied result cannot carry a usable actor identity.", nameof(actor));
                if (string.IsNullOrWhiteSpace(failureReason))
                    throw new ArgumentException("A denied result requires a stable failure category.", nameof(failureReason));
            }

            IsAuthenticated = isAuthenticated;
            Actor = actor;
            FailureReason = failureReason;
        }

        public bool IsAuthenticated { get; }

        /// <summary>
        /// True only when the result satisfies the authentication/denial invariants.
        /// A default-initialized struct is not a well-formed result and must be rejected.
        /// </summary>
        public bool IsWellFormed =>
            IsAuthenticated
                ? Actor.IsValid && FailureReason is null
                : !Actor.IsValid && !string.IsNullOrWhiteSpace(FailureReason);

        /// <summary>Server-assigned actor identity. Always invalid (zero) when denied.</summary>
        public ActorId Actor { get; }

        /// <summary>Stable denial category, or null when authenticated. Must not embed credential material.</summary>
        public string? FailureReason { get; }
    }

    /// <summary>
    /// Closed-by-default verifier (ADR-111): denies every presentation. Used when no real
    /// credential provider is configured; guarantees fail-closed behavior until an explicit
    /// provider is wired by a future ingress integration.
    /// </summary>
    public sealed class DenyAllCredentialVerifier : ICredentialVerifier
    {
        public const string DenialReason = "credential-provider-not-configured";

        public CredentialVerificationResult Verify(in CredentialVerificationRequest request)
        {
            return new CredentialVerificationResult(false, default, DenialReason);
        }
    }
}
