"""CLI regression tests for the simulated-playtest harness."""

import pathlib
import subprocess
import sys
import unittest

from run_sessions import build_deterministic_result, canonical_json, sha256_json
from simulate import PRESETS, run_match

SCRIPT = pathlib.Path(__file__).with_name("run_sessions.py")


class RunSessionsCliTests(unittest.TestCase):
    def run_cli(self, session_count):
        return subprocess.run(
            [sys.executable, str(SCRIPT), "--sessions", str(session_count)],
            capture_output=True,
            text=True,
            check=False,
        )

    def test_same_seed_produces_identical_deterministic_result(self):
        config = dict(PRESETS["default"])
        first = build_deterministic_result(
            run_match(config, seed=17), "default", 17, config
        )
        second = build_deterministic_result(
            run_match(config, seed=17), "default", 17, config
        )

        self.assertEqual(first, second)
        self.assertEqual(sha256_json(first), sha256_json(second))
        self.assertNotIn("started_at", first)
        self.assertNotIn("session_id", first)

    def test_seed_is_included_in_result_without_assuming_outcome_changes(self):
        config = dict(PRESETS["default"])
        first = build_deterministic_result(
            run_match(config, seed=17), "default", 17, config
        )
        second = build_deterministic_result(
            run_match(config, seed=18), "default", 18, config
        )

        self.assertEqual(first["preset"], second["preset"])
        self.assertNotEqual(first["seed"], second["seed"])

    def test_configuration_digest_changes_with_configuration(self):
        original = dict(PRESETS["default"])
        modified = dict(original)
        modified["baseDecayPerSecond"] += 0.01
        first = build_deterministic_result(
            run_match(original, seed=17), "default", 17, original
        )
        second = build_deterministic_result(
            run_match(modified, seed=17), "default", 17, modified
        )

        self.assertEqual(first["seed"], second["seed"])
        self.assertNotEqual(first["config_sha256"], second["config_sha256"])

    def test_canonical_json_is_stable_for_nested_payloads(self):
        payload = {"z": 1, "a": {"y": 2, "b": 3}}
        self.assertEqual(
            canonical_json(payload), '{"a":{"b":3,"y":2},"z":1}'
        )

    def test_canonical_json_rejects_non_finite_numbers(self):
        with self.assertRaises(ValueError):
            canonical_json({"invalid": float("nan")})

    def test_rejects_zero_sessions(self):
        result = self.run_cli(0)
        self.assertEqual(result.returncode, 2)
        self.assertIn("--sessions must be a positive integer", result.stderr)

    def test_rejects_negative_sessions(self):
        result = self.run_cli(-1)
        self.assertEqual(result.returncode, 2)
        self.assertIn("--sessions must be a positive integer", result.stderr)


if __name__ == "__main__":
    unittest.main()
