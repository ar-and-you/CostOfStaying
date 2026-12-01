# تدقيق ما قبل بوابة التكافؤ Python ↔ C# — P1 (مشروط بقرار المالك)

**الحالة:** PRE-FLIGHT / NO-GO؛ توصية تقنية فقط، وقرار اختيار مسار التكافؤ أو إخراجه من النطاق ما زال للمالك. لا يوجد تفويض ضمني لبدء التنفيذ.  
**Baseline SHA:** `5949e915626c87cf10259782bdf063527206305e`  
**تاريخ الفحص:** 2026-11-30  
**النطاق:** `tools/balance_simulator/` مقابل `src/CostOfStaying.Domain/`.

## 1. النتيجة الحاسمة

المحاكي الحالي ليس Port مطابقاً لـDomain. ملف `simulate.py` يصف نفسه صراحة بأنه نموذج مبسط مستوحى من `Match.cs` وليس مرآة تنفيذية. كما يصرّح `test_parity.py` بأنه يختبر Python فقط ولا يشغّل C# ولا يثبت التكافؤ.

لذلك فإن إنشاء `golden_master_v1.json` من مخرجات Python ثم اعتمادها كمرجع متوقع سيجعل المحاكي غير المرجعي هو oracle، وقد يثبت خطأ Python بدلاً من كشفه. **مصدر الحقيقة للـGolden Vectors يجب أن يكون تنفيذ C# Domain نفسه**؛ ويُستخدم Python لاحقاً كطرف مقارنة فقط، وليس لتوليد expected snapshots.

## 2. فروق مثبتة من الكود

| المحور | Python simulator | C# Domain | الإجراء المطلوب |
|---|---|---|---|
| هدف التنفيذ | نموذج توازن مبسط، وليس implementation mirror | `Match` هو aggregate الفعلي | لا تدّعِ التكافؤ قبل بناء مسار parity صريح |
| مصدر Golden Vectors | لا يصلح كمرجع متوقع مستقل | Domain هو oracle المحدد في خطة التكافؤ | صدّر expected snapshots من C# harness فقط؛ لا تستخدم Python exporter لإنتاج expected data |
| الزمن | `MatchSim.tick(dt)` يزيد `now` داخلياً | `Match.Tick(dt)` يقرأ `IMatchClock.NowSeconds`؛ على harness تحريك `ManualClock` قبل Tick | اجعل الزمن virtual/event-driven في الاختبار |
| هوية اللاعبين | `P0`, `P1` نصوص | `Guid` | استخدم IDs ثابتة في fixture وخريطة صريحة إلى Guid |
| إعدادات المحاكاة | `tickHz` و`note` ضمن presets | لا يوجد `tickHz` في `MatchConfig`؛ Domain يتلقى delta من caller | استبعد الحقول simulator-only من عقد Domain |
| طلب النقل الفارغ | Python لا يرفض whitespace/empty صراحة | C# يرفض null/empty/whitespace بـ`RejectedInvalidRequestId` | وحّد سلوك Python مع Domain أو وثّق عدم التكافؤ |
| نتائج النقل | Python يستخدم `RejectedSelf` و`RejectedDuplicate` | C# يستخدم `RejectedSelfTarget` و`RejectedDuplicateRequest` | وحّد أسماء النتائج في عقد parity |
| الأحداث | Python يسجل event tuple واحداً للنقل الناجح ولا يسجل كل الرفضات | C# يصدر `DebuffTransferred` و`BetrayalIncreased`، ويسجل أحداث رفض | استبعد event-log من v1 أو صمّم mapping صريحاً؛ لا تقارن العدّ الخام |
| Debuff IDs | Python IDs حتمية نصية | Collapse في C# ينشئ Guid عشوائياً | تجاهل المعرف غير المستقر في snapshots أو حقن ID generator لاحقاً |
| العشوائية | Python يستخدم `random.Random(seed)` لاختيار النقل والتصويت | Domain لا يختار أحداثاً عشوائية | استخدم event sequences صريحة؛ لا تقارن Python PRNG بـ`System.Random` |
| الأرقام | Python float | C# double | كلاهما binary64 عادةً؛ لا تعتمد epsilon اعتباطياً قبل قياس السيناريوهات |

