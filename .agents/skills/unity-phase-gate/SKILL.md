---
name: unity-phase-gate
description: بوابة تكامل Unity لمشروع CostOfStaying (Phase 6): تحقق من وجود مشروع Unity فعلي قبل أي عمل، حماية Domain/Core من واجهات Unity، وخطة أدوات المرحلة (Unity Plugin الرسمي وplaycal). استخدمها عند أي طلب متعلق بـ Unity أو Android أو البناء للجوال.
---

# بوابة تكامل Unity (CostOfStaying)

## الفحص الأول — إلزامي
قبل أي عمل Unity: تحقق من وجود `ProjectSettings/` و`Assets/` وملف
`ProjectSettings/ProjectVersion.txt` في الفرع الحالي. غيابها = لا يوجد مشروع
Unity. في هذه الحالة:
1. اشرح أن Phase 6 (6.1-6.6 في ROADMAP.md) غير منفذة.
2. اعرض خيارين فقط: (أ) إنشاء المشروع بموافقة صريحة من المالك، (ب) عمل
   يقتصر على سكربتات `prototypes/` المحلية دون ادعاء تكامل.

## قواعد الحدود
- Domain وCore (`netstandard2.1`) يظلان خاليين من أي `using UnityEngine`.
- تكامل Unity يكون عبر managed plugin وفق ADR-101 و§4 من
  `docs/architecture/DOMAIN_CORE.md`، مع محول `IMatchClock` على جانب Unity.
- ملفات `.meta` تبقى مُسجلة في Git.

## أدوات المرحلة (بعد وجود مشروع فعلي)
- إضافة Unity الرسمية للوكيل (29 مهارة: unity-cli، ui، بناء Android/iOS).
- playcal لحلقة edit→settle→verify داخل المحرر ولقطات الأداء.
- CI للجوال (6.6) لا يُبنى قبل تحقق 6.5 في المحرر.

## المحظور
لا تدّعِ بناء Android أو iOS أو خادماً شبكياً عاملاً دون مخرجات بناء
قابلة للتكرار في CI على الفرع الحالي.
