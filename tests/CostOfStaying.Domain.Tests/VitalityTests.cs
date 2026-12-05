using NUnit.Framework;
using System;
using CostOfStaying.Domain;

namespace CostOfStaying.Domain.Tests
{
    [TestFixture]
    public class VitalityTests
    {
        private static Match CreateMatch(double baseDecay = 0.10, double collapseIncrease = 0.02)
        {
            var config = new MatchConfig
            {
                StartingVitality = 100.0,
                BaseDecayPerSecond = baseDecay,
                CollapseDecayIncreasePerSecond = collapseIncrease,
                CollapseIntervalSeconds = 20.0,
                CollapseIntervalThreeAliveSeconds = 15.0,
                DebuffDurationSeconds = 30.0,
                DebuffDecayBonusPerSecond = 0.03,
                TransferCooldownSeconds = 5.0,
                MaxActiveDebuffs = 3
            };
            var clock = new ManualClock(0);
            var match = new Match(Guid.NewGuid(), config, clock);
            return match;
        }

        [Test]
        public void Vitality_Decays_At_Base_Rate()
        {
            var match = CreateMatch(baseDecay: 0.1);
            var clock = (ManualClock)match.Clock;
            var pid = Guid.NewGuid();
            match.AddPlayer(pid);
            match.Start();

            // 10 seconds at 0.1/s => 1.0 drained
            clock.Advance(10);
            match.Tick(10);

            Assert.That(match.Players[pid].Vitality, Is.EqualTo(99.0).Within(1e-9));
        }

        [Test]
        public void Collapse_Increases_Decay_And_Adds_Debuff()
        {
            var match = CreateMatch();
            var clock = (ManualClock)match.Clock;
            var pid = Guid.NewGuid();
            match.AddPlayer(pid);
            match.Start();

            // Force collapse at 20s (default interval)
            clock.Advance(20);
            match.Tick(20);

            var p = match.Players[pid];
            Assert.That(p.BaseDecayPerSecond, Is.EqualTo(0.12).Within(1e-9));
            Assert.That(p.Debuffs.Count, Is.EqualTo(1));
            // Next collapse rescheduled
            Assert.That(p.NextCollapseAtSeconds, Is.EqualTo(40).Within(1e-9));
        }

        [Test]
        public void Death_At_Zero_Transitions_To_Spirit_Once()
        {
            var match = CreateMatch(baseDecay: 10.0); // fast
            var clock = (ManualClock)match.Clock;
            var pid = Guid.NewGuid();
            match.AddPlayer(pid);
            match.Start();

            clock.Advance(10);
            match.Tick(10); // 100 - 10*10 = 0

            var p = match.Players[pid];
            Assert.That(p.Vitality, Is.EqualTo(0).Within(1e-9));
            Assert.That(p.State, Is.EqualTo(PlayerState.Spirit));
            Assert.That(match.Events, Has.Some.Matches<DomainEvent>(e => e is not null && e.Kind == DomainEventKind.PlayerDied));

            // Tick again should not re-emit death
            int diedCount = 0;
            foreach (var e in match.Events) if (e.Kind == DomainEventKind.PlayerDied) diedCount++;
            clock.Advance(5);
            match.Tick(5);
            int diedCount2 = 0;
            foreach (var e in match.Events) if (e.Kind == DomainEventKind.PlayerDied) diedCount2++;
            Assert.That(diedCount2, Is.EqualTo(diedCount));
        }

        [Test]
        public void No_Resurrection_From_Spirit()
        {
            var match = CreateMatch(baseDecay: 10.0);
            var clock = (ManualClock)match.Clock;
            var pid = Guid.NewGuid();
            match.AddPlayer(pid);
            match.Start();
            clock.Advance(10);
            match.Tick(10);
            Assert.That(match.Players[pid].State, Is.EqualTo(PlayerState.Spirit));
            // No API exists to revive; verify state stays Spirit after more ticks
            clock.Advance(100);
            match.Tick(100);
            Assert.That(match.Players[pid].State, Is.EqualTo(PlayerState.Spirit));
        }

        [Test]
        public void Debuff_Expires_After_Duration()
        {
            var match = CreateMatch();
            var clock = (ManualClock)match.Clock;
            var pid = Guid.NewGuid();
            match.AddPlayer(pid);
            match.Start();
            clock.Advance(20);
            match.Tick(20);
            Assert.That(match.Players[pid].Debuffs.Count, Is.EqualTo(1));
            string firstDebuffId = match.Players[pid].Debuffs[0].Id;

            // Advance beyond the first debuff's 30s lifetime. The next collapse
            // is due before this tick ends; Match processes it at the tick endpoint.
            clock.Advance(30);
            match.Tick(30);

            Assert.That(match.Players[pid].Debuffs.Count, Is.EqualTo(1));
            Assert.That(match.Players[pid].Debuffs[0].Id, Is.Not.EqualTo(firstDebuffId));
        }

        [Test]
        public void Debuff_Contributes_Decay_Only_While_Its_Duration_Is_Active_During_Long_Tick()
        {
            var match = CreateMatch(baseDecay: 0.1);
            var clock = (ManualClock)match.Clock;
            var playerId = Guid.NewGuid();
            match.AddPlayer(playerId);
            match.Start();

            match.Players[playerId].Debuffs.Add(
                new Debuff("short-lived", decayBonusPerSecond: 0.5, durationSeconds: 1.0, transferable: true));

            // Base decay applies for all 5 seconds; the debuff bonus applies for only 1 second.
            clock.Advance(5.0);
            match.Tick(5.0);

            Assert.That(match.Players[playerId].Vitality, Is.EqualTo(99.0).Within(1e-9));
            Assert.That(match.Players[playerId].Debuffs, Is.Empty);
        }

        [Test]
        public void Tick_Uses_The_Delta_Provided_By_Its_Caller()
        {
            var match = CreateMatch();
            var clock = (ManualClock)match.Clock;
            var pid = Guid.NewGuid();
            match.AddPlayer(pid);
            match.Start();
            // Domain consumes the supplied delta; this unit test does not establish a network trust boundary.
            clock.Advance(10);
            match.Tick(10);
            Assert.That(match.Players[pid].Vitality, Is.EqualTo(99.0).Within(1e-9));
        }
    }
}
