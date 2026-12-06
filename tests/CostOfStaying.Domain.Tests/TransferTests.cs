using NUnit.Framework;
using System;
using CostOfStaying.Domain;

namespace CostOfStaying.Domain.Tests
{
    [TestFixture]
    public class TransferTests
    {
        private static (Match match, ManualClock clock, Guid a, Guid b) SetupTwoPlayers()
        {
            var config = new MatchConfig
            {
                StartingVitality = 100,
                BaseDecayPerSecond = 0.1,
                CollapseDecayIncreasePerSecond = 0.02,
                CollapseIntervalSeconds = 1000, // avoid collapse interference
                CollapseIntervalThreeAliveSeconds = 1000,
                DebuffDurationSeconds = 30,
                DebuffDecayBonusPerSecond = 0.05,
                TransferCooldownSeconds = 5,
                MaxActiveDebuffs = 3,
                TransferRangeMeters = 2.0
            };
            var clock = new ManualClock(0);
            var match = new Match(Guid.NewGuid(), config, clock);
            var a = Guid.NewGuid();
            var b = Guid.NewGuid();
            match.AddPlayer(a);
            match.AddPlayer(b);
            match.Start();
            // Give A a debuff via manual injection for deterministic test
            match.Players[a].Debuffs.Add(new Debuff("test-debuff", 0.05, 30, true));
            return (match, clock, a, b);
        }

        [Test]
        public void Transfer_Moves_DeBuff_And_Increments_Betrayal()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            var result = match.TryTransfer(a, b, distanceMeters: 1.5, requestId: "req-1");
            Assert.That(result, Is.EqualTo(Match.TransferResult.Success));
            Assert.That(match.Players[a].Debuffs.Count, Is.EqualTo(0));
            Assert.That(match.Players[b].Debuffs.Count, Is.EqualTo(1));
            Assert.That(match.Players[b].Debuffs[0].Id, Is.EqualTo("test-debuff"));
            Assert.That(match.Players[a].BetrayalPoints, Is.EqualTo(1));
            Assert.That(match.Players[b].BetrayalPoints, Is.EqualTo(0));
        }

