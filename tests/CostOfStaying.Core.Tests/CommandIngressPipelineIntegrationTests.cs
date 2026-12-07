namespace CostOfStaying.Core.Tests
{
    using CostOfStaying;
    using CostOfStaying.Core;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;
    using NUnit.Framework;

    [TestFixture]
    public sealed class CommandIngressPipelineIntegrationTests
    {
        private sealed class PayloadValidator : ICommandPayloadValidator<string>
        {
            public int Calls { get; private set; }

            public Result Validate(string command)
            {
                Calls++;
                return !string.IsNullOrEmpty(command) && command.Length <= 16
                    ? Result.Success()
                    : Result.Failure(CoreErrorCode.InvalidArgument);
            }
        }

        private sealed class BoundedPayloadTechnicalPolicy : IMatchCommandAuthorizationPolicy<string>
        {
            public int Calls { get; private set; }

            public Result Authorize(MatchCommandAuthorizationContext<string> context)
            {
                Calls++;
                return !string.IsNullOrEmpty(context.Command) && context.Command.Length <= 16
                    ? Result.Success()
                    : Result.Failure(CoreErrorCode.Unauthorized);
            }
        }

        [Test]
        public void Pipeline_ValidatesPayloadThenTechnicalIdentityAndPolicyBeforeQueue()
        {
            IMatchCommandPayloadValidationService<string> pipeline = CreatePipeline(
                out SessionLifecycle session,
                out CommandAdmissionQueue<string> queue,
                out PayloadValidator validator,
                out BoundedPayloadTechnicalPolicy policy);

            Result invalid = pipeline.TryAdmit(CreateEnvelope(session.SessionId, 1, "payload-exceeds-limit-000"));

            Assert.That(invalid.ErrorCode, Is.EqualTo(CoreErrorCode.InvalidArgument));
            Assert.That(validator.Calls, Is.EqualTo(1));
            Assert.That(policy.Calls, Is.Zero);
            Assert.That(queue.PendingCount, Is.Zero);

            Result valid = pipeline.TryAdmit(CreateEnvelope(session.SessionId, 1, "move"));

            Assert.That(valid.IsSuccess, Is.True);
            Assert.That(validator.Calls, Is.EqualTo(2));
            Assert.That(policy.Calls, Is.EqualTo(1));
            Assert.That(queue.PendingCount, Is.EqualTo(1));
        }

        [Test]
        public void Pipeline_RevalidatesTechnicalPolicyAndPayloadBeforeReturningDequeuedCommand()
        {
            IMatchCommandPayloadValidationService<string> pipeline = CreatePipeline(
                out SessionLifecycle session,
                out CommandAdmissionQueue<string> queue,
                out PayloadValidator validator,
                out BoundedPayloadTechnicalPolicy policy);

            Assert.That(pipeline.TryAdmit(CreateEnvelope(session.SessionId, 1, "move")).IsSuccess, Is.True);
            Assert.That(queue.PendingCount, Is.EqualTo(1));
            Assert.That(validator.Calls, Is.EqualTo(1));
            Assert.That(policy.Calls, Is.EqualTo(1));

            Result<AuthenticatedCommand<string>> taken = pipeline.TryTakeNext();

            Assert.That(taken.IsSuccess, Is.True);
            Assert.That(taken.Value.SessionId, Is.EqualTo(session.SessionId));
            Assert.That(taken.Value.ActorId, Is.EqualTo(new ActorId(77)));
            Assert.That(taken.Value.Command, Is.EqualTo("move"));
            Assert.That(queue.PendingCount, Is.Zero);
            Assert.That(validator.Calls, Is.EqualTo(2));
            Assert.That(policy.Calls, Is.EqualTo(2));
        }

        [Test]
        public void Pipeline_DiscardsQueuedCommandWhenMembershipIsRevokedBeforeHandoff()
        {
            IMatchCommandPayloadValidationService<string> pipeline = CreatePipeline(
                out SessionLifecycle session,
                out CommandAdmissionQueue<string> queue,
                out PayloadValidator validator,
                out BoundedPayloadTechnicalPolicy policy,
                out IMatchMembershipRegistry members);

            Assert.That(pipeline.TryAdmit(CreateEnvelope(session.SessionId, 1, "move")).IsSuccess, Is.True);
            Assert.That(members.Remove(new ActorId(77)).IsSuccess, Is.True);

            Result<AuthenticatedCommand<string>> taken = pipeline.TryTakeNext();

            Assert.That(taken.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(queue.PendingCount, Is.Zero);
            Assert.That(validator.Calls, Is.EqualTo(1));
            Assert.That(policy.Calls, Is.EqualTo(1));
        }

        [Test]
        public void Pipeline_DiscardsQueuedCommandAfterSessionDisconnectBeforeHandlerHandoff()
        {
            IMatchCommandPayloadValidationService<string> pipeline = CreatePipeline(
                out SessionLifecycle session,
                out CommandAdmissionQueue<string> queue,
                out PayloadValidator validator,
                out BoundedPayloadTechnicalPolicy policy);

            Assert.That(pipeline.TryAdmit(CreateEnvelope(session.SessionId, 1, "move")).IsSuccess, Is.True);
            Assert.That(session.TryDisconnect().IsSuccess, Is.True);

            Result<AuthenticatedCommand<string>> taken = pipeline.TryTakeNext();

            Assert.That(taken.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(queue.PendingCount, Is.Zero);
            Assert.That(validator.Calls, Is.EqualTo(1));
            Assert.That(policy.Calls, Is.EqualTo(1));
        }

        private static IMatchCommandPayloadValidationService<string> CreatePipeline(
            out SessionLifecycle session,
            out CommandAdmissionQueue<string> queue,
            out PayloadValidator validator,
            out BoundedPayloadTechnicalPolicy policy,
            out IMatchMembershipRegistry members)
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(9));
            SessionRegistry sessions = composition.CreateSessionRegistry(4);
            members = composition.CreateMatchPlayerRegistry(composition.MatchId, 4);
            var actorId = new ActorId(77);
            Assert.That(members.Register(actorId).IsSuccess, Is.True);

            session = new SessionLifecycle(new SessionId(12));
            Assert.That(sessions.Register(session).IsSuccess, Is.True);
            Assert.That(session.TryAuthenticate(actorId).IsSuccess, Is.True);

            queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            policy = new BoundedPayloadTechnicalPolicy();
            IMatchCommandAuthorizationService<string> authorization =
                composition.CreateMatchCommandAuthorizationService(sessions, members, queue, policy);
            validator = new PayloadValidator();

            return composition.CreateMatchCommandPayloadValidationService(authorization, validator);
        }

        private static IMatchCommandPayloadValidationService<string> CreatePipeline(
            out SessionLifecycle session,
            out CommandAdmissionQueue<string> queue,
            out PayloadValidator validator,
            out BoundedPayloadTechnicalPolicy policy)
        {
            return CreatePipeline(out session, out queue, out validator, out policy, out _);
        }

        private static CommandEnvelope<string> CreateEnvelope(
            SessionId sessionId,
            ulong sequence,
            string command)
        {
            return new CommandEnvelope<string>(
                sessionId,
                new CommandSequenceId(sequence),
                new ServerTick(1),
                command);
        }
    }
}
