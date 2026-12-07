# ADR-101 — حد Domain/Core والهوية والوقت والأحداث

> **تنبيه حوكمي:** هذا سجل **ACCEPTED**. اعتمد المالك الحزمة كاملة بالتوصيات في 2026-12-07 (ملحق حسم البنود الستة أُضيف عبر [PR #117](https://github.com/ar-and-you/CostOfStaying/pull/117)؛ تسجيل الاعتماد: PR الاعتماد هذا). الرقم `101` معتمد وفق مخطط [ADR-102](ADR-102_ADR_NUMBERING_AND_ARCHIVE_CONFLICTS.md). الاعتماد يثبت عقد الحد وتوصيات البنود الستة أدناه **ولا يجيز ترحيلاً أو دمجاً أو أي تغيير كود**؛ ذلك قرار منفصل وفق شروط §4 من [DOMAIN_CORE.md](../architecture/DOMAIN_CORE.md).

**الحالة:** ACCEPTED (اعتماد المالحزمة كاملة بالتوصيات: 2026-12-07؛ سجل الاعتماد: PR الاعتماد هذا) | **التاريخ:** 2026-12-03؛ مراجعة قيد الملكية: 2026-12-06 | **المالك:** مالك المشروع (جهة الاعتماد) | **النطاق:** الحد بين `Domain` و`Core` وعقد تكاملهما عبر `Host`

**المرشح المرجعي:** `CAND-ARCH-01` في [المرحلة 71 — تطبيع فهرس ADR](../operations/ARCHIVE_RECONCILIATION_STAGE71_ADR_CATALOGUE_NORMALIZATION_2026-11-27.md). البوابات ذات الصلة: `D2` و`D-07` في [سجل القرارات المفتوحة](../governance/OPEN_DECISION_REGISTER.md) — كانتا مفتوحتين عند إعداد المسودة، وأُغلقتا بقرار الاعتماد المسجل هنا (2026-12-07).

## السياق والمشكلة

1. المشروعان منفصلان على `main`، وكل منهما يستهدف `netstandard2.1`، ولا يوجد `ProjectReference` بينهما؛ هذا وصف للتنفيذ الحي في [DOMAIN_CORE.md](../architecture/DOMAIN_CORE.md) وليس قراراً.
2. توجد اختلافات بنيوية غير محسومة بين النموذجين تمنع أي دمج ميكانيكي: الهوية (`Guid` مقابل `ulong` typed)، وVitality (`double` مقابل `uint`)، ودورة حياة اللاعب، ومصدر الوقت (`IMatchClock` مقابل `ServerTick`)، و`RequestId` مقابل `CommandSequenceId`، وترتيب الأحداث.
3. نسخ أرشيفية من ADR-021 وADR-023 تصف نقلاً/توحيداً، وADR-007 الأرشيفي يوثق دورة حياة مختلفة عن `PlayerState` الحي. لا يحمل أيٌّ منها سلطة على `main` وفق [docs/adr/README.md](README.md) و[الحوكمة](../governance/PROJECT_GOVERNANCE.md).
4. عند إعداد هذه المسودة كانت البوابتان `D2` (عقد Domain/Core) و`D-07` (حد Domain/Core وخرائط الأنواع والهويات والوقت) مفتوحتين، وتشترطان قرار مالك مكتوباً؛ وقد أُغلقتا لاحقاً بقرار الاعتماد المسجل في هذا السجل.
5. نجاح اختبارات NUnit في Core لا يثبت وجود transport adapter أو persistence أو سياسة gameplay معتمدة؛ التغطية التنفيذية موثقة في [مصفوفة المرحلة 60](../operations/ARCHIVE_RECONCILIATION_STAGE60_LEGACY_CORE_ADR_COVERAGE_2026-11-27.md) كدليل تغطية لا كاعتماد.

## قيد ملكية الحالة الذي أقرّه المالك — 2026-12-06 (نطاق محدود)

أقرّ المالك صراحةً المبدأ التالي في المحادثة بتاريخ 2026-12-06:

1. `Domain.Match` هو المصدر الوحيد لحالة اللعب، بما فيها Vitality وLifecycle وحالة المباراة والانتقالات التي تنتج عن قواعد اللعب.
2. `Core` يملك الجلسات والاتصالات والعضوية التقنية والتسلسل والقبول التقني، ولا ينشئ نسخة موازية من Vitality أو Lifecycle ولا يتخذ قرارات أهلية Gameplay اعتماداً على حالة لعب مكررة.
3. `Host` ينسق دورة حياة Match runtime ويربط الهويات والجلسات التقنية بـDomain aggregate؛ وتُفحص أهلية فعل اللعب من حالة `Domain.Match` داخل مسار التنفيذ المملوك للمباراة.

هذا إقرار محدد بمبدأ الملكية فقط. لا يعني قبول ADR-101 بكامله، ولا يغلق D2 أو D-07، ولا يحسم تحويلات الهوية/الوقت/الأحداث أو دلالات Vitality/Lifecycle. يظل السجل كله `PROPOSED` حتى استكمال القرارات المتبقية وإجراءات الاعتماد الرسمية. (انتهى هذا الوضع: اعتُمد السجل بالحزمة كاملة في 2026-12-07.)

## القرار (ACCEPTED — اعتمده المالك في 2026-12-07)

1. **تثبيت الانفصال:** يبقى `Domain` و`Core` مشروعين منفصلين دون `ProjectReference` بينهما ودون نقل ملفات. لا يبدأ ترحيل أو توحيد.
2. **تحديد المسؤوليات المستهدفة:**
   - `Domain`: المصدر canonical لقواعد وحالة المباراة، بما فيها Vitality وLifecycle وCollapse/Transfer/Vote/Spirit، بلا I/O أو Unity أو معرفة بالنقل والتخزين.
   - `Core`: primitives التقنية للـcommand envelope/sequence/session/connection/technical membership/admission/cleanup. أي authorization داخل Core يقتصر على صلاحية الجلسة والعضوية التقنية والتسلسل؛ لا يكرر Gameplay authorization أو حالة اللاعب.
   - `Host`: يملك Match runtime composition وsingle-writer owner loop، وربط `ActorId` و`MatchId` بـDomain identities، ويستدعي Domain للتحقق من شروط اللعب وتنفيذ قواعده. المصادقة الفعلية تحتاج Credential Provider لم يُختر بعد.
3. **عدم استيراد أي ADR أو كود من الأرشيف** بموجب هذا السجل؛ تبقى مواد الأرشيف مرجعاً تاريخياً فقط.
4. **حسم البنود الستة:** اعتُمدت توصيات [ملحق الحسم](#ملحق-حسم-البنود-الستة--معتمد-بالتوصيات-2026-12-07) في 2026-12-07: (ب1) rebuild-on-join لسجل الهوية دون persistence الآن، (ب2) `Domain double` مصدر وحيد للـVitality وCore بلا حالة Vitality، (ب3) خريطة lifecycle يقودها Domain مع بقاء دلالة resurrection لـD-R2، (ب4) Host يملك الساعة ومحول `ServerTick`، (ب5) فصل `RequestId` عن `CommandSequenceId`، (ب6) ترتيب canonical للأحداث في Domain فقط مع تأجيل persistence/replay إلى بوابة D-04/F-003. التفاصيل والبدائل المرفوضة في الملحق أدناه ([PR #117](https://github.com/ar-and-you/CostOfStaying/pull/117)).

هذا السجل **لا** يغيّر أي API عام أو قيمة توازن أو enum، ولا يفتح جلسات لعب بشرية، ولا يجيز نقل/دمج المشروعين.

## ملحق حسم البنود الستة — معتمد بالتوصيات (2026-12-07)

> صيغ هذا الملحق من المصادر الحية: [متطلبات قرار الترحيل في DOMAIN_CORE.md](../architecture/DOMAIN_CORE.md) و[D2](../decisions/D2_DOMAIN_CORE_CONTRACT.md) والقيد المعتمد أعلاه. اعتمد المالك التوصيات الست كاملة في 2026-12-07. **لا يجيز هذا الاعتماد ترحيلاً أو دمجاً أو أي تغيير كود.**

> **اعتماد المالك (2026-12-07):** اعتُمدت الحزمة كاملة **بالتوصيات** (ب1أ، ب2أ، ب3أ، ب4أ، ب5أ، ب6أ)؛ القيم الزمنية وحدود tickInterval تبقى PROPOSED FOR PLAYTEST عبر مسار D-R5/D8. سجل الاعتماد: PR الاعتماد هذا.

### ب1 — استمرارية سجل ربط الهوية (تتمة Option A المعتمدة)

الواقع الحي: السجل process-local في `CostOfStaying.Host.IdentityMappingRegistry` (PR #76)؛ وpersistence/recovery للمابّينغ ما زالت مفتوحة.

| الخيار | الوصف | التقييم |
|---|---|---|
| 1أ (**توصية**) | إعادة بناء الربط عند إلحاق اللاعب/الجلسة (rebuild-on-join) دون persistence؛ وربط السجل بمستند snapshot المباراة لاحقاً ضمن بوابة persistence العامة | لا حالة جديدة؛ متسق مع process-local الحالي؛ يؤجل persistence لقراره العام |
| 1ب | persistence كامل للسجل الآن | يسبق قرار persistence العام (D-04/F-003) |
| 1ج | اشتقاق حتمي من `Guid` (hash) | يقيد تخصيص الهوية مستقبلاً ويصعّب الاختبار |

### ب2 — وحدة ودقة Vitality

الواقع الحي: Domain `double` canonical مع decay per-second؛ Core `uint` في `VitalityAccount`.

| الخيار | الوصف | التقييم |
|---|---|---|
| 2أ (**توصية**) | `Domain double` مصدر وحيد لحالة اللعب؛ Core لا يملك حالة Vitality (الاعتماد الحالي على `IVitalityAccount` يعالَج كفجوة تعاقدية قبل F-002)؛ أي عرض تقني في Core يُقرأ من Domain عبر Host | يطبق قيد الملكية المعتمد حرفياً؛ يمنع وجود مصدرين |
| 2ب | توحيد fixed-point (سنتي-Vitality مثلاً) في الطبقتين | يغيّر Domain الحي وتستلزم قيمه playtest |
| 2ج | `double` في كل الطبقات | يوسع حالة اللعب في Core مخالفة القيد |

### ب3 — خريطة Lifecycle

الواقع الحي: Domain: Connecting/Alive/Dead/Spirit/Disconnected/Spectating؛ Core account: Alive/Spirit/Eliminated.

| الخيار | الوصف | التقييم |
|---|---|---|
| 3أ (**توصية**) | جدول خريطة معتمد يقود من Domain (المصدر canonical): Dead→Dead وSpirit→Spirit؛ `Eliminated` في Core حالة تقنية للعرض فقط ودلالاتها المنتجية لقرار D-R2؛ resurrection يبقى مفتوحاً لـD-R2 | يفصل الوصف التقني عن دلالة المنتج دون ترحيل أنواع |
| 3ب | توحيد enum في الطبقتين | ترحيل نوعي مسبق بلا قرار منتج |
| 3ج | إبقاء كل نموذج مستقلاً بلا خريطة معتمدة | يُبقي فجوة D-07 قائمة |

### ب4 — محول الساعة وملكيتها

الواقع الحي: Domain `IMatchClock.NowSeconds: double` monotonic و`Tick(deltaSeconds)`؛ Core `ServerTick: ulong`.

| الخيار | الوصف | التقييم |
|---|---|---|
| 4أ (**توصية**) | Host يملك الساعة: عداد monotonic، و`ServerTick = floor(elapsed / tickInterval)`؛ Domain يبقى على `IMatchClock` المحقونة والمحوّل في Host؛ قيمة `tickInterval` معلمة host تبقى PROPOSED FOR PLAYTEST | لا تغيير في عقود Domain؛ ملكية وقت واضحة |
| 4ب | تحويل Domain إلى ticks | يغيّر عقود Domain الحية |
| 4ج | ساعتان مستقلتان دون ربط موثق | غموض تزامن عند الربط المستقبلي |

### ب5 — علاقة RequestId بـCommandSequenceId

الواقع الحي: `RequestId` نصي لنقل المعاناة داخل نطاق Match في Domain؛ `CommandSequenceId` لكل Session و`EventSequenceId` في Core.

| الخيار | الوصف | التقييم |
|---|---|---|
| 5أ (**توصية**) | فصل الأدوار: `RequestId` مفتاح idempotency داخل نطاق Match في Domain؛ `CommandSequenceId` ترتيب أوامر تقني لكل Session في Core؛ لا ربط 1:1؛ idempotency عبر restart تتبع قرار persistence (بوابة منفصلة) | أصغر تغيير؛ متسق مع التنفيذ الحي |
| 5ب | اشتقاق `RequestId` من `CommandSequenceId` | يربط دلالة اللعب ببنية النقل |
| 5ج | توحيد المعرف في الطبقتين | ترحيل نوعي واسع |

### ب6 — ترتيب الأحداث والتخزين وإعادة التشغيل

الواقع الحي: `DomainEvent` بقائمة إلحاقية داخل `Match` بقيمة `AtSeconds`؛ Core عقود `EventSequenceId`/`ServerTick`؛ لا persistence في الطبقتين.

| الخيار | الوصف | التقييم |
|---|---|---|
| 6أ (**توصية**) | الترتيب canonical داخل Domain فقط (إلحاق تسلسلي مع `AtSeconds`)؛ لا persistence ولا replay في هذه المرحلة؛ event sourcing/replay بوابة منفصلة مرتبطة بـD-04/F-003 | يبقي النطاق صغيراً وقابلاً للتراجع |
| 6ب | event sourcing كامل الآن | استثمار كبير بلا مستهلك قبل الخادم |
| 6ج | `SequenceId` موحد عبر الطبقتين | يخلط دلالات اللعب بالنقل |

**أثر الاعتماد (منفذ):** اعتمد المالك التوصيات الست كاملة، ورُفع ADR-101 إلى `ACCEPTED` وأُغلقتا `D2` و`D-07`، وحُدّث [D2](../decisions/D2_DOMAIN_CORE_CONTRACT.md) والفهرس وسجل القرارات المفتوحة و`POLICY_REGISTER.md` عبر PR الاعتماد الحالي. **لا يجيز ذلك أي تغيير كود أو ترحيلاً**؛ فهما قراران منفصلان وفق شروط §4 من [DOMAIN_CORE.md](../architecture/DOMAIN_CORE.md).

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
- **معايير القبول المستقبلية:** (1) اعتماد المالك الصريح لنص ADR-101 النهائي بعد فصل القيد المعتمد عن المسائل المفتوحة؛ (2) حسم بقية D2/D-07 بمصادر حاكمة؛ (3) تحديث `OPEN_DECISION_REGISTER.md` و`POLICY_REGISTER.md` عند انطباقهما؛ (4) أي ترحيل لاحق يحتاج خطة قابلة للتراجع واختبارات contract/regression وCI على SHA التنفيذ. **تحقق:** تحققت (1)–(3) في 2026-12-07 باعتماد المالك الحزمة كاملة بالتوصيات (PR الاعتماد هذا)؛ ويبقى (4) شرطاً لأي ترحيل مستقبلي.

## الترحيل والتراجع

لا ترحيل في هذا السجل. التراجع عن الاعتماد هو تحويله إلى `REJECTED` أو `SUPERSEDED` بقرار مالك مكتوب. في حال اعتماد الترحيل لاحقاً بأي صيغة، يلزم ترتيب قابل للتراجع (إبقاء الواجهات القديمة دورة إهمال واحدة على الأقل) وخطة rollback موثقة قبل البدء. التراجع عن هذا السجل نفسه يتطلب قرار مالك مكتوباً بتحويله إلى `REJECTED` أو `SUPERSEDED`.

## المراجع

- [docs/adr/README.md](README.md) — فهرس ADR وشروط الاستيراد.
- [docs/adr/ADR_TEMPLATE.md](ADR_TEMPLATE.md) — قالب السجل.
- [docs/architecture/DOMAIN_CORE.md](../architecture/DOMAIN_CORE.md) — الحالة الفعلية ومصفوفة التوافق.
- [docs/governance/OPEN_DECISION_REGISTER.md](../governance/OPEN_DECISION_REGISTER.md) — البوابات `D2` و`D-07`.
- [docs/governance/PROJECT_GOVERNANCE.md](../governance/PROJECT_GOVERNANCE.md) — سلطة المالك وتسلسل فض النزاع.
- [المرحلة 71](../operations/ARCHIVE_RECONCILIATION_STAGE71_ADR_CATALOGUE_NORMALIZATION_2026-11-27.md) — مرشح `CAND-ARCH-01`.
- [المرحلة 60](../operations/ARCHIVE_RECONCILIATION_STAGE60_LEGACY_CORE_ADR_COVERAGE_2026-11-27.md) — تغطية عقود Core في الأرشيف.
- [المرحلة 58](../operations/ARCHIVE_RECONCILIATION_STAGE58_DOMAIN_CORE_COMPATIBILITY_MATRIX_2026-11-27.md) — مصفوفة التوافق قبل أي ترحيل.
