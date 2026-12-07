# جرد حدود الذاكرة والاحتفاظ — Domain/Core

**الحالة: INVENTORY / NO RETENTION POLICY APPROVED**  
**النطاق:** مخازن الحالة والـcollections في `src/CostOfStaying.Domain` و`src/CostOfStaying.Core`.  
**الهدف:** تحديد ما هو bounded فعلياً، وما يعتمد على عمر المباراة أو دلالات replay، دون فرض eviction أو تغيير سلوك اللعبة.

## 1. ملخص تنفيذي

- توجد مخازن محددة السعة في Core، لكن سعتها تأتي من المضيف كقيم موجبة وقت الإنشاء؛ لا يوجد global active-match cap أو حد تشغيلي أعلى موحد لهذه القيم.
- توجد مخازن Domain وCore غير محددة السعة. أهمها Domain event log وtransfer request dedupe وecho dedupe وCore BetrayalLedger event history.
- بعد D-03 (2026-12-07) لم يعد المستهلك الخارجي قادراً على تعديل مجموعات Domain العامة مباشرة؛ `AddPlayer` و`HasDebuffCapacity` لم يعودا قابلين للتجاوز عبر `List`/`Dictionary` عام. السعة غير المحدودة لسجل الأحداث ومفاتيح النقل ما زالت فجوة D-04، لا فجوة تعديل مباشر.
- لا توجد سياسة persistence/snapshot/restore أو retention/TTL موحدة.
- **لا تنفذ تقليماً أو eviction أو cap اعتباطياً الآن.** بعض المخازن جزء من exact replay أو deduplication؛ حذف عناصرها يغير دلالات السلوك.

## 2. مخازن Core

| المخزن | scope / lifetime | الحد الحالي | دلالات الاحتفاظ والمخاطر |
|---|---|---|---|
| `BetrayalLedger._events` | instance واحد من CoreComposition للمباراة | غير محدود | يحتفظ بالأحداث حسب EventSequenceId لتمييز exact replay من إعادة استخدام sequence ببيانات مختلفة، ويفرض sequence high-water mark. حذف السجلات القديمة قد يغير replay semantics. |
| `BetrayalLedger._scores` | ledger instance | غير محدود بعدد ActorIds | لا يوجد roster membership check داخل ledger؛ أول تسجيل لممثل جديد ينشئ entry. الكتابة internal حالياً ولا يوجد Trusted Gameplay Handler إنتاجي. |
| `SessionRegistry._sessions` | registry instance | `capacity` موجب يمرره المضيف | bounded لكل instance، لكن لا يوجد upper bound موحد أو سياسة per-Actor multi-session في Core. |
| `ConnectionSessionRegistry` maps | registry instance | `capacity` موجب يمرره المضيف | map باتجاهين؛ bounded بالسعة المقدمة، ولا يمثل transport adapter أو persistence. |
| `MatchPlayerRegistry._accounts/_orderedIds` | Match-scoped | `capacity` موجب يمرره المضيف | bounded لكل مباراة، مع رفض الحساب ذي MatchId المختلف. |
| `CommandAdmissionQueue._pending` | Match-scoped queue | `capacity` موجب يمرره المضيف | bounded؛ full queue يرفض دون استهلاك sequence وفق الاختبار. |
| `CommandSequenceTracker._lastAccepted` | داخل queue | `maximumTrackedSessions` موجب يمرره المضيف | bounded بعدد الجلسات المتتبعة؛ لا persistence أو replay عبر restart. |
| `MatchRosterSnapshot` | snapshot | حجم نسخة roster المقدمة | لا يحتفظ بتاريخ أحداث؛ حجمها يتبع roster builder/capacity. |

**ملاحظة:** الحدود الموجبة تمنع النمو غير المحدود داخل instance بعد بلوغ القيمة الممررة، لكنها لا تضمن قيمة تشغيلية آمنة إذا أنشأ المضيف instance بسعة مفرطة. كما لا توجد global active-match cap تمنع إنشاء عدد غير محدود من compositions.

## 3. مخازن Domain

