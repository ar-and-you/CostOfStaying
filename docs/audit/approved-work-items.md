# Approved Work Register — Phase 0.7

**Status:** Phase 0 documentation is authorized; bounded P3/P4/P5/P6 contradiction-remediation,
security, quality, and Core-isolation work was explicitly authorized by the owner on 2026-12-01.

| Work ID | Finding(s) | Scope | Priority | Risk | Acceptance criteria | Status | Rollback / evidence |
|---|---|---|---|---|---|---|---|
| AUDIT-001 | AUD-F-001–AUD-F-013 | Create read-only repository baseline reports | P1 | Low | All 19 historical Phase 0 documents exist (10 baseline reports anchored to SHA `0deea09e0a0dabe6fd70cdd6189a6d1140978042` plus 9 Phase 0.5–0.99 execution-control documents); distinguish verified facts from missing evidence; no source or gameplay files changed. | Implemented on audit branch; PR validation pending | Revert audit documentation commits; evidence in the 19 historical `docs/audit/*` reports. |
| AUDIT-002 | AUD-F-001–AUD-F-013 | Classify findings and prepare owner approval register | P1 | Low | Every finding AUD-F-001–AUD-F-013 has a classification and evidence pointer or explicit Evidence Missing status; every owner disposition is recorded, with unresolved items remaining TBD rather than implicitly approved. | Classification prepared; owner decisions pending | Revert documentation commits; evidence in `findings-review.md` and `findings-approval.md`. |
| AUDIT-003 | AUD-F-006, AUD-F-007, AUD-F-013 (cross-cutting Phase 0 controls) | Define execution safety, impact, metrics, rollback, backup and readiness gates | P1 | Low | Phases 0–17 have observable acceptance measures; each mandatory gate has explicit status and evidence source; Phase 0.99 remains NO-GO while any mandatory gate is blocked or unknown. | Prepared; owner/admin actions pending | Revert documentation commits; evidence in `execution-scope.md`, `success-metrics.md`, `rollback-validation.md`, `backup-baseline.md`, `change-impact-matrix.md`, and `execution-readiness.md`. |
| GOV-001 | AUD-F-008 | Historical proposal to supersede Direct-to-main with task branches and PRs | P1 | Governance / operational | Preserve the historical GOV-01 and PR #2 evidence; do not treat this as the current policy decision. | Superseded by GOV-002 / PR #14; PR #3 closed as a duplicate after the owner-approved GOV-02 reconciliation. | Historical evidence remains in PR #3 and `docs/governance/GIT_POLICY_RESOLUTION.md`. |
| GOV-002 | GOV-02 | Adopt PR-only updates to protected `main`; require exact-SHA checks and an approving review | P1 | Governance / operational | `main` is updated only through PRs; no force push or protection bypass; actual required checks and reviewer gate must pass. | Owner-authorized 2026-12-01; PR #14 checks pass on exact head `66bba4e53a87053bbb7a9df39df678d08651b0cf`; merge is blocked until one approving review from a write-access reviewer is recorded. | Evidence: PR #14, [GOV-02 owner decision](../governance/GIT_POLICY_RESOLUTION.md#سجل-gov-02-النافذ--2026-12-01), `GIT_AND_MERGE_POLICY.md`, and current-state addendum in `baseline-summary.md`. |

## Scope limits and non-authorized work

The owner authorized P3 documentation, P4 source/tests/tooling, P5 validation, and P6 repository
updates on 2026-12-01 within the bounded contradiction-remediation scope. This does not approve
gameplay/balance changes, unresolved product decisions (including parity scope),
Dependabot/security-setting changes, backup/restore claims without execution, or bypassing GitHub
review/protection. Merge remains PR-only and subject to required review.

New work items may enter the Approved state only after a corresponding finding receives an explicit
owner disposition and the item includes scope, acceptance criteria, impact, rollback, and evidence
requirements.
