#!/usr/bin/env python3
"""Strict comparator for the draft C# Domain ↔ Python simulator snapshot."""

from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path
from typing import Any

_TOP_LEVEL_FIELDS = {"outcome", "config", "players", "executedSteps", "elapsedSeconds"}
_OPTIONAL_TOP_LEVEL_FIELDS = {"events"}
_EVENT_FIELDS = {"kind", "atSeconds", "actor", "target", "detail"}
_CONFIG_NUMERIC_FIELDS = {
    "startingVitality",
    "baseDecayPerSecond",
    "collapseDecayIncreasePerSecond",
    "collapseIntervalSeconds",
    "collapseIntervalThreeAliveSeconds",
    "debuffDurationSeconds",
    "debuffDecayBonusPerSecond",
    "transferCooldownSeconds",
    "transferRangeMeters",
    "voteDurationSeconds",
    "matchTimeLimitSeconds",
    "hintCooldownSeconds",
    "stepSeconds",
}
_CONFIG_INTEGER_FIELDS = {"maxActiveDebuffs", "playerCount", "maxSteps"}
_REQUIRED_CONFIG_FIELDS = _CONFIG_NUMERIC_FIELDS | _CONFIG_INTEGER_FIELDS
_POSITIVE_CONFIG_FIELDS = {
    "startingVitality",
    "collapseIntervalSeconds",
    "collapseIntervalThreeAliveSeconds",
    "debuffDurationSeconds",
    "voteDurationSeconds",
    "matchTimeLimitSeconds",
    "stepSeconds",
}


def _is_finite_number(value: Any) -> bool:
    return (
        isinstance(value, (int, float))
        and not isinstance(value, bool)
        and math.isfinite(value)
    )


def _validate_top_level(
    data: dict[str, Any], label: str, errors: list[str]
) -> tuple[Any, Any]:
    missing_top = _TOP_LEVEL_FIELDS - set(data)
    extra_top = set(data) - _TOP_LEVEL_FIELDS - _OPTIONAL_TOP_LEVEL_FIELDS
    if missing_top:
        errors.append(
            f"{label}: missing top-level fields: {', '.join(sorted(missing_top))}"
        )
    if extra_top:
        errors.append(
            f"{label}: unexpected top-level fields: {', '.join(sorted(extra_top))}"
        )
    if not isinstance(data.get("outcome"), str) or not data["outcome"].strip():
        errors.append(f"{label}: outcome must be a non-empty string")
    executed = data.get("executedSteps")
    if isinstance(executed, bool) or not isinstance(executed, int) or executed < 0:
        errors.append(f"{label}: executedSteps must be a non-negative integer")
    elapsed = data.get("elapsedSeconds")
    if not _is_finite_number(elapsed) or elapsed < 0:
        errors.append(f"{label}: elapsedSeconds must be a finite non-negative number")
    return executed, elapsed


def _validate_config(config: Any, label: str, errors: list[str]) -> None:
    if not isinstance(config, dict):
        errors.append(f"{label}: config must be an object")
        return
    missing = _REQUIRED_CONFIG_FIELDS - set(config)
    extra = set(config) - _REQUIRED_CONFIG_FIELDS
    if missing:
        errors.append(f"{label}: config missing fields: {', '.join(sorted(missing))}")
    if extra:
        errors.append(
            f"{label}: config has unexpected fields: {', '.join(sorted(extra))}"
        )
    for field in sorted(_CONFIG_NUMERIC_FIELDS & set(config)):
        value = config[field]
        if not _is_finite_number(value):
            errors.append(f"{label}: config.{field} must be a finite number")
        elif field in _POSITIVE_CONFIG_FIELDS and value <= 0:
            errors.append(f"{label}: config.{field} must be positive")
        elif field not in _POSITIVE_CONFIG_FIELDS and value < 0:
            errors.append(f"{label}: config.{field} must be non-negative")
    for field in sorted(_CONFIG_INTEGER_FIELDS & set(config)):
        value = config[field]
        if isinstance(value, bool) or not isinstance(value, int):
            errors.append(f"{label}: config.{field} must be an integer")
        elif value < (1 if field in {"playerCount", "maxSteps"} else 0):
            errors.append(f"{label}: config.{field} is below its allowed minimum")


