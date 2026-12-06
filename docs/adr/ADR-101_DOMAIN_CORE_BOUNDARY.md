# ADR-101 — حد Domain/Core والهوية والوقت والأحداث

> **تنبيه حوكمي:** هذا سجل **PROPOSED** وليس قراراً معتمداً. وجوده لا ينقل أي عنوان إلى `APPROVED` ولا يجيز ترحيلاً أو دمجاً. الرقم `101` مؤقت ضمن مقترح الترقيم في [ADR-102](ADR-102_ADR_NUMBERING_AND_ARCHIVE_CONFLICTS.md) ولم يعتمده مالك المشروع بعد.

**الحالة:** PROPOSED (مع قيد ملكية حالة أقرّه المالك ضمن نطاق محدود) | **التاريخ:** 2026-12-03؛ مراجعة قيد الملكية: 2026-12-06 | **المالك:** مالك المشروع (جهة الاعتماد) | **النطاق:** الحد بين `Domain` و`Core` وعقد تكاملهما عبر `Host`

**المرشح المرجعي:** `CAND-ARCH-01` في [المرحلة 71 — تطبيع فهرس ADR](../operations/ARCHIVE_RECONCILIATION_STAGE71_ADR_CATALOGUE_NORMALIZATION_2026-11-27.md). البوابات ذات الصلة: `D2` و`D-07` في [سجل القرارات المفتوحة](../governance/OPEN_DECISION_REGISTER.md) — وتبقى مفتوحة بعد هذا السجل.

## السياق والمشكلة

1. المشروعان منفصلان على `main`، وكل منهما يستهدف `netstandard2.1`، ولا يوجد `ProjectReference` بينهما؛ هذا وصف للتنفيذ الحي في [DOMAIN_CORE.md](../architecture/DOMAIN_CORE.md) وليس قراراً.
2. توجد اختلافات بنيوية غير محسومة بين النموذجين تمنع أي دمج ميكانيكي: الهوية (`Guid` مقابل `ulong` typed)، وVitality (`double` مقابل `uint`)، ودورة حياة اللاعب، ومصدر الوقت (`IMatchClock` مقابل `ServerTick`)، و`RequestId` مقابل `CommandSequenceId`، وترتيب الأحداث.
3. نسخ أرشيفية من ADR-021 وADR-023 تصف نقلاً/توحيداً، وADR-007 الأرشيفي يوثق دورة حياة مختلفة عن `PlayerState` الحي. لا يحمل أيٌّ منها سلطة على `main` وفق [docs/adr/README.md](README.md) و[الحوكمة](../governance/PROJECT_GOVERNANCE.md).
4. البوابتان `D2` (عقد Domain/Core) و`D-07` (حد Domain/Core وخرائط الأنواع والهويات والوقت) مفتوحتان، وتشترطان قرار مالك مكتوباً.
5. نجاح اختبارات NUnit في Core لا يثبت وجود transport adapter أو persistence أو سياسة gameplay معتمدة؛ التغطية التنفيذية موثقة في [مصفوفة المرحلة 60](../operations/ARCHIVE_RECONCILIATION_STAGE60_LEGACY_CORE_ADR_COVERAGE_2026-11-27.md) كدليل تغطية لا كاعتماد.

## قيد ملكية الحالة الذي أقرّه المالك — 2026-12-06 (نطاق محدود)

أقرّ المالك صراحةً المبدأ التالي في المحادثة بتاريخ 2026-12-06:

1. `Domain.Match` هو المصدر الوحيد لحالة اللعب، بما فيها Vitality وLifecycle وحالة المباراة والانتقالات التي تنتج عن قواعد اللعب.
2. `Core` يملك الجلسات والاتصالات والعضوية التقنية والتسلسل والقبول التقني، ولا ينشئ نسخة موازية من Vitality أو Lifecycle ولا يتخذ قرارات أهلية Gameplay اعتماداً على حالة لعب مكررة.
3. `Host` ينسق دورة حياة Match runtime ويربط الهويات والجلسات التقنية بـDomain aggregate؛ وتُفحص أهلية فعل اللعب من حالة `Domain.Match` داخل مسار التنفيذ المملوك للمباراة.

