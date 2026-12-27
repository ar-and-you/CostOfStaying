namespace CostOfStaying.Domain
{
    using System.Linq;

    /// <summary>
    /// Internal end-condition evaluation extracted from Match (ADR-108).
    /// Evaluates RULE-05 outcomes (MutualCollapse, LastSurvivor, Draw, TimeLimit)
    /// at the supplied simulation boundary and completes the match through Match.
    /// </summary>
    internal sealed class EndConditionEvaluator
    {
        private readonly Match _match;

        internal EndConditionEvaluator(Match match)
        {
            _match = match;
        }

        internal void Evaluate(double now)
        {
            if (_match.State == MatchState.Completed || _match.State == MatchState.Ending)
                return;

            int alive = _match.AliveCount();
            bool hasDeath = _match.Players.Values.Any(p => p.State == PlayerState.Spirit || p.State == PlayerState.Dead);

            // Mutual Collapse: no alive left — only if someone actually died
            if (alive == 0 && hasDeath)
            {
                _match.MarkChanged();
                _match.Outcome = MatchOutcome.MutualCollapse;
                _match.WinnerId = null;
                _match.State = MatchState.Ending;
                _match.Emit(DomainEventKind.MatchEnded, null, null, "MutualCollapse");
                _match.State = MatchState.Completed;
                return;
            }

            // Last Survivor takes precedence when only one player remains alive.
            if (alive == 1 && hasDeath)
            {
                _match.MarkChanged();
                Player winner = _match.Players.Values.First(p => p.State == PlayerState.Alive);
                _match.Outcome = MatchOutcome.LastSurvivor;
                _match.WinnerId = winner.Id;
                _match.State = MatchState.Ending;
                _match.Emit(DomainEventKind.MatchEnded, winner.Id, null, "LastSurvivor");
                _match.State = MatchState.Completed;
                return;
            }

            // Rank any living roster at the time limit. A sole player after a
            // death has already been resolved as LastSurvivor above.
            if (alive > 0 && _match.StartedAtSeconds.HasValue && now - _match.StartedAtSeconds.Value >= _match.ConfigSnapshot.MatchTimeLimitSeconds - 1e-9)
            {
                var alivePlayers = _match.Players.Values.Where(p => p.State == PlayerState.Alive).ToList();
                double maxVitality = alivePlayers.Max(p => p.Vitality);
                var top = alivePlayers.Where(p => System.Math.Abs(p.Vitality - maxVitality) < 1e-9).ToList();

                _match.MarkChanged();
                if (top.Count > 1)
                {
                    _match.Outcome = MatchOutcome.Draw;
                    _match.WinnerId = null;
                    _match.Emit(DomainEventKind.MatchEnded, null, null, $"Draw at {maxVitality:F2}");
                }
                else
                {
                    _match.Outcome = MatchOutcome.TimeLimit;
                    _match.WinnerId = top[0].Id;
                    _match.Emit(DomainEventKind.MatchEnded, top[0].Id, null, $"TimeLimit winner vitality={maxVitality:F2}");
                }

                _match.State = MatchState.Ending;
                _match.State = MatchState.Completed;
                return;
            }
        }
    }
}
