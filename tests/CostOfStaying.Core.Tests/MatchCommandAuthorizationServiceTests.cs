namespace CostOfStaying.Core.Tests
{
    using System;
    using System.Reflection;
    using CostOfStaying;
    using CostOfStaying.Core;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;
    using CostOfStaying.Core.Services;
    using NUnit.Framework;

    [TestFixture]
    public sealed class MatchCommandAuthorizationServiceTests
    {
        private sealed class DelegatePolicy : IMatchCommandAuthorizationPolicy<string>
        {
            private readonly Func<MatchCommandAuthorizationContext<string>, Result> _evaluate;

            public DelegatePolicy(Func<MatchCommandAuthorizationContext<string>, Result> evaluate)
            {
                _evaluate = evaluate ?? throw new ArgumentNullException(nameof(evaluate));
            }

            public int Calls { get; private set; }
            public MatchCommandAuthorizationContext<string> LastContext { get; private set; }

            public Result Authorize(MatchCommandAuthorizationContext<string> context)
            {
                Calls++;
                LastContext = context;
                return _evaluate(context);
            }
        }

        [Test]
        public void AuthorizationContract_ExposesNoGameplayStateAndServiceHasNoVitalityOrLifecycleDependency()
        {
            Type contextType = typeof(MatchCommandAuthorizationContext<string>);
            Assert.That(contextType.GetProperty("MatchPhase"), Is.Null);
            Assert.That(contextType.GetProperty("PlayerState"), Is.Null);
            Assert.That(contextType.GetProperty("Vitality"), Is.Null);

            ConstructorInfo constructor = typeof(MatchCommandAuthorizationService<string>)
                .GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)[0];
            ParameterInfo[] parameters = constructor.GetParameters();

            Assert.That(Array.Exists(parameters, parameter => parameter.ParameterType == typeof(IMatchLifecycle)), Is.False);
            Assert.That(Array.Exists(parameters, parameter => parameter.ParameterType == typeof(IMatchPlayerRegistry)), Is.False);
            Assert.That(Array.Exists(parameters, parameter => parameter.ParameterType == typeof(IVitalityAccount)), Is.False);
        }

        [Test]
        public void TryAdmit_RejectsDefaultEnvelopeBeforePolicy()
        {
            var service = CreateService(out _, out _, out _, out DelegatePolicy policy, _ => Result.Success());

            Assert.That(service.TryAdmit(default).ErrorCode, Is.EqualTo(CoreErrorCode.InvalidArgument));
            Assert.That(policy.Calls, Is.Zero);
        }

        [Test]
        public void TryAdmit_RejectsNonMemberBeforePolicy()
        {
            var service = CreateService(out SessionRegistry sessions, out _, out CommandAdmissionQueue<string> queue, out DelegatePolicy policy, _ => Result.Success());
            SessionLifecycle session = RegisterAuthenticated(sessions, new SessionId(10), new ActorId(7));

            Assert.That(service.TryAdmit(CreateEnvelope(session.SessionId, 1)).ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(policy.Calls, Is.Zero);
            Assert.That(queue.PendingCount, Is.Zero);
        }

        [Test]
        public void TryAdmit_PassesOnlyTechnicalIdentityAndPayloadFactsToPolicy()
        {
            var service = CreateService(
                out SessionRegistry sessions,
                out IMatchMembershipRegistry members,
                out _,
                out DelegatePolicy policy,
                _ => Result.Success());
            ActorId actor = new ActorId(42);
            SessionLifecycle session = RegisterAuthenticated(sessions, new SessionId(20), actor);
            Assert.That(members.Register(actor).IsSuccess, Is.True);
            CommandEnvelope<string> envelope = CreateEnvelope(session.SessionId, 1);

            Assert.That(service.TryAdmit(envelope).IsSuccess, Is.True);
            Assert.That(policy.Calls, Is.EqualTo(1));
            Assert.That(policy.LastContext.IsValid, Is.True);
            Assert.That(policy.LastContext.SessionId, Is.EqualTo(session.SessionId));
            Assert.That(policy.LastContext.ActorId, Is.EqualTo(actor));
            Assert.That(policy.LastContext.MatchId, Is.EqualTo(service.MatchId));
            Assert.That(policy.LastContext.ReceivedAt, Is.EqualTo(envelope.ReceivedAt));
            Assert.That(policy.LastContext.Command, Is.EqualTo("move"));
        }

        [Test]
        public void TryAdmit_PolicyDenialDoesNotConsumeSequenceAndSameSequenceCanRetry()
        {
            bool allowed = false;
            var service = CreateService(
                out SessionRegistry sessions,
                out IMatchMembershipRegistry members,
                out CommandAdmissionQueue<string> queue,
                out _,
                _ => allowed ? Result.Success() : Result.Failure(CoreErrorCode.Unauthorized));
            ActorId actor = new ActorId(42);
            SessionLifecycle session = RegisterAuthenticated(sessions, new SessionId(20), actor);
            Assert.That(members.Register(actor).IsSuccess, Is.True);
            CommandEnvelope<string> envelope = CreateEnvelope(session.SessionId, 1);

            Assert.That(service.TryAdmit(envelope).ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(queue.PendingCount, Is.Zero);

            allowed = true;
            Assert.That(service.TryAdmit(envelope).IsSuccess, Is.True);
            Assert.That(queue.PendingCount, Is.EqualTo(1));
        }

        [Test]
        public void TryAdmit_UninitializedPolicyResultFailsClosed()
        {
            var service = CreateService(
                out SessionRegistry sessions,
                out IMatchMembershipRegistry members,
                out CommandAdmissionQueue<string> queue,
                out _,
                _ => default);
            ActorId actor = new ActorId(42);
            SessionLifecycle session = RegisterAuthenticated(sessions, new SessionId(20), actor);
            Assert.That(members.Register(actor).IsSuccess, Is.True);

            Assert.That(service.TryAdmit(CreateEnvelope(session.SessionId, 1)).ErrorCode,
                Is.EqualTo(CoreErrorCode.InvalidState));
            Assert.That(queue.PendingCount, Is.Zero);
        }

        [Test]
        public void TryAdmit_PolicyExceptionFailsClosedWithoutConsumingSequenceAndCanRetry()
        {
            bool throwException = true;
            var service = CreateService(
                out SessionRegistry sessions,
                out IMatchMembershipRegistry members,
                out CommandAdmissionQueue<string> queue,
                out _,
                _ =>
                {
                    if (throwException)
                        throw new InvalidOperationException("synthetic technical policy exception");
                    return Result.Success();
                });
            ActorId actor = new ActorId(42);
            SessionLifecycle session = RegisterAuthenticated(sessions, new SessionId(20), actor);
            Assert.That(members.Register(actor).IsSuccess, Is.True);
            CommandEnvelope<string> envelope = CreateEnvelope(session.SessionId, 1);

            Assert.That(service.TryAdmit(envelope).ErrorCode, Is.EqualTo(CoreErrorCode.Unavailable));
            Assert.That(queue.PendingCount, Is.Zero);

            throwException = false;
            Assert.That(service.TryAdmit(envelope).IsSuccess, Is.True);
            Assert.That(queue.PendingCount, Is.EqualTo(1));
        }

        [Test]
        public void TryTakeNext_RechecksMembershipBeforePolicyHandoff()
        {
            var service = CreateService(
                out SessionRegistry sessions,
                out IMatchMembershipRegistry members,
                out CommandAdmissionQueue<string> queue,
                out DelegatePolicy policy,
                _ => Result.Success());
            ActorId actor = new ActorId(42);
            SessionLifecycle session = RegisterAuthenticated(sessions, new SessionId(20), actor);
            Assert.That(members.Register(actor).IsSuccess, Is.True);
            Assert.That(service.TryAdmit(CreateEnvelope(session.SessionId, 1)).IsSuccess, Is.True);
            Assert.That(queue.PendingCount, Is.EqualTo(1));

            Assert.That(members.Remove(actor).IsSuccess, Is.True);
            Assert.That(service.TryTakeNext().ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(queue.PendingCount, Is.Zero);
            Assert.That(policy.Calls, Is.EqualTo(1));
        }

        [Test]
        public void TryTakeNext_RechecksSessionAuthenticationBeforePolicyHandoff()
        {
            var service = CreateService(
                out SessionRegistry sessions,
                out IMatchMembershipRegistry members,
                out CommandAdmissionQueue<string> queue,
                out DelegatePolicy policy,
                _ => Result.Success());
            ActorId actor = new ActorId(42);
            SessionLifecycle session = RegisterAuthenticated(sessions, new SessionId(20), actor);
            Assert.That(members.Register(actor).IsSuccess, Is.True);
            Assert.That(service.TryAdmit(CreateEnvelope(session.SessionId, 1)).IsSuccess, Is.True);
            int callsBeforeTake = policy.Calls;

            Assert.That(session.TryDisconnect().IsSuccess, Is.True);
            Assert.That(service.TryTakeNext().ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(policy.Calls, Is.EqualTo(callsBeforeTake));
            Assert.That(queue.PendingCount, Is.Zero);
        }

        [Test]
        public void TryTakeNext_PolicyExceptionFailsClosedAndKeepsAcceptedSequenceConsumed()
        {
            int policyCalls = 0;
            var service = CreateService(
                out SessionRegistry sessions,
                out IMatchMembershipRegistry members,
                out CommandAdmissionQueue<string> queue,
                out _,
                _ =>
                {
                    policyCalls++;
                    if (policyCalls == 2)
                        throw new InvalidOperationException("synthetic dequeue policy exception");
                    return Result.Success();
                });
            ActorId actor = new ActorId(42);
            SessionLifecycle session = RegisterAuthenticated(sessions, new SessionId(20), actor);
            Assert.That(members.Register(actor).IsSuccess, Is.True);
            CommandEnvelope<string> envelope = CreateEnvelope(session.SessionId, 1);

            Assert.That(service.TryAdmit(envelope).IsSuccess, Is.True);
            Assert.That(queue.PendingCount, Is.EqualTo(1));
            Assert.That(policyCalls, Is.EqualTo(1));

            Assert.That(service.TryTakeNext().ErrorCode, Is.EqualTo(CoreErrorCode.Unavailable));
            Assert.That(queue.PendingCount, Is.Zero);
            Assert.That(policyCalls, Is.EqualTo(2));

            Assert.That(service.TryAdmit(envelope).ErrorCode, Is.EqualTo(CoreErrorCode.Conflict));
            Assert.That(queue.PendingCount, Is.Zero);
            Assert.That(policyCalls, Is.EqualTo(3));
        }

        private static IMatchCommandAuthorizationService<string> CreateService(
            out SessionRegistry sessions,
            out IMatchMembershipRegistry members,
            out CommandAdmissionQueue<string> queue,
            out DelegatePolicy policy,
            Func<MatchCommandAuthorizationContext<string>, Result> evaluate)
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(5));
            sessions = composition.CreateSessionRegistry(8);
            members = composition.CreateMatchPlayerRegistry(composition.MatchId, 8);
            queue = composition.CreateCommandAdmissionQueue<string>(8, 8, 8);
            policy = new DelegatePolicy(evaluate);
            return composition.CreateMatchCommandAuthorizationService(sessions, members, queue, policy);
        }

        private static SessionLifecycle RegisterAuthenticated(
            SessionRegistry sessions,
            SessionId sessionId,
            ActorId actorId)
        {
            var session = new SessionLifecycle(sessionId);
            Assert.That(sessions.Register(session).IsSuccess, Is.True);
            Assert.That(session.TryAuthenticate(actorId).IsSuccess, Is.True);
            return session;
        }

        private static CommandEnvelope<string> CreateEnvelope(SessionId sessionId, ulong sequence)
        {
            return new CommandEnvelope<string>(
                sessionId,
                new CommandSequenceId(sequence),
                new ServerTick(7),
                "move");
        }
    }
}
