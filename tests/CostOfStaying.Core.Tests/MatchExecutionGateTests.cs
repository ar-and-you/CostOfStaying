namespace CostOfStaying.Core.Tests
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using CostOfStaying;
    using CostOfStaying.Core;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;
    using CostOfStaying.Core.Services;
    using NUnit.Framework;

    [TestFixture]
    public sealed class MatchExecutionGateTests
    {
        private sealed class AllowAllPolicy : IMatchCommandAuthorizationPolicy<string>
        {
            public int Calls { get; private set; }

            public Result Authorize(MatchCommandAuthorizationContext<string> context)
            {
                Calls++;
                return Result.Success();
            }
        }

        [Test]
        public void CoreComposition_ReturnsOneSharedExecutionGatePerMatchScope()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(45));

            Assert.That(
                composition.CreateMatchExecutionGate(),
                Is.SameAs(composition.CreateMatchExecutionGate()));
        }

        [Test]
        public void TryExecute_RejectsReentrantEntry()
        {
            MatchExecutionGate gate = CoreComposition.Create(new MatchId(41)).CreateMatchExecutionGate();
            Result nested = Result.Success();

            Result outer = gate.TryExecute(() =>
            {
                nested = gate.TryExecute(() => { });
            });

            Assert.That(outer.IsSuccess, Is.True);
            Assert.That(nested.ErrorCode, Is.EqualTo(CoreErrorCode.Conflict));
            Assert.That(gate.TryExecute(() => { }).IsSuccess, Is.True);
        }

        [Test]
        public void TryExecute_RejectsConcurrentEntryWithoutRunningSecondOperation()
        {
            MatchExecutionGate gate = CoreComposition.Create(new MatchId(42)).CreateMatchExecutionGate();
            using (var entered = new ManualResetEventSlim(false))
            using (var release = new ManualResetEventSlim(false))
            {
                Task<Result> first = Task.Run(() => gate.TryExecute(() =>
                {
                    entered.Set();
                    if (!release.Wait(TimeSpan.FromSeconds(5)))
                        throw new TimeoutException("Test did not release the first operation.");
                }));

                Assert.That(entered.Wait(TimeSpan.FromSeconds(5)), Is.True);
                bool secondOperationRan = false;
                Result second = gate.TryExecute(() => secondOperationRan = true);
                release.Set();

                Assert.That(first.GetAwaiter().GetResult().IsSuccess, Is.True);
                Assert.That(second.ErrorCode, Is.EqualTo(CoreErrorCode.Conflict));
                Assert.That(secondOperationRan, Is.False);
            }
        }

        [Test]
        public void TryExecute_MapsHandlerExceptionAndReleasesWriterGuard()
        {
            MatchExecutionGate gate = CoreComposition.Create(new MatchId(43)).CreateMatchExecutionGate();

            Result failed = gate.TryExecute(() => throw new InvalidOperationException("injected"));
            Result subsequent = gate.TryExecute(() => { });

            Assert.That(failed.ErrorCode, Is.EqualTo(CoreErrorCode.Unavailable));
            Assert.That(subsequent.IsSuccess, Is.True);
        }

        [Test]
        public void TryExecute_NotifiesDiagnosticsAfterReleasingGuardAndIsolatesSubscriberFailures()
        {
            MatchExecutionGate gate = CoreComposition.Create(new MatchId(56)).CreateMatchExecutionGate();
            var expected = new InvalidOperationException("injected");
            Exception? observed = null;
            Result diagnosticsReentry = Result.Failure(CoreErrorCode.Unavailable);

            gate.ExecutionFaulted += _ => throw new InvalidOperationException("diagnostics failure");
            gate.ExecutionFaulted += exception =>
            {
                observed = exception;
                diagnosticsReentry = gate.TryExecute(() => { });
            };

            Result failed = gate.TryExecute(() => throw expected);

            Assert.That(failed.ErrorCode, Is.EqualTo(CoreErrorCode.Unavailable));
            Assert.That(observed, Is.SameAs(expected));
            Assert.That(diagnosticsReentry.IsSuccess, Is.True);
            Assert.That(gate.TryExecute(() => { }).IsSuccess, Is.True);
        }

        [Test]
        public void TryTakeNextAndExecute_DequeuesAndRunsHandlerInsideWriterGuard()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(50));
            SessionRegistry sessions = composition.CreateSessionRegistry(4);
            IMatchPlayerRegistry players = composition.CreateMatchPlayerRegistry(composition.MatchId, 4);
            CommandAdmissionQueue<string> queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            IMatchCommandAdmissionService<string> admission =
                composition.CreateMatchCommandAdmissionService(sessions, players, queue);
            ActorId actorId = new ActorId(70);
            var session = new SessionLifecycle(new SessionId(70));
            Assert.That(sessions.Register(session).IsSuccess, Is.True);
            Assert.That(session.TryAuthenticate(actorId).IsSuccess, Is.True);
            Assert.That(players.RegisterLegacyAccount(composition.CreateVitalityAccount(actorId)).IsSuccess, Is.True);
            Assert.That(admission.TryAdmit(new CommandEnvelope<string>(
                session.SessionId, new CommandSequenceId(1), new ServerTick(1), "move")).IsSuccess, Is.True);

            MatchExecutionGate gate = composition.CreateMatchExecutionGate();
            bool handlerRan = false;
            Result nested = Result.Success();
            ActorId receivedActor = default;
            Result result = gate.TryTakeNextAndExecute(admission, command =>
            {
                handlerRan = true;
                receivedActor = command.ActorId;
                nested = gate.TryExecute(() => { });
                return Result.Success();
            });

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(handlerRan, Is.True);
            Assert.That(receivedActor, Is.EqualTo(actorId));
            Assert.That(nested.ErrorCode, Is.EqualTo(CoreErrorCode.Conflict));
            Assert.That(queue.PendingCount, Is.Zero);
        }

        [Test]
        public void TryTakeNextAndExecute_RevalidatesSessionBeforeHandlerHandoff()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(51));
            SessionRegistry sessions = composition.CreateSessionRegistry(4);
            IMatchPlayerRegistry players = composition.CreateMatchPlayerRegistry(composition.MatchId, 4);
            CommandAdmissionQueue<string> queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            IMatchCommandAdmissionService<string> admission =
                composition.CreateMatchCommandAdmissionService(sessions, players, queue);
            ActorId actorId = new ActorId(71);
            var session = new SessionLifecycle(new SessionId(71));
            Assert.That(sessions.Register(session).IsSuccess, Is.True);
            Assert.That(session.TryAuthenticate(actorId).IsSuccess, Is.True);
            Assert.That(players.RegisterLegacyAccount(composition.CreateVitalityAccount(actorId)).IsSuccess, Is.True);
            Assert.That(admission.TryAdmit(new CommandEnvelope<string>(
                session.SessionId, new CommandSequenceId(1), new ServerTick(1), "move")).IsSuccess, Is.True);
            Assert.That(session.TryDisconnect().IsSuccess, Is.True);

            bool handlerRan = false;
            Result result = composition.CreateMatchExecutionGate().TryTakeNextAndExecute(
                admission, _ =>
                {
                    handlerRan = true;
                    return Result.Success();
                });

            Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(handlerRan, Is.False);
            Assert.That(queue.PendingCount, Is.Zero);
        }

        [Test]
        public void TryTakeNextAndExecute_UsesAuthorizationPipelineBeforeGameplayHandler()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(54));
            SessionRegistry sessions = composition.CreateSessionRegistry(4);
            IMatchLifecycle match = composition.CreateMatchLifecycle(composition.MatchId);
            IMatchPlayerRegistry players = composition.CreateMatchPlayerRegistry(composition.MatchId, 4);
            CommandAdmissionQueue<string> queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            var policy = new AllowAllPolicy();
            IMatchCommandAuthorizationService<string> authorization =
                composition.CreateMatchCommandAuthorizationService(sessions, match, players, queue, policy);
            ActorId actorId = new ActorId(74);
            var session = new SessionLifecycle(new SessionId(74));
            Assert.That(sessions.Register(session).IsSuccess, Is.True);
            Assert.That(session.TryAuthenticate(actorId).IsSuccess, Is.True);
            Assert.That(players.RegisterLegacyAccount(composition.CreateVitalityAccount(actorId)).IsSuccess, Is.True);
            Assert.That(authorization.TryAdmit(new CommandEnvelope<string>(
                session.SessionId, new CommandSequenceId(1), new ServerTick(1), "vote")).IsSuccess, Is.True);

            bool handlerRan = false;
            Result result = composition.CreateMatchExecutionGate().TryTakeNextAndExecute(
                authorization, command =>
                {
                    handlerRan = command.Command == "vote" && command.ActorId == actorId;
                    return Result.Success();
                });

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(handlerRan, Is.True);
            Assert.That(policy.Calls, Is.EqualTo(2));
            Assert.That(queue.PendingCount, Is.Zero);
        }

        [Test]
        public void TryTakeNextAndExecute_PropagatesGameplayHandlerRejection()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(55));
            SessionRegistry sessions = composition.CreateSessionRegistry(4);
            IMatchPlayerRegistry players = composition.CreateMatchPlayerRegistry(composition.MatchId, 4);
            CommandAdmissionQueue<string> queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            IMatchCommandAdmissionService<string> admission =
                composition.CreateMatchCommandAdmissionService(sessions, players, queue);
            ActorId actorId = new ActorId(75);
            var session = new SessionLifecycle(new SessionId(75));
            Assert.That(sessions.Register(session).IsSuccess, Is.True);
            Assert.That(session.TryAuthenticate(actorId).IsSuccess, Is.True);
            Assert.That(players.RegisterLegacyAccount(composition.CreateVitalityAccount(actorId)).IsSuccess, Is.True);
            Assert.That(admission.TryAdmit(new CommandEnvelope<string>(
                session.SessionId, new CommandSequenceId(1), new ServerTick(1), "move")).IsSuccess, Is.True);

            bool handlerRan = false;
            Result result = composition.CreateMatchExecutionGate().TryTakeNextAndExecute(
                admission, _ =>
                {
                    handlerRan = true;
                    return Result.Failure(CoreErrorCode.InvalidState);
                });

            Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.InvalidState));
            Assert.That(handlerRan, Is.True);
            Assert.That(queue.PendingCount, Is.Zero);
        }

        [Test]
        public void TryTakeNextAndExecute_RejectsAdmissionFromAnotherMatchWithoutDequeuing()
        {
            CoreComposition first = CoreComposition.Create(new MatchId(52));
            CoreComposition second = CoreComposition.Create(new MatchId(53));
            SessionRegistry sessions = second.CreateSessionRegistry(4);
            IMatchPlayerRegistry players = second.CreateMatchPlayerRegistry(second.MatchId, 4);
            CommandAdmissionQueue<string> queue = second.CreateCommandAdmissionQueue<string>(8, 4, 4);
            IMatchCommandAdmissionService<string> admission =
                second.CreateMatchCommandAdmissionService(sessions, players, queue);
            ActorId actorId = new ActorId(72);
            var session = new SessionLifecycle(new SessionId(72));
            Assert.That(sessions.Register(session).IsSuccess, Is.True);
            Assert.That(session.TryAuthenticate(actorId).IsSuccess, Is.True);
            Assert.That(players.RegisterLegacyAccount(second.CreateVitalityAccount(actorId)).IsSuccess, Is.True);
            Assert.That(admission.TryAdmit(new CommandEnvelope<string>(
                session.SessionId, new CommandSequenceId(1), new ServerTick(1), "move")).IsSuccess, Is.True);

            bool handlerRan = false;
            Result result = first.CreateMatchExecutionGate().TryTakeNextAndExecute(
                admission, _ =>
                {
                    handlerRan = true;
                    return Result.Success();
                });

            Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.InvalidArgument));
            Assert.That(handlerRan, Is.False);
            Assert.That(queue.PendingCount, Is.EqualTo(1));
        }

        [Test]
        public void TryExecute_RejectsDefaultAuthenticatedCommandBeforeHandler()
        {
            MatchExecutionGate gate = CoreComposition.Create(new MatchId(44)).CreateMatchExecutionGate();
            bool handlerRan = false;

            Result result = gate.TryExecute(default(AuthenticatedCommand<string>), _ => handlerRan = true);

            Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.InvalidArgument));
            Assert.That(handlerRan, Is.False);
        }
    }
}
