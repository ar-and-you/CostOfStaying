# Repository Inventory

**Inventory execution timestamp:** 2026-11-29 UTC (2026-11-30 UTC+02:00)  
**Repository:** `ar-and-you/CostOfStaying`  
**Branch / baseline SHA:** `main` / `0deea09e0a0dabe6fd70cdd6189a6d1140978042`  
**Source:** [baseline commit](https://github.com/ar-and-you/CostOfStaying/commit/0deea09e0a0dabe6fd70cdd6189a6d1140978042)

## Inventory

- Git tree entries: 332 (293 file blobs; remaining entries are directories).
- Solution: `CostOfStaying.sln`.
- SDK selectors: root `global.json` and `tests/CostOfStaying.Core.Tests/global.json`.
- MSBuild package version files: root `Directory.Packages.props` and a nested Core.Tests override.
- Projects: 2 production projects (`Domain`, `Core`) and 2 test projects.
- CI workflows: `ci.yml`, `core-ci.yml`, `docs-governance.yml` (plus `.gitkeep`).
- C# source files: 79; C# test source files: 31.
- Python files: 7 across balance simulation, workflow hygiene, and simulated playtesting.
- Main source areas: `src/CostOfStaying.Domain`, `src/CostOfStaying.Core`, `tests/`, `tools/`, `docs/`, `.agents/`.
- `docs/audit/` did not exist at baseline.

## Explicitly absent from the inspected tree

No Unity project, Android project/build pipeline, production host adapter, dedicated server, or production persistence project was found in this tree. This is an inventory observation, not a claim that such systems cannot exist outside this repository.

## Governance note

The live repository policy at baseline states Direct-to-main. The owner has since supplied an execution plan specifying task branches; this audit is being recorded on `audit/phase-0-baseline`. The policy conflict must be reconciled before merge. No source or business-rule files were changed for this inventory.
