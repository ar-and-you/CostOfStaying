namespace CostOfStaying.Host.Tests;

using System;
using System.Threading;
using System.Threading.Tasks;
using CostOfStaying;
using CostOfStaying.Core;
using CostOfStaying.Core.Contracts;
using CostOfStaying.Core.Domain;
using CostOfStaying.Domain;
using CostOfStaying.Server.Runtime;
using NUnit.Framework;

[TestFixture]
public sealed class TrustedMatchRuntimeTests
{
    [Test]
    public void Constructor_RejectsInvalidOrMismatchedOwnership()
    {
        CoreComposition composition = CoreComposition.Create(new MatchId(17));
        IMatchMembershipRegistry membership = composition.CreateMatchPlayerRegistry(composition.MatchId, 4);
        var mappings = new IdentityMappingRegistry();

        Assert.Throws<ArgumentException>(() => new TrustedMatchRuntime(
            default,
            Guid.NewGuid(),
            new MatchConfig(),
            new ManualClock(),
            membership,
            mappings,
            4,
            1.0));

        Assert.Throws<ArgumentException>(() => new TrustedMatchRuntime(
            new MatchId(18),
            Guid.NewGuid(),
            new MatchConfig(),
            new ManualClock(),
            membership,
            mappings,
            4,
            1.0));

        Assert.Throws<ArgumentOutOfRangeException>(() => new TrustedMatchRuntime(
            composition.MatchId,
            Guid.NewGuid(),
            new MatchConfig(),
            new ManualClock(),
            membership,
            mappings,
            0,
            1.0));
    }