        [Test]
        public void Transfer_Preserves_Remaining_Duration()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            match.Players[a].Debuffs[0].RemainingSeconds = 12.5;
            var result = match.TryTransfer(a, b, 1.0, "req-2");
            Assert.That(result, Is.EqualTo(Match.TransferResult.Success));
            Assert.That(match.Players[a].Debuffs, Is.Empty);
            Assert.That(match.Players[b].Debuffs.Count, Is.EqualTo(1));
            Assert.That(match.Players[b].Debuffs[0].Id, Is.EqualTo("test-debuff"));
            Assert.That(match.Players[b].Debuffs[0].RemainingSeconds, Is.EqualTo(12.5).Within(1e-9));
        }

        [Test]
        public void Transfer_Fails_OutOfRange_Without_Gameplay_Mutation()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            var debCountA = match.Players[a].Debuffs.Count;
            var betrayalA = match.Players[a].BetrayalPoints;
            int eventsBefore = match.Events.Count;
            var result = match.TryTransfer(a, b, distanceMeters: 2.5, requestId: "req-3");
            Assert.That(result, Is.EqualTo(Match.TransferResult.RejectedOutOfRange));
            Assert.That(match.Players[a].Debuffs.Count, Is.EqualTo(debCountA));
            Assert.That(match.Players[a].BetrayalPoints, Is.EqualTo(betrayalA));
            Assert.That(match.Events.Count, Is.EqualTo(eventsBefore + 1));
            Assert.That(match.Events[match.Events.Count - 1].Kind, Is.EqualTo(DomainEventKind.TransferRejected));
        }

        [Test]
        public void Transfer_Fails_Cooldown_Without_Gameplay_Mutation()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            match.TryTransfer(a, b, 1.0, "req-4");
            // Give A another debuff
            match.Players[a].Debuffs.Add(new Debuff("second", 0.05, 30, true));
            // Immediate second attempt should fail cooldown
            int eventsBefore = match.Events.Count;
            var r2 = match.TryTransfer(a, b, 1.0, "req-5");
            Assert.That(r2, Is.EqualTo(Match.TransferResult.RejectedCooldown));
            Assert.That(match.Players[a].BetrayalPoints, Is.EqualTo(1)); // not incremented again
            Assert.That(match.Players[a].Debuffs.Count, Is.EqualTo(1)); // second debuff still there
            Assert.That(match.Events.Count, Is.EqualTo(eventsBefore + 1));
            Assert.That(match.Events[match.Events.Count - 1].Kind, Is.EqualTo(DomainEventKind.TransferRejected));
        }

        [Test]
        public void Transfer_Fails_TargetFull()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            // Fill target
            match.Players[b].Debuffs.Add(new Debuff("x1", 0.01, 10, true));
            match.Players[b].Debuffs.Add(new Debuff("x2", 0.01, 10, true));
            match.Players[b].Debuffs.Add(new Debuff("x3", 0.01, 10, true));
            int eventsBefore = match.Events.Count;
            int processedIdsBefore = match.ProcessedRequestIds.Count;
            var result = match.TryTransfer(a, b, 1.0, "req-6");
            Assert.That(result, Is.EqualTo(Match.TransferResult.RejectedTargetFull));
            Assert.That(match.Players[a].Debuffs.Count, Is.EqualTo(1));
            Assert.That(match.Players[a].Debuffs[0].Id, Is.EqualTo("test-debuff"));
            Assert.That(match.Players[b].Debuffs.Count, Is.EqualTo(3));
            Assert.That(match.Players[b].Debuffs[0].Id, Is.EqualTo("x1"));
            Assert.That(match.Players[b].Debuffs[1].Id, Is.EqualTo("x2"));
            Assert.That(match.Players[b].Debuffs[2].Id, Is.EqualTo("x3"));
            Assert.That(match.Players[a].BetrayalPoints, Is.EqualTo(0));
            Assert.That(match.ProcessedRequestIds.Count, Is.EqualTo(processedIdsBefore));
            Assert.That(match.Events.Count, Is.EqualTo(eventsBefore + 1));
            Assert.That(match.Events[match.Events.Count - 1].Kind, Is.EqualTo(DomainEventKind.TransferRejected));
        }

        [Test]
        public void Transfer_Fails_SelfTarget()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            var result = match.TryTransfer(a, a, 0, "req-7");
            Assert.That(result, Is.EqualTo(Match.TransferResult.RejectedSelfTarget));
        }

        [Test]
        public void Transfer_Fails_NoTransferableDebuff()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            // Replace with non-transferable
            match.Players[a].Debuffs.Clear();
            match.Players[a].Debuffs.Add(new Debuff("nt", 0.02, 10, false));
            var result = match.TryTransfer(a, b, 1.0, "req-8");
            Assert.That(result, Is.EqualTo(Match.TransferResult.RejectedNoDebuff));
        }

        [Test]
        public void Transfer_Idempotency_DuplicateRequestId_NoDoubleApply()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            var r1 = match.TryTransfer(a, b, 1.0, "dup-id");
            Assert.That(r1, Is.EqualTo(Match.TransferResult.Success));
            // Re-add a debuff to source to test duplicate should not re-apply
            match.Players[a].Debuffs.Add(new Debuff("again", 0.05, 30, true));
            var r2 = match.TryTransfer(a, b, 1.0, "dup-id");
            Assert.That(r2, Is.EqualTo(Match.TransferResult.RejectedDuplicateRequest));
            // Betrayal not double-counted beyond first success
            Assert.That(match.Players[a].BetrayalPoints, Is.EqualTo(1));
            // Second debuff still on source (not moved)
            Assert.That(match.Players[a].Debuffs.Count, Is.EqualTo(1));
        }

        [Test]
        public void Transfer_Rejects_Null_Empty_And_Tab_RequestIds_Without_SideEffects()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            string?[] invalidRequestIds = { null, string.Empty, "\t" };

            foreach (string? requestId in invalidRequestIds)
            {
                int sourceDebuffsBefore = match.Players[a].Debuffs.Count;
                int targetDebuffsBefore = match.Players[b].Debuffs.Count;
                int betrayalBefore = match.Players[a].BetrayalPoints;
                int processedIdsBefore = match.ProcessedRequestIds.Count;
                int eventsBefore = match.Events.Count;

                var result = match.TryTransfer(a, b, 1.0, requestId!);

                Assert.That(result, Is.EqualTo(Match.TransferResult.RejectedInvalidRequestId));
                Assert.That(match.Players[a].Debuffs.Count, Is.EqualTo(sourceDebuffsBefore));
                Assert.That(match.Players[b].Debuffs.Count, Is.EqualTo(targetDebuffsBefore));
                Assert.That(match.Players[a].BetrayalPoints, Is.EqualTo(betrayalBefore));
                Assert.That(match.ProcessedRequestIds.Count, Is.EqualTo(processedIdsBefore));
                Assert.That(match.Events.Count, Is.EqualTo(eventsBefore));
            }
        }

        [Test]
        public void ValidateTransfer_RejectionsDoNotChangeGameplayOrEventState()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            int sourceDebuffsBefore = match.Players[a].Debuffs.Count;
            int targetDebuffsBefore = match.Players[b].Debuffs.Count;
            int betrayalBefore = match.Players[a].BetrayalPoints;
            int processedIdsBefore = match.ProcessedRequestIds.Count;
            int eventsBefore = match.Events.Count;

            Assert.That(
                match.ValidateTransfer(a, b, 2.5, "validate-range"),
                Is.EqualTo(Match.TransferResult.RejectedOutOfRange));

            Assert.That(match.Players[a].Debuffs.Count, Is.EqualTo(sourceDebuffsBefore));
            Assert.That(match.Players[b].Debuffs.Count, Is.EqualTo(targetDebuffsBefore));
            Assert.That(match.Players[a].BetrayalPoints, Is.EqualTo(betrayalBefore));
            Assert.That(match.ProcessedRequestIds.Count, Is.EqualTo(processedIdsBefore));
            Assert.That(match.Events.Count, Is.EqualTo(eventsBefore));

            match.Players[a].Debuffs.Clear();
            sourceDebuffsBefore = match.Players[a].Debuffs.Count;
            Assert.That(
                match.ValidateTransfer(a, b, 1.0, "validate-no-debuff"),
                Is.EqualTo(Match.TransferResult.RejectedNoDebuff));
            Assert.That(match.Players[a].Debuffs.Count, Is.EqualTo(sourceDebuffsBefore));
            Assert.That(match.Players[b].Debuffs.Count, Is.EqualTo(targetDebuffsBefore));
            Assert.That(match.Players[a].BetrayalPoints, Is.EqualTo(betrayalBefore));
            Assert.That(match.ProcessedRequestIds.Count, Is.EqualTo(processedIdsBefore));
            Assert.That(match.Events.Count, Is.EqualTo(eventsBefore));
        }

        [Test]
        public void TryTransferWithoutRejectionEvents_RejectionLeavesStateAndEventsUnchanged()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            int sourceDebuffsBefore = match.Players[a].Debuffs.Count;
            int targetDebuffsBefore = match.Players[b].Debuffs.Count;
            int betrayalBefore = match.Players[a].BetrayalPoints;
            int processedIdsBefore = match.ProcessedRequestIds.Count;
            int eventsBefore = match.Events.Count;

            Assert.That(
                match.TryTransferWithoutRejectionEvents(a, b, 2.5, "host-rejected-range"),
                Is.EqualTo(Match.TransferResult.RejectedOutOfRange));

            Assert.That(match.Players[a].Debuffs.Count, Is.EqualTo(sourceDebuffsBefore));
            Assert.That(match.Players[b].Debuffs.Count, Is.EqualTo(targetDebuffsBefore));
            Assert.That(match.Players[a].BetrayalPoints, Is.EqualTo(betrayalBefore));
            Assert.That(match.ProcessedRequestIds.Count, Is.EqualTo(processedIdsBefore));
            Assert.That(match.Events.Count, Is.EqualTo(eventsBefore));

            // The legacy API retains its historical rejection-event behavior.
            Assert.That(
                match.TryTransfer(a, b, 2.5, "legacy-rejected-range"),
                Is.EqualTo(Match.TransferResult.RejectedOutOfRange));
            Assert.That(match.Events.Count, Is.EqualTo(eventsBefore + 1));
            Assert.That(match.Events[match.Events.Count - 1].Kind, Is.EqualTo(DomainEventKind.TransferRejected));
        }

        [Test]
        public void TryTransferWithoutRejectionEvents_SuccessKeepsNormalGameplayEventsAndMutation()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            int eventsBefore = match.Events.Count;

            Assert.That(
                match.TryTransferWithoutRejectionEvents(a, b, 1.0, "host-success"),
                Is.EqualTo(Match.TransferResult.Success));

            Assert.That(match.Players[a].Debuffs, Is.Empty);
            Assert.That(match.Players[b].Debuffs.Count, Is.EqualTo(1));
            Assert.That(match.Players[b].Debuffs[0].Id, Is.EqualTo("test-debuff"));
            Assert.That(match.Players[a].BetrayalPoints, Is.EqualTo(1));
            Assert.That(match.ProcessedRequestIds.Count, Is.EqualTo(1));
            Assert.That(match.Events.Count, Is.EqualTo(eventsBefore + 2));
            Assert.That(match.Events[eventsBefore].Kind, Is.EqualTo(DomainEventKind.DebuffTransferred));
            Assert.That(match.Events[eventsBefore + 1].Kind, Is.EqualTo(DomainEventKind.BetrayalIncreased));
        }

        [Test]
        public void TryTransferWithoutRejectionEvents_DuplicateAndCooldownDoNotAppendEvents()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            Assert.That(match.TryTransfer(a, b, 1.0, "host-accepted"), Is.EqualTo(Match.TransferResult.Success));
            match.Players[a].Debuffs.Add(new Debuff("retry-debuff", 0.05, 30, true));

            int eventsBefore = match.Events.Count;
            int processedIdsBefore = match.ProcessedRequestIds.Count;
            int sourceDebuffsBefore = match.Players[a].Debuffs.Count;
            int targetDebuffsBefore = match.Players[b].Debuffs.Count;
            int betrayalBefore = match.Players[a].BetrayalPoints;

            Assert.That(
                match.TryTransferWithoutRejectionEvents(a, b, 1.0, "host-accepted"),
                Is.EqualTo(Match.TransferResult.RejectedDuplicateRequest));
            Assert.That(match.Events.Count, Is.EqualTo(eventsBefore));
            Assert.That(match.ProcessedRequestIds.Count, Is.EqualTo(processedIdsBefore));
            Assert.That(match.Players[a].Debuffs.Count, Is.EqualTo(sourceDebuffsBefore));
            Assert.That(match.Players[b].Debuffs.Count, Is.EqualTo(targetDebuffsBefore));
            Assert.That(match.Players[a].BetrayalPoints, Is.EqualTo(betrayalBefore));

            Assert.That(
                match.TryTransferWithoutRejectionEvents(a, b, 1.0, "host-cooldown"),
                Is.EqualTo(Match.TransferResult.RejectedCooldown));
            Assert.That(match.Events.Count, Is.EqualTo(eventsBefore));
            Assert.That(match.ProcessedRequestIds.Count, Is.EqualTo(processedIdsBefore));
            Assert.That(match.Players[a].Debuffs.Count, Is.EqualTo(sourceDebuffsBefore));
            Assert.That(match.Players[b].Debuffs.Count, Is.EqualTo(targetDebuffsBefore));
            Assert.That(match.Players[a].BetrayalPoints, Is.EqualTo(betrayalBefore));
        }

        [Test]
        public void Transfer_LastTransferable_Is_Chosen()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            match.Players[a].Debuffs.Clear();
            match.Players[a].Debuffs.Add(new Debuff("first", 0.01, 10, true));
            match.Players[a].Debuffs.Add(new Debuff("second", 0.02, 10, true));
            match.Players[a].Debuffs.Add(new Debuff("third", 0.03, 10, false)); // non-transferable at end
            // Last transferable should be "second" (third is non-transferable, so skip it)
            var r = match.TryTransfer(a, b, 1.0, "req-last");
            Assert.That(r, Is.EqualTo(Match.TransferResult.Success));
            Assert.That(match.Players[b].Debuffs[0].Id, Is.EqualTo("second"));
            // first and third remain on source
            Assert.That(match.Players[a].Debuffs.Count, Is.EqualTo(2));
        }

        [Test]
        public void Transfer_Atomic_NoPartialOnFailure()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            // Kill target (make not alive)
            match.Players[b].State = PlayerState.Spirit;
            var beforeA = match.Players[a].Debuffs.Count;
            var beforeB = match.Players[b].Debuffs.Count;
            var sourceDebuffId = match.Players[a].Debuffs[0].Id;
            var betrayalBefore = match.Players[a].BetrayalPoints;
            int processedIdsBefore = match.ProcessedRequestIds.Count;
            int eventsBefore = match.Events.Count;
            var result = match.TryTransfer(a, b, 1.0, "req-atomic");
            Assert.That(result, Is.EqualTo(Match.TransferResult.RejectedNotAlive));
            Assert.That(match.Players[a].Debuffs.Count, Is.EqualTo(beforeA));
            Assert.That(match.Players[a].Debuffs[0].Id, Is.EqualTo(sourceDebuffId));
            Assert.That(match.Players[b].Debuffs.Count, Is.EqualTo(beforeB));
            Assert.That(match.Players[a].BetrayalPoints, Is.EqualTo(betrayalBefore));
            Assert.That(match.ProcessedRequestIds.Count, Is.EqualTo(processedIdsBefore));
            Assert.That(match.Events.Count, Is.EqualTo(eventsBefore + 1));
            Assert.That(match.Events[match.Events.Count - 1].Kind, Is.EqualTo(DomainEventKind.TransferRejected));
        }

        [Test]
        public void Transfer_Idempotency_Is_Scoped_To_Source_Player()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            Assert.That(match.TryTransfer(a, b, 1.0, "same-request"), Is.EqualTo(Match.TransferResult.Success));

            match.Players[b].Debuffs.Add(new Debuff("reverse", 0.05, 30, true));
            Assert.That(match.TryTransfer(b, a, 1.0, "same-request"), Is.EqualTo(Match.TransferResult.Success));
            Assert.That(match.Players[b].BetrayalPoints, Is.EqualTo(1));
            Assert.That(match.Players[a].BetrayalPoints, Is.EqualTo(1));
        }

        [Test]
        public void Transfer_Idempotency_Store_Is_Bounded_And_Evicts_Oldest_Key()
        {
            var config = new MatchConfig
            {
                StartingVitality = 100,
                BaseDecayPerSecond = 0.1,
                CollapseIntervalSeconds = 1000,
                CollapseIntervalThreeAliveSeconds = 1000,
                DebuffDurationSeconds = 30,
                DebuffDecayBonusPerSecond = 0.05,
                TransferCooldownSeconds = 0,
                MaxActiveDebuffs = 10,
                MaxProcessedTransferRequestIds = 2,
                PlayerCount = 2
            };
            var clock = new ManualClock(0);
            var match = new Match(Guid.NewGuid(), config, clock);
            var a = Guid.NewGuid();
            var b = Guid.NewGuid();
            match.AddPlayer(a);
            match.AddPlayer(b);
            match.Start();

            for (int i = 1; i <= 3; i++)
            {
                match.Players[a].Debuffs.Add(new Debuff("debuff-" + i, 0.01, 30, true));
                Assert.That(match.TryTransfer(a, b, 1.0, "request-" + i), Is.EqualTo(Match.TransferResult.Success));
            }

            Assert.That(match.ProcessedRequestIds.Count, Is.EqualTo(2));
            ICollection<string>? exposedKeys = match.ProcessedRequestIds as ICollection<string>;
            Assert.That(exposedKeys, Is.Not.Null);
            Assert.Throws<NotSupportedException>(() => exposedKeys!.Add("forged-key"));
            Assert.That(match.ProcessedRequestIds.Count, Is.EqualTo(2));

            match.Players[a].Debuffs.Add(new Debuff("replayed", 0.01, 30, true));
            Assert.That(match.TryTransfer(a, b, 1.0, "request-1"), Is.EqualTo(Match.TransferResult.Success));
            Assert.That(match.ProcessedRequestIds.Count, Is.EqualTo(2));
        }

        [Test]
        public void Transfer_Rejects_Overlong_Request_Id()
        {
            var (match, clock, a, b) = SetupTwoPlayers();
            string requestId = new string('x', 129);
            int sourceDebuffsBefore = match.Players[a].Debuffs.Count;
            Assert.That(match.TryTransfer(a, b, 1.0, requestId),
                Is.EqualTo(Match.TransferResult.RejectedInvalidRequestId));
            Assert.That(match.Players[a].Debuffs.Count, Is.EqualTo(sourceDebuffsBefore));
            Assert.That(match.ProcessedRequestIds, Is.Empty);
        }
    }
}
