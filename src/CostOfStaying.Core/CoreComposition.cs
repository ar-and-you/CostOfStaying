namespace CostOfStaying.Core
{
    using System;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;
    using CostOfStaying.Core.Services;

    /// <summary>
    /// Composition root for one server-owned Core simulation scope.
    /// Create one instance per match scope; it owns the match-scoped ledger and creates match/player aggregates.
    /// All mutation remains single-writer/server-serialized.
    /// </summary>
    public sealed class CoreComposition
    {
        private readonly IBetrayalLedger _betrayalLedger;
        private readonly MatchExecutionGate _matchExecutionGate;

        private CoreComposition(MatchId matchId)
        {
            if (!matchId.IsValid)
                throw new ArgumentException("Match identity must be non-zero.", nameof(matchId));

            MatchId = matchId;
            _betrayalLedger = new BetrayalLedger(matchId);
            _matchExecutionGate = new MatchExecutionGate(matchId);
        }

        public MatchId MatchId { get; }

        /// <summary>
        /// Returns the one single-writer guard owned by this match composition.
        /// The host must use this same instance for Tick and every gameplay command handler.
        /// </summary>
        public MatchExecutionGate CreateMatchExecutionGate()
        {
            return _matchExecutionGate;
        }

        public IBetrayalLedger BetrayalLedger => _betrayalLedger;

        public static CoreComposition Create(MatchId matchId) => new CoreComposition(matchId);

        public IVitalityAccount CreateVitalityAccount(ActorId playerId, uint maximum = VitalityAccount.DefaultMaximum)
        {
            return new VitalityAccount(MatchId, playerId, maximum);
        }

        public IMatchLifecycle CreateMatchLifecycle(MatchId matchId)
        {
            EnsureMatchScope(matchId);
            return new MatchLifecycle(matchId);
        }

        public ISessionLifecycle CreateSessionLifecycle(SessionId sessionId)
        {
            return new SessionLifecycle(sessionId);
        }

        public SessionRegistry CreateSessionRegistry(int capacity)
        {
            return new SessionRegistry(MatchId, capacity);
        }

        public IConnectionSessionRegistry CreateConnectionSessionRegistry(ISessionRegistry sessions, int capacity)
        {
            EnsureSessionRegistryScope(sessions);
            return new ConnectionSessionRegistry(sessions, capacity);
        }

        public IMatchPlayerRegistry CreateMatchPlayerRegistry(MatchId matchId, int capacity)
        {
            EnsureMatchScope(matchId);
            return new MatchPlayerRegistry(matchId, capacity);
        }

        public IMatchRosterSnapshotBuilder CreateMatchRosterSnapshotBuilder(
            IMatchLifecycle match,
            IMatchPlayerRegistry players)
        {
            if (match is null)
                throw new ArgumentNullException(nameof(match));
            if (players is null)
                throw new ArgumentNullException(nameof(players));

            EnsureMatchScope(match.MatchId);
            EnsureMatchScope(players.MatchId);
            return new MatchRosterSnapshotBuilder(match, players);
        }

        /// <summary>
        /// Creates session-only admission for non-gameplay messages. Gameplay-sensitive
        /// commands require the explicit technical ingress pipeline and a later Domain decision.
        /// </summary>
        public ICommandAdmissionService<TCommand> CreateCommandAdmissionService<TCommand>(
            ISessionRegistry sessions,
            CommandAdmissionQueue<TCommand> queue)
        {
            EnsureNotGameplaySensitive<TCommand>();
            EnsureSessionRegistryScope(sessions);
            EnsureQueueScope(queue);
            ICommandAdmissionService<TCommand> service = new CommandAdmissionService<TCommand>(sessions, queue);
            RegisterReplayQueue(sessions, queue);
            return service;
        }

        /// <summary>
        /// Creates identity-only membership admission for non-gameplay messages.
        /// Gameplay-sensitive commands require explicit technical ingress checks, then
        /// final eligibility validation and mutation inside the Host's Domain boundary.
        /// </summary>
        public IMatchCommandAdmissionService<TCommand> CreateMatchCommandAdmissionService<TCommand>(
            ISessionRegistry sessions,
            IMatchMembershipRegistry players,
            CommandAdmissionQueue<TCommand> queue)
        {
            EnsureNotGameplaySensitive<TCommand>();
            EnsureSessionRegistryScope(sessions);
            if (players is null)
                throw new ArgumentNullException(nameof(players));

            EnsureMatchScope(players.MatchId);
            EnsureQueueScope(queue);
            ICommandAdmissionService<TCommand> inner = new CommandAdmissionService<TCommand>(sessions, queue);
            IMatchCommandAdmissionService<TCommand> service =
                new MatchCommandAdmissionService<TCommand>(sessions, players, inner);
            RegisterReplayQueue(sessions, queue);
            return service;
        }

        /// <summary>
        /// Creates a technical ingress gate for commands which need an explicit policy.
        /// The policy cannot make gameplay decisions; Host/Domain must revalidate and mutate
        /// gameplay state in one serialized operation before applying any effects.
        /// </summary>
        public IMatchCommandAuthorizationService<TCommand> CreateMatchCommandAuthorizationService<TCommand>(
            ISessionRegistry sessions,
            IMatchMembershipRegistry members,
            CommandAdmissionQueue<TCommand> queue,
            IMatchCommandAuthorizationPolicy<TCommand> policy)
        {
            EnsureSessionRegistryScope(sessions);
            if (members is null)
                throw new ArgumentNullException(nameof(members));

            EnsureMatchScope(members.MatchId);
            EnsureQueueScope(queue);
            if (policy is null)
                throw new ArgumentNullException(nameof(policy));

            IMatchCommandAdmissionService<TCommand> admission =
                CreateMatchCommandAdmissionServiceForAuthorizedPipeline(sessions, members, queue);
            IMatchCommandAuthorizationService<TCommand> service =
                new MatchCommandAuthorizationService<TCommand>(
                    sessions,
                    members,
                    admission,
                    policy);
            RegisterReplayQueue(sessions, queue);
            return service;
        }

        /// <summary>
        /// Transitional compatibility overload. The lifecycle is used only to verify
        /// match scope; its Phase and the player's VitalityAccount are never read.
        /// Prefer the identity-only overload.
        /// </summary>
        [Obsolete("Use the overload accepting IMatchMembershipRegistry; Core authorization is technical ingress only.")]
        public IMatchCommandAuthorizationService<TCommand> CreateMatchCommandAuthorizationService<TCommand>(
            ISessionRegistry sessions,
            IMatchLifecycle match,
            IMatchPlayerRegistry players,
            CommandAdmissionQueue<TCommand> queue,
            IMatchCommandAuthorizationPolicy<TCommand> policy)
        {
            if (match is null)
                throw new ArgumentNullException(nameof(match));
            if (players is null)
                throw new ArgumentNullException(nameof(players));
            EnsureMatchScope(match.MatchId);
            EnsureMatchScope(players.MatchId);
            if (match.MatchId != players.MatchId)
                throw new ArgumentException("Lifecycle and membership must use the same MatchId.");

            return CreateMatchCommandAuthorizationService(sessions, (IMatchMembershipRegistry)players, queue, policy);
        }

        public IMatchCommandPayloadValidationService<TCommand> CreateMatchCommandPayloadValidationService<TCommand>(
            IMatchCommandAuthorizationService<TCommand> authorization,
            ICommandPayloadValidator<TCommand> validator)
        {
            if (authorization is null)
                throw new ArgumentNullException(nameof(authorization));

            EnsureMatchScope(authorization.MatchId);
            return new MatchCommandPayloadValidationService<TCommand>(authorization, validator);
        }

        public ISessionCleanupService<TCommand> CreateSessionCleanupService<TCommand>(
            SessionRegistry sessions,
            CommandAdmissionQueue<TCommand> queue,
            IConnectionSessionRegistry connections)
        {
            EnsureSessionRegistryScope(sessions);
            EnsureQueueScope(queue);
            if (!(connections is ConnectionSessionRegistry connectionRegistry) ||
                !connectionRegistry.IsBackedBy(sessions))
            {
                throw new ArgumentException(
                    "Connection registry must use the same SessionRegistry instance as cleanup.",
                    nameof(connections));
            }

            ISessionCleanupService<TCommand> inner =
                SessionCleanupService<TCommand>.CreateCoordinated(
                    sessions,
                    ReplayStateCoordinator.GetFor(sessions));
            ISessionCleanupService<TCommand> service =
                new ConnectionAwareSessionCleanupService<TCommand>(inner, connections);
            RegisterReplayQueue(sessions, queue);
            return service;
        }

        /// <summary>
        /// Retires a queue after its pending work has drained. A retired queue cannot be
        /// admitted again and is removed from the session's replay-cleanup coordination set.
        /// </summary>
        public Result RetireCommandAdmissionQueue<TCommand>(
            ISessionRegistry sessions,
            CommandAdmissionQueue<TCommand> queue)
        {
            EnsureSessionRegistryScope(sessions);
            EnsureQueueScope(queue);
            return ReplayStateCoordinator.GetFor(sessions).RetireQueue(queue);
        }

        public CommandAdmissionQueue<TCommand> CreateCommandAdmissionQueue<TCommand>(
            ulong maximumSequenceJump,
            int maximumTrackedSessions,
            int capacity)
        {
            return new CommandAdmissionQueue<TCommand>(MatchId, maximumSequenceJump, maximumTrackedSessions, capacity);
        }

        private static void RegisterReplayQueue<TCommand>(
            ISessionRegistry sessions,
            CommandAdmissionQueue<TCommand> queue)
        {
            if (!ReplayStateCoordinator.GetFor(sessions).RegisterQueue(queue))
            {
                throw new ArgumentException(
                    "A command admission queue can be bound to only one SessionRegistry instance.",
                    nameof(queue));
            }
        }

        private void EnsureSessionRegistryScope(ISessionRegistry sessions)
        {
            if (sessions is null)
                throw new ArgumentNullException(nameof(sessions));

            if (!(sessions is SessionRegistry))
            {
                throw new ArgumentException(
                    "CoreComposition requires the canonical SessionRegistry instance; delegating wrappers are not supported.",
                    nameof(sessions));
            }

            EnsureMatchScope(sessions.MatchId);
        }

        private void EnsureQueueScope<TCommand>(CommandAdmissionQueue<TCommand> queue)
        {
            if (queue is null)
                throw new ArgumentNullException(nameof(queue));

            EnsureMatchScope(queue.MatchId);
        }

        private void EnsureMatchScope(MatchId matchId)
        {
            if (!matchId.IsValid || matchId != MatchId)
            {
                throw new ArgumentException(
                    "Match-scoped resources must use the MatchId owned by this CoreComposition.",
                    nameof(matchId));
            }
        }

        private static void EnsureNotGameplaySensitive<TCommand>()
        {
            if (typeof(IGameplaySensitiveCommand).IsAssignableFrom(typeof(TCommand)))
            {
                throw new InvalidOperationException(
                    "Gameplay-sensitive commands require explicit technical ingress checks and final Domain authorization.");
            }
        }

        private static IMatchCommandAdmissionService<TCommand> CreateMatchCommandAdmissionServiceForAuthorizedPipeline<TCommand>(
            ISessionRegistry sessions,
            IMatchMembershipRegistry players,
            CommandAdmissionQueue<TCommand> queue)
        {
            ICommandAdmissionService<TCommand> inner = new CommandAdmissionService<TCommand>(sessions, queue, allowGameplaySensitiveCommands: true);
            return new MatchCommandAdmissionService<TCommand>(sessions, players, inner);
        }
    }
}
