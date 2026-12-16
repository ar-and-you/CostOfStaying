# Domain وCore — الحالة الفعلية وحدود المسؤولية

**الحالة:** وصف للفرع الحي؛ قرارات ملكية Domain/Core معتمدة في ADR-101. هذه الوثيقة تصف التنفيذ والفجوات ولا تنشئ قراراً معمارياً جديداً.

## 1. ما يوجد في `main`

| المسار | المسؤولية | الاستهداف |
|---|---|---|
| `src/CostOfStaying.Domain/` | مجمّع المباراة واللاعب وقواعد Vitality/Collapse/Transfer/Vote/Spirit والنتائج | `netstandard2.1` |
| `src/CostOfStaying.Core/` | عقود وخدمات admission/authorization/validation، هوية وتسلسل الأوامر، سجل اللاعبين والجلسات وتنظيفها | `netstandard2.1` |
| `src/CostOfStaying.Host/` | سجل ربط الهوية و`TrustedMatchRuntime` الأولي الذي يملك Domain Match ويستخدم mailbox متسلسلاً | `.NET 10` |
| `tests/CostOfStaying.Domain.Tests/` | اختبارات Domain | `.NET 10` |
| `tests/CostOfStaying.Core.Tests/` | اختبارات Core | `.NET 10` عبر `global.json` الجذري |

المشروعان منفصلان وفق ADR-101. Core لا يحتوي `Match` gameplay aggregate من Domain، بينما يملك `TrustedMatchRuntime` في Host مثيل Domain.Match داخلياً ويمرر AddPlayer/Start/Tick/Actor operations عبر mailbox واحد. سجل الهوية وruntime process-local؛ لا توجد بعد session authentication pipeline أو typed gameplay handlers أو atomic mutation أو persistence/recovery أو مدير متعدد المباريات.

## 2. ملاحظات تنفيذ موثقة

- Domain يستخدم `IMatchClock` وساعة قابلة للتحكم في الاختبارات.
- `Match` يحمل `Guid` للمباراة واللاعبين، وحالة `MatchState` و`PlayerState`.
- `PlayerState` enum يحتوي Connecting وAlive وDead وSpirit وDisconnected وSpectating.
- عندما تصل Vitality إلى صفر، `TransitionToSpirit` يغيّر الحالة مباشرة من Alive إلى Spirit. لا يوجد مسار active يضع PlayerState.Dead؛ لكن قيمة Dead ما زالت موجودة وتدخل في شرط `hasDeath` في نهاية المباراة.
- لا توجد قيمة `Eliminated` ضمن enum الحالي على `main`، رغم ظهورها في بعض سجلات الأرشيف ومقترحات القواعد.
- `Core` يملك بنية أوامر وجلسات مستقلة، ولا يساوي خادم شبكي أو تطبيقاً كاملاً.
- يختلف تمثيل Vitality الحالي: يستخدم Domain النوع `double`، بينما يحتفظ Core legacy بـ`uint` في `IVitalityAccount` و`VitalityAccount`. حسم ADR-101 أن Domain هو المصدر الوحيد لقيمة Gameplay وأن Core لا يستخدم Vitality shadow لتفويض Gameplay؛ ترحيل legacy consumers وعقد projection/rounding للعرض لم يكتمل.

### مصفوفة توافق API قبل أي ترحيل

