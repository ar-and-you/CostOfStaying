---
name: authoritative-server-review
description: Review server authority trust boundaries command admission and Domain ownership without selecting a network provider.
---

# Authoritative Server Review

**Status:** PROPOSED instruction package. It is a review procedure, not evidence of a production authoritative server.

## Purpose and boundaries

Verify that gameplay decisions remain under server-controlled ownership. Do not select a transport, authentication provider, hosting vendor, or gameplay rule.

## Inputs and allowed paths

Read the exact SHA, `Domain`, `Core`, `Host`, `Server.Runtime`, ADRs, threat models, and tests. Analysis is read-only.

## Dependencies

- `domain-core-architecture-review` for responsibility boundaries.
- `security-supply-chain-review` for trust and data-flow review.
- `concurrency-race-analysis` for serialized execution.

## Procedure

1. Identify every client-controlled field and every server-derived fact.
2. Trace command ingress from untrusted input to admission, authorization, dequeue, and Domain mutation.
3. Verify that Domain remains the gameplay authority and Core does not invent gameplay eligibility.
4. Check actor/match identity binding, roster validation, request identity, idempotency, and fail-closed behavior.
5. Test stale state, duplicate commands, cross-match input, missing policy, and unauthorized mutation.
6. Distinguish implemented controls from proposed handlers and mark missing production integration `NOT VERIFIED`.

## Required evidence

Return a trust-boundary matrix with exact paths, exploit preconditions, tests, residual risks, and owner decisions. Do not claim authority from interfaces alone.

## References

- [Agent Skills specification](https://agentskills.io/specification)
- [Domain/Core architecture review](../domain-core-architecture-review/SKILL.md)
- [Security supply-chain review](../security-supply-chain-review/SKILL.md)

## Safety and adoption record

- Source: repository architecture and security documents.
- License: repository policy; no external skill is imported.
- Last verified: 2026-12-22. Production authority and network integration remain open.
