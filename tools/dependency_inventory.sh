#!/usr/bin/env bash
# Inventory project tools and compare them with stable versions from official registries.
# Read-only by design: it creates a report and never rewrites manifests automatically.
set -Eeuo pipefail

ROOT="$(git rev-parse --show-toplevel)"
cd "$ROOT"
OUTPUT="${OUTPUT:-$ROOT/artifacts/dependency-inventory-$(date -u +%Y%m%dT%H%M%SZ).md}"
REFRESH_GIT=true

usage() {
  cat <<'EOF'
Usage: tools/dependency_inventory.sh [--output PATH] [--no-git-fetch]

The script inventories:
  - .NET SDK, solution projects, NuGet package references and outdated packages
  - Python manifests, interpreter, pip packages and outdated packages
  - Node manifests and outdated npm/pnpm packages
  - GitHub Actions pinned revisions and latest release tags
  - Ruff, zizmor, git and other locally available tool versions

It is read-only. It does not upgrade packages or edit manifests. Review the
report, update one ecosystem at a time, run tests, and commit through a PR.
EOF
}

while (($#)); do
  case "$1" in
    --output) shift; OUTPUT="${1:?missing output path}" ;;
    --no-git-fetch) REFRESH_GIT=false ;;
    -h|--help) usage; exit 0 ;;
    *) echo "Unknown argument: $1" >&2; usage >&2; exit 2 ;;
  esac
  shift
done

