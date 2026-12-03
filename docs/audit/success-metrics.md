# Success Metrics and Acceptance Measurement — Phase 0.95

## Measurement rules

1. Every criterion must have a defined observation method, scope, and evidence source.
2. Use numeric thresholds only where the metric has a meaningful denominator and a baseline.
3. Do not use a weighted score to override hard safety/security gates.
4. A metric is not a product decision and cannot authorize a business-rule change.

## Accepted measurement definitions

| Area | Measurable criterion | Evidence |
|---|---|---|
| Repository baseline | All 19 historical Phase 0 documents exist (10 baseline reports anchored to one SHA + 9 execution-control documents derived from those findings) | File inventory and commit SHA |
| Findings review | 100% of listed findings have a classification and evidence pointer or explicit Evidence Missing | findings-review.md |
| Findings approval | 100% have an owner disposition before implementation; TBD is not closure | findings-approval.md |
| Work register | 100% of executable work items link to a finding, priority, risk, acceptance criteria and rollback | approved-work-items.md |
| Change safety | Every change set is within 20 files and 1,000 changed lines, or has explicit exception | Diff statistics and approval record |
| CI | All required workflows complete successfully on the exact candidate SHA | GitHub Actions run URLs |
| Critical rules | 100% of owner-approved critical rules map to at least one passing test before release | Rule catalog and test mapping |
| Parity | 100% agreement on the approved deterministic golden-vector set; set and numeric tolerances must be approved first | Differential test artifact |
| Human playtest | Count only valid, consented human sessions; automation count is reported separately | Reviewed anonymized playtest report |
| Security | No unreviewed Critical/High alerts at release; exceptions require owner sign-off and expiry | Alert export and disposition log |
| Architecture | No new dependency cycle; all changed dependency edges reviewed | Dependency graph comparison |

## Metrics deliberately not adopted yet

- Documentation Coverage >=90%: denominator and required-document catalogue are not yet defined. Use index reachability and required-document completeness first.
- Average Coupling Reduced by 20%: not adopted; coupling reduction alone is not a quality outcome. Establish a dependency/coupling baseline before setting a target.
- Line/branch/method coverage thresholds 80/75/85: provisional proposal only; no current coverage artifact or denominator baseline.
- Mutation score >=75%: provisional proposal only; scope, equivalent mutants, runtime and baseline must be established.
- Strategy win-rate <=55%: not a sufficient balance criterion by itself.
- 100% of “known rules”: requires an owner-approved rule inventory and definition of “known”.

## Phase-by-phase acceptance measurement register