### فروق السلوك المؤكدة

- C# `Match.TryTransfer` يتحقق من `IsGameplayActive`، ثم المسافة، ثم صلاحية RequestId، ثم التكرار، ثم SelfTarget، ثم العضوية والحالة ووجود Debuff والمدى وCooldown وسعة الهدف.
- Python `MatchSim.try_transfer` لا يطابق حالياً كل عقد RequestId ونتائج الرفض.
- C# يجزّئ tick عند حدود انتهاء Debuff، وكذلك Python؛ هذه نقطة مرشحة لاختبار تكافؤ مشترك.
- كلا التنفيذين يرفع Betrayal بمقدار نقطة واحدة عند نجاح النقل؛ لا توجد في Domain خاصية `betrayal_cost_multiplier`.
- Domain يستخدم `PlayerState.Spirit` و`MatchState` و`MatchOutcome`؛ لا تستبدلها بحقل افتراضي مثل `is_collapsed`.

## 3. عقد Golden Master المقترح — مشروط باختيار المالك للمسار أ

يُسمح بإنشاء `tests/parity_fixtures/golden_master_v1.json` بعد اجتياز preflight، وبالحقول التالية:

- `schema_version`
- `generated_by`: اسم وإصدار C# Domain exporter، وليس Python.
- `precision_policy`: `IEEE-754 binary64`، ونوع المقارنة وepsilon تم قياسه وتوثيقه.
- `scenarios[]`: `scenario_id`, `description`, `config`, `players`, `events`, `expected_snapshots`.

### قواعد snapshots v1

1. قارن حالة المباراة واللاعبين: State، Outcome، Winner، Vitality، BaseDecay، Betrayal، Debuff count/bonus/remaining/transferable، collapse schedule، votes، ونتيجة الأمر.
2. يجب أن ينشئ C# Domain harness الـexpected snapshots مباشرةً من تنفيذ Domain باستخدام مدخلات وسيناريوهات ثابتة؛ لا يُسمح لـPython بإنشاء أو تحديث expected snapshots.
3. في كل تشغيل CI، شغّل تنفيذ C# Domain الحالي وPython على نفس event vectors. قارن أولاً مخرجات C# الحالية بالـchecked-in fixture لاكتشاف أي drift داخل Domain، ثم قارن مخرجات Python بمخرجات C# الحالية لاكتشاف cross-language drift. الـfixture expected data مصدره C# فقط، ولا يُحدّث تلقائياً عند الفشل.
4. لا تقارن GUID العشوائي للـDebuff أو event log الخام في v1.
5. ارفض NaN قبل التسلسل. مثّل اللانهاية الموجبة والسالبة بتمثيل tagged قابل للعكس: `{"$number":"Infinity"}` و`{"$number":"-Infinity"}`؛ احتفظ بـ`null` للقيم الغائبة فقط ولا تدمج اللانهاية مع الغياب.
6. رتّب اللاعبين وحقول القواميس قبل التسلسل.
7. لا تستخدم بذوراً عشوائية ما دامت السيناريوهات قائمة على event sequences صريحة؛ seed غير مستخدم ليس دليلاً على determinism.
8. لا تجعل exporter يعيد كتابة fixture في CI بصمت. تحديث Golden Master يجب أن ينتج diff يراجعه الإنسان.

## 4. السيناريوهات الأولية — إذا اختير المسار أ

تُبنى من السلوك الموجود والاختبارات الحالية فقط، دون إضافة قواعد لعب:

1. Vitality decay الأساسي.
2. انتهاء Debuff داخل tick طويل.
3. تطبيق Collapse وزيادة BaseDecay وإضافة Debuff.
4. نجاح نقل Debuff وحساب Betrayal.
5. رفض النقل خارج المدى دون تغيير حالة اللعب.
6. Duplicate RequestId ومنع التكرار.
7. رفض RequestId الفارغ/المسافات.
8. موت لاعب وإعادة جدولة collapse عند تغير عدد الأحياء.
9. فتح التصويت عند بقاء ثلاثة لاعبين، ثم التصويت بالإجماع أو انتهاء المهلة.

