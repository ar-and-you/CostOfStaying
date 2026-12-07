"""
Parametric sweep over decay rates / intervals. Outputs CSV for analysis.
This is a DESIGN TOOL — not VERIFIED performance data.
"""

import argparse
import csv
import itertools
import math
import pathlib
import statistics
import tempfile
import time
from collections import Counter, defaultdict

from simulate import MATCH_OUTCOMES, PRESETS, run_match


def wilson_interval(successes, total, z=1.959963984540054):
    """Return a two-sided Wilson score interval for a binomial proportion."""
    if isinstance(total, bool) or not isinstance(total, int):
        raise TypeError("total must be an integer")
    if total <= 0:
        raise ValueError("total must be a positive integer")
    if isinstance(successes, bool) or not isinstance(successes, int):
        raise TypeError("successes must be an integer")
    if successes < 0 or successes > total:
        raise ValueError("successes must be between zero and total")
    if isinstance(z, bool) or not isinstance(z, (int, float)):
        raise TypeError("z must be numeric")
    if not math.isfinite(z) or z < 0:
        raise ValueError("z must be a finite non-negative number")

    proportion = successes / total
    z_squared = z * z
    denominator = 1.0 + z_squared / total
    center = (proportion + z_squared / (2.0 * total)) / denominator
    margin = (
        z
        * math.sqrt(
            proportion * (1.0 - proportion) / total + z_squared / (4.0 * total * total)
        )
        / denominator
    )
    # Enforce the exact mathematical endpoints. Floating-point cancellation can
    # otherwise return a tiny positive lower bound for zero successes.
    lower = 0.0 if successes == 0 else max(0.0, center - margin)
    upper = 1.0 if successes == total else min(1.0, center + margin)
    return lower, upper


def _outcome_counts(group):
    """Count every canonical outcome, including zeroes, and preserve new labels."""
    counts = Counter()
    for row in group:
        outcome = row["outcome"]
        if not isinstance(outcome, str) or not outcome:
            raise ValueError("sweep outcome labels must be non-empty strings")
        counts[outcome] += 1

    labels = set(MATCH_OUTCOMES) | set(counts)
    return {outcome: counts.get(outcome, 0) for outcome in sorted(labels)}


def summarize_rows(rows):
    """Group sweep observations and calculate descriptive, non-inferential summaries."""
    grouped = defaultdict(list)
    for row in rows:
        key = (row["decay"], row["interval"], row["cooldown"])
        grouped[key].append(row)

    summaries = {}
    for key, group in sorted(grouped.items()):
        durations = [row["duration"] for row in group]
        summaries[key] = {
            "runs": len(group),
            "duration_mean": statistics.fmean(durations),
            "duration_median": statistics.median(durations),
            "duration_stdev": (
                statistics.stdev(durations) if len(durations) > 1 else 0.0
            ),
            "outcome_counts": _outcome_counts(group),
            "final_vitality_mean": statistics.fmean(
                row["final_vitality_mean"] for row in group
            ),
            "final_vitality_median": statistics.median(
                row["final_vitality_mean"] for row in group
            ),
            "final_vitality_min_mean": statistics.fmean(
                row["final_vitality_min"] for row in group
            ),
            "final_vitality_max_mean": statistics.fmean(
                row["final_vitality_max"] for row in group
            ),
            "total_betrayal_mean": statistics.fmean(
                row["total_betrayal"] for row in group
            ),
            "total_betrayal_median": statistics.median(
                row["total_betrayal"] for row in group
            ),
            "max_player_betrayal_mean": statistics.fmean(
                row["max_player_betrayal"] for row in group
            ),
            "transfers_mean": statistics.fmean(row["transfers"] for row in group),
            "collapses_mean": statistics.fmean(row["collapses"] for row in group),
            "alive_count_mean": statistics.fmean(row["alive_count"] for row in group),
            "spirit_count_mean": statistics.fmean(row["spirit_count"] for row in group),
        }
    return summaries


