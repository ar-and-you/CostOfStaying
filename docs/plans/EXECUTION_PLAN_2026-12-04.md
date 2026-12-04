# Execution Plan — 2026-12-04

**Status:** `PROPOSED — NON-BINDING`  
**Repository:** `ar-and-you/CostOfStaying`  
**Baseline branch / SHA:** `main` / `a995151ccc4b45b50ce6897b012c436bbcf7229f`  
**Reviewed:** 2026-12-04  
**Scope:** Pre-production C# Domain/Core, NUnit, Python simulation, CI, and governance. No Unity runtime or engine code.

> This plan is an execution map, not an ADR, product decision, balance approval, or authorization to cross an owner-controlled decision gate. Preserve the current Domain/Core split and all gameplay values until the relevant owner decisions are recorded.

## 1. Baseline evidence

### Repository structure and state

- The live default branch is `main`; the inspected Git tree contains 375 entries.
- `src/CostOfStaying.Domain/` and `src/CostOfStaying.Core/` are separate `netstandard2.1` libraries.
- Domain and Core NUnit projects target `.NET 10`; the root `global.json` selects the SDK.
- Domain currently models Vitality as `double`; Core's `IVitalityAccount` uses `uint`. Domain has `Dead` and transitions to `Spirit`; the Core lifecycle has separate lifecycle concepts. These are observed contract differences, not a mandate to merge.
- Python balance simulation is an exploratory model, not a line-by-line Domain port. `test_parity.py` tests Python only.
- The playtest harness produces synthetic runs. CI smoke tests do not count as human playtests.
- No Unity project, Android build, live transport adapter, or dedicated-server executable exists in the inspected tree.
- The ADR directory contains `.gitkeep`, `ADR_TEMPLATE.md`, and `README.md`; it contains no accepted ADR records. The ADR index records the competing archived ADR-005 candidates and reserved ADR-024 gap. No archive-only ADR is active by virtue of its presence.

### Exact-SHA CI evidence

On baseline `a995151ccc4b45b50ce6897b012c436bbcf7229f`, the following push-triggered GitHub Actions runs were returned as `completed / success`:

| Workflow | Run ID |
|---|---:|
| Core CI (.NET 10) | 47232301187 |
| Domain and Python CI | 47232301159 |
| Security and maintenance research | 47232301127 |
| Security & Workflow Hardening | 47232301138 |
| Documentation Governance | 47232301107 |

These results verify only the jobs in those runs on this SHA. They do not establish local execution, Unity/mobile/network readiness, gameplay balance, human playtesting, or absence of security alerts.

### Local verification limitation

A local clone was attempted but the execution environment could not resolve `github.com`. Consequently no local `.NET`, Python, Ruff, or documentation-audit command is claimed as run in this review. The exact-SHA Actions results above are remote CI evidence, not a substitute for recording local command results where required.

## 2. Governance and decision gates

| Gate | Current state | Work allowed before decision | Blocked until owner decision |
|---|---|---|---|
| D1 — ADR catalogue reconciliation | CLOSED_RECONCILED | Preserve owner-approved archive reconciliation rules and provenance | Importing any candidate ADR still requires an individual owner decision |
| D2 — Domain/Core contract | Open / proposed | Read-only API mapping, compatibility analysis, contract test design | Project merge/migration, Vitality conversion, lifecycle remapping |
| D3 — Git policy | Active branch + PR policy | Short-lived branch and PR workflow | Changing protection, required checks, or merge policy |
| D-R1..D-R7 — product rules | Open | Characterize existing code and tests | Changing win condition, lifecycle, reconnect, voting, balance, Spirit economy, camera rules |
| Python/C# parity owner gate | Pre-flight NO-GO; owner choice pending | Maintain accurate non-parity labels; document drift | Golden vectors, exporter, cross-language CI, Python contract changes specifically for parity |
| D7/D8 — privacy and human playtest | D7 APPROVED (LIMITED SCOPE); D8 READY_FOR_DRAFTING | Draft and review the human-playtest protocol; prepare non-sensitive tooling | Collecting participant data or starting sessions before consent/withdrawal/deletion controls and remaining privacy/legal/operational reviews are complete |
| D5a/D5b/D6 — Unity, transport, hosting | Not selected | Requirements and evaluation criteria | Selecting final engine/version, transport, hosting, or implementing Unity runtime |

