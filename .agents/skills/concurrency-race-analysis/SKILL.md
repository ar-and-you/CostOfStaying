---
name: concurrency-race-analysis
description: Analyze shared mutable state, single-writer assumptions, command ordering, races, deadlocks, and lifecycle cleanup without assuming thread safety.
---

# Concurrency and Race Analysis

## Purpose

Identify whether concurrent access can violate state ownership, ordering, idempotency, or cleanup guarantees. Do not prescribe locks without establishing the execution model and workload.

## Required baseline

1. Confirm exact SHA and read `AGENTS.md`, active security policy, `docs/architecture/DOMAIN_CORE.md`, `docs/architecture/STATE_OWNERSHIP_AND_RECOVERY.md`, and relevant ADRs.
2. Inspect source, host/runtime integration, tests, and workflows. If no host or transport exists, state that application-level scheduling is unverified.
3. Read the Domain/Core architecture review and independent adversarial review skills.

## Analysis procedure

1. Inventory shared mutable objects, collections, registries, queues, counters, ledgers, event lists, caches, and lifecycle resources.
2. For each object, identify creator, owner, allowed readers/writers, mutation entry points, lifetime, and cleanup path.
3. Verify whether serialization is enforced by code/runtime or merely documented as a caller contract.
4. Model interleavings around:
   - two commands mutating the same match/player;
   - simultaneous duplicate requests and sequence IDs;
   - enqueue/dequeue and cancellation;
   - disconnect, close, cleanup, and reconnect;
   - match completion while commands are pending;
   - event sequence advancement and ledger writes;
   - expiration/tick processing overlapping with transfers or lifecycle changes.
5. Check for race conditions, lost updates, duplicate side effects, stale reads, deadlocks, reentrancy, lock-order inversion, starvation, unbounded queues, and use-after-cleanup.
6. Distinguish data-race safety from semantic atomicity and idempotency. A thread-safe collection does not make a multi-object gameplay operation atomic.
7. Prefer deterministic tests using barriers, controlled schedulers, and explicit interleavings. Avoid sleep-based tests and flaky load-only evidence.
8. Recommend one explicit ownership strategy (single-writer actor/queue, serialized command loop, or narrowly scoped synchronization) only after mapping the actual runtime. Include failure, backpressure, cancellation, and shutdown behavior.
9. Record what is not present. An in-memory library with no transport/host cannot establish production race behavior.

## CostOfStaying-specific cautions

- Core lifecycle/account classes document single-writer/server-serialized calls; verify the host actually provides this serialization before treating it as enforced.
- Domain `Match`, `Player`, `Events`, `Debuffs`, and other collections must be checked for synchronization and mutation escape paths; do not infer thread safety from internal setters.
- `CommandAdmissionQueue`, `CommandSequenceTracker`, registries, and `BetrayalLedger` have distinct ownership and match-scope rules. Analyze each contract and cleanup path.
- The Domain and Core projects are not currently composed into one runtime. Do not assume one subsystem's serialization protects the other.
- Do not add locks, channels, actors, or concurrency packages without measured need, explicit architecture approval, and tests.

## Output format

Return:

1. baseline SHA and execution model evidence;
2. object ownership/mutation inventory;
3. concrete interleaving scenarios with expected versus possible outcomes;
4. severity/confidence-ranked race and lifecycle findings;
5. deterministic test proposals;
6. design alternatives, overhead, backpressure and shutdown implications;
7. owner decisions and limitations.

Do not modify code, introduce synchronization primitives, or claim thread safety from static inspection alone.
