namespace CostOfStaying.Host.Tests;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CostOfStaying;
using CostOfStaying.Core;
using CostOfStaying.Core.Contracts;
using CostOfStaying.Core.Domain;
using CostOfStaying.Domain;
using CostOfStaying.Server.Runtime;
using NUnit.Framework;
using DomainMatch = CostOfStaying.Domain.Match;
using DomainPlayer = CostOfStaying.Domain.Player;

[TestFixture]
public sealed class TrustedMatchRuntimeAtomicityTests
{
    [Test]
    public async Task RejectedActorOperation_LeavesDomainStateAndEventsUnchanged()
    {
        TrustedMatchRuntime runtime = CreateRuntime(out _, out _, out _, mailboxCapacity: 4);
        Task consumer = runtime.RunAsync();
        var actorId = new ActorId(1);

        Assert.That(runtime.TryAddPlayer(actorId, Guid.NewGuid(), out Task<Result<Guid>>? add), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await add!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);
        Assert.That(runtime.TryStartMatch(out Task<Result>? start), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await start!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

        MatchSnapshot before = await SnapshotAsync(runtime, actorId);
        Assert.That(before.Events, Is.Not.Empty);

        Assert.That(
            runtime.TryExecuteForActor<int>(
                actorId,
                (_, _) => Result<int>.Failure(CoreErrorCode.InvalidArgument),
                out Task<Result<int>>? rejected),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await rejected!.WaitAsync(TimeSpan.FromSeconds(5))).ErrorCode, Is.EqualTo(CoreErrorCode.InvalidArgument));

        MatchSnapshot after = await SnapshotAsync(runtime, actorId);
        Assert.That(after.Events, Is.EqualTo(before.Events));
        Assert.That(after.PlayerStates, Is.EqualTo(before.PlayerStates));
        Assert.That(after.MatchState, Is.EqualTo(before.MatchState));
        Assert.That(runtime.State, Is.EqualTo(TrustedMatchRuntimeState.Running));

        await runtime.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await consumer.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Test]
    public async Task SecondStartMatch_FailsWithoutStateOrEventChange()
    {
        TrustedMatchRuntime runtime = CreateRuntime(out _, out _, out _, mailboxCapacity: 4);
        Task consumer = runtime.RunAsync();
        var actorId = new ActorId(1);

        Assert.That(runtime.TryAddPlayer(actorId, Guid.NewGuid(), out Task<Result<Guid>>? add), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await add!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);
        Assert.That(runtime.TryStartMatch(out Task<Result>? start), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await start!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

        MatchSnapshot before = await SnapshotAsync(runtime, actorId);

        Assert.That(runtime.TryStartMatch(out Task<Result>? second), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await second!.WaitAsync(TimeSpan.FromSeconds(5))).ErrorCode, Is.EqualTo(CoreErrorCode.InvalidState));

        MatchSnapshot after = await SnapshotAsync(runtime, actorId);
        Assert.That(after.MatchState, Is.EqualTo(MatchState.Running));
        Assert.That(after.Events, Is.EqualTo(before.Events));
        Assert.That(after.PlayerStates, Is.EqualTo(before.PlayerStates));

        await runtime.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await consumer.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Test]
    public async Task ExternalMembershipAlias_CannotMutateRegistryWhileRuntimeOwnsIt()
    {
        TrustedMatchRuntime runtime = CreateRuntime(out _, out _, out IMatchMembershipRegistry membership, mailboxCapacity: 4);
        Task consumer = runtime.RunAsync();
        var actorId = new ActorId(1);

        Assert.That(runtime.TryAddPlayer(actorId, Guid.NewGuid(), out Task<Result<Guid>>? add), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await add!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);
        Assert.That(runtime.TryStartMatch(out Task<Result>? start), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await start!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

        Assert.That(membership.Remove(actorId).ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
        Assert.That(membership.Register(new ActorId(3)).ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));

        Assert.That(
            runtime.TryExecuteForActor<int>(
                actorId,
                (_, _) => Result<int>.Success(7),
                out Task<Result<int>>? operation),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await operation!.WaitAsync(TimeSpan.FromSeconds(5))).Value, Is.EqualTo(7));
        Assert.That(membership.Contains(actorId), Is.True);
        Assert.That(membership.Contains(new ActorId(3)), Is.False);

        await runtime.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await consumer.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(membership.Count, Is.Zero);
        Assert.That(membership.Register(new ActorId(3)).IsSuccess, Is.True);
    }

