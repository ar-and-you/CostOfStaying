# Playtest Determinism Preflight — 2026-11-30

**Status:** IMPLEMENTED IN PR #19 / EXACT-SHA CI VALIDATION PENDING  
**Baseline:** `5949e915626c87cf10259782bdf063527206305e`  
**Reviewed source:** `tools/balance_simulator/simulate.py`. **Modified files:** `tools/playtest/run_sessions.py`, `tools/playtest/test_cli.py`, `tools/playtest/test_smoke.py`, `docs/quality/PLAYTEST_PLAN.md`, and this report.  
**Method:** Static source inspection followed by a bounded implementation and same-seed regression tests. Runtime evidence is claimed only for the exact PR SHA after GitHub Actions completes.

## 1. Executive result

The simulator's core uses a private `random.Random(seed)` and fixed timestep. PR #19 separates a versioned deterministic result payload from run metadata, adds canonical JSON hashing and same-seed tests, and records source/runtime provenance outside the deterministic payload. The runtime claim remains limited to same inputs and the same Python runtime; it does not extend across runtimes or languages.

**Decision:** retain current simulation and gameplay behavior. The result boundary and same-seed regression tests are implemented in PR #19; the exact final SHA must pass CI before the implementation is marked verified. Do not treat this as human playtest evidence or a balance approval.

## 2. Verified source observations (baseline and PR #19 implementation)

| Area | Observation | Consequence |
|---|---|---|
| RNG ownership | `MatchSim.__init__` creates `random.Random(seed)`; `run_match` uses that instance for transfer/vote choices. | Seeded stochastic decisions are locally reproducible in principle. |
| Time progression | `run_match` computes `dt = 1.0 / cfg["tickHz"]` and advances by a bounded loop. | The simulator uses a fixed simulation step, but does not record a full run manifest. |
| Session seed sequence | `run_sessions.py` uses `args.seed + i` for each session. | Batch sessions are reproducible only if the base seed, order, preset, configuration, and simulator version remain fixed. |
| Wall-clock metadata | Baseline harness mixed timestamp, session ID, and simulation fields. PR #19 moves timestamp/session ID into the `run` envelope; generated filenames remain artifact names outside the payload. | The `result` payload excludes wall-clock metadata; whole-file byte equality is still not expected. |
| Simulator version | Result records retain `simulator_version: "0.2"` and add `result_schema_version: 1`; the run envelope records source SHA when available. | Version remains manually maintained; schema version and source SHA improve traceability but do not automate version bumps. |
| Configuration | The deterministic result embeds the full config and `config_sha256`; the payload has a result schema version. | Configuration identity can be compared without relying on run timestamps. |
| Serialization | `canonical_json` sorts keys, uses compact UTF-8 JSON, and rejects non-finite values; `result_sha256` hashes the deterministic payload. | This is a Python-specific serialization contract, not a cross-language parity standard. |
| Existing CLI tests | `test_cli.py` covers invalid session counts, same-seed equality, seed recording, and config-digest changes. | Unit-level regression covers the deterministic result builder. |
| Existing smoke test | `test_smoke.py` checks artifact completeness and runs the CLI twice with the same seed, comparing result payloads and hashes. | It proves same-runtime repeatability for the bounded fixture only. |
| Human testing | `PLAYTEST_PLAN.md` requires at least 10 valid human sessions and consent/privacy controls. | Automated runs and CI smoke tests cannot satisfy the human-playtest gate. |

## 3. Gaps and risks

1. **Same-seed scope:** PR #19 adds unit and end-to-end same-seed comparisons for normalized outcomes, players, and ordered events; evidence is limited to the tested Python runtime.
2. **Different-seed scope:** tests verify that the seed is recorded in the result; they do not assert that a different seed must produce a different match outcome. Such an assertion would be invalid for arbitrary presets.
3. **Metadata/result boundary:** timestamps and session IDs remain in the run envelope; generated filenames remain artifact names outside the payload. All are excluded from the deterministic result.
4. **Provenance:** the run envelope records source SHA when available, Python implementation/version, platform, and UTC start time; the result contains the canonical configuration digest.
5. **Version drift:** the hard-coded simulator version can remain unchanged while behavior changes.
6. **Float and ordering contract:** result export rounds duration/event times to one decimal and vitality to two decimals; player snapshots are sorted by player ID and event order is preserved. These rules are Python-local, not cross-language parity.
7. **CI boundary:** existing CI commands now exercise same-seed unit and CLI smoke tests. They do not establish long-run determinism, C# parity, balance validity, or human playtest completion.

## 4. Implemented result contract (PR #19; no gameplay changes)

### P1 — Separate deterministic result from run metadata (implemented)

Implemented: a versioned `result` payload contains config, seed, outcome, winner, player snapshots, and ordered events. Timestamp, session ID, source SHA, Python runtime, and platform remain in a separate `run` envelope; filenames are generated separately.

### P2 — Add normalization and serialization rules (implemented)

Implemented: canonical Python JSON sorts keys, emits UTF-8, rejects NaN/Infinity, and hashes the result. Export rounds duration/event times to one decimal and vitality to two decimals; player order is sorted and event order is preserved.

### P3 — Add reproducibility regression tests (implemented; CI pending)

- Run the same preset/config/seed twice and compare normalized result objects.
- Verify event sequence and player snapshots are stable.
- Verify a modified input configuration is reflected in the manifest.
- Verify the seed is present in the result; do not assert arbitrary different seeds always produce different match outcomes.
- Verify wall-clock metadata does not leak into the deterministic result payload.

### P4 — Add run provenance (implemented)

Record full source commit SHA when available, simulator contract version, Python implementation/version, preset name, seed, and configuration digest. If the SHA cannot be determined in a local source archive, record it as unavailable rather than guessing.

### P5 — CI and artifacts (existing Python CI commands exercise the new tests)

Run the deterministic regression tests through the existing Python CI commands without adding a dependency. No CI artifact upload or human participant data is introduced by this change.

### P6 — Reassess cross-language parity separately (still owner-gated)

The simulator documentation explicitly says it is not an implementation-level mirror. Determinism within Python does not establish parity with C# Domain. Golden vectors must continue to come from the approved C# oracle, not from Python-generated expected output.

## 5. Acceptance gates

- [x] A deterministic result schema/version is documented and reviewed.
- [x] Repeated same-input runs are covered by CLI and unit regression tests; exact-SHA CI is pending.
- [x] Event order is preserved; player snapshots are sorted by player ID.
- [x] Wall-clock metadata is outside the deterministic result payload.
- [x] Seed, preset, configuration digest, simulator version, runtime, and source SHA are recorded where available.
- [x] JSON serialization rejects non-finite values with `allow_nan=False`; existing preset validation rejects non-finite config values.
- [ ] Existing CLI and smoke tests pass on the exact final PR SHA.
- [ ] CI passes on the exact final PR head SHA.
- [x] No gameplay rules, balance values, random probabilities, or simulation assumptions were changed.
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

Revert the PR #19 changes to `run_sessions.py`, `test_cli.py`, `test_smoke.py`, this report, `PLAYTEST_PLAN.md`, and the documentation index. The change is confined to the Python simulation harness and its artifact schema; it does not change gameplay rules, balance values, RNG probabilities, dependencies, workflows, or human-playtest records.
