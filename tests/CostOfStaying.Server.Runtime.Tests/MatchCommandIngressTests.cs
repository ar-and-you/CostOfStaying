namespace CostOfStaying.Server.Runtime.Tests
{
    using NUnit.Framework;

    [TestFixture]
    public sealed class MatchCommandIngressTests
    {
        [Test]
        public void TryPost_RejectsUnavailableMatchBeforeConsumingRateLimitToken()
        {
            var registry = new MatchMailboxRegistry<string, int>(1, 1);
            var limits = new IngressPayloadLimits(100, 200);
            var rate = new SessionCommandRateLimiter<string>(1, 1, 1);
            var ingress = new MatchCommandIngress<string, string, int>(registry, limits, rate);

            Assert.That(ingress.TryPost("missing", "session-a", 10, 10, 1),
                Is.EqualTo(CommandIngressResult.MatchUnavailable));
            Assert.That(rate.TryConsume("session-a"), Is.EqualTo(RateLimitResult.Allowed));
        }

        [Test]
        public void TryPost_RejectsFrameAndDecodedPayloadBeforeRateConsumption()
        {
            var registry = new MatchMailboxRegistry<string, int>(1, 2);
            Assert.That(registry.TryCreate("match-a", out _), Is.True);
            var limits = new IngressPayloadLimits(100, 200);
            var rate = new SessionCommandRateLimiter<string>(1, 1, 1);
            var ingress = new MatchCommandIngress<string, string, int>(registry, limits, rate);

            Assert.That(ingress.TryPost("match-a", "session-a", 101, 10, 1),
                Is.EqualTo(CommandIngressResult.FrameTooLarge));
            Assert.That(ingress.TryPost("match-a", "session-a", 10, 201, 1),
                Is.EqualTo(CommandIngressResult.DecodedPayloadTooLarge));
            Assert.That(rate.TryConsume("session-a"), Is.EqualTo(RateLimitResult.Allowed));
        }

        [Test]
        public void TryPost_ConsumesRateBudgetAndMapsMailboxBackpressure()
        {
            var registry = new MatchMailboxRegistry<string, int>(1, 1);
            Assert.That(registry.TryCreate("match-a", out MatchMailbox<int>? mailbox), Is.True);
            var limits = new IngressPayloadLimits(100, 200);
            var rate = new SessionCommandRateLimiter<string>(1, 1, 1);
            var ingress = new MatchCommandIngress<string, string, int>(registry, limits, rate);

            Assert.That(ingress.TryPost("match-a", "session-a", 10, 10, 1),
                Is.EqualTo(CommandIngressResult.Accepted));
            Assert.That(ingress.TryPost("match-a", "session-a", 10, 10, 2),
                Is.EqualTo(CommandIngressResult.RateLimited));
            Assert.That(mailbox!.TryPost(3), Is.EqualTo(MailboxPostResult.Full));
        }

        [Test]
        public void TryPost_MapsGlobalPendingCommandBudgetExhaustion()
        {
            var budget = new ServerResourceBudget(1, 1, 1, 1);
            var registry = new MatchMailboxRegistry<string, int>(1, 2, budget);
            Assert.That(registry.TryCreate("match-a", out _), Is.True);
            var ingress = new MatchCommandIngress<string, string, int>(
                registry,
                new IngressPayloadLimits(100, 200),
                new SessionCommandRateLimiter<string>(2, 2, 1));

            Assert.That(ingress.TryPost("match-a", "session-a", 10, 10, 1),
                Is.EqualTo(CommandIngressResult.Accepted));
            Assert.That(ingress.TryPost("match-a", "session-b", 10, 10, 2),
                Is.EqualTo(CommandIngressResult.PendingCommandBudgetExceeded));
        }
    }
}
