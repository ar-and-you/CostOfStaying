using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using CostOfStaying.Domain;

namespace CostOfStaying.Domain.Tests
{
    [TestFixture]
    public class AggregateCollectionEncapsulationTests
    {
        private static Match CreateStartedMatch(out Guid aliveId, out Guid spiritId)
        {
            var config = new MatchConfig
            {
                StartingVitality = 100,
                BaseDecayPerSecond = 0.1,
                CollapseIntervalSeconds = 1000,
                CollapseIntervalThreeAliveSeconds = 1000,
                PlayerCount = 3,
                MaxActiveDebuffs = 3
            };
            var clock = new ManualClock(0);
            var match = new Match(Guid.NewGuid(), config, clock);
            aliveId = Guid.NewGuid();
            spiritId = Guid.NewGuid();
            var otherId = Guid.NewGuid();
            match.AddPlayer(aliveId);
            match.AddPlayer(spiritId);
            match.AddPlayer(otherId);
            match.Start();
            match.Players[spiritId].Vitality = 0;
            clock.Advance(1);
            match.Tick(1);
            Assert.That(match.Players[spiritId].State, Is.EqualTo(PlayerState.Spirit));
            return match;
        }

        [Test]
        public void PublicCollections_AreNotBackingMutableTypes()
        {
            Match match = CreateStartedMatch(out Guid aliveId, out _);
            Player player = match.Players[aliveId];

            Assert.That(match.Players, Is.Not.InstanceOf<Dictionary<Guid, Player>>());
            Assert.That(match.Events, Is.Not.InstanceOf<List<DomainEvent>>());
            Assert.That(match.Votes, Is.Not.InstanceOf<Dictionary<Guid, VoteChoice>>());
            Assert.That(player.Debuffs, Is.Not.InstanceOf<List<Debuff>>());
            Assert.Throws<InvalidCastException>(() =>
            {
                var _ = (Dictionary<Guid, Player>)match.Players;
            });
            Assert.Throws<InvalidCastException>(() =>
            {
                var _ = (List<DomainEvent>)match.Events;
            });
            Assert.Throws<InvalidCastException>(() =>
            {
                var _ = (List<Debuff>)player.Debuffs;
            });
        }

        [Test]
        public void PublicCollectionInterfaces_RejectMutation()
        {
            Match match = CreateStartedMatch(out Guid aliveId, out Guid spiritId);
            int playerCount = match.Players.Count;
            int eventCount = match.Events.Count;

            IDictionary playersDictionary = match.Players as IDictionary;
            Assert.That(playersDictionary, Is.Not.Null, "read-only wrapper should implement IDictionary");
            Assert.Throws<NotSupportedException>(() =>
                playersDictionary.Add(Guid.NewGuid(), match.Players[aliveId]));

            IList eventsList = (match.Events as IList)!;
            Assert.That(eventsList, Is.Not.Null, "read-only wrapper should implement IList");
            Assert.Throws<NotSupportedException>(() =>
                eventsList.Add(match.Events[0]));

            IList debuffsList = (match.Players[aliveId].Debuffs as IList)!;
            Assert.That(debuffsList, Is.Not.Null, "read-only wrapper should implement IList");
            Assert.Throws<NotSupportedException>(() =>
                debuffsList.Add(new Debuff("injected", 0.01, 10, true)));

            Assert.That(match.Players.Count, Is.EqualTo(playerCount));
            Assert.That(match.Events.Count, Is.EqualTo(eventCount));
            Assert.That(match.Players[aliveId].Debuffs, Is.Empty);
            Assert.That(match.Players.ContainsKey(spiritId), Is.True);
        }

        [Test]
        public void CollectEcho_StillRejectsDuplicate_WhenSetIsHidden()
        {
            Match match = CreateStartedMatch(out _, out Guid spiritId);
            Assert.That(match.CollectEcho(spiritId, "echo-1"), Is.True);
            Assert.That(match.Players[spiritId].CollectedEchoCount, Is.EqualTo(1));
            Assert.That(match.Players[spiritId].HasCollectedEcho("echo-1"), Is.True);
            Assert.That(match.CollectEcho(spiritId, "echo-1"), Is.False);
            Assert.That(match.Players[spiritId].EchoFragments, Is.EqualTo(1));
            Assert.That(match.Players[spiritId].WitnessScore, Is.EqualTo(1));
        }

        [Test]
        public void ReadOnlyRosterView_ObservesAggregateAddPlayer()
        {
            var config = new MatchConfig { PlayerCount = 2 };
            var match = new Match(Guid.NewGuid(), config, new ManualClock(0));
            IReadOnlyDictionary<Guid, Player> view = match.Players;
            var id = Guid.NewGuid();

            Assert.That(view.Count, Is.EqualTo(0));
            match.AddPlayer(id);
            Assert.That(view.Count, Is.EqualTo(1));
            Assert.That(view.ContainsKey(id), Is.True);
            Assert.That(view[id].Id, Is.EqualTo(id));
        }
    }
}
