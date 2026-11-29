namespace CostOfStaying.Core.Tests
{
    using System;
    using System.Reflection;
    using CostOfStaying;
    using CostOfStaying.Core;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;
    using NUnit.Framework;

    [TestFixture]
    public sealed class CoreTrustBoundaryHardeningTests
    {
        private sealed class SensitiveTestCommand : IGameplaySensitiveCommand
        {
        }

        private sealed class ExplicitPolicy : IMatchCommandAuthorizationPolicy<SensitiveTestCommand>
        {
            public Result Authorize(MatchCommandAuthorizationContext<SensitiveTestCommand> context)
            {
                return Result.Failure(CoreErrorCode.Unauthorized);
            }
        }

        [Test]
        public void SessionOnlyAdmission_RejectsGameplaySensitiveCommand()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(42));
            var sessions = composition.CreateSessionRegistry(4);
            var queue = composition.CreateCommandAdmissionQueue<SensitiveTestCommand>(8, 4, 8);

            Assert.Throws<InvalidOperationException>(() =>
                composition.CreateCommandAdmissionService(sessions, queue));
        }

        [Test]
        public void MembershipOnlyAdmission_RejectsGameplaySensitiveCommand()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(42));
            var sessions = composition.CreateSessionRegistry(4);
            IMatchPlayerRegistry players = composition.CreateMatchPlayerRegistry(new MatchId(42), 4);
            var queue = composition.CreateCommandAdmissionQueue<SensitiveTestCommand>(8, 4, 8);

            Assert.Throws<InvalidOperationException>(() =>
                composition.CreateMatchCommandAdmissionService(sessions, players, queue));
        }

        [Test]
        public void RuntimeGameplaySensitivePayload_IsRejectedEvenWhenGenericTypeIsObject()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(42));
            var sessions = composition.CreateSessionRegistry(4);
            var queue = composition.CreateCommandAdmissionQueue<object>(8, 4, 8);
            ICommandAdmissionService<object> service = composition.CreateCommandAdmissionService(sessions, queue);
            ISessionLifecycle session = composition.CreateSessionLifecycle(new SessionId(17));
            Assert.That(sessions.Register(session).IsSuccess, Is.True);
            Assert.That(session.TryAuthenticate(new ActorId(7)).IsSuccess, Is.True);

            var envelope = new CommandEnvelope<object>(
                session.SessionId,
                new CommandSequenceId(1),
                new ServerTick(0),
                new SensitiveTestCommand());

            Assert.That(service.TryAdmit(envelope).ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(queue.PendingCount, Is.Zero);

            // Also guard the handoff boundary if a caller bypasses the service and writes to the queue.
            Assert.That(queue.TryEnqueue(envelope).IsSuccess, Is.True);
            Assert.That(service.TryTakeNext().ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
        }

        [Test]
        public void GameplaySensitiveCommand_CanOnlyConstructThroughExplicitAuthorizationPolicy()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(42));
            var sessions = composition.CreateSessionRegistry(4);
            IMatchLifecycle match = composition.CreateMatchLifecycle(new MatchId(42));
            IMatchPlayerRegistry players = composition.CreateMatchPlayerRegistry(match.MatchId, 4);
            var queue = composition.CreateCommandAdmissionQueue<SensitiveTestCommand>(8, 4, 8);

            IMatchCommandAuthorizationService<SensitiveTestCommand> service =
                composition.CreateMatchCommandAuthorizationService(
                    sessions,
                    match,
                    players,
                    queue,
                    new ExplicitPolicy());

            Assert.That(service.MatchId, Is.EqualTo(match.MatchId));
        }

        [Test]
        public void BetrayalLedger_PublicContractIsReadOnly()
        {
            Assert.That(typeof(IBetrayalLedger).GetMethod("TryRecord"), Is.Null);
            Assert.That(
                typeof(BetrayalLedger).GetMethod("TryRecord", BindingFlags.Instance | BindingFlags.Public),
                Is.Null);
            Assert.That(
                typeof(BetrayalLedger).GetMethod("TryRecord", BindingFlags.Instance | BindingFlags.NonPublic),
                Is.Not.Null);
        }

        [Test]
        public void CoreComposition_ExposesOnlyReadOnlyBetrayalLedgerContract()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(42));
            Assert.That(composition.BetrayalLedger, Is.Not.Null);
            Assert.That(composition.BetrayalLedger.GetType(), Is.EqualTo(typeof(BetrayalLedger)));
            Assert.That(typeof(IBetrayalLedger).GetMethods(), Has.Length.EqualTo(2));
            Assert.That(typeof(IBetrayalLedger).GetProperty(nameof(IBetrayalLedger.MatchId)), Is.Not.Null);
        }
    }
}
