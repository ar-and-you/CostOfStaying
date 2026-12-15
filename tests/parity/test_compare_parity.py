from __future__ import annotations

import math
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from compare_parity import compare_snapshots  # noqa: E402


def snapshot() -> dict:
    return {
        "outcome": "LastSurvivor",
        "executedSteps": 250,
        "elapsedSeconds": 25.0,
        "config": {
            "startingVitality": 100.0, "baseDecayPerSecond": 0.1,
            "collapseDecayIncreasePerSecond": 0.02, "collapseIntervalSeconds": 20.0,
            "collapseIntervalThreeAliveSeconds": 15.0, "debuffDurationSeconds": 30.0,
            "debuffDecayBonusPerSecond": 0.03, "transferCooldownSeconds": 5.0,
            "maxActiveDebuffs": 3, "transferRangeMeters": 2.0,
            "voteDurationSeconds": 20.0, "matchTimeLimitSeconds": 1200.0,
            "playerCount": 2, "hintCooldownSeconds": 15.0,
            "stepSeconds": 0.1, "maxSteps": 250,
        },
        "players": [
            {"id": "P0", "state": "Alive", "betrayal": 2, "vitality": 12.5},
            {"id": "P1", "state": "Spirit", "betrayal": 1, "vitality": 0.0},
        ],
    }