| المخزن | موضعه | الحد الحالي | دلالات الاحتفاظ والمخاطر |
|---|---|---|---|
| `Match.Events` | Match | غير محدود | سجل مرتب لكل Domain events، ويشمل أحداث اللعب والرفض والتصويت وEcho/Hint. `Emit` يضيف دائماً؛ لا archive أو pruning أو persistence. |
| `Match.ProcessedRequestIds` | Match | غير محدود | الخاصية العامة من النوع `IReadOnlyCollection<string>` وتعيد snapshot عبر `Array.AsReadOnly(_processedTransferRequestKeys.ToArray())`؛ التخزين الفعلي `HashSet<string>` خاص داخل Match ويُحدّثه TryTransfer فقط. لا TTL أو max length؛ تقليم المخزن الخاص يغير نافذة idempotency. كل قراءة تنشئ array/wrapper؛ لا يثبت ذلك وحده عيب أداء. |
| `Player.CollectedEchoIds` | Player | غير محدود | dedupe لمعرفات Echo التي جمعها اللاعب؛ لا حد أو سياسة انتهاء. |
| `Player.Debuffs` | Player | `MaxActiveDebuffs` في مساري collapse وtransfer | `HasDebuffCapacity` يفحص الحد عند إضافة debuff في `ApplyCollapse` وعند النقل إلى الهدف، لكن List عامة قابلة للتعديل مباشرة. قيمة config غير سالبة ولا يوجد hard upper bound. |
| `Match.Players` | Match | `PlayerCount` عبر `AddPlayer` فقط | Dictionary عامة قابلة للتعديل مباشرة؛ يمكن تجاوز فحص `PlayerCount` خارج API المقصودة. config يشترط قيمة موجبة فقط ولا يفرض سقفاً عالمياً. |
| `Match.Votes` | Match / vote lifecycle | roster snapshot عند `OpenVote` عبر المسار المقصود | يتم ملؤها من اللاعبين Alive وتُمسح عند فشل التصويت؛ لكنها Dictionary عامة قابلة للتعديل مباشرة. |
| `DomainEvent.Detail` | كل event | لا يوجد حد طول | يمكن أن يحمل requestId أو echoId أو hintText أو تفاصيل مشتقة من caller. لا يوجد max length داخل Domain. |

### مصادر نمو متكررة

- `TryTransfer` يضيف rejection event عند تكرار requestId؛ الطلب المكرر لا يكرر mutation، لكنه قد يضيف حدث رفض في كل استدعاء.
- `TryTransfer` يضيف requestId إلى `ProcessedRequestIds` بعد نجاح النقل فقط.
- `CollectEcho` يضيف echoId إلى `CollectedEchoIds` وإلى `Events`.
- `TrySendHint` يضيف `HintSent` event مع النص؛ لا يوجد حد طول للنص أو rate limit عام داخل Domain، عدا cooldown الخاص باللاعب.
- `CastVote` يضيف `VoteCast` event عند كل تصويت مقبول.
- `Tick` وعمليات collapse/end-state قد تضيف أحداثاً إضافية بحسب الزمن والمدخلات.

هذه الملاحظات تصف Domain library الحالية فقط. لا يوجد حالياً transport/host منشور يثبت أن هذه methods مكشوفة مباشرة لمستخدم غير موثوق؛ لذلك لا نصنفها كاستغلال شبكي قائم. إذا أضيف host لاحقاً، يجب أن يفرض raw payload size، string length، rate limits، monotonic timestamps، ومدة/عدد استدعاءات قبل وصول البيانات إلى Domain.

## 3.1 آثار قابلية تعديل المجموعات العامة (D-03)

تمت مراجعة التنفيذ الفعلي لـ Match.cs و Player.cs على فرع المراجعة. القابلية للتعديل ليست مجرد ملاحظة شكلية؛ يمكن لمستهلك داخل العملية تغيير invariants التي تفترضها methods العامة:

