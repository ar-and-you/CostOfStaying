---
name: network-chaos-testing
description: Design bounded deterministic chaos tests for delay loss duplication reordering disconnect and reconnect behavior.
---

# Network Chaos Testing

**Status:** PROPOSED instruction package. It does not authorize real network load, public endpoints, or production fault injection.

## Purpose and boundaries

Exercise transport and Host behavior under controlled faults while preserving deterministic evidence. Do not test public infrastructure or change reconnect policy without owner approval.

## Inputs and allowed paths

Read the transport contract, fake adapter, Host runtime, reconnect decisions, and existing chaos or parity tests. Test changes require scoped authorization.

## Dependencies

- `websocket-protocol-audit` for message contracts.
- `concurrency-race-analysis` for connection races.
- `verification-evidence` for repeatable results.

## Procedure

1. Pin the scenario matrix: delay, loss, duplication, reordering, disconnect, reconnect, and cleanup.
2. Use a deterministic fake clock and scripted fault schedule rather than sleeps or random public networks.
3. Assert command ordering, duplicate suppression, stale-message rejection, resource bounds, and cleanup after every fault.
4. Verify that reconnect does not silently change roster, voting, or gameplay state without an approved D-R3 decision.
5. Preserve the fault schedule, seed, event trace, and first failing assertion.
6. Convert confirmed defects into minimal regression tests and rerun the full relevant suite.

## Required evidence

Record scenario matrix, fake transport version, schedule, commands, traces, exit status, and exact SHA. Real-device and soak tests remain separate gates.

## References

- [Agent Skills specification](https://agentskills.io/specification)
- [WebSocket protocol audit](../websocket-protocol-audit/SKILL.md)
- [Concurrency and race analysis](../concurrency-race-analysis/SKILL.md)

## Safety and adoption record

- Source: repository transport and Host test boundaries.
- License: repository policy; no external skill is imported.
- Last verified: 2026-12-22. No chaos run is claimed.
