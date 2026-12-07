# Domain وCore — الحالة الفعلية وحدود المسؤولية

**الحالة:** وصف للفرع الحي، وليس ADR أو قراراً بأن هذا الحد معماري نهائي.

## 1. ما يوجد في `main`

| المسار | المسؤولية | الاستهداف |
|---|---|---|
| `src/CostOfStaying.Domain/` | مجمّع المباراة واللاعب وقواعد Vitality/Collapse/Transfer/Vote/Spirit والنتائج | `netstandard2.1` |
| `src/CostOfStaying.Core/` | عقود وخدمات admission/authorization/validation، هوية وتسلسل الأوامر، سجل اللاعبين والجلسات وتنظيفها | `netstandard2.1` |
| `tests/CostOfStaying.Domain.Tests/` | اختبارات Domain | `.NET 10` |
| `tests/CostOfStaying.Core.Tests/` | اختبارات Core | `.NET 10` عبر `global.json` الجذري |

المشروعان منفصلان. Core لا يحتوي حالياً `Match` gameplay aggregate من Domain، ولا توجد هجرة كاملة. قرار D2 Option A لربط الهوية اعتمده المالك في Issue #66، ونُفذ سجل الربط المملوك لـHost في PR #70 ثم أُعيد تأسيسه على `main` ودُمج عبر PR #76. التنفيذ الحالي process-local ولا يعني وجود Domain host أو gameplay composition أو persistence. لا تنفذ النقل أو توحيد المشروعين اعتماداً على وثيقة أرشيفية.

## 2. ملاحظات تنفيذ موثقة

- Domain يستخدم `IMatchClock` وساعة قابلة للتحكم في الاختبارات.
- `Match` يحمل `Guid` للمباراة واللاعبين، وحالة `MatchState` و`PlayerState`.
- `PlayerState` enum يحتوي Connecting وAlive وDead وSpirit وDisconnected وSpectating.
- عندما تصل Vitality إلى صفر، `TransitionToSpirit` يغيّر الحالة مباشرة من Alive إلى Spirit. لا يوجد مسار active يضع PlayerState.Dead؛ لكن قيمة Dead ما زالت موجودة وتدخل في شرط `hasDeath` في نهاية المباراة.
- لا توجد قيمة `Eliminated` ضمن enum الحالي على `main`، رغم ظهورها في بعض سجلات الأرشيف ومقترحات القواعد.
- `Core` يملك بنية أوامر وجلسات مستقلة، ولا يساوي خادم شبكي أو تطبيقاً كاملاً.
- يختلف تمثيل Vitality بين النموذجين: يستخدم Domain النوع `double` في `Player.Vitality`، بينما يستخدم Core النوع `uint` في `IVitalityAccount` و`VitalityAccount`. لا يوجد عقد تحويل أو تكافؤ موثق بينهما؛ هذا وصف للاختلاف الحالي وليس قراراً بتوحيد النوع أو ترحيل النموذج.

### مصفوفة توافق API قبل أي ترحيل

| البعد | Domain | Core | فجوة الدمج |
|---|---|---|---|
| هوية المباراة | Match.Id: Guid | MatchId: ulong typed؛ الصفر invalid sentinel | Option A: Host-owned bidirectional registry approved and merged via PR #76; process-local implementation only |
| هوية اللاعب | Player.Id: Guid | ActorId: ulong typed؛ الصفر invalid sentinel | Match-scoped one-to-one mapping approved; session binding and restart persistence remain open |
| Vitality | double مع decay per-second وDebuff contributions | uint Current/Maximum مع Lose/Restore | يلزم تحديد precision/rounding/units/max؛ لا تكافؤ تلقائي |
| Lifecycle | Connecting/Alive/Dead/Spirit/Disconnected/Spectating | Alive/Spirit/Eliminated | لا تطابق كامل؛ Dead enum في Domain غير مستخدم كمسار active، وEliminated Core terminal |
| Resurrection/Elimination | لا يوجد Domain operation موحد | TryResurrect وTryEliminate في VitalityAccount | قرار منتج مطلوب قبل إدخال هذه الانتقالات في Domain |
| Time | IMatchClock.NowSeconds: double وTick(deltaSeconds) | ServerTick: ulong وStateRevision: ulong | يلزم تعريف tick frequency والتحويل والـmonotonic source |
| Replay/sequence | RequestId: string لنقل Debuff؛ مجموعة per-Match في الذاكرة | CommandSequenceId per-session وsequence tracker | مختلفان في scope والهوية والاحتفاظ؛ لا يستبدل أحدهما الآخر |
| Events | DomainEvent داخل Match event list | EventSequenceId typed في Core contracts | يلزم عقد ترتيب وربط/تخزين، لا يوجد adapter حالياً |
| مسؤولية المشروع | gameplay aggregate وقواعد المباراة | admission/authorization/session/registry primitives | يوجد مشروع Host يشير إلى Core وDomain ويحتوي سجل الهوية؛ لا توجد بعد gameplay composition تملك Domain Match وتربط مسار admission بالتنفيذ |