| البعد | Domain | Core | فجوة الدمج |
|---|---|---|---|
| هوية المباراة | Match.Id: Guid | MatchId: ulong typed؛ الصفر invalid sentinel | Option A: Host-owned bidirectional registry approved and merged via PR #76; process-local implementation only |
| هوية اللاعب | Player.Id: Guid | ActorId: ulong typed؛ الصفر invalid sentinel | Match-scoped one-to-one mapping approved; session binding and restart persistence remain open |
| Vitality | double مع decay per-second وDebuff contributions | uint Current/Maximum مع Lose/Restore | يلزم تحديد precision/rounding/units/max؛ لا تكافؤ تلقائي |
| Lifecycle | Connecting/Alive/Dead/Spirit/Disconnected/Spectating | Alive/Spirit/Eliminated | لا تطابق كامل؛ Dead enum في Domain غير مستخدم كمسار active، وEliminated Core terminal |
| Resurrection/Elimination | لا يوجد Domain operation موحد | TryResurrect وTryEliminate في VitalityAccount | قرار منتج مطلوب قبل إدخال هذه الانتقالات في Domain |
| Time | IMatchClock.NowSeconds: double وTick(deltaSeconds) | ServerTick: ulong وStateRevision: ulong | ADR-101 حدد Host monotonic clock و`ServerTick = floor(elapsed / tickInterval)`؛ قيمة tickInterval وoverflow/epoch/restart semantics ما زالت تنفيذية/تشغيلية مفتوحة |
| Replay/sequence | RequestId: string لنقل Debuff؛ مجموعة per-Match في الذاكرة | CommandSequenceId per-session وsequence tracker | مختلفان في scope والهوية والاحتفاظ؛ لا يستبدل أحدهما الآخر |
| Events | DomainEvent داخل Match event list | EventSequenceId typed في Core contracts | ADR-101 جعل Domain ترتيب الأحداث canonical؛ adapter/persistence/replay وربط sequence عبر restart لم تنفذ |
| مسؤولية المشروع | gameplay aggregate وقواعد المباراة | admission/authorization/session/registry primitives | `TrustedMatchRuntime` يملك Domain.Match ويعيد التحقق من membership/mapping داخل mailbox؛ لا يربط بعد جلسة مصادقاً عليها بمسار transport ولا يقدم typed command catalog أو atomicity |

Core VitalityAccount ليس Match gameplay aggregate: منشؤه الداخلي يتطلب ActorId، ولا يحتوي Collapse أو Debuff أو Vote أو Spirit economy، ويجب ألا يكون مصدر Gameplay eligibility وفق ADR-101. `TrustedMatchRuntime` يستخدم mapping لربط ActorId بـDomain Player أثناء تنفيذ actor operation، لكن mapping process-local ولا توجد session→actor binding من مصدر مصادقة موثوق أو استعادة بعد restart.

### القرارات المعتمدة والفجوات التنفيذية

1. **الهوية:** Option A معتمد ومنفذ؛ تبقى Guid وulong منفصلتين ويربطهما Host-owned registry. persistence/recovery للمابّينغ عبر restart لم تنفذ.
2. **Vitality:** Domain `double` هو المصدر الوحيد لقيمة Gameplay؛ Core `uint` legacy لا يجوز أن يقرر أهلية اللعب. ترحيل المستهلكين وبناء projection للعرض لم يكتمل.
3. **Lifecycle:** Domain يقود خريطة الحالة؛ Core `Eliminated` وصف تقني لا يقرر قواعد المنتج. دلالات resurrection/terminal gameplay تظل خاضعة لقرارات المنتج ذات الصلة.
4. **Time:** Host يملك monotonic clock ويحسب `ServerTick = floor(elapsed / tickInterval)`؛ قيمة tickInterval النهائية وسياسة overflow/epoch/restart ما زالت مفتوحة.
5. **Replay/sequence:** `RequestId` مفتاح idempotency في Domain ضمن Match، و`CommandSequenceId` ترتيب تقني لكل Session في Core؛ لا توجد علاقة 1:1 مفروضة. retention بعد restart ما زال مفتوحاً عبر D-04/F-003.
6. **Events:** ترتيب الأحداث canonical داخل Domain؛ ربط EventSequenceId والتخزين/replay عبر restart لم ينفذ.

هذه الاختيارات معتمدة في ADR-101؛ الفجوات المتبقية تنفيذية ولا تتطلب إعادة فتح القرار إلا إذا ظهرت أدلة/متطلبات جديدة.
- لا تحتوي المكتبتان مراجع Unity أو FishNet في المشروعين الحاليين.

