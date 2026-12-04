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
        for successes, total in ((0, 0), (4, 3), (-1, 3)):
            with self.subTest(successes=successes, total=total), self.assertRaises(
                ValueError
            ):
                wilson_interval(successes, total)

        for successes, total in ((1.5, 3), (True, 3), (1, True)):
            with self.subTest(successes=successes, total=total), self.assertRaises(
                TypeError
            ):
                wilson_interval(successes, total)

    def test_wilson_interval_rejects_invalid_z_values(self):
        for z in (-1, float("nan"), float("inf"), float("-inf")):
            with self.subTest(z=z), self.assertRaises(ValueError):
                wilson_interval(1, 3, z=z)

        for z in (True, "1.96"):
            with self.subTest(z=z), self.assertRaises(TypeError):
                wilson_interval(1, 3, z=z)

    def test_zero_z_returns_observed_proportion(self):
        self.assertEqual(wilson_interval(1, 4, z=0), (0.25, 0.25))

    def test_summary_groups_configurations_and_reports_descriptive_statistics(self):
        rows = [
            {
                "decay": 0.1,
                "interval": 20.0,
                "cooldown": 5.0,
                "duration": 10.0,
                "outcome": "A",
            },
            {
                "decay": 0.1,
                "interval": 20.0,
                "cooldown": 5.0,
                "duration": 20.0,
                "outcome": "A",
            },
            {
                "decay": 0.1,
                "interval": 20.0,
                "cooldown": 5.0,
                "duration": 30.0,
                "outcome": "B",
            },
            {
                "decay": 0.2,
                "interval": 15.0,
                "cooldown": 3.0,
                "duration": 8.0,
                "outcome": "B",
            },
        ]

        summaries = summarize_rows(rows)

        first = summaries[(0.1, 20.0, 5.0)]
        self.assertEqual(first["runs"], 3)
        self.assertEqual(first["duration_mean"], 20.0)
        self.assertEqual(first["duration_median"], 20.0)
        self.assertAlmostEqual(first["duration_stdev"], 10.0)
        self.assertEqual(first["outcome_counts"], {"A": 2, "B": 1})

        second = summaries[(0.2, 15.0, 3.0)]
        self.assertEqual(second["runs"], 1)
        self.assertEqual(second["duration_stdev"], 0.0)

    def test_empty_rows_produce_empty_summary(self):
        self.assertEqual(summarize_rows([]), {})


if __name__ == "__main__":
    unittest.main()
