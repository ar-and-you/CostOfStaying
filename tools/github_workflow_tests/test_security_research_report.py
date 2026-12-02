"""Regression tests for advisory severity normalization."""

import unittest

from tools.security_research_report import advisory_severity, severity_value


class AdvisorySeverityTests(unittest.TestCase):
    def test_named_severity_is_normalized_case_insensitively(self):
        self.assertEqual(severity_value("HIGH"), 3)
        self.assertEqual(severity_value("critical"), 4)

    def test_severity_arrays_are_safe_and_support_nested_labels(self):
        self.assertEqual(
            severity_value([{"severity": "medium"}, {"severity": "critical"}]),
            4,
        )

    def test_database_specific_severity_takes_precedence_over_cvss_vectors(self):
        finding = {
            "severity": [{"type": "CVSS_V3", "score": "CVSS:3.1/AV:N/AC:L"}],
            "database_specific": {"severity": "HIGH"},
        }
        self.assertEqual(advisory_severity(finding), 3)

    def test_missing_or_null_database_specific_metadata_is_safe(self):
        self.assertEqual(
            advisory_severity({"severity": "critical", "database_specific": None}),
            4,
        )
        self.assertEqual(advisory_severity({"database_specific": None}), 0)


if __name__ == "__main__":
    unittest.main()