| المجموعة العامة | مسار الـinvariant المقصود | أثر التعديل المباشر خارج المسار |
|---|---|---|
| Match.Players | AddPlayer يتحقق من حالة المباراة، تكرار المفتاح، وPlayerCount ثم ينشئ Player بنفس الهوية | إضافة/حذف/استبدال عناصر تتجاوز سعة المباراة أو تسمح بمفتاح لا يطابق Player.Id. قد يمرر عنصر null إلى مسارات تتوقع Player صالحاً. |
| Match.Votes | OpenVote ينشئ electorate snapshot من اللاعبين Alive؛ وCastVote يتحقق من العضوية والقيمة | إضافة ناخب غير موجود في snapshot أو حذف ناخب أو تغيير صوته مباشرة قد يغير نتيجة الإجماع؛ لا يمكن اعتبار النتيجة محمية إذا امتلك المستهلك المرجع القابل للتعديل. |
| Match.Events | Emit يسجل أحداث انتقالات المجال بترتيبها | يمكن لمستهلك حذف/إعادة ترتيب الأحداث أو إضافة DomainEvent منشأ خارج مسارات الانتقال؛ لذلك القائمة ليست audit log موثوقاً أمام مستهلك يملك المرجع. |
| Match.ProcessedRequestIds | مخزن HashSet خاص داخل Match؛ الخاصية العامة تعيد snapshot للقراءة فقط، ويضيف TryTransfer requestId بعد نجاح النقل | لا يمكن للمستهلك تعديل المخزن عبر الخاصية العامة. يجب اختبار أن snapshot لا يكشف backing set وأن snapshot مأخوذ سابقاً لا يتغير عند تحديث المخزن لاحقاً؛ تبقى مخاطر الاحتفاظ/التقليم ضمن D-04. |
| Player.Debuffs | ApplyCollapse وTryTransfer يستعملان HasDebuffCapacity قبل الإضافة | يمكن تجاوز الحد أو إدخال عنصر null؛ هذا قد يفسد TotalDecayPerSecond أو اختيار debuff القابل للنقل. |
| Player.CollectedEchoIds | CollectEcho يمنع منح Echo سبق جمعه | إضافة ID خارج المسار تمنع المكافأة، وإزالة ID سابق تسمح بتكرار الجمع والمكافأة. |

هذه آثار على حدود ملكية الحالة داخل العملية، وليست إثباتاً أن مهاجماً شبكياً يستطيع تعديل المجموعات؛ لا يوجد host/transport منشور يثبت هذا المسار. كما أن جعل الخصائص read-only وحده لا يكفي إذا أعاد API المرجع الداخلي أو إذا بقيت عناصر قابلة للتعديل.

### اتجاه الإصلاح المقترح — دون تنفيذ API-breaking الآن

1. جعل الـaggregate هو المالك الوحيد للمجموعات؛ لا تُرجع Dictionary أو List أو HashSet الداخلية.
2. عرض read-only snapshots/views لا تشارك المرجع القابل للتعديل، مع تحديد ما إذا كانت snapshot copies مطلوبة أم wrappers كافية.
3. إبقاء جميع عمليات mutation عبر methods تتحقق من invariants، وتضيف أحداثاً وسجلات dedupe بصورة ذرية.
4. إضافة اختبارات تثبت أن المستهلك لا يستطيع cast أو الوصول إلى backing collection، وأن تغيير snapshot لا يغير aggregate.
5. توثيق دورة إهمال للخصائص العامة الحالية قبل حذفها أو تغيير أنواعها؛ لا يتم تغيير API العام دون قرار D-03 وخطة توافق.

**قرار التنفيذ (تاريخي، 2026-11):** لا تغيير source API في تلك المرحلة. السبب آنذاك: الخصائص العامة مستخدمة كعقود Domain. D-03 بقي OPEN_OWNER_DECISION حتى قرار لاحق.

**ملحق 2026-12-07:** اعتُمد D-03 ونُفذ في المصدر. المجموعات الخمس لم تعد قابلة للتعديل من خارج المجمّع. هذه الفقرة لا تغلق D-04 ولا تضيف سقوف احتفاظ.

## 4. قرارات لازمة قبل تصميم retention

القيم التالية ما زالت `UNKNOWN / OPEN_OWNER_DECISION`:

