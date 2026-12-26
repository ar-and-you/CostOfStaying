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
        /// <summary>Immutable input bundle for a single transfer validation pass.</summary>
        private readonly struct TransferValidationRequest : IEquatable<TransferValidationRequest>
        {
            internal TransferValidationRequest(
                Guid sourceId,
                Guid targetId,
                double distanceMeters,
                string requestId,
                double now)
            {
                SourceId = sourceId;
                TargetId = targetId;
                DistanceMeters = distanceMeters;
                RequestId = requestId;
                Now = now;
            }

            internal Guid SourceId { get; }
            internal Guid TargetId { get; }
            internal double DistanceMeters { get; }
            internal string RequestId { get; }
            internal double Now { get; }

            public bool Equals(TransferValidationRequest other)
            {
                return SourceId == other.SourceId
                    && TargetId == other.TargetId
                    && DistanceMeters.Equals(other.DistanceMeters)
                    && Now.Equals(other.Now)
                    && string.Equals(RequestId, other.RequestId, StringComparison.Ordinal);
            }

            public override bool Equals(object? obj)
            {
                return obj is TransferValidationRequest other && Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(SourceId, TargetId, DistanceMeters, Now, RequestId);
            }
        }

        /// <summary>Immutable output bundle for a single transfer validation pass.</summary>
        private struct TransferEvaluation : IEquatable<TransferEvaluation>
        {
            internal Match.TransferResult Result { get; set; }
            internal Player? Source { get; set; }
            internal Player? Target { get; set; }
            internal Debuff? Candidate { get; set; }
            internal string RequestKey { get; set; }
            internal string? RejectionDetail { get; set; }

            public bool Equals(TransferEvaluation other)
            {
                return Result == other.Result
                    && ReferenceEquals(Source, other.Source)
                    && ReferenceEquals(Target, other.Target)
                    && ReferenceEquals(Candidate, other.Candidate)
                    && RequestKey == other.RequestKey
                    && string.Equals(RejectionDetail, other.RejectionDetail, StringComparison.Ordinal);
            }

            public override bool Equals(object? obj)
            {
                return obj is TransferEvaluation other && Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(Result, Source, Target, Candidate, RequestKey, RejectionDetail);
            }
        }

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
            var request = new TransferValidationRequest(
                sourceId,
                targetId,
                distanceMeters,
                requestId,
                _match.Clock.NowSeconds);
            return Evaluate(request).Result;
        }

        internal Match.TransferResult Execute(
            Guid sourceId,
            Guid targetId,
            double distanceMeters,
            string requestId,
            bool recordRejectionEvent)
        {
            double now = _match.Clock.NowSeconds;
            var request = new TransferValidationRequest(sourceId, targetId, distanceMeters, requestId, now);
            TransferEvaluation evaluation = Evaluate(request);

            if (evaluation.Result != Match.TransferResult.Success)
            {
                if (recordRejectionEvent && evaluation.RejectionDetail != null)
                    _match.Emit(DomainEventKind.TransferRejected, sourceId, targetId, evaluation.RejectionDetail);
                return evaluation.Result;
            }

            if (evaluation.Source == null || evaluation.Target == null || evaluation.Candidate == null)
                throw new InvalidOperationException("Successful transfer validation did not resolve its source, target, and debuff.");

            Player source = evaluation.Source!;
            Player target = evaluation.Target!;
            Debuff candidate = evaluation.Candidate!;

            // ---- Atomic move ----
            _match.MarkChanged();
            source.RemoveDebuff(candidate);
            // Preserve remaining duration and bonus.
            var moved = new Debuff(candidate.Id, candidate.DecayBonusPerSecond, candidate.RemainingSeconds, candidate.Transferable);
            target.AddDebuff(moved);

            source.BetrayalPoints += 1;
            source.LastTransferAtSeconds = now;

            _processedRequestKeys.Add(evaluation.RequestKey);
            _processedRequestOrder.Enqueue(evaluation.RequestKey);
            while (_processedRequestOrder.Count > _match.ConfigSnapshot.MaxProcessedTransferRequestIds)
            {
                string expiredKey = _processedRequestOrder.Dequeue();
                _processedRequestKeys.Remove(expiredKey);
            }

            _match.Emit(DomainEventKind.DebuffTransferred, sourceId, targetId, $"debuff={candidate.Id}");
            _match.Emit(DomainEventKind.BetrayalIncreased, sourceId, null, $"betrayal={source.BetrayalPoints}");

            return Match.TransferResult.Success;
        }

        private TransferEvaluation Evaluate(in TransferValidationRequest request)
        {
            if (!_match.IsGameplayActive)
            {
                return new TransferEvaluation { Result = Match.TransferResult.RejectedMatchNotActive };
            }
            if (_match.IsSimulationCatchUpPending)
            {
                return new TransferEvaluation { Result = Match.TransferResult.RejectedSimulationCatchUpPending };
            }
            if (double.IsNaN(request.DistanceMeters) || double.IsInfinity(request.DistanceMeters) || request.DistanceMeters < 0)
            {
                return new TransferEvaluation { Result = Match.TransferResult.RejectedInvalidDistance };
            }
            if (string.IsNullOrWhiteSpace(request.RequestId) || request.RequestId.Length > 128)
            {
                return new TransferEvaluation { Result = Match.TransferResult.RejectedInvalidRequestId };
            }

            string requestKey = $"{request.SourceId:N}:{request.RequestId}";

            if (_processedRequestKeys.Contains(requestKey))
            {
                return new TransferEvaluation
                {
                    Result = Match.TransferResult.RejectedDuplicateRequest,
                    RequestKey = requestKey,
                    RejectionDetail = $"duplicate requestId={request.RequestId}"
                };
            }

            if (request.SourceId == request.TargetId)
            {
                return new TransferEvaluation
                {
                    Result = Match.TransferResult.RejectedSelfTarget,
                    RequestKey = requestKey,
                    RejectionDetail = "self-target"
                };
            }

            if (!_match.Players.TryGetValue(request.SourceId, out Player? source) ||
                !_match.Players.TryGetValue(request.TargetId, out Player? target))
            {
                return new TransferEvaluation
                {
                    Result = Match.TransferResult.RejectedNotAlive,
                    RequestKey = requestKey,
                    RejectionDetail = "unknown player"
                };
            }

            if (source.State != PlayerState.Alive || target.State != PlayerState.Alive)
            {
                return new TransferEvaluation
                {
                    Result = Match.TransferResult.RejectedNotAlive,
                    RequestKey = requestKey,
                    RejectionDetail = "not alive"
                };
            }

            Debuff? candidate = source.FindLastTransferableDebuff();
            if (candidate == null)
            {
                return new TransferEvaluation
                {
                    Result = Match.TransferResult.RejectedNoDebuff,
                    RequestKey = requestKey,
                    RejectionDetail = "no transferable debuff"
                };
            }

            if (request.DistanceMeters > _match.ConfigSnapshot.TransferRangeMeters + 1e-9)
            {
                return new TransferEvaluation
                {
                    Result = Match.TransferResult.RejectedOutOfRange,
                    RequestKey = requestKey,
                    RejectionDetail = $"out of range {request.DistanceMeters:F2}m > {_match.ConfigSnapshot.TransferRangeMeters:F2}m"
                };
            }

            if (request.Now - source.LastTransferAtSeconds < _match.ConfigSnapshot.TransferCooldownSeconds - 1e-9)
            {
                return new TransferEvaluation
                {
                    Result = Match.TransferResult.RejectedCooldown,
                    RequestKey = requestKey,
                    RejectionDetail = "cooldown"
                };
            }

            if (!target.HasDebuffCapacity(_match.ConfigSnapshot))
            {
                return new TransferEvaluation
                {
                    Result = Match.TransferResult.RejectedTargetFull,
                    RequestKey = requestKey,
                    RejectionDetail = "target full"
                };
            }

            return new TransferEvaluation
            {
                Result = Match.TransferResult.Success,
                Source = source,
                Target = target,
                Candidate = candidate,
                RequestKey = requestKey
            };
        }
    }
}
