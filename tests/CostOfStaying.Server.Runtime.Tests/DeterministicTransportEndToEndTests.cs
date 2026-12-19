namespace CostOfStaying.Server.Runtime.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using CostOfStaying;
    using CostOfStaying.Core;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;
    using CostOfStaying.Domain;
    using CostOfStaying.Host;
    using NUnit.Framework;
    using DomainMatch = CostOfStaying.Domain.Match;
    using DomainPlayer = CostOfStaying.Domain.Player;

    [TestFixture]
    public sealed class DeterministicTransportEndToEndTests
    {
        private static readonly Guid DomainMatchId = new("2f1a6c9e-0000-0000-0000-0000000000f1");
        private static readonly Guid DomainPlayerId = new("2f1a6c9e-0000-0000-0000-0000000000a1");

        [Test]
        public async Task ImpairedLink_RetransmissionsAreRejectedBeforeDomain_AndUniqueCommandsRunOnce()
        {
            EndToEndRun run = await RunImpairedChainAsync(seed: 517);

            Assert.That(run.ScheduledCount, Is.EqualTo(14));
            Assert.That(run.DroppedCount, Is.LessThanOrEqualTo(run.ScheduledCount));
            Assert.That(run.DeliveredCount, Is.GreaterThanOrEqualTo(run.AcceptedAdmissionCount));
            Assert.That(run.AcceptedAdmissionCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(run.AcceptedAdmissionCount, Is.EqualTo(run.HandlerCompletedCount));

            foreach (string traceEntry in run.Trace)
            {
                if (traceEntry.StartsWith("admit:", StringComparison.Ordinal) &&
                    !traceEntry.EndsWith(":accepted", StringComparison.Ordinal))
                {
                    Assert.That(traceEntry.EndsWith(":InvalidState", StringComparison.Ordinal), Is.True,
                        $"Unexpected admission outcome: {traceEntry}");
                }
            }

            Assert.That(run.PerSequenceAcceptedCounts.Values, Has.All.EqualTo(1));
            Assert.That(run.Final.Events, Is.EqualTo(run.Baseline.Events));
            Assert.That(run.Final.PlayerStates, Is.EqualTo(run.Baseline.PlayerStates));
            Assert.That(run.Final.MatchState, Is.EqualTo(run.Baseline.MatchState));
            Assert.That(run.StateBeforeStop, Is.EqualTo(TrustedMatchRuntimeState.Running));
        }

        [Test]
        public async Task ImpairedLink_SameSeedAndInputs_ProduceIdenticalEndToEndTrace()
        {
            EndToEndRun first = await RunImpairedChainAsync(seed: 517);
            EndToEndRun second = await RunImpairedChainAsync(seed: 517);

            Assert.That(second.Trace, Is.EqualTo(first.Trace));
            Assert.That(second.Final.Events, Is.EqualTo(first.Final.Events));
            Assert.That(second.Final.PlayerStates, Is.EqualTo(first.Final.PlayerStates));
            Assert.That(second.AcceptedAdmissionCount, Is.EqualTo(first.AcceptedAdmissionCount));
            Assert.That(second.HandlerCompletedCount, Is.EqualTo(first.HandlerCompletedCount));
            Assert.That(second.DroppedCount, Is.EqualTo(first.DroppedCount));
            Assert.That(second.DeliveredCount, Is.EqualTo(first.DeliveredCount));
        }

        private static async Task<EndToEndRun> RunImpairedChainAsync(uint seed)
        {
            var matchId = new MatchId(91);
            CoreComposition composition = CoreComposition.Create(matchId);
            SessionRegistry sessions = composition.CreateSessionRegistry(4);
            IMatchPlayerRegistry membership = composition.CreateMatchPlayerRegistry(matchId, 4);
            CommandAdmissionQueue<string> queue = composition.CreateCommandAdmissionQueue<string>(32, 8, 16);
            IMatchCommandAdmissionService<string> admission =
                composition.CreateMatchCommandAdmissionService(sessions, membership, queue);

            var actorId = new ActorId(91);
            ISessionLifecycle session = composition.CreateSessionLifecycle(new SessionId(91));
            Assert.That(sessions.Register(session).IsSuccess, Is.True);
            Assert.That(session.TryAuthenticate(actorId).IsSuccess, Is.True);

            var clock = new ManualClock();
            var mappings = new IdentityMappingRegistry();
            var runtime = new TrustedMatchRuntime(
                matchId,
                DomainMatchId,
                new MatchConfig { PlayerCount = 1 },
                clock,
                membership,
                mappings,
                mailboxCapacity: 16,
                maximumFrameDeltaSignalSeconds: 1.0);
            Task consumer = runtime.RunAsync();

            Assert.That(
                runtime.TryAddPlayer(actorId, DomainPlayerId, out Task<Result<Guid>>? add),
                Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That((await add!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);
            Assert.That(runtime.TryStartMatch(out Task<Result>? start), Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That((await start!.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);

            ChainSnapshot baseline = await CaptureSnapshotAsync(runtime, actorId);

            var link = new DeterministicTransportLink(
                new TransportImpairmentProfile(0, 3, 150, 200, 32, 16),
                seed);

            var trace = new List<string>();
            int scheduledCount = 0;
            int droppedCount = 0;

            for (byte sequence = 1; sequence <= 12; sequence++)
            {
                TransportImpairmentScheduleResult scheduled = link.Schedule(0, new byte[] { sequence });
                scheduledCount++;
                if (scheduled == TransportImpairmentScheduleResult.Dropped)
                    droppedCount++;
                trace.Add($"schedule:{sequence}:{scheduled}");
            }

            trace.Add("retransmit:3");
            trace.Add("retransmit:7");
            ScheduleRetransmission(link, 3, ref scheduledCount, ref droppedCount, trace);
            ScheduleRetransmission(link, 7, ref scheduledCount, ref droppedCount, trace);

            var perSequenceAccepted = new Dictionary<int, int>();
            int deliveredCount = 0;
            int acceptedAdmissionCount = 0;
            int handlerCompletedCount = 0;

            for (long tick = 0; tick <= 6; tick++)
            {
                IReadOnlyList<ScheduledTransportFrame> frames = link.AdvanceTo(tick);
                deliveredCount += frames.Count;

                foreach (ScheduledTransportFrame frame in frames)
                {
                    int sequence = frame.Frame[0];
                    Result admitted = admission.TryAdmit(new CommandEnvelope<string>(
                        session.SessionId,
                        new CommandSequenceId((byte)sequence),
                        new ServerTick(checked((ulong)frame.DeliveryTick)),
                        $"command-{sequence}"));

                    if (admitted.IsSuccess)
                    {
                        acceptedAdmissionCount++;
                        perSequenceAccepted[sequence] = perSequenceAccepted.GetValueOrDefault(sequence) + 1;
                    }

                    trace.Add($"deliver:{frame.MessageSequence}:{sequence}:{frame.IsDuplicate}:{admitted}");
                }

                while (queue.PendingCount > 0)
                {
                    Result<AuthenticatedCommand<string>> handoff = admission.TryTakeNext();
                    Assert.That(handoff.IsSuccess, Is.True);

                    Assert.That(
                        runtime.TryExecuteForActor<int>(
                            handoff.Value.ActorId,
                            (_, _) => Result<int>.Success(1),
                            out Task<Result<int>>? operation),
                        Is.EqualTo(MailboxPostResult.Accepted));
                    Result<int> outcome = await operation!.WaitAsync(TimeSpan.FromSeconds(5));
                    Assert.That(outcome.IsSuccess, Is.True);
                    handlerCompletedCount++;
                    trace.Add($"execute:{handoff.Value.ActorId.Value}:{handoff.Value.Command}");
                }
            }

            ChainSnapshot final = await CaptureSnapshotAsync(runtime, actorId);
            TrustedMatchRuntimeState stateBeforeStop = runtime.State;

            await runtime.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
            await consumer.WaitAsync(TimeSpan.FromSeconds(5));

            return new EndToEndRun(
                trace,
                scheduledCount,
                droppedCount,
                deliveredCount,
                acceptedAdmissionCount,
                handlerCompletedCount,
                perSequenceAccepted,
                baseline,
                final,
                stateBeforeStop);
        }

        private static void ScheduleRetransmission(
            DeterministicTransportLink link,
            byte sequence,
            ref int scheduledCount,
            ref int droppedCount,
            List<string> trace)
        {
            TransportImpairmentScheduleResult scheduled = link.Schedule(0, new byte[] { sequence });
            scheduledCount++;
            if (scheduled == TransportImpairmentScheduleResult.Dropped)
                droppedCount++;
            trace.Add($"schedule:retransmit-{sequence}:{scheduled}");
        }

        private static async Task<ChainSnapshot> CaptureSnapshotAsync(TrustedMatchRuntime runtime, ActorId actorId)
        {
            Assert.That(
                runtime.TryExecuteForActor<ChainSnapshot>(
                    actorId,
                    (match, player) => Result<ChainSnapshot>.Success(ChainSnapshot.Capture(match, player)),
                    out Task<Result<ChainSnapshot>>? snapshot),
                Is.EqualTo(MailboxPostResult.Accepted));
            Result<ChainSnapshot> result = await snapshot!.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.That(result.IsSuccess, Is.True);
            return result.Value;
        }

        private sealed record ChainSnapshot(
            MatchState MatchState,
            IReadOnlyList<string> Events,
            IReadOnlyList<string> PlayerStates)
        {
            public static ChainSnapshot Capture(DomainMatch match, DomainPlayer player)
            {
                var states = new List<string>();
                foreach (KeyValuePair<Guid, DomainPlayer> entry in match.Players)
                {
                    DomainPlayer candidate = entry.Value;
                    states.Add(
                        $"{entry.Key}|{candidate.State}|{candidate.Vitality}|{candidate.BetrayalPoints}|" +
                        $"{string.Join(';', candidate.Debuffs.Select(d => d.Id))}");
                }

                return new ChainSnapshot(
                    match.State,
                    match.Events.Select(e => $"{e.Kind}@{e.AtSeconds}|{e.PlayerId}|{e.TargetId}|{e.Detail}").ToList(),
                    states);
            }
        }

        private sealed record EndToEndRun(
            List<string> Trace,
            int ScheduledCount,
            int DroppedCount,
            int DeliveredCount,
            int AcceptedAdmissionCount,
            int HandlerCompletedCount,
            Dictionary<int, int> PerSequenceAcceptedCounts,
            ChainSnapshot Baseline,
            ChainSnapshot Final,
            TrustedMatchRuntimeState StateBeforeStop);
    }
}
