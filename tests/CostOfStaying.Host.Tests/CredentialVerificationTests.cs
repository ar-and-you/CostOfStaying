namespace CostOfStaying.Host.Tests;

using System;
using CostOfStaying.Core.Domain;
using NUnit.Framework;

[TestFixture]
public sealed class CredentialVerificationTests
{
    [Test]
    public void DenyAllCredentialVerifier_DeniesAnyPayload()
    {
        var verifier = new DenyAllCredentialVerifier();
        var request = new CredentialVerificationRequest(
            new MatchId(42),
            new byte[] { 0xDE, 0xAD, 0xBE, 0xEF });

        Assert.That(request.IsWellFormed, Is.True);

        var result = verifier.Verify(request);

        Assert.That(result.IsAuthenticated, Is.False);
        Assert.That(result.IsWellFormed, Is.True);
        Assert.That(result.Actor.IsValid, Is.False);
        Assert.That(result.FailureReason, Is.EqualTo(DenyAllCredentialVerifier.DenialReason));
    }

    [Test]
    public void DenyAllCredentialVerifier_DeniesInvalidMatchAndEmptyPayload()
    {
        var verifier = new DenyAllCredentialVerifier();
        var request = new CredentialVerificationRequest(default, ReadOnlyMemory<byte>.Empty);

        Assert.That(request.IsWellFormed, Is.False);

        var result = verifier.Verify(request);

        Assert.That(result.IsAuthenticated, Is.False);
        Assert.That(result.IsWellFormed, Is.True);
        Assert.That(result.Actor.Value, Is.EqualTo(0UL));
        Assert.That(result.FailureReason, Is.Not.Null.And.Not.Empty);
    }

    [Test]
    public void DenyAllCredentialVerifier_FailureReasonDoesNotEmbedPayload()
    {
        var verifier = new DenyAllCredentialVerifier();
        var payload = new byte[] { 0x01, 0x02, 0x03 };
        var request = new CredentialVerificationRequest(new MatchId(7), payload);

        var result = verifier.Verify(request);

        Assert.That(result.FailureReason, Is.Not.Contains("010203"));
    }

    [Test]
    public void AuthenticatedResult_CarriesActorAndNoReason()
    {
        var authenticated = new CredentialVerificationResult(true, new ActorId(9), null);
        var denied = new CredentialVerificationResult(false, default, "denied");

        Assert.That(authenticated.IsWellFormed, Is.True);
        Assert.That(authenticated.Actor.IsValid, Is.True);
        Assert.That(authenticated.FailureReason, Is.Null);
        Assert.That(denied.IsWellFormed, Is.True);
        Assert.That(denied.Actor.IsValid, Is.False);
    }

    [Test]
    public void CredentialVerificationResult_RejectsAuthenticatedResultWithoutActor()
    {
        Assert.Throws<ArgumentException>(() =>
        {
            _ = new CredentialVerificationResult(true, default, null);
        });
    }

    [Test]
    public void CredentialVerificationResult_RejectsAuthenticatedResultWithFailureReason()
    {
        Assert.Throws<ArgumentException>(() =>
        {
            _ = new CredentialVerificationResult(true, new ActorId(9), "denied");
        });
    }

    [Test]
    public void CredentialVerificationResult_RejectsDeniedResultWithActor()
    {
        Assert.Throws<ArgumentException>(() =>
        {
            _ = new CredentialVerificationResult(false, new ActorId(9), "denied");
        });
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void CredentialVerificationResult_RejectsDeniedResultWithoutStableReason(string? reason)
    {
        Assert.Throws<ArgumentException>(() =>
        {
            _ = new CredentialVerificationResult(false, default, reason);
        });
    }

    [Test]
    public void DefaultCredentialVerificationResult_IsNotWellFormedAndRemainsDenied()
    {
        CredentialVerificationResult result = default;

        Assert.That(result.IsAuthenticated, Is.False);
        Assert.That(result.IsWellFormed, Is.False);
        Assert.That(result.Actor.IsValid, Is.False);
    }

    [Test]
    public void DefaultCredentialVerificationRequest_IsNotWellFormed()
    {
        CredentialVerificationRequest request = default;

        Assert.That(request.IsWellFormed, Is.False);
    }
}