    [Test]
    public void Constructor_RejectsInvalidMaximumTickDelta()
    {
        CoreComposition composition = CoreComposition.Create(new MatchId(17));
        IMatchMembershipRegistry membership = composition.CreateMatchPlayerRegistry(composition.MatchId, 4);
        var mappings = new IdentityMappingRegistry();

        Assert.Throws<ArgumentOutOfRangeException>(() => new TrustedMatchRuntime(
            composition.MatchId,
            Guid.NewGuid(),
            new MatchConfig(),
            new ManualClock(),
            membership,
            mappings,
            4,
            0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TrustedMatchRuntime(
            composition.MatchId,
            Guid.NewGuid(),
            new MatchConfig(),
            new ManualClock(),
            membership,
            mappings,
            4,
            double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TrustedMatchRuntime(
            composition.MatchId,
            Guid.NewGuid(),
            new MatchConfig(),
            new ManualClock(),
            membership,
            mappings,
            4,
            double.PositiveInfinity));
    }

    [Test]
    public async Task TryTick_RejectsDeltaAboveConfiguredMaximumBeforeQueueAdmission()
    {
        var budget = new ServerResourceBudget(8, 8, 2, 8);
        TrustedMatchRuntime runtime = CreateRuntime(
            out ManualClock clock,
            out _,
            out _,
            mailboxCapacity: 4,
            maximumFrameDeltaSignalSeconds: 0.25,
            resourceBudget: budget);
        Task consumer = runtime.RunAsync();

        Assert.Throws<ArgumentOutOfRangeException>(() => runtime.TryTick(0.250001, out _));
        Assert.That(runtime.State, Is.EqualTo(TrustedMatchRuntimeState.Running));
        Assert.That(budget.PendingCommands, Is.Zero);

        clock.Advance(0.25);
        Assert.That(runtime.TryTick(0.25, out Task<Result>? accepted), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await accepted!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

        await runtime.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await consumer.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(budget.PendingCommands, Is.Zero);
    }

    [Test]
    public void TryTick_RejectsNonFiniteAndNonPositiveDeltaBeforeQueueAdmission()
    {
        TrustedMatchRuntime runtime = CreateRuntime(out _, out _, out _, mailboxCapacity: 4);
        Task consumer = runtime.RunAsync();

        Assert.Throws<ArgumentOutOfRangeException>(() => runtime.TryTick(0, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => runtime.TryTick(-0.1, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => runtime.TryTick(double.NaN, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => runtime.TryTick(double.PositiveInfinity, out _));

        Assert.That(runtime.State, Is.EqualTo(TrustedMatchRuntimeState.Running));
        runtime.StopAsync().GetAwaiter().GetResult();
        consumer.GetAwaiter().GetResult();
    }

    [Test]
    public void ConstructorIdentityMappingConflict_ReleasesMembershipOwnerCapability()
    {
        var matchId = new MatchId(27);
        CoreComposition composition = CoreComposition.Create(matchId);
        IMatchMembershipRegistry membership = composition.CreateMatchPlayerRegistry(matchId, 4);
        var mappings = new IdentityMappingRegistry();
        mappings.RegisterMatch(matchId, Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() => new TrustedMatchRuntime(
            matchId,
            Guid.NewGuid(),
            new MatchConfig(),
            new ManualClock(),
            membership,
            mappings,
            4,
            1.0));

        Assert.That(membership.Register(new ActorId(77)).IsSuccess, Is.True);
    }

    [Test]
    public async Task IdentityMappingOwnership_IsScopedToEachMatchInSharedRegistry()
    {
        var mappings = new IdentityMappingRegistry();
        var firstComposition = CoreComposition.Create(new MatchId(31));
        var secondComposition = CoreComposition.Create(new MatchId(32));
        IMatchMembershipRegistry firstMembership =
            firstComposition.CreateMatchPlayerRegistry(firstComposition.MatchId, 4);
        IMatchMembershipRegistry secondMembership =
            secondComposition.CreateMatchPlayerRegistry(secondComposition.MatchId, 4);
        Guid firstDomainMatchId = Guid.NewGuid();
        Guid secondDomainMatchId = Guid.NewGuid();

        var firstRuntime = new TrustedMatchRuntime(
            firstComposition.MatchId,
            firstDomainMatchId,
            new MatchConfig { PlayerCount = 4 },
            new ManualClock(),
            firstMembership,
            mappings,
            4,
            1.0);
        var secondRuntime = new TrustedMatchRuntime(
            secondComposition.MatchId,
            secondDomainMatchId,
            new MatchConfig { PlayerCount = 4 },
            new ManualClock(),
            secondMembership,
            mappings,
            4,
            1.0);

        Task firstConsumer = firstRuntime.RunAsync();
        Task secondConsumer = secondRuntime.RunAsync();
        var firstActor = new ActorId(11);
        var secondActor = new ActorId(11);
        Guid firstPlayer = Guid.NewGuid();
        Guid secondPlayer = Guid.NewGuid();

        try
        {
            Assert.That(firstRuntime.TryAddPlayer(firstActor, firstPlayer, out Task<Result<Guid>>? firstAdd), Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That((await firstAdd!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);
            Assert.That(secondRuntime.TryAddPlayer(secondActor, secondPlayer, out Task<Result<Guid>>? secondAdd), Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That((await secondAdd!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

            Assert.That(mappings.RemovePlayer(firstComposition.MatchId, firstActor), Is.False);
            Assert.That(mappings.RemoveMatch(secondComposition.MatchId), Is.False);
            Assert.Throws<InvalidOperationException>(
                () => mappings.RegisterPlayer(firstComposition.MatchId, new ActorId(12), Guid.NewGuid()));

            Assert.That(
                firstRuntime.TryExecuteForActor<Guid>(
                    firstActor,
                    (_, player) => Result<Guid>.Success(player.Id),
                    out Task<Result<Guid>>? firstRead),
                Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That((await firstRead!.WaitAsync(TimeSpan.FromSeconds(5))).Value, Is.EqualTo(firstPlayer));

            Assert.That(
                secondRuntime.TryExecuteForActor<Guid>(
                    secondActor,
                    (_, player) => Result<Guid>.Success(player.Id),
                    out Task<Result<Guid>>? secondRead),
                Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That((await secondRead!.WaitAsync(TimeSpan.FromSeconds(5))).Value, Is.EqualTo(secondPlayer));

            MatchId unrelatedMatchId = new MatchId(33);
            Guid unrelatedDomainMatchId = Guid.NewGuid();
            mappings.RegisterMatch(unrelatedMatchId, unrelatedDomainMatchId);
            Assert.That(mappings.TryResolveCoreMatch(unrelatedDomainMatchId, out MatchId resolved), Is.True);
            Assert.That(resolved, Is.EqualTo(unrelatedMatchId));
        }
        finally
        {
            await firstRuntime.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
            await secondRuntime.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
            await firstConsumer.WaitAsync(TimeSpan.FromSeconds(5));
            await secondConsumer.WaitAsync(TimeSpan.FromSeconds(5));
        }

        Assert.That(mappings.TryResolveDomainMatch(firstComposition.MatchId, out _), Is.False);
        Assert.That(mappings.TryResolveDomainMatch(secondComposition.MatchId, out _), Is.False);
        Assert.That(mappings.TryResolveDomainMatch(new MatchId(33), out _), Is.True);
    }

    [Test]
    public async Task IdentityMappingOwner_ReservesCoreAndDomainKeysAgainstOtherRuntimes()
    {
        var mappings = new IdentityMappingRegistry();
        var firstComposition = CoreComposition.Create(new MatchId(41));
        var firstMembership = firstComposition.CreateMatchPlayerRegistry(firstComposition.MatchId, 4);
        Guid sharedDomainMatchId = Guid.NewGuid();
        var firstRuntime = new TrustedMatchRuntime(
            firstComposition.MatchId,
            sharedDomainMatchId,
            new MatchConfig { PlayerCount = 4 },
            new ManualClock(),
            firstMembership,
            mappings,
            4,
            1.0);
        Task consumer = firstRuntime.RunAsync();

        try
        {
            CoreComposition duplicateCoreComposition = CoreComposition.Create(firstComposition.MatchId);
            var duplicateCoreMembership =
                duplicateCoreComposition.CreateMatchPlayerRegistry(duplicateCoreComposition.MatchId, 4);

            Assert.Throws<InvalidOperationException>(() => new TrustedMatchRuntime(
                duplicateCoreComposition.MatchId,
                Guid.NewGuid(),
                new MatchConfig { PlayerCount = 4 },
                new ManualClock(),
                duplicateCoreMembership,
                mappings,
                4,
                1.0));
            Assert.That(duplicateCoreMembership.Register(new ActorId(51)).IsSuccess, Is.True);

            CoreComposition duplicateDomainComposition = CoreComposition.Create(new MatchId(42));
            var duplicateDomainMembership =
                duplicateDomainComposition.CreateMatchPlayerRegistry(duplicateDomainComposition.MatchId, 4);

            Assert.Throws<InvalidOperationException>(() => new TrustedMatchRuntime(
                duplicateDomainComposition.MatchId,
                sharedDomainMatchId,
                new MatchConfig { PlayerCount = 4 },
                new ManualClock(),
                duplicateDomainMembership,
                mappings,
                4,
                1.0));
            Assert.That(duplicateDomainMembership.Register(new ActorId(52)).IsSuccess, Is.True);

            Assert.Throws<InvalidOperationException>(
                () => mappings.RegisterMatch(new MatchId(43), sharedDomainMatchId));
            Assert.That(mappings.TryResolveCoreMatch(sharedDomainMatchId, out MatchId resolvedCore), Is.True);
            Assert.That(resolvedCore, Is.EqualTo(firstComposition.MatchId));
        }
        finally
        {
            await firstRuntime.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
            await consumer.WaitAsync(TimeSpan.FromSeconds(5));
        }

        Assert.DoesNotThrow(() => mappings.RegisterMatch(new MatchId(43), Guid.NewGuid()));

        var replacementRuntime = new TrustedMatchRuntime(
            firstComposition.MatchId,
            sharedDomainMatchId,
            new MatchConfig { PlayerCount = 4 },
            new ManualClock(),
            firstMembership,
            mappings,
            4,
            1.0);
        Task replacementConsumer = replacementRuntime.RunAsync();
        await replacementRuntime.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await replacementConsumer.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(mappings.TryResolveDomainMatch(firstComposition.MatchId, out _), Is.False);
        Assert.That(firstMembership.Register(new ActorId(53)).IsSuccess, Is.True);
    }

    [Test]
    public void Constructor_RequiresExclusiveEmptyMembershipRegistry()
    {
        CoreComposition composition = CoreComposition.Create(new MatchId(17));
        IMatchMembershipRegistry membership = composition.CreateMatchPlayerRegistry(composition.MatchId, 4);
        Assert.That(membership.Register(new ActorId(1)).IsSuccess, Is.True);

        Assert.Throws<ArgumentException>(() => new TrustedMatchRuntime(
            composition.MatchId,
            Guid.NewGuid(),
            new MatchConfig(),
            new ManualClock(),
            membership,
            new IdentityMappingRegistry(),
            4,
            1.0));
    }

    [Test]
    public async Task AddStartTickAndActorOperation_AreSerializedAndCleanedUpOnStop()
    {
        var budget = new ServerResourceBudget(8, 8, 2, 8);
        TrustedMatchRuntime runtime = CreateRuntime(
            out ManualClock clock,
            out IdentityMappingRegistry mappings,
            out IMatchMembershipRegistry membership,
            mailboxCapacity: 4,
            resourceBudget: budget);
        var actorId = new ActorId(29);
        Guid playerId = Guid.NewGuid();
        Task consumer = runtime.RunAsync();

        Assert.That(runtime.TryAddPlayer(actorId, playerId, out Task<Result<Guid>>? add), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(add, Is.Not.Null);
        Result<Guid> added = await add!.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(added.IsSuccess, Is.True);
        Assert.That(added.Value, Is.EqualTo(playerId));
        Assert.That(membership.Contains(actorId), Is.True);
        Assert.That(mappings.TryResolveDomainPlayer(runtime.CoreMatchId, actorId, out Guid mappedPlayer), Is.True);
        Assert.That(mappedPlayer, Is.EqualTo(playerId));

        Assert.That(runtime.TryStartMatch(out Task<Result>? start), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await start!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

        clock.Advance(1);
        Assert.That(runtime.TryTick(1, out Task<Result>? tick), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await tick!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

        Assert.That(
            runtime.TryExecuteForActor<double>(
                actorId,
                (_, player) => Result<double>.Success(player.Vitality),
                out Task<Result<double>>? read),
            Is.EqualTo(MailboxPostResult.Accepted));
        Result<double> playerVitality = await read!.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(playerVitality.IsSuccess, Is.True);
        Assert.That(playerVitality.Value, Is.GreaterThan(0).And.LessThanOrEqualTo(100.0));

        await runtime.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await consumer.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(runtime.State, Is.EqualTo(TrustedMatchRuntimeState.Stopped));
        Assert.That(membership.Count, Is.Zero);
        Assert.That(mappings.TryResolveDomainMatch(runtime.CoreMatchId, out _), Is.False);
        Assert.That(budget.ActiveMatches, Is.Zero);
        Assert.That(budget.PendingCommands, Is.Zero);
    }

    [Test]
    public async Task AddPlayer_RejectsDuplicateDomainPlayerAndCapacityWithoutPartialMembership()
    {
        CoreComposition composition = CoreComposition.Create(new MatchId(27));
        IMatchMembershipRegistry membership = composition.CreateMatchPlayerRegistry(composition.MatchId, 4);
        var runtime = new TrustedMatchRuntime(
            composition.MatchId,
            Guid.NewGuid(),
            new MatchConfig { PlayerCount = 1 },
            new ManualClock(),
            membership,
            new IdentityMappingRegistry(),
            4,
            1.0);
        Task consumer = runtime.RunAsync();
        Guid playerId = Guid.NewGuid();

        Assert.That(runtime.TryAddPlayer(new ActorId(1), playerId, out Task<Result<Guid>>? first), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await first!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

        Assert.That(runtime.TryAddPlayer(new ActorId(2), playerId, out Task<Result<Guid>>? duplicate), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await duplicate!.WaitAsync(TimeSpan.FromSeconds(5))).ErrorCode, Is.EqualTo(CoreErrorCode.Conflict));
        Assert.That(membership.Count, Is.EqualTo(1));

        Assert.That(runtime.TryAddPlayer(new ActorId(3), Guid.NewGuid(), out Task<Result<Guid>>? full), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await full!.WaitAsync(TimeSpan.FromSeconds(5))).ErrorCode, Is.EqualTo(CoreErrorCode.CapacityExceeded));
        Assert.That(membership.Count, Is.EqualTo(1));

        await runtime.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await consumer.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Test]
    public async Task ActorOperation_RejectsUnknownActorWithoutFaultingRuntime()
    {
        TrustedMatchRuntime runtime = CreateRuntime(out _, out _, out _, mailboxCapacity: 4);
        Task consumer = runtime.RunAsync();

        Assert.That(runtime.TryAddPlayer(new ActorId(1), Guid.NewGuid(), out Task<Result<Guid>>? add), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await add!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

        Assert.That(
            runtime.TryExecuteForActor<int>(
                new ActorId(2),
                (_, _) => Result<int>.Success(1),
                out Task<Result<int>>? operation),
            Is.EqualTo(MailboxPostResult.Accepted));
        Result<int> result = await operation!.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
        Assert.That(runtime.State, Is.EqualTo(TrustedMatchRuntimeState.Running));

        await runtime.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await consumer.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Test]
    public async Task ConsumerFault_FaultStopsRuntimeAndCompletesQueuedOperationsAsAbandoned()
    {
        TrustedMatchRuntime runtime = CreateRuntime(out _, out IdentityMappingRegistry mappings, out IMatchMembershipRegistry membership, mailboxCapacity: 1);
        Task consumer = runtime.RunAsync();
        var actorId = new ActorId(44);
        Assert.That(runtime.TryAddPlayer(actorId, Guid.NewGuid(), out Task<Result<Guid>>? add), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await add!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

        using var entered = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);

        Assert.That(
            runtime.TryExecuteForActor<int>(
                actorId,
                (_, _) =>
                {
                    entered.Set();
                    if (!release.Wait(TimeSpan.FromSeconds(5)))
                        throw new TimeoutException("The test did not release the active operation.");
                    throw new InvalidOperationException("synthetic Domain handler fault");
                },
                out Task<Result<int>>? active),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(entered.Wait(TimeSpan.FromSeconds(5)), Is.True);

        Assert.That(
            runtime.TryExecuteForActor<int>(
                actorId,
                (_, _) => Result<int>.Success(2),
                out Task<Result<int>>? queued),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(runtime.TryTick(1, out Task<Result>? rejected), Is.EqualTo(MailboxPostResult.Full));
        Assert.That(rejected, Is.Null);

        release.Set();
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await active!.WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await consumer.WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAsync<MatchOperationAbandonedException>(async () => await queued!.WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.That(runtime.State, Is.EqualTo(TrustedMatchRuntimeState.Faulted));
        Assert.That(runtime.Fault, Is.TypeOf<InvalidOperationException>());

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await runtime.StopAsync());
        Assert.That(membership.Count, Is.Zero);
        Assert.That(mappings.TryResolveDomainMatch(runtime.CoreMatchId, out _), Is.False);
    }

    private static TrustedMatchRuntime CreateRuntime(
        out ManualClock clock,
        out IdentityMappingRegistry mappings,
        out IMatchMembershipRegistry membership,
        int mailboxCapacity,
        double maximumFrameDeltaSignalSeconds = 1.0,
        ServerResourceBudget? resourceBudget = null)
    {
        CoreComposition composition = CoreComposition.Create(new MatchId(17));
        clock = new ManualClock();
        mappings = new IdentityMappingRegistry();
        membership = composition.CreateMatchPlayerRegistry(composition.MatchId, 4);
        return new TrustedMatchRuntime(
            composition.MatchId,
            Guid.NewGuid(),
            new MatchConfig { PlayerCount = 4 },
            clock,
            membership,
            mappings,
            mailboxCapacity,
            maximumFrameDeltaSignalSeconds,
            resourceBudget);
    }
}