السيناريوهات 6 و7 لا تدخل fixture قبل توحيد Python مع عقد C# في RequestId وأسماء النتائج.

## 5. خطة التنفيذ المنضبطة — مشروطة بقرار المالك

| خطوة | العمل | بوابة القبول |
|---|---|---|
| OWNER GATE | اختيار موثق بين المسار أ (تكافؤ فعلي) والمسار ب (خارج النطاق) | لا يبدأ أي تنفيذ قبل اختيار المالك؛ NO-GO حتى ذلك الحين |
| P1.0 | تثبيت drift matrix واختيار Domain كمرجع لسلوك اللعب | اعتماد نطاق المقارنة وعدم ادعاء parity شامل |
| P1.1 | توحيد Python transfer validation/result names مع C# حيث يتطابق العقد | اختبارات Python الحالية والجديدة تمر |
| P1.2 | بناء C# Domain exporter باستخدام `System.Text.Json` لإنتاج expected Golden Master | إخراج deterministic، sorted، ورفض NaN/Infinity؛ لا يعتمد على Python |
| P1.3 | إضافة NUnit parity test يشغّل C# Domain الحالي وPython على نفس vectors؛ يقارن C# الحالي بالـfixture وPython بمخرجات C# الحالية | يكشف كل من C# drift وPython/C# drift ضمن epsilon المقاس |
| P1.4 | ربط fixture ومقارنة التنفيذين بخط CI الحالي | يفشل CI عند أي drift في C# أو Python دون تحديث تلقائي للfixture |
| P1.5 | تحديث README وCI matrix بعد نجاح exact-SHA workflows | توثيق ما يغطيه parity وما لا يغطيه |

## 6. توصيات تقنية — لا تصبح نافذة إلا إذا اختير المسار أ

- لا نضيف Verify أو FluentAssertions أو أي NuGet جديد؛ NUnit موجود بالفعل، و`System.Text.Json` جزء من .NET الحديث.
- لا نغير `CostOfStaying.Domain` من `netstandard2.1` ضمن P1.
- لا نغير معادلات اللعب أو قيم التوازن.
- لا نضيف Unity أو Networking أو Backend.
- Golden Master يثبت ثبات المخرجات المسجلة، وليس صحتها بذاته؛ يجب مقارنة C# الحالي بالfixture في CI ومقارنة Python بمخرجات C# الحالية. أبقِ assertions صريحة للثوابت الحرجة وراجع أي تحديث للfixture يدوياً.
- يجب أن يكون C# Domain هو مصدر الـexpected data. Python implementation طرف مقارنة، وليس oracle ولا أداة اعتماد للنتائج المتوقعة.

## 7. المراجع

- [Python floating-point arithmetic](https://docs.python.org/3/tutorial/floatingpoint.html)
- [Python json module](https://docs.python.org/3/library/json.html)
- [System.Text.Json overview](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/overview)
- [System.Text.Json deserialization behavior](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/deserialization)
- [Golden Master testing guidelines](https://github.com/jlevy/tbd/blob/main/packages/tbd/docs/guidelines/golden-testing-guidelines.md)
- [Differential testing pattern](https://github.com/mjmirza/patterns/blob/main/patterns/14-testing/differential-testing.md)

**التوصية غير المعتمدة:** إذا اختار المالك المسار أ، فليكن C# Domain مصدر expected vectors، وتُنفذ خطوات P1.1–P1.5 بعد القرار. إذا اختار المسار ب، فلا تُنشأ fixtures أو exporter أو parity CI، بل يُوثق الخروج من النطاق وتُزال ادعاءات التكافؤ المضللة. لا يبدأ التنفيذ في أي من المسارين قبل تسجيل اختيار المالك.
