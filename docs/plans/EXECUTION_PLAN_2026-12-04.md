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
- [x] Add per-configuration duration summaries and Wilson outcome-rate intervals as a non-behavioral analysis enhancement, with focused tests and an existing-CI test step. Implemented on PR #52, current head `39bfec23f9f9a8752b6a743702e2277105ff93d1`. On that exact SHA, Domain/Python (run `47239226465`), Core (run `47239226498`), Documentation Governance (`47239226464`), Security & Workflow Hardening (`47239226449`), Security and maintenance research (`47239226378`), Python Quality (`47239226576`), CodeQL, Codacy, and CodeFactor report success. The full-history Gitleaks job is skipped on PR events; the change remains open pending review/merge. The generated sweeps are synthetic exploratory evidence only.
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


## 9. Live repository re-audit and execution log — 2026-12-04 18:29 (+02:00)

This section supersedes stale PR/check snapshots above only where it names a newer exact head. It does not change any owner decision or work status.

### Live baseline

- `main` remains at `a995151ccc4b45b50ce6897b012c436bbcf7229f` during this audit. This execution plan is still carried by open PR #51 and is not yet present on `main`.
- The current repository metadata read reports `permissions.push=true` and `permissions.admin=true`, while an earlier repository note records `admin=false`; the branch metadata read returned `protected=false` and an empty ruleset list, but the branch-protection endpoint returned 403. This permission/settings evidence is internally inconsistent and cannot establish effective branch protection. It also conflicts with the recorded 2026-12-01 direct-push rejection requiring 3/3 checks. Treat enforcement as `UNKNOWN / SETTINGS_UNVERIFIED`; retain branch + PR policy, do not attempt a direct push, and do not alter settings. Branch writes on a work branch are confirmed by the commits in this PR; repository-settings authority is not confirmed.
- No local checkout, .NET command, Python command, Ruff command, or docs audit was run in this execution environment. Remote Actions evidence below is not represented as local execution.

### Active PR and exact-head status

| PR | Current head | State | Exact-head evidence / blockers |
|---|---|---|---|
| #51 — execution plan | `6e81a2de1e5cab5d5adaef8bfce16633e43ee081` | OPEN | Core, Domain/Python, Docs Governance, CodeQL, CodeFactor, PR Gitleaks, actionlint/zizmor, and dependency/security research succeeded. Codacy is `action_required` (9 minor findings). Full-history Gitleaks is skipped on PR events. |
| #52 — simulator sweep statistics | `39bfec23f9f9a8752b6a743702e2277105ff93d1` | OPEN | Domain/Python, Core, Docs, Security, Dependency Review, Ruff, CodeQL, Codacy, and CodeFactor succeeded. This is analysis tooling only; no balance approval. |
| #53 — proposed playtest scenarios | `e981fccf2cc7d96d0878f2b08cbfd3a4bf80b6d6` | OPEN | Domain/Python, Core, Docs, CodeQL, Codacy, CodeFactor, and PR Gitleaks succeeded; actionlint was still in progress at capture. No participant recruitment or sessions are authorized by this PR. |
| #56 — event-accurate tick cursor | `b9c433aa119171821310855a05b8590811b10055` | DRAFT | Domain/Python, Core, Docs, Security, CodeQL, and Codacy succeeded; CodeFactor failed with one minor finding. D-06 and D-07 remain `OPEN_OWNER_DECISION`; the PR changes both long-tick/backlog behavior and the time cursor contract. Do not promote/merge until tick backlog and Domain/Core time semantics are explicitly decided and reviewed. |
| #57 — combined Domain fixes | `2f0353c63d7d2e27949bbe49c5ae28e6b128165f` | DRAFT | Domain/Python, Core, Docs, Security, and CodeQL succeeded; Codacy is `action_required` (one high finding) and CodeFactor failed (one minor finding). Scope intersects D-03, D-04, D-06, and D-07; keep blocked pending the respective owner decisions and split/rebase review. |
| #58 — research reference | `c3c34d8aad112aafd6408563ac0493779ad7cb7d` | OPEN | Docs, Domain/Python, Core, security, dependency review, CodeQL, Codacy, and CodeFactor succeeded; PR-only full-history Gitleaks is skipped. Research reference only. |
| #59 — state vocabulary | `7359b3524787c4c2d7e09c0d062590c0bc194977` | OPEN | Docs, Domain/Python, Core, security, dependency review, CodeQL, Codacy, and CodeFactor succeeded; PR-only full-history Gitleaks is skipped. Definitions only; no gate status changes. |

The live PR listing contains 18 open PRs. Eleven target `main` from older base snapshots: #43–#45, #47–#48, #26–#29, #35, and #39. Their base snapshots are respectively `166f9b0`, `5949e91`, or `01e992b` rather than current `main`. Do not batch-merge or assume these branches are current; reconcile ancestry, duplicate scope, and source SHA individually before any integration. The seven PRs #51–#53 and #56–#59 target the current baseline SHA.

### Execution decisions

