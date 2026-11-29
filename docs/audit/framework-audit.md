# Framework and SDK Audit

**Baseline SHA:** `0deea09e0a0dabe6fd70cdd6189a6d1140978042`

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

**F-001 — Verified configuration divergence / architectural decision required.** There are two intentional CI tracks with different SDKs and test TFMs. This is measurable configuration divergence, but it is not automatically a defect: the production libraries both target netstandard2.1 and may have compatibility constraints.

## Required before unification

1. Confirm Unity/editor and supported runtime compatibility requirements.
2. Decide whether Core.Tests must remain net10.0 or can move to net8.0 without losing required API/runtime coverage.
3. Establish one SDK policy and a documented exception mechanism, if needed.
4. Consolidate package versions only after resolving the nested override and comparing actual dependency graphs.
5. Run all workflows on the proposed change and compare behavior/test counts.

**No SDK, TFM, or package configuration was changed in this audit.**
