# سجل تحقق كتالوج ADR وحدود Domain/Core — 2026-12-07

**النوع:** سجل تحقق عمليات (ليس ADR وليس قراراً معمارياً)
**المرجعية:** `main` عند SHA `c8c9a9b87a33eb251070b8e3aee0df8a3eb88971`
**النطاق:** دعم بندي [ROADMAP](../../ROADMAP.md) 1.3 (استيراد وتسوية كتالوج ADR) و1.4 (ترسيم حدود Domain/Core) — بلا استيراد، بلا اعتماد، بلا تغيير في `src/` أو `tests/` عدا اختبار انحدار حدود المشروعات الموثق أدناه.
**الفهرس المرجعي:** [docs/adr/README.md](../adr/README.md)

> هذا السجل لا يستورد أي مادة أرشيفية، ولا يعتمد أي ADR، ولا يغلق أي بوابة (`D2`/`D-07`). كل ما فُحص فعلياً موسوم `VERIFIED`، وكل ما يتطلب قرار مالك المشروع موسوم `TBD`.

## 1. جرد كتالوج ADR — مصدر-بمصدر (1.3)

### 1.1 السجلات الحية في `docs/adr/`

| السجل | الحالة | الدليل |
|---|---|---|
| [ADR-101](../adr/ADR-101_DOMAIN_CORE_BOUNDARY.md) | `PROPOSED` | ترويسة السجل ذاتها؛ بوابتا `D2`/`D-07` مفتوحتان في [سجل القرارات المفتوحة](../governance/OPEN_DECISION_REGISTER.md) |
| [ADR-102](../adr/ADR-102_ADR_NUMBERING_AND_ARCHIVE_CONFLICTS.md) | `PROPOSED` | ترويسة السجل ذاتها؛ ترقيم `101+` غير ملزم قبل التوقيع |
| [ADR-103](../adr/ADR-103_BRANCH_AND_PR_POLICY.md) | `PROPOSED` (يسجل سياسة نافذة عبر `GOV-02`) | ترويسة السجل ذاتها |

**`VERIFIED`:** لا يوجد في `docs/adr/` أي سجل بحالة `APPROVED` أو `ACCEPTED` أو `SUPERSEDED` أو `REJECTED` على `main` عند SHA المرجعي. `ADR-004`..`ADR-028` كلها مواد أرشيفية في `docs/archive/` فقط.

### 1.2 جميع مراجع ADR في الوثائق الحية (خارج `docs/archive/`)

فُحص كل ملف حي يذكر رقم ADR (`grep -rhoE "ADR-[0-9]{3}" docs/ README.md CONTRIBUTING.md AGENTS.md`). النتيجة:

- الأرقام `ADR-001`..`ADR-028` تظهر فقط في: سجلات العمليات المؤرَّخة في `docs/operations/` (تقارير مصالحة أرشيفية، لا تُقرأ كحالة حالية)، أو في وثائق `docs/governance/` و`docs/plans/` و`docs/research/` و`docs/quality/` بصياغة صريحة تنفي الاعتماد (مثل: "لا تُستورد ADR-028 دون مراجعة منفصلة"، "فجوة ADR-024 محجوزة ولا تُملأ بالتخمين").
- الأرقام `ADR-101`/`ADR-102`/`ADR-103` تشير دائماً إلى السجلات الحية الثلاثة بصفتها `PROPOSED`.
- **`VERIFIED`:** لا توجد أي وثيقة حية تصف مادة ADR أرشيفية بأنها مقبولة أو نافذة على `main`.

### 1.3 الروابط الداخلية والفهارس

- **`VERIFIED`:** `bash tools/docs_audit.sh` → `OK: 202 Markdown documents; no broken/outside links; all reachable from docs/README.md` (exit 0) على SHA المرجعي.
- فهرس `docs/adr/README.md` يشير إلى سجل الاستقبال [ADR_INTAKE_2026-12-03.md](ADR_INTAKE_2026-12-03.md) و[المرحلة 71](ARCHIVE_RECONCILIATION_STAGE71_ADR_CATALOGUE_NORMALIZATION_2026-11-27.md) وكلاهما موجود ويمكن الوصول إليه.

