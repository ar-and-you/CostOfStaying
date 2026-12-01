"""Bounded CI smoke test for the simulated-playtest harness; not a human playtest."""

import csv
import json
import os
import pathlib
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

from run_sessions import revision_metadata, sha256_json

SCRIPT = pathlib.Path(__file__).with_name("run_sessions.py")


def run_simulation(output, seed=17, environment=None):
    env = os.environ.copy()
    if environment:
        env.update(environment)
    return subprocess.run(
        [
            sys.executable,
            str(SCRIPT),
            "--sessions",
            "1",
            "--preset",
            "default",
            "--seed",
            str(seed),
            "--output",
            str(output),
        ],
        capture_output=True,
        text=True,
        check=False,
        timeout=30,
        env=env,
    )


def read_session(output):
    return json.loads(
        next(pathlib.Path(output).glob("session-*.json")).read_text(encoding="utf-8")
    )


def assert_success(test_case, result):
    test_case.assertEqual(
        result.returncode,
        0,
        msg=f"stdout:\n{result.stdout}\nstderr:\n{result.stderr}",
    )


class RunSessionsSmokeTests(unittest.TestCase):
    def test_one_seeded_session_writes_complete_simulation_artifacts(self):
        with tempfile.TemporaryDirectory(prefix="costofstaying-playtest-") as output:
            result = run_simulation(output)
            assert_success(self, result)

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
        with (
            tempfile.TemporaryDirectory(prefix="costofstaying-repeat-a-") as first_dir,
            tempfile.TemporaryDirectory(prefix="costofstaying-repeat-b-") as second_dir,
        ):
            sessions = []
            for output in (first_dir, second_dir):
                result = run_simulation(output)
                assert_success(self, result)
                sessions.append(read_session(output))

        self.assertEqual(sessions[0]["result"], sessions[1]["result"])
        self.assertEqual(sessions[0]["result_sha256"], sessions[1]["result_sha256"])
        self.assertEqual(
            sessions[0]["result_sha256"], sha256_json(sessions[0]["result"])
        )
        self.assertNotEqual(
            sessions[0]["run"]["session_id"], sessions[1]["run"]["session_id"]
        )

    def test_revision_metadata_rejects_invalid_ci_sha(self):
        with tempfile.TemporaryDirectory(prefix="costofstaying-metadata-") as output:
            result = run_simulation(output, environment={"GITHUB_SHA": "not-a-sha"})
            assert_success(self, result)
            metadata = read_session(output)["run"]

        self.assertIsNone(metadata["github_sha"])
        self.assertIsNone(metadata["revision_matches_github_sha"])
        self.assertRegex(metadata["source_commit"], r"^[0-9a-f]{40}$")
        self.assertIsInstance(metadata["working_tree_dirty"], bool)

    def test_revision_metadata_records_matching_ci_sha(self):
        checkout_sha = subprocess.run(
            ["git", "rev-parse", "HEAD"],
            capture_output=True,
            check=True,
            text=True,
        ).stdout.strip()
        with tempfile.TemporaryDirectory(prefix="costofstaying-metadata-") as output:
            result = run_simulation(output, environment={"GITHUB_SHA": checkout_sha})
            assert_success(self, result)
            metadata = read_session(output)["run"]

        self.assertEqual(metadata["source_commit"], checkout_sha)
        self.assertEqual(metadata["github_sha"], checkout_sha)
        self.assertTrue(metadata["revision_matches_github_sha"])

    def test_revision_metadata_handles_unavailable_git_metadata(self):
        with (
            patch.dict(os.environ, {"GITHUB_SHA": "a" * 40}),
            patch("run_sessions.subprocess.run", side_effect=FileNotFoundError),
        ):
            metadata = revision_metadata()

        self.assertIsNone(metadata["source_commit"])
        self.assertEqual(metadata["github_sha"], "a" * 40)
        self.assertIsNone(metadata["revision_matches_github_sha"])
        self.assertIsNone(metadata["working_tree_dirty"])

    def test_revision_metadata_marks_untracked_checkout_dirty(self):
        repository_root = SCRIPT.resolve().parents[2]
        untracked = repository_root / ".playtest-untracked-provenance-test"
        try:
            untracked.write_text("untracked test fixture\n", encoding="utf-8")
            with tempfile.TemporaryDirectory(
                prefix="costofstaying-metadata-"
            ) as output:
                result = run_simulation(output)
                assert_success(self, result)
                metadata = read_session(output)["run"]
            self.assertTrue(metadata["working_tree_dirty"])
        finally:
            untracked.unlink(missing_ok=True)


if __name__ == "__main__":
    unittest.main()
