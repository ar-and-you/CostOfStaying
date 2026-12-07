"""Validate dependency patches and constrain MSBuild edits to version values."""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import subprocess  # nosec B404
import sys
import tempfile
from pathlib import Path, PurePosixPath
from typing import Any

import defusedxml.ElementTree as SafeET
from defusedxml import DefusedXmlException

MAX_FILES = 50
MAX_PATCH_BYTES = 1024 * 1024
VERSION_SYMBOLS = frozenset(
    "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz-"
)
HEADER = re.compile(r"^diff --git a/(\S+) b/(\S+)$")
SENSITIVE_PARTS = {".git", ".github", ".agents", "docs", "tools"}
SENSITIVE_NAMES = {
    "nuget.config",
    "nuget.config.user",
    "nuget.config.local",
    "global.json",
    "packages.config",
    "project.assets.json",
}


class PatchValidationError(ValueError):
    """A patch violated the dependency publication contract."""


def fail(message: str) -> None:
    raise PatchValidationError(message)


def is_identifier_sequence(value: str) -> bool:
    """Match NuGet prerelease/build identifier runs: [0-9A-Za-z-]+ split by dots."""
    parts = value.split(".")
    return all(
        part and all(symbol in VERSION_SYMBOLS for symbol in part) for part in parts
    )


def is_literal_nuget_version(value: str) -> bool:
    """Reject MSBuild expressions; dependency versions must be literal values."""
    candidate = value.strip()
    numeric_part, plus, build_part = candidate.partition("+")
    if plus and not is_identifier_sequence(build_part):
        return False
    core_part, hyphen, prerelease_part = numeric_part.partition("-")
    if hyphen and not is_identifier_sequence(prerelease_part):
        return False
    core_numbers = core_part.split(".")
    if not 1 <= len(core_numbers) <= 4:
        return False
    return all(
        number.isascii() and number.isdigit() and bool(number)
        for number in core_numbers
    )


def safe_path(value: str) -> str:
    if (
        not value
        or "\x00" in value
        or "\\" in value
        or any(ch.isspace() for ch in value)
    ):
        fail(f"Invalid or ambiguous patch path: {value!r}")
    if value.startswith("/") or re.match(r"^[A-Za-z]:", value):
        fail(f"Absolute patch path is forbidden: {value!r}")
    parts = value.split("/")
    if any(part in {"", ".", ".."} for part in parts):
        fail(f"Path traversal or non-canonical path is forbidden: {value!r}")
    path = PurePosixPath(value)
    if path.is_absolute() or path.as_posix() != value:
        fail(f"Non-canonical patch path is forbidden: {value!r}")
    return value


def safe_repo_path(root: Path, relative: str) -> Path:
    safe_path(relative)
    resolved_root = root.resolve()
    unresolved = resolved_root / PurePosixPath(relative)
    candidate = unresolved.resolve()
    if not candidate.is_relative_to(resolved_root) or candidate != unresolved:
        fail(
            f"Path escapes the trusted repository root or traverses a symlink: {relative}"
        )
    return candidate


def verify_patch_hash(patch_path: str | Path, expected_sha256: str) -> str:
    if not re.fullmatch(r"[0-9a-f]{64}", expected_sha256 or ""):
        fail("Expected patch SHA-256 must be 64 lowercase hexadecimal characters.")
    data = Path(patch_path).read_bytes()
    if len(data) > MAX_PATCH_BYTES:
        fail(f"Patch exceeds the {MAX_PATCH_BYTES}-byte limit.")
    actual = hashlib.sha256(data).hexdigest()
    if actual != expected_sha256:
        fail("Patch SHA-256 does not match the expected value.")
    return actual


