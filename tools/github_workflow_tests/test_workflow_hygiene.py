import ast
import io
import re
import subprocess  # nosec B404
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORKFLOW_DIR = ROOT / ".github" / "workflows"
EXPECTED_WORKFLOWS = {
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
    "brand-asset-verification.yml",
    "transport-benchmark.yml",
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

    def test_reconcile_workflow_is_restricted_to_trusted_main_ref(self):
        workflow = next(
            path for path in self.files if path.name == "reconcile-branches.yml"
        )
        jobs = dict(job_sections(self.contents[workflow]))
        self.assertRegex(
            jobs["reconcile"],
            r"(?m)^    if: \$\{\{ github\.ref == 'refs/heads/main' \}\}$",
        )
        checkout = re.search(
            r"(?ms)^      - name: Check out repository\n"
            r"(?P<block>.*?)(?=^      - name:|\Z)",
            jobs["reconcile"],
        )
        self.assertIsNotNone(checkout)
        self.assertRegex(checkout.group("block"), r"(?m)^          ref: main$")

    def test_python_quality_runs_when_its_workflow_changes(self):
        workflow = next(
            path for path in self.files if path.name == "python-quality.yml"
        )
        text = self.contents[workflow]
        self.assertIn("push:", text)
        push_section = text.split("push:", 1)[1].split("pull_request:", 1)[0]
        self.assertIn("paths:", push_section)
        self.assertIn(
            ".github/workflows/python-quality.yml",
            push_section,
            "The push path filter must include the workflow itself.",
        )
        pr_section = text.split("pull_request:", 1)[1].split("workflow_dispatch:", 1)[0]
        self.assertNotIn(
            "paths:",
            pr_section,
            "Ruff is a required status check: the pull_request trigger must be "
            "unconditional so the check reports on every PR, including "
            "non-Python ones that would otherwise block merges forever.",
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

    def test_dependency_update_workflow_jobs_declare_permissions_explicitly(self):
        workflow = next(
            path for path in self.files if path.name == "dependency-updates.yml"
        )
        for job_name, section in job_sections(self.contents[workflow]):
            with self.subTest(job=job_name):
                self.assertRegex(section, r"(?m)^    permissions:\s*$")

    def test_dependency_update_jobs_have_split_permissions(self):
        workflow = next(
            path for path in self.files if path.name == "dependency-updates.yml"
        )
        sections = dict(job_sections(self.contents[workflow]))
        self.assertRegex(
            sections["update-and-test"],
            r"(?m)^    permissions:\s*\n      contents: read\s*$",
        )
        self.assertNotRegex(
            sections["update-and-test"], r"(?m)^\s+(contents|pull-requests):\s*write"
        )
        self.assertRegex(
            sections["publish"],
            r"(?m)^    permissions:\s*\n      actions: read\s*\n      contents: read\s*$",
        )
        self.assertNotRegex(
            sections["publish"], r"(?m)^\s+(contents|pull-requests):\s*write"
        )

    def test_update_job_has_no_write_token_or_remote_credential(self):
        workflow = next(
            path for path in self.files if path.name == "dependency-updates.yml"
        )
        section = dict(job_sections(self.contents[workflow]))["update-and-test"]
        self.assertNotRegex(section, r"(?i)\b(GH_TOKEN|GITHUB_TOKEN)\b")
        self.assertNotIn("git remote set-url", section)
        script = (ROOT / "tools" / "apply_dependency_updates.sh").read_text(
            encoding="utf-8"
        )
        self.assertNotIn("x-access-token:", script)
        self.assertNotIn("git remote set-url", script)

    def test_publisher_does_not_run_updater_or_project_tests(self):
        workflow = next(
            path for path in self.files if path.name == "dependency-updates.yml"
        )
        section = dict(job_sections(self.contents[workflow]))["publish"]
        for forbidden in (
            "dotnet-outdated",
            "--prepare",
            "dotnet test",
            "unittest discover",
        ):
            self.assertNotIn(forbidden, section)
        self.assertIn("--publish", section)

    def test_publisher_uses_same_run_artifact_and_trusted_context(self):
        workflow = next(
            path for path in self.files if path.name == "dependency-updates.yml"
        )
        text = self.contents[workflow]
        self.assertIn("dependency-patch-${{ github.run_id }}", text)
        self.assertIn("GITHUB_WORKFLOW_REF: ${{ github.workflow_ref }}", text)
        self.assertIn("GITHUB_SHA: ${{ github.sha }}", text)
        self.assertIn("retention-days: 1", text)
        self.assertIn("needs: update-and-test", text)
        self.assertIn("if: inputs.open_pr == true", text)

    def test_publisher_uses_scoped_github_app_token_not_github_token(self):
        workflow = next(
            path for path in self.files if path.name == "dependency-updates.yml"
        )
        text = self.contents[workflow]
        self.assertRegex(
            text,
            r"uses: actions/create-github-app-token@[0-9a-f]{40} # v\d+\.\d+\.\d+",
        )
        self.assertIn("vars.DEPENDENCY_BOT_APP_CLIENT_ID", text)
        self.assertIn("secrets.DEPENDENCY_BOT_APP_PRIVATE_KEY", text)
        self.assertIn("steps.app-token.outputs.token", text)
        self.assertNotIn("GH_TOKEN: ${{ github.token }}", text)
        self.assertIn("permission-contents: write", text)
        self.assertIn("permission-pull-requests: write", text)
        publish_prepare = text.index(
            "bash tools/apply_dependency_updates.sh --publish-prepare"
        )
        app_token = text.index("uses: actions/create-github-app-token@")
        publish_commit = text.index(
            "bash tools/apply_dependency_updates.sh --publish", app_token
        )
        self.assertLess(publish_prepare, app_token)
        self.assertLess(app_token, publish_commit)
        self.assertLess(
            text.index("Validate and apply patch without write credentials"),
            app_token,
        )

    def test_publisher_does_not_execute_artifact_scripts_or_merge(self):
        workflow = next(
            path for path in self.files if path.name == "dependency-updates.yml"
        )
        section = dict(job_sections(self.contents[workflow]))["publish"]
        self.assertIn("bash tools/apply_dependency_updates.sh", section)
        self.assertNotIn("bash $RUNNER_TEMP", section)
        self.assertNotIn("git merge", section)
        self.assertNotIn("gh pr merge", section)
        script = (ROOT / "tools" / "apply_dependency_updates.sh").read_text(
            encoding="utf-8"
        )
        self.assertIn('"git", "apply", "--check"', script)
        self.assertIn("validate_manifest", script)
        self.assertIn("gh pr create --repo", script)
        self.assertIn("git config --local user.name", script)
        self.assertIn("git config --local user.email", script)
        self.assertIn("GITHUB_APP_SLUG", script)
        self.assertIn("--publish-prepare", script)
        self.assertNotIn("gh pr merge", script)

    def test_validator_checks_hash_and_allowlist_before_apply(self):
        validator = (ROOT / "tools" / "validate_dependency_patch.py").read_text(
            encoding="utf-8"
        )
        script = (ROOT / "tools" / "apply_dependency_updates.sh").read_text(
            encoding="utf-8"
        )
        self.assertIn("verify_patch_hash", validator)
        self.assertIn("reject_out_of_allowlist", validator)
        self.assertIn("build_allowlist", validator)
        self.assertLess(
            script.index("validate_manifest"),
            script.index('"git", "apply", "--check"'),
        )

    def test_dependency_patch_validator_unit_suite_runs_in_ci(self):
        suite = unittest.defaultTestLoader.discover(
            str(ROOT / "tools" / "tests"),
            pattern="test_validate_dependency_patch.py",
            top_level_dir=str(ROOT),
        )
        output = io.StringIO()
        result = unittest.TextTestRunner(stream=output).run(suite)
        self.assertTrue(result.wasSuccessful(), output.getvalue())

    def test_publisher_script_and_embedded_python_are_syntactically_valid(self):
        script_path = ROOT / "tools" / "apply_dependency_updates.sh"
        script = script_path.read_text(encoding="utf-8")
        subprocess.run(["bash", "-n", str(script_path)], check=True)  # nosec B603 B607
        marker = "python3 - <<'PY'\n"
        self.assertIn(marker, script)
        publisher_python = script.split(marker, 1)[1].split("\nPY", 1)[0]
        ast.parse(publisher_python)


if __name__ == "__main__":
    unittest.main()
