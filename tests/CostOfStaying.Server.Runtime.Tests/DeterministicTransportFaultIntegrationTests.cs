namespace CostOfStaying.Server.Runtime.Tests
{
    using CostOfStaying;
    using CostOfStaying.Core;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;
    using NUnit.Framework;

    [TestFixture]
    public sealed class DeterministicTransportFaultIntegrationTests
    {
        [TestCase(1000)]
        public void LostFrame_NeverEntersCoreAdmissionOrMutatesPlayerState(int lossPermille)
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(80));
            SessionRegistry sessions = composition.CreateSessionRegistry(4);
            IMatchPlayerRegistry players = composition.CreateMatchPlayerRegistry(new MatchId(80), 4);
            CommandAdmissionQueue<string> queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            IMatchCommandAdmissionService<string> admission =
                composition.CreateMatchCommandAdmissionService(sessions, players, queue);

            var actorId = new ActorId(80);
            IVitalityAccount player = composition.CreateVitalityAccount(actorId);
            Assert.That(players.Register(player).IsSuccess, Is.True);

            ISessionLifecycle session = composition.CreateSessionLifecycle(new SessionId(80));
            Assert.That(sessions.Register(session).IsSuccess, Is.True);
            Assert.That(session.TryAuthenticate(actorId).IsSuccess, Is.True);

            var link = new DeterministicTransportLink(
                new TransportImpairmentProfile(0, 0, lossPermille, 0, 4, 16),
                seed: 81);

            Assert.That(
                link.Schedule(0, new byte[] { 1 }),
                Is.EqualTo(TransportImpairmentScheduleResult.Dropped));
            Assert.That(link.AdvanceTo(0), Is.Empty);
            Assert.That(admission.TryTakeNext().ErrorCode, Is.EqualTo(CoreErrorCode.Unavailable));
            Assert.That(queue.PendingCount, Is.Zero);
            Assert.That(player.Current, Is.EqualTo(player.Maximum));
            Assert.That(player.State, Is.EqualTo(PlayerLifecycleState.Alive));
        }

        [Test]
        public void ReorderedFrames_AdmitNewerSequenceAndRejectOlderSequence()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(81));
            SessionRegistry sessions = composition.CreateSessionRegistry(4);
            IMatchPlayerRegistry players = composition.CreateMatchPlayerRegistry(new MatchId(81), 4);
            CommandAdmissionQueue<string> queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            IMatchCommandAdmissionService<string> admission =
                composition.CreateMatchCommandAdmissionService(sessions, players, queue);

            var actorId = new ActorId(81);
            Assert.That(players.Register(composition.CreateVitalityAccount(actorId)).IsSuccess, Is.True);

            ISessionLifecycle session = composition.CreateSessionLifecycle(new SessionId(81));
            Assert.That(sessions.Register(session).IsSuccess, Is.True);
            Assert.That(session.TryAuthenticate(actorId).IsSuccess, Is.True);

            var link = new DeterministicTransportLink(
                new TransportImpairmentProfile(0, 3, 0, 0, 4, 16),
                seed: 1);

            Assert.That(link.Schedule(0, new byte[] { 1 }), Is.EqualTo(TransportImpairmentScheduleResult.Scheduled));
            Assert.That(link.Schedule(0, new byte[] { 2 }), Is.EqualTo(TransportImpairmentScheduleResult.Scheduled));
            var delivered = link.AdvanceTo(3);

            Assert.That(delivered, Has.Count.EqualTo(2));
            Assert.That(delivered[0].Frame[0], Is.EqualTo(2));
            Assert.That(delivered[1].Frame[0], Is.EqualTo(1));

            Result newest = admission.TryAdmit(new CommandEnvelope<string>(
                session.SessionId,
                new CommandSequenceId(delivered[0].Frame[0]),
                new ServerTick(checked((ulong)delivered[0].DeliveryTick)),
                "newer"));
            Result stale = admission.TryAdmit(new CommandEnvelope<string>(
                session.SessionId,
                new CommandSequenceId(delivered[1].Frame[0]),
                new ServerTick(checked((ulong)delivered[1].DeliveryTick)),
                "older"));

            Assert.That(newest.IsSuccess, Is.True);
            Assert.That(stale.ErrorCode, Is.EqualTo(CoreErrorCode.InvalidState));
            Assert.That(queue.PendingCount, Is.EqualTo(1));

            Result<AuthenticatedCommand<string>> handoff = admission.TryTakeNext();
            Assert.That(handoff.IsSuccess, Is.True);
            Assert.That(handoff.Value.Command, Is.EqualTo("newer"));
            Assert.That(handoff.Value.ActorId, Is.EqualTo(actorId));
            Assert.That(queue.PendingCount, Is.Zero);
        }
    }
}