### 1.4 حالة التعارضات الموثقة C-01..C-08 (محدَّثة عند SHA المرجعي)

| # | التعارض | الحالة عند 2026-12-07 | الوسم |
|---|---|---|---|
| C-01 | ازدواج ADR-005 (نسختان مختلفتا العنوان) | محسوم جزئياً بمصالحة `D1` (`CLOSED_RECONCILED`): النسخة الأولى تبقى أرشيف مستبدل؛ النسخة الثانية مرشح يُعاد ترقيمه فقط عند الاستيراد | `TBD` (الاستيراد/إعادة الترقيم قرار مالك) |
| C-02 | فجوة ADR-024 | تبقى فجوة محجوزة وموثقة؛ لا يُنشأ قرار لملئها | `TBD` |
| C-03 | حالات `APPROVED` أرشيفية (ADR-008..014 بموجب ADR-027) | التنفيذي الحي في Core لا يمنحها اعتماداً؛ ADR-102 §4 يمنع النقل | `TBD` |
| C-04 | ADR-028 مقابل السياسة الحية (`GOV-02`) | لا استيراد؛ [GIT_POLICY_RESOLUTION.md](../governance/GIT_POLICY_RESOLUTION.md) هو المرجع | `TBD` |
| C-05 | عدد Workflows في `CONTRIBUTING.md` | **أُصلح**: أربعة عشر Workflow عبر PR #77 المدمج (commit `c1e6c50`) | `VERIFIED` |
| C-06 | أمر اختبار Core في README | أُغلق كإنذار كاذب (السطر 33 سليم في الملف نفسه) | `VERIFIED` (إغلاق بلا تعديل) |
| C-07 | وصف حماية `main` في تقارير 2026-11-21/22/24 | تاريخي لا يُعاد كتابته؛ الحالة الحية موثقة في PR #88 (2026-12-06): `protected=false` و`enforcement_level=off` مع بقاء سياسة الفرع+PR نافذة تشغيلياً | `VERIFIED` (توثيق الحالة الحية) |
| C-08 | وصف سياسة Git في تقرير المرحلة 71 | تقرير مؤرَّخ لا يُعاد كتابته؛ هذا السجل وسجل الاستقبال هما المرجع للتسوية | `VERIFIED` (المرجع قائم) |

بقية البنود غير المحسومة (C-01 الاستيراد، C-02، C-03، C-04) تبقى `TBD` لقرار مالك المشروع وفق شروط الاستيراد الخمسة في [docs/adr/README.md](../adr/README.md).

## 2. تدقيق حدود Domain/Core بالكود (1.4)

الأوامر التالية نُفذت فعلياً على SHA المرجعي ونتائجها كما هي:

| الفحص | الأمر | النتيجة |
|---|---|---|
| مراجع المشروعات | `grep -E "ProjectReference\|PackageReference" src/*/*.csproj` | Domain: لا مراجع. Core: لا مراجع. Host: يربط Core+Domain فقط. Server.Runtime: لا مراجع |
| Domain→Core | `grep -rln "CostOfStaying.Core" src/CostOfStaying.Domain/` | لا نتائج |
| Core→Domain | `grep -rln "CostOfStaying.Domain" src/CostOfStaying.Core/` | لا نتائج |
| مشاريع الاختبار | `grep -rn "ProjectReference" tests/*/*.csproj` | Domain.Tests→Domain، Core.Tests→Core، Host.Tests→Host، Server.Runtime.Tests→Server.Runtime+Core |

**`VERIFIED`:** صفر تسرب حدود — لا `ProjectReference` بين Domain وCore في أي اتجاه، ولا تسرب namespaces على مستوى الكود، وHost هو نقطة التركيب الوحيدة، ولا توجد مراجع Unity/FishNet في أيٍّ من المشروعين.

**ملاحظة نطاق:** هذا تدقيق للتنفيذ الحي وليس "ترسيماً" للحد. الترسيم النهائي (1.4) يتطلب اعتماد [ADR-101](../adr/ADR-101_DOMAIN_CORE_BOUNDARY.md) وإغلاق `D2`/`D-07` بمصدر حاكم — **`TBD`**.

## 3. اختبار انحدار الحدود (إضافة داعمة لبند 1.4)