Core VitalityAccount ليس Match gameplay aggregate: منشؤه الداخلي يتطلب ActorId، ولا يحتوي Collapse أو Debuff أو Vote أو Spirit economy. كما أن Core لا يملك clock adapter. ربط MatchId/ActorId بهويات Domain موجود الآن في `CostOfStaying.Host.IdentityMappingRegistry`، لكنه process-local ولا يربط بعد جلسة مصادقاً عليها بمثيل Domain Match حي.

### متطلبات قرار الترحيل

1. تم اعتماد وتنفيذ Option A: إبقاء Guid وulong مستقلين وربطهما بسجل Host موثوق؛ السجل process-local، وpersistence/recovery للمابّينغ عبر restart ما زالت مفتوحة.
2. تحديد Vitality unit/precision/rounding/max والحدود المقبولة.
3. تحديد mapping lifecycle بما يشمل Dead/Eliminated/Spirit وقرار resurrection.
4. تعريف clock adapter من monotonic seconds إلى ServerTick، وتحديد من يملك الوقت.
5. تعريف العلاقة بين RequestId وCommandSequenceId، ونطاق idempotency بعد restart.
6. تحديد event ordering/persistence/replay، ثم بناء adapter واختبارات contract بين المشروعين.

لا يمكن اختيار هذه التحويلات من الأرشيف أو من اختلاف الأنواع وحده؛ يلزم قرار معماري مقبول قبل الدمج.
- لا تحتوي المكتبتان مراجع Unity أو FishNet في المشروعين الحاليين.

## قيد ملكية الحالة — أقرّه المالك في 2026-12-06

اعتمد المالك المبدأ التالي ضمن ADR-101 المقبول في 2026-12-07، إلى جانب توصيات البنود الستة المرتبطة بـD2 وD-07:

- `Domain.Match` هو المصدر الوحيد لحالة اللعب، بما فيها Vitality وLifecycle.
- `Core` مسؤول عن الجلسات والاتصالات والعضوية التقنية والتسلسل والقبول التقني. لا يجوز أن تكون `IVitalityAccount` نسخة بديلة من Domain أو مرجع Gameplay eligibility.
- `Host` يملك Match runtime composition وowner loop، ويربط الهوية التقنية بـDomain، ويطلب من Domain تقييم شروط اللعب وتنفيذ قواعدها.

**الأثر على التنفيذ الحالي:** اعتماد Core على `IVitalityAccount` في `MatchPlayerRegistry` وبعض مسارات admission/authorization فجوة تعاقدية يجب حلها قبل Gameplay Handlers. لا تُحل الفجوة بنسخ Vitality/Lifecycle من Domain إلى Core. يلزم عقد يميز technical membership/session admission عن Gameplay authorization، مع اختبارات تثبت أن قرارات اللعب تقرأ Domain canonical state. لا يغير هذا القيد أي API أو سلوك قائم تلقائياً.

**الحالة:** ADR-101 وقرارات D2/D-07 المرتبطة به معتمدة على `main` منذ 2026-12-07. لا يعني الاعتماد أن جميع عقود التحويل أو الترحيل أو الاستمرارية نُفذت؛ تظل الفجوات التنفيذية أدناه مفتوحة حتى تُعالج باختبارات وتغييرات متوافقة.

## 3. ما لا يوجد

يوجد Host assembly وسجل هوية، كما توجد نماذج أولية لـTrustedMatchRuntime وmailbox محدود لتسلسل بعض عمليات المباراة. لكنها لا تثبت بعد اكتمال typed gameplay handlers أو atomic mutation/rollback أو تكامل transport/reconnect أو persistence/recovery. لا يوجد مزود نقل إنتاجي أو Dedicated Server أو credential provider أو Android/iOS build. ولا يوجد Unity project كامل مثبت بإصدار Editor وحزم قابلة للبناء؛ النموذج المحلي المنفصل لا يثبت تكامل Unity إنتاجياً.

