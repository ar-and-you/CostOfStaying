namespace CostOfStaying.Domain.Tests;

using System;
using System.Linq;
using CostOfStaying.Domain;
using NUnit.Framework;

[TestFixture]
public sealed class DomainInvariantsTests
{
    [TestCase(0.1)]
    [TestCase(0.25)]
    [TestCase(1.0)]
    public void VitalityAndAliveCountInvariants_HoldAcrossArbitraryTickSteps(double stepSeconds)
    {
        var clock = new ManualClock();
        var config = new MatchConfig();
        var match = new Match(Guid.NewGuid(), config, clock);
        Guid[] ids = Enumerable.Range(0, config.PlayerCount).Select(_ => Guid.NewGuid()).ToArray();
        foreach (Guid id in ids) match.AddPlayer(id);
        match.Start();

        for (int step = 0; step < 5000 && match.State != MatchState.Completed; step++)
        {
            clock.Advance(stepSeconds);
            match.Tick(stepSeconds);
            Assert.That(match.AliveCount(), Is.EqualTo(match.Players.Values.Count(p => p.State == PlayerState.Alive)));
            foreach (Player player in match.Players.Values)
            {
                Assert.That(double.IsFinite(player.Vitality), Is.True);
                Assert.That(player.Vitality, Is.InRange(0.0, config.StartingVitality));
                Assert.That(player.BetrayalPoints, Is.GreaterThanOrEqualTo(0));
            }
        }

        Assert.That(match.State, Is.EqualTo(MatchState.Completed));
        Assert.That(match.Outcome, Is.Not.EqualTo(MatchOutcome.None));
        Assert.That(match.TryTransfer(ids[0], ids[1], 1.0, "post-complete"), Is.Not.EqualTo(Match.TransferResult.Success));
        Assert.That(match.CastVote(ids[0], VoteChoice.Yes), Is.False);
    }
}
