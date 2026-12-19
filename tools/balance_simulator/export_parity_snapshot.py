#!/usr/bin/env python3
"""Export a deterministic Python snapshot for C# Domain comparison."""

from __future__ import annotations

import argparse
import json
import math
import re
import sys
from pathlib import Path
from typing import Any

SIM_DIR = Path(__file__).resolve().parent
REPO_ROOT = Path(__file__).resolve().parents[2]
PARITY_SCENARIOS_DIR = REPO_ROOT / "tests" / "parity" / "contracts" / "scenarios"
_SCENARIO_ID_RE = re.compile(r"[a-z0-9]+(?:-[a-z0-9]+)*\Z")
if str(SIM_DIR) not in sys.path:
    sys.path.insert(0, str(SIM_DIR))

from simulate import _PRESET_FIELDS as PRESET_FIELDS
from simulate import MatchSim, validate_presets

TRANSFER_AT_SECONDS = 21.0
MAX_STEPS = 100_000
MAX_STEP_SECONDS = 3_600.0

_RAW_EVENT_KINDS = {
    "died": "PlayerDied",
    "collapse": "CollapseApplied",
    "vote_open": "VoteOpened",
    "vote_close": "VoteClosed",
    "transfer": "DebuffTransferred",
}

# Python rejections that mirror a C# TransferRejected DomainEvent. MatchNotActive
# and InvalidDistance carry no rejection detail on the C# side and emit no event.
_REJECTIONS_EMITTING_EVENTS = {
    "RejectedDuplicate",
    "RejectedSelf",
    "RejectedNotAlive",
    "RejectedNoDebuff",
    "RejectedOutOfRange",
    "RejectedCooldown",
    "RejectedTargetFull",
}

_OVERRIDE_FIELDS = set(PRESET_FIELDS) - {"tickHz"}
_INTEGER_OVERRIDE_FIELDS = {"maxActiveDebuffs", "playerCount"}


def _canonical_raw_event(event: tuple) -> dict:
    now, kind, payload = event
    if kind == "echo":
        actor, echo_id = payload
        return {
            "kind": "EchoCollected",
            "atSeconds": round(now, 6),
            "actor": actor,
            "target": None,
            "detail": echo_id,
        }
    if kind == "hint":
        actor, hint_text = payload
        return {
            "kind": "HintSent",
            "atSeconds": round(now, 6),
            "actor": actor,
            "target": None,
            "detail": hint_text,
        }
    if kind == "transfer" and isinstance(payload, str) and "->" in payload:
        actor, rest = payload.split("->", 1)
        target = rest.split(" ", 1)[0]
        return {
            "kind": "DebuffTransferred",
            "atSeconds": round(now, 6),
            "actor": actor,
            "target": target,
            "detail": payload,
        }
    actor = (
        payload if kind in ("died", "collapse") and isinstance(payload, str) else None
    )
    return {
        "kind": _RAW_EVENT_KINDS[kind],
        "atSeconds": round(now, 6),
        "actor": actor,
        "target": None,
        "detail": payload if isinstance(payload, str) else None,
    }


class _EventCanonicalizer:
    """Maps raw MatchSim events to the shared snapshot contract and keeps
    event ordering aligned with the C# ParityRunner output."""

    def __init__(self, sim: MatchSim):
        self._sim = sim
        self._consumed = 0
        self._match_ended_emitted = False

    def drain(self, out: list[dict]) -> None:
        new_events = self._sim.events[self._consumed :]
        self._consumed = len(self._sim.events)
        for event in new_events:
            out.append(_canonical_raw_event(event))
        if self._sim.outcome is not None and not self._match_ended_emitted:
            ended_at = (
                self._sim.ended_at if self._sim.ended_at is not None else self._sim.now
            )
            out.append(
                {
                    "kind": "MatchEnded",
                    "atSeconds": round(ended_at, 6),
                    "actor": self._sim.winner,
                    "target": None,
                    "detail": self._sim.outcome,
                }
            )
            self._match_ended_emitted = True


