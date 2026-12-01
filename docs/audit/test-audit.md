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

## Current-state follow-up — 2026-12-01

The historical test counts above apply only to baseline SHA `0deea09e0a0dabe6fd70cdd6189a6d1140978042`. Later exact-SHA evidence:
- PR #14 head `66bba4e53a87053bbb7a9df39df678d08651b0cf`: Domain/Python, Core, Documentation Governance, CodeQL, Codacy, and CodeFactor passed.
- PR #15 head `83f5ab044fd230dc3637c920f1edab2b6a4ec471`: Domain/Python, Core, Docs, Gitleaks, actionlint, zizmor, Ruff, and Codacy passed.
- PR #16 final head `22a3753e197cd6480117ec27b8c73c39ce0362ac` (source SHA `9c99b98b19a1a8d173e0c66c511d13c81105c2e7`): Core, Domain/Python, Docs, Gitleaks, actionlint, zizmor, and Codacy passed, including the unbound/cross-match queue tests.
- PR #17 final head `ae45500f4c9b1cf3b55b66dd8fce4a3c08fcf16d`: Docs, Core, Domain/Python, Gitleaks, actionlint, zizmor, and Codacy passed; Codacy reported 0 new issues.
- These runs are PR-branch evidence only; the merge gate for PR #14 still requires one approving review.
