#!/usr/bin/env python3
"""
Run N simulated sessions and emit diagnostic logs. These are not human
playtests and do not satisfy human-playtest review gates. CI runs only bounded
CLI and smoke regressions for this harness; it does not validate game balance.
"""

import argparse
import csv
import hashlib
import json
import os
import pathlib
import platform
import subprocess
import sys
import tempfile
from datetime import UTC, datetime

ROOT = pathlib.Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools" / "balance_simulator"))

from simulate import PRESETS, run_match  # noqa: E402

SIMULATOR_VERSION = "0.2"
RESULT_SCHEMA_VERSION = 1
ARTIFACT_SCHEMA_VERSION = 1


def canonical_json(value):
    """Return the stable Python JSON representation used for result hashes."""
    return json.dumps(
        value,
        ensure_ascii=False,
        sort_keys=True,
        separators=(",", ":"),
        allow_nan=False,
    )


def sha256_json(value):
    """Hash a JSON value using the simulator's canonical serialization."""
    return hashlib.sha256(canonical_json(value).encode("utf-8")).hexdigest()


def build_deterministic_result(match, preset_name, seed, cfg):
    """Build simulation-only output; run timestamps and host metadata stay outside."""
    config = dict(cfg)
    death_times = [
        round(event_time, 1) for event_time, kind, _ in match.events if kind == "died"
    ]
    players = [
        {
            "id": player_id,
            "state": player.state,
            "vitality": round(player.vitality, 2),
            "betrayal": player.betrayal,
            "debuffs": len(player.debuffs),
        }
        for player_id, player in sorted(match.players.items())
    ]
    events = [
        {"t": round(event_time, 1), "kind": kind, "detail": str(detail)}
        for event_time, kind, detail in match.events
    ]
    return {
        "result_schema_version": RESULT_SCHEMA_VERSION,
        "simulator_version": SIMULATOR_VERSION,
        "preset": preset_name,
        "seed": seed,
        "config": config,
        "config_sha256": sha256_json(config),
        "duration_seconds": round(match.now, 1),
        "outcome": match.outcome,
        "winner": match.winner,
        "death_times_seconds": death_times,
        "transfers": sum(1 for _, kind, _ in match.events if kind == "transfer"),
        "collapses": sum(1 for _, kind, _ in match.events if kind == "collapse"),
        "vote_opened": match.vote_has_opened,
        "players": players,
        "events": events,
    }


def _is_sha(value):
    return len(value) == 40 and all(
        character in "0123456789abcdefABCDEF" for character in value
    )


def revision_metadata():
    """Describe the checked-out revision without attributing a dirty tree to CI."""
    github_sha = os.environ.get("GITHUB_SHA", "").strip().lower()
    if not _is_sha(github_sha):
        github_sha = None
    try:
        revision = subprocess.run(
            ["git", "rev-parse", "--verify", "HEAD"],
            cwd=ROOT,
            capture_output=True,
            check=True,
            text=True,
            timeout=3,
        )
        status = subprocess.run(
            ["git", "status", "--porcelain", "--untracked-files=all"],
            cwd=ROOT,
            capture_output=True,
            check=True,
            text=True,
            timeout=3,
        )
    except (OSError, subprocess.SubprocessError):
        return {
            "source_commit": None,
            "github_sha": github_sha,
            "revision_matches_github_sha": None,
            "working_tree_dirty": None,
        }
    source_commit = revision.stdout.strip().lower()
    if not _is_sha(source_commit):
        source_commit = None
    return {
        "source_commit": source_commit,
        "github_sha": github_sha,
        "revision_matches_github_sha": (
            source_commit == github_sha
            if source_commit is not None and github_sha is not None
            else None
        ),
        "working_tree_dirty": bool(status.stdout.strip()),
    }


