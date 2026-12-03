import json
import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
WORKFLOW_DIR = ROOT / ".github" / "workflows"
EXPECTED_WORKFLOWS = {
    "ci.yml",
    "core-ci.yml",
    "docs-governance.yml",
    "opencode-review.yml",
}
SHA_PIN = re.compile(r"^[^@\s]+@([0-9a-f]{40})$")


def workflow_files():
    return sorted(
        path for path in WORKFLOW_DIR.glob("*.yml")
        if path.name != ".gitkeep"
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
    for line in lines[jobs_index + 1:]:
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
                self.assertIsNotNone(match, "Explicit top-level permissions are required.")
                entries = re.findall(
                    r"(?m)^  ([A-Za-z0-9_-]+):\s*([A-Za-z]+)\s*$",
                    match.group("body"),
                )
                self.assertEqual(entries, [("contents", "read")])

    def test_external_actions_are_pinned_to_full_commit_shas(self):
        for path, text in self.contents.items():
            references = re.findall(r"(?m)^\s*uses:\s*([^\s#]+)", text)
            with self.subTest(workflow=path.name):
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
            starts = [i for i, line in enumerate(lines) if re.match(r"^      - name:", line)]
            with self.subTest(workflow=path.name):
                checkout_count = 0
                for position, start in enumerate(starts):
                    end = starts[position + 1] if position + 1 < len(starts) else len(lines)
                    block = "\n".join(lines[start:end])
                    if re.search(r"(?m)^\s+uses:\s*actions/checkout@", block):
                        checkout_count += 1
                        self.assertRegex(
                            block,
                            r"(?m)^\s+persist-credentials:\s*false\s*$",
                            "Every checkout step must disable persisted credentials.",
                        )
                self.assertGreater(checkout_count, 0, "Expected an explicit checkout step.")

    def test_opencode_agent_is_read_only_and_default_deny(self):
        config = json.loads((ROOT / "opencode.json").read_text(encoding="utf-8"))
        rules = config["agents"]["reviewer"]["permissions"]
        self.assertEqual(rules[0], {"action": "*", "resource": "*", "effect": "deny"})
        allowed = {(rule["action"], rule["effect"]) for rule in rules}
        for action in ("read", "glob", "grep", "list"):
            self.assertIn((action, "allow"), allowed)
        self.assertIn(
            ("external_directory", "deny"),
            {(rule["action"], rule["effect"]) for rule in rules},
        )
        self.assertTrue(
            any(
                rule["action"] == "read"
                and rule["resource"] in (".env", ".env.*", "**/.env", "**/.env.*")
                and rule["effect"] == "deny"
                for rule in rules
            )
        )
        self.assertEqual(config["agents"]["reviewer"]["mode"], "primary")

    def test_opencode_review_requires_manual_public_data_approval(self):
        text = (WORKFLOW_DIR / "opencode-review.yml").read_text(encoding="utf-8")
        self.assertIn("workflow_dispatch:", text)
        self.assertIn("approve_public_source_sharing:", text)
        self.assertIn("inputs.approve_public_source_sharing == true", text)
        self.assertIn("refs/heads/automation/opencode-readonly-review", text)
        self.assertNotRegex(text, r"(?m)^  (push|pull_request):")
        self.assertIn("@2.4.4", text)

    def test_untrusted_privileged_triggers_are_not_introduced_silently(self):
        for path, text in self.contents.items():
            with self.subTest(workflow=path.name):
                self.assertNotRegex(
                    text,
                    r"(?m)^  (pull_request_target|workflow_run):",
                    "Privileged triggers require a separate security review.",
                )


if __name__ == "__main__":
    unittest.main()