def _apply_action(
    sim: MatchSim,
    action: dict,
    canonicalizer: _EventCanonicalizer,
    events: list[dict],
) -> None:
    kind = action["type"]
    now = round(sim.now, 6)
    if kind == "transfer":
        result = sim.try_transfer(
            action["source"],
            action["target"],
            float(action["distance"]),
            action["requestId"],
        )
        canonicalizer.drain(events)
        if result != "Success":
            if result in _REJECTIONS_EMITTING_EVENTS:
                events.append(
                    {
                        "kind": "TransferRejected",
                        "atSeconds": now,
                        "actor": action["source"],
                        "target": action["target"],
                        "detail": result,
                    }
                )
        else:
            events.append(
                {
                    "kind": "BetrayalIncreased",
                    "atSeconds": now,
                    "actor": action["source"],
                    "target": None,
                    "detail": f"betrayal={sim.players[action['source']].betrayal}",
                }
            )
    elif kind == "vote":
        if sim.cast_vote(action["voter"], action["choice"]):
            events.append(
                {
                    "kind": "VoteCast",
                    "atSeconds": now,
                    "actor": action["voter"],
                    "target": None,
                    "detail": action["choice"],
                }
            )
        canonicalizer.drain(events)
    elif kind == "voteAll":
        for pid in list(sim.votes):
            if sim.cast_vote(pid, action["choice"]):
                events.append(
                    {
                        "kind": "VoteCast",
                        "atSeconds": now,
                        "actor": pid,
                        "target": None,
                        "detail": action["choice"],
                    }
                )
        canonicalizer.drain(events)
    elif kind == "echo":
        # C# CollectEcho rejects silently (no event) and emits EchoCollected on
        # success; the raw canonicalizer maps the sim event to the same shape.
        sim.collect_echo(action["source"], action["echoId"])
        canonicalizer.drain(events)
    elif kind == "send_hint":
        # C# TrySendHint rejects silently (no event) and emits HintSent on
        # success; the raw canonicalizer maps the sim event to the same shape.
        sim.send_hint(action["source"], action["hint"])
        canonicalizer.drain(events)
    else:
        raise ValueError(f"Unknown scenario action type: {kind}")


def _run_scenario(
    actions: list[dict],
    cfg: dict,
    seed: int,
    max_steps: int,
    step_seconds: float,
) -> dict:
    sim = MatchSim(cfg, seed=seed)
    canonicalizer = _EventCanonicalizer(sim)
    events: list[dict] = [
        {
            "kind": "MatchStarted",
            "atSeconds": 0.0,
            "actor": None,
            "target": None,
            "detail": f"players={cfg['playerCount']}",
        }
    ]
    executed_steps = 0
    action_index = 0
    for _step in range(1, max_steps + 1):
        if sim.outcome is not None:
            break
        sim.tick(float(step_seconds))
        executed_steps += 1
        canonicalizer.drain(events)
        while (
            action_index < len(actions)
            and sim.now + 1e-9 >= actions[action_index]["atSeconds"]
        ):
            _apply_action(sim, actions[action_index], canonicalizer, events)
            action_index += 1

    config = {
        "startingVitality": cfg["startingVitality"],
        "baseDecayPerSecond": cfg["baseDecayPerSecond"],
        "collapseDecayIncreasePerSecond": cfg["collapseDecayIncreasePerSecond"],
        "collapseIntervalSeconds": cfg["collapseIntervalSeconds"],
        "collapseIntervalThreeAliveSeconds": cfg["collapseIntervalThreeAliveSeconds"],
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
        "maxSteps": max_steps,
    }
    players = [
        {
            "id": p.id,
            "state": p.state,
            "betrayal": p.betrayal,
            "vitality": round(p.vitality, 6),
        }
        for p in sim.players.values()
    ]
    return {
        "outcome": sim.outcome if sim.outcome is not None else "None",
        "executedSteps": executed_steps,
        "elapsedSeconds": sim.now,
        "config": config,
        "players": players,
        "events": events,
    }


def _validate_simulation_options(max_steps: int, step_seconds: float) -> None:
    if (
        isinstance(max_steps, bool)
        or not isinstance(max_steps, int)
        or not 1 <= max_steps <= MAX_STEPS
    ):
        raise ValueError(f"max_steps must be between 1 and {MAX_STEPS}")
    if (
        isinstance(step_seconds, bool)
        or not isinstance(step_seconds, (int, float))
        or not math.isfinite(step_seconds)
        or not 0 < step_seconds <= MAX_STEP_SECONDS
    ):
        raise ValueError(
            f"step_seconds must be finite and between 0 and {MAX_STEP_SECONDS}"
        )


