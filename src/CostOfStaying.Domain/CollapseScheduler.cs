namespace CostOfStaying.Domain
{
    using System;
    using System.Linq;

    /// <summary>
    /// Internal collapse scheduling extracted from Match (ADR-108): interval
    /// selection, overdue application per ADR-106, and post-death rescheduling.
    /// Match owns the scheduler and routes all collapse mutations through it.
    /// </summary>
    internal sealed class CollapseScheduler
    {
        private readonly Match _match;

        internal CollapseScheduler(Match match)
        {
            _match = match;
        }

        internal double CurrentCollapseIntervalSeconds()
        {
            return _match.AliveCount() == 3
                ? _match.ConfigSnapshot.CollapseIntervalThreeAliveSeconds
                : _match.ConfigSnapshot.CollapseIntervalSeconds;
        }

        internal void ApplyCollapse(Player player, double now)
        {
            _match.MarkChanged();
            player.BaseDecayPerSecond += _match.ConfigSnapshot.CollapseDecayIncreasePerSecond;

            if (player.HasDebuffCapacity(_match.ConfigSnapshot))
            {
                var debuff = new Debuff(
                    id: _match.CreateNextDebuffId(),
                    decayBonusPerSecond: _match.ConfigSnapshot.DebuffDecayBonusPerSecond,
                    durationSeconds: _match.ConfigSnapshot.DebuffDurationSeconds,
                    transferable: true);
                player.AddDebuff(debuff);
            }

            double interval = CurrentCollapseIntervalSeconds();
            player.NextCollapseAtSeconds = now + interval;
            player.LastCollapseIntervalSeconds = interval;

            _match.Emit(DomainEventKind.CollapseApplied, player.Id, null, $"interval={interval:F1}s decay={player.BaseDecayPerSecond:F3}");
        }

        internal void RescheduleCollapses(double now)
        {
            double newInterval = CurrentCollapseIntervalSeconds();
            bool markerAdvanced = false;

            foreach (Player player in _match.Players.Values.Where(p => p.State == PlayerState.Alive))
            {
                double oldInterval = player.LastCollapseIntervalSeconds;
                double nextCollapseAtSeconds;

                if (oldInterval <= 0)
                {
                    nextCollapseAtSeconds = now + newInterval;
                }
                else
                {
                    double remaining = player.NextCollapseAtSeconds - now;
                    double ratio = Math.Max(0.0, Math.Min(1.0, remaining / oldInterval));
                    nextCollapseAtSeconds = now + ratio * newInterval;
                }

                if (player.NextCollapseAtSeconds == nextCollapseAtSeconds &&
                    player.LastCollapseIntervalSeconds == newInterval)
                {
                    continue;
                }

                if (!markerAdvanced)
                {
                    _match.MarkChanged();
                    markerAdvanced = true;
                }

                player.NextCollapseAtSeconds = nextCollapseAtSeconds;
                player.LastCollapseIntervalSeconds = newInterval;
            }
        }
    }
}
