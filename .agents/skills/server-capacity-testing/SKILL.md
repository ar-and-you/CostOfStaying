---
name: server-capacity-testing
description: Measure connection message rate resource use and soak behavior against explicit workload and owner-approved limits.
---

# Server Capacity Testing

**Status:** PROPOSED for phase-five load and soak work. No production capacity target or load test is approved by this file.

## Purpose and boundaries

Measure connections, message rate, CPU, memory, queues, and resource exhaustion under a declared workload. Do not run load tests against production or invent an SLO.

## Inputs and allowed paths

Read the Host/Server.Runtime budgets, benchmarks, telemetry, deployment constraints, and performance evidence. Execution requires named commands and approval.

## Dependencies

- `performance-profiling` for baseline and comparable measurements.
- `network-chaos-testing` for fault-aware workloads.
- `verification-evidence` for evidence scoping.

## Procedure

1. Declare workload shape: connection count, matches, players, message rate, payload size, duration, and warm-up.
2. Establish correctness and a low-load baseline before increasing load.
3. Measure connections, throughput, latency percentiles, CPU, memory, allocations, queue depth, and resource-budget rejection.
4. Run bounded load and soak phases with identical environment and raw artifact retention.
5. Identify the first resource limit or correctness failure and preserve the reproducing workload.
6. Compare candidate and baseline using the same protocol; do not hide regressions behind averages.

## Required evidence

Record environment, commands, duration, sample counts, raw metrics, workload parameters, and exact SHA. Capacity targets remain `TBD` until owner approval.

## References

- [Agent Skills specification](https://agentskills.io/specification)
- [Performance profiling](../performance-profiling/SKILL.md)
- [Network chaos testing](../network-chaos-testing/SKILL.md)

## Safety and adoption record

- Source: repository performance and runtime budget documents.
- License: repository policy; no external skill is imported.
- Last verified: 2026-12-22. No load or soak execution is claimed.