## 4. قرار التغيير

ابقِ الحد الحالي مستقراً مؤقتاً. قبل الترحيل يلزم:
1. سجل ADR مقبول يحدد مسؤولية كل مشروع والواجهات المستهدفة.
2. تحليل الاعتماديات والـAPI العامة والاختبارات والـserialization والـcompatibility.
3. خطة ترحيل قابلة للتراجع، مع عدم حذف واجهات متوافقة قبل دورة إهمال موثقة.
4. اختبارات انحدار تغطي قواعد Domain وخدمات Core معاً.
5. تشغيل CI على SHA الترحيل وتحديث الوثائق والفهارس في الدفعة نفسها.

اعتمد ADR-101 على `main` في 2026-12-07، بما في ذلك حدود ملكية Domain/Core والتوصيات الست المرتبطة بـD2 وD-07. لا يساوي ذلك تنفيذ الترحيل أو إغلاق الفجوات التنفيذية؛ يجب استيفاء شروط §4 أعلاه قبل أي تغيير API أو دمج.


## حدود الذاكرة في Core

| المخزن | الحد الحالي | تحرير السعة |
|---|---|---|
| SessionRegistry | capacity صريح وMatchId ثابت من CoreComposition | إزالة Closed بعد drain/reset؛ لا مشاركة بين match scopes |
| MatchPlayerRegistry | capacity صريح وقت الإنشاء | Remove(actorId) |
| ConnectionSessionRegistry | capacity صريح وقت الإنشاء | TryDetach(connectionId) |
| CommandAdmissionQueue | queue capacity صريح | TryDequeue |
| CommandSequenceTracker | maximumTrackedSessions وmaximumSequenceJump صريحان | ResetSession بعد cleanup |
| BetrayalLedger._events | غير محدود داخل عمر CoreComposition | لا clear/retention API؛ يُحرر عند إسقاط composition |
| BetrayalLedger._scores | لا حد مستقل؛ يعتمد على ActorIds المقبولة في TryRecord | لا remove/reset API |

كل registries المحدودة تتطلب capacities من host عند الإنشاء؛ لا توجد defaults تشغيلية أو workload-derived values. SessionRegistry وCommandAdmissionQueue وMatchPlayerRegistry وBetrayalLedger مربوطة بـMatchId الخاص بـCoreComposition، وترفض المصانع إعادة استخدام الموارد من match آخر. CoreComposition ينشأ لكل match scope، ولا يفرض حداً عالمياً لعدد compositions/المباريات النشطة. كما أن TCommand generic لا يضع حد حجم؛ raw frame/serializer/decompression quotas مسؤولية transport قبل بناء envelope.

BetrayalLedger يستقبل BetrayalEvent بعد التحقق من non-zero ActorId/VictimId وعدم self-betrayal وتسلسل EventSequenceId، لكنه لا يتحقق من عضوية Actor/Victim في MatchPlayerRegistry. Host يجب أن يتحقق من roster والسلطة قبل TryRecord. يخزن ledger كل sequence/event فريد للتمييز بين exact replay وsequence reuse المختلف؛ لذلك لا يمكن تقليم السجل دون قرار يغير idempotency semantics.

**القرار:** لا cap رقمي أو eviction policy من دون workload ومدة match وقرار الاحتفاظ. D-04 يشمل الآن Core ledger إضافة إلى Domain event/request/echo collections.


### Match scope isolation — enforced in Core

`CoreComposition.Create(MatchId)` now requires a valid, non-zero MatchId and stores it immutably. Its match-scoped factories reject a different MatchId. The composition creates its `BetrayalLedger` and `SessionRegistry` with the same identity; `IBetrayalLedger.MatchId` and `ISessionRegistry.MatchId` expose their scopes for diagnostics and tests.

Admission queues are also bound to the composition MatchId. Every composition factory that accepts a session registry or queue (connection registry, session-only admission, match admission, authorization, and session cleanup) rejects resources owned by another match or an unbound resource. This prevents a shared FIFO from routing one match's admitted command through another match's authorization context.

The host must still create one composition per match and bound the number of active compositions. This change does not add a global active-match cap, persistence, thread safety, retention policy, or Trusted Gameplay Handler. BetrayalLedger still does not validate actor/victim roster membership; F-002 remains open pending the approved identity/command contract.