    [Test]
    public async Task ExternalIdentityMappingAlias_CannotMutateLiveMatchScope()
    {
        TrustedMatchRuntime runtime = CreateRuntime(
            out _,
            out IdentityMappingRegistry mappings,
            out _,
            mailboxCapacity: 4);
        Task consumer = runtime.RunAsync();
        var actorId = new ActorId(1);
        Guid playerId = Guid.NewGuid();

        try
        {
            Assert.That(
                runtime.TryAddPlayer(actorId, playerId, out Task<Result<Guid>>? add),
                Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That((await add!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);
            Assert.That(runtime.TryStartMatch(out Task<Result>? start), Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That((await start!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

            Assert.That(
                mappings.RemovePlayer(runtime.CoreMatchId, actorId),
                Is.False,
                "An external registry alias must not remove a player mapping owned by a live runtime.");
            Assert.That(
                mappings.RemoveMatch(runtime.CoreMatchId),
                Is.False,
                "An external registry alias must not remove the match mapping owned by a live runtime.");
            Assert.Throws<InvalidOperationException>(
                () => mappings.RegisterPlayer(runtime.CoreMatchId, new ActorId(99), Guid.NewGuid()));

            MatchId unrelatedMatchId = new MatchId(99);
            Guid unrelatedDomainMatchId = Guid.NewGuid();
            mappings.RegisterMatch(unrelatedMatchId, unrelatedDomainMatchId);
            mappings.RegisterPlayer(unrelatedMatchId, new ActorId(99), Guid.NewGuid());
            Assert.That(mappings.TryResolveDomainMatch(unrelatedMatchId, out Guid resolvedUnrelated), Is.True);
            Assert.That(resolvedUnrelated, Is.EqualTo(unrelatedDomainMatchId));

            Assert.That(
                runtime.TryExecuteForActor<Guid>(
                    actorId,
                    (_, player) => Result<Guid>.Success(player.Id),
                    out Task<Result<Guid>>? operation),
                Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That((await operation!.WaitAsync(TimeSpan.FromSeconds(5))).Value, Is.EqualTo(playerId));

            Assert.That(mappings.TryResolveDomainPlayer(runtime.CoreMatchId, actorId, out Guid resolvedPlayer), Is.True);
            Assert.That(resolvedPlayer, Is.EqualTo(playerId));
        }
        finally
        {
            await runtime.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
            await consumer.WaitAsync(TimeSpan.FromSeconds(5));
        }

        Assert.That(mappings.TryResolveDomainMatch(runtime.CoreMatchId, out _), Is.False);
        Assert.That(mappings.TryResolveDomainPlayer(runtime.CoreMatchId, actorId, out _), Is.False);
        Assert.That(mappings.TryResolveDomainMatch(new MatchId(99), out _), Is.True);
        mappings.RegisterMatch(runtime.CoreMatchId, Guid.NewGuid());
    }

    [Test]
    public async Task TickExecutesBetweenActorOperationsInPostedOrder()
    {
        TrustedMatchRuntime runtime = CreateRuntime(out ManualClock clock, out _, out _, mailboxCapacity: 8);
        Task consumer = runtime.RunAsync();
        var actorId = new ActorId(1);

        Assert.That(runtime.TryAddPlayer(actorId, Guid.NewGuid(), out Task<Result<Guid>>? add), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await add!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);
        Assert.That(runtime.TryStartMatch(out Task<Result>? start), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await start!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

        using var entered = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        Assert.That(
            runtime.TryExecuteForActor<int>(
                actorId,
                (_, _) =>
                {
                    entered.Set();
                    if (!release.Wait(TimeSpan.FromSeconds(30)))
                        throw new TimeoutException("The test did not release the active operation.");
                    return Result<int>.Success(0);
                },
                out Task<Result<int>>? gate),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(entered.Wait(TimeSpan.FromSeconds(5)), Is.True);

        Assert.That(
            runtime.TryExecuteForActor<double>(
                actorId,
                (_, player) => Result<double>.Success(player.Vitality),
                out Task<Result<double>>? beforeTick),
            Is.EqualTo(MailboxPostResult.Accepted));
        clock.Advance(1);
        Assert.That(runtime.TryTick(1, out Task<Result>? tick), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(
            runtime.TryExecuteForActor<double>(
                actorId,
                (_, player) => Result<double>.Success(player.Vitality),
                out Task<Result<double>>? afterTick),
            Is.EqualTo(MailboxPostResult.Accepted));

        release.Set();
        double vitalityBeforeTick = (await beforeTick!.WaitAsync(TimeSpan.FromSeconds(5))).Value;
        Assert.That((await tick!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);
        double vitalityAfterTick = (await afterTick!.WaitAsync(TimeSpan.FromSeconds(5))).Value;

        Assert.That(vitalityBeforeTick, Is.GreaterThan(0.0));
        Assert.That(vitalityAfterTick, Is.LessThan(vitalityBeforeTick));

        await runtime.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await consumer.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Test]
    public async Task DomainMutationThenUnhandledException_FaultStopsWithoutPublishingSuccess()
    {
        Guid playerA = Guid.NewGuid();
        Guid playerB = Guid.NewGuid();
        (TrustedMatchRuntime Runtime, Task Consumer, ManualClock Clock) started =
            CreateStartedRuntimeWithTwoPlayers(playerA, playerB, mailboxCapacity: 4);
        TrustedMatchRuntime runtime = started.Runtime;
        ManualClock clock = started.Clock;

        clock.Advance(1.5);
        Assert.That(runtime.TryTick(1.5, out Task<Result>? collapseTick), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await collapseTick!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

        using var entered = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        Match.TransferResult transferOutcome = Match.TransferResult.RejectedNoDebuff;
        Assert.That(
            runtime.TryExecuteForActor<int>(
                new ActorId(1),
                (match, player) =>
                {
                    entered.Set();
                    if (!release.Wait(TimeSpan.FromSeconds(30)))
                        throw new TimeoutException("The test did not release the active operation.");
                    transferOutcome = match.TryTransfer(player.Id, playerB, 1.0, "fault-t1");
                    if (transferOutcome != Match.TransferResult.Success)
                        return Result<int>.Failure(CoreErrorCode.InvalidState);
                    throw new InvalidOperationException("synthetic post-mutation handler fault");
                },
                out Task<Result<int>>? active),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(entered.Wait(TimeSpan.FromSeconds(5)), Is.True);

        Assert.That(
            runtime.TryExecuteForActor<int>(
                new ActorId(1),
                (_, _) => Result<int>.Success(2),
                out Task<Result<int>>? queued),
            Is.EqualTo(MailboxPostResult.Accepted));

        release.Set();
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await active!.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.That(transferOutcome, Is.EqualTo(Match.TransferResult.Success));
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await started.Consumer.WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAsync<MatchOperationAbandonedException>(async () => await queued!.WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.That(runtime.State, Is.EqualTo(TrustedMatchRuntimeState.Faulted));
        Assert.That(runtime.Fault, Is.TypeOf<InvalidOperationException>());
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await runtime.StopAsync());
    }

    [Test]
    public async Task StopAsync_RejectsFurtherPostsWithCompleted()
    {
        TrustedMatchRuntime runtime = CreateRuntime(out _, out _, out _, mailboxCapacity: 4);
        Task consumer = runtime.RunAsync();
        var actorId = new ActorId(1);

        Assert.That(runtime.TryAddPlayer(actorId, Guid.NewGuid(), out Task<Result<Guid>>? add), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await add!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

        await runtime.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await consumer.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(
            runtime.TryExecuteForActor<int>(
                actorId,
                (_, _) => Result<int>.Success(1),
                out Task<Result<int>>? completion),
            Is.EqualTo(MailboxPostResult.Completed));
        Assert.That(completion, Is.Null);
        Assert.That(runtime.TryStartMatch(out _), Is.EqualTo(MailboxPostResult.Completed));
        Assert.That(runtime.TryTick(1, out _), Is.EqualTo(MailboxPostResult.Completed));
    }

    [Test]
    public async Task DeterministicReplay_SameCommandSequence_ProducesIdenticalEventTraceAndState()
    {
        Guid playerA = Guid.NewGuid();
        Guid playerB = Guid.NewGuid();
        Guid domainMatchId = Guid.NewGuid();

        (TrustedMatchRuntime Runtime, Task Consumer, ManualClock Clock) first =
            CreateStartedRuntimeWithTwoPlayers(playerA, playerB, domainMatchId: domainMatchId);
        ReplayTrace firstTrace = await RunReplayScriptAsync(first.Runtime, first.Clock, playerA, playerB);
        await StopAsync(first.Runtime, first.Consumer);

        (TrustedMatchRuntime Runtime, Task Consumer, ManualClock Clock) second =
            CreateStartedRuntimeWithTwoPlayers(playerA, playerB, domainMatchId: domainMatchId);
        ReplayTrace secondTrace = await RunReplayScriptAsync(second.Runtime, second.Clock, playerA, playerB);
        await StopAsync(second.Runtime, second.Consumer);

        Assert.That(secondTrace.Events, Is.EqualTo(firstTrace.Events));
        Assert.That(secondTrace.SourceVitality, Is.EqualTo(firstTrace.SourceVitality).Within(1e-9));
        Assert.That(secondTrace.SourceBetrayalPoints, Is.EqualTo(firstTrace.SourceBetrayalPoints));
        Assert.That(secondTrace.SourceDebuffIds, Is.EqualTo(firstTrace.SourceDebuffIds));
        Assert.That(secondTrace.TargetDebuffIds, Is.EqualTo(firstTrace.TargetDebuffIds));
        Assert.That(secondTrace.TransferResult, Is.EqualTo(firstTrace.TransferResult));
    }

    private static async Task<MatchSnapshot> SnapshotAsync(TrustedMatchRuntime runtime, ActorId actorId)
    {
        Assert.That(
            runtime.TryExecuteForActor<MatchSnapshot>(
                actorId,
                (match, player) => Result<MatchSnapshot>.Success(MatchSnapshot.Capture(match, player)),
                out Task<Result<MatchSnapshot>>? snapshot),
            Is.EqualTo(MailboxPostResult.Accepted));
        Result<MatchSnapshot> result = await snapshot!.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(result.IsSuccess, Is.True);
        return result.Value;
    }

    private static (TrustedMatchRuntime Runtime, Task Consumer, ManualClock Clock) CreateStartedRuntimeWithTwoPlayers(
        Guid playerA,
        Guid playerB,
        int mailboxCapacity = 8,
        Guid? domainMatchId = null)
    {
        TrustedMatchRuntime runtime = CreateRuntime(
            out ManualClock clock,
            out _,
            out _,
            mailboxCapacity,
            domainMatchId: domainMatchId);
        Task consumer = runtime.RunAsync();
        Assert.That(runtime.TryAddPlayer(new ActorId(1), playerA, out Task<Result<Guid>>? addA), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(addA!.WaitAsync(TimeSpan.FromSeconds(5)).Result.IsSuccess, Is.True);
        Assert.That(runtime.TryAddPlayer(new ActorId(2), playerB, out Task<Result<Guid>>? addB), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(addB!.WaitAsync(TimeSpan.FromSeconds(5)).Result.IsSuccess, Is.True);
        Assert.That(runtime.TryStartMatch(out Task<Result>? start), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(start!.WaitAsync(TimeSpan.FromSeconds(5)).Result.IsSuccess, Is.True);
        return (runtime, consumer, clock);
    }

    private static async Task<ReplayTrace> RunReplayScriptAsync(
        TrustedMatchRuntime runtime,
        ManualClock clock,
        Guid playerA,
        Guid playerB)
    {
        clock.Advance(1.5);
        Assert.That(runtime.TryTick(1.5, out Task<Result>? collapseTick), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await collapseTick!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

        Match.TransferResult transferResult = Match.TransferResult.RejectedNoDebuff;
        Assert.That(
            runtime.TryExecuteForActor<int>(
                new ActorId(1),
                (match, player) => Result<int>.Success((int)(transferResult = match.TryTransfer(playerA, playerB, 1.0, "replay-t1"))),
                out Task<Result<int>>? transfer),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await transfer!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

        clock.Advance(1);
        Assert.That(runtime.TryTick(1, out Task<Result>? settleTick), Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await settleTick!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

        var trace = new ReplayTrace();
        Assert.That(
            runtime.TryExecuteForActor<int>(
                new ActorId(1),
                (match, player) =>
                {
                    trace.Events = match.Events.Select(e => $"{e.Kind}@{e.AtSeconds}|{e.PlayerId}|{e.TargetId}|{e.Detail}").ToList();
                    trace.SourceVitality = player.Vitality;
                    trace.SourceBetrayalPoints = player.BetrayalPoints;
                    trace.SourceDebuffIds = player.Debuffs.Select(d => d.Id).ToList();
                    trace.TargetDebuffIds = match.Players[playerB].Debuffs.Select(d => d.Id).ToList();
                    trace.TransferResult = transferResult;
                    return Result<int>.Success(0);
                },
                out Task<Result<int>>? snapshot),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That((await snapshot!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);
        return trace;
    }

    private static async Task StopAsync(TrustedMatchRuntime runtime, Task consumer)
    {
        await runtime.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await consumer.WaitAsync(TimeSpan.FromSeconds(5));
    }

    private static TrustedMatchRuntime CreateRuntime(
        out ManualClock clock,
        out IdentityMappingRegistry mappings,
        out IMatchMembershipRegistry membership,
        int mailboxCapacity,
        Guid? domainMatchId = null)
    {
        CoreComposition composition = CoreComposition.Create(new MatchId(17));
        clock = new ManualClock();
        mappings = new IdentityMappingRegistry();
        membership = composition.CreateMatchPlayerRegistry(composition.MatchId, 4);
        return new TrustedMatchRuntime(
            composition.MatchId,
            domainMatchId ?? Guid.NewGuid(),
            new MatchConfig
            {
                PlayerCount = 4,
                CollapseIntervalSeconds = 1.0,
                CollapseIntervalThreeAliveSeconds = 1.0
            },
            clock,
            membership,
            mappings,
            mailboxCapacity,
            2.0);
    }

    private sealed record MatchSnapshot(
        MatchState MatchState,
        IReadOnlyList<string> Events,
        IReadOnlyList<string> PlayerStates)
    {
        public static MatchSnapshot Capture(DomainMatch match, DomainPlayer player)
        {
            var states = new List<string>();
            foreach (KeyValuePair<Guid, DomainPlayer> entry in match.Players)
            {
                DomainPlayer candidate = entry.Value;
                states.Add($"{entry.Key}|{candidate.State}|{candidate.Vitality}|{candidate.BetrayalPoints}|{string.Join(';', candidate.Debuffs.Select(d => d.Id))}");
            }

            return new MatchSnapshot(
                match.State,
                match.Events.Select(e => $"{e.Kind}@{e.AtSeconds}|{e.PlayerId}|{e.TargetId}|{e.Detail}").ToList(),
                states);
        }
    }

    private sealed class ReplayTrace
    {
        public List<string> Events { get; set; } = new();
        public double SourceVitality { get; set; }
        public int SourceBetrayalPoints { get; set; }
        public List<string> SourceDebuffIds { get; set; } = new();
        public List<string> TargetDebuffIds { get; set; } = new();
        public Match.TransferResult TransferResult { get; set; }
    }
}
