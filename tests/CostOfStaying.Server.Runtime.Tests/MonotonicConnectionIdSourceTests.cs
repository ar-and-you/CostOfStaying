namespace CostOfStaying.Server.Runtime.Tests
{
    using System.Collections.Concurrent;
    using System.Linq;
    using System.Threading.Tasks;
    using NUnit.Framework;

    [TestFixture]
    public sealed class MonotonicConnectionIdSourceTests
    {
        [Test]
        public void TryIssue_StartsAtOneAndNeverIssuesZero()
        {
            var source = new MonotonicConnectionIdSource();

            Assert.That(source.TryIssue(out ulong first), Is.True);
            Assert.That(source.TryIssue(out ulong second), Is.True);
            Assert.That(first, Is.EqualTo(1UL));
            Assert.That(second, Is.EqualTo(2UL));
            Assert.That(source.LastIssued, Is.EqualTo(2UL));
        }

        [Test]
        public void TryIssue_StopsAtUnsignedMaximumWithoutWrappingOrReusing()
        {
            var source = new MonotonicConnectionIdSource(ulong.MaxValue - 1);

            Assert.That(source.TryIssue(out ulong last), Is.True);
            Assert.That(last, Is.EqualTo(ulong.MaxValue));
            Assert.That(source.TryIssue(out ulong exhausted), Is.False);
            Assert.That(exhausted, Is.Zero);
            Assert.That(source.LastIssued, Is.EqualTo(ulong.MaxValue));
        }

        [Test]
        public void TryIssue_IsUniqueUnderConcurrentAllocation()
        {
            var source = new MonotonicConnectionIdSource();
            var issued = new ConcurrentBag<ulong>();

            Parallel.For(0, 10000, _ =>
            {
                if (source.TryIssue(out ulong value))
                    issued.Add(value);
            });

            Assert.That(issued.Count, Is.EqualTo(10000));
            Assert.That(issued, Is.All.GreaterThan(0UL));
            Assert.That(issued.Distinct().Count(), Is.EqualTo(10000));
            Assert.That(source.LastIssued, Is.EqualTo(10000UL));
        }
    }
}
