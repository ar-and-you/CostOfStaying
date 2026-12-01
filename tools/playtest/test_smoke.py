#!/usr/bin/env python3
"""Bounded CI smoke test for the simulated-playtest harness; not a human playtest."""

import csv
import json
import pathlib
import subprocess
import sys
import tempfile
import unittest

from run_sessions import sha256_json

SCRIPT = pathlib.Path(__file__).with_name("run_sessions.py")


class RunSessionsSmokeTests(unittest.TestCase):
    def test_one_seeded_session_writes_complete_simulation_artifacts(self):
        with tempfile.TemporaryDirectory(prefix="costofstaying-playtest-") as output:
            result = subprocess.run(
                [
                    sys.executable,
                    str(SCRIPT),
                    "--sessions",
                    "1",
                    "--preset",
                    "default",
                    "--seed",
                    "17",
                    "--output",
                    output,
                ],
                capture_output=True,
                text=True,
                check=False,
                timeout=30,
            )

            self.assertEqual(
                result.returncode,
                0,
                msg=f"stdout:\n{result.stdout}\nstderr:\n{result.stderr}",
            )

            output_dir = pathlib.Path(output)
            session_files = sorted(output_dir.glob("session-*.json"))
            summary_files = sorted(output_dir.glob("summary-*.csv"))
            report_files = sorted(output_dir.glob("report-*.md"))

            self.assertEqual(len(session_files), 1)
            self.assertEqual(len(summary_files), 1)
            self.assertEqual(len(report_files), 1)

            session = json.loads(session_files[0].read_text(encoding="utf-8"))
            result_payload = session["result"]
            self.assertEqual(session["artifact_schema_version"], 1)
            self.assertEqual(result_payload["seed"], 17)
            self.assertEqual(result_payload["preset"], "default")
            self.assertIn("SIMULATED", session["note"])
            self.assertIn("started_at", session["run"])
            self.assertNotIn("started_at", result_payload)
            self.assertEqual(session["result_sha256"], sha256_json(result_payload))

            with summary_files[0].open(encoding="utf-8", newline="") as stream:
                rows = list(csv.DictReader(stream))
            self.assertEqual(len(rows), 1)
            self.assertEqual(rows[0]["seed"], "17")

            report = report_files[0].read_text(encoding="utf-8")
            self.assertIn("SIMULATED runs only", report)
            self.assertIn("Human playtests", report)

    def test_same_seed_runs_have_identical_result_payloads(self):
        with tempfile.TemporaryDirectory(prefix="costofstaying-repeat-a-") as first_dir:
            with tempfile.TemporaryDirectory(
                prefix="costofstaying-repeat-b-"
            ) as second_dir:
                sessions = []
                for output in (first_dir, second_dir):
                    result = subprocess.run(
                        [
                            sys.executable,
                            str(SCRIPT),
                            "--sessions",
                            "1",
                            "--preset",
                            "default",
                            "--seed",
                            "17",
                            "--output",
                            output,
                        ],
                        capture_output=True,
                        text=True,
                        check=False,
                        timeout=30,
                    )
                    self.assertEqual(
                        result.returncode,
                        0,
                        msg=f"stdout:\n{result.stdout}\nstderr:\n{result.stderr}",
                    )
                    session_path = next(pathlib.Path(output).glob("session-*.json"))
                    sessions.append(
                        json.loads(session_path.read_text(encoding="utf-8"))
                    )

        self.assertEqual(sessions[0]["result"], sessions[1]["result"])
        self.assertEqual(sessions[0]["result_sha256"], sessions[1]["result_sha256"])
        self.assertEqual(
            sessions[0]["result_sha256"], sha256_json(sessions[0]["result"])
        )
        self.assertNotEqual(
            sessions[0]["run"]["session_id"], sessions[1]["run"]["session_id"]
        )


if __name__ == "__main__":
    unittest.main()