## قيد ملكية الحالة — ADR-101 ACCEPTED (2026-12-07)

اعتمد المالك المبدأ التالي ضمن ADR-101 المقبول، إلى جانب توصيات البنود الستة المرتبطة بـD2 وD-07:

- `Domain.Match` هو المصدر الوحيد لحالة اللعب، بما فيها Vitality وLifecycle.
- `Core` مسؤول عن الجلسات والاتصالات والعضوية التقنية والتسلسل والقبول التقني. لا يجوز أن تكون `IVitalityAccount` نسخة بديلة من Domain أو مرجع Gameplay eligibility.
- `Host` يملك Match runtime composition وowner loop، ويربط الهوية التقنية بـDomain، ويطلب من Domain تقييم شروط اللعب وتنفيذ قواعدها.

**الأثر على التنفيذ الحالي:** مسارات admission/authorization على `main` تستخدم `IMatchMembershipRegistry` ولا تقرأ `IVitalityAccount.State` أو `IMatchLifecycle.Phase`؛ وسياق authorization يحمل SessionId/ActorId/MatchId/ReceivedAt/command فقط. كما أن `MatchRosterSnapshotBuilder` يستهلك `IMatchGameplayProjection` المشتق من Domain. الفجوة المتبقية هي legacy compatibility API/storage في `IMatchPlayerRegistry`/`MatchPlayerRegistry` وfactory `CoreComposition.CreateVitalityAccount`؛ PR #121 يزيلها من registry/composition، وجميع بوابات CI ناجحة على رأسه النهائي `3a3830ce…` لكنه مفتوح وغير مدمج. لا تستخدم هذه الحسابات legacy كسلطة Gameplay، ولا تحذف الأنواع/الواجهات العامة قبل خطة deprecation/compatibility وفق §4.

**الحالة:** ADR-101 وقرارات D2/D-07 المرتبطة به معتمدة على `main` منذ 2026-12-07. لا يعني الاعتماد أن جميع عقود التحويل أو الترحيل أو الاستمرارية نُفذت؛ تظل الفجوات التنفيذية أدناه مفتوحة حتى تُعالج باختبارات وتغييرات متوافقة.

## 3. ما لا يوجد

يوجد Host assembly وسجل هوية، و`TrustedMatchRuntime` أولي مدمج على `main`: يملك Domain.Match ويستخدم bounded single-consumer mailbox لمسارات AddPlayer/Start/Tick/Actor مع membership/mapping revalidation. لا يثبت ذلك اكتمال typed gameplay handlers أو atomic mutation/rollback أو تكامل transport/reconnect أو persistence/recovery. لا يوجد مزود نقل إنتاجي أو Dedicated Server أو credential provider أو Android/iOS build. ولا يوجد Unity project كامل مثبت بإصدار Editor وحزم قابلة للبناء؛ النموذج المحلي المنفصل لا يثبت تكامل Unity إنتاجياً.

## 4. قرار التغيير

ابقِ الحد الحالي مستقراً مؤقتاً. قبل الترحيل يلزم:
1. ADR-101 المقبول يحدد مسؤولية كل مشروع؛ أي ترحيل جديد يحتاج خطة تغيير محددة وتحليل API/compatibility، لا إعادة فتح القرار تلقائياً.
2. تحليل الاعتماديات والـAPI العامة والاختبارات والـserialization والـcompatibility.
3. خطة ترحيل قابلة للتراجع، مع عدم حذف واجهات متوافقة قبل دورة إهمال موثقة.
4. اختبارات انحدار تغطي قواعد Domain وخدمات Core معاً.
5. تشغيل CI على SHA الترحيل وتحديث الوثائق والفهارس في الدفعة نفسها.

اعتمد ADR-101 على `main` في 2026-12-07، بما في ذلك حدود ملكية Domain/Core والتوصيات الست المرتبطة بـD2 وD-07. لا يساوي ذلك تنفيذ الترحيل أو إغلاق الفجوات التنفيذية؛ يجب استيفاء شروط §4 أعلاه قبل أي تغيير API أو دمج.