هذا إقرار محدد بمبدأ الملكية فقط. لا يعني قبول ADR-101 بكامله، ولا يغلق D2 أو D-07، ولا يحسم تحويلات الهوية/الوقت/الأحداث أو دلالات Vitality/Lifecycle. يظل السجل كله `PROPOSED` حتى استكمال القرارات المتبقية وإجراءات الاعتماد الرسمية.

## القرار المقترح (PROPOSED — المتبقي بانتظار الحسم)

1. **تثبيت الانفصال:** يبقى `Domain` و`Core` مشروعين منفصلين دون `ProjectReference` بينهما ودون نقل ملفات. لا يبدأ ترحيل أو توحيد.
2. **تحديد المسؤوليات المستهدفة:**
   - `Domain`: المصدر canonical لقواعد وحالة المباراة، بما فيها Vitality وLifecycle وCollapse/Transfer/Vote/Spirit، بلا I/O أو Unity أو معرفة بالنقل والتخزين.
   - `Core`: primitives التقنية للـcommand envelope/sequence/session/connection/technical membership/admission/cleanup. أي authorization داخل Core يقتصر على صلاحية الجلسة والعضوية التقنية والتسلسل؛ لا يكرر Gameplay authorization أو حالة اللاعب.
   - `Host`: يملك Match runtime composition وsingle-writer owner loop، وربط `ActorId` و`MatchId` بـDomain identities، ويستدعي Domain للتحقق من شروط اللعب وتنفيذ قواعده. المصادقة الفعلية تحتاج Credential Provider لم يُختر بعد.
3. **عدم استيراد أي ADR أو كود من الأرشيف** بموجب هذا السجل؛ تبقى مواد الأرشيف مرجعاً تاريخياً فقط.
4. **إبقاء بقية الحد النهائي مفتوحاً** حتى تُحسم الشروط المسبقة الستة في [DOMAIN_CORE.md](../architecture/DOMAIN_CORE.md#متطلبات-قرار-الترحيل): استراتيجية الهوية، وحدات/دقة Vitality، خريطة Lifecycle، محوّل الساعة، علاقة `RequestId` بـ`CommandSequenceId`، وترتيب/تخزين/إعادة تشغيل الأحداث.

هذا السجل **لا** يغيّر أي API عام أو قيمة توازن أو enum، ولا يفتح جلسات لعب بشرية، ولا يجيز نقل/دمج المشروعين.

## البدائل المدروسة

| البديل | المزايا | المخاطر/العيوب | سبب القبول/الرفض |
|---|---|---|---|
| أ) الإبقاء على الانفصال + Host-owned integration (مقترح) | يحافظ على استقرار الشفرة والاختبارات؛ لا يكسر `netstandard2.1`؛ يحمي Domain كمصدر الحقيقة | يتطلب Host composition وعقداً دقيقاً لـCore technical admission | موصى به لأنه ينسجم مع قيد الملكية الذي أقره المالك ومع التنفيذ الحي |
| ب) نقل قواعد Domain إلى Core (ADR-021 الأرشيفي) | مسار واحد وحدود أقل | يخالف حالة `main`؛ يتطلب قرار مالك؛ يخلط قواعد اللعب ببنية الأوامر | مرفوض ما لم يصدر قرار مالك مستقل ومخطط ترحيل |
| ج) طبقة adapter بلا تغيير المشروعين | انتقال تدريجي؛ قابل للتراجع | تحتاج عقد تحويل معتمداً أولاً؛ وإلا تنشئ تطابقاً وهمياً بين `Guid`/`ulong` و`double`/`uint` | مؤجل حتى الشروط المسبقة 1–6 |
| د) دمج كامل في مشروع واحد | بساطة توزيع | يكسر التوافق، ويضيّع فصل قواعد اللعب عن primitives الأوامر، ولا يوجد دليل اختبار يغطيه | مرفوض حالياً |

## التبعات

- **إيجابية:** يمنع إعادة هيكلة غير قابلة للتراجع؛ يحفظ دليل الاختبارات الحالي؛ يمنع وجود مصدرين لحالة اللعب؛ يبقي Domain/Core منفصلين.
- **سلبية:** يترك اختلافات تمثيل الهوية والوقت وVitality قائمة إلى أن تُحسم محولات/عقودها؛ ويتطلب Host owner composition.
- **أمن/خصوصية:** لا أثر مباشر؛ لكن الحد يحدد أن المصادقة وربط `ActorId` مسؤولية host، ولا تُستنتج من هذا السجل آلية تحقق أو مزود هوية.
- **صيانة/تشغيل:** يحتاج اختبارات contract بين المشروعين قبل أي ربط مستقبلي، ولا يضيف تبعيات أو خدمات.

