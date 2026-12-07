#!/usr/bin/env bash
set -Eeuo pipefail
ROOT="$(git rev-parse --show-toplevel)"
cd "$ROOT"

usage() {
  cat <<'EOF'
Usage:
  tools/apply_dependency_updates.sh --prepare
  tools/apply_dependency_updates.sh --publish-prepare
  tools/apply_dependency_updates.sh --publish
--prepare updates NuGet dependencies and runs validation.
--publish-prepare validates and applies the data-only patch without write credentials.
--publish commits and publishes the already-validated patch using a short-lived GitHub App token.
EOF
}

MODE=""
while (($#)); do
  case "$1" in
    --prepare|--publish-prepare|--publish)
      [[ -z "$MODE" ]] || { echo "Choose exactly one mode." >&2; exit 2; }
      MODE="${1#--}"
      ;;
    -h|--help) usage; exit 0 ;;
    *) echo "Unknown argument: $1" >&2; usage >&2; exit 2 ;;
  esac
  shift
done
[[ -n "$MODE" ]] || { usage >&2; exit 2; }

if [[ "$MODE" == "prepare" ]]; then
  if [[ -n "$(git status --porcelain --untracked-files=all)" ]]; then
    echo "Refusing to prepare updates from a dirty checkout." >&2
    exit 2
  fi
  command -v dotnet >/dev/null || { echo ".NET SDK is required." >&2; exit 127; }
  if dotnet tool list --global | awk '$1 == "dotnet-outdated-tool" { found=1 } END { exit !found }'; then
    dotnet tool update --global dotnet-outdated-tool --version 4.9.0
  else
    dotnet tool install --global dotnet-outdated-tool --version 4.9.0
  fi
  export PATH="$HOME/.dotnet/tools:$PATH"
  dotnet-outdated --upgrade
  dotnet restore
  python3 -m unittest discover -s tools/playtest -p 'test_*.py' -v
  python3 -m unittest discover -s tools/github_workflow_tests -p 'test_*.py' -v
  python3 -m unittest discover -s tools/tests -p 'test_*.py' -v
  bash tools/docs_audit.sh
  ruff format --check tools/
  ruff check tools/
  while IFS= read -r -d '' project; do
    dotnet test "$project" --configuration Release
  done < <(find tests -type f -name '*.csproj' -print0 | sort -z)
  git diff --check
  exit 0
fi

[[ "${GITHUB_RUN_ID:-}" =~ ^[0-9]+$ ]] || { echo "Invalid workflow run ID." >&2; exit 2; }
[[ "$(git rev-parse HEAD)" == "${GITHUB_SHA:-}" ]] || {
  echo "Publisher checkout does not match the trusted source commit." >&2
  exit 2
}

if [[ "$MODE" == "publish-prepare" ]]; then
  if [[ -n "$(git status --porcelain --untracked-files=all)" ]]; then
    echo "Publisher checkout must be clean before applying the artifact." >&2
    exit 2
  fi
  python3 - <<'PY'
import os
import subprocess
import sys
import tempfile
from pathlib import Path

sys.path.insert(0, str(Path.cwd() / "tools"))
from validate_dependency_patch import validate_manifest, verify_applied_files

files, manifest = validate_manifest(
    os.environ["GITHUB_RUN_ID"],
    os.environ["GITHUB_WORKFLOW"],
    os.environ["GITHUB_WORKFLOW_REF"],
    os.environ["GITHUB_SHA"],
)
patch_path = Path(tempfile.gettempdir()) / "dependency-patch" / "patch.diff"
subprocess.run(["git", "apply", "--check", str(patch_path)], check=True)
branch = f"security/dependency-update-{os.environ['GITHUB_RUN_ID']}"
subprocess.run(["git", "switch", "--create", branch], check=True)
subprocess.run(["git", "apply", str(patch_path)], check=True)
verify_applied_files(files, manifest)
subprocess.run(["git", "add", "--", *files], check=True)
subprocess.run(["git", "diff", "--cached", "--check"], check=True)

