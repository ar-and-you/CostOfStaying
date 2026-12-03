"""Regression tests for the versioned transport measurement contract."""

import json
import pathlib
import unittest

CONTRACT = pathlib.Path(__file__).with_name("transport_scenario_v1.json")


class TransportContractTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        with CONTRACT.open(encoding="utf-8") as stream:
            cls.contract = json.load(stream)

    def test_contract_has_stable_identity_and_fixed_step_budget(self):
        simulation = self.contract["simulation"]
        self.assertEqual(self.contract["schema_version"], 1)
        self.assertEqual(self.contract["scenario_id"], "authoritative-loopback-v1")
        self.assertEqual(simulation["clock"], "fixed-step")
        self.assertEqual(simulation["tick_hz"], 20)
        self.assertEqual(simulation["duration_seconds"], 120)
        self.assertEqual(simulation["seed"], 1)
        self.assertEqual(simulation["session_sizes"], [2, 4, 8])

    def test_profiles_are_bounded_and_have_unique_ids(self):
        profiles = self.contract["profiles"]
        self.assertEqual(
            [profile["id"] for profile in profiles],
            ["local-baseline", "nominal-mobile", "degraded-mobile"],
        )
        for profile in profiles:
            self.assertGreaterEqual(profile["one_way_latency_ms"], 0)
            self.assertGreaterEqual(profile["jitter_ms"], 0)
            for field in ("packet_loss_rate", "duplicate_rate", "reorder_rate"):
                self.assertGreaterEqual(profile[field], 0)
                self.assertLessEqual(profile[field], 1)
            self.assertGreaterEqual(profile["reconnect_attempts"], 0)

    def test_metrics_have_units_aggregation_and_explicit_budgets(self):
        metrics = self.contract["metrics"]
        ids = {metric["id"] for metric in metrics}
        self.assertEqual(
            ids,
            {
                "command_latency",
                "reconnect_time",
                "packet_loss_observed",
                "messages_sent",
                "memory_peak",
                "command_outcomes",
            },
        )
        for metric in metrics:
            self.assertTrue(metric["unit"])
            self.assertTrue(metric["aggregation"])
            self.assertTrue(metric["budget"])

    def test_metadata_and_invariants_cover_replay_and_trust_boundary(self):
        self.assertEqual(
            set(self.contract["required_metadata"]),
            {
                "source_commit",
                "scenario_id",
                "schema_version",
                "seed",
                "session_size",
                "profile_id",
                "runtime",
                "platform",
                "started_at",
            },
        )
        invariants = " ".join(self.contract["invariants"])
        for required_phrase in (
            "same scenario_id",
            "no state mutation",
            "does not grant client authority",
            "external service",
        ):
            self.assertIn(required_phrase, invariants)


if __name__ == "__main__":
    unittest.main()
