namespace CostOfStaying.Server.Runtime.Tests
{
    using System;
    using NUnit.Framework;

    [TestFixture]
    public sealed class SessionCommandRateLimiterTests
    {
        [Test]
        public void Constructor_RejectsInvalidConfiguration()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SessionCommandRateLimiter<string>(0, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SessionCommandRateLimiter<string>(1, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SessionCommandRateLimiter<string>(1, 1, double.PositiveInfinity));
        }

        [Test]
        public void TryConsume_EnforcesBurstAndRefillRate()
        {
            var clock = new ManualTimeProvider();
            var limiter = new SessionCommandRateLimiter<string>(2, 2, 1, clock);

            Assert.That(limiter.TryConsume("session-a"), Is.EqualTo(RateLimitResult.Allowed));
            Assert.That(limiter.TryConsume("session-a"), Is.EqualTo(RateLimitResult.Allowed));
            Assert.That(limiter.TryConsume("session-a"), Is.EqualTo(RateLimitResult.RateLimited));

            clock.Advance(TimeSpan.FromSeconds(1));
            Assert.That(limiter.TryConsume("session-a"), Is.EqualTo(RateLimitResult.Allowed));
        }

        [Test]
        public void TryConsume_FailsClosedAtTrackingCapacityUntilSessionIsRemoved()
        {
            var limiter = new SessionCommandRateLimiter<string>(1, 1, 1);

            Assert.That(limiter.TryConsume("session-a"), Is.EqualTo(RateLimitResult.Allowed));
            Assert.That(limiter.TryConsume("session-b"), Is.EqualTo(RateLimitResult.CapacityExceeded));
            Assert.That(limiter.TrackedSessionCount, Is.EqualTo(1));

            Assert.That(limiter.RemoveSession("session-a"), Is.True);
            Assert.That(limiter.TryConsume("session-b"), Is.EqualTo(RateLimitResult.Allowed));
            Assert.That(limiter.TrackedSessionCount, Is.EqualTo(1));
        }

        [Test]
        public void TryConsume_RejectsInvalidTokenCost()
        {
            var limiter = new SessionCommandRateLimiter<string>(1, 2, 1);

            Assert.Throws<ArgumentOutOfRangeException>(() => limiter.TryConsume("session-a", 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => limiter.TryConsume("session-a", 3));
        }

        private sealed class ManualTimeProvider : TimeProvider
        {
            private long _timestamp;

            public override long TimestampFrequency => TimeSpan.TicksPerSecond;

            public override long GetTimestamp() => _timestamp;

            public void Advance(TimeSpan elapsed)
            {
                _timestamp += elapsed.Ticks;
            }
        }
    }
}
