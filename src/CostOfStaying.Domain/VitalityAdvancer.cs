namespace CostOfStaying.Domain
{
    using System;

    /// <summary>
    /// Internal per-tick vitality and debuff advancement extracted from Match
    /// (ADR-108). Pure state mutation on the supplied player; no events, no clock.
    /// </summary>
    internal static class VitalityAdvancer
    {
        internal static bool Advance(Player player, double deltaSeconds)
        {
            double remainingSeconds = deltaSeconds;
            bool changed = false;

            while (remainingSeconds > 0)
            {
                // Remove effects that are already expired before calculating this segment.
                for (int i = player.Debuffs.Count - 1; i >= 0; i--)
                {
                    if (player.Debuffs[i].RemainingSeconds <= 0)
                    {
                        player.RemoveDebuffAt(i);
                        changed = true;
                    }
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
                double nextVitality = Math.Max(0.0, player.Vitality - decay * segmentSeconds);
                if (nextVitality != player.Vitality)
                {
                    player.Vitality = nextVitality;
                    changed = true;
                }

                foreach (Debuff debuff in player.Debuffs)
                {
                    double nextRemaining = debuff.RemainingSeconds - segmentSeconds;
                    if (nextRemaining != debuff.RemainingSeconds)
                    {
                        debuff.RemainingSeconds = nextRemaining;
                        changed = true;
                    }
                }

                remainingSeconds = Math.Max(0.0, remainingSeconds - segmentSeconds);
            }

            // Normalize boundary values and remove all effects expired at the tick endpoint.
            for (int i = player.Debuffs.Count - 1; i >= 0; i--)
            {
                if (player.Debuffs[i].RemainingSeconds <= 0)
                {
                    player.RemoveDebuffAt(i);
                    changed = true;
                }
            }

            return changed;
        }
    }
}
