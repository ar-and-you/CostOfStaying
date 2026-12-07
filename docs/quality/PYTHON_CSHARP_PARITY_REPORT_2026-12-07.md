# تقرير تشغيل مقارنة C# Domain ↔ Python — 2026-12-07

**الحالة: PENDING_CSHARP_EXECUTION. لا يوجد ادعاء بتكافؤ عابر للغات.**

## ما تم التحقق منه محلياً

- ملفات `MatchConfig.cs` و`simulate.py` و`presets.json` التي بُني عليها exporter تطابق ملفات `main` وقت إعداد التقرير.
- اختبارات محاكي Python: 14/14 ناجحة.
- اختبارات comparator: 8/8 ناجحة، وتشمل duplicate IDs وحقولاً ناقصة وقيم NaN/Infinity وBoolean/negative numeric واختلاف config.
- `py_compile` نجح لملفات exporter/comparator/tests.
- exporter أنتج snapshot للـdefault preset عند 250 خطوة و0.1 ثانية؛ النتيجة المرصودة: `outcome=None`، و`P0 betrayal=1 vitality=97.37`، و`P1 betrayal=0 vitality=97.13`، و`P2/P3 vitality=97.25`.

## ما لم يتم التحقق منه

- لم يتوفر .NET SDK في بيئة الفحص؛ لذلك لم يُبنَ أو يُشغّل C# ParityRunner.
- لم تُقارن مخرجات C# الحقيقية مع Python بعد.
- لم تُغطَّ جميع أحجام Tick أو event ordering أو كل انتقالات Domain.
- لا توجد جلسات لعب بشرية أو Unity Editor/Android build ضمن هذا التقرير.

## بوابة CI

أضيف تشغيل runner وexporter والمقارن إلى Domain/Python CI ليتم اختبارها على SHA نفسه في PR وmain. لا تصف parity بأنها ناجحة حتى يكتمل هذا التشغيل على الرأس الدقيق بنجاح وتُراجع أي فروق.
