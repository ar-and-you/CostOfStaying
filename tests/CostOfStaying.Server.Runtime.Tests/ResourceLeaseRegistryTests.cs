namespace CostOfStaying.Server.Runtime.Tests
{
    using System;
    using System.Threading.Tasks;
    using NUnit.Framework;

    [TestFixture]
    public sealed class ResourceLeaseRegistryTests
    {
        [Test]
        public void TryAcquire_EnforcesUniqueKeysAndUnderlyingBudget()
        {
            var budget = new ServerResourceBudget(2, 1, 1, 1);
            var sessions = new ResourceLeaseRegistry<string>(() =>
                budget.TryAcquireSession(out ServerResourceBudget.ResourceLease? lease) ? lease : null);

            Assert.That(sessions.TryAcquire("session-a"), Is.True);
            Assert.That(sessions.TryAcquire("session-a"), Is.False);
            Assert.That(sessions.TryAcquire("session-b"), Is.False);
            Assert.That(sessions.Count, Is.EqualTo(1));
            Assert.That(budget.ActiveSessions, Is.EqualTo(1));

            Assert.That(sessions.Release("session-a"), Is.True);
            Assert.That(sessions.Release("session-a"), Is.False);
            Assert.That(budget.ActiveSessions, Is.Zero);
            Assert.That(sessions.TryAcquire("session-b"), Is.True);
        }

        [Test]
        public void Dispose_ReleasesAllLeasesAndRejectsFutureAcquisitions()
        {
            var budget = new ServerResourceBudget(2, 2, 1, 1);
            var registry = new ResourceLeaseRegistry<int>(() =>
                budget.TryAcquireConnection(out ServerResourceBudget.ResourceLease? lease) ? lease : null);

            Assert.That(registry.TryAcquire(1), Is.True);
            Assert.That(registry.TryAcquire(2), Is.True);
            Assert.That(budget.ActiveConnections, Is.EqualTo(2));

            registry.Dispose();
            registry.Dispose();

            Assert.That(registry.Count, Is.Zero);
            Assert.That(budget.ActiveConnections, Is.Zero);
            Assert.That(registry.TryAcquire(3), Is.False);
        }

        [Test]
        public void ConcurrentAcquisition_DoesNotCreateDuplicateLeases()
        {
            var budget = new ServerResourceBudget(1, 100, 1, 1);
            var registry = new ResourceLeaseRegistry<int>(() =>
                budget.TryAcquireSession(out ServerResourceBudget.ResourceLease? lease) ? lease : null);
            int accepted = 0;

            Parallel.For(0, 1000, _ =>
            {
                if (registry.TryAcquire(42))
                    System.Threading.Interlocked.Increment(ref accepted);
            });

            Assert.That(accepted, Is.EqualTo(1));
            Assert.That(registry.Count, Is.EqualTo(1));
            Assert.That(budget.ActiveSessions, Is.EqualTo(1));
        }
    }
}
