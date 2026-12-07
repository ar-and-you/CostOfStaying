# تقرير تشغيل مقارنة C# Domain ↔ Python — 2026-12-07

**الحالة: ONE_FIXTURE_MATCHED / GENERAL_PARITY_NOT_PROVEN.**

## تنفيذ CI على الرأس الدقيق

- Commit: `f0c5763147c0c83783e32dbc264b99650b6440b8`.
- GitHub Actions run: `47861686607` — Domain and Python CI.
- نجحت الخطوات 1–28، بما فيها Domain NUnit، Server Runtime NUnit، Host identity registry، Python simulator regressions، 10 اختبارات comparator، تشغيل C# runner، Python exporter، ومقارنة snapshot الطرفين.
- اكتملت أيضاً balance sweep statistics وbot-voting tests وsweeps للـpresets الثلاثة وsimulated-playtest CLI وtransport contract وsmoke test ورفع الأدلة. كانت مرحلة post-job cleanup لا تزال قيد الإنهاء عند تسجيل هذا التحديث.
- بقية بوابات PR على الرأس نفسه: Python Quality وCore CI وServer Runtime CI وDocumentation Governance وBranch lifecycle وSecurity & Workflow Hardening وSecurity research نجحت.

## معنى نتيجة التكافؤ

- نجحت fixture واحدة عند `maxSteps=250` و`stepSeconds=0.1` مع محاولة نقل عند أول حد زمني يساوي أو يتجاوز 21 ثانية.
- أصبحت المخرجات تتضمن `executedSteps` و`elapsedSeconds`، ويقارنها comparator بدلاً من افتراض أن الحد الأقصى للخطوات قد نُفذ كاملاً.
- يقارن العقد إعدادات C# وPython، ونتيجة المباراة وحالة كل لاعب وBetrayal وVitality.
- هذه نتيجة تطابق تنفيذية محدودة على SHA واحد، وليست إثباتاً للتكافؤ العام أو صحة التوازن.

## القيود المتبقية

- لم يتوفر .NET SDK في بيئة الفحص المحلية؛ تشغيل C# الفعلي تم في GitHub Actions.
- لم تُغطَّ جميع أحجام Tick أو event ordering أو كل انتقالات Domain.
- لا توجد جلسات لعب بشرية أو Unity Editor/Android build ضمن هذا التقرير.
- لا يعتمد التقرير أية قيم توازن جديدة؛ `MatchConfig` وPython preset ما زالا مقترحين للاختبار.

## بوابة القبول التالية

قبل وصف parity بأنها عامة، أضف fixtures مشتركة بملفات scenario/action log، واختبر عدة أحجام Tick وحدود الأحداث والانتقالات الوسيطة وترتيب الأحداث، ثم شغّلها على SHA واحد. لا تُحدّث golden snapshots تلقائياً عند mismatch.
