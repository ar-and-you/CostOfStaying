using System;
using NUnit.Framework;
using CostOfStaying.Domain;

namespace CostOfStaying.Domain.Tests
{
    [TestFixture]
    public class MatchIdentityTests
    {
        [Test]
        public void Match_Rejects_Empty_Match_Id()
        {
            var config = new MatchConfig();
            var clock = new ManualClock(0);

            Assert.That(
                () => new Match(Guid.Empty, config, clock),
                Throws.ArgumentException
                    .With.Property("ParamName").EqualTo("id"));
        }

        [Test]
        public void AddPlayer_Rejects_Empty_Player_Id_Without_Mutating_Roster()
        {
            var match = new Match(Guid.NewGuid(), new MatchConfig(), new ManualClock(0));

            Assert.That(
                () => match.AddPlayer(Guid.Empty),
                Throws.ArgumentException
                    .With.Property("ParamName").EqualTo("playerId"));

            Assert.That(match.Players, Is.Empty);
            Assert.That(match.State, Is.EqualTo(MatchState.Created));
        }

        [Test]
        public void Match_Accepts_NonEmpty_Match_And_Player_Ids()
        {
            var matchId = Guid.NewGuid();
            var playerId = Guid.NewGuid();
            var match = new Match(matchId, new MatchConfig(), new ManualClock(0));

            var player = match.AddPlayer(playerId);

            Assert.That(match.Id, Is.EqualTo(matchId));
            Assert.That(player.Id, Is.EqualTo(playerId));
            Assert.That(match.Players.ContainsKey(playerId), Is.True);
        }
    }
}
