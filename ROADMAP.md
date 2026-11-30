# CostOfStaying — Development Roadmap

This is the current implementation sequence for the live repository. Do not treat proposed gameplay values or archive-only governance records as approved decisions. Keep the live Git history intact.

## Engineering baseline

| Area | Current state |
|---|---|
| Domain library | `src/CostOfStaying.Domain`, `netstandard2.1` |
| Core library | `src/CostOfStaying.Core`, `netstandard2.1`; separate from Domain today |
| Automated tests | Domain: `.NET 10`; Core: `.NET 10` with a separate test-directory `global.json` |
| Standalone tools | Python balance simulator, parameter sweep, and simulated-playtest log generator |
| Domain time abstraction | `IMatchClock`; tests use deterministic `ManualClock` |
| Unity integration | Not implemented; keep Unity APIs out of Domain/Core |
| Permanent branch | `main` |

The live `main` branch is authoritative for current files and history. The consolidated archive is a reference for selective import only; it is not a replacement branch. Archive-only ADRs must be imported and reconciled before being treated as current repository decisions.

## Git policy

The owner has superseded the 2026-11-29 Direct-to-main instruction for future work by the execution decision recorded in `docs/governance/GIT_POLICY_RESOLUTION.md` (2026-11-30). Use one task branch per approved Epic/change set and submit a Pull Request to `main`; direct commits to `main` are not permitted. Never force-push, delete `main`, replace `.git`, or bypass repository protections.

A repository ruleset named `main` (ID `28387274`) is now **ACTIVE** for `~DEFAULT_BRANCH` (observed 2026-11-30). It prevents branch deletion and non-fast-forward updates, requires PRs with at least one approving review, dismisses stale approvals, and requires review-thread resolution. Its `required_status_checks` list is currently EMPTY, so the three critical CI workflows are not yet enforced as required checks by this ruleset. The legacy branch-protection endpoint returns 403 to this integration, and organization-level inherited rules remain unverified. Merging remains blocked until an administrator verifies the effective rules and configures the three exact required check contexts. The historical PR #2 remains closed/unmerged.

The archived ADR-028 proposal is not automatically accepted or imported; this owner instruction governs the task-branch/PR execution process only.

## Phase 0 — Repository setup and guardrails

- [x] 0.1 Inspect the existing repository and compare it with the supplied archives.
- [x] 0.2 Preserve the live `main` history and import source files selectively.
- [x] 0.3 Review `.gitignore` for .NET, Python and Unity; Unity `.meta` files must remain versioned.
- [x] 0.4 Record the archive/live-tree divergence in `docs/operations/RECONCILIATION_2026-11-21.md`.
- [x] 0.5 Add contribution guidance, a documentation index, and explicit verification/CI procedures.
- [x] 0.6 Review branch safeguards without bypassing them. A repository ruleset `main` (ID `28387274`) was read as `active` on 2026-11-30 and targets `~DEFAULT_BRANCH`; it enforces PRs with one approving review, stale-review dismissal, review-thread resolution, deletion prevention, and non-fast-forward prevention. The ruleset currently has an EMPTY required-status-check list. The legacy branch-protection endpoint returns 403 to the available integration, and organization-level inherited rules remain unverified. Therefore safeguards are partially verified, but required CI enforcement and effective inherited protections remain unresolved.

## Phase 1 — Documentation and decisions

- [x] 1.1 Document the current project purpose, status, and local verification commands in `README.md`.
- [x] 1.2 Correct documentation that described absent tools, workflows, or integrations as active.
- [ ] 1.3 Import and reconcile the ADR catalogue; validate dependencies and cross-references.
- [ ] 1.4 Finalize the accepted Domain/Core boundary before any code migration.
- [x] 1.5 Reconcile the archive-only ADR-028 proposal with the active task-branch/PR policy; preserve historical GOV-01.
- [x] 1.6 Run `tools/docs_audit.sh` and verify the Documentation Governance workflow on `9213e4e96e3a3a680fa39d02935208958238b229` (run `45704375790`, `completed/success`).
- [x] 1.7 Establish provider-neutral AI agent roles, least-privilege permissions, safety policy, evaluation protocol, toolchain guidance, and six portable skills.

The live `docs/adr/` directory contains no accepted ADR records. Reference archives include conflicting candidates (including two differently titled ADR-005 records), so 1.3–1.4 remain open pending a source-by-source review and owner decisions; see `docs/adr/README.md`. Item 1.5 is complete: the ADR-028 proposal was reconciled with the active task-branch/PR policy without importing or accepting the archived ADR. Do not import other records in bulk or infer acceptance.

## Phase 2 — Domain and Core architecture

- [x] 2.1 Domain exists at `src/CostOfStaying.Domain/` and targets `netstandard2.1`.
- [x] 2.2 Core exists at `src/CostOfStaying.Core/` and targets `netstandard2.1`.
- [x] 2.3 Domain uses `IMatchClock`; deterministic `ManualClock` support exists for tests.
- [ ] 2.4 Review the future Domain/Core boundary against the accepted ADR set.
- [ ] 2.5 Do not migrate or merge projects until the decision and implementation plan are approved.
- [ ] 2.6 Verify Unity compatibility after a Unity project and editor version exist.

## Phase 3 — Automated tests

