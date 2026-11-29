# Change Impact Matrix — Phase 0.98

| Change | Risk | Primary impact | Required validation | Rollback |
|---|---|---|---|---|
| Root `global.json` | Medium | SDK selection for root/Domain CI; migrate from unsupported .NET 8 SDK to supported .NET 10 LTS | Domain and Core CI; Unity compatibility review; exact SDK resolution | Restore prior file |
| Nested Core test SDK selector | Medium | Core test runtime and local developer commands | Core CI from test directory | Restore prior file |
| Central package policy | Medium | Restore graph and test behavior | Dependency diff, restore, both CI lanes | Restore props/csproj |
| Coverage instrumentation/gate | Medium | Test runtime and CI pass/fail behavior | Coverage artifact, baseline comparison | Revert workflow/config |
| Mutation testing | Medium | CI duration and test adequacy signal | Scoped mutation report and baseline | Revert mutation config |
| Security workflow | Medium | CI permissions, supply-chain checks, false positives | Workflow hygiene, scan result, permissions review | Revert workflow; revoke any exposed token |
| Match.cs encapsulation | High | Domain public API, tests, external consumers | Consumer inventory, compatibility tests, full Domain/Core CI | Revert isolated API commit |
| Voting / transfer / end conditions | High | Core gameplay rules and match outcomes | Owner approval, golden scenarios, regression/property tests | Revert isolated rule commit |
| Unity / network integration | High | Runtime, platform, authority and persistence | Integration/device tests and threat review | Versioned rollback of integration/release |
| Branch protection / rulesets | High operational impact | Ability to push/merge and required checks | Admin verification and recovery path | Restore recorded prior settings |

Every approved work item must add its concrete files, dependency edges, affected workflows, consumer surfaces, data/security implications, and tested rollback. This matrix is a planning baseline, not approval to execute the listed changes.
