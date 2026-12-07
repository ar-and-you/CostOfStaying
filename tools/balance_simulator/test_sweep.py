"""Unit tests for descriptive balance-sweep statistics."""

import unittest

from sweep import summarize_rows, wilson_interval


class SweepStatisticsTests(unittest.TestCase):
    def test_wilson_interval_is_bounded_and_contains_observed_rate(self):
        low, high = wilson_interval(7, 10)
        self.assertGreaterEqual(low, 0.0)
        self.assertLessEqual(high, 1.0)
        self.assertLessEqual(low, 0.7)
        self.assertGreaterEqual(high, 0.7)

    def test_wilson_interval_rejects_invalid_counts(self):
        invalid_values = (
            (0, 0, ValueError),
            (4, 3, ValueError),
            (-1, 3, ValueError),
            (1.5, 3, TypeError),
            (True, 3, TypeError),
            (1, True, TypeError),
        )
        for successes, total, error_type in invalid_values:
            with (
                self.subTest(successes=successes, total=total),
                self.assertRaises(error_type),
            ):
                wilson_interval(successes, total)

    def test_wilson_interval_rejects_invalid_z_values(self):
        invalid_values = (
            (-1, ValueError),
            (float("nan"), ValueError),
            (float("inf"), ValueError),
            (float("-inf"), ValueError),
            (True, TypeError),
            ("1.96", TypeError),
        )
        for z, error_type in invalid_values:
            with self.subTest(z=z), self.assertRaises(error_type):
                wilson_interval(1, 3, z=z)

    def test_zero_z_returns_observed_proportion(self):
        self.assertEqual(wilson_interval(1, 4, z=0), (0.25, 0.25))

    def test_wilson_interval_has_exact_probability_bounds_at_extremes(self):
        zero_low, zero_high = wilson_interval(0, 10)
        full_low, full_high = wilson_interval(10, 10)

        self.assertEqual(zero_low, 0.0)
        self.assertGreater(zero_high, 0.0)
        self.assertLess(full_low, 1.0)
        self.assertEqual(full_high, 1.0)

    def test_summary_groups_configurations_and_reports_descriptive_statistics(self):
        rows = [
            {
                "decay": 0.1,
                "interval": 20.0,
                "cooldown": 5.0,
                "duration": 10.0,
                "outcome": "A",
                "final_vitality_mean": 80.0,
                "final_vitality_min": 60.0,
                "final_vitality_max": 100.0,
                "total_betrayal": 2,
                "max_player_betrayal": 2,
                "transfers": 2,
                "collapses": 3,
                "alive_count": 3,
                "spirit_count": 1,
            },
            {
                "decay": 0.1,
                "interval": 20.0,
                "cooldown": 5.0,
                "duration": 20.0,
                "outcome": "A",
                "final_vitality_mean": 70.0,
                "final_vitality_min": 50.0,
                "final_vitality_max": 90.0,
                "total_betrayal": 1,
                "max_player_betrayal": 1,
                "transfers": 1,
                "collapses": 2,
                "alive_count": 2,
                "spirit_count": 2,
            },
            {
                "decay": 0.1,
                "interval": 20.0,
                "cooldown": 5.0,
                "duration": 30.0,
                "outcome": "B",
                "final_vitality_mean": 50.0,
                "final_vitality_min": 0.0,
                "final_vitality_max": 100.0,
                "total_betrayal": 0,
                "max_player_betrayal": 0,
                "transfers": 0,
                "collapses": 4,
                "alive_count": 1,
                "spirit_count": 3,
            },
            {
                "decay": 0.2,
                "interval": 15.0,
                "cooldown": 3.0,
                "duration": 8.0,
                "outcome": "B",
                "final_vitality_mean": 90.0,
                "final_vitality_min": 80.0,
                "final_vitality_max": 100.0,
                "total_betrayal": 3,
                "max_player_betrayal": 2,
                "transfers": 3,
                "collapses": 1,
                "alive_count": 4,
                "spirit_count": 0,
            },
        ]

        summaries = summarize_rows(rows)

        first = summaries[(0.1, 20.0, 5.0)]
        self.assertEqual(first["runs"], 3)
        self.assertEqual(first["duration_mean"], 20.0)
        self.assertEqual(first["duration_median"], 20.0)
        self.assertAlmostEqual(first["duration_stdev"], 10.0)
        self.assertEqual(
            first["outcome_counts"],
            {
                "A": 2,
                "B": 1,
                "CollectiveSurrender": 0,
                "Draw": 0,
                "LastSurvivor": 0,
                "MutualCollapse": 0,
                "TimeLimit": 0,
            },
        )
        zero_low, zero_high = wilson_interval(
            first["outcome_counts"]["CollectiveSurrender"], first["runs"]
        )
        self.assertEqual(zero_low, 0.0)
        self.assertGreater(zero_high, 0.0)
        self.assertAlmostEqual(first["final_vitality_mean"], 200.0 / 3.0)
        self.assertEqual(first["final_vitality_median"], 70.0)
        self.assertAlmostEqual(first["final_vitality_min_mean"], 110.0 / 3.0)
        self.assertAlmostEqual(first["final_vitality_max_mean"], 290.0 / 3.0)
        self.assertEqual(first["total_betrayal_mean"], 1.0)
        self.assertEqual(first["total_betrayal_median"], 1)
        self.assertEqual(first["max_player_betrayal_mean"], 1.0)
        self.assertEqual(first["transfers_mean"], 1.0)
        self.assertEqual(first["collapses_mean"], 3.0)
        self.assertEqual(first["alive_count_mean"], 2.0)
        self.assertEqual(first["spirit_count_mean"], 2.0)

        second = summaries[(0.2, 15.0, 3.0)]
        self.assertEqual(second["runs"], 1)
        self.assertEqual(second["duration_stdev"], 0.0)

    def test_summary_rejects_missing_or_non_string_outcome_labels(self):
        row = {
            "decay": 0.1,
            "interval": 20.0,
            "cooldown": 5.0,
            "duration": 10.0,
            "outcome": None,
            "final_vitality_mean": 80.0,
            "final_vitality_min": 60.0,
            "final_vitality_max": 100.0,
            "total_betrayal": 0,
            "max_player_betrayal": 0,
            "transfers": 0,
            "collapses": 0,
            "alive_count": 4,
            "spirit_count": 0,
        }
        with self.assertRaisesRegex(ValueError, "outcome labels"):
            summarize_rows([row])

    def test_empty_rows_produce_empty_summary(self):
        self.assertEqual(summarize_rows([]), {})


if __name__ == "__main__":
    unittest.main()
