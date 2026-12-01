# Framework and SDK Audit

**Baseline SHA:** `0deea09e0a0dabe6fd70cdd6189a6d1140978042`  
**Evidence collection timestamp:** 2026-11-29 22:50 UTC (2026-11-30 00:50 UTC+02:00).

## Observed configuration

| File / project | SDK selector / TFM | Language version |
|---|---|---|
| Root `global.json` | SDK 8.0.400, latestFeature | — |
| `tests/CostOfStaying.Core.Tests/global.json` | SDK 10.0.100, latestFeature | — |
| Domain library | netstandard2.1 | C# 9.0 |
| Core library | netstandard2.1 | C# 9.0 |
| Domain tests | net8.0 | C# 12.0 |
| Core tests | net10.0 | C# 10.0 |

The Core CI explicitly selects the nested SDK file and runs from the Core test directory. Domain CI selects the root SDK file.

## Package management

Root `Directory.Packages.props` enables Central Package Management. The nearer `tests/CostOfStaying.Core.Tests/Directory.Packages.props` disables it for Core.Tests; that project also pins package versions directly in its csproj.

## Finding

**AUD-F-001 — Verified configuration divergence / architectural decision required.** There are two intentional CI tracks with different SDKs and test TFMs. This is measurable configuration divergence, but it is not automatically a defect: the production libraries both target netstandard2.1 and may have compatibility constraints.

## Required before unification

1. Confirm Unity/editor and supported runtime compatibility requirements.
2. Confirm the already-merged .NET 10 test-SDK alignment remains supported by the current package graph; do not propose a net8.0 downgrade.
3. Establish one SDK policy and a documented exception mechanism, if needed.
4. Consolidate package versions only after resolving the nested override and comparing actual dependency graphs.
5. Run all workflows on the proposed change and compare behavior/test counts.

## Support lifecycle correction — critical for Phase 1

Microsoft's official support policy lists .NET 8 end of support as **2026-11-10** and .NET 10 LTS as supported through **2028-11-14** (support policy last updated 2026-11-10). At the historical baseline SHA, the Domain test lane's `net8.0` target and root SDK 8.0.400 were recorded as configured. This is a baseline observation, not the current repository state: PR #6 subsequently migrated both test projects to `net10.0` and the root SDK to `10.0.100`.


Official sources:

- [Microsoft .NET Support Policy](https://dotnet.microsoft.com/en-us/platform/support/policy)
- [.NET 8 and .NET 9 end of support announcement](https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/)
- [Announcing .NET 10 LTS](https://devblogs.microsoft.com/dotnet/announcing-dotnet-10/)

### Revised Phase 1 recommendation

Do **not** standardize test projects on `net8.0`. The recommended target is `.NET 10 LTS / net10.0` for both test projects, with one root SDK selector on the current supported .NET 10 feature band. Keep production Domain/Core at `netstandard2.1` pending Unity/runtime compatibility evidence. This revises the proposed Phase 1 acceptance criterion and requires owner acknowledgement before implementation.

The migration was subsequently implemented in PR #6. Any future package consolidation remains a separate change and requires package-graph review, test API compilation, evaluated MSBuild/SDK verification, and exact-SHA CI.

### Historical Phase 1 proposal — superseded by PR #6

The following table records the original proposal for audit traceability only. It is not an active plan or authorization; the .NET 10 SDK/test-target alignment was implemented and merged in PR #6. Remaining package consolidation is separate and not approved by this document.

| Path | Proposed action |
|---|---|
| `global.json` | Move root SDK selection from 8.0.400 to the approved .NET 10 SDK feature band (initial candidate 10.0.100 with `latestFeature`) |
| `tests/CostOfStaying.Core.Tests/global.json` | Delete nested selector so one root SDK selector governs the repository |
| `tests/CostOfStaying.Domain.Tests/CostOfStaying.Domain.Tests.csproj` | Change test TFM from `net8.0` to `net10.0` |
| `tests/CostOfStaying.Core.Tests/CostOfStaying.Core.Tests.csproj` | Keep `net10.0`; remove explicit package versions after package migration is validated |
| `tests/CostOfStaying.Core.Tests/Directory.Packages.props` | Remove the local CPM opt-out only after all Core test packages are represented in root CPM |
| `Directory.Packages.props` | Keep the existing central file; align package versions after compatibility tests (current candidate: Test SDK 17.12.0, NUnit 4.2.2, adapter 4.6.0, coverlet 6.0.2) |
| `Directory.Build.props` | Add only repository-wide deterministic/CI build properties; do not force project-specific nullable, implicit-using, language-version, or warning policies globally |
| `.github/workflows/ci.yml` | Update setup/job naming to .NET 10 and retain the current Domain/Python test steps |
| `.github/workflows/core-ci.yml` | Use the root SDK selector and retain Core test execution |
| `docs/quality/CI_MATRIX.md`, `ROADMAP.md`, `README.md` | Update only after exact-SHA CI verifies the new test runtime |

### Required test sequence

1. Capture current test counts and exact package graph from the baseline.
2. Migrate one test project at a time; compile/run the targeted suite after each change.
3. Resolve NUnit 3→4 API differences in Core tests with focused tests, not broad search/replace.
4. Run both complete CI workflows and compare test counts, failures, skips and warnings to baseline.
5. Verify evaluated SDK selection from both repository root and nested test directories.
6. Verify only one `global.json` remains, both test TFMs are `net10.0`, and no project opts out of central package management.
7. Do not retarget production Domain/Core from `netstandard2.1` in this phase; that requires separate Unity/runtime compatibility evidence.

**Not approved or executed:** this is a candidate plan, not an authorization to modify any listed file. Phase 1 remains NO-GO until the owner acknowledges the .NET 10 target and Phase 0.99 passes.
