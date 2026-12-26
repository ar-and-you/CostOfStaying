---
name: state-hashing-replay
description: Find the first divergent tick in deterministic state replay and preserve reproducible hash evidence.
---

# State Hashing and Replay

**Status:** PROPOSED instruction package. It does not prove that a replay harness or canonical state hash exists.

## Purpose and boundaries

Find the first tick where two deterministic executions diverge. Do not change gameplay rules, balance values, clocks, or production code during analysis.

## Inputs and allowed paths

Read the exact source SHA, Domain/Core/Host implementations, parity fixtures, golden snapshots, and test logs. Writes require a separately approved test or tooling task.

## Dependencies

- `state-transition-analysis` for temporal boundaries.
- `property-based-testing` for bounded replay cases.
- `verification-evidence` for SHA-bound results.

## Procedure

1. Pin the SHA, runtime, seed, clock source, tick interval, and input event sequence.
2. Define the canonical snapshot and hash algorithm before comparing runs. Record field ordering, numeric formatting, collection ordering, and event ordering.
3. Replay the identical input twice and require identical hashes before treating the harness as deterministic.
4. Compare snapshots and events after every tick. Stop at the first mismatch and preserve the preceding matching tick.
5. Report the first divergent tick, input command, expected and actual hashes, state diff, and minimal reproducer.
6. Reduce the case without changing its meaning, then convert it into a deterministic regression test when authorized.

## Required evidence

Record commands, runtime versions, seed, tick count, hash algorithm, raw outputs, exit status, and exact SHA. A Python-only result is not C# parity evidence.

## References

- [Agent Skills specification](https://agentskills.io/specification)
- [State transition analysis](../state-transition-analysis/SKILL.md)
- [Property-based testing](../property-based-testing/SKILL.md)
- [Verification evidence](../verification-evidence/SKILL.md)

## Safety and adoption record

- Source: this repository's Domain, Core, Host, and `tests/parity/` paths.
- License: repository policy; no external skill is imported.
- Last verified: 2026-12-22. Replay harness coverage remains `NOT VERIFIED` until executed.
