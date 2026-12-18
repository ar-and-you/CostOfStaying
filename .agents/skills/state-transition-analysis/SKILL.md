---
name: state-transition-analysis
description: Model lifecycle and match state machines, guards, temporal boundaries, and invalid transitions from the live implementation and tests.
---

# State Transition Analysis

## Purpose

Build a source-grounded model of state transitions and time-dependent behavior. Distinguish actual code from proposed product rules. This skill does not authorize changing state semantics.

## Required baseline

1. Establish the exact repository SHA and read `AGENTS.md`, active governance, the current gameplay rules specification, `docs/architecture/DOMAIN_CORE.md`, and relevant tests.
2. Inspect each state enum and transition method at that SHA. Do not use archives or earlier summaries as proof of current behavior.
3. Keep each bounded context separate; do not merge Domain and Core state machines.

## Analysis procedure

1. Enumerate every state machine, state value, transition entry point, guard, side effect, event, and terminal state.
2. Build a transition table with columns: model, from-state, requested transition, guard/precondition, success result, failure result, side effects, event emitted, and direct test.
3. List all invalid transitions and whether the implementation rejects them without mutation.
4. Identify implicit transitions caused by time, resource thresholds, disconnects, retries, cleanup, or command processing.
5. For time-dependent behavior, inspect:
   - clock source and monotonicity assumptions;
   - caller-provided delta versus server-owned time;
   - zero, negative, NaN, infinity, and very large deltas;
   - exact boundary, just-before, and just-after cases;
   - delayed/long ticks and multiple expirations within one tick;
   - ordering when two deadlines coincide;
   - overflow and clock/tick conversion.
6. Verify that tests assert both resulting state and all relevant side effects. Use deterministic clocks and bounded inputs; do not rely on sleeps.
7. Compare Domain and Core only through an explicit compatibility matrix. Record mismatched states and missing mapping decisions rather than inventing a common enum.
8. Mark every rule or proposed transition using the repository's actual status vocabulary. Route unresolved product semantics to the owner as `TBD`.
9. Recommend focused tests before proposing a code change.

## CostOfStaying-specific cautions

- Domain has its own `MatchState` and `PlayerState`; Core has separate `MatchPhase`, `PlayerLifecycleState`, and `SessionState`. Similar labels do not prove semantic equivalence.
- Domain transitions a player from `Alive` to `Spirit` at zero Vitality. Do not claim `Dead` is an active transition without source evidence.
- Core `VitalityAccount` exposes `TryResurrect` and `TryEliminate`; these are not Domain gameplay rules.
- Domain time uses `IMatchClock.NowSeconds` and `Tick(deltaSeconds)`. ADR-101 assigns the monotonic clock to Host and defines `ServerTick = floor(elapsed / tickInterval)`; Core `ServerTick` remains a distinct value type. Do not infer a finalized tick interval, overflow/restart policy, or exact mapping beyond that accepted formula.
- The gameplay rules document remains `PROPOSED FOR PLAYTEST`. Preserve unresolved disconnect, outcome-priority, and timing decisions.

## Output format

Provide:

1. baseline SHA and state machines inspected;
2. transition tables and state diagrams in text/mermaid only if they preserve exact behavior;
3. temporal boundary matrix;
4. invalid/missing transition tests;
5. spec-to-code mismatches with exact evidence;
6. owner decisions and non-verified integration assumptions.

Do not edit code, tests, rule values, or architecture decisions during analysis. Implementation requires separate approval and independent review.
