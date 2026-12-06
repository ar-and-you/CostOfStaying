namespace CostOfStaying.Server.Runtime.Tests
{
    using System.Text;
    using CostOfStaying;
    using CostOfStaying.Core;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;
    using NUnit.Framework;

    [TestFixture]
    public sealed class DeterministicTransportAuthorizationTests
    {
        private sealed class MoveOnlyPolicy : IMatchCommandAuthorizationPolicy<string>
        {
            public Result Authorize(MatchCommandAuthorizationContext<string> context)
            {
                return context.MatchPhase == MatchPhase.Running &&
                       context.PlayerState == PlayerLifecycleState.Alive &&
                       context.Command == "move"
                    ? Result.Success()
                    : Result.Failure(CoreErrorCode.Unauthorized);
            }
        }

        [Test]
        public void DeliveredCommand_IsAuthorizedBeforeAdmission_AndRecheckedBeforeHandoff()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(70));
            SessionRegistry sessions = composition.CreateSessionRegistry(4);
            IMatchPlayerRegistry players = composition.CreateMatchPlayerRegistry(new MatchId(70), 4);
            CommandAdmissionQueue<string> queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            IMatchLifecycle match = composition.CreateMatchLifecycle(new MatchId(70));
            Assert.That(match.TryTransition(MatchPhase.Waiting).IsSuccess, Is.True);
            Assert.That(match.TryTransition(MatchPhase.Starting).IsSuccess, Is.True);
            Assert.That(match.TryTransition(MatchPhase.Running).IsSuccess, Is.True);

            var actorId = new ActorId(70);
            var session = composition.CreateSessionLifecycle(new SessionId(70));
            Assert.That(sessions.Register(session).IsSuccess, Is.True);
            Assert.That(session.TryAuthenticate(actorId).IsSuccess, Is.True);

            IVitalityAccount player = composition.CreateVitalityAccount(actorId);
            Assert.That(players.RegisterLegacyAccount(player).IsSuccess, Is.True);

            IMatchCommandAuthorizationService<string> authorization =
                composition.CreateMatchCommandAuthorizationService(
                    sessions,
                    match,
                    players,
                    queue,
                    new MoveOnlyPolicy());

            var link = new DeterministicTransportLink(
                new TransportImpairmentProfile(0, 0, 0, 0, 4, 16),
                seed: 71);

            Assert.That(
                link.Schedule(0, Encoding.UTF8.GetBytes("vote")),
                Is.EqualTo(TransportImpairmentScheduleResult.Scheduled));
            var rejectedDelivery = link.AdvanceTo(0);
            Assert.That(rejectedDelivery, Has.Count.EqualTo(1));

            string rejectedCommand = Encoding.UTF8.GetString(rejectedDelivery[0].Frame);
            var rejectedEnvelope = new CommandEnvelope<string>(
                session.SessionId,
                new CommandSequenceId(1),
                new ServerTick(0),
                rejectedCommand);

            Assert.That(authorization.TryAdmit(rejectedEnvelope).ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(queue.PendingCount, Is.Zero);
            Assert.That(authorization.TryTakeNext().ErrorCode, Is.EqualTo(CoreErrorCode.Unavailable));
            Assert.That(player.Current, Is.EqualTo(player.Maximum));
            Assert.That(player.State, Is.EqualTo(PlayerLifecycleState.Alive));
            Assert.That(match.Phase, Is.EqualTo(MatchPhase.Running));

            Assert.That(
                link.Schedule(1, Encoding.UTF8.GetBytes("move")),
                Is.EqualTo(TransportImpairmentScheduleResult.Scheduled));
            var acceptedDelivery = link.AdvanceTo(1);
            Assert.That(acceptedDelivery, Has.Count.EqualTo(1));

            string acceptedCommand = Encoding.UTF8.GetString(acceptedDelivery[0].Frame);
            var acceptedEnvelope = new CommandEnvelope<string>(
                session.SessionId,
                new CommandSequenceId(1),
                new ServerTick(1),
                acceptedCommand);

            Assert.That(authorization.TryAdmit(acceptedEnvelope).IsSuccess, Is.True);
            Assert.That(queue.PendingCount, Is.EqualTo(1));

            Assert.That(match.TryTransition(MatchPhase.Ending).IsSuccess, Is.True);
            Result<AuthenticatedCommand<string>> handoff = authorization.TryTakeNext();

            Assert.That(handoff.IsFailure, Is.True);
            Assert.That(handoff.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(queue.PendingCount, Is.Zero);
            Assert.That(player.Current, Is.EqualTo(player.Maximum));
            Assert.That(player.State, Is.EqualTo(PlayerLifecycleState.Alive));
            Assert.That(match.Phase, Is.EqualTo(MatchPhase.Ending));
        }
    }
}