## حدود الذاكرة في Core

| المخزن | الحد الحالي | تحرير السعة |
|---|---|---|
| SessionRegistry | capacity صريح وMatchId ثابت من CoreComposition | إزالة Closed بعد drain/reset؛ لا مشاركة بين match scopes |
| MatchPlayerRegistry | capacity صريح وقت الإنشاء؛ عضوية ActorId مستقلة عن حساب Vitality legacy | Remove(actorId)؛ PR #121 يزيل account compatibility storage/API من registry |
| ConnectionSessionRegistry | capacity صريح وقت الإنشاء | TryDetach(connectionId) |
| CommandAdmissionQueue | queue capacity صريح | TryDequeue |
| CommandSequenceTracker | maximumTrackedSessions وmaximumSequenceJump صريحان | ResetSession بعد cleanup |
| BetrayalLedger._events | غير محدود داخل عمر CoreComposition | لا clear/retention API؛ يُحرر عند إسقاط composition |
| BetrayalLedger._scores | لا حد مستقل؛ يعتمد على ActorIds المقبولة في TryRecord | لا remove/reset API |

كل registries المحدودة تتطلب capacities من host عند الإنشاء؛ لا توجد defaults تشغيلية أو workload-derived values. SessionRegistry وCommandAdmissionQueue وMatchPlayerRegistry وBetrayalLedger مربوطة بـMatchId الخاص بـCoreComposition، وترفض المصانع إعادة استخدام الموارد من match آخر. CoreComposition ينشأ لكل match scope، ولا يفرض حداً عالمياً لعدد compositions/المباريات النشطة. كما أن TCommand generic لا يضع حد حجم؛ raw frame/serializer/decompression quotas مسؤولية transport قبل بناء envelope.

على main حالياً، `BetrayalEvent` ما زال يقارن رقمياً `ActorId.Value` و`VictimId.Value` لرفض self-betrayal رغم اختلاف مجالَي الهوية؛ هذا استنتاج غير موثوق. PR #124 يزيل المقارنة ويضيف regression test لقبول تساوي الرقمين عبر typed IDs مختلفة؛ جميع بوابات CI نجحت على رأسه النهائي `9c37392d…` لكنه مفتوح وغير مدمج، لذا لا يزال سلوك main القديم نافذاً حتى الدمج. لا يتحقق ledger من membership/roster؛ Host يجب أن يحل ActorId وVictimId إلى Domain Player identities ويتحقق من العضوية وself-targeting فعلياً قبل `TryRecord` (F-002). يخزن ledger كل sequence/event فريد للتمييز بين exact replay وsequence reuse المختلف؛ لذلك لا يمكن تقليم السجل دون قرار يغير idempotency semantics.

**القرار:** لا cap رقمي أو eviction policy من دون workload ومدة match وقرار الاحتفاظ. D-04 يشمل الآن Core ledger إضافة إلى Domain event/request/echo collections.


### Match scope isolation — enforced in Core

`CoreComposition.Create(MatchId)` now requires a valid, non-zero MatchId and stores it immutably. Its match-scoped factories reject a different MatchId. The composition creates its `BetrayalLedger` and `SessionRegistry` with the same identity; `IBetrayalLedger.MatchId` and `ISessionRegistry.MatchId` expose their scopes for diagnostics and tests.

Admission queues are also bound to the composition MatchId. Every composition factory that accepts a session registry or queue (connection registry, session-only admission, match admission, authorization, and session cleanup) rejects resources owned by another match or an unbound resource. This prevents a shared FIFO from routing one match's admitted command through another match's authorization context.

The host must still create one composition per match and bound the number of active compositions. This change does not add a global active-match cap, persistence, thread safety, retention policy, or Trusted Gameplay Handler. BetrayalLedger still does not validate actor/victim roster membership; F-002 remains open pending the approved identity/command contract.