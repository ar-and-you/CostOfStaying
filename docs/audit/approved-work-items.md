# Approved Work Register — Phase 0.7

**Status:** Phase 0 documentation is authorized by the owner's instruction to begin the audit. Engineering remediation is not yet approved.

| Work ID | Finding(s) | Scope | Priority | Risk | Acceptance criteria | Status | Rollback / evidence |
|---|---|---|---|---|---|---|---|
| AUDIT-001 | F-001–F-013 | Create read-only repository baseline reports | P1 | Low | All ten baseline reports exist, cite baseline SHA `0deea09e0a0dabe6fd70cdd6189a6d1140978042`, and distinguish verified facts from missing evidence; no source or gameplay files changed. | Implemented on audit branch; PR validation pending | Revert audit documentation commits; evidence in the ten `docs/audit/*` baseline reports. |
| AUDIT-002 | F-001–F-013 | Classify findings and prepare owner approval register | P1 | Low | Every finding F-001–F-013 has a classification and evidence pointer or explicit Evidence Missing status; every owner disposition is recorded, with unresolved items remaining TBD rather than implicitly approved. | Classification prepared; owner decisions pending | Revert documentation commits; evidence in `findings-review.md` and `findings-approval.md`. |
| AUDIT-003 | F-006, F-007, F-013 (cross-cutting Phase 0 controls) | Define execution safety, impact, metrics, rollback, backup and readiness gates | P1 | Low | Phases 0–17 have observable acceptance measures; each mandatory gate has explicit status and evidence source; Phase 0.99 remains NO-GO while any mandatory gate is blocked or unknown. | Prepared; owner/admin actions pending | Revert documentation commits; evidence in `execution-scope.md`, `success-metrics.md`, `rollback-validation.md`, `backup-baseline.md`, `change-impact-matrix.md`, and `execution-readiness.md`. |
| GOV-001 | F-008 | Supersede Direct-to-main for future work; require task branches, PRs, change budget and exact-SHA CI | P1 | Governance / operational | Historical GOV-01 and PR #2 closure remain intact; future workflow is consistently documented; all three required CI jobs pass on the current PR head SHA; merge remains blocked until an administrator verifies branch protection. | Approved With Changes; PR #3 open; all three required CI jobs passed on exact current PR #3 head SHA `bbe789b31310d14210f7d2e914132d0a8b783b91` (Domain/Python `46396606740`, Core `46396606835`, Documentation Governance `46396606658`); CodeQL `46327079769` succeeded on the preceding code-equivalent head `b474d7bd940f4373dd36fd96031952e2548e6222` (the later `bbe789b` change is documentation-only) | Revert the governance-document commits while preserving historical GOV-01 text; evidence in PR #3 and `docs/governance/GIT_POLICY_RESOLUTION.md`. |

## Not authorized

No SDK unification, source refactoring, domain/business-rule changes, test framework migration, package upgrades, security-setting changes, GitHub Projects/Issues creation, or merge to main is approved by this register.

New work items may enter the Approved state only after a corresponding finding receives an explicit owner disposition and the item includes scope, acceptance criteria, impact, rollback, and evidence requirements.
