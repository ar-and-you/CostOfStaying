namespace CostOfStaying.Server.Runtime.Tests
{
    using System;
    using NUnit.Framework;

    [TestFixture]
    public sealed class IngressPayloadLimitsTests
    {
        [Test]
        public void Constructor_RejectsNonPositiveLimits()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new IngressPayloadLimits(0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new IngressPayloadLimits(1, 0));
        }

        [Test]
        public void AllowsFrameLength_EnforcesInclusiveConfiguredBoundary()
        {
            var limits = new IngressPayloadLimits(1024, 4096);

            Assert.That(limits.AllowsFrameLength(0), Is.True);
            Assert.That(limits.AllowsFrameLength(1024), Is.True);
            Assert.That(limits.AllowsFrameLength(1025), Is.False);
            Assert.That(limits.AllowsFrameLength(-1), Is.False);
        }

        [Test]
        public void AllowsDecodedPayloadLength_EnforcesExpandedPayloadBoundary()
        {
            var limits = new IngressPayloadLimits(1024, 4096);

            Assert.That(limits.AllowsDecodedPayloadLength(4096), Is.True);
            Assert.That(limits.AllowsDecodedPayloadLength(4097), Is.False);
            Assert.That(limits.AllowsDecodedPayloadLength(-1), Is.False);
        }
    }
}