1. الحد الأدنى والأقصى للاعبين في المباراة، والحد العالمي للمباريات النشطة.
2. مدة المباراة القصوى التشغيلية، وما يحدث للموارد بعد Completed.
3. سياسة disconnect/reconnect ونافذة استئناف المباراة.
4. هل تستمر المباراة بعد restart؟ وإذا نعم، ما RPO/RTO وsnapshot consistency المطلوبة؟
5. معدل/عدد أحداث Betrayal وDomain Events المتوقع في مباراة.
6. هل يحتاج المنتج إلى event history كاملة بعد نهاية المباراة، أم نتيجة نهائية/ملخص فقط؟
7. مدة الاحتفاظ بنتائج المباريات والأحداث والـsecurity telemetry، ومن يحق له الوصول والحذف.
8. هل يجب أن تمنع dedupe stores إعادة الطلب بعد انتهاء المباراة أو بعد restart، وما نافذة idempotency المطلوبة؟

## 5. مراحل معالجة آمنة

### المرحلة A — قبل أي retention policy
- إبقاء المخازن كما هي دون pruning.
- تحديد limits للـhost ingress مستقبلاً: payload bytes، string lengths، request rate، command rate، والـconcurrency.
- قياس counts/estimated bytes لكل store مع مراقبة high-water marks؛ لا تُسجل محتوى hints أو معرفات حساسة في telemetry بلا سياسة خصوصية.
- إضافة اختبارات حدود بعد اعتماد قيم المنتج؛ لا تستنتج الحدود من defaults الاختبارية.

### المرحلة B — بعد قرارات المالك
- تحديد lifetime لكل store: command/session/match/account/operational.
- تحديد ما إذا كانت exact replay semantics مطلوبة عبر المباراة فقط أو عبر reconnect/restart.
- اختيار بين in-memory bounded window، durable event log، snapshots، أو summary-only وفق احتياجات الاستئناف والتدقيق.
- وضع migration/versioning وخطة failure recovery قبل حذف أي تاريخ قديم.

### المرحلة C — التنفيذ والتحقق
- تنفيذ retention policy لكل store على حدة، لا عبر generic cleanup timer.
- اختبار duplicate قديم، sequence reuse، restart/resume، match completion، memory high-water، وmulti-match isolation.
- تحديث threat model وprivacy/data lifecycle والـADR والسجلات التشغيلية بأدلة مرتبطة بـSHA.

## 6. القرارات المؤقتة

- لا cap/eviction/snapshot في هذه المرحلة.
- لا تحويل `Events` إلى ring buffer قبل حسم الحاجة إلى history كاملة.
- لا حذف `ProcessedRequestIds` أو `BetrayalLedger._events` قبل تعريف replay window.
- لا اعتبار config defaults مثل `PlayerCount = 4` أو `MatchTimeLimitSeconds = 20 minutes` حدود تشغيلية معتمدة؛ الوثائق والكود تصفها كـMVP/proposed/test values.
- D-03 وD-04 وSEC-05 تبقى مفتوحة حتى قرار المنتج وخطة توافق API.

## 7. مصادر التنفيذ

- `src/CostOfStaying.Domain/Match.cs`
- `src/CostOfStaying.Domain/Player.cs`
- `src/CostOfStaying.Domain/MatchConfig.cs`
- `src/CostOfStaying.Domain/DomainEvent.cs`
- `src/CostOfStaying.Core/Domain/BetrayalLedger.cs`
- `src/CostOfStaying.Core/Domain/SessionRegistry.cs`
- `src/CostOfStaying.Core/Domain/ConnectionSessionRegistry.cs`
- `src/CostOfStaying.Core/Domain/MatchPlayerRegistry.cs`
- `src/CostOfStaying.Core/Domain/CommandAdmissionQueue.cs`
- `src/CostOfStaying.Core/Domain/CommandSequenceTracker.cs`
- `docs/governance/OPEN_DECISION_REGISTER.md`

**الخلاصة:** Core registries والـqueue bounded لكل instance وفق capacities يحددها host. أما event/dedupe stores في Domain وBetrayalLedger فغير bounded، وبعض Domain collections قابلة للتعديل المباشر. العلاج الصحيح يعتمد على دورة حياة المباراة ودلالات replay والخصوصية، وليس على حذف عشوائي أو cap غير معتمد.
