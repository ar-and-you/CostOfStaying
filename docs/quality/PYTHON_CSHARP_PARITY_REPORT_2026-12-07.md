# تقرير تشغيل مقارنة C# Domain ↔ Python — 2026-12-07

**الحالة: ONE_FIXTURE_MATCHED / GENERAL_PARITY_NOT_PROVEN.**

## ما تم التحقق منه محلياً

- ملفات `MatchConfig.cs` و`simulate.py` و`presets.json` التي بُني عليها exporter تطابق ملفات `main` وقت إعداد التقرير.
- اختبارات محاكي Python: 14/14 ناجحة.
- اختبارات comparator: 8/8 ناجحة، وتشمل duplicate IDs وحقولاً ناقصة وقيم NaN/Infinity وBoolean/negative numeric واختلاف config.
- `py_compile` نجح لملفات exporter/comparator/tests.
- exporter أنتج snapshot للـdefault preset عند 250 خطوة و0.1 ثانية؛ النتيجة المرصودة: `outcome=None`، و`P0 betrayal=1 vitality=97.37`، و`P1 betrayal=0 vitality=97.13`، و`P2/P3 vitality=97.25`.

## ما لم يتم التحقق منه

- لم يتوفر .NET SDK في بيئة الفحص المحلية؛ لذلك لم يُبنَ أو يُشغّل C# ParityRunner محلياً.
- في GitHub Actions على commit `367f6210dc651bc6c56cd2e6096cf23bedcd6c54` (run `47853892830`)، نجحت خطوات Domain NUnit وServer Runtime NUnit وPython simulator regressions و8 اختبارات comparator، ثم نجح تشغيل C# runner وPython exporter ومقارنة المخرجات على SHA واحد.
- هذه نتيجة fixture واحدة فقط عند 250 خطوة و0.1 ثانية ومحاولة نقل عند 21 ثانية؛ لا تثبت التكافؤ العام أو صحة التوازن.
- لم تُغطَّ جميع أحجام Tick أو event ordering أو كل انتقالات Domain.
- لا توجد جلسات لعب بشرية أو Unity Editor/Android build ضمن هذا التقرير.

## بوابة CI

أضيف تشغيل runner وexporter والمقارن إلى Domain/Python CI. نجحت خطوات المقارنة على SHA المذكور أعلاه، لكن بقية خطوات workflow (balance sweeps وsimulated-playtest evidence) كانت لا تزال قيد التنفيذ عند تسجيل هذا التقرير. يجب إعادة الاختبار بعد أي تغيير في runner/exporter/Domain.
