#!/usr/bin/env bash
set -Eeuo pipefail
ROOT="$(git rev-parse --show-toplevel)"
cd "$ROOT"
usage() {
  cat <<'EOF'
Usage:
  tools/apply_dependency_updates.sh --prepare
  tools/apply_dependency_updates.sh --publish --patch PATH --manifest PATH
--prepare updates NuGet dependencies and runs validation.
--publish validates a data-only patch, applies it on a fresh branch, pushes it, and opens a PR.
EOF
}
MODE=""
PATCH_PATH=""
MANIFEST_PATH=""
while (($#)); do
  case "$1" in
    --prepare|--publish) [[ -z "$MODE" ]] || { echo "Choose exactly one mode." >&2; exit 2; }; MODE="-"${1#--} ;;
    --patch) (($# >= 2)) || { usage >&2; exit 2; }; PATCH_PATH="$2"; shift ;;
    --manifest) (($# >= 2)) || { usage >&2; exit 2; }; MANIFEST_PATH="$2"; shift ;;
    -h|--help) usage; exit 0 ;;
    *) echo "Unknown argument: $1" >&2; usage >&2; exit 2 ;;
  esac
  shift
done
[[ -n "$MODE" ]] || { usage >&2; exit 2; }
if [[ "$MODE" == "-prepare" ]]; then
  if [[ -n "$(git status --porcelain --untracked-files=all)" ]]; then
    echo "Refusing to prepare updates from a dirty checkout." >&2; exit 2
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
[[ -n "$PATCH_PATH" && -n "$MANIFEST_PATH" ]] || { usage >&2; exit 2; }
[[ -f "$PATCH_PATH" && -f "$MANIFEST_PATH" ]] || { echo "Patch or manifest is missing." >&2; exit 2; }
[[ -n "${GH_TOKEN:-}" && -n "${GH_REPO:-}" ]] || { echo "Publisher credentials/context are missing." >&2; exit 2; }
[[ "$GH_REPO" =~ ^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$ ]] || { echo "Invalid repository context." >&2; exit 2; }
[[ "${GITHUB_RUN_ID:-}" =~ ^[0-9]+$ ]] || { echo "Invalid workflow run ID." >&2; exit 2; }
[[ "$(git rev-parse HEAD)" == "${GITHUB_SHA:-}" ]] || { echo "Publisher checkout does not match the trusted source commit." >&2; exit 2; }
if [[ -n "$(git status --porcelain --untracked-files=all)" ]]; then
  echo "Publisher checkout must be clean before applying the artifact." >&2; exit 2
fi
export PATCH_PATH MANIFEST_PATH
python3 - <<'PY'
import os, subprocess, sys
from pathlib import Path
sys.path.insert(0, str(Path.cwd() / "tools"))
from validate_dependency_patch import validate_manifest, verify_applied_files
files, manifest = validate_manifest(
    os.environ["MANIFEST_PATH"], os.environ["PATCH_PATH"], Path.cwd(),
    os.environ["GITHUB_RUN_ID"], os.environ["GITHUB_WORKFLOW"],
    os.environ["GITHUB_WORKFLOW_REF"], os.environ["GITHUB_SHA"],
)
subprocess.run(["git", "apply", "--check", os.environ["PATCH_PATH"]], check=True)
branch = f"security/dependency-update-{os.environ['GITHUB_RUN_ID']}"
subprocess.run(["git", "switch", "--create", branch], check=True)
subprocess.run(["git", "apply", os.environ["PATCH_PATH"]], check=True)
verify_applied_files(Path.cwd(), files, manifest)
subprocess.run(["git", "add", "--", *files], check=True)
subprocess.run(["git", "diff", "--cached", "--check"], check=True)
subprocess.run(["git", "commit", "-m", "chore: update NuGet dependencies"], check=True)
subprocess.run(["gh", "auth", "setup-git"], check=True)
subprocess.run(["git", "push", "--set-upstream", "origin", branch], check=True)
run_url = f"https://github.com/{os.environ['GH_REPO']}/actions/runs/{os.environ['GITHUB_RUN_ID']}"
body = (
    "Automated dependency update. The patch was produced and tested in a separate "
    "read-only job, then verified and applied as data by the publisher job.\n\n"
    f"- Files: {', '.join(files)}\n"
    f"- Patch SHA-256: {manifest['patch_sha256']}\n"
    f"- Validation run: {run_url}\n\n"
    "Review the diff and CI results before merging. No automatic merge is performed."
)
subprocess.run([
    "gh", "pr", "create", "--repo", os.environ["GH_REPO"],
    "--base", "main", "--head", branch,
    "--title", "chore: update NuGet dependencies", "--body", body,
], check=True)
PY
