import hashlib
import json
import os
import shutil
import subprocess  # nosec B404
import tempfile
import unittest
from pathlib import Path

from tools.validate_dependency_patch import (
    MAX_FILES,
    MAX_PATCH_BYTES,
    PatchValidationError,
    build_allowlist,
    create_artifact,
    extract_patch_files,
    is_literal_nuget_version,
    reject_binary_files,
    reject_deletes_and_renames,
    reject_out_of_allowlist,
    safe_repo_path,
    validate_manifest,
    validate_msbuild_dependency_only,
    verify_applied_files,
    verify_patch_hash,
)


class DependencyPatchValidatorTests(unittest.TestCase):
    def test_literal_nuget_version_accepts_numeric_versions_and_metadata(self):
        for version in (
            "2.0",
            "2.0.0",
            "2.0.0.1",
            "2.0.0-preview.1",
            "2.0.0+build.5",
            "2.0.0-preview.1+build.5",
        ):
            with self.subTest(version=version):
                self.assertTrue(is_literal_nuget_version(version))

    def test_literal_nuget_version_rejects_msbuild_expressions_and_invalid_values(self):
        for version in (
            "$(PackageVersion)",
            "$([System.IO.File]::WriteAllText('/tmp/pwned','x'))",
            "2x0x0",
            "2.0.0;Exec",
            "",
        ):
            with self.subTest(version=version):
                self.assertFalse(is_literal_nuget_version(version))

    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.root = Path(self.temp.name)
        self.previous_cwd = Path.cwd()
        self.original_tempdir = tempfile.tempdir
        os.chdir(self.root)
        self.runner_temp = self.root / "runner-temp"
        self.runner_temp.mkdir()
        tempfile.tempdir = str(self.runner_temp)
        subprocess.run(["git", "init", "-q", str(self.root)], check=True)  # nosec B603 B607
        subprocess.run(  # nosec B603 B607
            [
                "git",
                "-C",
                str(self.root),
                "config",
                "user.email",
                "test@example.invalid",
            ],
            check=True,
        )
        subprocess.run(  # nosec B603 B607
            ["git", "-C", str(self.root), "config", "user.name", "Test"], check=True
        )
        (self.root / "src/App").mkdir(parents=True)
        (self.root / "src/App/App.csproj").write_text(
            (
                "<Project><PropertyGroup>"
                "<RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>"
                "</PropertyGroup><ItemGroup>"
                '<PackageReference Include="Example" Version="1.0.0" />'
                "</ItemGroup></Project>"
            ),
            encoding="utf-8",
        )
        (self.root / "Directory.Packages.props").write_text(
            "<Project />", encoding="utf-8"
        )
        subprocess.run(["git", "-C", str(self.root), "add", "."], check=True)  # nosec B603 B607
        subprocess.run(  # nosec B603 B607
            ["git", "-C", str(self.root), "commit", "-qm", "base"], check=True
        )

    def tearDown(self):
        tempfile.tempdir = self.original_tempdir
        os.chdir(self.previous_cwd)
        self.temp.cleanup()

    def write_patch(self, text):
        path = self.root / "patch.diff"
        path.write_text(text, encoding="utf-8")
        return path

    def valid_patch(self, name="src/App/App.csproj"):
        return self.write_patch(
            f"diff --git a/{name} b/{name}\nindex 1111111..2222222 100644\n"
            f"--- a/{name}\n+++ b/{name}\n@@ -1 +1 @@\n-old\n+new\n"
        )

    def test_accepts_csproj_and_directory_packages_props(self):
        test_project = self.root / "tests/App.Tests/App.Tests.csproj"
        test_project.parent.mkdir(parents=True)
        test_project.write_text("<Project />", encoding="utf-8")
        subprocess.run(  # nosec B603 B607
            ["git", "-C", str(self.root), "add", "tests/App.Tests/App.Tests.csproj"],
            check=True,
        )
        allow = build_allowlist()
        self.assertIn("src/App/App.csproj", allow)
        self.assertIn("Directory.Packages.props", allow)
        self.assertIn("tests/App.Tests/App.Tests.csproj", allow)

    def test_lock_file_requires_enabled_setting_and_tracked_file(self):
        lock = self.root / "src/App/packages.lock.json"
        lock.write_text("{}", encoding="utf-8")
        subprocess.run(["git", "-C", str(self.root), "add", str(lock)], check=True)  # nosec B603 B607
        self.assertIn("src/App/packages.lock.json", build_allowlist())

    def test_untracked_lock_file_outside_expected_project_path_is_rejected(self):
        nested = self.root / "src/App/nested"
        nested.mkdir()
        (nested / "packages.lock.json").write_text("{}", encoding="utf-8")
        self.assertNotIn("src/App/nested/packages.lock.json", build_allowlist())

    def test_lock_file_is_rejected_when_disabled(self):
        (self.root / "src/App/App.csproj").write_text("<Project />", encoding="utf-8")
        lock = self.root / "src/App/packages.lock.json"
        lock.write_text("{}", encoding="utf-8")
        subprocess.run(  # nosec B603 B607
            ["git", "-C", str(self.root), "add", "src/App/App.csproj", str(lock)],
            check=True,
        )
        self.assertNotIn("src/App/packages.lock.json", build_allowlist())

    def test_lock_file_in_unexpected_directory_is_rejected(self):
        (self.root / "src/Other").mkdir()
        lock = self.root / "src/Other/packages.lock.json"
        lock.write_text("{}", encoding="utf-8")
        subprocess.run(["git", "-C", str(self.root), "add", str(lock)], check=True)  # nosec B603 B607
        self.assertNotIn("src/Other/packages.lock.json", build_allowlist())

    def test_missing_expected_lock_file_is_allowed_when_enabled(self):
        self.assertIn("src/App/packages.lock.json", build_allowlist())

    def test_generated_expected_lock_file_is_allowed_before_staging(self):
        lock = self.root / "src/App/packages.lock.json"
        lock.write_text('{"version":1}', encoding="utf-8")
        self.assertIn("src/App/packages.lock.json", build_allowlist())

    def test_directory_build_props_can_enable_expected_lock_file(self):
        props = self.root / "Directory.Build.props"
        props.write_text(
            "<Project><PropertyGroup>"
            "<RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>"
            "</PropertyGroup></Project>",
            encoding="utf-8",
        )
        subprocess.run(  # nosec B603 B607
            ["git", "-C", str(self.root), "add", "Directory.Build.props"], check=True
        )
        self.assertIn("src/App/packages.lock.json", build_allowlist())

    def test_directory_packages_props_can_enable_expected_lock_file(self):
        props = self.root / "Directory.Packages.props"
        props.write_text(
            "<Project><PropertyGroup>"
            "<RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>"
            "</PropertyGroup></Project>",
            encoding="utf-8",
        )
        subprocess.run(  # nosec B603 B607
            ["git", "-C", str(self.root), "add", "Directory.Packages.props"], check=True
        )
        self.assertIn("src/App/packages.lock.json", build_allowlist())

    def test_conflicting_false_setting_disables_lock_file(self):
        props = self.root / "Directory.Build.props"
        props.write_text(
            "<Project><PropertyGroup>"
            "<RestorePackagesWithLockFile>false</RestorePackagesWithLockFile>"
            "</PropertyGroup></Project>",
            encoding="utf-8",
        )
        subprocess.run(  # nosec B603 B607
            ["git", "-C", str(self.root), "add", "Directory.Build.props"], check=True
        )
        self.assertNotIn("src/App/packages.lock.json", build_allowlist())

    def test_custom_import_makes_lock_setting_ambiguous(self):
        project = self.root / "src/App/App.csproj"
        project.write_text(
            '<Project><Import Project="custom.props" />'
            "<PropertyGroup><RestorePackagesWithLockFile>true"
            "</RestorePackagesWithLockFile></PropertyGroup></Project>",
            encoding="utf-8",
        )
        subprocess.run(  # nosec B603 B607
            ["git", "-C", str(self.root), "add", "src/App/App.csproj"], check=True
        )
        self.assertNotIn("src/App/packages.lock.json", build_allowlist())

    def test_conditional_lock_setting_is_not_trusted(self):
        (self.root / "src/App/App.csproj").write_text(
            '<Project><PropertyGroup Condition="Release">'
            "<RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>"
            "</PropertyGroup></Project>",
            encoding="utf-8",
        )
        subprocess.run(  # nosec B603 B607
            ["git", "-C", str(self.root), "add", "src/App/App.csproj"], check=True
        )
        self.assertNotIn("src/App/packages.lock.json", build_allowlist())

    def test_create_and_validate_data_only_artifact(self):
        project = self.root / "src/App/App.csproj"
        project.write_text(
            project.read_text(encoding="utf-8").replace(
                'Version="1.0.0"', 'Version="2.0.0"'
            ),
            encoding="utf-8",
        )
        manifest = create_artifact(
            "12345",
            "Tested dependency updates",
            "ar-and-you/CostOfStaying/.github/workflows/dependency-updates.yml@refs/heads/main",
            "a" * 40,
        )
        artifact_dir = self.runner_temp / "dependency-patch"
        artifact_dir.mkdir()
        shutil.copyfile(self.runner_temp / "patch.diff", artifact_dir / "patch.diff")
        shutil.copyfile(
            self.runner_temp / "manifest.json", artifact_dir / "manifest.json"
        )
        files, verified = validate_manifest(
            "12345",
            "Tested dependency updates",
            "ar-and-you/CostOfStaying/.github/workflows/dependency-updates.yml@refs/heads/main",
            "a" * 40,
        )
        self.assertEqual(files, ["src/App/App.csproj"])
        self.assertEqual(verified["patch_sha256"], manifest["patch_sha256"])
        self.assertEqual(
            verified["files"][0]["sha256"],
            hashlib.sha256(project.read_bytes()).hexdigest(),
        )
        patch_path = self.runner_temp / "patch.diff"
        subprocess.run(["git", "reset", "--hard", "HEAD"], check=True)  # nosec B603 B607
        subprocess.run(["git", "apply", "--check", str(patch_path)], check=True)  # nosec B603 B607
        subprocess.run(["git", "apply", str(patch_path)], check=True)  # nosec B603 B607
        verify_applied_files(files, verified)

    def test_accepts_package_version_only_msbuild_change(self):
        project = self.root / "src/App/App.csproj"
        project.write_text(
            project.read_text(encoding="utf-8").replace(
                'Version="1.0.0"', 'Version="2.0.0"'
            ),
            encoding="utf-8",
        )
        validate_msbuild_dependency_only(["src/App/App.csproj"])

    def test_rejects_dtd_declaration_in_msbuild_file(self):
        project = self.root / "src/App/App.csproj"
        project.write_text(
            "<!DOCTYPE Project [<!ENTITY xxe SYSTEM 'file:///etc/passwd'>]>\n"
            "<Project>&xxe;</Project>",
            encoding="utf-8",
        )
        with self.assertRaises(PatchValidationError):
            validate_msbuild_dependency_only(["src/App/App.csproj"])

    def test_rejects_injected_msbuild_target(self):
        project = self.root / "src/App/App.csproj"
        project.write_text(
            project.read_text(encoding="utf-8").replace(
                "</Project>",
                '<Target Name="Injected" BeforeTargets="Build"><Exec Command="touch /tmp/pwned" /></Target></Project>',
            ),
            encoding="utf-8",
        )
        with self.assertRaises(PatchValidationError):
            validate_msbuild_dependency_only(["src/App/App.csproj"])

    def test_rejects_non_version_package_metadata_change(self):
        project = self.root / "src/App/App.csproj"
        project.write_text(
            project.read_text(encoding="utf-8")
            .replace('Version="1.0.0"', 'Version="2.0.0"')
            .replace('Include="Example"', 'Include="OtherPackage"'),
            encoding="utf-8",
        )
        with self.assertRaises(PatchValidationError):
            validate_msbuild_dependency_only(["src/App/App.csproj"])

    def test_rejects_msbuild_expression_in_package_version(self):
        project = self.root / "src/App/App.csproj"
        project.write_text(
            project.read_text(encoding="utf-8").replace(
                'Version="1.0.0"',
                "Version=\"$([System.IO.File]::WriteAllText('/tmp/pwned','x'))\"",
            ),
            encoding="utf-8",
        )
        with self.assertRaises(PatchValidationError):
            validate_msbuild_dependency_only(["src/App/App.csproj"])

    def test_validate_manifest_rejects_context_mismatch(self):
        project = self.root / "src/App/App.csproj"
        project.write_text(
            project.read_text(encoding="utf-8").replace(
                'Version="1.0.0"', 'Version="2.0.0"'
            ),
            encoding="utf-8",
        )
        create_artifact(
            "12345",
            "Tested dependency updates",
            "ar-and-you/CostOfStaying/.github/workflows/dependency-updates.yml@refs/heads/main",
            "a" * 40,
        )
        artifact_dir = self.runner_temp / "dependency-patch"
        artifact_dir.mkdir()
        shutil.copyfile(self.runner_temp / "patch.diff", artifact_dir / "patch.diff")
        data = json.loads(
            (self.runner_temp / "manifest.json").read_text(encoding="utf-8")
        )
        data["workflow_ref"] = "attacker/changed-workflow"
        (artifact_dir / "manifest.json").write_text(json.dumps(data), encoding="utf-8")
        with self.assertRaises(PatchValidationError):
            validate_manifest(
                "12345",
                "Tested dependency updates",
                "ar-and-you/CostOfStaying/.github/workflows/dependency-updates.yml@refs/heads/main",
                "a" * 40,
            )

    def test_rejects_binary_patch(self):
        path = self.write_patch(
            "diff --git a/src/App/App.csproj b/src/App/App.csproj\nGIT binary patch\n"
        )
        with self.assertRaises(PatchValidationError):
            reject_binary_files(path)

    def test_rejects_deletion(self):
        path = self.write_patch(
            "diff --git a/src/App/App.csproj b/src/App/App.csproj\n"
            "deleted file mode 100644\n--- a/src/App/App.csproj\n+++ /dev/null\n"
        )
        with self.assertRaises(PatchValidationError):
            reject_deletes_and_renames(path)

    def test_rejects_rename(self):
        path = self.write_patch(
            "diff --git a/src/App/App.csproj b/src/App/Other.csproj\n"
            "rename from src/App/App.csproj\nrename to src/App/Other.csproj\n"
        )
        with self.assertRaises(PatchValidationError):
            extract_patch_files(path)

    def test_rejects_symlink_escape(self):
        outside = self.root.parent / "outside-project"
        (self.root / "src/App/link").symlink_to(outside, target_is_directory=True)
        with self.assertRaises(PatchValidationError):
            safe_repo_path(self.root, "src/App/link/escape.csproj")

    def test_rejects_path_traversal(self):
        path = self.write_patch(
            "diff --git a/../escape.csproj b/../escape.csproj\n"
            "--- a/../escape.csproj\n+++ b/../escape.csproj\n"
        )
        with self.assertRaises(PatchValidationError):
            extract_patch_files(path)

    def test_rejects_absolute_ambiguous_and_whitespace_paths(self):
        for name in (
            os.path.join(tempfile.gettempdir(), "escape.csproj"),
            "src//App.csproj",
            "src/./App.csproj",
            "src/App File.csproj",
        ):
            with self.subTest(name=name):
                path = self.write_patch(f"diff --git a/{name} b/{name}\n")
                with self.assertRaises(PatchValidationError):
                    extract_patch_files(path)

    def test_rejects_duplicate_paths(self):
        patch = self.valid_patch()
        text = patch.read_text(encoding="utf-8")
        with self.assertRaises(PatchValidationError):
            extract_patch_files(self.write_patch(text + text))

    def test_rejects_malformed_or_mismatched_file_headers(self):
        path = self.write_patch(
            "diff --git a/src/App/App.csproj b/src/App/App.csproj\n"
            "--- a/src/Other.csproj\n+++ b/src/App/App.csproj\n"
        )
        with self.assertRaises(PatchValidationError):
            extract_patch_files(path)

    def test_rejects_out_of_allowlist_and_sensitive_paths(self):
        with self.assertRaises(PatchValidationError):
            reject_out_of_allowlist([".github/workflows/unsafe.yml"], build_allowlist())

    def test_rejects_hash_mismatch(self):
        with self.assertRaises(PatchValidationError):
            verify_patch_hash(self.valid_patch(), "0" * 64)

    def test_rejects_patch_over_one_mib(self):
        with self.assertRaises(PatchValidationError):
            extract_patch_files(self.write_patch("x" * (MAX_PATCH_BYTES + 1)))

    def test_rejects_more_than_fifty_files(self):
        lines = []
        for index in range(MAX_FILES + 1):
            name = f"src/App/File{index}.csproj"
            lines.extend(
                [
                    f"diff --git a/{name} b/{name}",
                    f"--- a/{name}",
                    f"+++ b/{name}",
                ]
            )
        with self.assertRaises(PatchValidationError):
            extract_patch_files(self.write_patch("\n".join(lines) + "\n"))


if __name__ == "__main__":
    unittest.main()