class CompareParityTests(unittest.TestCase):
    def test_matching_snapshots_pass_with_numeric_tolerance(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        cs_data["players"][0]["vitality"] += 1e-7
        cs_data["elapsedSeconds"] += 1e-7
        self.assertEqual(compare_snapshots(py_data, cs_data), [])

    def test_reports_outcome_player_config_and_execution_mismatches(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        cs_data["outcome"] = "TimeLimit"
        cs_data["players"][0]["betrayal"] = 3
        cs_data["players"][0]["vitality"] = 10.0
        cs_data["config"]["stepSeconds"] = 0.2
        cs_data["executedSteps"] = 249
        cs_data["elapsedSeconds"] = 49.8
        self.assertEqual(len(compare_snapshots(py_data, cs_data)), 6)

    def test_rejects_duplicate_player_ids(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        py_data["players"].append(dict(py_data["players"][0]))
        self.assertTrue(any("duplicate player id" in e for e in compare_snapshots(py_data, cs_data)))

    def test_rejects_missing_required_fields(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        del py_data["players"][0]["vitality"]
        del cs_data["config"]["playerCount"]
        errors = compare_snapshots(py_data, cs_data)
        self.assertTrue(any("vitality" in e for e in errors))
        self.assertTrue(any("playerCount" in e for e in errors))

    def test_rejects_nonfinite_negative_boolean_and_string_vitality(self) -> None:
        for value in (float("nan"), float("inf"), -1.0, True, "12.0"):
            with self.subTest(value=value):
                py_data, cs_data = snapshot(), snapshot()
                py_data["players"][0]["vitality"] = value
                self.assertTrue(compare_snapshots(py_data, cs_data))

    def test_rejects_boolean_betrayal(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        py_data["players"][0]["betrayal"] = True
        self.assertTrue(any("betrayal" in e for e in compare_snapshots(py_data, cs_data)))

    def test_rejects_nonpositive_step_and_invalid_tolerance(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        py_data["config"]["stepSeconds"] = 0
        self.assertTrue(compare_snapshots(py_data, cs_data))
        self.assertTrue(compare_snapshots(snapshot(), snapshot(), tol=math.nan))

    def test_rejects_player_id_set_mismatch(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        cs_data["players"][1]["id"] = "P9"
        self.assertTrue(any("Player ID set mismatch" in e for e in compare_snapshots(py_data, cs_data)))

    def test_rejects_unexpected_fields_in_contract(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        py_data["players"][0]["debug"] = True
        self.assertTrue(any("unexpected fields" in e for e in compare_snapshots(py_data, cs_data)))

    def test_rejects_missing_execution_metadata(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        del py_data["executedSteps"]
        self.assertTrue(any("executedSteps" in e for e in compare_snapshots(py_data, cs_data)))


    def test_rejects_player_count_that_does_not_match_roster(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        py_data["config"]["playerCount"] = 3
        self.assertTrue(any("playerCount" in e for e in compare_snapshots(py_data, cs_data)))

    def test_rejects_executed_steps_above_maximum(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        py_data["executedSteps"] = 251
        self.assertTrue(any("exceeds config.maxSteps" in e for e in compare_snapshots(py_data, cs_data)))

    def test_rejects_elapsed_time_inconsistent_with_step_count(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        py_data["elapsedSeconds"] = 24.0
        self.assertTrue(any("inconsistent with" in e for e in compare_snapshots(py_data, cs_data)))

    def _event(self) -> dict:
        return {"kind": "PlayerDied", "atSeconds": 25.0, "actor": "P1", "target": None, "detail": None}

    def test_matching_events_pass_in_order(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        py_data["events"] = [self._event(), {"kind": "BetrayalIncreased", "atSeconds": 21.0, "actor": "P0", "target": None, "detail": "betrayal=1"}]
        cs_data["events"] = [self._event(), {"kind": "BetrayalIncreased", "atSeconds": 21.0, "actor": "P0", "target": None, "detail": "other formatting"}]
        self.assertEqual(compare_snapshots(py_data, cs_data), [])

    def test_matching_events_within_tolerance_pass(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        py_data["events"] = [{"kind": "CollapseApplied", "atSeconds": 20.0, "actor": "P0", "target": None, "detail": None}]
        cs_data["events"] = [{"kind": "CollapseApplied", "atSeconds": 20.0 + 5e-7, "actor": "P0", "target": None, "detail": None}]
        self.assertEqual(compare_snapshots(py_data, cs_data), [])

    def test_event_order_is_strict(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        py_data["events"] = [self._event(), {"kind": "BetrayalIncreased", "atSeconds": 21.0, "actor": "P0", "target": None, "detail": None}]
        cs_data["events"] = [{"kind": "BetrayalIncreased", "atSeconds": 21.0, "actor": "P0", "target": None, "detail": None}, self._event()]
        errors = compare_snapshots(py_data, cs_data)
        self.assertTrue(any("Event[0] kind mismatch" in e for e in errors))

    def test_event_actor_mismatch_is_reported(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        py_data["events"] = [self._event()]
        cs_data["events"] = [{"kind": "PlayerDied", "atSeconds": 25.0, "actor": "P2", "target": None, "detail": None}]
        errors = compare_snapshots(py_data, cs_data)
        self.assertTrue(any("Event[0] actor mismatch" in e for e in errors))

    def test_event_at_seconds_mismatch_is_reported(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        py_data["events"] = [self._event()]
        cs_data["events"] = [{"kind": "PlayerDied", "atSeconds": 25.1, "actor": "P1", "target": None, "detail": None}]
        errors = compare_snapshots(py_data, cs_data)
        self.assertTrue(any("Event[0] atSeconds mismatch" in e for e in errors))

    def test_event_count_mismatch_is_reported(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        py_data["events"] = [self._event()]
        cs_data["events"] = [self._event(), self._event()]
        errors = compare_snapshots(py_data, cs_data)
        self.assertTrue(any("Event count mismatch" in e for e in errors))

    def test_event_presence_mismatch_is_reported(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        py_data["events"] = [self._event()]
        errors = compare_snapshots(py_data, cs_data)
        self.assertTrue(any("Events presence mismatch" in e for e in errors))

    def test_events_are_optional(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        self.assertEqual(compare_snapshots(py_data, cs_data), [])

    def test_event_with_unknown_field_is_rejected(self) -> None:
        py_data, cs_data = snapshot(), snapshot()
        event = self._event()
        event["extra"] = "x"
        py_data["events"] = [event]
        cs_data["events"] = [self._event()]
        errors = compare_snapshots(py_data, cs_data)
        self.assertTrue(any("unexpected fields" in e for e in errors))


if __name__ == "__main__":
    unittest.main()