def extract_patch_files(patch_path: str | Path) -> list[str]:
    data = Path(patch_path).read_bytes()
    if len(data) > MAX_PATCH_BYTES:
        fail(f"Patch exceeds the {MAX_PATCH_BYTES}-byte limit.")
    try:
        lines = data.decode("utf-8").splitlines()
    except UnicodeDecodeError as exc:
        raise PatchValidationError("Patch must be valid UTF-8 text.") from exc
    starts = [i for i, line in enumerate(lines) if line.startswith("diff --git ")]
    files: list[str] = []
    for index, start in enumerate(starts):
        end = starts[index + 1] if index + 1 < len(starts) else len(lines)
        match = HEADER.fullmatch(lines[start])
        if not match:
            fail(f"Malformed or ambiguous diff header: {lines[start]!r}")
        old_path, new_path = map(safe_path, match.groups())
        if old_path != new_path:
            fail(f"Rename or path change is forbidden: {old_path} -> {new_path}")
        if old_path in files:
            fail(f"Duplicate path in patch: {old_path}")
        block = lines[start + 1 : end]
        old_headers = [
            line[4:].split("\t", 1)[0] for line in block if line.startswith("--- ")
        ]
        new_headers = [
            line[4:].split("\t", 1)[0] for line in block if line.startswith("+++ ")
        ]
        if len(old_headers) != 1 or len(new_headers) != 1:
            fail(f"Missing or duplicate file path headers for {old_path}.")
        expected_old = "a/" + old_path
        expected_new = "b/" + new_path
        if old_headers[0] not in {expected_old, "/dev/null"}:
            fail(f"Patch source path does not match diff header for {old_path}.")
        if new_headers[0] != expected_new:
            fail(f"Patch destination path does not match diff header for {new_path}.")
        if old_headers[0] == "/dev/null" and not any(
            line == "new file mode 100644" for line in block
        ):
            fail("New files must be regular 100644 text files.")
        files.append(old_path)
    if not files:
        fail("Patch contains no recognized file changes.")
    if len(files) > MAX_FILES:
        fail(f"Patch changes {len(files)} files; maximum is {MAX_FILES}.")
    return files


def reject_binary_files(patch_path: str | Path) -> None:
    data = Path(patch_path).read_bytes()
    if b"\x00" in data:
        fail("Binary patch content is forbidden.")
    text = data.decode("utf-8", errors="replace")
    if any(
        line.startswith(("GIT binary patch", "Binary files ", "literal ", "delta "))
        for line in text.splitlines()
    ):
        fail("Binary files are not allowed in dependency patches.")


def reject_deletes_and_renames(patch_path: str | Path) -> None:
    for line in Path(patch_path).read_text(encoding="utf-8").splitlines():
        if line.startswith(
            (
                "rename from ",
                "rename to ",
                "deleted file mode ",
                "old mode ",
                "new mode ",
            )
        ):
            fail("Patch deletions, renames, and mode changes are forbidden.")
        if line == "+++ /dev/null":
            fail("Patch deletions are forbidden.")


def reject_sensitive_paths(files: list[str]) -> None:
    for value in files:
        path = PurePosixPath(safe_path(value))
        parts = {part.lower() for part in path.parts}
        if parts & SENSITIVE_PARTS:
            fail(f"Sensitive or non-dependency path is forbidden: {value}")
        if (
            "tests" in parts
            and path.suffix.lower() != ".csproj"
            and path.name != "Directory.Packages.props"
            and path.name != "packages.lock.json"
        ):
            fail(f"Unexpected test path is forbidden: {value}")
        if path.name.lower() in SENSITIVE_NAMES:
            fail(f"Sensitive configuration or generated file is forbidden: {value}")
        if path.suffix.lower() in {
            ".sh",
            ".py",
            ".yml",
            ".yaml",
            ".dll",
            ".exe",
            ".so",
            ".dylib",
        }:
            fail(f"Executable, workflow, or script path is forbidden: {value}")
        if path.suffix.lower() == ".json" and path.name != "packages.lock.json":
            fail(f"Unrelated JSON file is forbidden: {value}")


def reject_xml_dtd(data: bytes, label: str) -> None:
    """Refuse DTD/entity declarations before parsing untrusted-patch-adjacent XML."""
    lowered = data.lower()
    if b"<!doctype" in lowered or b"<!entity" in lowered:
        fail(f"MSBuild XML must not declare a DTD or entities: {label}")


def parse_msbuild_xml(data: bytes, label: str) -> Any:
    reject_xml_dtd(data, label)
    parser = SafeET.XMLParser(
        forbid_dtd=True,
        forbid_entities=True,
        forbid_external=True,
    )
    try:
        parser.feed(data)
        return parser.close()
    except SafeET.ParseError as exc:
        fail(f"Invalid MSBuild XML in {label}: {exc}")
    except DefusedXmlException as exc:
        fail(f"Unsafe MSBuild XML in {label}: {exc}")


def run_process(
    command: list[str], check: bool = False, **kwargs: Any
) -> subprocess.CompletedProcess[Any]:
    """Run a fixed tool argv without a shell (Bandit B603/B607 reviewed)."""
    return subprocess.run(command, check=check, **kwargs)  # nosec B603 B607


