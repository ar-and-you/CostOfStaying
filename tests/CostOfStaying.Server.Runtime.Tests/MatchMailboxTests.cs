namespace CostOfStaying.Server.Runtime.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using NUnit.Framework;

    [TestFixture]
    public sealed class MatchMailboxTests
    {
        [Test]
        public void Constructor_RejectsNonPositiveCapacity()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MatchMailbox<int>(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MatchMailbox<int>(-1));
        }

        [Test]
        public async Task TryPost_RejectsWhenFull_AndAcceptsAfterConsumerReads()
        {
            var mailbox = new MatchMailbox<int>(1);
            var entered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var received = new List<int>();

            Assert.That(mailbox.TryPost(1), Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That(mailbox.TryPost(2), Is.EqualTo(MailboxPostResult.Full));

            Task runner = mailbox.RunAsync(async (message, _) =>
            {
                received.Add(message);
                entered.TrySetResult(true);
                await release.Task.ConfigureAwait(false);
            });

            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.That(mailbox.TryPost(2), Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That(mailbox.TryPost(3), Is.EqualTo(MailboxPostResult.Full));

            Assert.That(mailbox.Complete(), Is.True);
            release.TrySetResult(true);
            await runner.WaitAsync(TimeSpan.FromSeconds(5));
            await mailbox.ConsumerStopped.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.That(mailbox.IsConsumerStarted, Is.True);
            Assert.That(received, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(mailbox.TryPost(4), Is.EqualTo(MailboxPostResult.Completed));
        }

        [Test]
        public async Task RunAsync_DeliversFifoAndNeverRunsHandlersConcurrently()
        {
            var mailbox = new MatchMailbox<int>(3);
            var received = new List<int>();
            int activeHandlers = 0;
            int maximumActiveHandlers = 0;

            Assert.That(mailbox.TryPost(1), Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That(mailbox.TryPost(2), Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That(mailbox.TryPost(3), Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That(mailbox.Complete(), Is.True);

            await mailbox.RunAsync(async (message, cancellationToken) =>
            {
                int active = Interlocked.Increment(ref activeHandlers);
                UpdateMaximum(ref maximumActiveHandlers, active);
                await Task.Yield();
                received.Add(message);
                Interlocked.Decrement(ref activeHandlers);
            }).WaitAsync(TimeSpan.FromSeconds(5));

            Assert.That(received, Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(maximumActiveHandlers, Is.EqualTo(1));
        }

        [Test]
        public async Task RunAsync_RejectsASecondConsumer()
        {
            var mailbox = new MatchMailbox<int>(1);
            Task first = mailbox.RunAsync((_, _) => ValueTask.CompletedTask);

            Assert.Throws<InvalidOperationException>(
                () => mailbox.RunAsync((_, _) => ValueTask.CompletedTask));

            Assert.That(mailbox.Complete(), Is.True);
            await first.WaitAsync(TimeSpan.FromSeconds(5));
        }

        [Test]
        public async Task RunAsync_CancellationClosesMailboxAndReleasesQueuedMessages()
        {
            var budget = new ServerResourceBudget(1, 1, 1, 2);
            var mailbox = new MatchMailbox<int>(2, budget);
            var entered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var abandoned = new List<(int Message, Exception Reason)>();
            using var cancellation = new CancellationTokenSource();

            Assert.That(mailbox.TryPost(1), Is.EqualTo(MailboxPostResult.Accepted));

            Task runner = mailbox.RunAsync(
                async (_, token) =>
                {
                    entered.TrySetResult(true);
                    await Task.Delay(Timeout.Infinite, token).ConfigureAwait(false);
                },
                (message, reason) => abandoned.Add((message, reason)),
                cancellation.Token);

            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.That(mailbox.TryPost(2), Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That(mailbox.PendingCount, Is.EqualTo(1));
            Assert.That(budget.PendingCommands, Is.EqualTo(1));

            cancellation.Cancel();
            await Assert.ThrowsAsync<TaskCanceledException>(async () => await runner);
            await mailbox.ConsumerStopped.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.That(mailbox.PendingCount, Is.Zero);
            Assert.That(budget.PendingCommands, Is.Zero);
            Assert.That(abandoned, Has.Count.EqualTo(1));
            Assert.That(abandoned[0].Message, Is.EqualTo(2));
            Assert.That(abandoned[0].Reason, Is.TypeOf<TaskCanceledException>());
            Assert.That(mailbox.TryPost(3), Is.EqualTo(MailboxPostResult.Completed));
        }

        [Test]
        public void Complete_IsIdempotent_AndRejectsFurtherPosts()
        {
            var mailbox = new MatchMailbox<int>(2);

            Assert.That(mailbox.Complete(), Is.True);
            Assert.That(mailbox.Complete(), Is.False);
            Assert.That(mailbox.TryPost(1), Is.EqualTo(MailboxPostResult.Completed));
        }

        [Test]
        public async Task TryPost_EnforcesGlobalPendingCommandBudgetAcrossMailboxes()
        {
            var budget = new ServerResourceBudget(10, 10, 10, 1);
            var first = new MatchMailbox<int>(2, budget);
            var second = new MatchMailbox<int>(2, budget);

            Assert.That(first.TryPost(1), Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That(second.TryPost(2), Is.EqualTo(MailboxPostResult.ResourceLimit));
            Assert.That(budget.PendingCommands, Is.EqualTo(1));
            Assert.That(first.Complete(), Is.True);

            Task runner = first.RunAsync((_, _) => ValueTask.CompletedTask);
            await runner.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.That(budget.PendingCommands, Is.Zero);
            Assert.That(second.TryPost(3), Is.EqualTo(MailboxPostResult.Accepted));
        }

        [Test]
        public async Task RunAsync_HandlerFaultReleasesQueuedCommandLeases()
        {
            var budget = new ServerResourceBudget(1, 1, 1, 2);
            var mailbox = new MatchMailbox<int>(2, budget);
            var entered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var fail = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var abandoned = new List<(int Message, Exception Reason)>();

            Task runner = mailbox.RunAsync(
                async (_, _) =>
                {
                    entered.TrySetResult(true);
                    await fail.Task.ConfigureAwait(false);
                    throw new InvalidOperationException("handler failed");
                },
                (message, reason) => abandoned.Add((message, reason)));

            Assert.That(mailbox.TryPost(1), Is.EqualTo(MailboxPostResult.Accepted));
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.That(mailbox.TryPost(2), Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That(budget.PendingCommands, Is.EqualTo(1));

            fail.TrySetResult(true);
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await runner);
            Assert.That(budget.PendingCommands, Is.Zero);
            Assert.That(mailbox.PendingCount, Is.Zero);
            Assert.That(abandoned, Has.Count.EqualTo(1));
            Assert.That(abandoned[0].Message, Is.EqualTo(2));
            Assert.That(abandoned[0].Reason, Is.TypeOf<InvalidOperationException>());
        }

        private static void UpdateMaximum(ref int maximum, int value)
        {
            int current;
            do
            {
                current = Volatile.Read(ref maximum);
                if (current >= value)
                    return;
            }
            while (Interlocked.CompareExchange(ref maximum, value, current) != current);
        }
    }
}