def _legacy_actions() -> list[dict]:
    return [
        {
            "type": "transfer",
            "atSeconds": TRANSFER_AT_SECONDS,
            "source": "P0",
            "target": "P1",
            "distance": 1.0,
            "requestId": "parity-req-1",
        }
    ]


def build_snapshot(max_steps: int = 250, step_seconds: float | None = None) -> dict:
    raw = json.loads((SIM_DIR / "presets.json").read_text(encoding="utf-8"))
    cfg = validate_presets(raw)["default"]
    if step_seconds is None:
        step_seconds = 1.0 / cfg["tickHz"]
    _validate_simulation_options(max_steps, step_seconds)

    return _run_scenario(
        _legacy_actions(), cfg, seed=0, max_steps=max_steps, step_seconds=step_seconds
    )


def _require_action_string(action: dict, field: str, index: int) -> str:
    value = action.get(field)
    if not isinstance(value, str) or not value.strip():
        raise ValueError(f"actions[{index}].{field} must be a non-empty string")
    return value


def _load_config(preset_name: str, overrides: dict) -> dict:
    presets = validate_presets(
        json.loads((SIM_DIR / "presets.json").read_text(encoding="utf-8"))
    )
    if preset_name not in presets:
        raise ValueError(f"unknown preset: {preset_name}")
    merged = {**presets[preset_name]}
    for field, value in overrides.items():
        if field in _INTEGER_OVERRIDE_FIELDS:
            merged[field] = value
        else:
            merged[field] = float(value)
    return validate_presets({"scenario": merged})["scenario"]


def scenario_catalog() -> dict[str, Path]:
    root = PARITY_SCENARIOS_DIR.resolve(strict=True)
    catalog: dict[str, Path] = {}
    for candidate in sorted(root.glob("*.json")):
        if candidate.is_symlink() or not _SCENARIO_ID_RE.fullmatch(candidate.stem):
            continue
        resolved = candidate.resolve(strict=True)
        if resolved.parent == root and resolved.is_file():
            catalog[resolved.stem] = resolved
    return catalog


def _parse_overrides(raw: Any) -> dict[str, Any]:
    if not isinstance(raw, dict):
        raise TypeError("scenario 'configOverrides' must be an object")
    overrides: dict[str, Any] = {}
    for field, value in raw.items():
        if field not in _OVERRIDE_FIELDS:
            raise ValueError(f"unknown configOverrides field: {field}")
        if (
            isinstance(value, bool)
            or not isinstance(value, (int, float))
            or not math.isfinite(value)
            or value < 0
        ):
            raise ValueError(
                f"configOverrides.{field} must be a finite non-negative number"
            )
        if field in _INTEGER_OVERRIDE_FIELDS and not isinstance(value, int):
            raise ValueError(f"configOverrides.{field} must be a non-negative integer")
        overrides[field] = value
    return overrides


def _parse_actions(raw: Any) -> list[dict]:
    if not isinstance(raw, list):
        raise TypeError("scenario 'actions' must be an array")
    actions: list[dict] = []
    for index, element in enumerate(raw):
        if not isinstance(element, dict):
            raise TypeError(f"actions[{index}] must be an object")
        kind = element.get("type")
        at_seconds = element.get("atSeconds")
        if (
            isinstance(at_seconds, bool)
            or not isinstance(at_seconds, (int, float))
            or not math.isfinite(at_seconds)
            or at_seconds < 0
        ):
            raise ValueError(
                f"actions[{index}].atSeconds must be a finite non-negative number"
            )
        if kind == "transfer":
            distance = element.get("distance")
            if (
                isinstance(distance, bool)
                or not isinstance(distance, (int, float))
                or not math.isfinite(distance)
                or distance < 0
            ):
                raise ValueError(
                    f"actions[{index}].distance must be a finite non-negative number"
                )
            actions.append(
                {
                    "type": kind,
                    "atSeconds": at_seconds,
                    "source": _require_action_string(element, "source", index),
                    "target": _require_action_string(element, "target", index),
                    "distance": distance,
                    "requestId": _require_action_string(element, "requestId", index),
                }
            )
        elif kind == "vote":
            actions.append(
                {
                    "type": kind,
                    "atSeconds": at_seconds,
                    "voter": _require_action_string(element, "voter", index),
                    "choice": _require_action_string(element, "choice", index),
                }
            )
        elif kind == "voteAll":
            actions.append(
                {
                    "type": kind,
                    "atSeconds": at_seconds,
                    "choice": _require_action_string(element, "choice", index),
                }
            )
        elif kind == "echo":
            actions.append(
                {
                    "type": kind,
                    "atSeconds": at_seconds,
                    "source": _require_action_string(element, "source", index),
                    "echoId": _require_action_string(element, "echoId", index),
                }
            )
        elif kind == "send_hint":
            actions.append(
                {
                    "type": kind,
                    "atSeconds": at_seconds,
                    "source": _require_action_string(element, "source", index),
                    "hint": _require_action_string(element, "hint", index),
                }
            )
        else:
            raise ValueError(f"unknown action type at actions[{index}]: {kind!r}")
    return actions


