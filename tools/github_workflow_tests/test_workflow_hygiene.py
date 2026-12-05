import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORKFLOW_DIR = ROOT / ".github" / "workflows"
EXPECTED_WORKFLOWS = {
    "branch-policy.yml",
    "branch-policy.yml",
    "ci.yml",
    "core-ci.yml",
    "dependency-inventory.yml",
    "dependency-updates.yml",
    "docs-governance.yml",
    "reconcile-branches.yml",
    "release-package.yml",
    "security-hardening.yml",
    "python-quality.yml",
    "security-research.yml",
    "playtest-prototype.yml",
    "opencode-review.yml",
    "server-runtime-ci.yml",
}
SHA_PIN = re.compile(r"^[^@\s]+@([0-9a-f]{40})$")
ACTION_FREE_WORKFLOWS = {"branch-policy.yml"}


def workflow_files():
    return sorted(
        path for path in WORKFLOW_DIR.glob("*.yml") if path.name != ".gitkeep"
    )


def job_sections(text):
    lines = text.splitlines()
    try:
        jobs_index = next(i for i, line in enumerate(lines) if line == "jobs:")
    except StopIteration:
        return []

    sections = []
    current_name = None
    current_lines = []
    for line in lines[jobs_index + 1 :]:
        if re.match(r"^\S", line):
            break
        match = re.match(r"^  ([A-Za-z0-9_-]+):\s*$", line)
        if match:
            if current_name is not None:
                sections.append((current_name, "\n".join(current_lines)))
            current_name = match.group(1)
            current_lines = [line]
        elif current_name is not None:
            current_lines.append(line)
    if current_name is not None:
        sections.append((current_name, "\n".join(current_lines)))
    return sections


class WorkflowHygieneTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.files = workflow_files()
        cls.contents = {path: path.read_text(encoding="utf-8") for path in cls.files}

    def test_expected_workflows_are_present(self):
        self.assertEqual(
            {path.name for path in self.files},
            EXPECTED_WORKFLOWS,
            "Update the expected set deliberately when adding/removing a tracked workflow.",
        )

    def test_top_level_permissions_are_read_only(self):
        for path, text in self.contents.items():
            with self.subTest(workflow=path.name):
                match = re.search(
                    r"(?ms)^permissions:\s*\n(?P<body>(?:^[ \t]+[^\n]*\n?)*)",
                    text,
                )
                self.assertIsNotNone(
                    match, "Explicit top-level permissions are required."
                )
                entries = re.findall(
                    r"(?m)^  ([A-Za-z0-9_-]+):\s*([A-Za-z]+)\s*$",
                    match.group("body"),
                )
                self.assertEqual(entries, [("contents", "read")])

    def test_external_actions_are_pinned_to_full_commit_shas(self):
        for path, text in self.contents.items():
            references = re.findall(r"(?m)^\s*uses:\s*([^\s#]+)", text)
            with self.subTest(workflow=path.name):
                if path.name in ACTION_FREE_WORKFLOWS:
                    self.assertFalse(
                        references,
                        "Action-free workflows must not add unnecessary actions.",
                    )
                    continue
                self.assertTrue(references, "Expected at least one action reference.")
                for reference in references:
                    self.assertRegex(
                        reference,
                        SHA_PIN,
                        f"Action must be pinned to a full 40-character SHA: {reference}",
                    )

    def test_every_job_has_a_timeout(self):
        for path, text in self.contents.items():
            sections = job_sections(text)
            with self.subTest(workflow=path.name):
                self.assertTrue(sections, "Workflow must declare at least one job.")
                for job_name, section in sections:
                    self.assertRegex(
                        section,
                        r"(?m)^    timeout-minutes:\s*[1-9][0-9]*\s*$",
                        f"Job {job_name} must have a positive timeout-minutes.",
                    )

    def test_checkout_steps_disable_persisted_credentials(self):
        for path, text in self.contents.items():
            lines = text.splitlines()
            starts = [
                i for i, line in enumerate(lines) if re.match(r"^      - name:", line)
            ]
            with self.subTest(workflow=path.name):
                checkout_count = 0
                for position, start in enumerate(starts):
                    end = (
                        starts[position + 1]
                        if position + 1 < len(starts)
                        else len(lines)
                    )
                    block = "\n".join(lines[start:end])
                    if re.search(r"(?m)^\s+uses:\s*actions/checkout@", block):
                        checkout_count += 1
                        self.assertRegex(
                            block,
                            r"(?m)^\s+persist-credentials:\s*false\s*$",
                            "Every checkout step must disable persisted credentials.",
                        )
                if path.name in ACTION_FREE_WORKFLOWS:
                    self.assertEqual(
                        checkout_count,
                        0,
                        "Action-free workflows must not add an unnecessary checkout.",
                    )
                else:
                    self.assertGreater(
                        checkout_count, 0, "Expected an explicit checkout step."
                    )

    def test_untrusted_privileged_triggers_are_not_introduced_silently(self):
        for path, text in self.contents.items():
            with self.subTest(workflow=path.name):
                self.assertNotRegex(
                    text,
                    r"(?m)^  (pull_request_target|workflow_run):",
                    "Privileged triggers require a separate security review.",
                )

    def test_python_quality_runs_when_its_workflow_changes(self):
        workflow = next(
            path for path in self.files if path.name == "python-quality.yml"
        )
        text = self.contents[workflow]
        self.assertIn('"**.py"', text)
        self.assertGreaterEqual(
            text.count(".github/workflows/python-quality.yml"),
            2,
            "Both push and pull_request path filters must include the workflow itself.",
        )

    def test_gitleaks_action_has_minimal_pull_request_read_scope(self):
        workflow = next(
            path for path in self.files if path.name == "security-hardening.yml"
        )
        sections = dict(job_sections(self.contents[workflow]))
        expected_permissions = (
            "    permissions:\n      contents: read\n      pull-requests: read"
        )
        self.assertIn(
            expected_permissions,
            sections["gitleaks"],
            "The PR-scanning action needs only contents and pull-request read access.",
        )

    def test_gitleaks_has_incremental_and_full_history_scans(self):
        workflow = next(
            path for path in self.files if path.name == "security-hardening.yml"
        )
        sections = dict(job_sections(self.contents[workflow]))
        history = sections["gitleaks-history"]
        self.assertIn("fetch-depth: 0", history)
        self.assertIn("if: github.event_name != 'pull_request'", history)
        self.assertIn('./gitleaks git --log-opts="--all"', history)
        self.assertIn("GITLEAKS_SHA256", history)
        self.assertIn('GITLEAKS_VERSION: "8.30.1"', history)


if __name__ == "__main__":
    unittest.main()
