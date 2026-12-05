namespace CostOfStaying.Server.Runtime.Tests
{
    using CostOfStaying;
    using CostOfStaying.Core;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;
    using NUnit.Framework;

    [TestFixture]
    public sealed class DeterministicTransportAdmissionTests
    {
        [Test]
        public void DuplicateDelivery_ReachesCoreSequenceGate_AndOnlyFirstEnvelopeIsQueued()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(1));
            SessionRegistry sessions = composition.CreateSessionRegistry(4);
            IMatchPlayerRegistry players = composition.CreateMatchPlayerRegistry(new MatchId(1), 4);
            CommandAdmissionQueue<string> queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            IMatchCommandAdmissionService<string> admission =
                composition.CreateMatchCommandAdmissionService(sessions, players, queue);
            ISessionLifecycle session = CreateAuthenticatedMember(composition, sessions, players);

            var link = new DeterministicTransportLink(
                new TransportImpairmentProfile(0, 0, 0, 1000, 4, 16),
                seed: 17);

            Assert.That(link.Schedule(0, new byte[] { 1 }), Is.EqualTo(TransportImpairmentScheduleResult.Scheduled));
            var delivered = link.AdvanceTo(0);
            Assert.That(delivered, Has.Count.EqualTo(2));

            Result first = admission.TryAdmit(CreateEnvelope(session.SessionId, delivered[0].Frame[0]));
            Result replay = admission.TryAdmit(CreateEnvelope(session.SessionId, delivered[1].Frame[0]));

            Assert.That(first.IsSuccess, Is.True);
            Assert.That(replay.ErrorCode, Is.EqualTo(CoreErrorCode.Conflict));
            Assert.That(queue.PendingCount, Is.EqualTo(1));
        }

        [Test]
        public void PlayerRemovedAfterAdmission_IsRejectedAtPostDequeueRevalidation()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(4));
            SessionRegistry sessions = composition.CreateSessionRegistry(4);
            IMatchPlayerRegistry players = composition.CreateMatchPlayerRegistry(new MatchId(4), 4);
            CommandAdmissionQueue<string> queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            IMatchCommandAdmissionService<string> admission =
                composition.CreateMatchCommandAdmissionService(sessions, players, queue);
            ISessionLifecycle session = CreateAuthenticatedMember(composition, sessions, players);

            Result admitted = admission.TryAdmit(CreateEnvelope(session.SessionId, 1));
            Assert.That(admitted.IsSuccess, Is.True);
            Assert.That(queue.PendingCount, Is.EqualTo(1));

            Assert.That(players.Remove(new ActorId(7)).IsSuccess, Is.True);

            Result<AuthenticatedCommand<string>> handoff = admission.TryTakeNext();

            Assert.That(handoff.IsFailure, Is.True);
            Assert.That(handoff.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(queue.PendingCount, Is.Zero);
        }

        [Test]
        public void DeliveryForActorOutsideRoster_IsRejectedBeforeQueueMutation()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(2));
            SessionRegistry sessions = composition.CreateSessionRegistry(4);
            IMatchPlayerRegistry players = composition.CreateMatchPlayerRegistry(new MatchId(2), 4);
            CommandAdmissionQueue<string> queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            IMatchCommandAdmissionService<string> admission =
                composition.CreateMatchCommandAdmissionService(sessions, players, queue);
            ISessionLifecycle session = composition.CreateSessionLifecycle(new SessionId(22));

            Assert.That(sessions.Register(session).IsSuccess, Is.True);
            Assert.That(session.TryAuthenticate(new ActorId(99)).IsSuccess, Is.True);

            var link = new DeterministicTransportLink(
                new TransportImpairmentProfile(0, 0, 0, 0, 4, 16),
                seed: 23);
            Assert.That(link.Schedule(0, new byte[] { 1 }), Is.EqualTo(TransportImpairmentScheduleResult.Scheduled));

            ScheduledTransportFrame frame = link.AdvanceTo(0)[0];
            Result rejected = admission.TryAdmit(CreateEnvelope(session.SessionId, frame.Frame[0]));

            Assert.That(rejected.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(queue.PendingCount, Is.Zero);
        }

        [Test]
        public void SessionDisconnectedBeforeDelivery_IsRejectedByCoreAdmission()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(3));
            SessionRegistry sessions = composition.CreateSessionRegistry(4);
            IMatchPlayerRegistry players = composition.CreateMatchPlayerRegistry(new MatchId(3), 4);
            CommandAdmissionQueue<string> queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            IMatchCommandAdmissionService<string> admission =
                composition.CreateMatchCommandAdmissionService(sessions, players, queue);
            ISessionLifecycle session = CreateAuthenticatedMember(composition, sessions, players);
            var connectionId = new TransportConnectionId(303);
            IConnectionSessionRegistry connections = composition.CreateConnectionSessionRegistry(sessions, 4);

            Assert.That(connections.TryBind(connectionId, session.SessionId).IsSuccess, Is.True);
            Assert.That(connections.TryDetach(connectionId).IsSuccess, Is.True);

            var link = new DeterministicTransportLink(
                new TransportImpairmentProfile(0, 0, 0, 0, 4, 16),
                seed: 31);
            Assert.That(link.Schedule(0, new byte[] { 1 }), Is.EqualTo(TransportImpairmentScheduleResult.Scheduled));
            ScheduledTransportFrame frame = link.AdvanceTo(0)[0];

            Result rejected = admission.TryAdmit(CreateEnvelope(session.SessionId, frame.Frame[0]));

            Assert.That(rejected.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(queue.PendingCount, Is.Zero);
        }

        private static ISessionLifecycle CreateAuthenticatedMember(
            CoreComposition composition,
            SessionRegistry sessions,
            IMatchPlayerRegistry players)
        {
            var actorId = new ActorId(7);
            ISessionLifecycle session = composition.CreateSessionLifecycle(new SessionId(11));
            Assert.That(sessions.Register(session).IsSuccess, Is.True);
            Assert.That(session.TryAuthenticate(actorId).IsSuccess, Is.True);
            Assert.That(players.Register(composition.CreateVitalityAccount(actorId)).IsSuccess, Is.True);
            return session;
        }

        private static CommandEnvelope<string> CreateEnvelope(SessionId sessionId, byte sequence)
        {
            return new CommandEnvelope<string>(
                sessionId,
                new CommandSequenceId(sequence),
                new ServerTick(0),
                "test-command");
        }
    }
}
