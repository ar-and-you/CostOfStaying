using NUnit.Framework;
using System;
using CostOfStaying.Domain;

namespace CostOfStaying.Domain.Tests
{
    [TestFixture]
    public class CollapseTests
    {
        [Test]
        public void Collapse_Reschedule_Preserves_Ratio_When_AliveCount_Changes()
        {
            var config = new MatchConfig
            {
                StartingVitality = 100,
                BaseDecayPerSecond = 0.1,
                CollapseDecayIncreasePerSecond = 0.02,
                CollapseIntervalSeconds = 20,
                CollapseIntervalThreeAliveSeconds = 15,
                DebuffDurationSeconds = 30,
                DebuffDecayBonusPerSecond = 0.03,
                PlayerCount = 4
            };
            var clock = new ManualClock(0);
            var match = new Match(Guid.NewGuid(), config, clock);
            var ids = new Guid[4];
            for (int i = 0; i < 4; i++) { ids[i] = Guid.NewGuid(); match.AddPlayer(ids[i]); }
            match.Start();

            // At start interval is 20 (alive=4), next at 20
            Assert.That(match.Players[ids[0]].NextCollapseAtSeconds, Is.EqualTo(20).Within(1e-9));

            // Advance 10s (50% remaining)
            clock.Advance(10);
            match.Tick(10);

            // Kill one player to make alive=3, should reschedule to preserve ratio
            // Manually set vitality to 0 for one player
            match.Players[ids[3]].Vitality = 0;
            clock.Advance(0.1);
            match.Tick(0.1); // triggers death and reschedule

            // The externally injected zero vitality is present at the start of this 0.1s tick (t=10.0),
            // so the event-accurate simulation resolves the death and reschedule at t=10.0.
            // RemainingRatio = clamp((20 - 10.0) / 20, 0, 1) = 0.5; NewNext = 10.0 + 0.5 * 15 = 17.5.
            double next = match.Players[ids[0]].NextCollapseAtSeconds;
            Assert.That(next, Is.EqualTo(17.5).Within(1e-9));
            Assert.That(match.AliveCount(), Is.EqualTo(3));
        }

        [Test]
        public void Start_Assigns_The_Same_Initial_Collapse_Timer_To_Every_Player()
        {
            var config = new MatchConfig
            {
                CollapseIntervalSeconds = 20,
                CollapseIntervalThreeAliveSeconds = 15,
                PlayerCount = 4
            };
            var clock = new ManualClock(7);
            var match = new Match(Guid.NewGuid(), config, clock);
            var ids = new Guid[4];
            for (int i = 0; i < ids.Length; i++)
            {
                ids[i] = Guid.NewGuid();
                match.AddPlayer(ids[i]);
            }

            match.Start();

            foreach (Guid id in ids)
            {
                Assert.That(match.Players[id].NextCollapseAtSeconds, Is.EqualTo(27).Within(1e-9));
                Assert.That(match.Players[id].LastCollapseIntervalSeconds, Is.EqualTo(20).Within(1e-9));
            }
        }

        [Test]
        public void Collapse_Does_Not_Kill_Instantly()
        {
            var config = new MatchConfig
            {
                StartingVitality = 100,
                BaseDecayPerSecond = 0.01,
                CollapseDecayIncreasePerSecond = 0.01,
                CollapseIntervalSeconds = 5,
                CollapseIntervalThreeAliveSeconds = 15,
                DebuffDurationSeconds = 30,
                DebuffDecayBonusPerSecond = 0.01,
                PlayerCount = 1
            };
            var clock = new ManualClock(0);
            var match = new Match(Guid.NewGuid(), config, clock);
            var pid = Guid.NewGuid();
            match.AddPlayer(pid);
            match.Start();

            clock.Advance(5);
            match.Tick(5);
            // Collapse applied but player still alive
            Assert.That(match.Players[pid].State, Is.EqualTo(PlayerState.Alive));
            Assert.That(match.Players[pid].Vitality, Is.GreaterThan(0));
        }