def print_summary(summaries):
    """Print per-configuration duration summaries and outcome-rate intervals."""
    print("Per-configuration summary (descriptive; 95% Wilson intervals):")
    for (decay, interval, cooldown), summary in summaries.items():
        print(
            f"decay={decay:.2f} interval={interval:.1f} cooldown={cooldown:.1f} "
            f"n={summary['runs']} duration_mean={summary['duration_mean']:.2f} "
            f"duration_median={summary['duration_median']:.2f} "
            f"duration_sample_sd={summary['duration_stdev']:.2f} "
            f"vitality_mean={summary['final_vitality_mean']:.2f} "
            f"betrayal_mean={summary['total_betrayal_mean']:.2f} "
            f"transfers_mean={summary['transfers_mean']:.2f} "
            f"alive_mean={summary['alive_count_mean']:.2f} "
            f"spirit_mean={summary['spirit_count_mean']:.2f}"
        )
        for outcome, count in summary["outcome_counts"].items():
            low, high = wilson_interval(count, summary["runs"])
            rate = count / summary["runs"]
            print(
                f"  outcome={outcome} count={count} rate={rate:.1%} "
                f"wilson95=[{low:.1%}, {high:.1%}]"
            )


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--preset", default="default", choices=list(PRESETS.keys()))
    ap.add_argument("--runs", type=int, default=20, help="runs per config")
    ap.add_argument("--output", default=None)
    args = ap.parse_args()
    if args.runs <= 0:
        ap.error("--runs must be a positive integer")

    base = PRESETS[args.preset]
    # Sweep axes (proposed test values, not approved)
    decays = [0.06, 0.10, 0.14]
    intervals = [15.0, 20.0, 25.0]
    cooldowns = [3.0, 5.0, 8.0]

    rows = []
    for decay, interval, cd in itertools.product(decays, intervals, cooldowns):
        cfg = dict(base)
        cfg["baseDecayPerSecond"] = decay
        cfg["collapseIntervalSeconds"] = interval
        cfg["transferCooldownSeconds"] = cd
        for seed in range(args.runs):
            m = run_match(cfg, seed=seed)
            rows.append(
                {
                    "decay": decay,
                    "interval": interval,
                    "cooldown": cd,
                    "seed": seed,
                    "duration": round(m.now, 1),
                    "outcome": m.outcome,
                    "winner": m.winner or "",
                    "transfers": sum(1 for _, k, _ in m.events if k == "transfer"),
                    "collapses": sum(1 for _, k, _ in m.events if k == "collapse"),
                    "alive_count": m.alive_count(),
                    "spirit_count": sum(
                        1 for player in m.players.values() if player.state == "Spirit"
                    ),
                    "final_vitality_mean": statistics.fmean(
                        player.vitality for player in m.players.values()
                    ),
                    "final_vitality_min": min(
                        player.vitality for player in m.players.values()
                    ),
                    "final_vitality_max": max(
                        player.vitality for player in m.players.values()
                    ),
                    "total_betrayal": sum(
                        player.betrayal for player in m.players.values()
                    ),
                    "max_player_betrayal": max(
                        player.betrayal for player in m.players.values()
                    ),
                }
            )

    default_dir = pathlib.Path(tempfile.gettempdir()) / "costofstaying-sim"
    out = (
        pathlib.Path(args.output)
        if args.output
        else default_dir / f"sweep-{time.strftime('%Y%m%d-%H%M%S')}.csv"
    )
    out.parent.mkdir(parents=True, exist_ok=True)
    with open(out, "w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=list(rows[0].keys()))
        w.writeheader()
        w.writerows(rows)

    cnt = Counter(r["outcome"] for r in rows)
    print(f"Wrote {len(rows)} rows to {out}")
    print("Outcome distribution:", dict(cnt))
    print_summary(summarize_rows(rows))
    print("Note: PROPOSED TEST VALUES only — not approved balance.")


if __name__ == "__main__":
    main()