1. WP4's sweep-statistics implementation is complete on PR #52 and exact-head CI is green; it remains `IMPLEMENTED / CI-VERIFIED-ON-HEAD`, not merged and not a balance decision.
2. WP0 local verification remains `NOT RUN` because no checkout-capable local toolchain was available. Do not copy remote CI results into the local evidence column.
3. Domain behavior changes in #56/#57 are not authorized for merge by green test jobs. D-03 (public collection/API compatibility), D-04 (retention/capacity/idempotency), D-06 (long-tick/collapse backlog policy), and D-07 (Domain/Core identity/time/event contract) remain owner-controlled gates in `OPEN_DECISION_REGISTER.md`.
4. No Unity, Android, network transport, hosting, parity, balance, or human-playtest implementation is started by this audit. Their entry gates remain as specified above.
5. Next unblocked execution is a read-only test/contract coverage inventory plus exact-head review of the existing PRs. Any new behavioral patch must first be shown to preserve an already approved contract and must carry a focused regression test; otherwise prepare the decision packet and wait for the owner.
6. No PR was merged, no `main` setting was changed, no branch protection was bypassed, and no force push was used in this audit.

### Read-only source/test coverage inventory (main SHA `a995151ccc4b45b50ce6897b012c436bbcf7229f`)

The recursive Git tree was read directly from that SHA (375 tracked tree entries; not a local checkout). A source/test path inventory found:

| Area | Production source files | Test files | Test attributes found in source | Observed coverage |
|---|---:|---:|---:|---|
| Domain | 8 | 9 | 71 | Clock validation, collapse, debuff validation, identity, input/security guards, Spirit, transfer/idempotency, vitality/debuff timing, voting and endgame. |
| Core | 42 | 23 | 277 | Typed identifiers/time values, lifecycle, session/connection registries, command envelopes/sequences/admission, authorization, payload validation, cleanup, match roster/composition, and Betrayal ledger. |

The attribute counts are source-level NUnit attribute markers (including parameterized attributes); they are **not** executed test-case counts or coverage percentages. Exact CI run conclusions are recorded above; no local tests were run.

Specific coverage observations from test names and implementations:

- Domain already tests debuff expiry inside a long tick and confirms the current `Tick(deltaSeconds)` caller-delta contract. The current `main` suite does not yet expose dedicated tests for a sequence of multiple intermediate collapse events, vote deadlines crossed inside a long tick, or a persistent simulation cursor. PRs #56/#57 add/alter this area, but it is not safe to accept their changed time semantics while D-06/D-07 remain open.
- Core has focused fail-closed authorization/payload tests and ingress-pipeline revalidation tests. The proposed concrete gameplay command catalog remains `PENDING_OWNER_APPROVAL`; there are no completed concrete gameplay handlers, so these tests do not establish a full production gameplay ingress path.
- Betrayal ledger tests cover exact replay, increasing sequence, and conflicting sequence reuse. They do not establish persistence/recovery or bounded retention; F-003/D-04 remains open and no pruning/capacity behavior should be invented.
- Domain exposes five mutable public collections: `Match.Players`, `Match.Events`, `Match.Votes`, `Player.Debuffs`, and `Player.CollectedEchoIds`. `Match.ProcessedRequestIds` is instead an `IReadOnlyCollection<string>` snapshot over a private set; it is not part of the D-03 mutable-collection list. These API surfaces remain subject to the documented compatibility decision (D-03), not an unapproved cleanup task.
- The tree contains no Unity test project, Android build tests, live transport integration tests, persistence/restart integration suite, or C#↔Python parity suite. Python `test_parity.py` remains Python-only. Automated playtest tools are not human evidence.

This inventory is characterization only. It creates no new product/architecture contract and does not authorize API, time, retention, gameplay, or cross-language behavior changes.
### Domain integration overlap — explicit review note

PRs #56 and #57 are competing integration candidates, not independent changes to merge in sequence. Both modify `Match.cs` and overlapping Domain tests. PR #56 states that it carries deterministic collapse IDs and event-accurate simulation forward from earlier proposals #50/#55, and adds a persistent simulation cursor driven by the monotonic clock. PR #57 explicitly integrates the earlier #43/#44/#45 work (deterministic IDs, event-boundary tick processing, and bounded transfer idempotency) into one fresh-main branch. PR #57 therefore overlaps #56 on event-time/tick behavior and deterministic IDs, while adding the D-04 retention-window semantics. Do not merge both; choose/rework one integration path only after D-03/D-04/D-06/D-07 owner decisions and a combined review.

### Plan-PR maintenance and fresh CI

- Plan refresh commit: `1583e4a34607f37df76f386fda66550669cf0696`.
- Source/test inventory commit: `aae5cb2a716aa4746fba1c2be53bc7a046448fc1`.
- PR #51 now points to head `aae5cb2a716aa4746fba1c2be53bc7a046448fc1`, base `a995151ccc4b45b50ce6897b012c436bbcf7229f`; GitHub reports `mergeable=true`, still OPEN and non-Draft.
- On this new head, Documentation Governance run `47377403922` completed successfully. Domain/Python `47377403864`, Core `47377403861`, Security and maintenance research `47377403817`, and Security & Workflow Hardening `47377403937` were still in progress at the last read. No all-green claim is made for this updated head.



### Permission-scope clarification

The repository metadata response and older readiness note disagree about the connected identity's `admin` flag. The successful branch/file commits in PR #51 prove write access to a work branch, not permission to change branch protection, secrets, security settings, or other administrative controls. The protection endpoint remains unreadable (403), so no such setting was changed and the active PR-only policy remains in force.