        [Test]
        public void Collapse_MaxDebuffs_Respected()
        {
            var config = new MatchConfig
            {
                StartingVitality = 100,
                BaseDecayPerSecond = 0.01,
                CollapseDecayIncreasePerSecond = 0.01,
                CollapseIntervalSeconds = 5,
                CollapseIntervalThreeAliveSeconds = 15,
                DebuffDurationSeconds = 1000, // long so they accumulate
                DebuffDecayBonusPerSecond = 0.01,
                MaxActiveDebuffs = 2,
                PlayerCount = 1
            };
            var clock = new ManualClock(0);
            var match = new Match(Guid.NewGuid(), config, clock);
            var pid = Guid.NewGuid();
            match.AddPlayer(pid);
            match.Start();

            for (int i = 0; i < 5; i++)
            {
                clock.Advance(5);
                match.Tick(5);
            }
            Assert.That(match.Players[pid].Debuffs.Count, Is.EqualTo(2));
        }

        [Test]
        public void Long_Tick_Skips_Missed_Collapse_Intervals_And_Schedules_From_Endpoint()
        {
            var config = new MatchConfig
            {
                StartingVitality = 100,
                BaseDecayPerSecond = 0.1,
                CollapseDecayIncreasePerSecond = 0.02,
                CollapseIntervalSeconds = 2,
                CollapseIntervalThreeAliveSeconds = 2,
                DebuffDurationSeconds = 30,
                DebuffDecayBonusPerSecond = 0.03,
                MaxActiveDebuffs = 3,
                PlayerCount = 1
            };
            var clock = new ManualClock(0);
            var match = new Match(Guid.NewGuid(), config, clock);
            var playerId = Guid.NewGuid();
            match.AddPlayer(playerId);
            match.Start();

            clock.Advance(10);
            match.Tick(10);

            Player player = match.Players[playerId];
            var collapses = match.Events.Where(e => e.Kind == DomainEventKind.CollapseApplied).ToList();

            // The full 10 seconds of ordinary decay are applied, but the five
            // missed Collapse intervals are not replayed. One Collapse is applied
            // at the current Tick endpoint and the next is scheduled from that time.
            Assert.That(player.Vitality, Is.EqualTo(99.0).Within(1e-9));
            Assert.That(player.BaseDecayPerSecond, Is.EqualTo(0.12).Within(1e-9));
            Assert.That(player.Debuffs.Count, Is.EqualTo(1));
            Assert.That(collapses, Has.Count.EqualTo(1));
            Assert.That(collapses[0].AtSeconds, Is.EqualTo(10.0).Within(1e-9));
            Assert.That(player.NextCollapseAtSeconds, Is.EqualTo(12.0).Within(1e-9));

            // Re-reading the same monotonic clock sample must not replay the event.
            match.Tick(10);
            Assert.That(match.Events.Count(e => e.Kind == DomainEventKind.CollapseApplied), Is.EqualTo(1));
        }

        [Test]
        public void Small_Ticks_Still_Apply_One_Due_Collapse_Per_Tick()
        {
            var config = new MatchConfig
            {
                StartingVitality = 100,
                BaseDecayPerSecond = 0.1,
                CollapseDecayIncreasePerSecond = 0.02,
                CollapseIntervalSeconds = 2,
                CollapseIntervalThreeAliveSeconds = 2,
                DebuffDurationSeconds = 30,
                DebuffDecayBonusPerSecond = 0.03,
                MaxActiveDebuffs = 10,
                PlayerCount = 1
            };
            var clock = new ManualClock(0);
            var match = new Match(Guid.NewGuid(), config, clock);
            var playerId = Guid.NewGuid();
            match.AddPlayer(playerId);
            match.Start();

            for (int i = 0; i < 10; i++)
            {
                clock.Advance(1);
                match.Tick(1);
            }

            var collapses = match.Events.Where(e => e.Kind == DomainEventKind.CollapseApplied).ToList();
            Assert.That(collapses, Has.Count.EqualTo(5));
            Assert.That(collapses.Select(e => e.AtSeconds),
                Is.EqualTo(new[] { 2.0, 4.0, 6.0, 8.0, 10.0 }));
        }

