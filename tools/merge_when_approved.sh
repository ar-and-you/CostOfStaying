#!/usr/bin/env bash
# Merge a protected GitHub PR after an approving review and required checks exist.
# Default mode is read-only. Use --apply to enable GitHub auto-merge.
set -Eeuo pipefail
export NO_COLOR=1
export GH_FORCE_TTY=0

REPO="${GH_REPO:-ar-and-you/CostOfStaying}"
PR_NUMBER="${PR_NUMBER:-22}"
POLL_SECONDS="${POLL_SECONDS:-60}"
ONCE=false
APPLY=false

usage() {
  cat <<'EOF'
Usage: tools/merge_when_approved.sh [--once] [--apply]

Environment:
  GH_REPO       GitHub repository (default: ar-and-you/CostOfStaying)
  PR_NUMBER     Pull request number (default: 22)
  POLL_SECONDS  Delay between checks (default: 60)

The script is read-only by default. --apply requests GitHub auto-merge;
branch protection remains authoritative and no force push or admin bypass is used.
EOF
}

while (($#)); do
  case "$1" in
    --once) ONCE=true ;;
    --apply) APPLY=true ;;
    -h|--help) usage; exit 0 ;;
    *) echo "Unknown argument: $1" >&2; usage >&2; exit 2 ;;
  esac
  shift
done

command -v gh >/dev/null || { echo "gh CLI is required" >&2; exit 127; }
command -v jq >/dev/null || { echo "jq is required" >&2; exit 127; }

review_threads_query='query($owner:String!, $name:String!, $number:Int!, $endCursor:String) {
  repository(owner:$owner, name:$name) {
    pullRequest(number:$number) {
      reviewThreads(first:100, after:$endCursor) {
        nodes { isResolved }
        pageInfo { hasNextPage endCursor }
      }
    }
  }
}'

check_once() {
  local owner name pr_json decision unresolved mergeable state head base
  owner="${REPO%%/*}"
  name="${REPO#*/}"

  pr_json="$(gh pr view "$PR_NUMBER" --repo "$REPO" \
    --json state,baseRefName,headRefName,mergeable,reviewDecision,url)"
  state="$(jq -r '.state' <<<"$pr_json")"
  base="$(jq -r '.baseRefName' <<<"$pr_json")"
  head="$(jq -r '.headRefName' <<<"$pr_json")"
  mergeable="$(jq -r '.mergeable' <<<"$pr_json")"
  decision="$(jq -r '.reviewDecision // ""' <<<"$pr_json")"

  if [[ "$state" != "OPEN" ]]; then
    echo "PR #$PR_NUMBER is $state; nothing to merge."
    return 2
  fi
  if [[ "$base" != "main" ]]; then
    echo "Refusing: PR base is '$base', expected 'main'." >&2
    return 2
  fi
  if [[ "$head" != "integration/reconciled-main" ]]; then
    echo "Refusing: PR head is '$head', expected 'integration/reconciled-main'." >&2
    return 2
  fi

  unresolved="$(gh api graphql --paginate --slurp -f query="$review_threads_query" \
    -f owner="$owner" -f name="$name" -F number="$PR_NUMBER" \
    --jq '[.[].data.repository.pullRequest.reviewThreads.nodes[] | select(.isResolved == false)] | length')"

  echo "PR #$PR_NUMBER: review=$decision unresolved_threads=$unresolved mergeable=$mergeable"
  if [[ "$decision" != "APPROVED" || "$unresolved" != "0" || "$mergeable" != "MERGEABLE" ]]; then
    echo "Waiting for an approving review, resolved threads, and a mergeable PR."
    return 1
  fi

  if ! gh pr checks "$PR_NUMBER" --repo "$REPO" --required >/dev/null; then
    echo "Waiting for required checks to pass."
    return 1
  fi

  echo "All approval, thread, mergeability, and required-check gates are satisfied."
  if [[ "$APPLY" == true ]]; then
    if ! gh pr merge "$PR_NUMBER" --repo "$REPO" --auto --merge --delete-branch=false; then
      echo "GitHub auto-merge request failed." >&2
      return 1
    fi
    echo "Auto-merge requested; GitHub will perform the protected merge when all rules are satisfied."
  else
    echo "Dry run: use --apply to request GitHub auto-merge."
  fi
  return 0
}

while true; do
  if check_once; then
    exit 0
  else
    status=$?
  fi
  if ((status == 2)); then
    exit 2
  fi
  if [[ "$ONCE" == true ]]; then
    exit 1
  fi
  sleep "$POLL_SECONDS"
done
