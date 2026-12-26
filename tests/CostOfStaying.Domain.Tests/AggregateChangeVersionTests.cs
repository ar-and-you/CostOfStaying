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
        public void SuccessfulTransfer_ChangesAggregateVersionAndRetainsRequestId()
        {
            var clock = new ManualClock(0);
            var config = new MatchConfig
            {
                PlayerCount = 2,
                StartingVitality = 100,
                BaseDecayPerSecond = 0,
                CollapseDecayIncreasePerSecond = 0,
                CollapseIntervalSeconds = 1000,
                CollapseIntervalThreeAliveSeconds = 1000,
                TransferRangeMeters = 10,
                TransferCooldownSeconds = 5,
                MatchTimeLimitSeconds = 10000
            };
            var match = new Match(Guid.NewGuid(), config, clock);
            Guid sourceId = Guid.NewGuid();
            Guid targetId = Guid.NewGuid();
            Player source = match.AddPlayer(sourceId);
            match.AddPlayer(targetId);
            source.AddDebuff(new Debuff("transfer-me", 0.2, 10, true));
            match.Start();

            long before = match.AggregateChangeVersion;
            Match.TransferResult result = match.TryTransfer(sourceId, targetId, 0, "successful-transfer");

            Assert.That(result, Is.EqualTo(Match.TransferResult.Success));
            Assert.That(match.AggregateChangeVersion, Is.GreaterThan(before));
            Assert.That(match.Players[sourceId].Debuffs, Is.Empty);
            Assert.That(match.Players[targetId].Debuffs, Has.Count.EqualTo(1));
            Assert.That(match.ProcessedRequestIds, Does.Contain($"{sourceId:N}:successful-transfer"));
        }

        [Test]
        public void Tick_ExpiringDebuff_ChangesVersionWhenDebuffIsRemoved()
        {
            var (match, clock, playerId) = CreateStartedMatch(baseDecay: 0);
            match.Players[playerId].AddDebuff(new Debuff("expires-during-tick", 0, 0.5, true));
            long before = match.AggregateChangeVersion;

            clock.Advance(1);
            match.Tick(1);

            Assert.That(match.Players[playerId].Debuffs, Is.Empty);
            Assert.That(match.AggregateChangeVersion, Is.GreaterThan(before));
        }

        [Test]
        public void Tick_ApplyingCollapse_ChangesAggregateVersion()
        {
            var clock = new ManualClock(0);
            var config = new MatchConfig
            {
                PlayerCount = 1,
                StartingVitality = 100,
                BaseDecayPerSecond = 0,
                CollapseDecayIncreasePerSecond = 0.01,
                CollapseIntervalSeconds = 1,
                CollapseIntervalThreeAliveSeconds = 1,
                DebuffDecayBonusPerSecond = 0,
                DebuffDurationSeconds = 10,
                MatchTimeLimitSeconds = 10000
            };
            var match = new Match(Guid.NewGuid(), config, clock);
            Guid playerId = Guid.NewGuid();
            Player player = match.AddPlayer(playerId);
            match.Start();
            long before = match.AggregateChangeVersion;

            clock.Advance(1);
            match.Tick(1);

            Assert.That(player.BaseDecayPerSecond, Is.EqualTo(0.01).Within(1e-9));
            Assert.That(match.AggregateChangeVersion, Is.GreaterThan(before));
        }

        [Test]
        public void SpiritCommandsAndUnanimousVote_AdvanceAggregateChangeVersion()
        {
            var clock = new ManualClock(0);
            var config = new MatchConfig
            {
                PlayerCount = 4,
                StartingVitality = 10,
                BaseDecayPerSecond = 0.1,
                CollapseDecayIncreasePerSecond = 0,
                CollapseIntervalSeconds = 1000,
                CollapseIntervalThreeAliveSeconds = 1000,
                MatchTimeLimitSeconds = 10000
            };
            var match = new Match(Guid.NewGuid(), config, clock);
            Guid spiritId = Guid.NewGuid();
            match.AddPlayer(spiritId);
            Guid[] livingPlayerIds = { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
            foreach (Guid playerId in livingPlayerIds)
                match.AddPlayer(playerId);
            match.Start();
            match.Players[spiritId].Vitality = 0.05;

            clock.Advance(1);
            match.Tick(1);

            Assert.That(match.Players[spiritId].State, Is.EqualTo(PlayerState.Spirit));
            Assert.That(match.State, Is.EqualTo(MatchState.VoteOpen));

            long before = match.AggregateChangeVersion;
            Assert.That(match.CollectEcho(spiritId, "echo-aggregate-version"), Is.True);
            Assert.That(match.AggregateChangeVersion, Is.GreaterThan(before));

            before = match.AggregateChangeVersion;
            Assert.That(match.TrySendHint(spiritId, "test hint"), Is.True);
            Assert.That(match.AggregateChangeVersion, Is.GreaterThan(before));

            foreach (Guid playerId in livingPlayerIds)
            {
                before = match.AggregateChangeVersion;
                Assert.That(match.CastVote(playerId, VoteChoice.Yes), Is.True);
                Assert.That(match.AggregateChangeVersion, Is.GreaterThan(before));
            }

            Assert.That(match.State, Is.EqualTo(MatchState.Completed));
            Assert.That(match.Outcome, Is.EqualTo(MatchOutcome.CollectiveSurrender));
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