def run_git(*args: str) -> str:
    result = run_process(
        ["git", *args],
        check=False,
        capture_output=True,
        text=True,
    )
    if result.returncode:
        fail(f"git {' '.join(args)} failed: {result.stderr.strip()}")
    return result.stdout


def tracked_files() -> set[str]:
    raw = run_process(["git", "ls-files", "-z"], check=True, capture_output=True).stdout
    return {item.decode("utf-8") for item in raw.split(b"\0") if item}


def collect_lock_config_candidates(project: Path, repo_root: Path) -> list[Path]:
    candidates = [project]
    for name in (
        "Directory.Build.props",
        "Directory.Build.targets",
        "Directory.Packages.props",
    ):
        for parent in project.parents:
            if not parent.is_relative_to(repo_root):
                break
            candidate = parent / name
            if candidate.is_symlink():
                fail(f"MSBuild configuration must not be a symlink: {candidate}")
            if candidate.is_file():
                candidates.append(candidate)
                break
    return candidates


def read_lock_setting(candidate: Path) -> tuple[list[bool], bool]:
    try:
        candidate_bytes = candidate.read_bytes()
    except OSError as exc:
        fail(f"Cannot safely inspect MSBuild file {candidate}: {exc}")
    try:
        reject_xml_dtd(candidate_bytes, str(candidate))
        xml_root = SafeET.fromstring(
            candidate_bytes,
            forbid_dtd=True,
            forbid_entities=True,
            forbid_external=True,
        )
    except SafeET.ParseError as exc:
        fail(f"Cannot safely inspect MSBuild file {candidate}: {exc}")
    except DefusedXmlException as exc:
        fail(f"Cannot safely inspect MSBuild file {candidate}: {exc}")
    values: list[bool] = []
    ambiguous = False
    if xml_root.findall(".//Import") or xml_root.findall(".//ImportGroup"):
        ambiguous = True
    for group in xml_root.findall(".//PropertyGroup"):
        for prop in group.findall("RestorePackagesWithLockFile"):
            if group.get("Condition") is not None or prop.get("Condition") is not None:
                ambiguous = True
                continue
            value = (prop.text or "").strip().lower()
            if value == "true":
                values.append(True)
            elif value == "false":
                values.append(False)
            else:
                ambiguous = True
    return values, ambiguous


def lock_enabled(project: Path, repo_root: Path) -> bool:
    values: list[bool] = []
    ambiguous = False
    for candidate in dict.fromkeys(collect_lock_config_candidates(project, repo_root)):
        candidate_values, candidate_ambiguous = read_lock_setting(candidate)
        values.extend(candidate_values)
        ambiguous = ambiguous or candidate_ambiguous
    return bool(values) and all(values) and not ambiguous


def build_allowlist() -> set[str]:
    root = Path.cwd().resolve()
    tracked = tracked_files()
    allowed = set()
    for name in tracked:
        path = PurePosixPath(name)
        parts = {part.lower() for part in path.parts}
        if parts & SENSITIVE_PARTS:
            continue
        if path.suffix.lower() == ".csproj" or path.name == "Directory.Packages.props":
            safe_repo_path(root, name)
            allowed.add(name)
    for project_name in sorted(
        name for name in tracked if name.lower().endswith(".csproj")
    ):
        project = safe_repo_path(root, project_name)
        if not project.is_file() or not lock_enabled(project, root):
            continue
        expected = (
            PurePosixPath(project_name).parent / "packages.lock.json"
        ).as_posix()
        safe_repo_path(root, expected)
        # Only the project-adjacent expected path is admitted. The prepare job starts
        # from a clean checkout, so an untracked file here can only be the lock file
        # generated by restore; the publisher independently rebuilds this same path
        # allowlist from its clean trusted checkout before applying the patch.
        allowed.add(expected)
    return allowed


def reject_out_of_allowlist(files: list[str], allowlist: set[str]) -> None:
    for value in files:
        path = safe_path(value)
        if path not in allowlist:
            fail(f"Path is outside the trusted dependency allowlist: {path}")


def _local_xml_name(tag: object) -> object:
    if isinstance(tag, str):
        return tag.rsplit("}", 1)[-1]
    return tag