## التنفيذ والتحقق

- **الملفات المتأثرة في PR #87:** `ROADMAP.md`، `docs/README.md`، `docs/adr/ADR-101_DOMAIN_CORE_BOUNDARY.md`، `docs/adr/ADR-103_BRANCH_AND_PR_POLICY.md`، `docs/adr/README.md`، `docs/architecture/DOMAIN_CORE.md`، `docs/architecture/HOST_RUNTIME_BOUNDARY.md`، `docs/architecture/MATCH_HOST_ENGINEERING_BLUEPRINT.md`، `docs/governance/BRANCH_LIFECYCLE_POLICY.md`، `docs/governance/GIT_AND_MERGE_POLICY.md`، `docs/governance/GIT_POLICY_RESOLUTION.md`، `docs/governance/OPEN_DECISION_REGISTER.md`، و`docs/operations/ADR_INTAKE_2026-12-03.md`. لا تغيير في `src/` أو `tests/`؛ التعديلات توثيقية/حوكمية ولا تنفذ عقد Host.
- **التحقق:** سجل الاستقبال يوثق تدقيق الروابط المحلي السابق. على رأس PR #87 السابق `b5ae65c78c1b917c4844e948bae87349bfff8e6b` نجحت فحوص CI المذكورة في تعليق المراجعة، لكن أُلغيت مهمتا Core وDomain/Python ثم أعيد تشغيلهما. يجب ربط أي حكم نهائي بنتائج الرأس الحالي بعد آخر تعديل؛ لا يُستنتج اعتماد ADR أو وسم `VERIFIED` من نجاح CI.
- **معايير القبول المستقبلية:** (1) اعتماد المالك الصريح لنص ADR-101 النهائي بعد فصل القيد المعتمد عن المسائل المفتوحة؛ (2) حسم بقية D2/D-07 بمصادر حاكمة؛ (3) تحديث `OPEN_DECISION_REGISTER.md` و`POLICY_REGISTER.md` عند انطباقهما؛ (4) أي ترحيل لاحق يحتاج خطة قابلة للتراجع واختبارات contract/regression وCI على SHA التنفيذ.

## الترحيل والتراجع

لا ترحيل في هذا السجل. في حال اعتماد الترحيل لاحقاً بأي صيغة، يلزم ترتيب قابل للتراجع (إبقاء الواجهات القديمة دورة إهمال واحدة على الأقل) وخطة rollback موثقة قبل البدء. التراجع عن هذا السجل نفسه هو إبقاؤه `PROPOSED` أو تحويله إلى `REJECTED` بقرار مالك مكتوب.

## المراجع

- [docs/adr/README.md](README.md) — فهرس ADR وشروط الاستيراد.
- [docs/adr/ADR_TEMPLATE.md](ADR_TEMPLATE.md) — قالب السجل.
- [docs/architecture/DOMAIN_CORE.md](../architecture/DOMAIN_CORE.md) — الحالة الفعلية ومصفوفة التوافق.
- [docs/governance/OPEN_DECISION_REGISTER.md](../governance/OPEN_DECISION_REGISTER.md) — البوابات `D2` و`D-07`.
- [docs/governance/PROJECT_GOVERNANCE.md](../governance/PROJECT_GOVERNANCE.md) — سلطة المالك وتسلسل فض النزاع.
- [المرحلة 71](../operations/ARCHIVE_RECONCILIATION_STAGE71_ADR_CATALOGUE_NORMALIZATION_2026-11-27.md) — مرشح `CAND-ARCH-01`.
- [المرحلة 60](../operations/ARCHIVE_RECONCILIATION_STAGE60_LEGACY_CORE_ADR_COVERAGE_2026-11-27.md) — تغطية عقود Core في الأرشيف.
- [المرحلة 58](../operations/ARCHIVE_RECONCILIATION_STAGE58_DOMAIN_CORE_COMPATIBILITY_MATRIX_2026-11-27.md) — مصفوفة التوافق قبل أي ترحيل.
