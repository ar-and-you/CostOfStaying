# ADR-112 — خطة إهلاك وإزالة أنواع Vitality القديمة في Core (مرحلية)

> تنبيه حوكمي: هذا سجل مقترح. لا يجيز أي حذف أو تعديل كود بموجبه؛ التنفيذ يتطلب اعتماد المالك ودمج كل مرحلة قبل التي تليها.

**الحالة:** ACCEPTED (بتفويض المالك، 2026-12-16) | **التاريخ:** 2026-12-16 | **المالك:** مالك المشروع (جهة الاعتماد) | **النطاق:** إزالة مرحلية لأنواع `VitalityAccount`/`IVitalityAccount` وتسوية مصير `PlayerLifecycleState`/`PlayerGameplayState` في `src/CostOfStaying.Core/`

## السياق

[ADR-109](ADR-109_CORE_LEGACY_VITALITY_TYPES_REMOVAL.md) (ACCEPTED) اشترطت تقييم توافق مستقلاً قبل أي إهلاك. التقييم المنجز في [VITALITY_COMPAT_ASSESSMENT_2026-12-16](../architecture/VITALITY_COMPAT_ASSESSMENT_2026-12-16.md) أثبت:

1. الأنواع **ليست كوداً ميتاً**: `PlayerLifecycleState` و`PlayerGameplayState` حيّان في مسار اللقطات (`MatchRosterSnapshot`, `IMatchGameplayProjection`).
2. `VitalityAccount`/`IVitalityAccount` **بلا مستهلكين إنتاجيين** في `src` (مراجع اختبارية فقط + doc-comment)؛ factory التركيب حُذف سابقاً مع اختبار حراسة.
3. لا حزم منشورة ولا serialization → حذف أي نوع = compile break داخلي فقط، قابل للعزل في PR مستقل.

## القرار (ACCEPTED)

اعتماد مسار مرحلي من ثلاث مراحل، كل مرحلة PR مستقل ببوابات تحقق كاملة (build + 486+ اختبار + parity 7/7 + docs_audit):

| المرحلة | المحتوى | المخاطر | قابل للتراجع |
|---|---|---|---|
| **M1** | فصل `enum PlayerLifecycleState` من `VitalityAccount.cs` إلى ملف مستقل — حركة إعلان فقط، صفر سلوك | شبه معدوم | PR مستقل |
| **M2** | حذف `VitalityAccount.cs` (الفئة فقط بعد نقل الـ enum في M1) + `IVitalityAccount.cs` + `VitalityAccountTests.cs` + تحديث doc-comment في `MatchCommandAuthorizationService.cs` | منخفض — بلا مستهلكين إنتاجيين | PR مستقل |
| **M3** | قرار تصميمي منفصل لمصير `PlayerLifecycleState`/`PlayerGameplayState` (إبقاء كأنواع Core مشروعة أم استبدال عقد `IMatchGameplayProjection`) — لا تنفيذ دون ADR إضافي | قرار، لا تنفيذ في هذا السجل | غير منطبق |

## البدائل المدروسة

| البديل | التقييم |
|---|---|
| حذف دفعة واحدة لكل الأنواع | **مرفوض** — يكسر مسار اللقطات الحي وعقد projection دون بديل معتمد |
| إبقاء الوضع بلا خطة | **مرفوض** — يترك التباس ملكية ADR-101 (ب2) مفتوحاً |
| المسار المرحلي (مقترح) | يعزل كل كسر ترجمة في PR واحد قابل للتراجع مع بوابات §4 كاملة |

## التبعات

- إيجابية: يحسم تباس ملكية Vitality بين Domain/Core (ADR-101 ب2) ويقلل سطح API القديم في Core.
- سلبية: ثلاث PRات متسلسلة تتطلب انضباط بوابات؛ المدة أطول من الحذف الشامل.
- أمن/خصوصية: لا أثر. سلوك/توازن: **صفر تغيير** — لا قيم ولا سلوك Domain/MatchSim يُلمس.
- تشغيل: لا تغيير تشغيلي في أي مرحلة.

## التنفيذ والتحقق

- لا يبدأ أي تنفيذ قبل اعتماد هذا السجل. M1 تسبق M2 إلزاماً؛ M3 سجل قرار لاحق.
- بوابات كل مرحلة: `dotnet build` + `dotnet test` (486+) + `python3 tests/parity/run_scenarios.py` (7/7) + `bash tools/docs_audit.sh` + CI أخضر على SHA الدمج.
- تحديث [فهرس ADRs](README.md) و[VITALITY_COMPAT_ASSESSMENT](../architecture/VITALITY_COMPAT_ASSESSMENT_2026-12-16.md) في دفعة دمج كل مرحلة.

## الترحيل والتراجع

كل مرحلة PR مستقل؛ التراجع = إرجاع دمج المرحلة (لا حالة ولا بيانات). بعد M2 لا يعود `VitalityAccount` قابلاً للاستخدام من أي كود — التراجع عن M2 يعيده كاملاً لأن الحذف نظيف.

## المراجع

- [ADR-109 — تقييم توافق واجهات Vitality](ADR-109_CORE_LEGACY_VITALITY_TYPES_REMOVAL.md)
- [ADR-101 — حد Domain/Core](ADR-101_DOMAIN_CORE_BOUNDARY.md) (البند ب2)
- [تقييم التوافق المنجز](../architecture/VITALITY_COMPAT_ASSESSMENT_2026-12-16.md) — جرد 52 مرجعاً في 15 ملفاً
- [DOMAIN_CORE.md §4](../architecture/DOMAIN_CORE.md) — شروط تغيير واجهات Core العامة
