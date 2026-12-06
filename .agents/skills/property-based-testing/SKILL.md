---
name: property-based-testing
description: Design reproducible property-style tests for domain invariants and broad input spaces using the repository's existing test stack first.
---

# Property-Based Testing

## Purpose

Exercise invariants across bounded input spaces while keeping every failure reproducible and reviewable. This procedure does not require a property-testing package and does not authorize changing gameplay rules or balance values.

## Preconditions

1. Pin the exact repository SHA, target project, runtime, and existing test framework.
2. Read the relevant specification, implementation, and current tests. Distinguish approved behavior from `PROPOSED`, fixture-only, and `TBD` values.
3. Name the invariant and its scope before generating inputs. Examples include non-negative elapsed time, monotonic sequence handling, legal state transitions, and conservation/ownership properties.
4. Confirm the test project already references the intended test framework. Do not add FsCheck, Hypothesis, or another package without a separate dependency decision and owner approval.

## Procedure

1. Translate each invariant into a predicate with explicit preconditions, postconditions, and excluded states.
2. Define input dimensions and valid/invalid partitions. Bound collection sizes, iteration counts, numeric ranges, and runtime.
3. Prefer deterministic, seeded generators built with the existing language/runtime and test framework. Record the seed and generator version in failure output.
4. Include boundary values deliberately: zero, minimum/maximum accepted values, just-below/just-above limits, empty and singleton collections, duplicate identifiers, and time/sequence boundaries where relevant.
5. Keep generated cases independent. Construct fresh aggregates/fixtures per case unless stateful sequences are the subject of the test.
6. For stateful behavior, generate bounded command sequences and assert invariants after every accepted or rejected command. Preserve the exact sequence on failure.
7. Add a simple, deterministic reduction strategy when useful: remove commands/elements, shorten sequences, and move numeric values toward boundary values. Keep the original failing case even if reduction is unavailable.
8. Convert every discovered failure into a small named regression test with the minimal reproducing input.
9. Run the narrow test project first, then relevant broader CI checks. Capture command, runtime, seed, case count, duration, exit code, and exact SHA.
10. Review test quality adversarially: ensure the property is not merely restating implementation details and that generators reach the intended state space.

## CostOfStaying-specific cautions

- Keep Domain and Core contracts separate. Do not equate Domain `double` Vitality with Core `uint` VitalityAccount.
- Do not conflate Domain `PlayerState` with Core `PlayerLifecycleState`.
- Treat `Alive → Spirit` at zero Vitality as the observed Domain path; do not invent an active `Dead` transition.
- Domain `IMatchClock.NowSeconds`/delta ticking and Core `ServerTick` are distinct time models.
- Test each match-scoped registry/queue/ledger under its own ownership and idempotency rules.
- Do not turn proposed rule values, test defaults, or simulation fixtures into approved gameplay balance.
- Synthetic property tests do not replace the required human playtest evidence for rule approval.

## Required outputs

- Invariant-to-generator-to-assertion matrix.
- Exact test paths and commands, runtime/framework versions, deterministic seed(s), bounded case counts, and SHA.
- Failure reproducer and regression test for each confirmed defect.
- Explicit statement of untested domains, generator bias, and limits of the evidence.

## Safety constraints

Read-only analysis is the default. Test edits require an explicitly scoped implementation task. Never alter production behavior, public contracts, balance values, package manifests, or CI policy as part of test generation without separate approval. Never report probabilistic coverage or a finite generated sample as proof of correctness.
