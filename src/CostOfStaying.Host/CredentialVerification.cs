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
    }

    /// <summary>Authentication decision. A denied result never carries a usable identity.</summary>
    public readonly struct CredentialVerificationResult
    {
        public CredentialVerificationResult(bool isAuthenticated, ActorId actor, string? failureReason)
        {
            IsAuthenticated = isAuthenticated;
            Actor = actor;
            FailureReason = failureReason;
        }

        public bool IsAuthenticated { get; }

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
