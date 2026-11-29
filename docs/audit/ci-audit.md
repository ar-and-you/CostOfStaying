# CI and Automation Audit

**Baseline SHA:** `0deea09e0a0dabe6fd70cdd6189a6d1140978042`

## Tracked workflows

| File | Scope | Exact-SHA result |
|---|---|---|
| `.github/workflows/ci.yml` | Domain .NET 8, Python syntax, workflow hygiene, simulator and playtest CLI/smoke | success |
| `.github/workflows/core-ci.yml` | Core .NET 10 tests | success |
| `.github/workflows/docs-governance.yml` | Markdown links and index reachability; PR-only scope guard | success; PR-only guard skipped on push |

The three runs are recorded in [build-baseline.md](build-baseline.md). A dynamic CodeQL run also succeeded on the same SHA; it is GitHub-managed and has no tracked workflow file in this repository tree.

## Not present as tracked workflows

No separate `security.yml`, `quality.yml`, `architecture.yml`, `release.yml`, or `nightly.yml` was found. This is an inventory fact, not an automatic requirement to add all of them.

## Security and branch controls

- Workflow permissions are read-only at the top level in the three tracked workflows.
- Actions are pinned to full commit SHAs in the inspected YAML.
- Repository metadata reports `admin=false`, `push=true`.
- The readable `GET /branches/main` metadata reports `protected=false` and `protection.enabled=false`; repository-level `/rulesets` returned an empty list. Therefore repository-level branch protection is **CONFIRMED DISABLED** on the inspected baseline.
- Organization-level or inherited rules cannot be excluded by the repository-level rulesets response. The dedicated branch-protection endpoint returned 403, so detailed settings are not readable through this connection.
- Required reviews, required checks, and force-push restrictions are therefore not evidenced as enforced on `main`.

## CI conclusion

All tracked workflows succeeded on the baseline SHA. This does not establish a complete security, architecture, coverage, mutation, release, or production-readiness gate.
