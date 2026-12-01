# Execution Readiness — Phase 0.99 Go / No-Go

**Decision:** NO-GO for Phase 1 implementation.  
**Baseline SHA:** `0deea09e0a0dabe6fd70cdd6189a6d1140978042`

| Gate | Status | Evidence / blocker |
|---|---|---|
| Audit complete | PARTIAL | Ten baseline reports prepared; local build and some security checks unavailable |
| Findings reviewed | COMPLETE (classification) | findings-review.md |
| Findings approved | BLOCKED | AUD-F-008 is Approved With Changes for governance only; dispositions for AUD-F-001–AUD-F-007 and AUD-F-009–AUD-F-013 remain TBD |
| Work register ready | PARTIAL | Audit documentation authorized; remediation items not approved |
| Branch protection enabled | FAIL — repository-level protection disabled | `/branches/main`: `protected=false`, `protection.enabled=false`; repository rulesets `[]`; inherited organization rules not verified |
| Backup created | PARTIAL | Backup branch created; no tag or independent backup |
| Rollback ready | NOT VERIFIED | Procedures documented; no restore test |
| Metrics defined | PARTIAL | success-metrics.md maps phases 0–17; remaining thresholds and product decisions require owner acknowledgement. The .NET 10 test-SDK alignment was subsequently merged in PR #6. |
| CI baseline captured | YES | Three tracked workflows succeeded on exact baseline SHA |

## Current-state addendum — 2026-11-30

The baseline table above remains anchored to SHA `0deea09e0a0dabe6fd70cdd6189a6d1140978042`. Subsequent repository state was checked separately:

- PR #6 is merged: root SDK `10.0.100`; Domain.Tests and Core.Tests target `net10.0`; production Domain/Core remain `netstandard2.1`.
- PR #7 is merged at main SHA `5949e915626c87cf10259782bdf063527206305e`; Core trust-boundary hardening is partial, not closure of all AUD-F-001–AUD-F-004.
- Domain and Python CI, Core CI (.NET 10), and Documentation Governance passed on exact `main` SHA `5949e915626c87cf10259782bdf063527206305e` (runs `46324533134`, `46324533133`, and `46324533105`).
- PR #3 governance head `bbe789b31310d14210f7d2e914132d0a8b783b91` passed Domain/Python run `46396606740`, Core run `46396606835`, and Documentation Governance run `46396606658` on that exact head. CodeQL run `46327079769` succeeded on the preceding code-equivalent head `b474d7bd940f4373dd36fd96031952e2548e6222`; the later `bbe789b` change is documentation-only. This satisfies current-head CI evidence for PR #3 / GOV-001.
- PR #5 remains stacked on `governance/task-branch-policy` at the older base SHA `b474d7bd940f4373dd36fd96031952e2548e6222`; its exact head is tracked in live PR metadata rather than duplicated here. No CI result is claimed for the current audit head. After PR #3 merges, update the PR base to `main`, integrate the latest governance changes, resolve any conflicts, and run all required checks on the final PR #5 head.
- Repository-level main protection remains disabled (`protected=false`, `protection.enabled=false`, rulesets `[]`). The administrator gate remains unresolved.

Therefore the SDK alignment subtask is complete; overall Phase 0.99 remains NO-GO for further unapproved remediation and merge operations.

## Dry-run scope for this change set

Documentation-only files:

- Ten Phase 0 baseline reports.
- Findings review, findings approval, approved work register.
- Execution scope and success metrics.
- Rollback validation, backup baseline, change impact matrix, and this readiness report.
- Documentation index links.

Expected impact: audit/governance documentation only; no source, test, package, SDK, workflow, or business-rule changes. The change set is capped at 20 files and must remain below 1,000 changed lines. Rollback: revert the documentation commits and re-run Documentation Governance.

## Required owner / repository-administrator actions

These actions cannot be completed by the current GitHub connection (`admin=false`):

1. In GitHub repository Settings, enable protection for `main` (or a repository ruleset) with:
   - Require a Pull Request before merging.
   - Require at least one approving review.
   - Require the three actual checks on the exact PR SHA: `Build and test standalone Core`, `Domain (.NET 10) and simulator regressions (Python)`, and `document-governance`.
   - Block force pushes and branch deletion.
   - Do not allow bypass for routine actors; document any administrator exception.
2. Create the requested baseline tag locally and push it (the exact baseline SHA, not the current `main`):
   ```bash
   git fetch origin
   git tag -a baseline-audit 0deea09e0a0dabe6fd70cdd6189a6d1140978042 -m "CostOfStaying audit baseline"
   git push origin refs/tags/baseline-audit
   ```
3. Create an independent mirror backup outside the GitHub repository and verify it:
   ```bash
   git clone --mirror https://github.com/ar-and-you/CostOfStaying.git CostOfStaying-backup.git
   git --git-dir=CostOfStaying-backup.git fsck --full
   git clone CostOfStaying-backup.git CostOfStaying-restore-test
   git -C CostOfStaying-restore-test cat-file -e 0deea09e0a0dabe6fd70cdd6189a6d1140978042^{commit}
   git -C CostOfStaying-restore-test checkout --detach 0deea09e0a0dabe6fd70cdd6189a6d1140978042
   git -C CostOfStaying-restore-test rev-parse HEAD
   ```
4. Retain the restore-test output and verify the detached checkout resolves exactly to `0deea09e0a0dabe6fd70cdd6189a6d1140978042`. Do not compare `main` to the historical baseline: `main` is expected to have advanced. If `cat-file` fails, the mirror did not retain the baseline object and recovery is not verified.

Do not mark Phase 0.9 or Phase 0.97 complete from the presence of these instructions; completion requires observed settings, tag/ref, independent backup, and restore evidence.

## Decision

Do not repeat the .NET 10 alignment already merged by PR #6. Do not start the remaining unapproved source refactoring, security-setting changes, or production-runtime work until the blockers above are resolved and the owner records the required approvals. The audit branch can be reviewed; merge is not authorized by this readiness report.
