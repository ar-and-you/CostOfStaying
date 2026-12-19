# CostOfStaying — Development Roadmap

This is the current implementation sequence for the live repository. Do not treat proposed gameplay values or archive-only governance records as approved decisions. Keep the live Git history intact.

## Engineering baseline

| Area | Current state |
|---|---|
| Domain library | `src/CostOfStaying.Domain`, `netstandard2.1` |
| Core library | `src/CostOfStaying.Core`, `netstandard2.1`; separate from Domain today |
| Automated tests | Domain and Core: `.NET 10`, selected from the root `global.json` |
| Standalone tools | Python balance simulator, parameter sweep, and simulated-playtest log generator |
| Domain time abstraction | `IMatchClock`; tests use deterministic `ManualClock` |
| Unity integration | Not implemented; keep Unity APIs out of Domain/Core |
| Permanent branch | `main` |

The live `main` branch is authoritative for current files and history. The consolidated archive is a reference for selective import only; it is not a replacement branch. Archive-only ADRs must be imported and reconciled before being treated as current repository decisions.

## Git policy

`main` هو الفرع الدائم والمرجع الرسمي. تُنفذ التغييرات عبر فروع عمل قصيرة العمر وPull Requests إلى `main`؛ تمنع سياسة المشروع الدفع المباشر حتى إن لم تكن حماية GitHub مفعّلة. لا تتجاوز أي حماية أو required status checks إذا فُعّلت. لا تدمج PR إلا بعد اجتياز الفحوص المتاحة والمراجعة المطلوبة. يحظر `force push` وحذف `main` واستبدال `.git`. إذا تعذر إنشاء فرع أو PR بسبب الصلاحيات، توقف ووثّق العائق.

**لقطة تاريخية لإعدادات GitHub — 2026-12-06:** أظهر branch metadata أن `protected=false`، وأعاد استعلام repository rulesets (مع `includes_parents=true`) قائمة فارغة. تعذر قراءة endpoint التفصيلي لحماية الفرع بسبب `403`. هذه اللقطة لا تصف الحالة الحالية، وقد حل محلها التحقق المباشر المؤرخ 2026-12-19 أدناه.

**حالة الحماية الحية — 2026-12-19:** يفرض GitHub PR إلى `main` و`strict=true` وثمانية status checks؛ الإنفاذ على المسؤولين مفعّل، والدفع القسري والحذف ممنوعان، وعدد الموافقات المطلوبة صفر. الأسماء الدقيقة ونتائج التحقق مدونة في [سجل الحالة التشغيلية](docs/operations/REPOSITORY_STATE_2026-12-19.md). يظل منع الدفع المباشر سياسةً للمشروع مستقلة عن إعداد GitHub.

قرار المالك الصريح بتاريخ 2026-12-01 اعتمد مسار الفروع وPull Requests بعد رفض GitHub محاولة دفع مباشر برسالة تفيد بوجود حماية و3 فحوص حالة. هذه واقعة مؤرخة ولا تثبت أن حماية الفرع ما زالت مفعّلة في لقطة 2026-12-06. القرار التشغيلي يمنع الدفع المباشر بصرف النظر عن إعدادات GitHub، وليس اعتماداً تلقائياً لمحتوى ADR-028 الأرشيفي؛ لا تستورد ADR-028 دون مراجعة منفصلة.

## Phase 0 — Repository setup and guardrails

- [x] 0.1 Inspect the existing repository and compare it with the supplied archives.
- [x] 0.2 Preserve the live `main` history and import source files selectively.
- [x] 0.3 Review `.gitignore` for .NET, Python and Unity; Unity `.meta` files must remain versioned.
- [x] 0.4 Record the archive/live-tree divergence in `docs/operations/RECONCILIATION_2026-11-21.md`.
- [x] 0.5 Add contribution guidance, a documentation index, and explicit verification/CI procedures.
- [x] 0.6 Review branch safeguards without bypassing them. **Historical:** GitHub rejected a direct update on 2026-12-01 citing 3/3 checks; the 2026-12-06 metadata returned `protected=false`, an empty rulesets list, and 403 for detailed protection. **Updated 2026-12-19:** direct API read verified PR-required protection, strict checks, administrator enforcement, and eight required contexts; see the linked live state record. Continue to use PRs under the owner's policy.

## Phase 1 — Documentation and decisions

- [x] 1.1 Document the current project purpose, status, and local verification commands in `README.md`.
- [x] 1.2 Correct documentation that described absent tools, workflows, or integrations as active.
- [x] 1.3 Reconcile the live ADR catalogue, archive conflicts, dependencies, and cross-references (owner decisions recorded in ADR-101 through ADR-106).
- [x] 1.4 Accept the Domain/Core ownership boundary in ADR-101; implementation migration remains separately gated by §4 of `docs/architecture/DOMAIN_CORE.md`.
- [x] 1.5 Reconcile the archived branch-policy proposal against the owner's explicit 2026-12-01 decision and the historical GitHub rejection; the active policy is branch + PR, without importing or accepting archive-only ADR-028. Do not conflate that historical rejection with current branch-protection settings.
- [x] 1.6 Run `tools/docs_audit.sh` and verify the Documentation Governance workflow on `9213e4e96e3a3a680fa39d02935208958238b229` (run `45704375790`, `completed/success`).
- [x] 1.7 Establish provider-neutral AI agent roles, least-privilege permissions, safety policy, evaluation protocol, toolchain guidance, and six portable skills.

