#!/usr/bin/env python3
"""Run the checked-in parity scenarios against C# and Python implementations."""

from __future__ import annotations

import argparse
import json
import math
import re
import shutil

# Required for fixed-argument execution of the repository's trusted .NET runner.
import subprocess  # nosec B404
import sys
from pathlib import Path
from typing import Any

PARITY_DIR = Path(__file__).resolve().parent
REPO_ROOT = PARITY_DIR.parents[1]
GOLDEN_DIR = PARITY_DIR / "golden"
RUNNER_PROJECT = (
    REPO_ROOT
    / "prototypes"
    / "CostOfStaying.ParityRunner"
    / "CostOfStaying.ParityRunner.csproj"
)
MAX_STEPS = 100_000
MAX_STEP_SECONDS = 3_600.0
SCENARIO_ID_RE = re.compile(r"[a-z0-9]+(?:-[a-z0-9]+)*\Z")

if str(REPO_ROOT) not in sys.path:
    sys.path.insert(0, str(REPO_ROOT))
if str(PARITY_DIR) not in sys.path:
    sys.path.insert(0, str(PARITY_DIR))

from compare_parity import _parse_json, _read_json, compare_snapshots

from tools.balance_simulator.export_parity_snapshot import (
    build_scenario_snapshot,
    load_scenario,
    scenario_catalog,
)

SCENARIO_FILES = scenario_catalog()


def _json_file_catalog(directory: Path) -> dict[str, Path]:
    root = directory.resolve(strict=True)
    result: dict[str, Path] = {}
    for candidate in sorted(root.glob("*.json")):
        if candidate.is_symlink() or not SCENARIO_ID_RE.fullmatch(candidate.stem):
            continue
        resolved = candidate.resolve(strict=True)
        if resolved.parent == root and resolved.is_file():
            result[resolved.stem] = resolved
    return result


GOLDEN_FILES = _json_file_catalog(GOLDEN_DIR)


def _positive_steps(value: str) -> int:
    try:
        parsed = int(value)
    except ValueError as exc:
        raise argparse.ArgumentTypeError("steps must be an integer") from exc
    if parsed <= 0 or parsed > MAX_STEPS:
        raise argparse.ArgumentTypeError(f"steps must be between 1 and {MAX_STEPS}")
    return parsed


def _positive_step_seconds(value: str) -> float:
    try:
        parsed = float(value)
    except ValueError as exc:
        raise argparse.ArgumentTypeError("step-seconds must be numeric") from exc
    if not math.isfinite(parsed) or parsed <= 0 or parsed > MAX_STEP_SECONDS:
        raise argparse.ArgumentTypeError(
            f"step-seconds must be finite and between 0 and {MAX_STEP_SECONDS}"
        )
    return parsed


def _list_scenarios(only: list[str] | None) -> list[str]:
    if only:
        missing = [name for name in only if name not in SCENARIO_FILES]
        if missing:
            raise ValueError(f"unknown scenarios: {', '.join(missing)}")
        return sorted(only)
    return sorted(SCENARIO_FILES)


def _run_csharp_scenario(scenario_json: str) -> dict[str, Any]:
    """Run the fixed .NET runner; scenario data travels as JSON, never as argv."""
    dotnet = shutil.which("dotnet")
    if dotnet is None:
        raise RuntimeError("dotnet executable was not found on PATH")
    dotnet_executable = Path(dotnet).resolve(strict=True)
    if not dotnet_executable.is_file():
        raise RuntimeError("resolved dotnet command is not a regular file")
    if not RUNNER_PROJECT.is_file():
        raise RuntimeError("ParityRunner project file was not found")
    try:
        # B607 is suppressed because executable uses the resolved absolute path.
        # All argv entries are constants; scenario JSON is read from stdin.
        result = subprocess.run(  # nosec B603, B607
            [
                "dotnet",
                "run",
                "--project",
                "prototypes/CostOfStaying.ParityRunner/CostOfStaying.ParityRunner.csproj",
                "--configuration",
                "Release",
                "--",
                "--scenario-stdin",
            ],
            input=scenario_json,
            check=False,
            cwd=REPO_ROOT,
            capture_output=True,
            text=True,
            shell=False,
            timeout=180,
            executable=str(dotnet_executable),
        )
    except (OSError, subprocess.TimeoutExpired) as exc:
        raise RuntimeError(f"C# parity runner could not complete: {exc}") from exc
    if result.returncode != 0:
        raise RuntimeError(
            f"C# parity runner failed with exit code {result.returncode}:\n"
            f"{result.stderr[-2000:]}"
        )
    try:
        data = _parse_json(result.stdout)
    except (json.JSONDecodeError, ValueError) as exc:
        raise RuntimeError(f"C# parity runner returned invalid JSON: {exc}") from exc
    if not isinstance(data, dict):
        raise TypeError("C# parity runner output must be a JSON object")
    return data


