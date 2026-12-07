namespace CostOfStaying.Server.Runtime.Tests;

using CostOfStaying.Core.Domain;
using NUnit.Framework;

[TestFixture]
public sealed class UntrustedIngressHardeningTests
{
    [Test]
    public void TryPost_RejectsOversizedFramesDecodedPayloadsAndRateFloods()
    {
        var budget = new ServerResourceBudget(2, 4, 2, 8);
        var mailboxes = new MatchMailboxRegistry<MatchId, string>(2, 2, budget);
        var limits = new IngressPayloadLimits(maximumFrameBytes: 256, maximumDecodedPayloadBytes: 512);
        var rateLimiter = new SessionCommandRateLimiter<SessionId>(
            maximumTrackedSessions: 4,
            bucketCapacity: 2,
            tokensPerSecond: 0.000001
        );
        var ingress = new MatchCommandIngress<MatchId, SessionId, string>(mailboxes, limits, rateLimiter);
        var matchId = new MatchId(10);
        var sessionId = new SessionId(99);
        Assert.That(mailboxes.TryCreate(matchId, out _), Is.True);

        Assert.That(ingress.TryPost(matchId, sessionId, 300, 100, "oversized-frame"), Is.EqualTo(CommandIngressResult.FrameTooLarge));
        Assert.That(ingress.TryPost(matchId, sessionId, 100, 600, "oversized-decoded-payload"), Is.EqualTo(CommandIngressResult.DecodedPayloadTooLarge));
        Assert.That(ingress.TryPost(matchId, sessionId, 64, 64, "cmd-1"), Is.EqualTo(CommandIngressResult.Accepted));
        Assert.That(ingress.TryPost(matchId, sessionId, 64, 64, "cmd-2"), Is.EqualTo(CommandIngressResult.Accepted));
        Assert.That(ingress.TryPost(matchId, sessionId, 64, 64, "cmd-3"), Is.EqualTo(CommandIngressResult.RateLimited));
    }
}
