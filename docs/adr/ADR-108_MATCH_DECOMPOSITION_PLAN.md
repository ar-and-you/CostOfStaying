# ADR-108 — تفكيك `Match.cs` إلى مكوّنات متماسكة داخل Domain

> تنبيه حوكمي: أرقام ADR المشار إليها في نسخ سابقة هي مواد أرشيفية ما لم توجد في `docs/adr/` بحالة مقبولة على `main`.

**الحالة:** PROPOSED | **التاريخ:** 2026-12-16 | **المالك:** مالك المشروع (جهة الاعتماد) | **النطاق:** إعادة هيكلة داخلية لـ `src/CostOfStaying.Domain/Match.cs` دون تغيير سلوك أو API عام

## السياق والمشكلة

`src/CostOfStaying.Domain/Match.cs` يبلغ 822 سطراً ويحتوي 26 دالة تغطي ثماني مسؤوليات متميزة:

1. دورة الحياة وبدء المباراة (`Start` سطر 115، `Tick` سطر 151).
2. جدولة Collapse وإعادة جدولته (`ProcessSimulationEventsAt` 266، `ApplyCollapse` 309، `RescheduleCollapses` 343، `CurrentCollapseIntervalSeconds` 336).
3. Vitality والـ Debuffs (`AdvanceVitalityAndDebuffs` 777، `CreateNextDebuffId` 330).
4. الانتقال إلى Spirit (`TransitionToSpirit` 367).
5. التحويل Transfer (التحقق والتنفيذ، 402–584، خمس دوال).
6. التصويت (`OpenVote` 585، `CastVote` 600، `CloseVote` 628).
7. Echo وHint (`CollectEcho` 663، `TrySendHint` 681).
8. شروط النهاية وبث الأحداث (`EvaluateEndConditions` 703، `Emit` 817).

هذا خطر صيانة مؤكد (god object): أي تعديل على مسؤولية واحدة يلامس ملفاً واحداً يحمله الجميع، وتعارضات الدمج متكررة (نموذج حي: PR #125 و#142 يعدلان الملف ذاته). لا توجد أخطاء مؤكدة جديدة في الفحص البنيوي؛ الدافع هو قابلية الصيانة وحدها.

القيد الحاكم: [ADR-101](ADR-101_DOMAIN_CORE_BOUNDARY.md) يجعل `Domain.Match` المصدر الوحيد لحالة اللعب؛ أي تفكيك يجب أن يبقى داخل مشروع `Domain` دون نقل مسؤوليات إلى `Core` أو `Host` ودون تغيير أي سلوك أو قيمة توازن.

## القرار (PROPOSED — بانتظار موافقة المالك)

تفكيك داخلي فقط ضمن مشروع `Domain`: استخراج مكوّنات داخلية (internal) متماسكة تحتفظ `Match` بملكيتها واستدعائها:

- `CollapseScheduler` — الجدولة وإعادة الجدولة و`ApplyCollapse`.
- `VitalityAdvancer` — تقدم Vitality/Debuffs لكل tick.
- `TransferPolicy` — `ValidateTransfer`/`EvaluateTransfer`/`ExecuteTransfer`.
- `VotingProcedure` — فتح/إغلاق/تسجيل الأصوات.
- `EndConditionEvaluator` — تقييم شروط النهاية.

يبقى السطح العام لـ `Match` كما هو تماماً (لا تغيير في التوقيعات ولا الأحداث ولا القيم)، وتُحفظ دلالات الترتيب الزمني للأحداث كما هي.

## البدائل المدروسة

| البديل | المزايا | المخاطر/العيوب | سبب القبول/الرفض |
|---|---|---|---|
| تفكيك داخلي (مقترح) | يزيل خطر god object دون تغيير سلوك | جهد هندسي + خطر انزلاق دلالي | مرشح للقبول بشرط جناح الاختبارات الكامل |
| partial classes فقط | أرخص تنفيذاً | لا يعالج التماسك، مجرد توزيع أسطر | مرفوض — تحسين شكلي |
| نقل مسؤوليات إلى Core/Host | — | يخالف ADR-101 صراحة | مرفوض |
| إبقاء الوضع | صفر مخاطر | استمرار تكاليف الدمج والصيانة المتصاعدة | بديل الوقوف الافتراضي |

## التبعات

- إيجابية: عزل تعديلات اللعب، خفض تعارضات الدمج، قابلية اختبار أوسع لكل مكوّن.
- سلبية: ملفات جديدة في Domain ومراجعة أكبر للـ PR التنفيذي.
- أمن/خصوصية: لا تأثير — لا I/O ولا معرفة بالنقل.
- صيانة/ترخيص/تشغيل: لا تبعيات جديدة.

## التنفيذ والتحقق

- الملفات المتأثرة: `src/CostOfStaying.Domain/Match.cs` وما يستخرج منه من ملفات جديدة داخل `src/CostOfStaying.Domain/` فقط؛ بدون أي تعديل في `Core` أو `Host` أو `tools/balance_simulator/simulate.py`.
- معايير القبول: `dotnet build` + `dotnet test` كاملة ناجحة؛ جناح parity السيناريائي (`tests/parity/run_scenarios.py`) أخضر بمقارنة أحداث order-sensitive دون أي تغيير في الـ golden snapshots؛ صفر تغيير في قيم التوازن أو `MatchConfig`.
- شرط مسبق: دمج PR #150 (جناح parity السيناريائي) ليكون صافي الأمان قائماً قبل اللمس.

## الترحيل والتراجع

تنفيذ عبر PR واحد مركّز على فرع مستقل؛ التراجع = إغلاق الـ PR دون دمج (لا ترحيل بيانات ولا تغيير تخزين).

## المراجع

- [ADR-101 — حد Domain/Core](ADR-101_DOMAIN_CORE_BOUNDARY.md)
- [ADR-106 — سياسة Collapse عند تأخر Tick](ADR-106_COLLAPSE_CATCHUP_POLICY.md)
- PR #125 و#142 كنموذج حي لتعارضات التعديل على الملف ذاته.

## المصادر المراجعة (بحث ويب — 2026-12-16)

- Martin Fowler, "This class is too large" — منهجية الاستخراج التدريجي لفئات من فئة كبيرة عبر commits منفصلة، مع استخراج استراتيجيات (strategy) حيث تتنوع السلوكيات: <https://martinfowler.com/articles/class-too-large.html>. يدعم بديل "التفكيك الداخلي التدريجي" ويؤكد التنفيذ على خطوات صغيرة قابلة للتحقق — وهو ما يفرضه معيار القبول أعلاه (جناح parity أخضر على كل خطوة).
- Fowler, *Refactoring* — "Extract Class" (الفئة الكبيرة Large Class كـ code smell قياسي): <https://www.informit.com/articles/article.aspx?p=2952392&seqNum=20> — اختيار المتغيرات/السلوكيات المترابطة معاً لكل مكوّن مستخرج، وهو أساس تجميع المسؤوليات الثماني في المكوّنات الخمسة المقترحة.
- مناقشة Stack Overflow حول تفكيك God Class: <https://stackoverflow.com/questions/14870377/how-do-you-refactor-a-god-class> — تحذير عملي من التفكيك المتزامن مع استمرار التعديلات على الفئة ذاتها؛ يدعم شرط "دمج PR #125/#142 أولاً" (الملف تحت تعديل) قبل بدء التنفيذ.
