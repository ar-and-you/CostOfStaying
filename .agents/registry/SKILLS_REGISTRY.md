# Skills Registry

**Status:** ACTIVE index for repository instruction packages. A skill is guidance, not an agent process, credential, or permission grant.

## Canonical skills

| Skill | State | Purpose | Verification |
|---|---|---|---|
| `archive-reconciliation` | EXISTING | Archive provenance and duplicate review | Existing repository procedure |
| `balance-change-discipline` | EXISTING | Balance-change approval discipline | Existing repository procedure |
| `concurrency-race-analysis` | EXISTING | Shared-state, connection, and lifecycle races | Existing repository procedure |
| `documentation-governance` | EXISTING | Documentation links and provenance | Existing repository procedure |
| `domain-core-architecture-review` | EXISTING | Domain/Core/Host responsibility boundaries | Existing repository procedure |
| `domain-invariants-audit` | EXISTING | Domain and Core invariant traceability | Existing repository procedure |
| `dotnet-verification-loop` | EXISTING | .NET build and test evidence | Existing repository procedure |
| `gameplay-rules-traceability` | EXISTING | Rule-to-test traceability | Existing repository procedure |
| `independent-adversarial-review` | EXISTING | Independent falsification review | Existing repository procedure |
| `performance-profiling` | EXISTING | Baseline-first performance measurement | Existing repository procedure |
| `property-based-testing` | EXISTING | Bounded deterministic property tests | Existing repository procedure |
| `repo-baseline-audit` | EXISTING | Exact-SHA baseline and environment | Existing repository procedure |
| `security-supply-chain-review` | EXISTING | Trust, dependencies, and external tools | Existing repository procedure |
| `state-transition-analysis` | EXISTING | Lifecycle and temporal boundaries | Existing repository procedure |
| `unity-phase-gate` | EXISTING / GATED | Unity project and editor gate | No Unity project verified |
| `verification-evidence` | EXISTING | SHA-bound acceptance evidence | Existing repository procedure |
| `state-hashing-replay` | PROPOSED | First divergent tick in deterministic replay | NOT RUN |
| `authoritative-server-review` | PROPOSED | Server authority and trust boundaries | NOT RUN |
| `websocket-protocol-audit` | PROPOSED | WebSocket message and sequence audit | NOT RUN |
| `network-chaos-testing` | PROPOSED | Delay, loss, disconnect, and reconnect faults | NOT RUN |
| `server-capacity-testing` | PROPOSED | Load, soak, and resource capacity | NOT RUN |

## Proposed-name mapping

Do not create near-duplicates. Map the requested names to existing procedures unless a distinct gap remains.

| Requested name | Canonical mapping |
|---|---|
| `architecture-review` | `domain-core-architecture-review` |
| `deterministic-simulation` | `state-transition-analysis` + `property-based-testing` |
| `networking-review` | `authoritative-server-review` + `websocket-protocol-audit` |
| `security-audit` | `security-supply-chain-review` |
| `unity-development` | `unity-phase-gate` until D5a is approved |
| `mobile-qa` | PROPOSED only; no mobile project or device gate exists |
| `performance-analysis` | `performance-profiling` |
| `testing-strategy` | `property-based-testing` + `verification-evidence` |
| `systematic-debugging` | PROPOSED only; assess against `independent-adversarial-review` first |
| `verification-before-done` | `verification-evidence` |

## Adoption rule

Every new or external skill must satisfy [the adoption policy](../../docs/ai/SKILL_ADOPTION_POLICY.md) and have an entry in [the evidence matrix](EVIDENCE_MATRIX.md).