- [x] 3.1 Domain NUnit tests exist and target `.NET 10`.
- [x] 3.2 Core NUnit tests exist and target `.NET 10`.
- [x] 3.3 Deterministic clock test support exists.
- [x] 3.4 Regression coverage exists for match lifecycle, timing, voting, input validation, and command admission.
- [x] 3.5 Obtain successful GitHub Actions runs for both test lines and record the tested commit SHA (`1b209b79261cba617bb68615746f115970422a8f`; follow-ups passed on `9213e4e96e3a3a680fa39d02935208958238b229` and `2e0304bf5151b77b618053f664efaf5ad6efdef5` and `ad22b9ddb21ca48f9e30aa7f3560cf3e56f632c4`; see `docs/operations/GITHUB_TOOLING.md`).
- [ ] 3.6 Add cross-language tests only if a real C#↔Python parity contract is specified. The current `test_parity.py` does not provide this.

Current main SHA `5949e915626c87cf10259782bdf063527206305e` passed Domain and Python CI (run `46324533134`), Core CI (.NET 10) (run `46324533133`), and Documentation Governance (run `46324533105`). Previous local reports remain historical and are not substitutes for current GitHub Actions evidence.

## Phase 4 — Development tools

- [x] 4.1 Python balance simulator and parameter sweep exist as exploratory tools.
- [x] 4.2 Simulated-playtest harness exists; its output is not human-playtest evidence. A bounded one-session smoke test now runs in Domain/Python CI (`tools/playtest/test_smoke.py`); see `docs/operations/ARCHIVE_RECONCILIATION_STAGE75_PLAYTEST_AUDIT_CI_INTEGRATION_2026-11-27.md`.
- [ ] 4.3 Review and import `tools/audit.py`, GitHub configuration tests, and repository setup helpers. The live `tools/` tree currently has no `tools/audit.py`, `tools/github_config_tests/`, or standalone setup helpers; do not claim these are active or import archive-only candidates without provenance review.
- [ ] 4.4 Define and test bot-voting assumptions before interpreting outcome distributions as balance evidence.

## Phase 5 — CI/CD

- [x] 5.1 Add a Domain/Python workflow at `.github/workflows/ci.yml`.
- [x] 5.2 Add a separate Core workflow at `.github/workflows/core-ci.yml` using `.NET 10`.
- [x] 5.3 Configure the Domain `.NET 10`, Python regression, and Core `.NET 10` test commands.
- [x] 5.4 Verify successful GitHub Actions runs and fix any environment-specific failures; the two test workflows succeeded on `1b209b79261cba617bb68615746f115970422a8f`, `9213e4e96e3a3a680fa39d02935208958238b229`, and `2e0304bf5151b77b618053f664efaf5ad6efdef5` and `ad22b9ddb21ca48f9e30aa7f3560cf3e56f632c4`. On `ad22b9d`, Domain/Python run `45786760809`, Core run `45786760709`, and Documentation Governance run `45786760800` succeeded; CodeQL dynamic run `45786760616` also completed successfully. Current main SHA `5949e915626c87cf10259782bdf063527206305e` also passed all three workflows. See `docs/operations/GITHUB_TOOLING.md`.
- [ ] 5.5 Complete complementary security scanning, repository-quality checks, and dependency automation; CodeQL default setup is configured and its first analysis succeeded, but this wider work remains open.

Workflow configuration was added in the 2026-11-22 follow-up. Both workflows completed successfully on SHA `1b209b79261cba617bb68615746f115970422a8f`: [Domain/Python run 44966048222](https://github.com/ar-and-you/CostOfStaying/actions/runs/44966048222) and [Core run 44966048268](https://github.com/ar-and-you/CostOfStaying/actions/runs/44966048268). The Domain job emitted non-blocking XML-documentation warnings. The CI deliberately excludes simulated playtest sessions and absent audit utilities. See `docs/operations/GITHUB_TOOLING.md` for remaining limits and live GitHub settings.

## Phase 6 — Unity integration

- [ ] 6.1 Create/select the Unity project and verify its editor and scripting profile.
- [ ] 6.2 Define the managed-plugin integration procedure.
- [ ] 6.3 Integrate the approved library boundary.
- [ ] 6.4 Implement the Unity-side `IMatchClock` adapter.
- [ ] 6.5 Validate integration in the Unity Editor.
- [ ] 6.6 Add Unity/mobile CI only after a valid Unity project and build prerequisites exist.

## Phase 7 — Playtesting and balance

- [ ] 7.1 Review simulation assumptions and bot policies.
- [ ] 7.2 Conduct human playtest sessions under the approved consent and privacy rules.
- [ ] 7.3 Record outcomes, comprehension, quit behavior, and qualitative feedback.
- [ ] 7.4 Change balance values only through the applicable gameplay decision process.

## Proposed extensions — server and networking (NOT APPROVED)

The following work is recorded for planning visibility only. It does not change the current implementation scope or authorize implementation.

- **Proposed Phase 8 — Network/server spike:** compare candidate transports, prototype server-authoritative intent validation, reconnect and replay controls, and a network impairment test matrix. Entry requires D1/D2 and D-R2/D-R3 decisions; transport selection is D5b.
- **Proposed Phase 9 — Backend/hosting readiness:** deployment topology, observability, backup/recovery, cost and operational ownership. Hosting decision D6 blocks deployment, not local server development.
- **Proposed Phase 10 — Human playtest and pre-production exit:** apply the existing consent/privacy plan, obtain at least ten valid human sessions, review evidence and owner decisions, then evaluate D9. No balance values become approved automatically.

These proposals are tracked in [the advisory execution plan](docs/plans/ADVISORY_PLAN_2026-11-26.md). Android remains the first documented platform target; iOS is not assumed.

## Task protocol

For each task, define scope and acceptance criteria, perform only the authorized work, run available verification, and report changed paths, commands, results, and blockers. Never claim a test, build, security scan, integration, or push succeeded unless its result is observed. Keep secrets, signing material, caches, and generated playtest outputs out of Git.
