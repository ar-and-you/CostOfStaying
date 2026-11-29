# Success Metrics and Acceptance Measurement — Phase 0.95

## Measurement rules

1. Every criterion must have a defined observation method, scope, and evidence source.
2. Use numeric thresholds only where the metric has a meaningful denominator and a baseline.
3. Do not use a weighted score to override hard safety/security gates.
4. A metric is not a product decision and cannot authorize a business-rule change.

## Accepted measurement definitions

| Area | Measurable criterion | Evidence |
|---|---|---|
| Repository baseline | All 10 Phase 0 reports exist and reference the same baseline SHA | File inventory and commit SHA |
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

## Phase closure

`100% Of Acceptance Criteria Measurable` means each criterion has a testable observation or an explicitly documented owner decision; it does not mean every metric must be a percentage.