        [Test]
        public void Long_Tick_Crosses_Debuff_Expiry_And_Drops_Decay_At_The_Boundary()
        {
            var config = new MatchConfig
            {
                StartingVitality = 100,
                BaseDecayPerSecond = 0.1,
                CollapseDecayIncreasePerSecond = 0.02,
                CollapseIntervalSeconds = 1000, // isolate the tick from collapse events
                CollapseIntervalThreeAliveSeconds = 1000,
                DebuffDurationSeconds = 30,
                DebuffDecayBonusPerSecond = 0.05,
                MaxActiveDebuffs = 3,
                PlayerCount = 1
            };
            var clock = new ManualClock(0);
            var match = new Match(Guid.NewGuid(), config, clock);
            var playerId = Guid.NewGuid();
            match.AddPlayer(playerId);
            match.Start();

            Player player = match.Players[playerId];
            player.AddDebuff(new Debuff("expiring", 0.05, 30, true));

            // A single tick spanning the whole 30s debuff plus 10s without it.
            clock.Advance(40);
            match.Tick(40);

            // 30s at 0.15/s + 10s at 0.10/s = 5.5 total decay.
            // A tick that ignored the expiry would land on 94.0 (bonus held for the
            // whole tick) or 96.0 (no bonus at all), so this pins the boundary.
            Assert.That(player.Debuffs, Is.Empty);
            Assert.That(player.Vitality, Is.EqualTo(94.5).Within(1e-9));
            Assert.That(player.State, Is.EqualTo(PlayerState.Alive));
        }

