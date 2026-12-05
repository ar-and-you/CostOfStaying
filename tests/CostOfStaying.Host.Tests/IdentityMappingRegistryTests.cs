namespace CostOfStaying.Host.Tests;

using System;
using System.Threading;
using System.Threading.Tasks;
using CostOfStaying.Core.Domain;
using NUnit.Framework;

[TestFixture]
public sealed class IdentityMappingRegistryTests
{
    [Test]
    public void MatchMapping_ResolvesInBothDirections()
    {
        var registry = new IdentityMappingRegistry();
        var coreId = new MatchId(17);
        var domainId = Guid.NewGuid();
        registry.RegisterMatch(coreId, domainId);
        Assert.That(registry.TryResolveDomainMatch(coreId, out var resolvedDomain), Is.True);
        Assert.That(resolvedDomain, Is.EqualTo(domainId));
        Assert.That(registry.TryResolveCoreMatch(domainId, out var resolvedCore), Is.True);
        Assert.That(resolvedCore, Is.EqualTo(coreId));
    }

    [Test]
    public void MatchMapping_RejectsDuplicateCoreAndDomainIdentities()
    {
        var registry = new IdentityMappingRegistry();
        var coreId = new MatchId(17);
        var domainId = Guid.NewGuid();
        registry.RegisterMatch(coreId, domainId);
        Assert.Throws<InvalidOperationException>(() => registry.RegisterMatch(coreId, Guid.NewGuid()));
        Assert.Throws<InvalidOperationException>(() => registry.RegisterMatch(new MatchId(18), domainId));
    }

