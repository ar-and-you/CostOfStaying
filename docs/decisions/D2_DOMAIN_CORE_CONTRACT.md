# D2 — عقد التوافق بين Domain وCore

> **الحالة: PROPOSED — PENDING OWNER DECISION**  
> **التاريخ:** 2026-11-28  
> **النطاق:** توثيق الفروق الحالية ومتطلبات عقد توافق مستقبلي؛ لا يعرّف تحويلات أو adapter أو ترحيلاً.  
> **المرجع الحاكم:** `docs/architecture/DOMAIN_CORE.md` و`docs/governance/OPEN_DECISION_REGISTER.md` (D2 وD-07).

## 1. الغرض والحدود

يوثق هذا المقترح الفروق بين مكتبة Domain ومكتبة Core، ويحدد المسائل التي يجب حسمها قبل الربط أو الترحيل. المشروعان منفصلان حالياً؛ لا توجد هجرة كاملة أو ProjectReference أو composition يربط Domain gameplay aggregate بـCore.

هذا المستند ليس عقد API نهائياً ولا يجيز cast أو تحويل هوية أو وقت أو حالة أو حدث.

## 2. الفروق المثبتة

| البعد | Domain الحالي | Core الحالي | المسألة المفتوحة |
|---|---|---|---|
| هوية المباراة | `Match.Id: Guid` | `MatchId: ulong` typed؛ الصفر invalid | mapping ثابت ومستمر؛ لا cast أو مساواة رقمية |
| هوية اللاعب | `Player.Id: Guid` | `ActorId: ulong` typed؛ الصفر invalid | ربط canonical بين Actor وPlayer |
| هوية الضحية | `Guid` ضمن عمليات Domain | `VictimId: ulong` typed | هل VictimId هو Actor identity أم نطاق آخر؛ يلزم قرار |
| الحيوية | `double` وdecay per-second/debuffs | `uint` في VitalityAccount | الوحدة والدقة والتقريب والحد الأقصى والتكافؤ |
| دورة الحياة | Connecting/Alive/Dead/Spirit/Disconnected/Spectating | Alive/Spirit/Eliminated في Core account | لا تطابق كامل؛ دلالات Dead وEliminated وresurrection مفتوحة |
| الوقت | `IMatchClock.NowSeconds: double` و`Tick(deltaSeconds)` | `ServerTick: ulong` | مصدر monotonic، تردد tick، epoch والتحويل |
| التسلسل | RequestId نصي لنقل Debuff؛ نطاقه Match | CommandSequenceId لكل Session وEventSequenceId في Core | نطاق التفرد والاحتفاظ وإعادة التشغيل |
| الأحداث | `DomainEvent` بقيمة `AtSeconds` وقائمة داخل Match | أنواع EventSequenceId وServerTick في عقود Core | الربط والترتيب والتخزين/replay |
| ملكية الحالة | Match/Player داخل Domain | خدمات وregistries مستقلة في Core | حدود الملكية والتزامن والتركيب |

الجدول وصف للحالة الحية كما وثقها `DOMAIN_CORE.md`، وليس اقتراحاً باعتماد أحد التمثيلين.

## 3. مسائل العقد المفتوحة

### 3.1 الهوية

- هل تبقى Guid هوية Domain الداخلية، أم يصبح ActorId/MatchId هو canonical identity؟
- كيف يُنشأ mapping موثوق ومستمر بين Guid وulong؟
- كيف يتعامل المضيف مع الاستعادة، reconnect، تعدد الجلسات، وتعارض/إعادة استخدام المعرفات؟
- ما العلاقة الدقيقة بين VictimId وActorId؟

كل الإجابات **OPEN / TBD**. لا يُسمح بالتحويل العددي أو النصي كبديل عن mapping معتمد.

### 3.2 الوقت

- تحديد monotonic clock source المملوك للمضيف.
- تحديد tick frequency ووحدة ServerTick وحدود overflow وإعادة التشغيل.
- تحديد طريقة تمثيل الأحداث الواقعة بين ticks ودقة التحويل من seconds.
- تحديد ما إذا كان Domain سيبقى seconds-based أو سيستهلك abstraction آخر.

كلها **OPEN / TBD**؛ لا يُفترض أن ثانية واحدة تساوي tick واحداً.

### 3.3 الحالة والحيوية

- تحديد mapping صريح بين حالات اللاعب في النموذجين، بما فيها Dead وEliminated وSpirit وDisconnected.
- تحديد وحدة Vitality ودقة القيم وسياسة rounding وحدودها.
- تحديد من يملك transitions وقرار resurrection/terminal state.
- Core VitalityAccount ليس بديلاً مكافئاً عن Domain Player أو Match aggregate.

### 3.4 الأحداث والتسلسل

- تحديد event identity وordering key وعلاقة EventSequenceId بـDomainEvent.
- تحديد نطاق RequestId وCommandSequenceId، وهل توجد علاقة أو استقلال بينهما.
- تحديد idempotency عبر reconnect/restart ومدة الاحتفاظ المطلوبة.
- تحديد persistence/replay contract قبل أي تقليم أو استعادة.

## 4. بوابة الترحيل المقترحة

قبل أي تكامل، يلزم:
1. قرار معماري مقبول يحدد canonical identity والملكية.
2. عقد time/tick موثق مع اختبارات monotonicity والدقة.
3. جدول lifecycle/vitality mapping مع حالات الرفض والانتقالات الحدية.
4. عقد events/sequence/replay وقرار persistence/retention.
5. adapter وخطة ترحيل قابلة للتراجع واختبارات contract بين المكتبتين.
6. تحديث التتبع والفهارس وأدلة CI على SHA الترحيل.

لا تنفذ هذه الوثيقة أي بند من القائمة.

**القرار: PROPOSED — جميع التحويلات والعقود النهائية بانتظار قرار المالك.**
