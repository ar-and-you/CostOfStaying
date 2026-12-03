"""Regression tests for advisory severity normalization."""

import unittest

from tools.security_research_report import (
    advisory_severity,
    first_reference_url,
    severity_value,
)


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

    def test_cvss_v3_vectors_are_ranked_by_base_score(self):
        critical = "CVSS:3.1/AV:N/AC:L/PR:N/UI:N/S:U/C:H/I:H/A:H"
        medium = "CVSS:3.1/AV:N/AC:L/PR:N/UI:R/S:U/C:L/I:L/A:N"
        self.assertEqual(severity_value(critical), 4)
        self.assertEqual(severity_value(medium), 2)

    def test_osv_reference_objects_and_empty_lists_are_safe(self):
        self.assertEqual(
            first_reference_url(
                {"references": [{"type": "WEB", "url": "https://example.com/advisory"}]}
            ),
            "https://example.com/advisory",
        )
        self.assertEqual(
            first_reference_url(
                {"references": [], "html_url": "https://example.com/fallback"}
            ),
            "https://example.com/fallback",
        )
        self.assertEqual(first_reference_url({"references": []}), "https://osv.dev/")

    def test_missing_or_null_database_specific_metadata_is_safe(self):
        self.assertEqual(
            advisory_severity({"severity": "critical", "database_specific": None}),
            4,
        )
        self.assertEqual(advisory_severity({"database_specific": None}), 0)


if __name__ == "__main__":
    unittest.main()