    [Test]
    public void MatchMapping_RejectsInvalidIdentities()
    {
        var registry = new IdentityMappingRegistry();
        Assert.Throws<ArgumentException>(() => registry.RegisterMatch(default, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() => registry.RegisterMatch(new MatchId(1), Guid.Empty));
    }

    [Test]
    public void MatchMapping_ConcurrentDuplicateRegistrationPreservesSingleBinding()
    {
        const int contenderCount = 64;
        var registry = new IdentityMappingRegistry();
        var coreMatchId = new MatchId(17);
        var domainMatchIds = new Guid[contenderCount];
        for (var index = 0; index < contenderCount; index++)
            domainMatchIds[index] = Guid.NewGuid();

        var successfulRegistrations = 0;
        var rejectedRegistrations = 0;
        Parallel.For(0, contenderCount, index =>
        {
            try
            {
                registry.RegisterMatch(coreMatchId, domainMatchIds[index]);
                Interlocked.Increment(ref successfulRegistrations);
            }
            catch (InvalidOperationException)
            {
                Interlocked.Increment(ref rejectedRegistrations);
            }
        });

        Assert.That(successfulRegistrations, Is.EqualTo(1));
        Assert.That(rejectedRegistrations, Is.EqualTo(contenderCount - 1));
        Assert.That(registry.TryResolveDomainMatch(coreMatchId, out var winner), Is.True);
        Assert.That(domainMatchIds, Does.Contain(winner));
        Assert.That(registry.TryResolveCoreMatch(winner, out var resolvedCore), Is.True);
        Assert.That(resolvedCore, Is.EqualTo(coreMatchId));
    }

    [Test]
    public void PlayerMapping_RequiresExistingMatchAndResolvesBothDirections()
    {
        var registry = new IdentityMappingRegistry();
        var matchId = new MatchId(17);
        var actorId = new ActorId(29);
        var playerId = Guid.NewGuid();
        Assert.Throws<InvalidOperationException>(() => registry.RegisterPlayer(matchId, actorId, playerId));
        registry.RegisterMatch(matchId, Guid.NewGuid());
        registry.RegisterPlayer(matchId, actorId, playerId);
        Assert.That(registry.TryResolveDomainPlayer(matchId, actorId, out var resolvedPlayer), Is.True);
        Assert.That(resolvedPlayer, Is.EqualTo(playerId));
        Assert.That(registry.TryResolveCoreActor(matchId, playerId, out var resolvedActor), Is.True);
        Assert.That(resolvedActor, Is.EqualTo(actorId));
    }

    [Test]
    public void PlayerMapping_RejectsDuplicateActorOrPlayerWithinMatch()
    {
        var registry = new IdentityMappingRegistry();
        var matchId = new MatchId(17);
        registry.RegisterMatch(matchId, Guid.NewGuid());
        var actorId = new ActorId(29);
        var playerId = Guid.NewGuid();
        registry.RegisterPlayer(matchId, actorId, playerId);
        Assert.Throws<InvalidOperationException>(() => registry.RegisterPlayer(matchId, actorId, Guid.NewGuid()));
        Assert.Throws<InvalidOperationException>(() => registry.RegisterPlayer(matchId, new ActorId(30), playerId));
    }

    [Test]
    public void PlayerMapping_ConcurrentDuplicateRegistrationPreservesSingleBinding()
    {
        const int contenderCount = 64;
        var registry = new IdentityMappingRegistry();
        var matchId = new MatchId(17);
        var actorId = new ActorId(29);
        var domainPlayerIds = new Guid[contenderCount];
        registry.RegisterMatch(matchId, Guid.NewGuid());
        for (var index = 0; index < contenderCount; index++)
            domainPlayerIds[index] = Guid.NewGuid();

        var successfulRegistrations = 0;
        var rejectedRegistrations = 0;
        Parallel.For(0, contenderCount, index =>
        {
            try
            {
                registry.RegisterPlayer(matchId, actorId, domainPlayerIds[index]);
                Interlocked.Increment(ref successfulRegistrations);
            }
            catch (InvalidOperationException)
            {
                Interlocked.Increment(ref rejectedRegistrations);
            }
        });

        Assert.That(successfulRegistrations, Is.EqualTo(1));
        Assert.That(rejectedRegistrations, Is.EqualTo(contenderCount - 1));
        Assert.That(registry.TryResolveDomainPlayer(matchId, actorId, out var winner), Is.True);
        Assert.That(domainPlayerIds, Does.Contain(winner));
        Assert.That(registry.TryResolveCoreActor(matchId, winner, out var resolvedActor), Is.True);
        Assert.That(resolvedActor, Is.EqualTo(actorId));
    }

    [Test]
    public void SameActorAndPlayerIdentitiesCanExistInDifferentMatchScopes()
    {
        var registry = new IdentityMappingRegistry();
        var firstMatch = new MatchId(17);
        var secondMatch = new MatchId(18);
        var firstPlayer = Guid.NewGuid();
        var secondPlayer = Guid.NewGuid();
        registry.RegisterMatch(firstMatch, Guid.NewGuid());
        registry.RegisterMatch(secondMatch, Guid.NewGuid());
        registry.RegisterPlayer(firstMatch, new ActorId(29), firstPlayer);
        registry.RegisterPlayer(secondMatch, new ActorId(29), secondPlayer);
        Assert.That(registry.TryResolveDomainPlayer(firstMatch, new ActorId(29), out var first), Is.True);
        Assert.That(first, Is.EqualTo(firstPlayer));
        Assert.That(registry.TryResolveDomainPlayer(secondMatch, new ActorId(29), out var second), Is.True);
        Assert.That(second, Is.EqualTo(secondPlayer));
        Assert.That(registry.TryResolveDomainPlayer(firstMatch, new ActorId(30), out _), Is.False);
    }

    [Test]
    public void MissingAndCrossMatchMappingsFailClosed()
    {
        var registry = new IdentityMappingRegistry();
        var matchA = new MatchId(1);
        var matchB = new MatchId(2);
        var playerId = Guid.NewGuid();
        registry.RegisterMatch(matchA, Guid.NewGuid());
        registry.RegisterMatch(matchB, Guid.NewGuid());
        registry.RegisterPlayer(matchA, new ActorId(9), playerId);
        Assert.That(registry.TryResolveCoreActor(matchB, playerId, out _), Is.False);
        Assert.That(registry.TryResolveDomainPlayer(matchB, new ActorId(9), out _), Is.False);
    }

    [Test]
    public void RemovingPlayerAllowsExplicitRejoinWithNewActor()
    {
        var registry = new IdentityMappingRegistry();
        var matchId = new MatchId(17);
        var playerId = Guid.NewGuid();
        registry.RegisterMatch(matchId, Guid.NewGuid());
        registry.RegisterPlayer(matchId, new ActorId(29), playerId);
        Assert.That(registry.RemovePlayer(matchId, new ActorId(29)), Is.True);
        Assert.That(registry.TryResolveDomainPlayer(matchId, new ActorId(29), out _), Is.False);
        registry.RegisterPlayer(matchId, new ActorId(30), playerId);
        Assert.That(registry.TryResolveCoreActor(matchId, playerId, out var actor), Is.True);
        Assert.That(actor, Is.EqualTo(new ActorId(30)));
    }

    [Test]
    public void RemovingMatchClearsAllMappingsAndAllowsFreshRegistration()
    {
        var registry = new IdentityMappingRegistry();
        var matchId = new MatchId(17);
        var domainMatchId = Guid.NewGuid();
        var playerId = Guid.NewGuid();
        registry.RegisterMatch(matchId, domainMatchId);
        registry.RegisterPlayer(matchId, new ActorId(29), playerId);
        Assert.That(registry.RemoveMatch(matchId), Is.True);
        Assert.That(registry.TryResolveDomainMatch(matchId, out _), Is.False);
        Assert.That(registry.TryResolveCoreMatch(domainMatchId, out _), Is.False);
        Assert.That(registry.TryResolveDomainPlayer(matchId, new ActorId(29), out _), Is.False);
        Assert.That(registry.TryResolveCoreActor(matchId, playerId, out _), Is.False);
        Assert.That(registry.RemoveMatch(matchId), Is.False);
        registry.RegisterMatch(matchId, Guid.NewGuid());
    }

    [Test]
    public void PlayerMapping_RejectsInvalidIdentities()
    {
        var registry = new IdentityMappingRegistry();
        var matchId = new MatchId(17);
        registry.RegisterMatch(matchId, Guid.NewGuid());
        Assert.Throws<ArgumentException>(() => registry.RegisterPlayer(matchId, default, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() => registry.RegisterPlayer(default, new ActorId(1), Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() => registry.RegisterPlayer(matchId, new ActorId(1), Guid.Empty));
    }
}
