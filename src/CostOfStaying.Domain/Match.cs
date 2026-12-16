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
        public MatchConfig Config => _config.CreateValidatedSnapshot();
        public IMatchClock Clock { get; }
        public MatchState State { get; private set; } = MatchState.Created;
        public MatchOutcome Outcome { get; private set; } = MatchOutcome.None;
        public Guid? WinnerId { get; private set; }

        private readonly Dictionary<Guid, Player> _players = new Dictionary<Guid, Player>();
        private readonly List<DomainEvent> _events = new List<DomainEvent>();
        private readonly Dictionary<Guid, VoteChoice> _votes = new Dictionary<Guid, VoteChoice>();
        private readonly ReadOnlyDictionary<Guid, Player> _playersView;
        private readonly ReadOnlyCollection<DomainEvent> _eventsView;
        private readonly ReadOnlyDictionary<Guid, VoteChoice> _votesView;

        /// <summary>Players by id. Includes Alive and Spirit participants. Read-only view of the aggregate roster.</summary>
        public IReadOnlyDictionary<Guid, Player> Players => _playersView;

        /// <summary>Ordered domain events emitted since match creation. Callers cannot append or reorder the log.</summary>
        public IReadOnlyList<DomainEvent> Events => _eventsView;

        /// <summary>Idempotency store for transfer request ids (SUFFERING_TRANSFER_SYSTEM).</summary>
        private readonly HashSet<string> _processedTransferRequestKeys = new HashSet<string>();
        private readonly Queue<string> _processedTransferRequestOrder = new Queue<string>();

        /// <summary>Match-local bounded snapshot of retained transfer idempotency keys.</summary>
        public IReadOnlyCollection<string> ProcessedRequestIds => Array.AsReadOnly(_processedTransferRequestKeys.ToArray());

        // --- Vote state (RULE-03) ---
        public double? VoteOpenedAtSeconds { get; private set; }
        public double? VoteDeadlineSeconds { get; private set; }

        /// <summary>Electorate captured when the vote opened. Votes change only through <see cref="CastVote"/>.</summary>
        public IReadOnlyDictionary<Guid, VoteChoice> Votes => _votesView;
        public bool VoteHasBeenOpened { get; private set; }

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
        private bool IsGameplayActive => State == MatchState.Running || State == MatchState.VoteOpen;
        // Do not accept player actions while Tick has deferred chronological simulation work.
        private bool IsSimulationCatchUpPending => _simulationCatchUpPending;

        public Match(Guid id, MatchConfig config, IMatchClock clock)
        {
            if (id == Guid.Empty)
                throw new ArgumentException("Match id must not be empty.", nameof(id));

            Id = id;
            _config = (config ?? throw new ArgumentNullException(nameof(config))).CreateValidatedSnapshot();
            Clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _playersView = new ReadOnlyDictionary<Guid, Player>(_players);
            _eventsView = new ReadOnlyCollection<DomainEvent>(_events);
            _votesView = new ReadOnlyDictionary<Guid, VoteChoice>(_votes);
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
            return _players.Remove(playerId);
        }

        public void Start()
        {
            if (State != MatchState.Waiting && State != MatchState.Created)
                throw new InvalidOperationException($"Cannot start from {State}.");
            if (Players.Count == 0)
                throw new InvalidOperationException("Cannot start with no players.");

            State = MatchState.Running;
            double startTime = Clock.NowSeconds;
            StartedAtSeconds = startTime;
            _simulationCursorSeconds = startTime;
            foreach (Player player in Players.Values)
                player.State = PlayerState.Alive;

            // Establish the full roster before deriving one shared interval.
            double initialInterval = CurrentCollapseIntervalSeconds();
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
                _simulationCatchUpPending = true;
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
                    _simulationCursorSeconds = cursor;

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
                            AdvanceVitalityAndDebuffs(player, segment);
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
                    _simulationCursorSeconds = endTime;
                }

                _simulationCatchUpPending =
                    State != MatchState.Completed && State != MatchState.Ending &&
                    cursor < endTime - epsilon;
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
                    ApplyCollapse(player, now);
            }

            if (newlyDead.Count > 0)
                RescheduleCollapses(now);

            if (State == MatchState.VoteOpen && VoteDeadlineSeconds.HasValue && now >= VoteDeadlineSeconds.Value - 1e-9)
            {
                CloseVote(now);
                if (State == MatchState.Completed || State == MatchState.Ending)
                    return;
            }

            if (State == MatchState.Running && !VoteHasBeenOpened && _spiritTransitionCount > 0 && AliveCount() == 3)
                OpenVote(now);

            EvaluateEndConditions(now);
        }

        // -----------------------------------------------------------------
        // Collapse (RULE-01 + COLLAPSE_SYSTEM reschedule policy)
        // -----------------------------------------------------------------

        private void ApplyCollapse(Player player, double now)
        {
            player.BaseDecayPerSecond += _config.CollapseDecayIncreasePerSecond;

            if (player.HasDebuffCapacity(_config))
            {
                var debuff = new Debuff(
                    id: CreateNextDebuffId(),
                    decayBonusPerSecond: _config.DebuffDecayBonusPerSecond,
                    durationSeconds: _config.DebuffDurationSeconds,
                    transferable: true);
                player.AddDebuff(debuff);
            }

            double interval = CurrentCollapseIntervalSeconds();
            player.NextCollapseAtSeconds = now + interval;
            player.LastCollapseIntervalSeconds = interval;

            Emit(DomainEventKind.CollapseApplied, player.Id, null, $"interval={interval:F1}s decay={player.BaseDecayPerSecond:F3}");
        }

        private string CreateNextDebuffId()
        {
            checked { _nextDebuffSequence++; }
            return $"collapse-{Id:N}-{_nextDebuffSequence:D12}";
        }

        private double CurrentCollapseIntervalSeconds()
        {
            return AliveCount() == 3
                ? _config.CollapseIntervalThreeAliveSeconds
                : _config.CollapseIntervalSeconds;
        }

        private void RescheduleCollapses(double now)
        {
            double newInterval = CurrentCollapseIntervalSeconds();
            foreach (Player player in Players.Values.Where(p => p.State == PlayerState.Alive))
            {
                double oldInterval = player.LastCollapseIntervalSeconds;
                if (oldInterval <= 0)
                {
                    player.NextCollapseAtSeconds = now + newInterval;
                    player.LastCollapseIntervalSeconds = newInterval;
                    continue;
                }

                double remaining = player.NextCollapseAtSeconds - now;
                double ratio = Math.Max(0.0, Math.Min(1.0, remaining / oldInterval));
                player.NextCollapseAtSeconds = now + ratio * newInterval;
                player.LastCollapseIntervalSeconds = newInterval;
            }
        }

        // -----------------------------------------------------------------
        // Death -> Spirit
        // -----------------------------------------------------------------

        private void TransitionToSpirit(Player player, double now)
        {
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
            return EvaluateTransfer(
                sourceId,
                targetId,
                distanceMeters,
                requestId,
                Clock.NowSeconds,
                out _,
                out _,
                out _,
                out _,
                out _);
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
            return ExecuteTransfer(sourceId, targetId, distanceMeters, requestId, recordRejectionEvent: true);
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
            return ExecuteTransfer(sourceId, targetId, distanceMeters, requestId, recordRejectionEvent: false);
        }

        private TransferResult ExecuteTransfer(
            Guid sourceId,
            Guid targetId,
            double distanceMeters,
            string requestId,
            bool recordRejectionEvent)
        {
            double now = Clock.NowSeconds;
            TransferResult validation = EvaluateTransfer(
                sourceId,
                targetId,
                distanceMeters,
                requestId,
                now,
                out Player? source,
                out Player? target,
                out Debuff? candidate,
                out string requestKey,
                out string? rejectionDetail);

            if (validation != TransferResult.Success)
            {
                if (recordRejectionEvent && rejectionDetail != null)
                    Emit(DomainEventKind.TransferRejected, sourceId, targetId, rejectionDetail);
                return validation;
            }

            if (source == null || target == null || candidate == null)
                throw new InvalidOperationException("Successful transfer validation did not resolve its source, target, and debuff.");

            // ---- Atomic move ----
            source.RemoveDebuff(candidate);
            // Preserve remaining duration and bonus.
            var moved = new Debuff(candidate.Id, candidate.DecayBonusPerSecond, candidate.RemainingSeconds, candidate.Transferable);
            target.AddDebuff(moved);

            source.BetrayalPoints += 1;
            source.LastTransferAtSeconds = now;

            _processedTransferRequestKeys.Add(requestKey);
            _processedTransferRequestOrder.Enqueue(requestKey);
            while (_processedTransferRequestOrder.Count > _config.MaxProcessedTransferRequestIds)
            {
                string expiredKey = _processedTransferRequestOrder.Dequeue();
                _processedTransferRequestKeys.Remove(expiredKey);
            }

            Emit(DomainEventKind.DebuffTransferred, sourceId, targetId, $"debuff={candidate.Id}");
            Emit(DomainEventKind.BetrayalIncreased, sourceId, null, $"betrayal={source.BetrayalPoints}");

            return TransferResult.Success;
        }

        private TransferResult EvaluateTransfer(
            Guid sourceId,
            Guid targetId,
            double distanceMeters,
            string requestId,
            double now,
            out Player? source,
            out Player? target,
            out Debuff? candidate,
            out string requestKey,
            out string? rejectionDetail)
        {
            source = null;
            target = null;
            candidate = null;
            requestKey = string.Empty;
            rejectionDetail = null;

            if (!IsGameplayActive)
                return TransferResult.RejectedMatchNotActive;
            if (IsSimulationCatchUpPending)
                return TransferResult.RejectedSimulationCatchUpPending;
            if (double.IsNaN(distanceMeters) || double.IsInfinity(distanceMeters) || distanceMeters < 0)
                return TransferResult.RejectedInvalidDistance;
            if (string.IsNullOrWhiteSpace(requestId) || requestId.Length > 128)
                return TransferResult.RejectedInvalidRequestId;

            requestKey = $"{sourceId:N}:{requestId}";

            if (_processedTransferRequestKeys.Contains(requestKey))
            {
                rejectionDetail = $"duplicate requestId={requestId}";
                return TransferResult.RejectedDuplicateRequest;
            }

            if (sourceId == targetId)
            {
                rejectionDetail = "self-target";
                return TransferResult.RejectedSelfTarget;
            }

            if (!Players.TryGetValue(sourceId, out source) ||
                !Players.TryGetValue(targetId, out target))
            {
                rejectionDetail = "unknown player";
                return TransferResult.RejectedNotAlive;
            }

            if (source.State != PlayerState.Alive || target.State != PlayerState.Alive)
            {
                rejectionDetail = "not alive";
                return TransferResult.RejectedNotAlive;
            }

            candidate = source.FindLastTransferableDebuff();
            if (candidate == null)
            {
                rejectionDetail = "no transferable debuff";
                return TransferResult.RejectedNoDebuff;
            }

            if (distanceMeters > _config.TransferRangeMeters + 1e-9)
            {
                rejectionDetail = $"out of range {distanceMeters:F2}m > {_config.TransferRangeMeters:F2}m";
                return TransferResult.RejectedOutOfRange;
            }

            if (now - source.LastTransferAtSeconds < _config.TransferCooldownSeconds - 1e-9)
            {
                rejectionDetail = "cooldown";
                return TransferResult.RejectedCooldown;
            }

            if (!target.HasDebuffCapacity(_config))
            {
                rejectionDetail = "target full";
                return TransferResult.RejectedTargetFull;
            }

            return TransferResult.Success;
        }

        // -----------------------------------------------------------------
        // Vote (RULE-03)
        // -----------------------------------------------------------------

        private void OpenVote(double now)
        {
            VoteHasBeenOpened = true;
            State = MatchState.VoteOpen;
            VoteOpenedAtSeconds = now;
            VoteDeadlineSeconds = now + _config.VoteDurationSeconds;
            _votes.Clear();
            // Voters are the currently alive players; store Abstain as default
            foreach (Player player in Players.Values.Where(p => p.State == PlayerState.Alive))
            {
                _votes[player.Id] = VoteChoice.Abstain;
            }
            Emit(DomainEventKind.VoteOpened, null, null, $"deadline={VoteDeadlineSeconds.Value:F1}s voters={Votes.Count}");
        }

        public bool CastVote(Guid playerId, VoteChoice choice)
        {
            if (State != MatchState.VoteOpen || IsSimulationCatchUpPending)
                return false;
            if (!Enum.IsDefined(typeof(VoteChoice), choice))
                return false;
            if (!Votes.ContainsKey(playerId))
                return false;
            // The electorate snapshot does not replace current roster/state validation.
            // Reject a voter who is no longer Alive. The public roster cannot be edited;
            // this remains as a fail-closed guard if friend code detaches a player.
            if (!Players.TryGetValue(playerId, out Player? player) || player.State != PlayerState.Alive)
                return false;

            double now = Clock.NowSeconds;
            if (VoteDeadlineSeconds.HasValue && now >= VoteDeadlineSeconds.Value)
            {
                CloseVote(now);
                return false;
            }

            _votes[playerId] = choice;
            Emit(DomainEventKind.VoteCast, playerId, null, choice.ToString());
            if (Votes.Count > 0 && Votes.Values.All(v => v == VoteChoice.Yes))
                CloseVote(now);
            return true;
        }

        private void CloseVote(double now)
        {
            // The electorate is the snapshot captured by OpenVote.
            // Abstain and timeout prevent unanimity; Domain has no disconnect event integration.
            bool unanimous = Votes.Count > 0 && Votes.Values.All(v => v == VoteChoice.Yes);

            Emit(DomainEventKind.VoteClosed, null, null, unanimous ? "unanimous Yes" : "not unanimous");

            // Only unanimous Yes across the original voter snapshot succeeds.
            // No transport disconnect/reconnect policy is implemented here.
            if (unanimous)
            {
                // Collective Surrender ends match immediately
                Outcome = MatchOutcome.CollectiveSurrender;
                WinnerId = null;
                State = MatchState.Ending;
                Emit(DomainEventKind.MatchEnded, null, null, "CollectiveSurrender");
                State = MatchState.Completed;
                return;
            }

            // Not unanimous: return to Running, keep collapse interval for 3 alive
            State = MatchState.Running;
            VoteOpenedAtSeconds = null;
            VoteDeadlineSeconds = null;
            _votes.Clear();

            // Reschedule collapses to the 3-alive interval (15s initial value)
            RescheduleCollapses(now);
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

            spirit.LastHintAtSeconds = now;
            Emit(DomainEventKind.HintSent, spiritId, null, hintText);
            return true;
        }

        // -----------------------------------------------------------------
        // End conditions (RULE-05)
        // -----------------------------------------------------------------

        private void EvaluateEndConditions(double now)
        {
            if (State == MatchState.Completed || State == MatchState.Ending)
                return;

            int alive = AliveCount();
            bool hasDeath = Players.Values.Any(p => p.State == PlayerState.Spirit || p.State == PlayerState.Dead);

            // Mutual Collapse: no alive left — only if someone actually died
            if (alive == 0 && hasDeath)
            {
                Outcome = MatchOutcome.MutualCollapse;
                WinnerId = null;
                State = MatchState.Ending;
                Emit(DomainEventKind.MatchEnded, null, null, "MutualCollapse");
                State = MatchState.Completed;
                return;
            }

            // Last Survivor takes precedence when only one player remains alive.
            if (alive == 1 && hasDeath)
            {
                Player winner = Players.Values.First(p => p.State == PlayerState.Alive);
                Outcome = MatchOutcome.LastSurvivor;
                WinnerId = winner.Id;
                State = MatchState.Ending;
                Emit(DomainEventKind.MatchEnded, winner.Id, null, "LastSurvivor");
                State = MatchState.Completed;
                return;
            }

            // Rank any living roster at the time limit. A sole player after a
            // death has already been resolved as LastSurvivor above.
            if (alive > 0 && StartedAtSeconds.HasValue && now - StartedAtSeconds.Value >= _config.MatchTimeLimitSeconds - 1e-9)
            {
                var alivePlayers = Players.Values.Where(p => p.State == PlayerState.Alive).ToList();
                double maxVitality = alivePlayers.Max(p => p.Vitality);
                var top = alivePlayers.Where(p => Math.Abs(p.Vitality - maxVitality) < 1e-9).ToList();

                if (top.Count > 1)
                {
                    Outcome = MatchOutcome.Draw;
                    WinnerId = null;
                    Emit(DomainEventKind.MatchEnded, null, null, $"Draw at {maxVitality:F2}");
                }
                else
                {
                    Outcome = MatchOutcome.TimeLimit;
                    WinnerId = top[0].Id;
                    Emit(DomainEventKind.MatchEnded, top[0].Id, null, $"TimeLimit winner vitality={maxVitality:F2}");
                }

                State = MatchState.Ending;
                State = MatchState.Completed;
                return;
            }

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

        private static void AdvanceVitalityAndDebuffs(Player player, double deltaSeconds)
        {
            double remainingSeconds = deltaSeconds;

            while (remainingSeconds > 0)
            {
                // Remove effects that are already expired before calculating this segment.
                for (int i = player.Debuffs.Count - 1; i >= 0; i--)
                {
                    if (player.Debuffs[i].RemainingSeconds <= 0)
                        player.RemoveDebuffAt(i);
                }

                // The next segment ends at the earliest debuff expiry, or at the end of the tick.
                double segmentSeconds = remainingSeconds;
                foreach (Debuff debuff in player.Debuffs)
                    segmentSeconds = Math.Min(segmentSeconds, debuff.RemainingSeconds);

                // Debuff construction validates positive finite durations. This guard
                // prevents a malformed in-memory value from causing a non-progressing loop.
                if (segmentSeconds <= 0 || double.IsNaN(segmentSeconds) || double.IsInfinity(segmentSeconds))
                    break;

                double decay = player.TotalDecayPerSecond;
                player.Vitality = Math.Max(0.0, player.Vitality - decay * segmentSeconds);

                foreach (Debuff debuff in player.Debuffs)
                    debuff.RemainingSeconds -= segmentSeconds;

                remainingSeconds = Math.Max(0.0, remainingSeconds - segmentSeconds);
            }

            // Normalize boundary values and remove all effects expired at the tick endpoint.
            for (int i = player.Debuffs.Count - 1; i >= 0; i--)
            {
                if (player.Debuffs[i].RemainingSeconds <= 0)
                    player.RemoveDebuffAt(i);
            }
        }

        private void Emit(DomainEventKind kind, Guid? playerId, Guid? targetId, string? detail)
        {
            _events.Add(new DomainEvent(kind, _eventTimeOverride ?? Clock.NowSeconds, playerId, targetId, detail));
        }
    }
}
