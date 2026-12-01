# Build and Test Baseline

**Baseline SHA:** `0deea09e0a0dabe6fd70cdd6189a6d1140978042`  
**Evidence date:** 2026-11-29 (GitHub Actions runs on the exact SHA)  
**Local execution:** Not run in this agent environment; no local checkout/SDK execution is available through the GitHub connector.

## Exact-SHA CI results

| Workflow | Run | Result | Verified scope |
|---|---:|---|---|
| Domain and Python CI | [46281010095](https://github.com/ar-and-you/CostOfStaying/actions/runs/46281010095) | success | Domain NUnit, Python syntax, workflow hygiene, simulator, CLI and smoke tests |
| Core CI (.NET 10) | [46281010085](https://github.com/ar-and-you/CostOfStaying/actions/runs/46281010085) | success | Standalone Core NUnit tests |
| Documentation Governance | [46281010092](https://github.com/ar-and-you/CostOfStaying/actions/runs/46281010092) | success | Markdown links and docs-index reachability; PR-only scope guard skipped on push |
| Dynamic CodeQL | [46281010427](https://github.com/ar-and-you/CostOfStaying/actions/runs/46281010427) | success | CodeQL workflow run only; does not prove alerts are empty |

## Test totals from job logs

- Domain: 71 passed, 0 failed, 0 skipped.
- Core: 248 passed, 0 failed, 0 skipped.
- Python simulator regression: 11 passed.
- GitHub workflow hygiene: 6 passed.
- Simulated-playtest CLI: 2 passed.
- Bounded simulated-playtest smoke test: completed successfully (not a human playtest).

## Build observations

Domain build emitted XML documentation warning(s) CS1591. The current log excerpt confirms their presence; this baseline does not claim a complete warning count. Core and Domain jobs both completed successfully.

## Limits

No local `dotnet restore/build/test`, full dependency vulnerability scan, mutation test, coverage report, or full Git-history secret scan was executed here. CI success is scoped to the commands in the workflows and the exact SHA above.