تمت مصالحة كتالوج ADR واعتماد القرارات الحية على `main`: ADR-101 إلى ADR-106 بحالة `ACCEPTED` وفق سجل الاعتماد في `docs/adr/README.md` وPRs #107 و#117 و#118. حسم ADR-101 ملكية Domain/Core والتوصيات المرتبطة بـD2 وD-07؛ لكنه لا يجيز ترحيلاً تلقائياً أو تغييراً غير مختبر في API. تظل أي هجرة محكومة بشروط §4 من `docs/architecture/DOMAIN_CORE.md`. وتظل مواد الأرشيف مرجعاً تاريخياً لا تُستورد بالجملة.

## Phase 2 — Domain and Core architecture

- [x] 2.1 Domain exists at `src/CostOfStaying.Domain/` and targets `netstandard2.1`.
- [x] 2.2 Core exists at `src/CostOfStaying.Core/` and targets `netstandard2.1`.
- [x] 2.3 Domain uses `IMatchClock`; deterministic `ManualClock` support exists for tests.
- [x] 2.4 Review and accept the Domain/Core ownership boundary in ADR-101.
- [ ] 2.5 Execute any Domain/Core API migration only through a reversible plan, compatibility review, regression tests, and exact-head CI under §4 of `docs/architecture/DOMAIN_CORE.md`.
- [ ] 2.6 Verify Unity compatibility after a Unity project and editor version exist.

## Phase 3 — Automated tests

- [x] 3.1 Domain NUnit tests exist and target `.NET 10`.
- [x] 3.2 Core NUnit tests exist and target `.NET 10`.
- [x] 3.3 Deterministic clock test support exists.
- [x] 3.4 Regression coverage exists for match lifecycle, timing, voting, input validation, and command admission.
- [x] 3.5 Obtain successful GitHub Actions runs for both test lines and record the tested commit SHA (`1b209b79261cba617bb68615746f115970422a8f`; follow-ups passed on `9213e4e96e3a3a680fa39d02935208958238b229` and `2e0304bf5151b77b618053f664efaf5ad6efdef5` and `ad22b9ddb21ca48f9e30aa7f3560cf3e56f632c4`; see `docs/operations/GITHUB_TOOLING.md`).
- [x] 3.6 Cross-language parity contract delivered: `tests/parity/` runs nine deterministic scenarios (seeded, golden-locked) against the live C# `ParityRunner` and the Python `MatchSim` with `tests/parity/compare_parity.py` as the comparator; executed via PRs #169 (echo, ADR-110) and #172 (hint).

Previous local reports record Domain/Core results for their respective source snapshots. They are historical local results, not current GitHub Actions evidence.

## Phase 4 — Development tools

- [x] 4.1 Python balance simulator and parameter sweep exist as exploratory tools.
- [x] 4.2 Simulated-playtest harness exists; its output is not human-playtest evidence. A bounded one-session smoke test now runs in Domain/Python CI (`tools/playtest/test_smoke.py`); see `docs/operations/ARCHIVE_RECONCILIATION_STAGE75_PLAYTEST_AUDIT_CI_INTEGRATION_2026-11-27.md`.
- [ ] 4.3 Review and import `tools/audit.py`, GitHub configuration tests, and repository setup helpers. The live `tools/` tree currently has no `tools/audit.py`, `tools/github_config_tests/`, or standalone setup helpers; do not claim these are active or import archive-only candidates without provenance review. **Blocker recorded 2026-12-07:** the archive ZIPs are held by the owner and are not present in the repository (`docs/archive/SOURCE_ARCHIVE_INVENTORY.md` records only inventories and SHA-256 fingerprints), so the required provenance review cannot be performed from repository content alone; import stays blocked until the owner provides the archive sources or an in-repository copy for review.
- [x] 4.4 Define and test bot-voting assumptions before interpreting outcome distributions as balance evidence. The implemented simulator policy (single vote at 3 alive, per-tick 30% abstainer participation, 70/30 Yes/No, unanimous-Yes-only close, shared seed with transfers) is documented in `docs/quality/BOT_VOTING_ASSUMPTIONS_2026-12-07.md` (PROPOSED) and pinned by `tools/balance_simulator/test_bot_voting.py` in Domain/Python CI. Approving or changing the bot policy remains an owner decision; outcome distributions stay non-evidence for balance.

## Phase 5 — CI/CD

