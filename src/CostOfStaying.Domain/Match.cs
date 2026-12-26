using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace CostOfStaying.Domain
{
    /// <summary>
    /// Domain match aggregate. It validates gameplay state transitions using
    /// supplied inputs and an injected clock. This assembly has no transport,
    /// authentication, or server runtime; a host adapter must enforce those boundaries.
    /// This class has no Unity or FishNet dependencies.
    /// </summary>
    public sealed class Match
    {
        public Guid Id { get; }
        private readonly MatchConfig _config;
        internal MatchConfig ConfigSnapshot => _config;
        public MatchConfig Config => _config.CreateValidatedSnapshot();
        public IMatchClock Clock { get; }
        public MatchState State { get; internal set; } = MatchState.Created;
        public MatchOutcome Outcome { get; internal set; } = MatchOutcome.None;
        public Guid? WinnerId { get; internal set; }

        private readonly Dictionary<Guid, Player> _players = new Dictionary<Guid, Player>();
        private readonly List<DomainEvent> _events = new List<DomainEvent>();
        private long _aggregateChangeVersion;
        private readonly ReadOnlyDictionary<Guid, Player> _playersView;
        private readonly ReadOnlyCollection<DomainEvent> _eventsView;

        /// <summary>Players by id. Includes Alive and Spirit participants. Read-only view of the aggregate roster.</summary>
        public IReadOnlyDictionary<Guid, Player> Players => _playersView;

        /// <summary>Ordered domain events emitted since match creation. Callers cannot append or reorder the log.</summary>
        public IReadOnlyList<DomainEvent> Events => _eventsView;

        /// <summary>Monotonic marker for observable aggregate changes, including event-log appends.</summary>
        public long AggregateChangeVersion => _aggregateChangeVersion;

        /// <summary>Advances the aggregate change marker before an authoritative mutation is applied.</summary>
        internal void MarkChanged()
        {
            checked { _aggregateChangeVersion++; }
        }

        private void SetSimulationCursor(double cursorSeconds)
        {
            if (_simulationCursorSeconds.HasValue && _simulationCursorSeconds.Value.Equals(cursorSeconds))
                return;

            MarkChanged();
            _simulationCursorSeconds = cursorSeconds;
        }

        private void SetSimulationCatchUpPending(bool pending)
        {
            if (_simulationCatchUpPending == pending)
                return;

            MarkChanged();
            _simulationCatchUpPending = pending;
        }

        /// <summary>Idempotency store for transfer request ids (SUFFERING_TRANSFER_SYSTEM).</summary>
        private readonly TransferPolicy _transferPolicy;

        /// <summary>Match-local bounded snapshot of retained transfer idempotency keys.</summary>
        public IReadOnlyCollection<string> ProcessedRequestIds => _transferPolicy.ProcessedRequestIds;

        // --- Vote state (RULE-03) ---
        public double? VoteOpenedAtSeconds { get; internal set; }
        public double? VoteDeadlineSeconds { get; internal set; }

        /// <summary>Electorate captured when the vote opened. Votes change only through <see cref="CastVote"/>.</summary>
        public IReadOnlyDictionary<Guid, VoteChoice> Votes => _voting.Votes;
        public bool VoteHasBeenOpened { get; internal set; }

        // RULE-03 guard: the vote opens when the alive count reaches three,
        // which requires at least one Alive->Spirit transition. A match that
        // starts with three alive players never "reaches" three and must not
        // open the surrender vote at t=0.
        private int _spiritTransitionCount;

        // --- Time limit reference ---
        public double? StartedAtSeconds { get; private set; }

        // Domain-event timestamps follow the simulation cursor while Tick is processing.
        private double? _eventTimeOverride;
        // Last fully advanced simulation boundary; prevents skipped/replayed time when frame delta is clamped.
        private double? _simulationCursorSeconds;
        // Set only when bounded catch-up or a regressing clock sample leaves time unresolved.
        private bool _simulationCatchUpPending;
        // Monotonic per-match sequence keeps generated domain IDs reproducible during replay.
        private long _nextDebuffSequence;
        internal bool IsGameplayActive => State == MatchState.Running || State == MatchState.VoteOpen;
        // Do not accept player actions while Tick has deferred chronological simulation work.
        internal bool IsSimulationCatchUpPending => _simulationCatchUpPending;

        private readonly CollapseScheduler _collapseScheduler;
        private readonly VotingProcedure _voting;
        private readonly EndConditionEvaluator _endConditions;

        public Match(Guid id, MatchConfig config, IMatchClock clock)
        {
            if (id == Guid.Empty)
                throw new ArgumentException("Match id must not be empty.", nameof(id));

            Id = id;
            _config = (config ?? throw new ArgumentNullException(nameof(config))).CreateValidatedSnapshot();
            Clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _collapseScheduler = new CollapseScheduler(this);
            _transferPolicy = new TransferPolicy(this);
            _endConditions = new EndConditionEvaluator(this);
            _voting = new VotingProcedure(this);
            _playersView = new ReadOnlyDictionary<Guid, Player>(_players);
            _eventsView = new ReadOnlyCollection<DomainEvent>(_events);
        }

        // -----------------------------------------------------------------
        // Lifecycle
        // -----------------------------------------------------------------

        public Player AddPlayer(Guid playerId)
        {
            if (playerId == Guid.Empty)
                throw new ArgumentException("Player id must not be empty.", nameof(playerId));

            if (State != MatchState.Created && State != MatchState.Waiting)
                throw new InvalidOperationException($"Cannot add player in state {State}.");
            if (Players.ContainsKey(playerId))
                throw new InvalidOperationException($"Player {playerId} already in match.");
            if (Players.Count >= _config.PlayerCount)
                throw new InvalidOperationException($"Match is full ({_config.PlayerCount}).");

            var player = new Player(playerId, _config);
            MarkChanged();
            _players[playerId] = player;

            if (State == MatchState.Created)
                State = MatchState.Waiting;

            return player;
        }

        /// <summary>
        /// Detaches a player without a Spirit transition. Friend assemblies use this
        /// to prove vote admission fails closed if the roster and the vote snapshot diverge.
        /// It is not a gameplay command and is invisible to other assemblies.
        /// </summary>
        internal bool RemovePlayerFromRoster(Guid playerId)
        {
            if (!_players.ContainsKey(playerId))
                return false;
            MarkChanged();
            return _players.Remove(playerId);
        }

        public void Start()
        {
            if (State != MatchState.Waiting && State != MatchState.Created)
                throw new InvalidOperationException($"Cannot start from {State}.");
            if (Players.Count == 0)
                throw new InvalidOperationException("Cannot start with no players.");

            MarkChanged();
            State = MatchState.Running;
            double startTime = Clock.NowSeconds;
            StartedAtSeconds = startTime;
            SetSimulationCursor(startTime);
            foreach (Player player in Players.Values)
                player.State = PlayerState.Alive;

            // Establish the full roster before deriving one shared interval.
            double initialInterval = _collapseScheduler.CurrentCollapseIntervalSeconds();
            foreach (Player player in Players.Values)
            {
                player.NextCollapseAtSeconds = startTime + initialInterval;
                player.LastCollapseIntervalSeconds = initialInterval;
            }

            Emit(DomainEventKind.MatchStarted, null, null, $"players={Players.Count}");
        }

        // -----------------------------------------------------------------
        // Tick — simulation advance (vitality drain, debuff expiry, collapse, vote, time limit)
        // -----------------------------------------------------------------

        /// <summary>
        /// Advance the simulation to the injected monotonic clock's current time.
        /// Elapsed time is measured from the per-match cursor; non-Collapse boundaries
        /// are processed chronologically, while ADR-106 Collapse is evaluated once at
        /// the current Tick endpoint so missed intervals are skipped rather than replayed.
        /// A production host must supply a monotonic clock and serialize aggregate calls.
        /// </summary>
        public void Tick(double deltaSeconds)
        {
            if (State == MatchState.Completed || State == MatchState.Ending)
                return;
            if (State != MatchState.Running && State != MatchState.VoteOpen)
                return;
            if (deltaSeconds <= 0 || double.IsNaN(deltaSeconds) || double.IsInfinity(deltaSeconds))
                return;

            double endTime = Clock.NowSeconds;
            if (double.IsNaN(endTime) || double.IsInfinity(endTime))
                return;

            const double epsilon = 1e-9;
            double cursor = _simulationCursorSeconds ?? StartedAtSeconds ?? endTime;

            // A monotonic clock must never move behind the last committed simulation
            // boundary. Ignore a regressing sample rather than rewinding gameplay.
            if (endTime < cursor - epsilon)
            {
                SetSimulationCatchUpPending(true);
                return;
            }

            _eventTimeOverride = cursor;
            try
            {
                int iterations = 0;
                bool endpointProcessed = false;

                while (true)
                {
                    // Bound work per host tick. Keep the exact next boundary so a later
                    // Tick resumes without losing elapsed time or partially replaying it.
                    if (iterations >= 100000)
                        break;
                    iterations++;

                    ProcessSimulationEventsAt(cursor, allowCollapse: cursor >= endTime - epsilon);
                    SetSimulationCursor(cursor);

                    if (State == MatchState.Completed || State == MatchState.Ending)
                        break;

                    if (cursor >= endTime - epsilon)
                    {
                        endpointProcessed = true;
                        break;
                    }

                    double next = endTime;
                    // Deliberately exclude NextCollapseAtSeconds from historical event
                    // boundaries. ADR-106 applies at most one overdue Collapse per player
                    // at endTime, then ApplyCollapse schedules the next event from endTime.
                    foreach (Player player in Players.Values.Where(p => p.State == PlayerState.Alive))
                    {
                        foreach (Debuff debuff in player.Debuffs)
                        {
                            if (debuff.RemainingSeconds > epsilon)
                                next = Math.Min(next, cursor + debuff.RemainingSeconds);
                        }

                        double decay = player.TotalDecayPerSecond;
                        if (decay > 0 && player.Vitality > epsilon)
                            next = Math.Min(next, cursor + (player.Vitality / decay));
                    }

                    if (State == MatchState.VoteOpen && VoteDeadlineSeconds.HasValue &&
                        VoteDeadlineSeconds.Value > cursor + epsilon)
                        next = Math.Min(next, VoteDeadlineSeconds.Value);

                    if (StartedAtSeconds.HasValue)
                    {
                        double matchDeadline = StartedAtSeconds.Value + _config.MatchTimeLimitSeconds;
                        if (matchDeadline > cursor + epsilon)
                            next = Math.Min(next, matchDeadline);
                    }

                    if (next <= cursor + epsilon)
                        next = endTime;

                    double segment = Math.Max(0.0, next - cursor);
                    if (segment > 0)
                    {
                        foreach (Player player in Players.Values.Where(p => p.State == PlayerState.Alive))
                        {
                            VitalityAdvancer.Advance(this, player, segment);
                        }
                    }

                    cursor = next;
                    _simulationCursorSeconds = cursor;
                    _eventTimeOverride = cursor;
                }

                // If the work limit was reached exactly at the endpoint, process that
                // endpoint once; otherwise leave the cursor at the pending boundary for
                // the next host tick to resume.
                if (!endpointProcessed &&
                    State != MatchState.Completed && State != MatchState.Ending &&
                    cursor >= endTime - epsilon)
                {
                    _eventTimeOverride = endTime;
                    ProcessSimulationEventsAt(endTime, allowCollapse: true);
                    SetSimulationCursor(endTime);
                }

                SetSimulationCatchUpPending(
                    State != MatchState.Completed && State != MatchState.Ending &&
                    cursor < endTime - epsilon);
            }
            finally
            {
                _eventTimeOverride = null;
            }
        }

        private void ProcessSimulationEventsAt(double now, bool allowCollapse)
        {
            var newlyDead = Players.Values
                .Where(p => p.State == PlayerState.Alive && p.Vitality <= 1e-9)
                .ToList();

            foreach (Player player in newlyDead)
                TransitionToSpirit(player, now);

            // ADR-106: evaluate overdue Collapse once at the current Tick endpoint,
            // not at each historical event boundary crossed by a delayed frame.
            // This skips missed intervals and lets ApplyCollapse schedule the next
            // occurrence relative to the current monotonic clock sample.
            if (allowCollapse && (State == MatchState.Running || State == MatchState.VoteOpen))
            {
                var duePlayers = Players.Values
                    .Where(p => p.State == PlayerState.Alive && p.NextCollapseAtSeconds <= now + 1e-9)
                    .ToList();

                foreach (Player player in duePlayers)
                    _collapseScheduler.ApplyCollapse(player, now);
            }

            if (newlyDead.Count > 0)
                _collapseScheduler.RescheduleCollapses(now);

            if (State == MatchState.VoteOpen && VoteDeadlineSeconds.HasValue && now >= VoteDeadlineSeconds.Value - 1e-9)
            {
                _voting.Close(now);
                if (State == MatchState.Completed || State == MatchState.Ending)
                    return;
            }

            if (State == MatchState.Running && !VoteHasBeenOpened && _spiritTransitionCount > 0 && AliveCount() == 3)
                _voting.Open(now);

            EvaluateEndConditions(now);
        }

        // -----------------------------------------------------------------
        // Collapse (RULE-01 + COLLAPSE_SYSTEM reschedule policy)
        // -----------------------------------------------------------------

        internal string CreateNextDebuffId()
        {
            checked { _nextDebuffSequence++; }
            return $"collapse-{Id:N}-{_nextDebuffSequence:D12}";
        }

        internal void RescheduleCollapses(double now)
        {
            _collapseScheduler.RescheduleCollapses(now);
        }

        // -----------------------------------------------------------------
        // Death -> Spirit
        // -----------------------------------------------------------------

        private void TransitionToSpirit(Player player, double now)
        {
            MarkChanged();
            player.State = PlayerState.Spirit;
            // Spirit starts with zero vitality, no further decay
            player.Vitality = 0;
            _spiritTransitionCount++;
            Emit(DomainEventKind.PlayerDied, player.Id, null, "Alive->Spirit");
        }

        // -----------------------------------------------------------------
        // Suffering Transfer (RULE-02)
        // -----------------------------------------------------------------

        public enum TransferResult
        {
            Success,
            RejectedDifferentMatch, // not applicable in single-match aggregate, kept for API completeness
            RejectedSelfTarget,
            RejectedNotAlive,
            RejectedNoDebuff,
            RejectedOutOfRange,
            RejectedCooldown,
            RejectedTargetFull,
            RejectedDuplicateRequest,
            RejectedMatchNotActive,
            RejectedInvalidDistance,
            RejectedInvalidRequestId,
            RejectedSimulationCatchUpPending
        }

        /// <summary>
        /// Performs side-effect-free validation for a suffering transfer. This method
        /// never changes player state, idempotency retention, or Domain events.
        /// Its result is advisory: a caller that later mutates must revalidate under the
        /// same single-writer boundary to avoid a time/state-of-check race.
        /// </summary>
        public TransferResult ValidateTransfer(Guid sourceId, Guid targetId, double distanceMeters, string requestId)
        {
            return _transferPolicy.Validate(
                sourceId,
                targetId,
                distanceMeters,
                requestId);
        }

        /// <summary>
        /// Attempt a suffering transfer. All conditions are checked before mutation;
        /// rejection events are preserved for existing callers (RULE-02).
        /// distanceMeters is supplied by the caller. A trusted server integration
        /// must measure it; this aggregate validates the supplied value but does not
        /// measure player positions or authenticate the caller.
        /// </summary>
        public TransferResult TryTransfer(Guid sourceId, Guid targetId, double distanceMeters, string requestId)
        {
            return _transferPolicy.Execute(sourceId, targetId, distanceMeters, requestId, recordRejectionEvent: true);
        }

        /// <summary>
        /// Executes the same transfer validation and mutation as TryTransfer, but does
        /// not append a TransferRejected event when validation fails. This is intended
        /// for a trusted command boundary whose rejection contract requires no Domain
        /// state, idempotency, or event-count changes. Validation and mutation happen in
        /// one call; the host must still serialize every access to this Match instance.
        /// Successful transfers emit the same gameplay events as TryTransfer.
        /// </summary>
        public TransferResult TryTransferWithoutRejectionEvents(
            Guid sourceId,
            Guid targetId,
            double distanceMeters,
            string requestId)
        {
            return _transferPolicy.Execute(sourceId, targetId, distanceMeters, requestId, recordRejectionEvent: false);
        }


        // -----------------------------------------------------------------
        // Vote (RULE-03)
        // -----------------------------------------------------------------

        public bool CastVote(Guid playerId, VoteChoice choice)
        {
            return _voting.Cast(playerId, choice);
        }


        // -----------------------------------------------------------------
        // Spirit (RULE-04)
        // -----------------------------------------------------------------

        public bool CollectEcho(Guid playerId, string echoId)
        {
            if (!IsGameplayActive || IsSimulationCatchUpPending || string.IsNullOrWhiteSpace(echoId))
                return false;
            if (!Players.TryGetValue(playerId, out Player? player))
                return false;
            if (player.State != PlayerState.Spirit)
                return false;
            if (player.HasCollectedEcho(echoId))
                return false;

            MarkChanged();
            player.RememberCollectedEcho(echoId);
            player.EchoFragments += 1;
            player.WitnessScore += 1; // 1:1 for MVP; balance may change after playtest
            Emit(DomainEventKind.EchoCollected, playerId, null, echoId);
            return true;
        }

        public bool TrySendHint(Guid spiritId, string hintText)
        {
            if (!IsGameplayActive || IsSimulationCatchUpPending || string.IsNullOrWhiteSpace(hintText))
                return false;
            if (!Players.TryGetValue(spiritId, out Player? spirit))
                return false;
            if (spirit.State != PlayerState.Spirit)
                return false;

            double now = Clock.NowSeconds;
            if (now - spirit.LastHintAtSeconds < _config.HintCooldownSeconds - 1e-9)
                return false;

            MarkChanged();
            spirit.LastHintAtSeconds = now;
            Emit(DomainEventKind.HintSent, spiritId, null, hintText);
            return true;
        }

        // -----------------------------------------------------------------
        // End conditions (RULE-05)
        // -----------------------------------------------------------------

        private void EvaluateEndConditions(double now)
        {
            _endConditions.Evaluate(now);
        }

        // -----------------------------------------------------------------
        // Helpers
        // -----------------------------------------------------------------

        public int AliveCount()
        {
            int count = 0;
            foreach (Player player in Players.Values)
            {
                if (player.State == PlayerState.Alive)
                    count++;
            }
            return count;
        }

        internal void Emit(DomainEventKind kind, Guid? playerId, Guid? targetId, string? detail)
        {
            MarkChanged();
            _events.Add(new DomainEvent(kind, _eventTimeOverride ?? Clock.NowSeconds, playerId, targetId, detail));
        }
    }
}