أُضيف `tools/repo_boundary_tests/test_project_boundary.py` ويُشغَّل في Domain and Python CI:

- يمنع أي `ProjectReference` من Domain أو Core إلى أي مشروع آخر (يحمي قيد [ROADMAP](../../ROADMAP.md) 2.5: لا ترحيل أو دمج قبل قرار وخططة معتمدين).
- يمنع أي `PackageReference` باسم يحوي Unity/FishNet/Netcode/Mirror في المشروعين (يحمي قيد خط الأساس الهندسي: إبقاء Unity APIs خارج Domain/Core).

**`VERIFIED`:** سجل Domain/Python CI على SHA `3f8feafb6003fed46a90d309537197f8eee5f8bf` شغّل `python3 -m unittest discover -s tools/repo_boundary_tests -v` → 5 اختبارات OK، بما فيها حالات namespace وترتيب الخصائص و`PackageReference Update`.

> الاختبار يحمي الفصل الحالي المعمول به؛ ليس قراراً معمارياً. عند اعتماد ADR-101 وخطط ترحيل لاحقة، يُحدَّث هذا الاختبار ضمن نفس التغيير.

## 4. التحديثات المرافقة

- [docs/adr/README.md](../adr/README.md): ملاحظة تحقق مؤرخة تشير إلى هذا السجل (إضافية، لا تغير أي حالة).
- [ROADMAP.md](../../ROADMAP.md): تحديث فقرة بندَي 1.3/1.4 بنتائج هذه التمريرة مع **إبقاء البندين مفتوحين** (الاستيراد والاعتماد والترسيم قرارات مالك).
- `.github/workflows/ci.yml`: خطوة تشغيل اختبارات حدود المشروعات.

## 5. البنود التي تنتظر قرار المالك (`TBD`)

1. توقيع ADR-101 (أو رفضه) + إغلاق `D2`/`D-07` بمصدر حاكم → يفتح حسم 1.4/2.4.
2. توقيع ADR-102 (مخطط الترقيم `101+`) قبل اعتماد أي سجل حي.
3. توقيع ADR-103 لتحويل `GOV-02` إلى سجل ADR رسمي.
4. أي استيراد من الأرشيف (بما فيه ADR-005 المكرر وفجوة ADR-024) وفق شروط الاستيراد الخمسة.

## 6. التحقق المنفذ فعلياً على هذا الفرع

| الأمر | النتيجة |
|---|---|
| `bash tools/docs_audit.sh` (قبل التغيير على SHA المرجعي) | `OK: 202 Markdown documents; no broken/outside links; all reachable from docs/README.md` (exit 0) |
| `bash tools/docs_audit.sh` (بعد التغيير على هذا الفرع) | `OK: 203 Markdown documents; no broken/outside links; all reachable from docs/README.md` (exit 0) — محلياً لا في GitHub Actions، لذلك لا وسم `VERIFIED` على تشغيل CI بعد |
| `python3 -m pymarkdown -d line-length,md013 scan` على الملفات المعدلة | نظيف (exit 0) |
| `python3 -m unittest discover -s tools/github_workflow_tests` | OK |
| `python3 -m unittest discover -s tools/repo_boundary_tests -v` على SHA `3f8feafb6003fed46a90d309537197f8eee5f8bf` | 5 tests OK في GitHub Actions |
| `ruff check tools/` + `ruff format --check tools/` | نظيف |


## Post-merge integration recheck — 2026-12-07

PR #89 was merged to `main` as
`6ecdbc42d5fd5113fcf83c3d73f5d5edeb93ef2f`. That merge reconciled:

- `DOMAIN_CORE.md`
- `D2_DOMAIN_CORE_CONTRACT.md`
- `OPEN_DECISION_REGISTER.md`

It did not change Domain/Core source project references or accept a new
Gameplay/ADR decision. The catalogue remains an intake record, not an accepted
architecture decision.

The integration branch was created from
`d2aec5ef4bd41a634e356a8c171d79a32cffa6b0` before that merge. It remains
mergeable, but its exact-head workflows must be rerun against the updated
`main` merge base before any merge.

Branch protection remains an administrator action: current branch metadata
reports `protected=false`, and the repository rulesets list is empty.