def load_scenario(scenario_id: str) -> dict:
    catalog = scenario_catalog()
    if not isinstance(scenario_id, str) or scenario_id not in catalog:
        raise ValueError(f"unknown checked-in scenario ID: {scenario_id!r}")
    raw = json.loads(catalog[scenario_id].read_text(encoding="utf-8"))
    if not isinstance(raw, dict):
        raise TypeError("scenario file must contain a JSON object")
    name = raw.get("name")
    if not isinstance(name, str) or not name.strip():
        raise ValueError("scenario 'name' must be a non-empty string")
    seed = raw.get("seed")
    if isinstance(seed, bool) or not isinstance(seed, int) or seed < 0:
        raise ValueError("scenario must declare an explicit fixed integer 'seed' >= 0")
    steps = raw.get("steps")
    if steps is not None and (
        isinstance(steps, bool)
        or not isinstance(steps, int)
        or not 1 <= steps <= MAX_STEPS
    ):
        raise ValueError(f"scenario 'steps' must be between 1 and {MAX_STEPS}")
    step_seconds = raw.get("stepSeconds")
    if step_seconds is not None and (
        isinstance(step_seconds, bool)
        or not isinstance(step_seconds, (int, float))
        or not math.isfinite(step_seconds)
        or not 0 < step_seconds <= MAX_STEP_SECONDS
    ):
        raise ValueError(
            f"scenario 'stepSeconds' must be finite and between 0 and {MAX_STEP_SECONDS}"
        )
    preset_name = raw.get("preset", "default")
    if not isinstance(preset_name, str):
        raise TypeError("scenario 'preset' must be a string")
    return {
        "name": name,
        "seed": seed,
        "steps": steps,
        "stepSeconds": step_seconds,
        "preset": preset_name,
        "configOverrides": _parse_overrides(raw.get("configOverrides", {})),
        "actions": _parse_actions(raw.get("actions", [])),
    }


def build_scenario_snapshot(
    scenario: dict,
    max_steps: int | None = None,
    step_seconds: float | None = None,
) -> dict:
    effective_steps = (
        scenario["steps"]
        if scenario["steps"] is not None
        else (max_steps if max_steps is not None else 250)
    )
    effective_step_seconds = (
        scenario["stepSeconds"]
        if scenario["stepSeconds"] is not None
        else (step_seconds if step_seconds is not None else 0.1)
    )
    _validate_simulation_options(effective_steps, effective_step_seconds)
    cfg = _load_config(scenario["preset"], scenario["configOverrides"])
    return _run_scenario(
        scenario["actions"],
        cfg,
        seed=scenario["seed"],
        max_steps=effective_steps,
        step_seconds=effective_step_seconds,
    )


def main() -> int:
    scenarios = scenario_catalog()
    parser = argparse.ArgumentParser(
        description="Export deterministic Python parity JSON."
    )
    parser.add_argument(
        "--steps", type=int, default=None, help="maximum number of simulation steps"
    )
    parser.add_argument("--step-seconds", type=float, default=None)
    parser.add_argument(
        "--scenario",
        choices=sorted(scenarios),
        default=None,
        help="ID of a checked-in scenario JSON file",
    )
    args = parser.parse_args()
    try:
        if args.scenario is None:
            if args.steps is None:
                args.steps = 250
            snapshot = build_snapshot(args.steps, args.step_seconds)
        else:
            scenario = load_scenario(args.scenario)
            snapshot = build_scenario_snapshot(scenario, args.steps, args.step_seconds)
    except (OSError, UnicodeError, json.JSONDecodeError, TypeError, ValueError) as exc:
        parser.error(str(exc))
    print(json.dumps(snapshot, indent=2, allow_nan=False))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
