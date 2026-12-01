namespace CostOfStaying.Server.Runtime.Tests
{
    using System;
    using System.Collections.Concurrent;
    using System.Threading.Tasks;
    using NUnit.Framework;

    [TestFixture]
    public sealed class ServerResourceBudgetTests
    {
        [Test]
        public void Constructor_RejectsNonPositiveLimits()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ServerResourceBudget(0, 1, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ServerResourceBudget(1, 0, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ServerResourceBudget(1, 1, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ServerResourceBudget(1, 1, 1, 0));
        }

        [Test]
        public void Acquisition_EnforcesEachIndependentAggregateLimit()
        {
            var budget = new ServerResourceBudget(1, 2, 1, 3);

            Assert.That(budget.TryAcquireConnection(out var connection), Is.True);
            Assert.That(budget.TryAcquireConnection(out var rejectedConnection), Is.False);
            Assert.That(rejectedConnection, Is.Null);

            Assert.That(budget.TryAcquireSession(out var session1), Is.True);
            Assert.That(budget.TryAcquireSession(out var session2), Is.True);
            Assert.That(budget.TryAcquireSession(out _), Is.False);

            Assert.That(budget.TryAcquireMatch(out var match), Is.True);
            Assert.That(budget.TryAcquireMatch(out _), Is.False);

            Assert.That(budget.TryAcquirePendingCommand(out var command1), Is.True);
            Assert.That(budget.TryAcquirePendingCommand(out var command2), Is.True);
            Assert.That(budget.TryAcquirePendingCommand(out var command3), Is.True);
            Assert.That(budget.TryAcquirePendingCommand(out _), Is.False);

            connection!.Dispose();
            session1!.Dispose();
            session2!.Dispose();
            match!.Dispose();
            command1!.Dispose();
            command2!.Dispose();
            command3!.Dispose();

            Assert.That(budget.ActiveConnections, Is.Zero);
            Assert.That(budget.ActiveSessions, Is.Zero);
            Assert.That(budget.ActiveMatches, Is.Zero);
            Assert.That(budget.PendingCommands, Is.Zero);
        }

        [Test]
        public void Lease_DisposalIsIdempotent_AndCapacityCanBeReused()
        {
            var budget = new ServerResourceBudget(1, 1, 1, 1);
            Assert.That(budget.TryAcquireSession(out var lease), Is.True);

            lease!.Dispose();
            lease.Dispose();

            Assert.That(budget.ActiveSessions, Is.Zero);
            Assert.That(budget.TryAcquireSession(out var replacement), Is.True);
            replacement!.Dispose();
        }

        [Test]
        public void ConcurrentAcquisition_NeverExceedsConfiguredLimit()
        {
            const int limit = 8;
            var budget = new ServerResourceBudget(1, 1, 1, limit);
            var leases = new ConcurrentBag<ServerResourceBudget.ResourceLease>();
            int accepted = 0;

            Parallel.For(0, 1000, _ =>
            {
                if (budget.TryAcquirePendingCommand(out var lease))
                {
                    System.Threading.Interlocked.Increment(ref accepted);
                    leases.Add(lease!);
                }
            });

            Assert.That(accepted, Is.EqualTo(limit));
            Assert.That(budget.PendingCommands, Is.EqualTo(limit));

            foreach (var lease in leases)
                lease.Dispose();

            Assert.That(budget.PendingCommands, Is.Zero);
        }
    }
}
