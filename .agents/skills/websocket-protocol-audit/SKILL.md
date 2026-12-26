---
name: websocket-protocol-audit
description: Audit WebSocket message boundaries ordering sequencing validation and backpressure against an explicit protocol contract.
---

# WebSocket Protocol Audit

**Status:** PROPOSED for a future transport contract. The current repository does not establish a production WebSocket implementation.

## Purpose and boundaries

Review message framing, ordering, sequencing, validation, and flow control without opening network connections or choosing a provider.

## Inputs and allowed paths

Read the protocol contract, Host/Server.Runtime adapters, serialization code, threat model, and deterministic transport tests when present.

## Dependencies

- `authoritative-server-review` for trust boundaries.
- `concurrency-race-analysis` for connection and command races.
- `verification-evidence` for reproducible evidence.

## Procedure

1. Define the message envelope, schema version, sequence namespace, and ordering guarantee.
2. Test fragmented and combined frames, invalid UTF-8/JSON, oversized messages, duplicate fields, and unknown versions.
3. Verify sequence gaps, duplicates, reordering, stale messages, and reconnect replay behavior.
4. Check bounded queues, backpressure, cancellation, cleanup, and resource limits before deserialization.
5. Confirm that transport metadata never becomes gameplay authority.
6. Record unsupported protocol features as `TBD`, not as implemented.

## Required evidence

Use deterministic fake transports and exact message fixtures. Record protocol version, test commands, malformed inputs, expected rejection, and SHA. Real socket and device tests require separate approval.

## References

- [Agent Skills specification](https://agentskills.io/specification)
- [Authoritative server review](../authoritative-server-review/SKILL.md)
- [Concurrency and race analysis](../concurrency-race-analysis/SKILL.md)

## Safety and adoption record

- Source: future protocol contract and repository transport boundaries.
- License: repository policy; no external skill is imported.
- Last verified: 2026-12-22. No production WebSocket audit is claimed.
