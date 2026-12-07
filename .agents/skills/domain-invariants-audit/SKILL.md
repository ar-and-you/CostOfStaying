---
name: domain-invariants-audit
description: Inventory and verify Domain/Core invariants against live code, specifications, and tests without changing gameplay or architecture decisions.
---

# Domain Invariants Audit

## Purpose

Produce an evidence-backed inventory of state and behavioral invariants for the current repository SHA. This is an audit procedure, not a claim that the code is correct and not permission to change behavior.

## Required baseline

1. Confirm branch, exact HEAD SHA, and clean/dirty state when a local checkout is available.
2. Read `AGENTS.md`, active governance, `docs/02_GAME_RULES_SPECIFICATION.md`, `docs/architecture/DOMAIN_CORE.md`, relevant ADRs, and the Domain/Core architecture review skill.
3. Inspect the actual project files, public APIs, tests, and workflows at the same SHA. Treat archives and stale reports as leads only.
4. Keep Domain and Core as separate models. Do not infer an adapter or equivalence from similar names.

## Audit procedure

1. Inventory aggregates, entities, value objects, collections, lifecycle enums, clocks, identifiers, and externally callable mutators.
2. Extract candidate invariants from executable guards and state transitions. Separately list specification invariants and owner-approved decisions.
3. For each invariant, record:
   - stable ID and concise statement;
   - owner (Domain, Core, host/application, or owner decision);
   - source path and symbol;
   - preconditions, postconditions, and failure behavior;
   - mutation surface and lifecycle scope;
   - tests that assert the invariant directly;
   - gaps, counterexamples, and confidence.
4. Classify every statement as `APPROVED`, `PROPOSED`, `PROPOSED FOR PLAYTEST`, `IMPLEMENTED`, `VERIFIED`, or `TBD` only when the repository evidence supports that status. Implementation does not imply approval; a passing unit test does not imply integration verification.
5. Examine boundary values, null/empty/oversized inputs, duplicate requests, repeated calls, overflow, expiration, partial failure, cleanup, and public mutable collection exposure.
6. Compare source behavior to tests. Flag tests that only check setup or counts when the invariant requires a state/value/side-effect assertion.
7. Identify invariants that cross Domain/Core boundaries. State explicitly when identity, time, lifecycle, event ordering, or vitality representations have no accepted adapter/contract.
8. Propose the smallest missing tests. Prefer deterministic NUnit tests already used by the repository; do not add packages or mutate gameplay values.
9. Produce a prioritized invariant register and a gap-to-test matrix.

## CostOfStaying-specific cautions

- Domain currently models gameplay in `CostOfStaying.Domain`; Core currently models identity, command/session, lifecycle, and account primitives separately.
- Domain `Player.Vitality` is `double`; legacy Core `VitalityAccount` uses `uint`. ADR-101 assigns Domain as the sole gameplay source; do not assume equivalence, rounding, or conversion. The legacy account registry/factory removal is tracked in PR #121.
- D-03 is accepted and implemented through ADR-105/PR #106: `Match.Players`, `Events`, `Votes`, and `Player.Debuffs` expose read-only wrappers; Echo membership is query-only. Verify every public surface against the current SHA, but do not report these collections as publicly mutable. Host immutable projections/revision and owner-only access are still separate requirements.
- Domain transfer request idempotency is per match/source behavior as implemented; inspect retention/eviction before describing its guarantee.
- Core single-writer comments do not establish thread safety for the whole application or for Domain. `TrustedMatchRuntime` is a partial merged Host boundary for selected operations only; typed handlers, complete ingress/session binding, atomicity, multi-match lifecycle, and persistence/recovery remain gaps.
- The rules specification is `PROPOSED FOR PLAYTEST`; proposed values are not approved balance.

## Output format

Return:

1. baseline SHA and inspected scope;
2. invariant register with source/test evidence;
3. mismatches and untested invariants ranked by severity/confidence;
4. missing-test proposals with exact target test files;
5. owner decisions marked `TBD`;
6. explicit limitations and checks not run.

Do not edit source, tests, gameplay specifications, balance values, ADRs, or architecture boundaries as part of this audit. Any implementation requires separate scoped authorization and an independent review.
