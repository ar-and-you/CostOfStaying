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

            // Reschedule happens at Now=10.1 (spec formula, COLLAPSE_SYSTEM.md):
            // RemainingRatio = clamp((20 - 10.1) / 20, 0, 1) = 0.495
            // NewNext = 10.1 + 0.495 * 15 = 17.525
            double next = match.Players[ids[0]].NextCollapseAtSeconds;
            Assert.That(next, Is.EqualTo(17.525).Within(1e-9));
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

            var firstIds = first.Players[playerId].Debuffs.ConvertAll(debuff => debuff.Id);
            var secondIds = second.Players[playerId].Debuffs.ConvertAll(debuff => debuff.Id);

            Assert.That(firstIds, Is.EqualTo(secondIds));
            Assert.That(firstIds, Has.Count.EqualTo(2));
            Assert.That(firstIds[0], Is.Not.EqualTo(firstIds[1]));
        }
    }
}