def diff_msbuild_attributes(
    relative_path: str,
    element_name: object,
    old_attrs: dict,
    new_attrs: dict,
) -> int:
    """Count allowed version-only attribute changes and reject anything else."""
    if old_attrs.keys() != new_attrs.keys():
        fail(f"MSBuild attributes were added or removed: {relative_path}")
    allowed = 0
    for key, old_value in old_attrs.items():
        new_value = new_attrs[key]
        if old_value == new_value:
            continue
        attr_name = _local_xml_name(key)
        if (
            element_name in {"PackageReference", "PackageVersion"}
            and attr_name in {"Version", "VersionOverride"}
            and is_literal_nuget_version(new_value)
        ):
            allowed += 1
        else:
            fail(f"Non-version MSBuild attribute changed in {relative_path}: {key}")
    return allowed


def diff_msbuild_text(
    relative_path: str,
    element_name: object,
    parent_name: str | None,
    old_node: Any,
    new_node: Any,
) -> int:
    if old_node.text == new_node.text:
        return 0
    if (
        element_name == "Version"
        and parent_name in {"PackageReference", "PackageVersion"}
        and is_literal_nuget_version(new_node.text or "")
    ):
        return 1
    fail(f"MSBuild content changed outside package versions: {relative_path}")


def validate_msbuild_dependency_only(files: list[str]) -> None:
    """Allow only existing PackageReference/PackageVersion version-value edits."""
    root = Path.cwd().resolve()

    def parse(data: bytes, label: str) -> Any:
        return parse_msbuild_xml(data, label)

    for relative in files:
        path = PurePosixPath(relative)
        if path.suffix.lower() != ".csproj" and path.name != "Directory.Packages.props":
            continue

        target = safe_repo_path(root, relative)
        if not target.is_file():
            fail(f"MSBuild project must already exist: {relative}")
        base = run_process(
            ["git", "show", f"HEAD:{relative}"],
            check=False,
            capture_output=True,
        )
        if base.returncode:
            fail(f"Cannot read trusted base MSBuild file: {relative}")

        before = parse(base.stdout, f"HEAD:{relative}")
        after = parse(target.read_bytes(), relative)
        allowed_changes = 0

        def compare(
            old_node: Any,
            new_node: Any,
            parent_name: str | None = None,
            relative_path: str = relative,
        ) -> None:
            nonlocal allowed_changes
            if old_node.tag != new_node.tag:
                fail(
                    f"MSBuild structure changed outside package versions: {relative_path}"
                )

            element_name = _local_xml_name(old_node.tag)
            allowed_changes += diff_msbuild_attributes(
                relative_path,
                element_name,
                dict(old_node.attrib),
                dict(new_node.attrib),
            )
            allowed_changes += diff_msbuild_text(
                relative_path,
                element_name,
                parent_name,
                old_node,
                new_node,
            )

            if old_node.tail != new_node.tail:
                fail(f"MSBuild formatting or mixed content changed in {relative_path}")

            if len(old_node) != len(new_node):
                fail(f"MSBuild elements were added or removed in {relative_path}")

            for old_child, new_child in zip(old_node, new_node):
                compare(old_child, new_child, str(element_name))

        compare(before, after)
        if allowed_changes == 0:
            fail(f"MSBuild file has no package-version-only change: {relative}")


def sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(65536), b""):
            digest.update(chunk)
    return digest.hexdigest()


def changed_paths() -> list[str]:
    tracked = run_git("diff", "--name-only", "-z", "HEAD").split("\0")
    untracked = (
        run_process(
            [
                "git",
                "ls-files",
                "--others",
                "--exclude-standard",
                "-z",
            ],
            check=True,
            capture_output=True,
        )
        .stdout.decode("utf-8")
        .split("\0")
    )
    return sorted({item for item in tracked + untracked if item})


