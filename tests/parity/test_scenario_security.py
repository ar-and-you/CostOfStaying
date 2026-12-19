from __future__ import annotations

import json
import sys
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

REPO_ROOT = Path(__file__).resolve().parents[2]
if str(REPO_ROOT) not in sys.path:
    sys.path.insert(0, str(REPO_ROOT))
if str(Path(__file__).resolve().parent) not in sys.path:
    sys.path.insert(0, str(Path(__file__).resolve().parent))

import run_scenarios

from tools.balance_simulator import export_parity_snapshot as exporter


class ScenarioInputSecurityTests(unittest.TestCase):
    def test_unknown_and_traversal_scenario_ids_are_rejected(self) -> None:
        for scenario_id in (
            "../README",
            "single-transfer/../../README",
            "/etc/passwd",
            "unknown-scenario",
        ):
            with (
                self.subTest(scenario_id=scenario_id),
                self.assertRaisesRegex(ValueError, "unknown checked-in scenario ID"),
            ):
                exporter.load_scenario(scenario_id)

    def test_scenario_catalog_excludes_symlinks(self) -> None:
        with tempfile.TemporaryDirectory() as temp_dir:
            root = Path(temp_dir) / "scenarios"
            root.mkdir()
            outside = Path(temp_dir) / "outside.json"
            outside.write_text('{"name":"outside"}', encoding="utf-8")
            (root / "linked-fixture.json").symlink_to(outside)
            with patch.object(exporter, "PARITY_SCENARIOS_DIR", root):
                self.assertNotIn("linked-fixture", exporter.scenario_catalog())

    def test_golden_catalog_excludes_symlinks(self) -> None:
        with tempfile.TemporaryDirectory() as temp_dir:
            root = Path(temp_dir) / "golden"
            root.mkdir()
            outside = Path(temp_dir) / "outside.json"
            outside.write_text("{}", encoding="utf-8")
            (root / "linked-golden.json").symlink_to(outside)
            self.assertEqual(run_scenarios._json_file_catalog(root), {})

    def test_csharp_runner_uses_fixed_argv_and_stdin(self) -> None:
        scenario_json = '{"name":"single-transfer"}'
        completed = run_scenarios.subprocess.CompletedProcess(
            args=["dotnet"], returncode=0, stdout="{}", stderr=""
        )
        with (
            patch.object(run_scenarios.shutil, "which", return_value=sys.executable),
            patch.object(
                run_scenarios.subprocess, "run", return_value=completed
            ) as subprocess_run,
        ):
            self.assertEqual(run_scenarios._run_csharp_scenario(scenario_json), {})

        args, kwargs = subprocess_run.call_args
        self.assertEqual(
            args[0],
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
        )
        self.assertEqual(kwargs["input"], scenario_json)
        self.assertFalse(kwargs["shell"])
        self.assertEqual(
            kwargs["executable"], str(Path(sys.executable).resolve(strict=True))
        )

    def test_scenario_steps_and_step_seconds_fallbacks_match_python_snapshot(
        self,
    ) -> None:
        scenario_json = {
            "name": "fallback-check",
            "seed": 0,
            "steps": None,
            "stepSeconds": None,
            "preset": "default",
            "configOverrides": {},
            "actions": [],
        }
        with tempfile.TemporaryDirectory() as temp_dir:
            root = Path(temp_dir)
            (root / "fallback-check.json").write_text(
                json.dumps(scenario_json), encoding="utf-8"
            )
            with patch.object(exporter, "PARITY_SCENARIOS_DIR", root):
                scenario = exporter.load_scenario("fallback-check")
                csharp_input = json.loads(
                    run_scenarios._scenario_json("fallback-check", 3, 0.25)
                )
                python_snapshot = exporter.build_scenario_snapshot(
                    scenario, max_steps=3, step_seconds=0.25
                )

        self.assertEqual(csharp_input["steps"], 3)
        self.assertEqual(csharp_input["stepSeconds"], 0.25)
        self.assertEqual(python_snapshot["config"]["maxSteps"], csharp_input["steps"])
        self.assertEqual(
            python_snapshot["config"]["stepSeconds"], csharp_input["stepSeconds"]
        )
        self.assertEqual(python_snapshot["executedSteps"], 3)

    def test_fixture_catalog_has_only_expected_ids(self) -> None:
        self.assertEqual(
            set(exporter.scenario_catalog()),
            {
                "collapse-and-death",
                "debuff-stacking",
                "echo-collection",
                "end-conditions",
                "hint-cooldown",
                "multi-transfer-chain",
                "single-transfer",
                "transfer-rejected",
                "vote-outcome",
            },
        )


if __name__ == "__main__":
    unittest.main()
