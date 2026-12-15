#!/usr/bin/env python3
"""Run every parity scenario end to end and exit non-zero on ANY mismatch.

For each scenario JSON under contracts/scenarios/ this driver:
1. runs the C# ParityRunner (live),
2. runs the Python snapshot exporter (live),
3. compares live C# against live Python (cross-language parity),
4. compares live C# against the committed golden snapshot (drift detection).

Golden files are never regenerated here. To regenerate them manually, see
tests/parity/README.md.
"""

from __future__ import annotations

import argparse
import subprocess
import sys
import tempfile
from pathlib import Path

PARITY_DIR = Path(__file__).resolve().parent
REPO_ROOT = PARITY_DIR.parents[1]
SCENARIOS_DIR = PARITY_DIR / "contracts" / "scenarios"
GOLDEN_DIR = PARITY_DIR / "golden"
RUNNER_PROJECT = (
    REPO_ROOT / "prototypes" / "CostOfStaying.ParityRunner" / "CostOfStaying.ParityRunner.csproj"
)
EXPORTER = REPO_ROOT / "tools" / "balance_simulator" / "export_parity_snapshot.py"
COMPARATOR = PARITY_DIR / "compare_parity.py"

sys.path.insert(0, str(PARITY_DIR))

from compare_parity import _read_json, compare_snapshots


def _run(command: list[str]) -> str:
    result = subprocess.run(command, capture_output=True, text=True)
    if result.returncode != 0:
        raise RuntimeError(
            f"command failed with exit code {result.returncode}: {' '.join(command)}\n"
            f"{result.stderr[-2000:]}"
        )
    return result.stdout


def _list_scenarios(only: list[str] | None) -> list[str]:
    if only:
        missing = [name for name in only if not (SCENARIOS_DIR / f"{name}.json").exists()]
        if missing:
            raise ValueError(f"unknown scenarios: {', '.join(missing)}")
        return sorted(only)
    return sorted(path.stem for path in SCENARIOS_DIR.glob("*.json"))


def _check_scenario(name: str, tmp_dir: str, steps_args: list[str]) -> list[str]:
    errors: list[str] = []
    scenario_path = SCENARIOS_DIR / f"{name}.json"
    csharp_path = Path(tmp_dir) / f"{name}.csharp.json"
    python_path = Path(tmp_dir) / f"{name}.python.json"

    csharp_out = _run(
        [
            "dotnet",
            "run",
            "--project",
            str(RUNNER_PROJECT),
            "--configuration",
            "Release",
            "--",
            *steps_args,
            "--scenario",
            str(scenario_path),
        ]
    )
    csharp_path.write_text(csharp_out, encoding="utf-8")

    python_out = _run(
        [
            sys.executable,
            str(EXPORTER),
            *steps_args,
            "--scenario",
            str(scenario_path),
        ]
    )
    python_path.write_text(python_out, encoding="utf-8")

    live = subprocess.run(
        [
            sys.executable,
            str(COMPARATOR),
            "--python-json",
            str(python_path),
            "--csharp-json",
            str(csharp_path),
        ],
        capture_output=True,
        text=True,
    )
    if live.returncode != 0:
        errors.append("live C# vs Python parity failed:")
        errors.extend(live.stderr.strip().splitlines())

    golden_path = GOLDEN_DIR / f"{name}.json"
    if not golden_path.exists():
        errors.append(f"missing golden snapshot: {golden_path.relative_to(REPO_ROOT)}")
    else:
        golden_errors = compare_snapshots(_read_json(golden_path), _read_json(csharp_path))
        if golden_errors:
            errors.append("live C# vs committed golden failed:")
            errors.extend(f"  {error}" for error in golden_errors)
    return errors


def main() -> int:
    parser = argparse.ArgumentParser(description="Run the full parity scenario suite.")
    parser.add_argument(
        "--steps",
        type=int,
        default=None,
        help="fallback 'steps' for scenarios that omit the field (scenarios are authoritative)",
    )
    parser.add_argument(
        "--step-seconds",
        type=float,
        default=None,
        help="fallback 'stepSeconds' for scenarios that omit the field (scenarios are authoritative)",
    )
    parser.add_argument(
        "--scenario",
        action="append",
        default=None,
        help="run only this scenario (repeatable; default: all)",
    )
    args = parser.parse_args()

    steps_args: list[str] = []
    if args.steps is not None:
        steps_args += ["--steps", str(args.steps)]
    if args.step_seconds is not None:
        steps_args += ["--step-seconds", str(args.step_seconds)]

    try:
        names = _list_scenarios(args.scenario)
    except ValueError as exc:
        print(f"PARITY SUITE ERROR: {exc}", file=sys.stderr)
        return 2

    failures: dict[str, list[str]] = {}
    with tempfile.TemporaryDirectory() as tmp_dir:
        for name in names:
            try:
                errors = _check_scenario(name, tmp_dir, steps_args)
            except RuntimeError as exc:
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
