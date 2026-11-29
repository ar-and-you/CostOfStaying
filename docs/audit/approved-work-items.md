# Approved Work Register — Phase 0.7

**Status:** Phase 0 documentation is authorized by the owner's instruction to begin the audit. Engineering remediation is not yet approved.

| Work ID | Finding / scope | Priority | Risk | Status | Rollback |
|---|---|---|---|---|---|
| AUDIT-001 | Create read-only repository baseline reports | P1 | Low | Implemented on audit branch | Revert audit documentation commit |
| AUDIT-002 | Classify findings and prepare owner approval register | P1 | Low | Prepared; owner decisions pending | Revert documentation commit |
| AUDIT-003 | Define execution safety, impact, metrics and readiness gates | P1 | Low | Prepared; owner review pending | Revert documentation commit |
| GOV-001 | F-008: supersede Direct-to-main for future work; require task branches, PRs, budget and exact-SHA CI | P1 | Governance / operational | Approved With Changes; PR #3 open; Domain/Python, Core, Documentation Governance and CodeQL passed on head `3cb3d9255194026eedab4f24da87bed1ef6125b3`; Codacy reports action_required | Revert the five policy-document commits; preserve historical GOV-01 text |

## Not authorized

No SDK unification, source refactoring, domain/business-rule changes, test framework migration, package upgrades, security-setting changes, GitHub Projects/Issues creation, or merge to main is approved by this register.

New work items may enter the Approved state only after a corresponding finding receives an explicit owner disposition and the item includes scope, acceptance criteria, impact, rollback, and evidence requirements.
