# D2 — عقد التوافق بين Domain وCore

> **الحالة: APPROVED — Option A للهوية (Issue #66) + توصيات البنود الستة عبر [ADR-101](../adr/ADR-101_DOMAIN_CORE_BOUNDARY.md) (ACCEPTED 2026-12-07)**
> **تحديث 2026-12-07:** اعتُمد ADR-101 بالتوصيات (ب1–ب6)؛ حُسمت توصيات الهوية والوقت وVitality/lifecycle والأحداث كما في ملحق الحسم، ويبقى التنفيذ/الترحيل بوابة منفصلة وفق القسم 4.  
> **التاريخ:** 2026-11-28  
> **النطاق:** توثيق الفروق الحالية ومتطلبات عقد توافق مستقبلي؛ لا يعرّف تحويلات أو adapter أو ترحيلاً.  
> **المرجع الحاكم:** `docs/architecture/DOMAIN_CORE.md` و`docs/governance/OPEN_DECISION_REGISTER.md` (D2 وD-07).

## 1. الغرض والحدود

يوثق هذا القرار الفروق بين مكتبة Domain ومكتبة Core، ويحدد ما تمت الموافقة عليه وما يبقى مفتوحاً قبل الربط أو الترحيل. وافق المالك في Issue #66 على Option A: سجل ربط ثنائي الاتجاه مملوك لطبقة Host/Application بين هويات Core الرقمية وهويات Domain من نوع Guid. نُفذ السجل أولاً في PR #70، ثم أُعيد تأسيسه على `main` ودُمج عبر PR #76. يحقق ذلك mapping process-local واختباراتها. ومنذ PR #91 يوجد `TrustedMatchRuntime` أولي يملك Domain.Match ويستخدم mapping أثناء مسارات Actor داخل mailbox؛ لكن ذلك لا يحقق session→actor binding من مصدر مصادقة موثوق، أو multi-match lifecycle، أو Host production/transport، أو هجرة كاملة.

هذا المستند ليس عقد API نهائياً ولا يجيز cast أو تحويل هوية أو وقت أو حالة أو حدث.

## 2. الفروق المثبتة

| البعد | Domain الحالي | Core الحالي | المسألة المفتوحة |
|---|---|---|---|
| هوية المباراة | `Match.Id: Guid` | `MatchId: ulong` typed؛ الصفر invalid | Option A approved: Host-owned bidirectional mapping; persistence/recovery remains open |
| هوية اللاعب | `Player.Id: Guid` | `ActorId: ulong` typed؛ الصفر invalid | Option A approved: match-scoped one-to-one mapping; session/reconnect lifecycle remains open |
| هوية الضحية | `Guid` ضمن عمليات Domain | `VictimId: ulong` typed | هل VictimId هو Actor identity أم نطاق آخر؛ يلزم قرار |
| الحيوية | `double` وdecay per-second/debuffs | `uint` في VitalityAccount (ليس مصدر Gameplay) | Domain `double` مصدر وحيد؛ يبقى ترحيل عقد Core/IVitalityAccount وتفاصيل العرض مفتوحاً |
| دورة الحياة | Connecting/Alive/Dead/Spirit/Disconnected/Spectating | Alive/Spirit/Eliminated في Core account | Domain يقود الخريطة؛ دلالة resurrection/terminal state وفق D-R2 ما زالت مفتوحة |
| الوقت | `IMatchClock.NowSeconds: double` و`Tick(deltaSeconds)` | `ServerTick: ulong` | Host يملك الساعة ومحول ServerTick؛ قيمة tickInterval وepoch/overflow والتفاصيل التشغيلية مفتوحة |
| التسلسل | RequestId نصي لنقل Debuff؛ نطاقه Match | CommandSequenceId لكل Session وEventSequenceId في Core | RequestId مستقل عن CommandSequenceId؛ تبقى idempotency عبر restart والاحتفاظ مفتوحة |
| الأحداث | `DomainEvent` بقيمة `AtSeconds` وقائمة داخل Match | أنواع EventSequenceId وServerTick في عقود Core | ترتيب Domain canonical؛ ربط النقل وpersistence/replay مفتوحة ضمن D-04/F-003 |
| ملكية الحالة | Match/Player داخل Domain | خدمات وregistries مستقلة في Core | حدود الملكية والتزامن والتركيب |

الجدول يصف اختلافات التمثيل الحالية. اعتماد Option A يحسم **مكان وآلية الربط** فقط؛ ولا يوحّد أنواع الهوية أو يغيّر ملكية Domain/Core.

## 3. مسائل العقد المفتوحة

### 3.1 الهوية

**المعتمد — Option A (نطاق محدود):**

- تبقى Guid هوية Domain الداخلية، وتبقى `MatchId` و`ActorId` هويات Core typed كما هي.
- يملك Host/Application سجل ربط ثنائي الاتجاه؛ لا يعتمد Domain على Core ولا يعتمد Core على Domain.
- إنشاء الربط وإزالته مسؤولية lifecycle خادمي موثوق، ولا تقبل أي mapping من payload العميل.
- يجب فرض one-to-one uniqueness داخل نطاق المباراة، ورفض الربط المكرر أو المفقود أو غير الصالح، مع دعم unbind/rejoin للاعب وteardown للمباراة.
- التطبيق الحالي موجود في `src/CostOfStaying.Host/IdentityMappingRegistry.cs` بعد PR #76، ويستخدمه `TrustedMatchRuntime` المدمج عبر PR #91 لإعادة التحقق من Actor→Domain Player mapping داخل mailbox. يظل process-local؛ لا يثبت persistence أو الاستعادة بعد restart ولا يربط SessionId بمصدر credential موثوق.

**ما يزال مفتوحاً:**

- ربط Account/Session بالـActor، وسياسات تعدد الجلسات وreconnect والاستعادة.
- استمرار mapping عبر restart أو storage؛ التنفيذ الحالي في الذاكرة فقط.
- العلاقة الدقيقة بين `VictimId` و`ActorId`.

لا يُسمح بالتحويل العددي أو النصي أو اشتقاق Guid من رقم كبديل عن السجل المعتمد.

### 3.2 الوقت

**المعتمد عبر ADR-101 (ب4أ):** يملك Host الساعة monotonic ومحوّل `ServerTick = floor(elapsed / tickInterval)`، بينما يبقى Domain seconds-based على `IMatchClock` المحقونة. لا توجد ساعة ثانية مستقلة داخل Core/Domain.

**المتبقي مفتوحاً:** قيمة `tickInterval` النهائية، وسياسة overflow/epoch وإعادة التشغيل، ودقة تمثيل الأحداث بين ticks؛ تبقى القيم الزمنية PROPOSED FOR PLAYTEST عبر D-R5/D8. لا يُفترض أن ثانية واحدة تساوي tick واحداً.

### 3.3 الحالة والحيوية

**المعتمد عبر ADR-101 (ب2أ/ب3أ):** `Domain double` هو المصدر الوحيد لقيمة Vitality؛ لا يحتفظ Core بحالة Vitality موازية لأغراض Gameplay. يقود Domain خريطة Lifecycle؛ ويظل `Eliminated` وصفاً تقنياً في Core لا يقرر قواعد المنتج.

**المتبقي مفتوحاً:** دلالة resurrection/terminal state وفق D-R2، وسياسة العرض/الإسقاط التفصيلية، ومراجعة deprecation/compatibility لأنواع `IVitalityAccount`/`VitalityAccount` legacy التي بقيت بعد PR #121. أزال PR #121 (مدمج 2026-12-16) تخزين/واجهة الحساب من `IMatchPlayerRegistry`/`MatchPlayerRegistry` ومصنع `CoreComposition.CreateVitalityAccount`. Core VitalityAccount ليس بديلاً مكافئاً عن Domain Player أو Match aggregate.

### 3.4 الأحداث والتسلسل

**المعتمد عبر ADR-101 (ب5أ/ب6أ):** `RequestId` مفتاح idempotency في Domain ضمن Match، و`CommandSequenceId` ترتيب تقني لكل Session في Core، ولا توجد علاقة 1:1 مفروضة بينهما. الترتيب canonical للأحداث يبقى داخل Domain.

**المتبقي مفتوحاً:** event identity/ordering عبر حد النقل، idempotency عبر reconnect/restart، مدد الاحتفاظ، وpersistence/replay contract؛ تُحسم ضمن D-04/F-003 قبل أي تقليم أو استعادة.

## 4. بوابة الترحيل المقترحة

قبل أي تكامل، يلزم:

1. تم اعتماد استراتيجية ربط الهوية Option A وملكية Host للسجل (وتوصيات البنود الستة عبر ADR-101 في 2026-12-07)، وأصبح هناك Domain-owning TrustedMatchRuntime أولي على main. تبقى استكمال lifecycle/session binding/typed handlers/snapshot-revision/atomicity وpersistence بوابة تنفيذ منفصلة تخضع لبنود هذه القائمة.
2. عقد time/tick موثق مع اختبارات monotonicity والدقة.
3. جدول lifecycle/vitality mapping مع حالات الرفض والانتقالات الحدية.
4. عقد events/sequence/replay وقرار persistence/retention.
5. adapter وخطة ترحيل قابلة للتراجع واختبارات contract بين المكتبتين.
6. تحديث التتبع والفهارس وأدلة CI على SHA الترحيل.

لا تنفذ هذه الوثيقة أي بند من القائمة.

**القرار: APPROVED عبر ADR-101 (2026-12-07): Option A للهوية مع توصيات ملحق الحسم ب1–ب6. يبقى persistence/replay وcomposition الكامل بوابة تنفيذ منفصلة وفق §4 من DOMAIN_CORE.md، ولا يجيز الاعتماد أي ترحيل أو دمج أو تغيير كود.**