staged = subprocess.run(
    ["git", "diff", "--cached", "--name-only", "-z"],
    check=True,
    capture_output=True,
).stdout.decode("utf-8").split("\0")
staged = sorted(item for item in staged if item)
if staged != sorted(files):
    raise SystemExit("Staged paths do not exactly match the validated manifest.")
if subprocess.run(["git", "diff", "--quiet"]).returncode != 0:
    raise SystemExit("Unexpected unstaged changes remain after patch application.")
if subprocess.run(
    ["git", "ls-files", "--others", "--exclude-standard"],
    check=True,
    capture_output=True,
).stdout:
    raise SystemExit("Unexpected untracked files remain after patch application.")

temp_dir = Path(tempfile.gettempdir())
(temp_dir / "validated-files.txt").write_text("\n".join(files) + "\n", encoding="utf-8")
(temp_dir / "validated-patch-sha256.txt").write_text(
    manifest["patch_sha256"] + "\n", encoding="ascii"
)
print(f"Validated and staged {len(files)} dependency files without write credentials.")
PY
  exit 0
fi

[[ -n "${GH_TOKEN:-}" && -n "${GH_REPO:-}" && -n "${GITHUB_APP_SLUG:-}" ]] || {
  echo "Short-lived GitHub App publisher credentials/context are missing." >&2
  exit 2
}
[[ "$GH_REPO" =~ ^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$ ]] || {
  echo "Invalid repository context." >&2
  exit 2
}
[[ "$GITHUB_APP_SLUG" =~ ^[A-Za-z0-9-]+$ ]] || {
  echo "Invalid GitHub App slug." >&2
  exit 2
}
EXPECTED_BRANCH="security/dependency-update-$GITHUB_RUN_ID"
[[ "$(git branch --show-current)" == "$EXPECTED_BRANCH" ]] || {
  echo "Publisher branch does not match the validated run ID." >&2
  exit 2
}
[[ "$(git rev-parse HEAD)" == "$GITHUB_SHA" ]] || {
  echo "Publisher source commit changed after validation." >&2
  exit 2
}
[[ -f "$TMPDIR/validated-files.txt" && -f "$TMPDIR/validated-patch-sha256.txt" ]] || {
  echo "Validated patch metadata is missing; refusing to publish." >&2
  exit 2
}
if [[ -n "$(git diff --name-only)" ]] || [[ -n "$(git ls-files --others --exclude-standard)" ]]; then
  echo "Unexpected unstaged or untracked changes; refusing to publish." >&2
  exit 2
fi
mapfile -t EXPECTED_FILES < "$TMPDIR/validated-files.txt"
mapfile -t STAGED_FILES < <(git diff --cached --name-only)
if [[ "$(printf '%s\n' "${EXPECTED_FILES[@]}" | sort)" != "$(printf '%s\n' "${STAGED_FILES[@]}" | sort)" ]]; then
  echo "Staged paths differ from the validated manifest; refusing to publish." >&2
  exit 2
fi
git diff --cached --check
BOT_ID="$(gh api "/users/${GITHUB_APP_SLUG}[bot]" --jq .id)"
git config --local user.name "${GITHUB_APP_SLUG}[bot]"
git config --local user.email "${BOT_ID}+${GITHUB_APP_SLUG}[bot]@users.noreply.github.com"
git commit -m "chore: update NuGet dependencies"
gh auth setup-git
git push --set-upstream origin "$EXPECTED_BRANCH"

RUN_URL="https://github.com/$GH_REPO/actions/runs/$GITHUB_RUN_ID"
PATCH_SHA256="$(cat "$TMPDIR/validated-patch-sha256.txt")"
BODY="Automated dependency update. The patch was produced and tested in a separate read-only job, then validated and applied as data before a short-lived publisher token was created.

- Files: ${EXPECTED_FILES[*]}
- Patch SHA-256: $PATCH_SHA256
- Validation run: $RUN_URL

Review the diff and CI results before merging. No automatic merge is performed."
gh pr create --repo "$GH_REPO" --base main --head "$EXPECTED_BRANCH" \
  --title "chore: update NuGet dependencies" --body "$BODY"
