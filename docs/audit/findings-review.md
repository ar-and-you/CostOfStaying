# Findings Review — Phase 0.5

**Reference SHA:** `0deea09e0a0dabe6fd70cdd6189a6d1140978042`  
**Review status:** Initial classification complete; owner disposition is separate.

| ID | Finding | Type | Evidence / confidence |
|---|---|---|---|
| AUD-F-001 | SDK/TFM/package-management divergence | Fact + Verified Configuration Drift | Root/nested global.json, csproj and props read directly; High |
| AUD-F-002 | Python simulator is not C# parity evidence | Fact + Verified Gap | Simulator test module explicitly says it does not execute C#; High |
| AUD-F-003 | No documented human playtest execution evidence | Fact + Verified Gap | Current playtest docs distinguish automation from human sessions; High |
| AUD-F-004 | Match exposes mutable aggregate collections | Fact + Verified Design Gap | Public mutable Players, Events and Votes collections plus Player.Debuffs/CollectedEchoIds; ProcessedRequestIds is a read-only snapshot over a private set; High |
| AUD-F-005 | Match.cs is a God Object | Hypothesis / Unverified Risk | 600 lines and multiple responsibilities observed; no cohesion/coupling graph; Low |
| AUD-F-006 | Security alerts and full-history secret scan are incomplete | Evidence Missing | Alert endpoints unavailable; no full-history scan evidence on this SHA; High |
| AUD-F-007 | Repository-level branch protection was disabled in the historical baseline | Historical Fact; current state superseded | Baseline read reported `protected=false`; on 2026-12-01 GitHub rejected a direct update to main and required 3/3 status checks. Exact rules/check names remain unreadable (403); inherited organization rules remain unverified; High |
| AUD-F-008 | Git policy conflict | Fact / Governance Conflict | Committed Direct-to-main policy conflicts with requested task-branch workflow; High |
| AUD-F-009 | No tracked dedicated security/quality/architecture workflows | Fact / Gap | Workflow tree contains three tracked workflows; High |
| AUD-F-010 | Unity/mobile/transport/server/persistence runtime | Evidence Missing | No corresponding project/runtime found in inspected tree; High |
| AUD-F-011 | No accepted ADRs in docs/adr | Fact / Governance Gap | ADR README and template state none accepted; High |
| AUD-F-012 | Coverage and mutation baselines | Evidence Missing | No coverage/mutation artifacts in exact-SHA tracked CI; High |
| AUD-F-013 | Proposed Phase 1 target net8.0 is out of support | Fact + Verified Platform Lifecycle Risk | Microsoft support policy: .NET 8 ended support 2026-11-10; .NET 10 is LTS through 2028-11-14; High |

## Explicit assumptions

- The inspected GitHub default-branch tree is the repository baseline for this audit.
- Absence from this tree does not prove absence in external systems or unconnected repositories.
- Prior closure records supplied in project history remain valid unless new contrary evidence appears.

## Recommendations

- **Mandatory before Phase 1:** owner dispositions, branch-policy reconciliation, recovery/rollback readiness, and exact-SHA CI baseline.
- **Recommended:** investigate AUD-F-001/AUD-F-004/AUD-F-006/AUD-F-007 and create parity/human-test evidence plans.
- **Optional / Future:** split Match, add new workflows, set coverage/mutation thresholds, introduce telemetry and production runtime components.

No business rule is inferred or changed by this review.
