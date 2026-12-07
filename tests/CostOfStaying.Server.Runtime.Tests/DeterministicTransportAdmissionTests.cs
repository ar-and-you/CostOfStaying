namespace CostOfStaying.Server.Runtime.Tests
{
    using System.Collections.Generic;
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
        public void RosterSnapshot_IsStableAndDoesNotExposeLiveRegistryMutations()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(5));
            IMatchMembershipRegistry players = composition.CreateMatchPlayerRegistry(new MatchId(5), 4);
            var gameplay = new TestMatchGameplayProjection(new MatchId(5), MatchPhase.Waiting);
            var firstActor = new ActorId(12);
            var secondActor = new ActorId(8);
            Assert.That(players.Register(firstActor).IsSuccess, Is.True);
            Assert.That(players.Register(secondActor).IsSuccess, Is.True);
            gameplay.Add(firstActor, PlayerLifecycleState.Alive, 100, 100);
            gameplay.Add(secondActor, PlayerLifecycleState.Alive, 100, 100);

            IMatchRosterSnapshotBuilder builder = composition.CreateMatchRosterSnapshotBuilder(players, gameplay);
            Result<MatchRosterSnapshot> built = builder.Build(new ServerTick(120), new StateRevision(9));

            Assert.That(built.IsSuccess, Is.True);
            MatchRosterSnapshot snapshot = built.Value;
            Assert.That(snapshot.MatchId, Is.EqualTo(new MatchId(5)));
            Assert.That(snapshot.Phase, Is.EqualTo(MatchPhase.Waiting));
            Assert.That(snapshot.ServerTick, Is.EqualTo(new ServerTick(120)));
            Assert.That(snapshot.Revision, Is.EqualTo(new StateRevision(9)));
            Assert.That(snapshot.PlayerCount, Is.EqualTo(2));
            Assert.That(snapshot.Players[0].ActorId, Is.EqualTo(firstActor));
            Assert.That(snapshot.Players[1].ActorId, Is.EqualTo(secondActor));
            Assert.That(snapshot.Players[0].IsValid, Is.True);
            Assert.That(snapshot.Players[1].IsValid, Is.True);

            Assert.That(players.Remove(firstActor).IsSuccess, Is.True);
            Result<MatchRosterSnapshot> rebuilt = builder.Build(new ServerTick(121), new StateRevision(10));

            Assert.That(rebuilt.IsSuccess, Is.True);
            Assert.That(rebuilt.Value.PlayerCount, Is.EqualTo(1));
            Assert.That(rebuilt.Value.Players[0].ActorId, Is.EqualTo(secondActor));
            Assert.That(snapshot.PlayerCount, Is.EqualTo(2));
            Assert.That(snapshot.Players[0].ActorId, Is.EqualTo(firstActor));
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
            var actorId = new ActorId(7);
            ISessionLifecycle session = composition.CreateSessionLifecycle(new SessionId(11));
            Assert.That(sessions.Register(session).IsSuccess, Is.True);
            var connectionId = new TransportConnectionId(303);
            IConnectionSessionRegistry connections = composition.CreateConnectionSessionRegistry(sessions, 4);

            // A transport connection is bound while its server-issued session is Pending.
            Assert.That(connections.TryBind(connectionId, session.SessionId).IsSuccess, Is.True);
            Assert.That(session.TryAuthenticate(actorId).IsSuccess, Is.True);
            Assert.That(players.Register(composition.CreateVitalityAccount(actorId)).IsSuccess, Is.True);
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

        [Test]
        public void Reconnect_UsesFreshSessionAndRejectsCommandsFromDisconnectedSession()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(6));
            SessionRegistry sessions = composition.CreateSessionRegistry(4);
            IMatchPlayerRegistry players = composition.CreateMatchPlayerRegistry(new MatchId(6), 4);
            CommandAdmissionQueue<string> queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            IMatchCommandAdmissionService<string> admission =
                composition.CreateMatchCommandAdmissionService(sessions, players, queue);
            IConnectionSessionRegistry connections = composition.CreateConnectionSessionRegistry(sessions, 4);
            var actorId = new ActorId(17);

            Assert.That(players.Register(composition.CreateVitalityAccount(actorId)).IsSuccess, Is.True);

            ISessionLifecycle oldSession = composition.CreateSessionLifecycle(new SessionId(61));
            Assert.That(sessions.Register(oldSession).IsSuccess, Is.True);
            Assert.That(connections.TryBind(new TransportConnectionId(601), oldSession.SessionId).IsSuccess, Is.True);
            Assert.That(oldSession.TryAuthenticate(actorId).IsSuccess, Is.True);
            Assert.That(connections.TryDetach(new TransportConnectionId(601)).IsSuccess, Is.True);
            Assert.That(oldSession.State, Is.EqualTo(SessionState.Disconnected));

            // Reconnect is an application-authorized fresh session, not reactivation of the old one.
            ISessionLifecycle newSession = composition.CreateSessionLifecycle(new SessionId(62));
            Assert.That(sessions.Register(newSession).IsSuccess, Is.True);
            Assert.That(connections.TryBind(new TransportConnectionId(602), newSession.SessionId).IsSuccess, Is.True);
            Assert.That(newSession.TryAuthenticate(actorId).IsSuccess, Is.True);
            Assert.That(newSession.State, Is.EqualTo(SessionState.Authenticated));

            var link = new DeterministicTransportLink(
                new TransportImpairmentProfile(0, 0, 0, 0, 4, 16),
                seed: 37);
            Assert.That(link.Schedule(0, new byte[] { 1 }), Is.EqualTo(TransportImpairmentScheduleResult.Scheduled));
            ScheduledTransportFrame frame = link.AdvanceTo(0)[0];
            byte sequence = frame.Frame[0];

            Result staleDelivery = admission.TryAdmit(CreateEnvelope(oldSession.SessionId, sequence));
            Result reconnectDelivery = admission.TryAdmit(CreateEnvelope(newSession.SessionId, sequence));

            Assert.That(staleDelivery.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(reconnectDelivery.IsSuccess, Is.True);
            Assert.That(queue.PendingCount, Is.EqualTo(1));

            Result<AuthenticatedCommand<string>> handoff = admission.TryTakeNext();
            Assert.That(handoff.IsSuccess, Is.True);
            Assert.That(handoff.Value.SessionId, Is.EqualTo(newSession.SessionId));
            Assert.That(handoff.Value.ActorId, Is.EqualTo(actorId));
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
        private sealed class TestMatchGameplayProjection : IMatchGameplayProjection
        {
            private readonly Dictionary<ActorId, PlayerGameplayState> _players =
                new Dictionary<ActorId, PlayerGameplayState>();

            public TestMatchGameplayProjection(MatchId matchId, MatchPhase phase)
            {
                MatchId = matchId;
                Phase = phase;
            }

            public MatchId MatchId { get; }
            public MatchPhase Phase { get; }
            public int PlayerCount => _players.Count;

            public bool TryGet(ActorId actorId, out PlayerGameplayState state)
            {
                return _players.TryGetValue(actorId, out state);
            }

            public void Add(ActorId actorId, PlayerLifecycleState state, uint currentVitality, uint maximumVitality)
            {
                _players[actorId] = new PlayerGameplayState(state, currentVitality, maximumVitality);
            }
        }
    }
}