| Phase | Observable acceptance measure | Evidence / denominator | Current status |
|---|---|---|---|
| 0 — Baseline | 10/10 required baseline reports exist, each cites the same baseline SHA; zero source/business-rule files changed by the audit | Git tree, report inventory, branch diff | Reports present; CI baseline evidenced; local build and full security scans not run |
| 0.5 — Findings Review | Unclassified findings = 0; every finding has evidence or an explicit Evidence Missing record | Findings table; count all findings | Initial classification complete |
| 0.6 — Findings Approval | Owner disposition assigned to 100% of findings; TBD count = 0 | Findings register; denominator is all listed findings | AUD-F-008 approved with changes; remaining owner decisions pending |
| 0.7 — Approved Work Register | 100% of executable work items link to a finding, priority, risk, scope, acceptance criteria, and rollback | Work register; denominator is all executable items | Audit work recorded; remediation not yet approved |
| 0.8 — Execution Safety | Every PR/change set is <=20 files and <=1,000 changed lines, or has a recorded owner exception; every item has rollback and impact assessment | Git diff statistics and work-item records | Controls documented; applies to future changes |
| 0.9 — Repository Protection | `main protected=true`; >=1 required approval; all three required CI checks configured; force-push and deletion disabled | GitHub branch protection/ruleset configuration | FAIL: repository-level protection is disabled |
| 0.95 — Success Metrics | 100% of phase criteria have an observable measurement method, denominator/evidence source, and explicit status | This register; all phases 0–17 | Measurement methods mapped; some numeric thresholds remain provisional |
| 0.96 — Rollback | Tested rollback count / P0 change count = 100%; each test records restored SHA and post-restore checks | Rollback test reports; denominator is all P0 changes | No P0 changes yet; no rollback test executed |
| 0.97 — Backup | Baseline tag points to baseline SHA; backup branch points to baseline SHA; independent copy exists; restore test passes | Git refs, independent backup location, restore log | Backup branch exists; tag, independent copy and restore test missing |
| 0.98 — Impact Analysis | 100% of approved work items have change impact, dependencies, workflows, consumers and rollback documented | Impact matrix; denominator is approved work items | Matrix template present; per-item analysis required |
| 0.99 — Go/No-Go | 100% of mandatory readiness checks PASS; zero UNKNOWN/BLOCKED gates | Execution-readiness checklist | NO-GO: protection, owner approvals, independent backup and rollback remain open |
| 1 — .NET Unification | Exactly one root SDK selector; required MSBuild props exist; 100% of test projects target net10.0 on supported .NET 10 LTS; all package versions managed centrally; all builds/tests pass | Repository file scan, evaluated MSBuild properties, exact-SHA CI | SDK/test-TFM alignment COMPLETE in PR #6 (`global.json` SDK 10.0.100; both test projects target net10.0). Central package management and consolidation to one SDK selector remain NOT STARTED and require separate approval, package-graph review, and exact-SHA validation |
| 2 — CI Foundation | Every required workflow exists, has a unique responsibility, least-privilege permissions, and succeeds on the candidate SHA | Workflow inventory and exact-SHA Actions runs | Existing CI passes; proposed additional workflows not yet justified/implemented |
| 3 — Rule Catalog | 100% of owner-confirmed rules have ID, description, authority, tests, acceptance criteria and status | Approved rules inventory; denominator must be owner-confirmed | Rule denominator not yet approved |
| 4 — Match State Machine | 100% of identified states and valid transitions documented; terminal states explicit; every transition maps to tests | State/transition inventory and test mapping | Not yet inventoried |
| 5 — Property Testing | 5/5 specified critical properties pass under valid generated inputs and reproducible seeds | Property test report for vitality, dead-player action, finished-match immutability, vote bounds, transfer conservation | Not implemented; domain semantics/test generators need review |
| 6 — Coverage Gate | Line >=80%, branch >=75%, method >=85% on the explicitly defined production-code scope | Coverage report and denominator; thresholds remain proposed until baseline and scope approval | No coverage artifact; gate not enabled |
| 7 — Mutation Gate | Mutation score >=75% on the explicitly scoped critical-rule suite | Mutation report, excluded/equivalent mutant list, runtime baseline | No mutation artifact; threshold remains proposed |
| 8 — Security Hardening | 0 unresolved Critical findings; all High findings reviewed or explicitly risk-accepted; secret scan clean on configured scope | Dependency/CodeQL/secret-scan artifacts and risk exceptions | Evidence incomplete; alert inbox and full-history scan not verified |
| 9 — ADR Repository | 100% of accepted architecture decisions have an ADR with Context, Decision, Alternatives, Consequences and Status | Accepted decision register and ADR index | ADR template/index exist; no accepted ADR on baseline main |
| 10 — Risk Register | 100% of active risks include evidence, owner, disposition, confidence and review date; Open Critical = 0 or approved exceptions documented | Risk register; denominator is active risks | Initial register drafted; owners/dispositions pending |
| 11 — GitHub Projects | 100% of approved work items are linked to an Epic/Issue, priority, risk, acceptance criteria and evidence | Project export/API and approved work register | Not configured; creation follows approved register and policy |
| 12 — Telemetry | 100% of owner-approved telemetry events have schema, purpose, retention classification and privacy review; no unapproved sensitive fields | Event catalogue/schema validation and privacy review | No production telemetry runtime established |
| 13 — Playtesting | Valid human sessions / owner-approved target; 100% of counted sessions have consent, anonymized evidence and protocol compliance | Human playtest records; target/sample size requires owner approval | No human sessions evidenced; automation excluded |
| 14 — Architecture Metrics | Zero new dependency cycles; 100% of changed dependency edges reviewed; coupling/complexity trends compared to baseline | Dependency graph and complexity report | Baseline graph/metrics not yet generated |
| 15 — Continuous Improvement | Scheduled scans produce timestamped reports; every suggested code change requires human approval; no autonomous business-rule edits | Workflow run history, audit reports and approval log | Not implemented |
| 16 — Post-Implementation Validation | All baseline-required workflows pass on final SHA; no unapproved critical-rule changes; no new unaccepted Critical security finding or dependency cycle | Before/after evidence matrix on exact SHAs | Not applicable until remediation completes |
| 17 — Audit Closure | Every risk is Closed, Deferred or Accepted with evidence/owner; Open Critical = 0 or approved exception; all work items have closure evidence | Final risk register, work register, CI/security artifacts | Not applicable until implementation and review complete |

### Threshold governance

The numeric values in Phases 6 and 7 are measurable proposals, not yet approved release gates. They become binding only after coverage/mutation scope, exclusions, baseline, tool versions and runtime impact are reviewed and approved. Human playtest sample sizes and architecture-improvement percentages likewise require an owner-approved denominator and protocol before they can become gates.

## Phase closure

`100% Of Acceptance Criteria Measurable` means each criterion has a testable observation or an explicitly documented owner decision; it does not mean every metric must be a percentage.

## Current-state follow-up — 2026-12-01

- The 19 historical Phase 0 documents are now indexed (10 baseline reports plus 9 execution-control documents); the current-state addendum is embedded in `baseline-summary.md` to keep the audit PR within the 20-file change budget.
- Main branch protection is enforced in practice: direct update rejected for 3/3 required checks; PR #14 merge requires at least one approving review from a write-access reviewer. Exact rule details remain unreadable (403).
- The .NET 10 baseline, security/Ruff checks on PR #15, and Core MatchId isolation on PR #16 have passed exact-SHA CI on their respective PR branches; none of those branch results should be reported as main until merged.
- Phase 0.99 remains NO-GO for broad production rollout because independent backup/restore evidence, product decisions, and remaining security/dependency visibility are incomplete. This does not revoke the owner's bounded P3–P6 remediation authorization.
