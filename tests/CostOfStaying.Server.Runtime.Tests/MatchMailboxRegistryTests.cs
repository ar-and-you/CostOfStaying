namespace CostOfStaying.Server.Runtime.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using NUnit.Framework;

    [TestFixture]
    public sealed class MatchMailboxRegistryTests
    {
        [Test]
        public void Constructor_RejectsNonPositiveLimits()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MatchMailboxRegistry<string, int>(0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MatchMailboxRegistry<string, int>(1, 0));
        }

        [Test]
        public void TryCreate_EnforcesUniqueKeysAndMaximumActiveMatches()
        {
            var registry = new MatchMailboxRegistry<string, int>(1, 2);

            Assert.That(registry.TryCreate("match-a", out MatchMailbox<int>? first), Is.True);
            Assert.That(first, Is.Not.Null);
            Assert.That(registry.Count, Is.EqualTo(1));
            Assert.That(registry.TryCreate("match-a", out _), Is.False);
            Assert.That(registry.TryCreate("match-b", out _), Is.False);
            Assert.That(registry.TryGet("match-a", out MatchMailbox<int>? found), Is.True);
            Assert.That(found, Is.SameAs(first));
        }

        [Test]
        public async Task TryRemoveAsync_RetainsCapacityUntilAcceptedMessagesDrain()
        {
            var registry = new MatchMailboxRegistry<string, int>(1, 2);
            Assert.That(registry.TryCreate("match-a", out MatchMailbox<int>? mailbox), Is.True);
            Assert.That(mailbox, Is.Not.Null);

            Assert.That(await registry.TryRemoveAsync("match-a"), Is.False,
                "A mailbox without a running consumer cannot be retired safely.");

            var entered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var received = new List<int>();

            Task runner = mailbox!.RunAsync(async (message, _) =>
            {
                received.Add(message);
                if (message == 1)
                {
                    entered.TrySetResult(true);
                    await release.Task.ConfigureAwait(false);
                }
            });

            Assert.That(mailbox.TryPost(1), Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That(mailbox.TryPost(2), Is.EqualTo(MailboxPostResult.Accepted));
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));

            Task<bool> removal = registry.TryRemoveAsync("match-a");
            Assert.That(registry.Count, Is.EqualTo(1));
            Assert.That(registry.TryCreate("match-b", out _), Is.False,
                "A draining mailbox must continue consuming the active-match budget.");
            Assert.That(mailbox.TryPost(3), Is.EqualTo(MailboxPostResult.Completed));

            release.TrySetResult(true);
            await runner.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.That(await removal.WaitAsync(TimeSpan.FromSeconds(5)), Is.True);

            Assert.That(received, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(registry.Count, Is.Zero);
            Assert.That(registry.TryGet("match-a", out _), Is.False);
            Assert.That(registry.TryCreate("match-b", out _), Is.True);
        }

        [Test]
        public async Task TryRemoveAsync_CancellationLeavesRetiringMailboxRegistered()
        {
            var registry = new MatchMailboxRegistry<string, int>(1, 1);
            Assert.That(registry.TryCreate("match-a", out MatchMailbox<int>? mailbox), Is.True);

            var entered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            Task runner = mailbox!.RunAsync(async (_, _) =>
            {
                entered.TrySetResult(true);
                await release.Task.ConfigureAwait(false);
            });

            Assert.That(mailbox.TryPost(1), Is.EqualTo(MailboxPostResult.Accepted));
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));

            using var cancellation = new CancellationTokenSource();
            Task<bool> removal = registry.TryRemoveAsync("match-a", cancellation.Token);
            cancellation.Cancel();
            await Assert.ThrowsAsync<TaskCanceledException>(async () => await removal);

            Assert.That(registry.Count, Is.EqualTo(1));
            Assert.That(registry.TryCreate("match-b", out _), Is.False);

            release.TrySetResult(true);
            await runner.WaitAsync(TimeSpan.FromSeconds(5));

            DateTime deadline = DateTime.UtcNow.AddSeconds(5);
            while (registry.Count != 0 && DateTime.UtcNow < deadline)
                await Task.Delay(10);

            Assert.That(registry.Count, Is.Zero,
                "Registry cleanup must finish independently after the caller cancels its wait.");
        }

        [Test]
        public async Task TryRetire_CanBeRequestedFromOwnHandlerWithoutDeadlock()
        {
            var registry = new MatchMailboxRegistry<string, int>(1, 1);
            Assert.That(registry.TryCreate("match-a", out MatchMailbox<int>? mailbox), Is.True);

            var retirementRequested = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            Task runner = mailbox!.RunAsync((_, _) =>
            {
                retirementRequested.TrySetResult(registry.TryRetire("match-a"));
                return ValueTask.CompletedTask;
            });

            Assert.That(mailbox.TryPost(1), Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That(await retirementRequested.Task.WaitAsync(TimeSpan.FromSeconds(5)), Is.True);
            await runner.WaitAsync(TimeSpan.FromSeconds(5));

            DateTime deadline = DateTime.UtcNow.AddSeconds(5);
            while (registry.Count != 0 && DateTime.UtcNow < deadline)
                await Task.Delay(10);

            Assert.That(registry.Count, Is.Zero);
            Assert.That(registry.TryCreate("match-b", out _), Is.True);
        }

        [Test]
        public async Task TryCreate_HoldsGlobalMatchLeaseUntilConsumerStopsAndRetirementCompletes()
        {
            var budget = new ServerResourceBudget(10, 10, 1, 1);
            var registry = new MatchMailboxRegistry<string, int>(10, 2, budget);

            Assert.That(registry.TryCreate("match-a", out MatchMailbox<int>? mailbox), Is.True);
            Assert.That(budget.ActiveMatches, Is.EqualTo(1));
            Assert.That(registry.TryCreate("match-b", out _), Is.False);
            Assert.That(mailbox!.TryPost(1), Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That(mailbox.TryPost(2), Is.EqualTo(MailboxPostResult.ResourceLimit));

            Task runner = mailbox.RunAsync((_, _) => ValueTask.CompletedTask);
            Assert.That(registry.TryRetire("match-a"), Is.True);
            await runner.WaitAsync(TimeSpan.FromSeconds(5));

            DateTime deadline = DateTime.UtcNow.AddSeconds(5);
            while (budget.ActiveMatches != 0 && DateTime.UtcNow < deadline)
                await Task.Delay(10);

            Assert.That(budget.ActiveMatches, Is.Zero);
            Assert.That(registry.Count, Is.Zero);
            Assert.That(registry.TryCreate("match-b", out _), Is.True);
            Assert.That(budget.ActiveMatches, Is.EqualTo(1));
        }
    }
}
