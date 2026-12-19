# ADR-113 — مصير `PlayerLifecycleState` و`PlayerGameplayState` في Core (حسم M3 من ADR-112)

> تنبيه حوكمي: هذا سجل قرار. لا يغيّر أي كود؛ يوثق النتيجة التنفيذية للمسار المفتوح في M3 من [ADR-112](ADR-112_CORE_VITALITY_DEPRECATION_PLAN.md).

**الحالة:** ACCEPTED (بتفويض المالك، 2026-12-16) | **التاريخ:** 2026-12-16 | **المالك:** مالك المشروع (جهة الاعتماد) | **النطاق:** تسوية ملكية أنواع القيمة الحية في `src/CostOfStaying.Core/Domain/`

## السياق

بعد تنفيذ ADR-112 (M1: فصل الـ enum — PR #164؛ M2: حذف `VitalityAccount`/`IVitalityAccount` — PR #165)، بقي سؤال M3: هل يبقى `PlayerLifecycleState` و`PlayerGameplayState` في Core أم يُستبدل عقد `IMatchGameplayProjection`؟

أدلة التقييم ([VITALITY_COMPAT_ASSESSMENT](../architecture/VITALITY_COMPAT_ASSESSMENT_2026-12-16.md)):

1. النوعان **حيّان فعلاً**: `PlayerStateSnapshot.State` (حية) + `IMatchGameplayProjection.TryGet` (عقد حقن يُحقن من مطابقة Domain) + projections اختبارية في `Server.Runtime.Tests`.
2. قيميان immutable، بلا serialization، بلا حزم منشورة — إزالتهما لا تحقق غاية ADR-101 (ب2) المتمثلة في فصل **سلطة** حالة اللعب، بل تمس عقد عرض (read-only projection) فقط.
3. التباس الملكية الذي عالجته ADR-101 (ب2) كان عن **حسابات/سلفة Vitality القابلة للتحوير** — حُسم بM2. النوعان المتبقيان بيانات عرض مشتقة، لا حالة مصدر للحقيقة.

## القرار (ACCEPTED)

1. **يُبقى** `PlayerLifecycleState` (في ملفه المستقل `PlayerLifecycleState.cs`) و`PlayerGameplayState` كأنواع Core مشروعة — بيانات عرض قيمية مشتقة من حالة Domain، لا حالة مصدر للحقيقة.
2. عقد `IMatchGameplayProjection` يبقى كما هو (توقيع `TryGet(ActorId, out PlayerGameplayState)`).
3. يُحسم M3؛ تُغلق خطة ADR-112 بلا مراحل متبقية.

## البدائل المدروسة

| البديل | التقييم |
|---|---|
| إبقاء النوعين (مقرر) | صفر كسر؛ يعكس دور Core كطبقة عرض/ترجمة فوق Domain وفق ADR-101 |
| استبدال عقد projection بحقول مبثوقة | يكسر عقداً حياً واختبارات admission مقابل غاية غير قابلة للإثبات | 

## التبعات

- إيجابية: إغلاق كامل لملف Vitality legacy في Core بحد أدنى من الكسر.
- سلوك/توازن: صفر تغيير. أمن: لا أثر (بيانات عرض بلا مواد اعتماد).

## المراجع

- [ADR-112 — خطة الإهلاك المرحلية](ADR-112_CORE_VITALITY_DEPRECATION_PLAN.md) (M1 PR #164، M2 PR #165)
- [ADR-109 — تقييم التوافق](ADR-109_CORE_LEGACY_VITALITY_TYPES_REMOVAL.md)
- [تقييم التوافق](../architecture/VITALITY_COMPAT_ASSESSMENT_2026-12-16.md)
- [ADR-101](ADR-101_DOMAIN_CORE_BOUNDARY.md) (البند ب2 — ملكية حالة اللعب لـ Domain)
