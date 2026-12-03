#!/usr/bin/env bash
# Apply safe dependency updates on an isolated branch, then test before committing.
# No direct main changes, force push, or automatic merge.
set -Eeuo pipefail

ROOT="$(git rev-parse --show-toplevel)"
cd "$ROOT"
BASE_SHA="$(git rev-parse HEAD)"
STAMP="$(date -u +%Y%m%dT%H%M%SZ)"
BACKUP_BRANCH="deps/backup-$STAMP"
UPDATE_BRANCH="deps/automated-update-$STAMP"
APPLY=false
PUSH=false
OPEN_PR=false
DOTNET_OUTDATED=false

usage() {
  cat <<'EOF'
Usage: tools/apply_dependency_updates.sh [options]

Options:
  --apply          Apply updates on a new isolated branch.
  --dotnet         Install/use official dotnet-outdated-tool and upgrade NuGet.
  --push           Push the update branch after tests pass.
  --open-pr        Push and create a PR to main (implies --push).
  --no-tests       Do not run the validation suite (not recommended).
  -h, --help       Show help.

The default is a read-only plan. Updates are never applied to main. If tests
fail, no update commit is created and the branch is left for inspection.
EOF
}

RUN_TESTS=true
while (($#)); do
  case "$1" in
    --apply) APPLY=true ;;
    --dotnet) DOTNET_OUTDATED=true ;;
    --push) PUSH=true ;;
    --open-pr) OPEN_PR=true; PUSH=true; APPLY=true ;;
    --no-tests) RUN_TESTS=false ;;
    -h|--help) usage; exit 0 ;;
    *) echo "Unknown argument: $1" >&2; usage >&2; exit 2 ;;
  esac
  shift
done

if [[ -n "$(git status --porcelain --untracked-files=all)" ]]; then
  echo "Refusing to start: working tree or index is not clean." >&2
  exit 2
fi

if [[ "$OPEN_PR" == true ]]; then
  command -v gh >/dev/null || { echo "gh CLI is required for --open-pr" >&2; exit 127; }
  if [[ "$RUN_TESTS" != true ]]; then
    echo "--open-pr cannot be combined with --no-tests; refusing to publish an unvalidated update." >&2
    exit 2
  fi
fi

if [[ "$APPLY" != true ]]; then
  cat <<EOF
Read-only plan:
- base: $BASE_SHA
- backup branch: $BACKUP_BRANCH
- update branch: $UPDATE_BRANCH
- source: official NuGet dotnet-outdated tool (when --dotnet is supplied)
- tests: $RUN_TESTS
Use --apply --dotnet to create an isolated update branch and apply NuGet updates.
EOF
  exit 0
fi

git branch "$BACKUP_BRANCH" "$BASE_SHA"
git switch --create "$UPDATE_BRANCH" "$BASE_SHA"

if [[ "$DOTNET_OUTDATED" == true ]]; then
  if ! command -v dotnet >/dev/null; then
    echo "dotnet is not installed; NuGet updates cannot be applied in this environment." >&2
    echo "Backup branch preserved: $BACKUP_BRANCH"
    exit 4
  fi
  if dotnet tool list --global | awk '$1 == "dotnet-outdated-tool" { found=1 } END { exit !found }'; then
    dotnet tool update --global dotnet-outdated-tool --version 4.9.0
  else
    dotnet tool install --global dotnet-outdated-tool --version 4.9.0
  fi
  export PATH="$HOME/.dotnet/tools:$PATH"
  dotnet-outdated --upgrade
  dotnet restore
fi

if command -v ruff >/dev/null && [[ -d tools ]]; then
  ruff format tools/
  ruff check tools/ --fix
fi

git diff --check

if [[ "$RUN_TESTS" == true ]]; then
  python3 -m unittest discover -s tools/playtest -p 'test_*.py'
  python3 -m unittest discover -s tools/github_workflow_tests -p 'test_*.py'
  bash tools/docs_audit.sh
  if command -v ruff >/dev/null; then
    ruff format --check tools/
    ruff check tools/
  fi
  if command -v dotnet >/dev/null && [[ -f CostOfStaying.sln ]]; then
    dotnet test CostOfStaying.sln --configuration Release
  fi
fi

if [[ -z "$(git status --porcelain)" ]]; then
  echo "No dependency or formatting changes were produced."
  echo "Backup branch preserved: $BACKUP_BRANCH"
  exit 0
fi

git add -A
git commit -m "chore: apply tested dependency updates"
printf 'Update commit: %s\nBackup branch: %s\n' "$(git rev-parse HEAD)" "$BACKUP_BRANCH"

if [[ "$PUSH" == true ]]; then
  git push --set-upstream origin "$UPDATE_BRANCH"
fi

if [[ "$OPEN_PR" == true ]]; then
  repo="${GH_REPO:-$(git remote get-url origin | sed -E 's#.*github.com[:/]([^/]+/[^/.]+)(\.git)?$#\1#')}"
  gh pr create --repo "$repo" --base main --head "$UPDATE_BRANCH" \
    --title "chore: apply tested dependency updates" \
    --body "Automated dependency update. Tests and formatting passed in the update branch; review before merging. Backup branch: $BACKUP_BRANCH."
fi
