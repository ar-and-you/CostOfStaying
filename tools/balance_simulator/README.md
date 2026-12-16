# Balance Simulator — v0.2 (EXPLORATORY)
**الحالة: أداة استكشافية؛ نتائجها ليست قياساً أو توازناً معتمداً**

محاكي مبسط مكتوب بـ Python لاستكشاف أثر معدلات التآكل وفترات Collapse وعمليات Transfer. يستلهم بعض قواعد `src/CostOfStaying.Domain` لكنه ليس نسخة مكافئة تنفيذياً ولا بديلاً عن مكتبة C#.

> ⚠️ كل ما ينتجه هذا المحاكي هو **فرضية اختبار** وليس أداءً معتمداً.
> لا يُستخدم كلمة VERIFIED إلا بعد جلسات لعب موثقة على بِلد فعلي.

## التشغيل
```bash
python3 tools/balance_simulator/simulate.py --preset default --seed 42
python3 tools/balance_simulator/test_parity.py
python3 tools/balance_simulator/test_sweep.py
python3 tools/balance_simulator/test_bot_voting.py
python3 tools/balance_simulator/sweep.py --preset default --runs 10 --output /tmp/costofstaying-sim/balance-sweep.csv
python3 tools/balance_simulator/sweep.py --preset fast-decay --runs 10 --output /tmp/costofstaying-sim/fast-decay.csv
python3 tools/balance_simulator/sweep.py --preset slow-decay --runs 10 --output /tmp/costofstaying-sim/slow-decay.csv
python3 tools/balance_simulator/sweep.py --runs 1 --output /tmp/costofstaying-sim/sweep.csv
python3 tools/playtest/run_sessions.py --sessions 10 --output /tmp/costofstaying-sim
```

## الملفات
- `simulate.py` — محاكاة مباراة واحدة (4 لاعبين، قرارات عشوائية قابلة للتكرار).
- `sweep.py` — مسح بارامتري لمعدلات التآكل وفترات Collapse وCooldown، مع ملخصات وصفية لمدة المباراة وVitality النهائية وBetrayal وعمليات النقل والانهيار وأعداد Alive/Spirit، وتوزيع النتائج وفواصل Wilson 95% لكل نتيجة ممكنة، بما فيها النتائج ذات الصفر في العينة (بحد Wilson علوي غير صفري). تنتج CI ثلاثة ملفات CSV استكشافية (default وfast-decay وslow-decay)، كل منها 10 بذور × 27 إعداداً؛ أي 810 مباراة اصطناعية؛ هذه إحصاءات استكشافية وليست دليلاً على التوازن أو جلسات بشرية.
- `test_sweep.py` — اختبارات لوظائف الإحصاءات الوصفية وفواصل Wilson.
- `test_bot_voting.py` — اختبارات انحدار تثبّت سياسة تصويت البوتات المنفذة (فتح واحد عند 3 أحياء، فرصة 30%/tick، ميل 70/30 Yes/No، إغلاق بالإجماع فقط، RNG مشترك)؛ راجع [افتراضات تصويت البوتات](../../docs/quality/BOT_VOTING_ASSUMPTIONS_2026-12-07.md) (PROPOSED). هذه الاختبارات تثبت سلوك المحاكي ولا تعتمد السياسة كقرار تصميمي.

تستخدم فواصل Wilson الصيغة الموصوفة في [NIST/SEMATECH e-Handbook](https://www.itl.nist.gov/div898/handbook/prc/section2/prc241.htm)، وتستخدم مقاييس المتوسط/الوسيط والانحراف المعياري من مكتبة [Python statistics](https://docs.python.org/3/library/statistics.html). فواصل 95% اسمية واستكشافية؛ تفترض تفسيراً ثنائياً مناسباً للعينة، ولا يحوّل تسلسل البذور الحتمي هذه التشغيلات تلقائياً إلى عينة بشرية مستقلة أو دليلاً إحصائياً على توازن اللعب.
- `presets.json` — إعدادات استكشافية؛ يتحقق `simulate.py` من الحقول المطلوبة والأنواع والقيم المحدودة والنطاقات قبل بدء المحاكاة، مع إبقاء `hintCooldownSeconds` اختيارياً افتراضياً بقيمة Domain الحالية (15 ثانية). هذا تحقق بنيوي/نطاقي متوافق مع قيود `MatchConfig` المعروفة، وليس اختبار تكافؤ cross-language.

## التحقق من إعدادات المحاكاة

عند تحميل `presets.json`، تُرفض الإعدادات التي ينقصها حقل مطلوب، أو تحتوي حقلاً غير معروف (لرصد أخطاء التهجئة)، أو قيمة غير رقمية/غير منتهية/خارج النطاق. تُقبل الحقول الاختيارية الموثقة فقط؛ `hintCooldownSeconds` له قيمة افتراضية 15 ثانية كما في `MatchConfig` عندما يغيب عن preset قديم. لا يغيّر التحقق أي قيمة توازن، ولا يجعل presets معتمدة.

## تفسير مقاييس sweep

- `total_betrayal` يساوي عدد عمليات النقل الناجحة في المحاكي الحالي، لأن كل نقل ناجح يضيف نقطة واحدة ولا تُضاف نقطة عند الرفض؛ يُستخدم اختلافهما كإشارة Regression.
- `final_vitality_mean/min/max` تحسب عبر جميع مقاعد المباراة عند نهايتها؛ اللاعبون الذين انتقلوا إلى Spirit تكون Vitality لديهم صفراً.
- `alive_count` و`spirit_count` يصفان توزيع الحالات عند نهاية التشغيل، لا جودة التجربة أو عدالة النتيجة.
- هذه المؤشرات تصف سياسة الوكلاء الاصطناعيين الحالية، بما فيها احتمال محاولة نقل عشوائي 8% لكل tick في `run_match`. لذلك لا تُفسر معدلات Betrayal بوصفها سلوكاً بشرياً أو كلفة تصميمية معتمدة.

## العلاقة مع C# وحدود الاختبارات
لا توجد حالياً مقارنة آلية مباشرة بين Python وC#؛ لذلك لا يجوز وصف الاختبارات بأنها parity أو اعتبار نجاحها دليلاً على تطابق التنفيذين. يحتفظ الملف `test_parity.py` باسمه التاريخي فقط، ويختبر سلوك المحاكي Python وحده. وتشمل اختبارات الانحدار الآن التحقق من توقف مساهمة Debuff عند انتهاء مدته داخل Tick طويل؛ هذا يختبر قاعدة داخل محاكي Python ولا يثبت تكافؤاً عاماً مع Domain C#.

عند تعديل منطق C# أو قواعد اللعبة، راجع المحاكي يدوياً وحدّث اختبارات الانحدار، ثم أنشئ اختبارات cross-language حقيقية قبل ادعاء التكافؤ. يحدّث المحاكي الآن مواعيد Collapse المتبقية داخل `tick()` مباشرة بعد تغيّر عدد الأحياء، قبل معالجة التصويت وشروط النهاية؛ ويغطي اختبار انحدار حفظ نسبة الوقت المتبقي عند انتقال المباراة من أربعة أحياء إلى ثلاثة. هذا يثبت سلوك المحاكي Python فقط ولا يثبت تكافؤاً عاماً مع Domain C#. القيم الحالية اقتراحات للاستكشاف، لا قرارات توازن معتمدة.

السجلات الناتجة محاكاة آلية لا جلسات لعب بشري، ولا تحقق أي شرط اعتماد أو مراجعة جودة.
