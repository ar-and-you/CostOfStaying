namespace CostOfStaying.Core.Tests
{
    using CostOfStaying;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;
    using CostOfStaying.Core.Services;
    using NUnit.Framework;

    [TestFixture]
    public sealed class SessionCleanupServiceTests
    {
        [Test]
        public void Constructor_RejectsNullDependencies()
        {
            var sessions = new SessionRegistry(4);
            var queue = new CommandAdmissionQueue<string>(4, 4, 4);
            Assert.Throws<System.ArgumentNullException>(() => new SessionCleanupService<string>(null!, queue));
            Assert.Throws<System.ArgumentNullException>(() => new SessionCleanupService<string>(sessions, null!));
        }

        [Test]
        public void TryRemoveClosedSession_RejectsInvalidAndUnknownIds()
        {
            var service = CreateService(out _, out _);
            Assert.That(service.TryRemoveClosedSession(default).ErrorCode, Is.EqualTo(CoreErrorCode.InvalidArgument));
            Assert.That(service.TryRemoveClosedSession(new SessionId(99)).ErrorCode, Is.EqualTo(CoreErrorCode.NotFound));
        }

        [Test]
        public void TryRemoveClosedSession_RequiresClosedSession()
        {
            var service = CreateService(out SessionRegistry sessions, out _);
            var session = new SessionLifecycle(new SessionId(1));
            sessions.Register(session);

            Assert.That(service.TryRemoveClosedSession(session.SessionId).ErrorCode, Is.EqualTo(CoreErrorCode.InvalidState));
            Assert.That(sessions.Get(session.SessionId).IsSuccess, Is.True);
        }

        [Test]
        public void TryRemoveClosedSession_RejectsWhileCommandsRemainQueued()
        {
            var service = CreateService(out SessionRegistry sessions, out CommandAdmissionQueue<string> queue);
            var session = RegisterAuthenticated(sessions, new SessionId(1));
            var envelope = new CommandEnvelope<string>(session.SessionId, new CommandSequenceId(1), new ServerTick(1), "pending");
            queue.TryEnqueue(envelope);
            session.TryClose();

            Result result = service.TryRemoveClosedSession(session.SessionId);

            Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.InvalidState));
            Assert.That(sessions.Get(session.SessionId).IsSuccess, Is.True);
            Assert.That(queue.PendingCount, Is.EqualTo(1));
        }

        [Test]
        public void TryRemoveClosedSession_RemovesAfterQueueDrainAndReleasesReplayCapacity()
        {
            var service = CreateService(out SessionRegistry sessions, out CommandAdmissionQueue<string> queue);
            var first = RegisterAuthenticated(sessions, new SessionId(1));
            var envelope = new CommandEnvelope<string>(first.SessionId, new CommandSequenceId(1), new ServerTick(1), "done");
            Assert.That(queue.TryEnqueue(envelope).IsSuccess, Is.True);
            Assert.That(queue.TryDequeue(out _), Is.True);
            first.TryClose();

            Assert.That(service.TryRemoveClosedSession(first.SessionId).IsSuccess, Is.True);
            Assert.That(sessions.Get(first.SessionId).ErrorCode, Is.EqualTo(CoreErrorCode.NotFound));

            var second = RegisterAuthenticated(sessions, new SessionId(2));
            var next = new CommandEnvelope<string>(second.SessionId, new CommandSequenceId(1), new ServerTick(2), "next");
            Assert.That(queue.TryEnqueue(next).IsSuccess, Is.True);
        }

        [Test]
        public void TryRemoveClosedSession_AllowsSessionThatNeverAdmittedCommands()
        {
            var service = CreateService(out SessionRegistry sessions, out _);
            var session = new SessionLifecycle(new SessionId(1));
            sessions.Register(session);
            session.TryClose();

            Assert.That(service.TryRemoveClosedSession(session.SessionId).IsSuccess, Is.True);
            Assert.That(sessions.Get(session.SessionId).ErrorCode, Is.EqualTo(CoreErrorCode.NotFound));
        }

        [Test]
        public void TryRemoveClosedSession_ReleasesReplayStateFromEveryRegisteredQueue()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(5));
            var sessions = composition.CreateSessionRegistry(4);
            var stringQueue = composition.CreateCommandAdmissionQueue<string>(8, 1, 4);
            var intQueue = composition.CreateCommandAdmissionQueue<int>(8, 1, 4);
            composition.CreateCommandAdmissionService(sessions, stringQueue);
            composition.CreateCommandAdmissionService(sessions, intQueue);
            var first = new SessionLifecycle(new SessionId(10));
            Assert.That(sessions.Register(first).IsSuccess, Is.True);

            Assert.That(stringQueue.TryEnqueue(new CommandEnvelope<string>(
                first.SessionId, new CommandSequenceId(1), new ServerTick(1), "first")).IsSuccess, Is.True);
            Assert.That(intQueue.TryEnqueue(new CommandEnvelope<int>(
                first.SessionId, new CommandSequenceId(1), new ServerTick(1), 1)).IsSuccess, Is.True);
            Assert.That(stringQueue.TryDequeue(out _), Is.True);
            Assert.That(intQueue.TryDequeue(out _), Is.True);
            first.TryClose();

            IConnectionSessionRegistry connections = composition.CreateConnectionSessionRegistry(sessions, 4);
            ISessionCleanupService<string> cleanup =
                composition.CreateSessionCleanupService(sessions, stringQueue, connections);
            Assert.That(cleanup.TryRemoveClosedSession(first.SessionId).IsSuccess, Is.True);

            var second = new SessionLifecycle(new SessionId(11));
            Assert.That(sessions.Register(second).IsSuccess, Is.True);
            Assert.That(stringQueue.TryEnqueue(new CommandEnvelope<string>(
                second.SessionId, new CommandSequenceId(1), new ServerTick(2), "second")).IsSuccess, Is.True);
            Assert.That(intQueue.TryEnqueue(new CommandEnvelope<int>(
                second.SessionId, new CommandSequenceId(1), new ServerTick(2), 2)).IsSuccess, Is.True);
        }

        [Test]
        public void TryRemoveClosedSession_PreflightsAllQueuesBeforeResettingAnyReplayState()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(6));
            var sessions = composition.CreateSessionRegistry(4);
            var firstQueue = composition.CreateCommandAdmissionQueue<string>(8, 1, 4);
            var secondQueue = composition.CreateCommandAdmissionQueue<int>(8, 1, 4);
            composition.CreateCommandAdmissionService(sessions, firstQueue);
            composition.CreateCommandAdmissionService(sessions, secondQueue);
            var session = new SessionLifecycle(new SessionId(20));
            Assert.That(sessions.Register(session).IsSuccess, Is.True);

            Assert.That(firstQueue.TryEnqueue(new CommandEnvelope<string>(
                session.SessionId, new CommandSequenceId(1), new ServerTick(1), "first")).IsSuccess, Is.True);
            Assert.That(secondQueue.TryEnqueue(new CommandEnvelope<int>(
                session.SessionId, new CommandSequenceId(1), new ServerTick(1), 1)).IsSuccess, Is.True);
            Assert.That(firstQueue.TryDequeue(out _), Is.True);
            session.TryClose();

            IConnectionSessionRegistry connections = composition.CreateConnectionSessionRegistry(sessions, 4);
            ISessionCleanupService<string> cleanup =
                composition.CreateSessionCleanupService(sessions, firstQueue, connections);

            Assert.That(cleanup.TryRemoveClosedSession(session.SessionId).ErrorCode, Is.EqualTo(CoreErrorCode.InvalidState));
            Assert.That(firstQueue.TryEnqueue(new CommandEnvelope<string>(
                session.SessionId, new CommandSequenceId(1), new ServerTick(2), "replay")).ErrorCode,
                Is.EqualTo(CoreErrorCode.Conflict));
            Assert.That(sessions.Get(session.SessionId).IsSuccess, Is.True);

            Assert.That(secondQueue.TryDequeue(out _), Is.True);
            Assert.That(cleanup.TryRemoveClosedSession(session.SessionId).IsSuccess, Is.True);
        }

        [Test]
        public void AdmissionQueue_CannotBeSharedAcrossDifferentSessionRegistries()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(7));
            var firstSessions = composition.CreateSessionRegistry(4);
            var secondSessions = composition.CreateSessionRegistry(4);
            var sharedQueue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            composition.CreateCommandAdmissionService(firstSessions, sharedQueue);

            Assert.Throws<System.ArgumentException>(() =>
                composition.CreateCommandAdmissionService(secondSessions, sharedQueue));
        }

        [Test]
        public void AuthorizationFactory_NullPolicyDoesNotBindQueueToRegistry()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(8));
            var firstSessions = composition.CreateSessionRegistry(4);
            var secondSessions = composition.CreateSessionRegistry(4);
            var players = composition.CreateMatchPlayerRegistry(composition.MatchId, 4);
            IMatchLifecycle match = composition.CreateMatchLifecycle(composition.MatchId);
            var queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);

            Assert.Throws<System.ArgumentNullException>(() =>
                composition.CreateMatchCommandAuthorizationService(
                    firstSessions, match, players, queue, null!));

            Assert.DoesNotThrow(() =>
                composition.CreateCommandAdmissionService(secondSessions, queue));
        }

        [Test]
        public void Composition_RejectsDelegatingSessionRegistryBeforeBindingQueue()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(9));
            var sessions = composition.CreateSessionRegistry(4);
            var queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            var wrapper = new DelegatingSessionRegistry(sessions);

            Assert.Throws<System.ArgumentException>(() =>
                composition.CreateCommandAdmissionService(wrapper, queue));

            Assert.DoesNotThrow(() =>
                composition.CreateCommandAdmissionService(sessions, queue));
        }

        [Test]
        public void MatchAdmissionFactory_RegistersQueueForCoordinatedCleanup()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(10));
            var sessions = composition.CreateSessionRegistry(4);
            var players = composition.CreateMatchPlayerRegistry(composition.MatchId, 4);
            var matchQueue = composition.CreateCommandAdmissionQueue<string>(8, 1, 4);
            var cleanupQueue = composition.CreateCommandAdmissionQueue<int>(8, 1, 4);
            composition.CreateMatchCommandAdmissionService(sessions, players, matchQueue);
            composition.CreateCommandAdmissionService(sessions, cleanupQueue);
            var first = new SessionLifecycle(new SessionId(30));
            Assert.That(sessions.Register(first).IsSuccess, Is.True);
            Assert.That(matchQueue.TryEnqueue(new CommandEnvelope<string>(
                first.SessionId, new CommandSequenceId(1), new ServerTick(1), "match")).IsSuccess, Is.True);
            Assert.That(matchQueue.TryDequeue(out _), Is.True);
            first.TryClose();

            IConnectionSessionRegistry connections = composition.CreateConnectionSessionRegistry(sessions, 4);
            ISessionCleanupService<int> cleanup =
                composition.CreateSessionCleanupService(sessions, cleanupQueue, connections);
            Assert.That(cleanup.TryRemoveClosedSession(first.SessionId).IsSuccess, Is.True);

            var second = new SessionLifecycle(new SessionId(31));
            Assert.That(sessions.Register(second).IsSuccess, Is.True);
            Assert.That(matchQueue.TryEnqueue(new CommandEnvelope<string>(
                second.SessionId, new CommandSequenceId(1), new ServerTick(2), "next")).IsSuccess, Is.True);
        }

        [Test]
        public void AuthorizationFactory_RegistersQueueForCoordinatedCleanup()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(11));
            var sessions = composition.CreateSessionRegistry(4);
            var players = composition.CreateMatchPlayerRegistry(composition.MatchId, 4);
            IMatchLifecycle match = composition.CreateMatchLifecycle(composition.MatchId);
            var authorizedQueue = composition.CreateCommandAdmissionQueue<string>(8, 1, 4);
            var cleanupQueue = composition.CreateCommandAdmissionQueue<int>(8, 1, 4);
            composition.CreateMatchCommandAuthorizationService(
                sessions, match, players, authorizedQueue, new AllowAllPolicy<string>());
            composition.CreateCommandAdmissionService(sessions, cleanupQueue);
            var first = new SessionLifecycle(new SessionId(40));
            Assert.That(sessions.Register(first).IsSuccess, Is.True);
            Assert.That(authorizedQueue.TryEnqueue(new CommandEnvelope<string>(
                first.SessionId, new CommandSequenceId(1), new ServerTick(1), "authorized")).IsSuccess, Is.True);
            Assert.That(authorizedQueue.TryDequeue(out _), Is.True);
            first.TryClose();

            IConnectionSessionRegistry connections = composition.CreateConnectionSessionRegistry(sessions, 4);
            ISessionCleanupService<int> cleanup =
                composition.CreateSessionCleanupService(sessions, cleanupQueue, connections);
            Assert.That(cleanup.TryRemoveClosedSession(first.SessionId).IsSuccess, Is.True);

            var second = new SessionLifecycle(new SessionId(41));
            Assert.That(sessions.Register(second).IsSuccess, Is.True);
            Assert.That(authorizedQueue.TryEnqueue(new CommandEnvelope<string>(
                second.SessionId, new CommandSequenceId(1), new ServerTick(2), "next")).IsSuccess, Is.True);
        }

        [Test]
        public void CleanupFactory_MismatchedConnectionRegistryDoesNotBindQueue()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(12));
            var firstSessions = composition.CreateSessionRegistry(4);
            var secondSessions = composition.CreateSessionRegistry(4);
            var queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            IConnectionSessionRegistry wrongConnections =
                composition.CreateConnectionSessionRegistry(secondSessions, 4);

            Assert.Throws<System.ArgumentException>(() =>
                composition.CreateSessionCleanupService(firstSessions, queue, wrongConnections));

            Assert.DoesNotThrow(() =>
                composition.CreateSessionCleanupService(
                    secondSessions,
                    queue,
                    composition.CreateConnectionSessionRegistry(secondSessions, 4)));
        }

        [Test]
        public void Cleanup_PrunesAbandonedQueueWithoutKeepingItAlive()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(13));
            var sessions = composition.CreateSessionRegistry(4);
            var session = new SessionLifecycle(new SessionId(50));
            Assert.That(sessions.Register(session).IsSuccess, Is.True);
            session.TryClose();

            System.WeakReference<CommandAdmissionQueue<string>> abandoned =
                RegisterAndAbandonQueue(composition, sessions, session.SessionId);
            for (int attempt = 0; attempt < 3 && abandoned.TryGetTarget(out _); attempt++)
            {
                System.GC.Collect();
                System.GC.WaitForPendingFinalizers();
                System.GC.Collect();
            }

            Assert.That(abandoned.TryGetTarget(out _), Is.False);

            var cleanupQueue = composition.CreateCommandAdmissionQueue<int>(8, 4, 4);
            IConnectionSessionRegistry connections = composition.CreateConnectionSessionRegistry(sessions, 4);
            ISessionCleanupService<int> cleanup =
                composition.CreateSessionCleanupService(sessions, cleanupQueue, connections);
            Assert.That(cleanup.TryRemoveClosedSession(session.SessionId).IsSuccess, Is.True);
        }

        [System.Runtime.CompilerServices.MethodImpl(
            System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static System.WeakReference<CommandAdmissionQueue<string>> RegisterAndAbandonQueue(
            CoreComposition composition,
            SessionRegistry sessions,
            SessionId sessionId)
        {
            var queue = composition.CreateCommandAdmissionQueue<string>(8, 4, 4);
            composition.CreateCommandAdmissionService(sessions, queue);
            Assert.That(queue.TryEnqueue(new CommandEnvelope<string>(
                sessionId, new CommandSequenceId(1), new ServerTick(1), "abandoned")).IsSuccess, Is.True);
            return new System.WeakReference<CommandAdmissionQueue<string>>(queue);
        }

        private sealed class AllowAllPolicy<TCommand> : IMatchCommandAuthorizationPolicy<TCommand>
        {
            public Result Authorize(MatchCommandAuthorizationContext<TCommand> context) => Result.Success();
        }

        private sealed class DelegatingSessionRegistry : ISessionRegistry
        {
            private readonly ISessionRegistry _inner;

            internal DelegatingSessionRegistry(ISessionRegistry inner)
            {
                _inner = inner;
            }

            public MatchId MatchId => _inner.MatchId;
            public int Capacity => _inner.Capacity;
            public int Count => _inner.Count;
            public Result Register(ISessionLifecycle session) => _inner.Register(session);
            public Result<ISessionLifecycle> Get(SessionId sessionId) => _inner.Get(sessionId);
            public System.Collections.Generic.IReadOnlyList<SessionId> GetSessionIdsSnapshot() =>
                _inner.GetSessionIdsSnapshot();
        }

        private static SessionCleanupService<string> CreateService(
            out SessionRegistry sessions,
            out CommandAdmissionQueue<string> queue)
        {
            sessions = new SessionRegistry(4);
            queue = new CommandAdmissionQueue<string>(4, 1, 4);
            return new SessionCleanupService<string>(sessions, queue);
        }

        private static SessionLifecycle RegisterAuthenticated(SessionRegistry sessions, SessionId sessionId)
        {
            var session = new SessionLifecycle(sessionId);
            sessions.Register(session);
            session.TryAuthenticate(new ActorId(7));
            return session;
        }
    }
}
