#!/usr/bin/env bash
# Reconcile all remote branches into a protected-main integration branch.
# Safe by default: use --apply to modify/push, and --open-pr to create a PR.
set -Eeuo pipefail

BASE_BRANCH="${BASE_BRANCH:-main}"
REMOTE="${REMOTE:-origin}"
TARGET_BRANCH="${TARGET_BRANCH:-integration/all-branches-$(date -u +%Y%m%dT%H%M%SZ)}"
REPORT="${REPORT:-}"
APPLY=false
OPEN_PR=false
AUTO_MERGE=false
RUN_FORMAT=false
FORMAT_BEFORE_EACH=false
SELECTED_BRANCHES=()

usage() {
  cat <<'EOF'
Usage: tools/reconcile_all_branches.sh [options]

Options:
  --apply       Create/replace the local integration branch and perform merges.
  --format      Run available Ruff and dotnet formatters after merging.
  --format-before-each-merge
                Format and commit the integration branch before every merge.
  --branch NAME Select one remote branch to reconcile; repeat for additional branches.
  --open-pr     Push the integration branch and open a PR to main with gh.
  --auto-merge  Request GitHub auto-merge for the created PR.
  --report PATH Write the reconciliation report to PATH.
  -h, --help    Show this help.

Environment:
  REMOTE, BASE_BRANCH, TARGET_BRANCH, REPORT

The script never force-pushes, never pushes directly to protected main, and aborts
on the first merge conflict. It preserves all source branches.
EOF
}

while (($#)); do
  case "$1" in
    --apply) APPLY=true ;;
    --format) RUN_FORMAT=true ;;
    --format-before-each-merge) FORMAT_BEFORE_EACH=true ;;
    --branch) shift; SELECTED_BRANCHES+=("${1:?missing branch name}") ;;
    --open-pr) OPEN_PR=true; APPLY=true ;;
    --auto-merge) AUTO_MERGE=true; OPEN_PR=true; APPLY=true ;;
    --report) shift; REPORT="${1:?missing report path}" ;;
    -h|--help) usage; exit 0 ;;
    *) echo "Unknown argument: $1" >&2; usage >&2; exit 2 ;;
  esac
  shift
done

ROOT="$(git rev-parse --show-toplevel)"
cd "$ROOT"
if [[ -z "$REPORT" ]]; then
  if [[ "$APPLY" == true ]]; then
    REPORT="reconcile-report-${TARGET_BRANCH//\//-}.md"
  else
    REPORT="/tmp/reconcile-report-${TARGET_BRANCH//\//-}.md"
  fi