def main():
    ap = argparse.ArgumentParser(description="CostOfStaying simulation harness")
    ap.add_argument(
        "--sessions",
        type=int,
        default=10,
        help="number of simulated runs (not a human-playtest gate)",
    )
    ap.add_argument("--preset", default="default", choices=list(PRESETS.keys()))
    ap.add_argument(
        "--seed", type=int, default=1, help="base seed (session i uses seed+i)"
    )
    default_output = pathlib.Path(tempfile.gettempdir()) / "costofstaying-sim"
    ap.add_argument(
        "--output",
        default=str(default_output),
        help="output directory (defaults outside the repository)",
    )
    args = ap.parse_args()
    if args.sessions < 1:
        ap.error("--sessions must be a positive integer")

    cfg = PRESETS[args.preset]
    out_dir = pathlib.Path(args.output)
    # If relative, resolve against repo root
    if not out_dir.is_absolute():
        out_dir = ROOT / out_dir
    out_dir.mkdir(parents=True, exist_ok=True)

    started = datetime.now(UTC)
    timestamp = started.strftime("%Y%m%dT%H%M%S.%fZ")
    started_at = started.isoformat(timespec="microseconds").replace("+00:00", "Z")
    revision = revision_metadata()
    summaries = []

    for i in range(args.sessions):
        seed = args.seed + i
        match = run_match(cfg, seed=seed)
        result = build_deterministic_result(match, args.preset, seed, cfg)
        result_hash = sha256_json(result)
        session_id = f"sim-{timestamp}-{i + 1:02d}"
        session = {
            "artifact_schema_version": ARTIFACT_SCHEMA_VERSION,
            "run": {
                "session_id": session_id,
                "started_at": started_at,
                **revision,
                "python_implementation": platform.python_implementation(),
                "python_version": platform.python_version(),
                "platform": sys.platform,
            },
            "result_sha256": result_hash,
            "result": result,
            "note": "SIMULATED — not human playtest. Required human sessions must be logged separately.",
        }

        fname = out_dir / f"session-{timestamp}-{i + 1:02d}.json"
        with open(fname, "w", encoding="utf-8") as f:
            json.dump(
                session,
                f,
                ensure_ascii=False,
                indent=2,
                sort_keys=True,
                allow_nan=False,
            )
            f.write("\n")

        summaries.append(
            {
                "session": session_id,
                "result_sha256": result_hash,
                "seed": result["seed"],
                "duration": result["duration_seconds"],
                "outcome": result["outcome"],
                "winner": result["winner"] or "",
                "transfers": result["transfers"],
                "collapses": result["collapses"],
                "deaths": len(result["death_times_seconds"]),
                "vote_opened": result["vote_opened"],
            }
        )
        print(
            f"Session {i + 1}/{args.sessions}: {result['outcome']} "
            f"in {match.now:.1f}s (seed {seed})"
        )

    # Summary CSV
    csv_path = out_dir / f"summary-{timestamp}.csv"
    with open(csv_path, "w", newline="", encoding="utf-8") as f:
        if summaries:
            w = csv.DictWriter(f, fieldnames=list(summaries[0].keys()))
            w.writeheader()
            w.writerows(summaries)

    # Report md
    from collections import Counter

    cnt = Counter(s["outcome"] for s in summaries)
    avg_dur = sum(s["duration"] for s in summaries) / len(summaries) if summaries else 0
    avg_transfers = (
        sum(s["transfers"] for s in summaries) / len(summaries) if summaries else 0
    )

    report = f"""# Simulation Report — {timestamp}
**Preset:** {args.preset} | **Sessions:** {args.sessions} | **Seed base:** {args.seed}

> SIMULATED runs only — this report is not a human playtest and does not
> satisfy any ADR-004 approval gate. Results are exploratory, not VERIFIED.

## Summary
- Average duration: {avg_dur:.1f}s
- Average transfers per match: {avg_transfers:.1f}

## Outcome distribution (RULE-05 — 5 outcomes)
"""
    for outcome in [
        "LastSurvivor",
        "CollectiveSurrender",
        "TimeLimit",
        "Draw",
        "MutualCollapse",
    ]:
        report += f"- {outcome}: {cnt.get(outcome, 0)}\n"

    report += """
## Sessions
| Session | Duration | Outcome | Transfers | Collapses |
|---|---:|---|---:|---:|
"""
    for s in summaries:
        report += f"| {s['session']} | {s['duration']:.1f}s | {s['outcome']} | {s['transfers']} | {s['collapses']} |\n"

    report += (
        """
## Interpretation
- Simulated runs completed: """
        + f"{args.sessions}\n"
    )
    report += """- Human playtests, quit-rate observations, comprehension notes, and human review remain separate requirements.
- No approval status or gameplay balance decision is inferred from this simulation.

## Files
"""
    report += f"- CSV: `{csv_path.name}`\n"
    report += f"- Sessions: `session-{timestamp}-*.json`\n"

    report_path = out_dir / f"report-{timestamp}.md"
    with open(report_path, "w", encoding="utf-8") as f:
        f.write(report)

    print(f"\nWrote {args.sessions} sessions to {out_dir}")
    print(f"CSV: {csv_path}")
    print(f"Report: {report_path}")
    print(f"Distribution: {dict(cnt)}")


if __name__ == "__main__":
    main()