The active Git rule is branch + PR to protected `main`. Do not push directly to `main`, bypass checks, or merge a PR without the separate required review/approval.

## 3. Research synthesis and project-specific application

1. **Renderer-independent deterministic core.** The RTSEngine project describes a tick-based C# simulation separated from rendering and networking, with replayability as a design goal ([RTSEngine](https://github.com/AndreaMacaluso/RTSEngine)). Adopt only the separation and replay-test principle: keep Domain free of Unity APIs and keep adapters outside the library. Do not import its ECS, lockstep, or fixed-point design.
2. **Determinism must be specified, not inferred from a seed.** Microsoft documents seeded `System.Random` sequences for replay/testing but explicitly notes sequences can differ across .NET versions ([.NET Random](https://learn.microsoft.com/en-us/dotnet/api/system.random?view=net-10.0)). Python likewise documents reproducibility conditions and limits across versions/threads ([Python random](https://docs.python.org/3/library/random.html)). For this project, same-runtime Python reproducibility and future cross-language parity remain separate contracts. Use explicit event vectors for any future C#↔Python comparison; do not compare two language PRNG streams as if they were equivalent.
3. **Floating-point policy requires measurement.** C# `float`/`double` use IEEE 60559 representations, but the language specification allows some intermediate precision variation ([C# floating-point types](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-specification/types)). Retain current `double` behavior; do not introduce fixed-point or an arbitrary epsilon. If parity is owner-approved, measure drift on the actual shared scenarios and document normalization/tolerance.
4. **Simulation output needs provenance and uncertainty.** The Game-Economy-Simulator repository demonstrates seeded Monte Carlo configuration and repeatable runs ([Game-Economy-Simulator](https://github.com/Rytsia1/Game-Economy-Simulator)). Adapt the reproducibility principle, not its mechanics: preserve seeds/config digests/source revisions, report sample size and uncertainty for sweeps, and label all outputs exploratory. Do not infer approved balance from bot distributions.
5. **Networking is a later adapter concern.** FishNet describes a server-authoritative model and dedicated-server deployment ([FishNet overview](https://fish-networking.gitbook.io/docs), [dedicated server guide](https://fish-networking.gitbook.io/docs/tutorials/simple/building-a-dedicated-server)). This supports evaluating server authority as a future requirement, not selecting FishNet now or claiming that Core is already a server.
6. **Keep ADRs short, immutable after acceptance, and discoverable.** Martin Fowler's ADR guidance recommends one decision per record, status, rationale, consequences, alternatives, and superseding rather than rewriting accepted records ([ADR guidance](https://martinfowler.com/bliki/ArchitectureDecisionRecord.html)); the original adr-tools workflow keeps records in source control ([adr-tools](https://github.com/npryce/adr-tools)). Apply this through the existing `docs/adr/ADR_TEMPLATE.md` and index; do not create or accept an ADR merely to fill the directory.

## 4. Work packages and deliverables

### WP0 — Baseline and repository inventory

- [x] Read `AGENTS.md`, `README.md`, `CONTRIBUTING.md`, `docs/README.md`, ADR index, governance register, roadmap, and existing advisory plan.
- [x] Inspect the live recursive Git tree, source/test/tool paths, and all ten tracked workflow names.
- [x] Capture baseline SHA and exact-SHA CI run IDs.
- [ ] Run the local command matrix in a checkout-capable environment and append exact outputs, SDK/runtime versions, and SHA. Do not backfill local results from Actions.

### WP1 — ADR candidate governance and selective import (owner-gated)

- Reuse the existing normalized candidate catalogue in `docs/operations/ARCHIVE_RECONCILIATION_STAGE71_ADR_CATALOGUE_NORMALIZATION_2026-11-27.md` and provenance triage in stage 22; do not create a duplicate inventory. Refresh source fingerprints only if new archive inputs or corrected provenance arrive.
- Preserve both ADR-005 candidates and the reserved ADR-024 gap exactly as the current reconciliation record requires; do not bulk-import archive-only ADRs.
- D1 is already CLOSED_RECONCILED; prepare a decision packet for D2 and any individually selected ADR candidates. Import only individually reconciled and explicitly accepted decisions.
- Update `docs/adr/README.md`, `docs/README.md`, `POLICY_REGISTER.md`, and `ROADMAP.md` only when a real decision/status change occurs.

### WP2 — Domain/Core contract and compatibility (D2-gated)

- Build a read-only contract matrix covering identifiers, Vitality units/ranges/precision, player lifecycle, match lifecycle, time ownership, events, validation, error/result codes, and ownership of authoritative state.
- Map every public interface and factory in Core to its caller/host responsibility; identify which checks are absent by design and which are required at an adapter boundary.
- Draft migration alternatives and rollback strategy. Do not change either project boundary or data representation before D2.
- After D2: add contract tests and migration tests first; then implement only the accepted mapping.

### WP3 — NUnit and deterministic Domain/Core tests

- Audit coverage by public behavior and boundary condition; preserve existing NUnit conventions and no new packages unless justified.
- Add tests only for characterized, existing behavior until product rules are approved.
- Prioritize deterministic clock boundaries, invalid/non-finite inputs, lifecycle transitions, replay/session cleanup atomicity, capacity boundaries, and match-scope isolation.
- Require every behavior change to have a focused regression test and exact-SHA CI.

### WP4 — Python simulator quality

- Keep `test_parity.py` explicitly described as Python-only regression coverage.
- [x] Add per-configuration duration summaries and Wilson outcome-rate intervals as a non-behavioral analysis enhancement, with focused tests and an existing-CI test step. Implemented on branch `feat/simulator-sweep-statistics`, PR #52. The initial implementation passed Domain/Python (including the sweep-statistics tests), Core, documentation governance, security/workflow hardening, and Ruff on head `011ae5b6404908c5403136aa73b9703f1c10e636`; a subsequent validation-hardening change is now at head `aeace1c7884ce236d2419f65a7b6320492514aba` and its fresh CI run is pending.
- Retain fixed-seed result and run-provenance separation.
- Validate parameter grids, sample counts, empty/invalid inputs, and deterministic serialization.
- Do not change balance values, probabilities, bot policies, or outcome rules without owner approval.
- Do not call automated sessions human playtests.

### WP5 — Cross-language parity (owner-gated NO-GO)

If the owner selects parity:
1. Use C# Domain as the sole expected-output oracle.
2. Define the shared behavior subset and explicitly exclude simulator-only behavior.
3. Build deterministic C# snapshots from fixed event vectors and stable identifiers.
4. Compare current C# against checked-in fixtures and Python against current C# output; never auto-update fixtures in CI.
5. Measure float tolerances and normalization; sort unordered collections; reject invalid serialization values.
6. Run both sides in CI and report drift distinctly from same-runtime determinism.

If the owner chooses out-of-scope, record that decision and remove any remaining ambiguous parity claims. Until then, no parity implementation starts.

### WP6 — Governance and CI drift checks

- Preserve all ten existing workflows and their least-privilege permissions/pinned Actions.
- The current documentation audit checks Markdown link validity and reachability from `docs/README.md`; it does not by itself validate ADR schema/status consistency or semantic claims. Evaluate a focused, dependency-free check for ADR index/status integrity after the owner confirms the ADR schema.
- Verify workflow triggers, branch filters, required check names, and exact-SHA runs before modifying CI.
- Review CodeQL/Dependabot/security alerts only with the required permissions; a 403 or unavailable endpoint is UNKNOWN, not a clean result.
- Record workflow name, run ID, conclusion, head SHA, and scope in verification notes.

### WP7 — Unity/network/hosting readiness (out of current implementation scope)

- No Unity runtime or engine code in this plan.
- Once D2 and product requirements are stable, define a separate Unity integration spike and evaluate target framework/IL2CPP compatibility.
- Compare FishNet, Unity NGO, and a custom transport against server authority, reconnect, abuse resistance, operations, and testability only after a working prototype exists.
- Do not create Android/Unity CI or claim dedicated-server readiness before the corresponding project/build exists.

### WP8 — Human playtest and balance (owner/privacy-gated)

- Complete consent, withdrawal, anonymization, retention, deletion verification, and operational access controls before collecting participant data.
- Keep automated bot sessions separate from human evidence.
- Follow the existing playtest plan and evidence template; review a minimum of ten valid human sessions before balance recommendations, then obtain explicit owner approval for every rule/value change.

## 5. Verification matrix

| Deliverable | Required verification | Evidence required for `VERIFIED` |
|---|---|---|
| Domain/Core code | `dotnet test` for each test project, Release build | Command output, SDK, test counts, clean/known tree, exact SHA |
| Python simulator | `python3 tools/balance_simulator/test_parity.py` and relevant playtest tests | Python version, output, exact SHA; label as Python-only |
| Documentation | `bash tools/docs_audit.sh` | Exit code/output and exact SHA |
| Workflow governance tests | `python3 -m unittest discover -s tools/github_workflow_tests -v` | Test count/output and exact SHA |
| Python lint | `ruff format --check tools/` and `ruff check tools/` | Ruff version, output and exact SHA |
| GitHub Actions | Required PR checks on the PR head and post-merge SHA | Run URLs/IDs, conclusion, head SHA, jobs |
| Cross-language parity | C# oracle + Python comparison suite | Shared vectors, tolerance contract, both comparisons green on exact SHA |
| Human playtest | Approved protocol and valid participant records | Consent/deletion evidence and owner-reviewed session set |

Do not mark any item `VERIFIED` based only on file presence, a proposed plan, a prior SHA, or a simulator run.

## 6. Recommended execution order

1. Finish local baseline verification on `a995151ccc4b45b50ce6897b012c436bbcf7229f` in an environment with repository checkout and required SDKs/tools.
2. Complete read-only contract/ADR/archive inventories; prepare owner decision packet.
3. Preserve D1's CLOSED_RECONCILED result; resolve D2 and product-rule gates through explicit owner decisions, keeping current code boundaries stable meanwhile.
4. Land narrowly scoped test/governance improvements through PRs, each with exact-SHA checks.
5. If and only if selected by the owner, implement the cross-language parity contract using C# as oracle.
6. Conduct Unity/network spikes only in their later, separately approved scope.
7. Conduct human playtests only after privacy gates; balance decisions remain owner-controlled.

## 7. Risks and open items

- **No accepted ADRs:** architectural choices remain non-binding until the owner accepts records.
- **Domain/Core type and lifecycle drift:** merging now would hard-code an unapproved conversion.
- **Python/C# semantic drift:** the current simulator is intentionally simplified; a false parity fixture would institutionalize incorrect behavior.
- **Seed/version drift:** default PRNG sequences are not a cross-runtime contract.
- **Float normalization:** arbitrary tolerance can hide real gameplay differences.
- **Security visibility:** unavailable alert endpoints cannot establish a clean security posture.
- **Verification environment:** local execution was blocked by unavailable GitHub DNS; remote CI evidence remains exact-SHA scoped.
- **Unity/network readiness:** no engine project or transport runtime exists.
- **Human evidence:** automated playtest artifacts are not participant evidence.

## 8. External references and provenance

- RTSEngine — https://github.com/AndreaMacaluso/RTSEngine — renderer-independent tick-based C# simulation and replayability; used only to support separation/replay principles.
- .NET `Random` — https://learn.microsoft.com/en-us/dotnet/api/system.random?view=net-10.0 — seeded replay/testing and version caveat; supports separating local repeatability from cross-version guarantees.
- Python `random` — https://docs.python.org/3/library/random.html — seed reproducibility constraints and version/threads caveats.
- C# language specification, floating-point — https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-specification/types — binary floating-point representation and intermediate precision caveat.
- Game-Economy-Simulator — https://github.com/Rytsia1/Game-Economy-Simulator — reproducible Monte Carlo configuration/seeds; only the methodology principle is adopted.
- FishNet documentation — https://fish-networking.gitbook.io/docs and https://fish-networking.gitbook.io/docs/tutorials/simple/building-a-dedicated-server — future server-authority/dedicated-server evaluation criteria; no library selection.
- Martin Fowler, Architecture Decision Record — https://martinfowler.com/bliki/ArchitectureDecisionRecord.html — single-decision records, rationale, consequences, alternatives, and superseding records.
- adr-tools — https://github.com/npryce/adr-tools — repository-local Markdown decision log workflow.

No external code, gameplay rule, balance value, schema, dependency, or networking package is copied into this repository by this plan.
