# Playtest Determinism Preflight — 2026-11-30

**Status:** PRE-FLIGHT / IMPLEMENTATION NOT STARTED  
**Baseline:** `5949e915626c87cf10259782bdf063527206305e`  
**Scope:** `tools/playtest/run_sessions.py`, `tools/playtest/test_cli.py`, `tools/playtest/test_smoke.py`, `tools/balance_simulator/simulate.py`, and `docs/quality/PLAYTEST_PLAN.md`.  
**Method:** Static source inspection of the exact baseline files. No local Python execution was available in this hosted review, so no runtime result is claimed.

## 1. Executive result

The current simulator has a deterministic core when given the same preset, configuration, seed, and runtime: `MatchSim` constructs a private `random.Random(seed)`, and `run_match` advances it through a fixed timestep derived from `tickHz`. The session harness, however, mixes simulation output with wall-clock metadata and does not yet prove repeatability of the serialized simulation result.

**Decision:** retain the current simulation and gameplay behavior. Before using its output as a reproducibility or CI evidence artifact, add a deterministic result boundary and explicit same-seed regression tests. Do not treat this as human playtest evidence or a balance approval.

## 2. Verified source observations

| Area | Observation | Consequence |
|---|---|---|
| RNG ownership | `MatchSim.__init__` creates `random.Random(seed)`; `run_match` uses that instance for transfer/vote choices. | Seeded stochastic decisions are locally reproducible in principle. |
| Time progression | `run_match` computes `dt = 1.0 / cfg["tickHz"]` and advances by a bounded loop. | The simulator uses a fixed simulation step, but does not record a full run manifest. |
| Session seed sequence | `run_sessions.py` uses `args.seed + i` for each session. | Batch sessions are reproducible only if the base seed, order, preset, configuration, and simulator version remain fixed. |
| Wall-clock metadata | The harness calls `time.strftime` and embeds the timestamp in session IDs, filenames, and `started_at`. | Whole-file byte equality across runs is not expected, even if the simulation is identical. |
| Simulator version | Session records contain the literal `simulator_version: "0.2"`. | This is not tied to a source revision or an automatically maintained version contract. |
| Configuration | The full preset configuration is embedded in each session record. | Useful provenance, but no canonical config hash or explicit schema/version is recorded. |
| Serialization | JSON is written with indentation and UTF-8; no canonical deterministic serialization contract is declared. | Consumers should not compare raw files as a parity oracle until normalization is specified. |
| Existing CLI tests | `test_cli.py` checks only rejection of zero and negative session counts. | No seed reproducibility, changed-seed, or output normalization test is present there. |
| Existing smoke test | `test_smoke.py` checks artifact existence and a few metadata fields for one seed. | It proves a bounded CLI smoke path only, not deterministic equivalence. |
| Human testing | `PLAYTEST_PLAN.md` requires at least 10 valid human sessions and consent/privacy controls. | Automated runs and CI smoke tests cannot satisfy the human-playtest gate. |

## 3. Gaps and risks

1. **No same-seed regression:** no test currently runs the simulation twice with identical inputs and compares normalized outcomes, players, and ordered events.
2. **No different-seed sanity test:** the test suite does not check that seed changes are actually passed through the simulation. A different seed is not guaranteed to produce a different outcome, so this must be tested on a carefully chosen deterministic fixture rather than asserted for arbitrary production presets.
3. **Metadata/result coupling:** wall-clock timestamps and generated filenames make complete artifact comparison noisy.
4. **Incomplete provenance:** records do not capture the full Git commit SHA, Python version, platform/runtime details, or a canonical configuration digest.
5. **Version drift:** the hard-coded simulator version can remain unchanged while behavior changes.
6. **Float and ordering contract:** no explicit precision/rounding policy or canonical event ordering contract is declared for cross-run comparison.
7. **CI boundary:** current CI runs the CLI regression and a one-session smoke test. Those checks do not establish long-run determinism, C# parity, balance validity, or human playtest completion.

## 4. Recommended implementation sequence (no gameplay changes)

### P1 — Separate deterministic result from run metadata

Introduce a stable, versioned simulation-result payload containing only deterministic fields: normalized configuration, seed, outcome, winner, player snapshots, and ordered events. Keep wall-clock timestamp, output directory, and generated filenames in a separate run envelope. Do not remove useful provenance.

### P2 — Add normalization and serialization rules

Define explicit schema/version, finite-number requirements, float precision, null handling, stable player ordering, stable event ordering, and UTF-8 JSON serialization. Preserve exact source values internally; apply rounding only at the documented export boundary.

### P3 — Add reproducibility regression tests

- Run the same preset/config/seed twice and compare normalized result objects.
- Verify event sequence and player snapshots are stable.
- Verify a modified input configuration is reflected in the manifest.
- Add a deterministic test fixture where a selected seed difference is known to alter a stochastic decision; do not assert arbitrary seeds always produce different match outcomes.
- Verify wall-clock metadata does not leak into the deterministic result payload.

### P4 — Add run provenance

Record full source commit SHA when available, simulator contract version, Python implementation/version, preset name, seed, and configuration digest. If the SHA cannot be determined in a local source archive, record it as unavailable rather than guessing.

### P5 — CI and artifacts

Run the deterministic regression tests in the existing Python CI job without adding a dependency. Upload only bounded, non-sensitive diagnostic artifacts when useful. Keep CI outputs separate from human participant data.

### P6 — Reassess cross-language parity separately

The simulator documentation explicitly says it is not an implementation-level mirror. Determinism within Python does not establish parity with C# Domain. Golden vectors must continue to come from the approved C# oracle, not from Python-generated expected output.

## 5. Acceptance gates

- [ ] A deterministic result schema/version is documented and reviewed.
- [ ] Repeated same-input runs produce equal normalized result objects.
- [ ] Event and player ordering is stable and tested.
- [ ] Wall-clock metadata is excluded from deterministic result comparison.
- [ ] Seed, preset, configuration digest, simulator version, runtime, and source SHA are recorded where available.
- [ ] Negative/non-finite inputs are rejected or explicitly covered by existing validation; no silent coercion is introduced.
- [ ] Existing CLI and smoke tests remain green.
- [ ] CI passes on the exact final PR head SHA.
- [ ] No gameplay rules, balance values, random probabilities, or simulation assumptions were changed without a separate product decision.
- [ ] Human-playtest requirements remain separate and are not marked complete by automated simulation.

## 6. Explicit non-claims

This preflight does not claim:

- deterministic behavior has been runtime-verified;
- Python/C# parity exists;
- the simulator models production gameplay faithfully;
- a human playtest has occurred;
- game balance is approved;
- the current CI has been rerun for this branch.

## 7. Rollback

This is a documentation-only preflight. Revert this report and its index entry to roll it back. No runtime code, gameplay behavior, test expectation, dependency, workflow, or human-playtest record is changed.