def create_artifact(
    run_id: str,
    workflow: str,
    workflow_ref: str,
    source_commit: str,
) -> dict:
    root = Path.cwd().resolve()
    temp_dir = Path(tempfile.gettempdir()).resolve()
    patch_out = temp_dir / "patch.diff"
    manifest_out = temp_dir / "manifest.json"
    changed = changed_paths()
    if not changed:
        fail("No dependency changes were produced.")
    allowlist = build_allowlist()
    reject_sensitive_paths(changed)
    reject_out_of_allowlist(changed, allowlist)
    run_process(["git", "add", "--", *changed], check=True)
    patch = run_process(
        ["git", "diff", "--cached", "--binary", "--no-renames"],
        check=True,
        capture_output=True,
    ).stdout
    Path(patch_out).write_bytes(patch)
    reject_binary_files(patch_out)
    reject_deletes_and_renames(patch_out)
    files = extract_patch_files(patch_out)
    reject_sensitive_paths(files)
    reject_out_of_allowlist(files, allowlist)
    validate_msbuild_dependency_only(files)
    entries = []
    total = 0
    for name in files:
        target = safe_repo_path(root, name)
        if not target.is_file() or target.is_symlink():
            fail(f"Changed file is missing or not a regular file: {name}")
        size = target.stat().st_size
        total += size
        entries.append({"path": name, "size": size, "sha256": sha256_file(target)})
    if total > MAX_PATCH_BYTES:
        fail(f"Updated files exceed the {MAX_PATCH_BYTES}-byte total size limit.")
    manifest = {
        "run_id": str(run_id),
        "workflow": workflow,
        "workflow_ref": workflow_ref,
        "source_commit": source_commit,
        "artifact_name": f"dependency-patch-{run_id}",
        "files": entries,
        "patch_sha256": hashlib.sha256(patch).hexdigest(),
        "patch_size": len(patch),
    }
    Path(manifest_out).write_text(
        json.dumps(manifest, indent=2, sort_keys=True) + "\n", encoding="utf-8"
    )
    return manifest


def validate_manifest(
    run_id: str,
    workflow: str,
    workflow_ref: str,
    source_commit: str,
) -> tuple[list[str], dict]:
    temp_dir = Path(tempfile.gettempdir()).resolve() / "dependency-patch"
    manifest_path = temp_dir / "manifest.json"
    patch_path = temp_dir / "patch.diff"
    root = Path.cwd().resolve()
    try:
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        raise PatchValidationError(
            f"Manifest is missing or invalid JSON: {exc}"
        ) from exc
    expected = {
        "run_id": str(run_id),
        "workflow": workflow,
        "workflow_ref": workflow_ref,
        "source_commit": source_commit,
        "artifact_name": f"dependency-patch-{run_id}",
    }
    for key, value in expected.items():
        if manifest.get(key) != value:
            fail(f"Manifest {key} does not match trusted GitHub run context.")
    verify_patch_hash(patch_path, manifest.get("patch_sha256", ""))
    patch_size = Path(patch_path).stat().st_size
    if manifest.get("patch_size") != patch_size:
        fail("Manifest patch size does not match the downloaded patch.")
    reject_binary_files(patch_path)
    reject_deletes_and_renames(patch_path)
    files = extract_patch_files(patch_path)
    reject_sensitive_paths(files)
    reject_out_of_allowlist(files, build_allowlist())
    for name in files:
        safe_repo_path(root, name)
    declared = manifest.get("files")
    if not isinstance(declared, list) or any(
        not isinstance(item, dict) for item in declared
    ):
        fail("Manifest files must be a list of file records.")
    paths = [item.get("path") for item in declared]
    if len(paths) != len(files) or sorted(paths) != sorted(files):
        fail("Manifest file list does not exactly match patch paths.")
    for item in declared:
        if not isinstance(item.get("size"), int) or item["size"] < 0:
            fail("Manifest contains an invalid file size.")
        if not re.fullmatch(r"[0-9a-f]{64}", item.get("sha256", "")):
            fail("Manifest contains an invalid file SHA-256.")
    if sum(item["size"] for item in declared) > MAX_PATCH_BYTES:
        fail("Manifest file sizes exceed the total size limit.")
    return files, manifest


def verify_applied_files(files: list[str], manifest: dict) -> None:
    root = Path.cwd().resolve()
    entries = {item["path"]: item for item in manifest["files"]}
    for name in files:
        target = safe_repo_path(root, name)
        if not target.is_file() or target.is_symlink():
            fail(f"Applied file is missing or not regular: {name}")
        if target.stat().st_size != entries[name]["size"]:
            fail(f"Applied file size does not match manifest: {name}")
        if sha256_file(target) != entries[name]["sha256"]:
            fail(f"Applied file SHA-256 does not match manifest: {name}")
    validate_msbuild_dependency_only(files)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)
    create = sub.add_parser("create-artifact")
    for arg in ("run-id", "workflow", "workflow-ref", "source-commit"):
        create.add_argument("--" + arg, required=True)
    args = parser.parse_args()
    try:
        manifest = create_artifact(
            args.run_id,
            args.workflow,
            args.workflow_ref,
            args.source_commit,
        )
        print(f"Created data-only patch manifest for {len(manifest['files'])} files.")
    except (PatchValidationError, OSError) as exc:
        print(f"Dependency patch validation failed: {exc}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