def _validate_players(
    players: Any, label: str, errors: list[str]
) -> dict[str, dict[str, Any]]:
    players_by_id: dict[str, dict[str, Any]] = {}
    if not isinstance(players, list) or not players:
        errors.append(f"{label}: players must be a non-empty array")
        return players_by_id
    expected_player_fields = {"id", "state", "betrayal", "vitality"}
    for index, player in enumerate(players):
        prefix = f"{label}: players[{index}]"
        if not isinstance(player, dict):
            errors.append(f"{prefix} must be an object")
            continue
        missing = expected_player_fields - set(player)
        extra = set(player) - expected_player_fields
        if missing:
            errors.append(f"{prefix} missing fields: {', '.join(sorted(missing))}")
        if extra:
            errors.append(f"{prefix} has unexpected fields: {', '.join(sorted(extra))}")
        pid = player.get("id")
        if not isinstance(pid, str) or not pid.strip():
            errors.append(f"{prefix}.id must be a non-empty string")
            continue
        if pid in players_by_id:
            errors.append(f"{label}: duplicate player id {pid!r}")
            continue
        if not isinstance(player.get("state"), str) or not player["state"].strip():
            errors.append(f"{prefix}.state must be a non-empty string")
        betrayal = player.get("betrayal")
        if isinstance(betrayal, bool) or not isinstance(betrayal, int) or betrayal < 0:
            errors.append(f"{prefix}.betrayal must be a non-negative integer")
        vitality = player.get("vitality")
        if not _is_finite_number(vitality) or vitality < 0:
            errors.append(f"{prefix}.vitality must be a finite non-negative number")
        players_by_id[pid] = player
    return players_by_id


def _check_cross_field_invariants(
    config: Any,
    players: Any,
    executed: Any,
    elapsed: Any,
    label: str,
    errors: list[str],
    tol: float,
) -> None:
    # Cross-field invariants are part of the snapshot contract, not just JSON types.
    if not isinstance(config, dict) or not isinstance(players, list) or not players:
        return
    player_count = config.get("playerCount")
    if (
        isinstance(player_count, int)
        and not isinstance(player_count, bool)
        and player_count > 0
        and len(players) != player_count
    ):
        errors.append(
            f"{label}: config.playerCount={player_count} does not match "
            f"players length={len(players)}"
        )

    max_steps = config.get("maxSteps")
    if (
        isinstance(max_steps, int)
        and not isinstance(max_steps, bool)
        and max_steps > 0
        and isinstance(executed, int)
        and not isinstance(executed, bool)
        and executed >= 0
        and executed > max_steps
    ):
        errors.append(
            f"{label}: executedSteps={executed} exceeds config.maxSteps={max_steps}"
        )

    step_seconds = config.get("stepSeconds")
    if (
        _is_finite_number(step_seconds)
        and step_seconds > 0
        and _is_finite_number(elapsed)
        and isinstance(executed, int)
        and not isinstance(executed, bool)
        and executed >= 0
        and not math.isclose(
            float(elapsed),
            executed * float(step_seconds),
            abs_tol=max(1e-9, tol),
            rel_tol=0.0,
        )
    ):
        errors.append(
            f"{label}: elapsedSeconds={elapsed} is inconsistent with "
            f"executedSteps={executed} and stepSeconds={step_seconds}"
        )


