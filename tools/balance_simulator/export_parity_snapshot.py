#!/usr/bin/env python3
"""Export a deterministic Python snapshot for draft C# Domain comparison."""

from __future__ import annotations

import argparse
import json
import math
from pathlib import Path
import sys

SIM_DIR = Path(__file__).resolve().parent
if str(SIM_DIR) not in sys.path:
    sys.path.insert(0, str(SIM_DIR))

from simulate import MatchSim, validate_presets  # noqa: E402

TRANSFER_AT_SECONDS = 21.0


def build_snapshot(
    total_steps: int = 250, step_seconds: float | None = None
) -> dict:
    if (
        isinstance(total_steps, bool)
        or not isinstance(total_steps, int)
        or total_steps <= 0
    ):
        raise ValueError("total_steps must be a positive integer")
    raw = json.loads((SIM_DIR / "presets.json").read_text(encoding="utf-8"))
    cfg = validate_presets(raw)["default"]
    if step_seconds is None:
        step_seconds = 1.0 / cfg["tickHz"]
    if (
        isinstance(step_seconds, bool)
        or not isinstance(step_seconds, (int, float))
        or not math.isfinite(step_seconds)
        or step_seconds <= 0
    ):
        raise ValueError("step_seconds must be finite and positive")

    sim = MatchSim(cfg, seed=0)
    transfer_attempted = False
    for _step in range(1, total_steps + 1):
        if sim.outcome is not None:
            break
        sim.tick(float(step_seconds))
        if (
            not transfer_attempted
            and sim.now + 1e-9 >= TRANSFER_AT_SECONDS
            and len(sim.players) >= 2
        ):
            sim.try_transfer("P0", "P1", 1.0, "parity-req-1")
            transfer_attempted = True

    config = {
        "startingVitality": cfg["startingVitality"],
        "baseDecayPerSecond": cfg["baseDecayPerSecond"],
        "collapseDecayIncreasePerSecond": cfg["collapseDecayIncreasePerSecond"],
        "collapseIntervalSeconds": cfg["collapseIntervalSeconds"],
        "collapseIntervalThreeAliveSeconds": cfg[
            "collapseIntervalThreeAliveSeconds"
        ],
        "debuffDurationSeconds": cfg["debuffDurationSeconds"],
        "debuffDecayBonusPerSecond": cfg["debuffDecayBonusPerSecond"],
        "transferCooldownSeconds": cfg["transferCooldownSeconds"],
        "maxActiveDebuffs": cfg["maxActiveDebuffs"],
        "transferRangeMeters": cfg["transferRangeMeters"],
        "voteDurationSeconds": cfg["voteDurationSeconds"],
        "matchTimeLimitSeconds": cfg["matchTimeLimitSeconds"],
        "playerCount": cfg["playerCount"],
        "hintCooldownSeconds": cfg["hintCooldownSeconds"],
        "stepSeconds": float(step_seconds),
        "totalSteps": total_steps,
    }
    players = [
        {
            "id": player.id,
            "state": player.state,
            "betrayal": player.betrayal,
            "vitality": round(player.vitality, 6),
        }
        for player in sim.players.values()
    ]
    return {
        "outcome": sim.outcome if sim.outcome is not None else "None",
        "config": config,
        "players": players,
    }


def main() -> int:
    parser = argparse.ArgumentParser(
        description="Export deterministic Python parity JSON."
    )
    parser.add_argument("--steps", type=int, default=250)
    parser.add_argument("--step-seconds", type=float, default=None)
    args = parser.parse_args()
    try:
        snapshot = build_snapshot(args.steps, args.step_seconds)
    except (OSError, UnicodeError, json.JSONDecodeError, TypeError, ValueError) as exc:
        parser.error(str(exc))
    print(json.dumps(snapshot, indent=2, allow_nan=False))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
