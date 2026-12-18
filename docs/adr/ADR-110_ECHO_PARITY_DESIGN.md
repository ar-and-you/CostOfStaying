# ADR-110 — تصميم تكافؤ Echo بين Domain وMatchSim

> تنبيه حوكمي: أرقام ADR المشار إليها في نسخ سابقة هي مواد أرشيفية ما لم توجد في `docs/adr/` بحالة مقبولة على `main`.

**الحالة:** PROPOSED | **التاريخ:** 2026-12-16 | **المالك:** مالك المشروع (جهة الاعتماد) | **النطاق:** دلالات نمذجة Echo في محاكي Python وغلاف parity — تصميم فقط، لا كود قبل الاعتماد

## السياق والمشكلة

فجوة تكافؤ مؤكدة: آلية **Echo** موجودة في C# Domain (`src/CostOfStaying.Domain/Intent.cs`، `Match.cs` — `CollectEcho` سطر 663، `DomainEvent.cs`، `Player.cs`)، بينما محاكي Python `tools/balance_simulator/simulate.py` **لا يحتوي أي نمذجة لها** (فحص grep: صفر نتائج لـ `echo`، مقابل وجود `hint` و`spirit`). النتيجة:

- أي سيناريو parity يشمل Echo مستحيل اليوم — المحاكي لا يستطيع إعادة إنتاج سلوك Domain.
- جناح parity السيناريائي (PR #150) يغطي 7 سيناريوهات لا بينها Echo.

هذه فجوة تغطية توثيقية، وليست خطأ لعباً: نمذجة المحاكي أقل اكتمالاً من Domain، والعكس غير صحيح. بنود [ADR-104](ADR-104_SIMULATOR_OUTPUT_NOT_BALANCE_EVIDENCE.md) تبقى حاكمة: مخرجات المحاكي ليست دليل توازن، والغرض هنا تكافؤ سلوكي للتوصيف فقط.

## القرار (PROPOSED — بانتظار موافقة المالك على الدلالات)

تمديد `simulate.py` بنمذجة Echo مطابقة لدلالات Domain، على مرحلتين:

1. **جرد دلالات Domain أولاً**: توثيق سلوك `CollectEcho` في `Match.cs` (شروط القبول، رفض التكرار، والأحداث المنبعثة وترتيبها) في مستند تحت `docs/` قبل كتابة أي سطر في المحاكي. يعاد التحقق من المصدر عند التنفيذ بدلاً من الاعتماد على أرقام أسطر ثابتة.
2. **نمذجة مطابقة في MatchSim** بنفس قواعد القبول/الرفض، ثم إضافة سيناريو parity مخصص `echo-collection.json` (seed صريح ثابت + actions تمسّك Echo) مع golden snapshot مولّد يدوياً بأمر التوليد الموثق في `tests/parity/README.md`.

قيد صارم: الأحداث المنبعثة من المحاكي يجب أن تطابق أحداث Domain حرفياً في النوع والترتيب والطابع الزمني (داخل نفس قاعدة تقريب 6 منازل المعتمدة في جناح parity) — وإلا يفشل السيناريو ويُوقف الدمج.

## البدائل المدروسة

| البديل | المزايا | المخاطر/العيوب | سبب القبول/الرفض |
|---|---|---|---|
| نمذجة Echo كاملة في MatchSim (مقترح) | إغلاق فجوة التكافؤ؛ سيناريو parity قابل للأتمتة | تعديل `simulate.py` (سلوك محاكي — يتطلب حذر أن الدلالات منسوخة لا مبتكرة) | مرشح للقبول بعد جرد الدلالات |
| إعلان Echo خارج نطاق المحاكي توثيقياً | صفر كود | فجوة تكافؤ دائمة في آلية لعب حية | بديل الوقوف الافتراضي |
| سيناريو C# فقط بلا نظير Python | أسرع | يخالف غرض جناح parity (مقارنة متبادلة) | مرفوض |

## التبعات

- إيجابية: تغطية parity لآلية لعب رابعة (بعد transfer/vote/collapse/spirit).
- سلبية: يتطلب لمس `simulate.py` (نطاق حساس) وجولة موافقة دلالات من المالك قبل التنفيذ.
- أمن/خصوصية: لا تأثير.
- صيانة/ترخيص/تشغيل: تعقيد المحاكي يزيد بآلية واحدة موثقة.

## التنفيذ والتحقق

- الملفات المتوقعة: `tools/balance_simulator/simulate.py`، سيناريو جديد تحت `tests/parity/contracts/scenarios/`، golden جديد، تحديث `tests/parity/README.md`.
- شروط مسبقة: معالجة ومراجعة PR #150 ودمجه قبل بناء السيناريو على جناح parity؛ مراجعة جرد Echo المقترح في PR #157 على `main`؛ اعتماد المالك لدلالات الجرد قبل أي نمذجة.
- التحقق: `python3 tests/parity/run_scenarios.py` أخضر شاملاً السيناريو الجديد؛ `ruff check tools/` ناجح.

## الترحيل والتراجع

التنفيذ عبر PR مستقل بعد اعتماد هذا السجل؛ التراجع = حذف السيناريو والgolden وإعادة `simulate.py` لحالتها (تغيير معزول عن بقية الآليات).

## المراجع

- [ADR-104 — مخرجات المحاكي ليست دليل توازن](ADR-104_SIMULATOR_OUTPUT_NOT_BALANCE_EVIDENCE.md)
- [ADR-101 — حد Domain/Core](ADR-101_DOMAIN_CORE_BOUNDARY.md)
- PR #150 (جناح parity السيناريائي) — سيناريوهاته السبعة الحالية.

## المصادر المراجعة (بحث ويب — 2026-12-16)

- Characterization/Golden Master Testing (Wikipedia): <https://en.wikipedia.org/wiki/Characterization_test> — توصيف السلوك الفعلي القائم لحمايته من التغيير غير المقصود. ينطبق على غرض جناح parity: حماية سلوك Domain الحي، لا ابتكار سلوك.
- Golden Master Testing pattern (StackPractices): <https://stackpractices.com/patterns/golden-master-testing-pattern/> — شرطان أساسيان قبل تثبيت golden: مخرجات حتمية (تطبيع العشوائية/الوقت/الشبكة) ومدخلات مثبتة. جناح #150 يستوفيهما بصريح (seed صريح ثابت + runner حتمي + ManualClock) — ما يبرر النمذجة اللاحقة لEcho داخل الإطار نفسه بدل آلية موازية.
- "Your Characterization Test Captured the Clock" (DEV): <https://dev.to/hackrs_6393/your-characterization-test-captured-the-clock-prove-stability-before-you-pin-a-golden-master-3a4k> — خطر تثبيت golden قبل إثبات استقرار السلوك. يظل ترتيب ADR-110 المقترح: مراجعة جرد Domain على `main` → نمذجة → تثبيت golden بعد جولات تشغيل متكررة متطابقة.
