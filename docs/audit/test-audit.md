# Test Audit

**Baseline SHA:** `0deea09e0a0dabe6fd70cdd6189a6d1140978042`

## Existing test suites

| Suite | Runtime | Exact-SHA result |
|---|---|---:|
| Domain NUnit | .NET 8 | 71/71 passed |
| Core NUnit | .NET 10 | 248/248 passed |
| Python simulator regression | Python 3.12 | 11 passed |
| Workflow hygiene | Python unittest | 6 passed |
| Simulated-playtest CLI | Python | 2 passed |
| Simulated-playtest smoke | Python | successful |

Evidence: [Domain/Python CI](https://github.com/ar-and-you/CostOfStaying/actions/runs/46281010095), [Core CI](https://github.com/ar-and-you/CostOfStaying/actions/runs/46281010085).

## Test capability boundaries

- `tools/balance_simulator/test_parity.py` explicitly tests the Python simulator only; it does not execute C# and does not prove cross-language parity.
- `tools/playtest` runs automated simulation/CLI tests, not human playtests.
- Existing Domain/Core NUnit suites provide unit-level coverage; the workflow definitions do not establish Unity, Android, transport, dedicated-server, or production persistence integration.
- No mutation score or coverage artifact was produced by the three tracked workflows on this SHA.
- Property-based testing framework/project was not identified in the inspected project inventory.

## Findings

- Cross-language parity: **Verified Gap / Evidence Missing**.
- Human playtesting: **Verified Gap**; automated simulation is not a substitute.
- Coverage and mutation baseline: **Evidence Missing**.
- Domain/Core unit suites: **Verified passing on the exact baseline SHA**, within their stated scope.
