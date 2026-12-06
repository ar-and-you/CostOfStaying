---
name: performance-profiling
description: Establish reproducible workload and performance baselines, profile measured hot paths, and validate optimizations without speculative budgets or dependencies.
---

# Performance Profiling

## Purpose

Identify and validate performance bottlenecks using repeatable measurements. Profiling is evidence gathering, not permission to optimize by intuition or to introduce benchmark dependencies.

## Preconditions

1. Pin the exact source SHA, build configuration, target runtime, OS/architecture, and available hardware.
2. Define the question being measured: latency, throughput, allocation rate, retained memory, CPU time, startup, or simulation scaling.
3. Identify a representative workload and its expected input/state distribution. Include workload size, warm-up, repetitions, concurrency, and duration.
4. Inspect existing benchmarks, diagnostics, CI artifacts, and installed SDK/runtime tools before proposing anything new.
5. Do not invent an SLO, performance budget, target hardware, or production workload. Mark missing targets as `TBD`.

## Procedure

1. Establish a correctness gate: run the relevant tests before measuring and preserve a deterministic workload/fixture.
2. Record an unoptimized baseline before changing code. Use repeated measurements and report median plus spread (for example p90/p95 where sample size supports it); avoid presenting a single run as a result.
3. Separate build time from runtime measurements. Use a Release build for runtime profiling unless the question specifically concerns Debug behavior.
4. Warm up JIT/runtime paths where applicable, isolate background work, and document environmental noise and throttling.
5. Start with low-overhead counters or sampling available in the existing environment. Escalate to tracing/allocation profiling only when the first measurements identify a plausible bottleneck.
6. Attribute cost to a specific method, allocation site, lock/contention point, algorithm, or I/O boundary. A hot path is not confirmed by code appearance alone.
7. Form one optimization hypothesis at a time. Record expected mechanism and possible correctness, allocation, latency, and complexity trade-offs.
8. Change only the smallest approved scope. Do not combine unrelated refactors with a performance patch.
9. Re-run the identical workload and measurement protocol on the candidate SHA. Compare baseline and candidate using the same environment and report absolute and relative changes.
10. Re-run correctness, determinism, and relevant concurrency tests. Reject improvements that regress correctness or merely shift cost to another unmeasured path.
11. Preserve raw outputs or machine-readable artifacts when available. Record commands, tool versions, SHA, environment, workload parameters, warm-up, repetitions, and measurement limitations.

## CostOfStaying-specific cautions

- Profile Domain and Core separately until a measured, approved integration path exists.
- Do not assume Domain `IMatchClock` and Core `ServerTick` are interchangeable.
- Treat match-scoped registries, command admission, sequence tracking, and `BetrayalLedger` according to their distinct ownership and retention semantics.
- Measure realistic match/player/debuff/command scales; do not invent global capacity limits or eviction policies from synthetic microbenchmarks.
- Simulations and exploratory sweeps are not automatically representative of production server workloads.
- No Unity client, network transport adapter, dedicated server, or mobile build is established by the current repository baseline; do not claim device/network performance from unit-level measurements.

## Required outputs

- Measurement question, workload definition, environment, and exact SHA.
- Baseline and candidate raw measurements, repetitions, statistical summary, and known noise sources.
- Profile evidence identifying the bottleneck and optimization hypothesis.
- Correctness and regression-test results.
- Explicit limits: what was measured, what was not, and whether any target/SLO is owner-approved.

## Safety constraints

Read-only profiling is the default. Source changes require an explicitly scoped implementation task. Do not add BenchmarkDotNet, profilers, telemetry services, paid infrastructure, CI performance gates, or package dependencies without separate review and approval. Do not publish performance claims without comparable baseline and candidate evidence.
