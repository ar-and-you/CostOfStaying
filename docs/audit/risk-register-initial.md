# Initial Risk Register

**Baseline SHA:** `0deea09e0a0dabe6fd70cdd6189a6d1140978042`  
**Status semantics:** Confirmed / Verified Risk / Verified Gap / Evidence Missing / Unverified Risk / Design Risk / Monitoring / Already Resolved.

| ID | Finding | Classification | Confidence | Initial disposition |
|---|---|---|---|---|
| R-01 | SDK/TFM/package-management divergence between Domain and Core test lanes | Verified Configuration Drift | High | Investigate compatibility before unification |
| R-02 | Python simulator is not cross-language parity evidence | Verified Gap / Evidence Missing | High | Build a real differential harness or explicitly defer parity |
| R-03 | Human playtest evidence is absent from the current tree's documented evidence | Verified Gap | High | Owner-approved playtest protocol and valid human sessions required |
| R-04 | Match aggregate exposes mutable collections | Verified Design Gap / Encapsulation Risk | High | Consumer inventory and API compatibility review |
| R-05 | Match.cs God Object claim | Unverified Risk | Low | Measure cohesion/coupling before any refactor |
| R-06 | Security alert inboxes and full-history secret scan are not verified | Evidence Missing | High | Authorized alert review and full-ref scan |
| R-07 | `main` reports `protected=false`, `protection.enabled=false`, and repository rulesets are empty; organization-level inherited rules remain unverified | Verified Gap / Operational Blocker | High | Repository administrator must enable and verify protections |
| R-08 | Current Git policy conflicts with requested task-branch execution model | Governance Conflict / Design Risk | High | Explicitly reconcile policy documents before merge |
| R-09 | No tracked dedicated security/quality/architecture workflows | Verified Gap (inventory only) | High | Decide required controls based on risk, avoid workflow proliferation |
| R-10 | No Unity/mobile/transport/server/persistence implementation found in inspected tree | Evidence Missing / Scope Gap | High | Keep these capabilities out of production claims until implemented and tested |
| R-11 | No accepted ADR records currently present in docs/adr | Verified Gap | High | Import decisions individually only after owner approval |
| R-12 | Coverage and mutation baselines are absent from current CI evidence | Evidence Missing | High | Establish baseline before choosing thresholds |
| R-13 | Domain test lane and proposed Phase 1 target use out-of-support .NET 8 | Verified Platform Lifecycle Risk | High | Revise target to .NET 10 LTS after owner acknowledgement; retain netstandard2.1 production libraries pending compatibility evidence |

## Already resolved / protected from accidental reopening

- D1 — CLOSED_RECONCILED (ADR catalogue reconciliation rules accepted; does not accept any ADR).
- GOV-01 — CLOSED as a historical Direct-to-main decision (PR #2 closed without merge); it is not the current policy. GOV-02/PR #14 is the current owner-authorized PR-only policy ([GOV-02 owner decision](../governance/GIT_POLICY_RESOLUTION.md#سجل-gov-02-النافذ--2026-12-01)) and awaits its required approving review before merge.
- D7 — Previously recorded as resolved in project history; preserve closure unless new evidence is found.
- 289-Blob restoration investigation — previously closed with 289 exact matches, 0 differing, 0 missing; do not reopen absent contrary evidence.

Risk closure requires current evidence, disposition, and owner decision where product/policy authority is involved. A new Issue or report alone does not close a risk.