def _scenario_json(name: str, steps: int | None, step_seconds: float | None) -> str:
    scenario = load_scenario(name)
    effective_steps = (
        scenario["steps"] if scenario["steps"] is not None else (steps or 250)
    )
    effective_step_seconds = (
        scenario["stepSeconds"]
        if scenario["stepSeconds"] is not None
        else (step_seconds if step_seconds is not None else 0.1)
    )
    # Keep the generated child-process input bounded and valid before it is parsed by C#.
    if isinstance(effective_steps, bool) or not isinstance(effective_steps, int):
        raise TypeError("scenario steps must be an integer")
    if effective_steps <= 0 or effective_steps > MAX_STEPS:
        raise ValueError(f"scenario steps must be between 1 and {MAX_STEPS}")
    if (
        isinstance(effective_step_seconds, bool)
        or not isinstance(effective_step_seconds, (int, float))
        or not math.isfinite(effective_step_seconds)
        or effective_step_seconds <= 0
        or effective_step_seconds > MAX_STEP_SECONDS
    ):
        raise ValueError("scenario stepSeconds is outside the permitted finite range")
    scenario["steps"] = effective_steps
    scenario["stepSeconds"] = effective_step_seconds
    return json.dumps(scenario, allow_nan=False)


def _check_scenario(
    name: str, steps: int | None, step_seconds: float | None
) -> list[str]:
    errors: list[str] = []
    scenario = load_scenario(name)
    scenario_json = _scenario_json(name, steps, step_seconds)
    csharp_data = _run_csharp_scenario(scenario_json)
    python_data = build_scenario_snapshot(scenario, steps, step_seconds)

    live_errors = compare_snapshots(python_data, csharp_data)
    if live_errors:
        errors.append("live C# vs Python parity failed:")
        errors.extend(f"  {error}" for error in live_errors)

    golden_path = GOLDEN_FILES.get(name)
    if golden_path is None:
        errors.append(f"missing golden snapshot: tests/parity/golden/{name}.json")
    else:
        golden_errors = compare_snapshots(_read_json(golden_path), csharp_data)
        if golden_errors:
            errors.append("live C# vs committed golden failed:")
            errors.extend(f"  {error}" for error in golden_errors)
    return errors


def main() -> int:
    parser = argparse.ArgumentParser(description="Run the full parity scenario suite.")
    parser.add_argument(
        "--steps",
        type=_positive_steps,
        default=None,
        help="fallback steps for checked-in scenarios that omit the field",
    )
    parser.add_argument(
        "--step-seconds",
        type=_positive_step_seconds,
        default=None,
        help="fallback step duration for checked-in scenarios that omit the field",
    )
    parser.add_argument(
        "--scenario",
        action="append",
        choices=sorted(SCENARIO_FILES),
        default=None,
        help="checked-in scenario ID (repeatable; default: all)",
    )
    args = parser.parse_args()

    try:
        names = _list_scenarios(args.scenario)
    except ValueError as exc:
        print(f"PARITY SUITE ERROR: {exc}", file=sys.stderr)
        return 2

    failures: dict[str, list[str]] = {}
    for name in names:
        try:
            errors = _check_scenario(name, args.steps, args.step_seconds)
        except (
            OSError,
            UnicodeError,
            json.JSONDecodeError,
            TypeError,
            ValueError,
            RuntimeError,
        ) as exc:
            errors = [str(exc)]
        if errors:
            failures[name] = errors
        else:
            print(f"PASS {name}")

    for name, errors in failures.items():
        print(f"FAIL {name}", file=sys.stderr)
        for error in errors:
            print(f"  {error}", file=sys.stderr)

    total = len(names)
    passed = total - len(failures)
    print(f"{passed}/{total} scenarios passed")
    return 1 if failures else 0


if __name__ == "__main__":
    raise SystemExit(main())