- [x] 5.1 Add a Domain/Python workflow at `.github/workflows/ci.yml`.
- [x] 5.2 Add a separate Core workflow at `.github/workflows/core-ci.yml` using `.NET 10`.
- [x] 5.3 Configure the Domain `.NET 10`, Python regression, and Core `.NET 10` test commands.
- [x] 5.4 Verify successful GitHub Actions runs and fix any environment-specific failures; the two test workflows succeeded on `1b209b79261cba617bb68615746f115970422a8f`, `9213e4e96e3a3a680fa39d02935208958238b229`, and `2e0304bf5151b77b618053f664efaf5ad6efdef5` and `ad22b9ddb21ca48f9e30aa7f3560cf3e56f632c4`. On `ad22b9d`, Domain/Python run `45786760809`, Core run `45786760709`, and Documentation Governance run `45786760800` succeeded; CodeQL dynamic run `45786760616` also completed successfully. See `docs/operations/GITHUB_TOOLING.md`.
- [x] 5.5 Complete complementary security scanning and repository-quality checks. Gitleaks (including full-history scan), actionlint, zizmor, and Ruff succeeded on the current `main` evidence; Codacy is also a required PR gate after stable results on six merged PRs. See [the 2026-12-19 state record](docs/operations/REPOSITORY_STATE_2026-12-19.md).
- [ ] 5.6 Review Dependabot, Code Scanning, and Secret Scanning alerts when read access is available. As of 2026-12-19, the alert-list endpoints return 403, so contents/counts remain unknown; vulnerability alerts are enabled (`204`) and automated security fixes are enabled (`true`). Do not report the alerts as clear.

Workflow configuration was added in the 2026-11-22 follow-up. Both workflows completed successfully on SHA `1b209b79261cba617bb68615746f115970422a8f`: [Domain/Python run 44966048222](https://github.com/ar-and-you/CostOfStaying/actions/runs/44966048222) and [Core run 44966048268](https://github.com/ar-and-you/CostOfStaying/actions/runs/44966048268). The Domain job emitted non-blocking XML-documentation warnings. The CI deliberately excludes simulated playtest sessions and absent audit utilities. See `docs/operations/GITHUB_TOOLING.md` for remaining limits and live GitHub settings.

## Phase 6 — Unity integration

- [ ] 6.1 Create/select the Unity project and verify its editor and scripting profile.
- [ ] 6.2 Define the managed-plugin integration procedure.
- [ ] 6.3 Integrate the approved library boundary.
- [ ] 6.4 Implement the Unity-side `IMatchClock` adapter.
- [ ] 6.5 Validate integration in the Unity Editor.
- [ ] 6.6 Add Unity/mobile CI only after a valid Unity project and build prerequisites exist.

## Phase 7 — Playtesting and balance

- [ ] 7.1 Review simulation assumptions and bot policies.
- [ ] 7.2 Conduct human playtest sessions under the approved consent and privacy rules.
- [ ] 7.3 Record outcomes, comprehension, quit behavior, and qualitative feedback.
- [ ] 7.4 Change balance values only through the applicable gameplay decision process.

## Active engineering work — trusted Host and transport prototype

The following implementation work is tracked in open Issues #30 and #66. Its scope is limited to a deterministic Host/transport prototype; it does not authorize a production network provider, deployment, or gameplay-policy changes.

- #66: implement the serialized trusted Match Host and typed gameplay command execution, respecting the accepted ADR-101 boundary. Typed gameplay handlers remain blocked behind the F-001-B owner decision.
- #30: make a measured adapter decision from evidence; do not select a production dependency by assumption.

Completed under this track: #33 closed via PR #175 (deterministic in-memory transport with loss/duplicate/reorder/delay, reconnect mechanics, and no-half-applied-state end-to-end tests) and #34 closed via PR #176 (bounded reproducible benchmark with CI evidence artifact and decision record `docs/research/TRANSPORT_BENCHMARK_DECISION_RECORD_2026-12-19.md`; in-memory numbers do not approve any provider).

Unity networking provider selection remains deferred. PR #114 introduced a duplicate ADR-105 number; this reconciliation PR #123 renumbers the networking proposal to ADR-107 under ADR-102. ADR-107 remains `PROPOSED` and does not select a provider.
- **Proposed Phase 9 — Backend/hosting readiness:** deployment topology, observability, backup/recovery, cost and operational ownership. Hosting decision D6 blocks deployment, not local server development.
- **Proposed Phase 10 — Human playtest and pre-production exit:** apply the existing consent/privacy plan, obtain at least ten valid human sessions, review evidence and owner decisions, then evaluate D9. No balance values become approved automatically.

These proposals are tracked in [the advisory execution plan](docs/plans/ADVISORY_PLAN_2026-11-26.md). Android remains the first documented platform target; iOS is not assumed.

## Task protocol

For each task, define scope and acceptance criteria, perform only the authorized work, run available verification, and report changed paths, commands, results, and blockers. Never claim a test, build, security scan, integration, or push succeeded unless its result is observed. Keep secrets, signing material, caches, and generated playtest outputs out of Git.