def _validate_events(events: Any, label: str, errors: list[str]) -> None:
    if not isinstance(events, list):
        errors.append(f"{label}: events must be an array")
        return
    for index, event in enumerate(events):
        prefix = f"{label}: events[{index}]"
        if not isinstance(event, dict):
            errors.append(f"{prefix} must be an object")
            continue
        missing = _EVENT_FIELDS - set(event)
        extra = set(event) - _EVENT_FIELDS
        if missing:
            errors.append(f"{prefix} missing fields: {', '.join(sorted(missing))}")
        if extra:
            errors.append(f"{prefix} has unexpected fields: {', '.join(sorted(extra))}")
        if not isinstance(event.get("kind"), str) or not event["kind"].strip():
            errors.append(f"{prefix}.kind must be a non-empty string")
        at_seconds = event.get("atSeconds")
        if not _is_finite_number(at_seconds) or at_seconds < 0:
            errors.append(f"{prefix}.atSeconds must be a finite non-negative number")
        for field in ("actor", "target", "detail"):
            value = event.get(field)
            if value is not None and not isinstance(value, str):
                errors.append(f"{prefix}.{field} must be a string or null")


def _validate_snapshot(
    data: Any, label: str, tol: float = 0.0
) -> tuple[list[str], dict[str, dict[str, Any]]]:
    errors: list[str] = []
    players_by_id: dict[str, dict[str, Any]] = {}
    if not isinstance(data, dict):
        errors.append(f"{label}: snapshot must be a JSON object")
        return errors, players_by_id

    executed, elapsed = _validate_top_level(data, label, errors)
    config = data.get("config")
    _validate_config(config, label, errors)
    players = data.get("players")
    players_by_id = _validate_players(players, label, errors)
    _check_cross_field_invariants(
        config, players, executed, elapsed, label, errors, tol
    )
    if data.get("events") is not None:
        _validate_events(data["events"], label, errors)
    return errors, players_by_id


def compare_snapshots(py_data: Any, cs_data: Any, tol: float = 1e-6) -> list[str]:
    if not _is_finite_number(tol) or tol < 0:
        return ["Comparator tolerance must be a finite non-negative number"]
    errors, py_players = _validate_snapshot(py_data, "python", tol=tol)
    cs_errors, cs_players = _validate_snapshot(cs_data, "csharp", tol=tol)
    errors.extend(cs_errors)
    if errors:
        return errors
    if py_data["outcome"] != cs_data["outcome"]:
        errors.append(
            f"Outcome mismatch: python={py_data['outcome']!r} vs csharp={cs_data['outcome']!r}"
        )
    if py_data["executedSteps"] != cs_data["executedSteps"]:
        errors.append(
            f"Executed steps mismatch: python={py_data['executedSteps']} vs csharp={cs_data['executedSteps']}"
        )
    if not math.isclose(
        py_data["elapsedSeconds"], cs_data["elapsedSeconds"], abs_tol=tol, rel_tol=0.0
    ):
        errors.append(
            f"Elapsed time mismatch: python={py_data['elapsedSeconds']} vs csharp={cs_data['elapsedSeconds']} (tol={tol})"
        )
    for field in sorted(_REQUIRED_CONFIG_FIELDS):
        pv, cv = py_data["config"][field], cs_data["config"][field]
        if field in _CONFIG_INTEGER_FIELDS:
            if pv != cv:
                errors.append(
                    f"Config {field} mismatch: python={pv!r} vs csharp={cv!r}"
                )
        elif not math.isclose(float(pv), float(cv), abs_tol=tol, rel_tol=0.0):
            errors.append(
                f"Config {field} mismatch: python={pv!r} vs csharp={cv!r} (tol={tol})"
            )
    if set(py_players) != set(cs_players):
        errors.append(
            f"Player ID set mismatch: python={sorted(py_players)} vs csharp={sorted(cs_players)}"
        )
        return errors
    for pid in sorted(py_players):
        pp, cp = py_players[pid], cs_players[pid]
        if pp.get("state") != cp.get("state"):
            errors.append(
                f"{pid} state mismatch: {pp.get('state')!r} vs {cp.get('state')!r}"
            )
        if pp.get("betrayal") != cp.get("betrayal"):
            errors.append(
                f"{pid} betrayal mismatch: {pp.get('betrayal')!r} vs {cp.get('betrayal')!r}"
            )
        if not math.isclose(
            float(pp["vitality"]), float(cp["vitality"]), abs_tol=tol, rel_tol=0.0
        ):
            errors.append(
                f"{pid} vitality mismatch: {pp['vitality']} vs {cp['vitality']} (tol={tol})"
            )
    _compare_events(py_data.get("events"), cs_data.get("events"), tol, errors)
    return errors


