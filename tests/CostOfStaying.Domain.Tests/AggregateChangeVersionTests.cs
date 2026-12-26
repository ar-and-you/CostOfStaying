using System;
using CostOfStaying.Domain;
using NUnit.Framework;

namespace CostOfStaying.Domain.Tests
{
    [TestFixture]
    public sealed class AggregateChangeVersionTests
    {
        private static (Match Match, ManualClock Clock, Guid PlayerId) CreateStartedMatch(double baseDecay = 0.1)
        {
            var clock = new ManualClock(0);
            var config = new MatchConfig
            {
                PlayerCount = 1,
                StartingVitality = 100,
                BaseDecayPerSecond = baseDecay,
                CollapseDecayIncreasePerSecond = 0,
                CollapseIntervalSeconds = 1000,
                CollapseIntervalThreeAliveSeconds = 1000,
                MatchTimeLimitSeconds = 10000
            };
            var match = new Match(Guid.NewGuid(), config, clock);
            Guid playerId = Guid.NewGuid();
            match.AddPlayer(playerId);
            match.Start();
            return (match, clock, playerId);
        }

        [Test]
        public void AddPlayer_And_Start_AdvanceAggregateChangeVersion()
        {
            var clock = new ManualClock(0);
            var match = new Match(Guid.NewGuid(), new MatchConfig { PlayerCount = 1 }, clock);

            Assert.That(match.AggregateChangeVersion, Is.EqualTo(0));
            match.AddPlayer(Guid.NewGuid());
            Assert.That(match.AggregateChangeVersion, Is.EqualTo(1));
            Assert.That(match.Events, Is.Empty);

            match.Start();
            Assert.That(match.AggregateChangeVersion, Is.GreaterThan(1));
            Assert.That(match.Events, Has.Count.EqualTo(1));
        }

        [Test]
        public void Tick_AdvancingFractionalVitality_ChangesVersionWithoutEmittingEvent()
        {
            var (match, clock, playerId) = CreateStartedMatch();
            long before = match.AggregateChangeVersion;
            int eventCount = match.Events.Count;

            clock.Advance(0.5);
            match.Tick(0.5);

            Assert.That(match.Players[playerId].Vitality, Is.EqualTo(99.95).Within(1e-9));
            Assert.That(match.Events.Count, Is.EqualTo(eventCount));
            Assert.That(match.AggregateChangeVersion, Is.GreaterThan(before));
        }

        [Test]
        public void NoOpTick_DoesNotChangeVersion()
        {
            var (match, _, _) = CreateStartedMatch();
            long before = match.AggregateChangeVersion;

            match.Tick(1);

            Assert.That(match.AggregateChangeVersion, Is.EqualTo(before));
        }

        [Test]
        public void Tick_AdvancingSimulationCursor_ChangesVersionWithoutGameplayEvents()
        {
            var (match, clock, playerId) = CreateStartedMatch(baseDecay: 0);
            long before = match.AggregateChangeVersion;
            int eventCount = match.Events.Count;

            clock.Advance(1);
            match.Tick(1);

            Assert.That(match.Players[playerId].Vitality, Is.EqualTo(100).Within(1e-9));
            Assert.That(match.Events.Count, Is.EqualTo(eventCount));
            Assert.That(match.AggregateChangeVersion, Is.GreaterThan(before));
        }

        [Test]
        public void DebuffDurationAdvance_ChangesVersionEvenWhenVitalityDoesNotChange()
        {
            var (match, clock, playerId) = CreateStartedMatch(baseDecay: 0);
            match.Players[playerId].AddDebuff(new Debuff("duration-only", 0, 5, true));
            long before = match.AggregateChangeVersion;
            int eventCount = match.Events.Count;

            clock.Advance(1);
            match.Tick(1);

            Assert.That(match.Players[playerId].Debuffs[0].RemainingSeconds, Is.EqualTo(4).Within(1e-9));
            Assert.That(match.Players[playerId].Vitality, Is.EqualTo(100).Within(1e-9));
            Assert.That(match.Events.Count, Is.EqualTo(eventCount));
            Assert.That(match.AggregateChangeVersion, Is.GreaterThan(before));
        }

        [Test]
        public void RescheduleCollapses_ChangesVersionOnlyWhenScheduleChanges()
        {
            var clock = new ManualClock(0);
            var config = new MatchConfig
            {
                PlayerCount = 3,
                StartingVitality = 100,
                BaseDecayPerSecond = 0,
                CollapseDecayIncreasePerSecond = 0,
                CollapseIntervalSeconds = 1000,
                CollapseIntervalThreeAliveSeconds = 500,
                MatchTimeLimitSeconds = 10000
            };
            var match = new Match(Guid.NewGuid(), config, clock);
            Guid firstPlayerId = Guid.NewGuid();
            Guid secondPlayerId = Guid.NewGuid();
            Guid thirdPlayerId = Guid.NewGuid();
            match.AddPlayer(firstPlayerId);
            match.AddPlayer(secondPlayerId);
            match.AddPlayer(thirdPlayerId);
            match.Start();
            match.RemovePlayerFromRoster(thirdPlayerId);

            long before = match.AggregateChangeVersion;
            match.RescheduleCollapses(0);

            Assert.That(match.AggregateChangeVersion, Is.GreaterThan(before));
            Assert.That(match.Players[firstPlayerId].LastCollapseIntervalSeconds, Is.EqualTo(1000));
            Assert.That(match.Players[firstPlayerId].NextCollapseAtSeconds, Is.EqualTo(1000));

            before = match.AggregateChangeVersion;
            match.RescheduleCollapses(0);

            Assert.That(match.AggregateChangeVersion, Is.EqualTo(before));
        }

        [Test]
        public void RejectionEvent_ChangesAggregateVersion_ButSilentRejectionDoesNot()
        {
            var (match, _, playerId) = CreateStartedMatch();
            long before = match.AggregateChangeVersion;
            int eventCount = match.Events.Count;

            Match.TransferResult recorded = match.TryTransfer(playerId, playerId, 0, "recorded-rejection");

            Assert.That(recorded, Is.EqualTo(Match.TransferResult.RejectedSelfTarget));
            Assert.That(match.Events.Count, Is.EqualTo(eventCount + 1));
            Assert.That(match.AggregateChangeVersion, Is.GreaterThan(before));

            before = match.AggregateChangeVersion;
            eventCount = match.Events.Count;
            Match.TransferResult silent = match.TryTransferWithoutRejectionEvents(playerId, playerId, 0, "silent-rejection");

            Assert.That(silent, Is.EqualTo(Match.TransferResult.RejectedSelfTarget));
            Assert.That(match.Events.Count, Is.EqualTo(eventCount));
            Assert.That(match.AggregateChangeVersion, Is.EqualTo(before));
        }
    }
}
