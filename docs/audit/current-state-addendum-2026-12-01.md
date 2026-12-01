# Phase 0 Historical Baseline — Current-State Addendum

**Addendum date:** 2026-12-01  
**Historical baseline covered:** `0deea09e0a0dabe6fd70cdd6189a6d1140978042`  
**Current main reference at start of remediation:** `5949e915626c87cf10259782bdf063527206305e`

## Purpose and interpretation

The 19 reports in this folder preserve a read-only snapshot of the repository at the stated historical baseline. Statements such as “main is unprotected”, “Domain tests target .NET 8”, and “Direct-to-main is the active policy” describe that snapshot only. They are not current-state assertions.

This addendum supersedes the *current-state interpretation* of those reports without rewriting their historical evidence. Use this file together with the live repository and the exact-SHA CI records below. A successful check on a PR branch does not mean the change has reached `main`.

## Current findings and dispositions

| Finding / area | Current evidence | Status |
|---|---|---|
| SDK / test TFMs (F-013) | Root SDK `10.0.100`; Domain.Tests and Core.Tests target `net10.0`; production Domain/Core remain `netstandard2.1`. PR #6 is merged. | Resolved for current baseline |
| Git policy conflict (F-008 / GOV-01) | Owner-approved PR-only policy is recorded in PR #14 as GOV-02. Historical GOV-01 is retained as history. | Reconciled in PR #14 branch; awaiting merge |
| Main protection (F-007) | GitHub rejected a direct update to `main`, stating the branch is protected and requires 3/3 status checks. A merge attempt on PR #14 was rejected because at least one approving review from a write-access reviewer is required. Full rule details and required-check names remain unreadable through the integration (403). | Protection enforced; configuration details partially UNKNOWN |
| Security / Python quality | PR #15 adds Gitleaks full-history scanning, actionlint, zizmor 1.33.1, and Ruff 0.17.6. All eight checks passed on SHA `83f5ab044fd230dc3637c920f1edab2b6a4ec471`. | Verified on PR branch; not yet on main |
| Core match isolation (F-004) | PR #16 binds CoreComposition, BetrayalLedger, and CommandAdmissionQueue to MatchId; cross-match and unbound queues are rejected. All seven checks passed on source SHA `9c99b98b19a1a8d173e0c66c511d13c81105c2e7`. | Verified on PR branch; not yet on main |
| Python/C# parity | PR #17 is a preflight only. The plan remains PLANNED; future CI must compare current C# Domain output to a C#-generated fixture and Python output to live C# output. | Not implemented; owner decision remains open |
| Simulation determinism / human playtest | The determinism report is static analysis only. No runtime determinism gate or human playtest evidence is claimed. | Open |
| Backup / rollback | The baseline reports document procedures, not a successful restore test. No restore exercise was performed in this remediation. | Open |
| Dependency alerts / Dependabot | Dependabot and Code Scanning alert reads remain unavailable. Last documented Dependabot security-update state was disabled on 2026-11-24. | UNKNOWN / owner decision required |

## Exact-SHA pull-request evidence

| PR | Branch / head SHA | Validation result | Dependency |
|---|---|---|---|
| [#14](https://github.com/ar-and-you/CostOfStaying/pull/14) | `66bba4e53a87053bbb7a9df39df678d08651b0cf` | Domain/Python, Core, Documentation Governance, CodeQL, Codacy, CodeFactor all SUCCESS. Merge rejected only by the required human approval rule. | First |
| [#15](https://github.com/ar-and-you/CostOfStaying/pull/15) | `83f5ab044fd230dc3637c920f1edab2b6a4ec471` | Domain/Python, Core, Docs, Gitleaks, actionlint, zizmor, Ruff, Codacy all SUCCESS. | After #14 |
| [#16](https://github.com/ar-and-you/CostOfStaying/pull/16) | Source SHA `9c99b98b19a1a8d173e0c66c511d13c81105c2e7` | Core, Domain/Python, Docs, Gitleaks, actionlint, zizmor, Codacy all SUCCESS. | After #15 |
| [#17](https://github.com/ar-and-you/CostOfStaying/pull/17) | `21ece7e0789e696ef49315166eb8239a7e09fd96` | Docs, Core, Domain/Python, Gitleaks, actionlint, zizmor all SUCCESS; Codacy reported 0 new issues. The branch subsequently received a workflow-only change to enable stacked PR checks; its newer head is being revalidated. | After #15 |
| [#18](https://github.com/ar-and-you/CostOfStaying/pull/18) | Current audit branch | Historical baseline reports plus this addendum and index links; exact-head CI is pending. | After #17 |

The check names and run records are attached to the listed SHAs. Do not transfer these results to a different SHA or to `main`.

## Authorization and scope

On 2026-12-01 the owner explicitly authorized P3 documentation changes, P4 source/tests/tooling changes, P5 specified validation, and P6 repository updates subject to GitHub enforcement. The subsequent full delegation applies to contradiction remediation and repository quality/security work, not to silently changing gameplay design.

No gameplay formulas, balance values, Domain public APIs, production library TFMs, secrets, Dependabot settings, or GitHub protection settings were changed in this sequence. No force push, direct protected-branch write, or protection bypass was performed.

## Remaining gates

1. Obtain at least one approving review from a reviewer with write access on PR #14. The PR author cannot satisfy a self-review requirement.
2. Merge in dependency order: PR #14 → PR #15 → PR #16 and PR #17 → PR #18. Rebase/retarget stacked PRs only after their bases merge, then rerun checks on the final heads.
3. Keep F-002 (trusted actor/player identity and roster validation), F-003 (retention/capacity decisions), parity scope, backup/restore validation, Dependabot alert review, and human playtesting open until their separate evidence and owner decisions exist.
4. Phase 0.99 remains NO-GO for broad production/feature rollout until recovery, operational, and product-specific gates are independently satisfied. This does not invalidate the already authorized, bounded documentation/security/Core-isolation remediation.

## Rollback

The audit pack is documentation-only. Revert the audit-document commit and its index additions to remove this historical baseline pack. Do not delete the underlying historical evidence or rewrite Git history.