if [[ "$OUTPUT" != /* ]]; then OUTPUT="$ROOT/$OUTPUT"; fi
mkdir -p "$(dirname "$OUTPUT")"

if [[ "$REFRESH_GIT" == true ]]; then
  git fetch --all --tags --prune >/dev/null
fi

version_of() {
  if command -v "$1" >/dev/null 2>&1; then
    "$1" "$2" 2>/dev/null || true
  else
    echo "not installed"
  fi
}

{
  echo "# Dependency and tool inventory"
  echo
  echo "- Generated: $(date -u +%Y-%m-%dT%H:%M:%SZ)"
  echo "- Repository: $(git remote get-url origin 2>/dev/null || echo local)"
  echo "- Commit: \`$(git rev-parse HEAD)\`"
  echo

  echo "## Local toolchain"
  echo
  echo '| Tool | Installed version | Official update command/source |'
  echo '|---|---|---|'
  printf '| git | `%s` | git-scm.com |\n' "$(git --version)"
  if command -v dotnet >/dev/null; then printf '| .NET | `%s` | NuGet and dotnet.microsoft.com |\n' "$(dotnet --version)"; else echo '| .NET | not installed | dotnet.microsoft.com |'; fi
  if command -v python3 >/dev/null; then printf '| Python | `%s` | python.org / PyPI |\n' "$(python3 --version)"; else echo '| Python | not installed | python.org / PyPI |'; fi
  if command -v ruff >/dev/null; then printf '| Ruff | `%s` | PyPI: ruff |\n' "$(ruff --version)"; else echo '| Ruff | not installed | PyPI: ruff |'; fi
  if command -v node >/dev/null; then printf '| Node.js | `%s` | nodejs.org |\n' "$(node --version)"; else echo '| Node.js | not installed | nodejs.org |'; fi
  if command -v npm >/dev/null; then printf '| npm | `%s` | npmjs.com |\n' "$(npm --version)"; fi
  if command -v pnpm >/dev/null; then printf '| pnpm | `%s` | pnpm.io |\n' "$(pnpm --version)"; fi
  if command -v zizmor >/dev/null; then printf '| zizmor | `%s` | PyPI: zizmor |\n' "$(zizmor --version)"; fi
  echo

  echo "## .NET and NuGet"
  echo
  if command -v dotnet >/dev/null; then
    echo '```text'
    dotnet --info 2>/dev/null | sed -n '1,45p'
    echo '```'
    echo
    while IFS= read -r project; do
      echo "### \`$project\`"
      echo '```text'
      dotnet list "$project" package --outdated --include-transitive 2>&1 || true
      echo '```'
    done < <(find . -name '*.csproj' -not -path './.git/*' | sort)
  else
    echo 'dotnet is not installed; NuGet latest-version checks were skipped.'
  fi
  echo
  echo '**Declared NuGet references:**'
  echo
  grep -RInE 'PackageReference|PackageVersion' --include='*.csproj' --include='*.props' . \
    | sed 's#^./##' || true
  echo

  echo "## Python and PyPI"
  echo
  mapfile -t PYTHON_MANIFESTS < <(find . -maxdepth 5 -type f \( -name 'requirements*.txt' -o -name 'pyproject.toml' -o -name 'Pipfile' -o -name 'poetry.lock' \) -not -path './.git/*' | sort)
  if ((${#PYTHON_MANIFESTS[@]} == 0)); then
    echo 'No Python dependency manifest found; project Python tools currently use the standard library plus CI-pinned tools.'
  else
    printf '%s\n' "${PYTHON_MANIFESTS[@]}"
    if command -v python3 >/dev/null; then
      echo
      echo '```text'
      python3 -m pip list --outdated --format=columns 2>&1 || true
      echo '```'
    fi
  fi
  echo

  echo "## Node.js ecosystem"
  echo
  mapfile -t NODE_MANIFESTS < <(find . -maxdepth 5 -type f \( -name 'package.json' -o -name 'package-lock.json' -o -name 'pnpm-lock.yaml' -o -name 'yarn.lock' \) -not -path './.git/*' | sort)
  if ((${#NODE_MANIFESTS[@]} == 0)); then
    echo 'No Node.js package manifest found.'
  else
    printf '%s\n' "${NODE_MANIFESTS[@]}"
    if command -v npm >/dev/null && [[ -f package.json ]]; then
      echo
      echo '```text'
      npm outdated --json 2>&1 || true
      echo '```'
    fi
    if command -v pnpm >/dev/null && [[ -f package.json ]]; then
      echo
      echo '```text'
      pnpm outdated 2>&1 || true
      echo '```'
    fi
  fi
  echo

  echo "## GitHub Actions"
  echo
  echo '| Workflow | Action | Pinned revision | Latest stable release (GitHub API) |'
  echo '|---|---|---|---|'
  while IFS= read -r entry; do
    workflow="${entry%%:*}"
    action="${entry#*:}"
    action_path="${action%@*}"
    pinned="${action#*@}"
    IFS='/' read -r action_owner action_repository _ <<<"$action_path"
    owner_repo="$action_owner/$action_repository"
    latest='unavailable'
    if command -v gh >/dev/null && [[ -n "$action_owner" && -n "$action_repository" ]]; then
      latest="$(gh api "repos/$owner_repo/releases/latest" --jq '.tag_name' 2>/dev/null || echo unavailable)"
    fi
    printf '| `%s` | `%s` | `%s` | `%s` |\n' "$workflow" "$owner_repo" "$pinned" "$latest"
  done < <(grep -RHE '^[[:space:]]*uses:[[:space:]]*[^[:space:]#]+' .github/workflows 2>/dev/null | sed -E 's#^([^:]+):[[:space:]]*uses:[[:space:]]*([^[:space:]#]+).*#\\1:\\2#' | sort -u)
  echo

  echo "## Git branches and tags"
  echo
  git branch -a --no-color
  echo
  git tag --sort=-version:refname | sed -n '1,40p'
  echo
  echo "## Update policy"
  echo
  echo 'This report is advisory. Apply upgrades one ecosystem at a time from official registries, run the project tests and security checks, then submit a reviewable PR. Do not replace pinned GitHub Action SHAs with floating tags without an explicit security review.'
} >"$OUTPUT"

printf 'Inventory written to %s\n' "$OUTPUT"