def _compare_events(
    py_events: Any, cs_events: Any, tol: float, errors: list[str]
) -> None:
    if py_events is None and cs_events is None:
        return
    if py_events is None or cs_events is None:
        errors.append(
            "Events presence mismatch: one snapshot has 'events', the other does not"
        )
        return
    if len(py_events) != len(cs_events):
        errors.append(
            f"Event count mismatch: python={len(py_events)} vs csharp={len(cs_events)}"
        )
        return
    for index, (py_event, cs_event) in enumerate(zip(py_events, cs_events)):
        if py_event["kind"] != cs_event["kind"]:
            errors.append(
                f"Event[{index}] kind mismatch: python={py_event['kind']!r} vs csharp={cs_event['kind']!r}"
            )
            return
        if not math.isclose(
            float(py_event["atSeconds"]),
            float(cs_event["atSeconds"]),
            abs_tol=tol,
            rel_tol=0.0,
        ):
            errors.append(
                f"Event[{index}] atSeconds mismatch: python={py_event['atSeconds']} vs "
                f"csharp={cs_event['atSeconds']} (tol={tol})"
            )
            return
        if py_event.get("actor") != cs_event.get("actor"):
            errors.append(
                f"Event[{index}] actor mismatch: python={py_event.get('actor')!r} vs "
                f"csharp={cs_event.get('actor')!r}"
            )
            return
        if py_event.get("target") != cs_event.get("target"):
            errors.append(
                f"Event[{index}] target mismatch: python={py_event.get('target')!r} vs "
                f"csharp={cs_event.get('target')!r}"
            )
            return
    return


def _reject_duplicate_keys(pairs: list[tuple[str, Any]]) -> dict[str, Any]:
    result: dict[str, Any] = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"duplicate JSON object key: {key!r}")
        result[key] = value
    return result


def _reject_nonfinite(token: str) -> None:
    raise ValueError(f"non-standard non-finite JSON number: {token}")


def _parse_json(text: str) -> Any:
    return json.loads(
        text,
        object_pairs_hook=_reject_duplicate_keys,
        parse_constant=_reject_nonfinite,
    )


def _read_json(path: Path) -> Any:
    """Read a repository-controlled fixture path selected from a trusted catalog."""
    return _parse_json(path.read_text(encoding="utf-8"))


def main() -> int:
    parser = argparse.ArgumentParser(
        description="Compare draft Python and C# Domain snapshots."
    )
    parser.add_argument("--tol", type=float, default=1e-6)
    args = parser.parse_args()
    try:
        payload = _parse_json(sys.stdin.read())
        if not isinstance(payload, dict) or set(payload) != {"python", "csharp"}:
            raise ValueError(
                "stdin must contain exactly 'python' and 'csharp' snapshots"
            )
        py_data = payload["python"]
        cs_data = payload["csharp"]
        errors = compare_snapshots(py_data, cs_data, tol=args.tol)
    except (UnicodeError, json.JSONDecodeError, ValueError) as exc:
        print(f"PARITY INPUT ERROR: {exc}", file=sys.stderr)
        return 2
    if errors:
        for error in errors:
            print("PARITY MISMATCH:", error, file=sys.stderr)
        return 1
    print(
        "SNAPSHOTS MATCH: draft comparison passed; this is not approval of the gameplay contract."
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
