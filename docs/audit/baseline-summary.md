# Baseline Summary and Phase 0 Decision

**Baseline SHA:** `0deea09e0a0dabe6fd70cdd6189a6d1140978042`
**Evidence collection timestamp:** 2026-11-29 22:50 UTC (2026-11-30 00:50 UTC+02:00).

## Verified baseline

- Repository inventory completed for the Git tree.
- Domain CI: 71/71 NUnit tests passed; Python simulator 11 tests passed; workflow hygiene 6 tests
  passed; simulated-playtest CLI 2 tests passed; smoke test succeeded.
- Core CI: 248/248 NUnit tests passed.
- Documentation Governance succeeded on the same SHA.
- Dynamic CodeQL run succeeded on the same SHA; alert inbox was not read.
- SDK and test-target divergence is present and documented. Additionally, the Domain test lane uses
  .NET 8, which reached end of support on 2026-11-10; Core tests already use .NET 10.
- Cross-language parity is not established.
- Human playtest execution is not evidenced.
- Match aggregate public mutable collections are exposed; God Object claim remains unverified.
- Repository-level protection is **confirmed disabled**: `/branches/main` reports `protected=false`
  and `protection.enabled=false`; repository `/rulesets` returns `[]`. Organization-level inherited
  rules remain unverified; connector permission reports admin=false.
- No local build/restore or complete dependency/secret scan was performed by this agent.

## Phase 0 acceptance

**Baseline Generated = PARTIAL / DOCUMENTED.** The ten baseline reports are being added to the audit
branch. Where the agent could not execute a local command or read a protected endpoint, the report
marks the evidence as missing rather than inventing a result.

## Go / No-Go

**NO-GO for Phase 1 implementation at this point.**

Blocking items:

1. Finding AUD-F-008 has an owner disposition of **Approved With Changes** for the task-branch/PR
   workflow only, recorded in [the dated governance
   resolution](../governance/GIT_POLICY_RESOLUTION.md#قرار-مالك-المشروع-اللاحق--اعتماد-task-branch--pull-request).
   Dispositions for AUD-F-001–AUD-F-007 and AUD-F-009–AUD-F-013 remain TBD; TBD is not approval or
   closure.
2. Repository-level `main` protection is confirmed disabled (`protected=false`,
   `protection.enabled=false`, repository rulesets `[]`); inherited organization rules and detailed
   protection settings remain unverified by this connection.
3. The policy conflict has an owner-approved resolution recorded in PR #3, including preservation of
   historical GOV-01; it is not yet merged, so the baseline `main` policy remains Direct-to-main
   until the PR is accepted.
4. Backup tag creation is not supported by the available GitHub write actions; a backup branch can
   be created but is not an independent backup.
5. Rollback tests have not yet been run.

This is not a stop to read-only audit work or preparation of approval artifacts. It is a stop to
SDK/TFM changes, source refactors, business-rule changes, security-setting changes, and merging.

# Current-state addendum — 2026-12-01

**Addendum date:** 2026-12-01
**Historical baseline covered:** `0deea09e0a0dabe6fd70cdd6189a6d1140978042`
**Current main reference at start of remediation:** `5949e915626c87cf10259782bdf063527206305e`

## Purpose and interpretation

The 10 baseline reports in this folder preserve a read-only snapshot of the repository at the stated
historical baseline; the other 9 documents record execution controls and plans derived from that
audit. Statements such as “main is unprotected”, “Domain tests target .NET 8”, and “Direct-to-main
is the active policy” describe that snapshot only. They are not current-state assertions.

This addendum supersedes the *current-state interpretation* of those reports without rewriting their
historical evidence. Use this file together with the live repository and the exact-SHA CI records
below. A successful check on a PR branch does not mean the change has reached `main`.

## Finding identifier namespaces

The Phase 0 audit's historical findings are named `AUD-F-001` through `AUD-F-013` in the imported
reports. The current governance register uses its own `F-002`, `F-003`, and `F-004` identifiers.
They are separate namespaces: `AUD-F-004` is the historical mutable-aggregate-collections finding,
while current-register `F-004` is Core MatchId/queue isolation. Do not use an unqualified ID when
referring across these registers.

## Current findings and dispositions

| Finding / area | Current evidence | Status |
|---|---|---|
| SDK / test TFMs (F-013) | Root SDK `10.0.100`; Domain.Tests and Core.Tests target `net10.0`; production Domain/Core remain `netstandard2.1`. PR #6 is merged. | Resolved for current baseline |
| Git policy conflict (AUD-F-008 / GOV-01) | Owner-approved PR-only policy is recorded in PR #14 as [GOV-02 owner decision](../governance/GIT_POLICY_RESOLUTION.md#سجل-gov-02-النافذ--2026-12-01). Historical GOV-01 is retained as history. | Reconciled in PR #14 branch; awaiting merge |
| Main protection (AUD-F-007) | GitHub rejected a direct update to `main`, stating the branch is protected and requires 3/3 status checks. A merge attempt on PR #14 was rejected because at least one approving review from a write-access reviewer is required. Full rule details and required-check names remain unreadable through the integration (403). | Protection enforced; configuration details partially UNKNOWN |
| Security / Python quality | PR #15 adds Gitleaks PR/push scanning plus a separate CLI full-history job, actionlint, zizmor 1.33.1, and Ruff 0.17.6. Domain/Python, Core, Docs, Gitleaks PR scan, actionlint, zizmor, and Ruff passed on SHA `80f858db781f016c064a858608438712ceb54174`; full-history was skipped on PR and remains pending on main. | Verified on PR branch; not yet on main |
| Core match isolation (current governance F-004) | PR #16 binds CoreComposition, BetrayalLedger, SessionRegistry, and CommandAdmissionQueue to MatchId; cross-match session-registry and queue reuse are rejected. Core/Domain/Python/Docs/Security/Codacy passed on source SHA `115408b916b9b22eff862def19fb2958c49c9fef`; a later docs-only commit is being revalidated. | Verified on PR branch; not yet on main |
| Python/C# parity | PR #17 is a preflight only. The plan remains PLANNED and implementation is conditional on the owner's explicit choice; if selected, future CI must compare current C# Domain output to a C#-generated fixture and Python output to live C# output. | Not implemented; owner decision remains open |
| Simulation determinism / human playtest | The determinism report is static analysis only. No runtime determinism gate or human playtest evidence is claimed. | Open |
| Backup / rollback | The baseline reports document procedures, not a successful restore test. No restore exercise was performed in this remediation. | Open |
| Dependency alerts / Dependabot | Dependabot and Code Scanning alert reads remain unavailable. Last documented Dependabot security-update state was disabled on 2026-11-24. | UNKNOWN / owner decision required |

## Exact-SHA pull-request evidence

| PR | Branch / head SHA | Validation result | Dependency |
|---|---|---|---|
| [#14](https://github.com/ar-and-you/CostOfStaying/pull/14) | `66bba4e53a87053bbb7a9df39df678d08651b0cf` | Domain/Python, Core, Documentation Governance, CodeQL, Codacy, CodeFactor all SUCCESS. Merge rejected only by the required human approval rule. | First |
| [#15](https://github.com/ar-and-you/CostOfStaying/pull/15) | `83f5ab044fd230dc3637c920f1edab2b6a4ec471` | Domain/Python, Core, Docs, Gitleaks, actionlint, zizmor, Ruff, Codacy all SUCCESS. | After #14 |
| [#16](https://github.com/ar-and-you/CostOfStaying/pull/16) | Source SHA `9c99b98b19a1a8d173e0c66c511d13c81105c2e7` | Core, Domain/Python, Docs, Gitleaks, actionlint, zizmor, Codacy all SUCCESS. | After #15 |
| [#17](https://github.com/ar-and-you/CostOfStaying/pull/17) | Final head `ae45500f4c9b1cf3b55b66dd8fce4a3c08fcf16d` | Domain/Python `46616441997`, Core `46616441922`, Docs `46616441984`, Security `46616441998`, Codacy `142535221972`, Gitleaks, actionlint, zizmor: all SUCCESS; Codacy reported 0 new issues. | After #15 |
| [#18](https://github.com/ar-and-you/CostOfStaying/pull/18) | Previous checked head `09c0b38983db1e2bfde7d7eb9525a822725d942b`; current docs-only update will produce a new head | Domain/Python, Core, Docs, Gitleaks, actionlint, and zizmor SUCCESS on the previous head; Codacy returned `action_required` with 3 minor issues. Revalidate after the latest index/source-reference cleanup; do not mark Codacy as passed until it returns success. | After #17 |

The check names and run records are attached to the listed SHAs. Do not transfer these results to a
different SHA or to `main`.

## Authorization and scope

On 2026-12-01 the owner explicitly authorized P3 documentation changes, P4 source/tests/tooling
changes, P5 specified validation, and P6 repository updates subject to GitHub enforcement. The
subsequent full delegation applies to contradiction remediation and repository quality/security
work, not to silently changing gameplay design.

No gameplay formulas, balance values, Domain public APIs, production library TFMs, secrets,
Dependabot settings, or GitHub protection settings were changed in this sequence. No force push,
direct protected-branch write, or protection bypass was performed.

## Remaining gates

1. Obtain at least one approving review from a reviewer with write access on PR #14. The PR author
   cannot satisfy a self-review requirement.
2. Merge in dependency order: PR #14 → PR #15 → PR #16 and PR #17 → PR #18. Rebase/retarget stacked
   PRs only after their bases merge, then rerun checks on the final heads.
3. Keep current-register F-002 (trusted actor/player identity and roster validation),
   current-register F-003 (retention/capacity decisions), parity scope, backup/restore validation,
   Dependabot alert review, and human playtesting open until their separate evidence and owner
   decisions exist.
4. Phase 0.99 remains NO-GO for broad production/feature rollout until recovery, operational, and
   product-specific gates are independently satisfied. This does not invalidate the already
   authorized, bounded documentation/security/Core-isolation remediation.

## Rollback

The audit pack is documentation-only. Revert the audit-document commit and its index additions to
remove this historical baseline pack. Do not delete the underlying historical evidence or rewrite
Git history.

## Related audit documents

The following 18 reports and control documents form the remainder of this 19-document historical
Phase 0 package:

- [Repository inventory](repository-inventory.md)
- [Architecture baseline](architecture-baseline.md)
- [Backup baseline](backup-baseline.md)
- [Build baseline](build-baseline.md)
- [Change impact matrix](change-impact-matrix.md)
- [CI audit](ci-audit.md)
- [Dependency audit](dependency-audit.md)
- [Documentation audit](documentation-audit.md)
- [Execution readiness](execution-readiness.md)
- [Execution scope](execution-scope.md)
- [Findings approval](findings-approval.md)
- [Findings review](findings-review.md)
- [Framework audit](framework-audit.md)
- [Initial risk register](risk-register-initial.md)
- [Rollback validation](rollback-validation.md)
- [Success metrics](success-metrics.md)
- [Test audit](test-audit.md)
- [Approved work items](approved-work-items.md)



## Owner-authorized remediation update — 2026-12-01

The owner explicitly authorized bounded P3/P4/P5/P6 contradiction-remediation and
repository-quality/security work. PR #14–#18 are task-branch work only; none of their results is
attributed to main until merged. The default 20-file budget exceptions for PR #15 (22 files) and PR
#16 (27 files) are recorded in `execution-scope.md` with their cohesive-change rationale. No
gameplay/balance changes, unresolved product decisions, Dependabot/security-setting changes, or
protection bypasses are included.
