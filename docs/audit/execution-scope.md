# Execution Scope and Change Safety — Phase 0.8

## Change classes

| Class | Examples | Required control |
|---|---|---|
| Safe (documentation-only) | Audit reports, index updates, ADR drafts, risk registers | Approved scope, link check, diff review |
| Safe (GitHub metadata) | Issues, labels, project fields | Explicit owner request; idempotency and audit trail |
| Medium | Tests, coverage, property tests, telemetry, build/CI configuration, package changes | Isolated change, exact-SHA CI review, rollback instructions |
| High | Domain logic, Match.cs, Player.cs, voting, transfer, lifecycle/end conditions, public API | Explicit per-change owner approval, behavior-preservation tests, adversarial review, rollback plan |

CI configuration is treated as Medium rather than automatically Safe because it can silently weaken or block delivery controls.

## Change budget

- Maximum 20 changed files per PR/change set.
- Maximum 1,000 changed lines (additions + deletions) per PR/change set.
- Exceeding either limit requires explicit owner approval and a documented reason.
- Split unrelated work into independently reviewable changes; do not split solely to evade review.

## Branch and merge policy

The owner explicitly approved task branches and Pull Requests for future work; the policy amendment is recorded in PR #3, with historical GOV-01 preserved. The baseline `main` branch still contains the prior Direct-to-main policy until PR #3 is accepted. This audit is on `audit/phase-0-baseline`; `audit-baseline-backup` is a recovery pointer.

No force-push, history rewrite, deletion of main, or bypass of protection is allowed.

## Rollback and evidence

Every work item must state rollback steps and whether they were tested. Before merge/closure, record PR or commit URL, exact-SHA CI result, evidence artifact, and acceptance-criteria result. If any required evidence is unavailable, mark it UNKNOWN/BLOCKED rather than PASS.

## Dry-run requirement

Before implementation, publish the proposed file list, reason, risk, expected impact, and rollback. This Phase 0 branch contains audit/governance documentation only; it does not authorize source or business-rule changes.