fi
if [[ "$REPORT" = /* ]]; then
  REPORT_PATH="$REPORT"
else
  REPORT_PATH="$ROOT/$REPORT"
fi

if [[ -n "$(git status --porcelain --untracked-files=all)" ]]; then
  echo "Refusing to start: working tree or index is not clean." >&2
  exit 2
fi

if [[ "$OPEN_PR" == true ]] && ! command -v gh >/dev/null; then
  echo "gh CLI is required with --open-pr or --auto-merge." >&2
  exit 127
fi

if [[ "$APPLY" != true ]]; then
  echo "DRY RUN: fetching and listing merge candidates only. Use --apply to merge."
fi

git fetch "$REMOTE" --prune
BASE_REF="$REMOTE/$BASE_BRANCH"
git show-ref --verify --quiet "refs/remotes/$BASE_REF" || {
  echo "Remote base branch not found: $BASE_REF" >&2
  exit 2
}

mapfile -t CANDIDATE_BRANCHES < <(
  git for-each-ref --format='%(refname:strip=3)' "refs/remotes/$REMOTE" \
    | sed '/^$/d' \
    | grep -v '^HEAD
{
  echo "# Branch reconciliation report"
  echo
  echo "- Generated: $(date -u +%Y-%m-%dT%H:%M:%SZ)"
  echo "- Base: \`$BASE_REF\`"
  echo "- Target: \`$TARGET_BRANCH\`"
  echo "- Candidates: ${#BRANCHES[@]}"
  echo
  echo "## Candidate branches"
  for branch in "${BRANCHES[@]}"; do
    printf '%s\n' "- \`$REMOTE/$branch\` ($(git rev-parse "$REMOTE/$branch"))"
  done
  echo
} >"$REPORT_PATH"

if [[ "$APPLY" != true ]]; then
  cat "$REPORT_PATH"
  exit 0
fi

if git show-ref --verify --quiet "refs/heads/$TARGET_BRANCH"; then
  echo "Refusing to overwrite existing local branch: $TARGET_BRANCH" >&2
  exit 2
fi

git switch --create "$TARGET_BRANCH" "$BASE_REF"

format_current_tree() {
  if command -v ruff >/dev/null && [[ -d tools ]]; then
    ruff format tools/
    ruff check tools/ --fix
  fi
  if command -v dotnet >/dev/null && compgen -G '*.sln' >/dev/null; then
    dotnet format --no-restore
  fi
  git diff --check
  git add -u
  if ! git diff --cached --quiet; then
    git commit -m "chore: format integration branch before merge"
  fi
}

for branch in "${BRANCHES[@]}"; do
  ref="$REMOTE/$branch"
  echo "Merging $ref"
  if [[ "$FORMAT_BEFORE_EACH" == true ]]; then
    format_current_tree
  fi
  if ! git merge --no-ff --no-edit "$ref"; then
    git merge --abort || true
    {
      echo "## STOPPED: merge conflict"
      echo
      echo "The merge of \`$ref\` into \`$TARGET_BRANCH\` could not be completed automatically."
      echo "No force push or automatic conflict guess was performed. Resolve this branch manually, then rerun with a new TARGET_BRANCH."
    } >>"$REPORT_PATH"
    echo "Merge conflict. See $REPORT_PATH" >&2
    exit 3
  fi
  printf '%s\n' "- merged \`$ref\`" >>"$REPORT_PATH"
done

if [[ "$RUN_FORMAT" == true ]]; then
  if command -v ruff >/dev/null && [[ -d tools ]]; then
    ruff format tools/
    ruff check tools/ --fix
  fi
  if command -v dotnet >/dev/null && compgen -G '*.sln' >/dev/null; then
    dotnet format --no-restore
  fi
fi

git diff --check
if [[ -n "$(git status --porcelain)" ]]; then
  git add -A
  git commit -m "chore: format reconciled branches"
fi

cat >>"$REPORT_PATH" <<EOF

## Result

- Integration branch: \`$TARGET_BRANCH\`
- Final commit: \`$(git rev-parse HEAD)\`
- Working tree: $(if [[ -z "$(git status --porcelain)" ]]; then echo clean; else echo dirty; fi)
EOF

if [[ "$REPORT_PATH" == "$ROOT/"* ]]; then
  git add -- "${REPORT_PATH#"$ROOT/"}"
fi
if ! git diff --cached --quiet; then
  git commit -m "docs: record all-branch reconciliation"
fi

if [[ "$OPEN_PR" == true ]]; then
  git push --set-upstream "$REMOTE" "$TARGET_BRANCH"
  pr_url="$(gh pr create --repo "${GH_REPO:-$(git config --get remote.$REMOTE.url | sed -E 's#.*github.com[:/]([^/]+/[^/.]+)(\.git)?$#\1#')}" \
    --base "$BASE_BRANCH" --head "$TARGET_BRANCH" \
    --title "chore: reconcile all remote branches into $BASE_BRANCH" \
    --body-file "$REPORT_PATH")"
  echo "Created PR: $pr_url"
  if [[ "$AUTO_MERGE" == true ]]; then
    gh pr merge "$pr_url" --auto --merge --delete-branch=false
    echo "Auto-merge requested; GitHub protection remains authoritative."
  fi
else
  echo "Integration branch ready locally: $TARGET_BRANCH"
  echo "Use --open-pr to push it and create a protected PR."
fi
 \
    | grep -v "^${BASE_BRANCH//\//\\/}$" \
    | sort
)

if (( ${#SELECTED_BRANCHES[@]} > 0 )); then
  BRANCHES=("${SELECTED_BRANCHES[@]}")
  for branch in "${BRANCHES[@]}"; do
    if [[ "$branch" == "$BASE_BRANCH" || "$branch" == "$TARGET_BRANCH" ]] || \
       ! git show-ref --verify --quiet "refs/remotes/$REMOTE/$branch"; then
      echo "Refusing unknown, base, or target branch: $branch" >&2
      exit 2
    fi
  done
else
  BRANCHES=("${CANDIDATE_BRANCHES[@]}")
  if [[ "$APPLY" == true ]]; then
    echo "Refusing to merge every remote branch implicitly. Select each intended source with --branch NAME." >&2
    exit 2
  fi
fi

{
  echo "# Branch reconciliation report"
  echo
  echo "- Generated: $(date -u +%Y-%m-%dT%H:%M:%SZ)"
  echo "- Base: \`$BASE_REF\`"
  echo "- Target: \`$TARGET_BRANCH\`"
  echo "- Candidates: ${#BRANCHES[@]}"
  echo
  echo "## Candidate branches"
  for branch in "${BRANCHES[@]}"; do
    printf '%s\n' "- \`$REMOTE/$branch\` ($(git rev-parse "$REMOTE/$branch"))"
  done
  echo
} >"$REPORT_PATH"

if [[ "$APPLY" != true ]]; then
  cat "$REPORT_PATH"
  exit 0
fi

if git show-ref --verify --quiet "refs/heads/$TARGET_BRANCH"; then
  echo "Refusing to overwrite existing local branch: $TARGET_BRANCH" >&2
  exit 2
fi

git switch --create "$TARGET_BRANCH" "$BASE_REF"

format_current_tree() {
  if command -v ruff >/dev/null && [[ -d tools ]]; then
    ruff format tools/
    ruff check tools/ --fix
  fi
  if command -v dotnet >/dev/null && compgen -G '*.sln' >/dev/null; then
    dotnet format --no-restore
  fi
  git diff --check
  git add -u
  if ! git diff --cached --quiet; then
    git commit -m "chore: format integration branch before merge"
  fi
}

for branch in "${BRANCHES[@]}"; do
  ref="$REMOTE/$branch"
  echo "Merging $ref"
  if [[ "$FORMAT_BEFORE_EACH" == true ]]; then
    format_current_tree
  fi
  if ! git merge --no-ff --no-edit "$ref"; then
    git merge --abort || true
    {
      echo "## STOPPED: merge conflict"
      echo
      echo "The merge of \`$ref\` into \`$TARGET_BRANCH\` could not be completed automatically."
      echo "No force push or automatic conflict guess was performed. Resolve this branch manually, then rerun with a new TARGET_BRANCH."
    } >>"$REPORT_PATH"
    echo "Merge conflict. See $REPORT_PATH" >&2
    exit 3
  fi
  printf '%s\n' "- merged \`$ref\`" >>"$REPORT_PATH"
done

if [[ "$RUN_FORMAT" == true ]]; then
  if command -v ruff >/dev/null && [[ -d tools ]]; then
    ruff format tools/
    ruff check tools/ --fix
  fi
  if command -v dotnet >/dev/null && compgen -G '*.sln' >/dev/null; then
    dotnet format --no-restore
  fi
fi

git diff --check
if [[ -n "$(git status --porcelain)" ]]; then
  git add -A
  git commit -m "chore: format reconciled branches"
fi

cat >>"$REPORT_PATH" <<EOF

## Result

- Integration branch: \`$TARGET_BRANCH\`
- Final commit: \`$(git rev-parse HEAD)\`
- Working tree: $(if [[ -z "$(git status --porcelain)" ]]; then echo clean; else echo dirty; fi)
EOF

if [[ "$REPORT_PATH" == "$ROOT/"* ]]; then
  git add -- "${REPORT_PATH#"$ROOT/"}"
fi
if ! git diff --cached --quiet; then
  git commit -m "docs: record all-branch reconciliation"
fi

if [[ "$OPEN_PR" == true ]]; then
  git push --set-upstream "$REMOTE" "$TARGET_BRANCH"
  pr_url="$(gh pr create --repo "${GH_REPO:-$(git config --get remote.$REMOTE.url | sed -E 's#.*github.com[:/]([^/]+/[^/.]+)(\.git)?$#\1#')}" \
    --base "$BASE_BRANCH" --head "$TARGET_BRANCH" \
    --title "chore: reconcile all remote branches into $BASE_BRANCH" \
    --body-file "$REPORT_PATH")"
  echo "Created PR: $pr_url"
  if [[ "$AUTO_MERGE" == true ]]; then
    gh pr merge "$pr_url" --auto --merge --delete-branch=false
    echo "Auto-merge requested; GitHub protection remains authoritative."
  fi
else
  echo "Integration branch ready locally: $TARGET_BRANCH"
  echo "Use --open-pr to push it and create a protected PR."
fi
