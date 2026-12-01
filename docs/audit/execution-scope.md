# Execution Scope and Change Safety — Phase 0.8

## Change classes

| Class | Examples | Required control |
|---|---|---|
| Safe (documentation-only) | Audit reports, index updates, ADR drafts, risk registers | Approved scope, link check, diff review |
| Safe (GitHub metadata) | Issues, labels, project fields | Explicit owner request; idempotency and audit trail |
| Medium | Tests, coverage, property tests, telemetry, build/CI configuration, package changes | Isolated change, exact-SHA CI review, rollback instructions |
| High | Domain logic, Match.cs, Player.cs, voting, transfer, lifecycle/end conditions, public API | Explicit per-change owner approval, behavior-preservation tests, adversarial review, rollback plan |

CI configuration is treated as Medium rather than automatically Safe because it can silently weaken
or block delivery controls.

## Change budget

- Maximum 20 changed files per PR/change set.
- Maximum 1,000 changed lines (additions + deletions) per PR/change set.
- Exceeding either limit requires explicit owner approval and a documented reason.
- Split unrelated work into independently reviewable changes; do not split solely to evade review.

## Branch and merge policy

The owner approved PR-only updates in GOV-02 on 2026-12-01; PR #14 records the current policy and
preserves GOV-01 as history. GitHub rejected a direct update to `main`, stating that the branch is
protected and requires 3/3 status checks. Exact rule details and check names remain unreadable
through this integration (403). Use short-lived task branches and PRs; no direct push, force push,
or protection bypass.

No force-push, history rewrite, deletion of main, or bypass of protection is allowed.

## Rollback and evidence

Every work item must state rollback steps and whether they were tested. Before merge/closure, record
PR or commit URL, exact-SHA CI result, evidence artifact, and acceptance-criteria result. If any
required evidence is unavailable, mark it UNKNOWN/BLOCKED rather than PASS.

## Dry-run requirement

Before implementation, publish the proposed file list, reason, risk, expected impact, and rollback.
The original Phase 0 audit branch was documentation-only. The owner subsequently authorized bounded
P3/P4/P5/P6 contradiction-remediation and repository-quality/security work on task branches. This
does not authorize gameplay/balance changes, unresolved product decisions,
Dependabot/security-setting changes, or production-runtime work.


## Documented change-budget exceptions — owner authorization 2026-12-01

The default 20-file / 1,000-line budget remains the target. The owner's explicit full delegation for
bounded remediation authorizes narrowly justified exceptions where a cohesive change cannot be
reviewed safely as unrelated fragments. The following exceptions are recorded rather than hidden:

| PR | Files | Lines (additions + deletions) | Reason |
|---|---:|---:|---|
| #15 | 22 | 727 | Security workflow, least-privilege tests, Ruff quality gate, and the Python files that must be formatted for that gate, with matching security/tooling evidence. Splitting these would leave the new gates and their claims inconsistent. |
| #16 | 27 | 475 | Match-scoped Core contracts, composition factories, regression tests, and the architecture/trust-boundary evidence that explains the same invariant. Code and its safety evidence are one reviewable unit. |
| #17 | 7 | 217 | Within the default budget; documentation preflight and stacked-CI branch filters. |
| #18 | 20 | 749 | Within the default budget; historical audit pack plus its index entry. |

These exceptions do not waive exact-SHA validation, review, rollback notes, or the prohibition on
gameplay changes and protection bypasses. No unrelated source or documentation is included.
