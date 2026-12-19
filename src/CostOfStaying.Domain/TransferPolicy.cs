namespace CostOfStaying.Domain
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// Internal suffering-transfer policy (RULE-02) extracted from Match (ADR-108):
    /// validation, rejection details, idempotency retention, and the atomic move.
    /// Match owns the policy and routes all transfer mutations through it.
    /// </summary>
    internal sealed class TransferPolicy
    {
        private readonly Match _match;
        private readonly HashSet<string> _processedRequestKeys = new HashSet<string>();
        private readonly Queue<string> _processedRequestOrder = new Queue<string>();

        internal TransferPolicy(Match match)
        {
            _match = match;
        }

        internal IReadOnlyCollection<string> ProcessedRequestIds => Array.AsReadOnly(_processedRequestKeys.ToArray());

        /// <summary>
        /// Performs side-effect-free validation for a suffering transfer. This method
        /// never changes player state, idempotency retention, or Domain events.
        /// Its result is advisory: a caller that later mutates must revalidate under the
        /// same single-writer boundary to avoid a time/state-of-check race.
        /// </summary>
        internal Match.TransferResult Validate(Guid sourceId, Guid targetId, double distanceMeters, string requestId)
        {
            return Evaluate(
                sourceId,
                targetId,
                distanceMeters,
                requestId,
                _match.Clock.NowSeconds,
                out _,
                out _,
                out _,
                out _,
                out _);
        }

        internal Match.TransferResult Execute(
            Guid sourceId,
            Guid targetId,
            double distanceMeters,
            string requestId,
            bool recordRejectionEvent)
        {
            double now = _match.Clock.NowSeconds;
            Match.TransferResult validation = Evaluate(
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

            if (validation != Match.TransferResult.Success)
            {
                if (recordRejectionEvent && rejectionDetail != null)
                    _match.Emit(DomainEventKind.TransferRejected, sourceId, targetId, rejectionDetail);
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

            _processedRequestKeys.Add(requestKey);
            _processedRequestOrder.Enqueue(requestKey);
            while (_processedRequestOrder.Count > _match.ConfigSnapshot.MaxProcessedTransferRequestIds)
            {
                string expiredKey = _processedRequestOrder.Dequeue();
                _processedRequestKeys.Remove(expiredKey);
            }

            _match.Emit(DomainEventKind.DebuffTransferred, sourceId, targetId, $"debuff={candidate.Id}");
            _match.Emit(DomainEventKind.BetrayalIncreased, sourceId, null, $"betrayal={source.BetrayalPoints}");

            return Match.TransferResult.Success;
        }

        private Match.TransferResult Evaluate(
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

            if (!_match.IsGameplayActive)
                return Match.TransferResult.RejectedMatchNotActive;
            if (_match.IsSimulationCatchUpPending)
                return Match.TransferResult.RejectedSimulationCatchUpPending;
            if (double.IsNaN(distanceMeters) || double.IsInfinity(distanceMeters) || distanceMeters < 0)
                return Match.TransferResult.RejectedInvalidDistance;
            if (string.IsNullOrWhiteSpace(requestId) || requestId.Length > 128)
                return Match.TransferResult.RejectedInvalidRequestId;

            requestKey = $"{sourceId:N}:{requestId}";

            if (_processedRequestKeys.Contains(requestKey))
            {
                rejectionDetail = $"duplicate requestId={requestId}";
                return Match.TransferResult.RejectedDuplicateRequest;
            }

            if (sourceId == targetId)
            {
                rejectionDetail = "self-target";
                return Match.TransferResult.RejectedSelfTarget;
            }

            if (!_match.Players.TryGetValue(sourceId, out source) ||
                !_match.Players.TryGetValue(targetId, out target))
            {
                rejectionDetail = "unknown player";
                return Match.TransferResult.RejectedNotAlive;
            }

            if (source.State != PlayerState.Alive || target.State != PlayerState.Alive)
            {
                rejectionDetail = "not alive";
                return Match.TransferResult.RejectedNotAlive;
            }

            candidate = source.FindLastTransferableDebuff();
            if (candidate == null)
            {
                rejectionDetail = "no transferable debuff";
                return Match.TransferResult.RejectedNoDebuff;
            }

            if (distanceMeters > _match.ConfigSnapshot.TransferRangeMeters + 1e-9)
            {
                rejectionDetail = $"out of range {distanceMeters:F2}m > {_match.ConfigSnapshot.TransferRangeMeters:F2}m";
                return Match.TransferResult.RejectedOutOfRange;
            }

            if (now - source.LastTransferAtSeconds < _match.ConfigSnapshot.TransferCooldownSeconds - 1e-9)
            {
                rejectionDetail = "cooldown";
                return Match.TransferResult.RejectedCooldown;
            }

            if (!target.HasDebuffCapacity(_match.ConfigSnapshot))
            {
                rejectionDetail = "target full";
                return Match.TransferResult.RejectedTargetFull;
            }

            return Match.TransferResult.Success;
        }
    }
}
