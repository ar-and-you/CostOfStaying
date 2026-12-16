# ADR-109 — إزالة أنواع VitalityLegacy من Core (`VitalityAccount` و`PlayerGameplayState`)

> تنبيه حوكمي: أرقام ADR المشار إليها في نسخ سابقة هي مواد أرشيفية ما لم توجد في `docs/adr/` بحالة مقبولة على `main`.

**الحالة:** PROPOSED | **التاريخ:** 2026-12-16 | **المالك:** مالك المشروع (جهة الاعتماد) | **النطاق:** حذف أنواع legacy غير مستخدمة من `src/CostOfStaying.Core/Domain/` — لا تغيير سلوك

## السياق والمشكلة

البند (ب2) المعتمد في [ADR-101](ADR-101_DOMAIN_CORE_BOUNDARY.md) ينص على أن `Domain double` هو المصدر الوحيد للـ Vitality وأن **Core بلا حالة Vitality**. الفحص الحي أثبت بقاء نوعين متناقضين مع ذلك داخل `Core/Domain`:

- `src/CostOfStaying.Core/Domain/VitalityAccount.cs` (91 سطراً): يحمل `PlayerLifecycleState` وقيم vitality `uint`.
- `src/CostOfStaying.Core/Domain/PlayerGameplayState.cs` (46 سطراً): struct لحالة لعب لكل لاعب.

PR #121 أزال **الاستخدام** منهما من العضوية والتركيب (`CoreComposition.CreateVitalityAccount` حُذف من مسار التركيب) ووثّق صراحة أن الحذف الفعلي للنوعين مؤجل لقرار مالك مستقل — وهذا السجل هو هذا القرار المقترح. بعد دمج خط التكامل (PR #145 الذي يمتص #121) تصبح الأنواع بلا مستهلك في مسار التشغيل، ويبقى الاستشهاد بها في العقود (`Contracts/IVitalityAccount.cs`، `Contracts/IMatchPlayerRegistry.cs`) والاختبارات فقط.

## القرار (PROPOSED — بانتظار موافقة المالك)

حذف الأنواع الأربعة المرافقة من `Core` بعد دمج #145 والتحقق من صفر استخدام:

- `src/CostOfStaying.Core/Domain/VitalityAccount.cs`
- `src/CostOfStaying.Core/Domain/PlayerGameplayState.cs`
- `src/CostOfStaying.Core/Contracts/IVitalityAccount.cs`
- ما تبقى من إشاراتها في `Contracts/IMatchPlayerRegistry.cs` (توثيق فقط)

هذا حذف كود ميت مؤكد بفحص الاستخدام، ويقضي على آخر تناقض مادي مع بند (ب2) دون أي أثر على اللعب.

## البدائل المدروسة

| البديل | المزايا | المخاطر/العيوب | سبب القبول/الرفض |
|---|---|---|---|
| حذف الأنواع بعد دمج #145 (مقترح) | إنهاء التناقض مع ADR-101 نهائياً؛ كود أقل | كسر أي مستهلك خارجي افتراضي للـ API | مرشح للقبول — المستودع لا يُنشر كحزمة مستهلكة خارجياً |
| نقلها إلى أرشيف docs | حفظ تاريخي | كود ميت يبقى مرجعاً خاطئاً | مرفوض — Git يحفظ التاريخ |
| إبقاءها | صفر جهد | بقاء تناقض موثق مع بند (ب2) | بديل الوقوف الافتراضي |

## التبعات

- إيجابية: توافق كامل بين الكود وADR-101؛ إزالة التباس "من يملك Vitality".
- سلبية: تغيير API داخلي (حذف أنواع عامة) — يحتاج بحث `grep` شاملاً قبل التنفيذ.
- أمن/خصوصية: لا تأثير.
- صيانة/ترخيص/تشغيل: تقليل مساحة الالتباس للوافدين الجدد.

## التنفيذ والتحقق

- شروط مسبقة: دمج PR #145؛ `grep -r "VitalityAccount\|PlayerGameplayState\|IVitalityAccount" src tests` يعيد صفر استخدام فعلي (سماحاً للتوثيق التاريخي في docs).
- الاختبارات: `dotnet build` + `dotnet test` كاملة ناجحة؛ `tools/repo_boundary_tests` و`tools/github_workflow_tests` ناجحة.
- معيار القبول: صفر إشارة compile-time للأنواع المحذوفة، وجناح parity الأخضر.

## الترحيل والتراجع

PR واحد بحذف الملفات؛ التراجع = استرجاع الملفات من تاريخ Git (لا ترحيل حالة).

## المراجع

- [ADR-101 — بند (ب2)](ADR-101_DOMAIN_CORE_BOUNDARY.md)
- PR #121 (إزالة الاستخدام) و#145 (خط التكامل).