        [Test]
        public void Simultaneous_Death_And_Collapse_Processes_Survivor_Collapse_At_That_Time()
        {
            var config = new MatchConfig
            {
                StartingVitality = 2,
                BaseDecayPerSecond = 1,
                CollapseDecayIncreasePerSecond = 0.02,
                CollapseIntervalSeconds = 2,
                CollapseIntervalThreeAliveSeconds = 2,
                DebuffDurationSeconds = 30,
                DebuffDecayBonusPerSecond = 0.03,
                MaxActiveDebuffs = 3,
                PlayerCount = 2
            };
            var clock = new ManualClock(0);
            var match = new Match(Guid.NewGuid(), config, clock);
            var dyingId = Guid.NewGuid();
            var survivingId = Guid.NewGuid();
            match.AddPlayer(dyingId);
            match.AddPlayer(survivingId);
            match.Players[survivingId].Vitality = 100;
            match.Start();

            clock.Advance(2);
            match.Tick(2);

            Assert.That(match.Players[dyingId].State, Is.EqualTo(PlayerState.Spirit));
            Assert.That(match.Players[survivingId].State, Is.EqualTo(PlayerState.Alive));
            int FindEventIndex(Func<DomainEvent, bool> predicate)
            {
                for (int i = 0; i < match.Events.Count; i++)
                {
                    if (predicate(match.Events[i]))
                        return i;
                }
                return -1;
            }

            var deathIndex = FindEventIndex(e => e.Kind == DomainEventKind.PlayerDied);
            var collapseIndex = FindEventIndex(e =>
                e.Kind == DomainEventKind.CollapseApplied && e.PlayerId == survivingId);
            Assert.That(deathIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(collapseIndex, Is.GreaterThan(deathIndex));
            Assert.That(match.Events[collapseIndex].AtSeconds, Is.EqualTo(2).Within(1e-9));
            Assert.That(match.Players[survivingId].BaseDecayPerSecond, Is.EqualTo(1.02).Within(1e-9));
            Assert.That(match.Outcome, Is.EqualTo(MatchOutcome.LastSurvivor));
        }

        [Test]
        public void Long_Tick_Processes_Death_Before_A_Later_Collapse()
        {
            var config = new MatchConfig
            {
                StartingVitality = 5,
                BaseDecayPerSecond = 1,
                CollapseDecayIncreasePerSecond = 0.02,
                CollapseIntervalSeconds = 2,
                CollapseIntervalThreeAliveSeconds = 2,
                DebuffDurationSeconds = 30,
                DebuffDecayBonusPerSecond = 0.03,
                MaxActiveDebuffs = 3,
                PlayerCount = 1
            };
            var clock = new ManualClock(0);
            var match = new Match(Guid.NewGuid(), config, clock);
            var playerId = Guid.NewGuid();
            match.AddPlayer(playerId);
            match.Start();

            clock.Advance(10);
            match.Tick(10);

            Assert.That(match.Players[playerId].State, Is.EqualTo(PlayerState.Spirit));
            Assert.That(match.Events.Count(e => e.Kind == DomainEventKind.CollapseApplied), Is.Zero);
            var death = match.Events.FirstOrDefault(e => e.Kind == DomainEventKind.PlayerDied);
            Assert.That(death, Is.Not.Null);
            Assert.That(death!.AtSeconds, Is.EqualTo(5).Within(1e-9));
        }

        [Test]
        public void Collapse_Debuff_Ids_Are_Deterministic_For_Equivalent_Match_Replays()
        {
            var config = new MatchConfig
            {
                StartingVitality = 100,
                BaseDecayPerSecond = 0.01,
                CollapseDecayIncreasePerSecond = 0.01,
                CollapseIntervalSeconds = 1,
                CollapseIntervalThreeAliveSeconds = 1,
                DebuffDurationSeconds = 30,
                DebuffDecayBonusPerSecond = 0.01,
                PlayerCount = 1
            };
            var matchId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
            var playerId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

            Match CreateReplay()
            {
                var replayClock = new ManualClock(0);
                var replay = new Match(matchId, config, replayClock);
                replay.AddPlayer(playerId);
                replay.Start();
                replayClock.Advance(1);
                replay.Tick(1);
                replayClock.Advance(1);
                replay.Tick(1);
                return replay;
            }

            var first = CreateReplay();
            var second = CreateReplay();

            var firstIds = first.Players[playerId].Debuffs.Select(debuff => debuff.Id).ToList();
            var secondIds = second.Players[playerId].Debuffs.Select(debuff => debuff.Id).ToList();

            Assert.That(firstIds, Is.EqualTo(secondIds));
            Assert.That(firstIds, Has.Count.EqualTo(2));
            Assert.That(firstIds[0], Is.Not.EqualTo(firstIds[1]));
        }
 
        [Test]
        public void Tick_Uses_Monotonic_Simulation_Cursor_When_Frame_Delta_Is_Clamped()
        {
            var config = new MatchConfig
            {
                StartingVitality = 100,
                BaseDecayPerSecond = 0.01,
                CollapseDecayIncreasePerSecond = 0.01,
                CollapseIntervalSeconds = 2,
                CollapseIntervalThreeAliveSeconds = 2,
                DebuffDurationSeconds = 30,
                DebuffDecayBonusPerSecond = 0.01,
                PlayerCount = 1
            };
            var clock = new ManualClock(0);
            var match = new Match(Guid.NewGuid(), config, clock);
            var playerId = Guid.NewGuid();
            match.AddPlayer(playerId);
            match.Start();

            clock.Advance(10);
            // The host supplies a clamped frame-validity signal while the monotonic
            // clock reports the full elapsed interval. D-06 skips missed Collapse intervals.
            match.Tick(1);

            var collapses = match.Events.Where(e => e.Kind == DomainEventKind.CollapseApplied).ToList();
            Assert.That(collapses.ConvertAll(e => e.AtSeconds), Is.EqualTo(new[] { 10.0 }));

            int eventsAfterTick = match.Events.Count;
            match.Tick(1); // Same clock sample must not replay the elapsed interval.
            Assert.That(match.Events.Count, Is.EqualTo(eventsAfterTick));
            Assert.That(match.Events.Count(e => e.Kind == DomainEventKind.CollapseApplied), Is.EqualTo(1));
        }

        [Test]
        public void Long_Tick_WithManyOverdueCollapses_DoesNotReplayOrLeaveCatchUpPending()
        {
            var config = new MatchConfig
            {
                StartingVitality = 1_000_000_000_000,
                BaseDecayPerSecond = 0,
                CollapseDecayIncreasePerSecond = 0,
                CollapseIntervalSeconds = 0.00001,
                CollapseIntervalThreeAliveSeconds = 0.00001,
                DebuffDurationSeconds = 30,
                DebuffDecayBonusPerSecond = 0,
                MaxActiveDebuffs = 0,
                PlayerCount = 2
            };
            var clock = new ManualClock(0);
            var match = new Match(Guid.NewGuid(), config, clock);
            var actorId = Guid.NewGuid();
            var targetId = Guid.NewGuid();
            match.AddPlayer(actorId);
            match.AddPlayer(targetId);
            match.Start();

            clock.Advance(2);
            match.Tick(1);

            Assert.That(match.Events.Count(e => e.Kind == DomainEventKind.CollapseApplied), Is.EqualTo(2));
            Assert.That(match.Events.Where(e => e.Kind == DomainEventKind.CollapseApplied)
                .All(e => e.AtSeconds == 2.0), Is.True);

            // A due transfer is rejected by its gameplay preconditions, not by a
            // deferred catch-up gate; only one Collapse per player was processed.
            var result = match.TryTransfer(actorId, targetId, 0, "after-long-tick");
            Assert.That(result, Is.Not.EqualTo(Match.TransferResult.RejectedSimulationCatchUpPending));

            match.Tick(1);
            Assert.That(match.Events.Count(e => e.Kind == DomainEventKind.CollapseApplied), Is.EqualTo(2));
        }
    }
}
