# التصميم الهندسي الشامل لـ Trusted Match Host

**الحالة:** `PROPOSED ENGINEERING BLUEPRINT`; قرارات ملكية الحالة والعقود الأساسية معتمدة في ADR-101 (ACCEPTED 2026-12-07)، وD-03/D-06 معتمدان في ADR-105/106. التنفيذ على main جزئي عبر TrustedMatchRuntime؛ هذه الوثيقة لا تدعي اكتمال Host أو الإنتاج.
**النطاق:** تصميم حد تنفيذ المباراة الموثوق، من ingress حتى Domain mutation والنتيجة والمراقبة، فوق مشاريع Domain وCore وHost وServer.Runtime الحالية.
**المراجع الحاكمة:** `AGENTS.md`، `CONTRIBUTING.md`، `docs/governance/PROJECT_GOVERNANCE.md`، `docs/governance/OPEN_DECISION_REGISTER.md`، D2، D-03، D-04، D-06، F-001، Issue #66، و[HOST_RUNTIME_BOUNDARY.md](HOST_RUNTIME_BOUNDARY.md).

---

## 1. قرار الملكية الذي اعتمده المالك

اعتمد المالك المبدأ التالي في ADR-101 (ACCEPTED 2026-12-07):

1. `Domain.Match` هو المصدر الوحيد لحالة اللعب، بما فيها Vitality وLifecycle وحالة المباراة والانتقالات والأحداث التي تنتج عن قواعد اللعب.
2. `Core` يملك البنية التقنية للجلسات والاتصالات والعضوية التقنية والتسلسل والقبول وإعادة التشغيل/منع التكرار ضمن حدود قرارات الاحتفاظ؛ ولا ينشئ نسخة موازية من Vitality أو Lifecycle أو أي حالة لعب.
3. `Host` يملك التركيب ودورة حياة Match runtime، ويربط الهويات والجلسات التقنية بـDomain aggregate دون نقل ملكية قواعد اللعب إليه.
4. `Server.Runtime` يوفر primitives للتشغيل والـmailbox والموارد والنقل، ولا يصبح مصدر حقيقة للعبة.

**حدود الموافقة:** ADR-101 يحسم ملكية المسؤوليات، Option A للهوية، Domain Vitality/Lifecycle، Host monotonic time مع ServerTick formula، الفصل بين RequestId وCommandSequenceId، وترتيب الأحداث canonical داخل Domain. لا يعتمد F-001 أو reconnect أو retention أو transport/hosting، ولا يعني اكتمال adapters أو ترحيل APIs. أي ترحيل يخضع لشروط §4 من DOMAIN_CORE.md.

### نتيجة مباشرة على التنفيذ الحالي

على main، تستخدم خدمات admission/authorization `IMatchMembershipRegistry` ولا تقرأ `IVitalityAccount.State` أو `IMatchLifecycle.Phase`؛ وسياق authorization لا يحمل Vitality/Lifecycle/Gameplay phase. كما يبني `MatchRosterSnapshotBuilder` من Domain projection. لا تزال واجهة `IMatchPlayerRegistry` ومخزن `MatchPlayerRegistry` وfactory `CoreComposition.CreateVitalityAccount` تحمل توافق Vitality legacy؛ PR #121 يزيلها من membership/composition، وجميع بوابات CI نجحت على الرأس `3a3830ce…`، لكنه لم يُدمج. لا يجوز استخدام الحساب legacy كسلطة Gameplay.

## 2. مبادئ التصميم غير القابلة للتفاوض

- **Single writer لكل Match:** كل قراءة/تغيير حساس لحالة المباراة يتم من Match owner واحد، بما في ذلك Core admission الذي يقرأ أو يغير session/sequence/queue state الخاصة بنطاق المباراة.
- **Domain is canonical:** لا توجد VitalityAccount ثانية ولا Lifecycle mirror ولا projection يعاد استخدامه كسلطة قرار.
- **No client authority:** العميل يرسل intent فقط؛ لا يرسل ActorId موثوقاً أو MatchId مرجعياً أو ServerTick أو نتيجة محسوبة.
- **Fail closed:** غياب binding أو mismatch أو stale session أو عدم عضوية أو sequence غير صالح يعني الرفض قبل Domain mutation.
- **Validate then commit:** كل رفض يجب أن يحدث قبل أول تعديل في Domain، مع إثبات عدم تغير canonical snapshot/revision/event count.
- **No false atomicity:** mailbox و`MatchExecutionGate` ليسا transaction ولا rollback. لا يعلن نجاح أمر قبل اكتمال Domain operation والنتيجة.
- **Bounded resources:** كل mailbox/connection/session/frame/outbound queue له حد وسلوك امتلاء صريح.
- **Determinism:** الاختبارات تستخدم clock وscheduler ومصادر عشوائية قابلة للتحكم؛ لا تعتمد على wall-clock أو ترتيب thread غير محدد.
- **Decision traceability:** كل سياسة غير محسومة تبقى `OPEN/TBD`، وكل تنفيذ يربط بـIssue وPR وSHA واختبارات.
- **Transport neutrality:** لا يختار التصميم مزود TCP/UDP/WebSocket أو Unity networking package.

## 3. خريطة المكونات والمسؤوليات

| المكوّن | المسؤولية المستهدفة | ممنوع عليه |
|---|---|---|
| Transport Adapter | framing، connection lifecycle، bounded decode/encode، backpressure إلى Host | اختيار ActorId/MatchId من payload، Gameplay authorization، Domain mutation |
| Host Ingress Boundary | التحقق من اتصال خادمي، ربطه بجلسة pending/authenticated، credential verification عبر provider معتمد | حفظ كلمة مرور/رمز خام أو تقرير حالة اللاعب |
| Host Match Directory | توجيه connection/session إلى Match Host عبر binding خادمي موثوق | قبول MatchId غير موثوق من العميل |
| Match Host | إنشاء/إغلاق aggregate وCore scope، امتلاك owner loop، تنسيق جميع العمليات | تكرار قواعد اللعبة أو امتلاك Vitality |
| Match Mailbox | FIFO bounded work queue لمباراة واحدة، single consumer، backpressure | اعتبار enqueue نجاح Gameplay أو توفير rollback |
| Core Composition | جلسات، session state، connection binding، match scope، sequence/replay admission التقني | Gameplay lifecycle/Vitality أو تقرير قابلية تنفيذ فعل اللعب |
| Identity Mapping Registry | mapping ثنائي الاتجاه MatchId/ActorId إلى Domain Guid وفق D2 Option A | توليد mapping من بيانات العميل أو الادعاء باستمراره بعد restart |
| Domain Match | قواعد اللعب والحالة canonical وVitality/Lifecycle/Events | معرفة sockets أو credentials أو Core types |
| Outbound Dispatcher | نشر نتائج/أحداث مصرح بها بعد اكتمال operation | قراءة mutable Domain state خارج owner أو إرسال نجاح مبكر |
| Persistence (لاحقاً) | تخزين/recovery بعد قرار retention/replay/schema | تغيير مصدر الحقيقة إلى cache أو mirror غير متزامن |
| Telemetry | metrics/logs/traces محدودة cardinality | تسجيل credentials أو raw private payloads |

### اتجاه الاعتماد

```text
Transport
   |
   v
Host Ingress ---- Credential Provider (not selected)
   |
   v
Host Session/Match Routing
   |
   v
MatchMailbox (one per Match)
   |
   v
MatchHost Owner Loop
   |---------------- CoreComposition
   |                   |-- Session / Connection / Sequence
   |                   |-- Technical membership only (target contract)
   |
   |---------------- IdentityMappingRegistry
   |
   |---------------- Domain.Match  <-- canonical gameplay state
   |
   v
Result + Authorized Snapshot/Events
   |
   v
Outbound Dispatcher -> Transport
```

لا يعتمد Domain على Core أو Host. لا يعتمد Core على Domain. Host فقط يراجع الاثنين ويملك التركيب. لا تنشأ ProjectReference عكسية لتسهيل الربط.

## 4. دورة حياة Match Host

الحالات التالية حالات تشغيلية مقترحة للـHost وليست حالات Domain Player:

| Host state | المعنى | السماح بالأوامر |
|---|---|---|
| `Creating` | حجز الموارد وإنشاء Domain.Match وCore scope والـmailbox | لا |
| `Ready` | اكتمل التركيب وتحقق invariants الأولية | وفق session/admission |
| `Running` | Match يقبل work items المسموح بها | وفق قرارات Gameplay المعتمدة |
| `Draining` | إيقاف ingress وإنهاء الأعمال المقبولة | لا work جديدة |
| `Faulted` | خطأ تنفيذ يهدد سلامة الحالة أو عدم القدرة على إثبات النتيجة | لا Gameplay mutation |
| `Disposed` | تحرير الموارد بعد drain أو سياسة إغلاق فشل موثقة | لا |

قواعد الانتقال:

- إنشاء Match Host ذري من منظور directory: إما يظهر كاملاً في directory أو تُحرر الموارد التي حجزها.
- لا يسجل Host match على أنه `Ready` قبل نجاح إنشاء mailbox وCore scope وDomain aggregate وربط Match identity.
- `Draining` يوقف قبول الأعمال الجديدة ثم يصرف المقبول وفق سياسة معلنة.
- `Faulted` لا يعود تلقائياً إلى `Running`; يلزم مسار استعادة معتمد أو teardown.
- لا يقرر Host حالات Player مثل Alive/Dead/Spirit؛ تلك في Domain وحده.

## 5. تسلسل الأمر من الشبكة إلى Domain

1. **Frame ingress:** يفرض Transport الحد الأقصى لحجم frame قبل parsing، وحد decompressed bytes/depth/count قبل إنشاء كائنات عميقة.
2. **Connection binding:** ConnectionId يصدر من الخادم، ولا يعاد استخدامه بلا generation/fencing. لا تقبل connection ID من العميل.
3. **Pending session:** ينشئ Host SessionId خادمياً ويحجز resource lease محدوداً؛ فشل أي خطوة يعكس ما سبق.
4. **Credential verification:** يتحقق provider معتمد من credential. لا تستنتج الهوية من payload. لا يوجد provider production محدد أو موصول حالياً.
5. **Actor binding:** بعد نجاح التحقق، يربط Host account identity بـActorId خادمي. سياسة الحساب/الجلسة/reconnect لا تزال تتطلب قراراً.
6. **Core session setup:** يستدعي Host Core APIs بعد المصادقة، ويربط SessionId وConnectionId وActorId وMatch scope. `TryAuthenticate` لا يتحقق من credentials بنفسه؛ هو يثق في ActorId الذي يمرره Host.
7. **Decode and freeze:** يحول payload إلى command envelope محدود وغير قابل للتغيير، أو ينقل ملكيته حصرياً. لا تحتفظ بمراجع mutable مشتركة.
8. **Route:** يحدد Host MatchId من binding داخلي، لا من الحقل الذي يرسله العميل.
9. **Enqueue:** يرسل work item إلى mailbox المباراة. الامتلاء ينتج رفض backpressure محدداً ولا يراكم ذاكرة غير محدودة.
10. **Owner admission:** داخل consumer الوحيد، يعيد التحقق من binding والجلسة والحالة التقنية والنطاق والتسلسل/التكرار. لا تنفذ Core admission على callback الشبكة قبل mailbox.
11. **Gameplay authorization:** بعد حسم عقد Core بحيث لا يكرر حالة اللعب، يتحقق Host/handler من أهلية الفعل باستخدام `Domain.Match` canonical state.
12. **Validate:** يتحقق handler من جميع الشروط والمدخلات دون تعديل Domain.
13. **Commit:** ينفذ Domain operation المعتمدة داخل نفس owner turn.
14. **Publish:** بعد اكتمال العملية، يصدر result وsnapshot/event projection مصرح بهما. لا ينشر نجاحاً قبل commit.
15. **Observe:** يسجل نتيجة محدودة السبب والمدة والـSHA/trace correlation دون أسرار أو payload حساس.

## 6. ملكية الحالة ومنع ازدواجيتها

| المعلومة | المصدر الوحيد | من يقرأها |
|---|---|---|
| Vitality الحالية والقصوى/decay/debuff effect | Domain Player/Match وفق النموذج الحالي | Domain handlers وprojection داخل owner |
| Player Lifecycle (Alive/Dead/Spirit/...) | Domain Player/Match | Gameplay handlers؛ Core لا ينسخها |
| Match phase/votes/events/gameplay ledger | Domain Match | Host عبر owner turn |
| Domain Guid ↔ Core typed IDs | Host IdentityMappingRegistry | Host فقط |
| Session state وConnection binding | Core/Host حسب API الحالية | owner loop |
| command sequence/replay window | Core scope | owner loop |
| queue depth/resource leases/rate counters | Server.Runtime/Host | Host/operations |
| client presentation cache | Client فقط | لا سلطة له على الخادم |
| persisted snapshot (إن أُضيف) | لا يوجد حالياً؛ يحدد ADR مصدره/نسخته | لا تُستخدم قبل عقد recovery |

**منع المزامنة ثنائية الاتجاه:** لا توجد عملية `SyncVitality` أو `CopyLifecycle` أو periodic reconciliation بين Domain وCore. إذا احتاج Core معرفة صلاحية تقنية، تُعرّف كعضوية/session capability لا كنسخة من حالة اللاعب. وإذا احتاج Gameplay قراراً عن حياة اللاعب، يقرأ Domain داخل owner.

**حالة انتقالية:** فصل admission/authorization عن Vitality mirror موجود على main؛ PR #121 يزيل تبعية membership/composition القديمة ويظل مفتوحاً للمراجعة رغم نجاح فحوص CI. يجب التأكد من المستهلكين الخارجيين للـlegacy account types قبل حذف `IVitalityAccount`/`VitalityAccount` نهائياً.

## 7. Tick والوقت

- Domain الحالي يملك `IMatchClock` و`Tick(deltaSeconds)`; Core يستخدم `ServerTick` في عقود التسلسل.
- لا تفترض أن ثانية Domain تساوي ServerTick واحداً.
- ADR-101 يحدد أن Host يملك monotonic clock ويحسب `ServerTick = floor(elapsed / tickInterval)`. ما زالت قيمة `tickInterval` النهائية وسياسة overflow/epoch/restart بحاجة قرار تشغيل واختبار.
- لا يقبل timestamp من العميل.
- ADR-106 حسم D-06 باعتماد skip semantics: لا replay لكل interval فائت؛ Collapse واحدة كحد أقصى لكل لاعب حي في Tick، ثم reschedule من الوقت الحالي.
- `TrustedMatchRuntime.TryTick` على main لا يفرض حالياً upper bound لإشارة frame؛ PR #122 يضيف `maximumFrameDeltaSignalSeconds` للتحقق من إشارة caller قبل mailbox، لا لتقييد elapsed monotonic time المقروء من Domain. جميع بوابات CI نجحت على الرأس النهائي `07c5dd47…`؛ PR ما زال مفتوحاً وغير مدمج. PR #125 يزيل replay التاريخي لـCollapse الذي تعارض مع ADR-106؛ جميع بوابات CI نجحت على الرأس `63e16b74…`، وهو أيضاً مفتوح وغير مدمج. اختيار الحد و`tickInterval` تشغيلي/تجريبي، وليس قيمة توازن معتمدة.
- في اختبارات H0/H1، يسمح بحقن ManualClock وTick work item مصطنع فقط لاختبار serialization، دون اعتماد سياسة تأخر Tick.

## 8. عقد الأوامر والنتائج

F-001 كتالوج أوامر Gameplay ما زال بانتظار موافقة مالك المنتج؛ لذلك لا تحدد هذه الوثيقة أسماء أوامر نهائية أو DTOs أو سياسات Gameplay جديدة.

كل أمر مستقبلي يجب أن يحدد قبل التنفيذ:

- نوع envelope ونسخة schema وحدود payload.
- command ID / sequence scope وسياسة duplicate/retry.
- session/actor/match binding requirements.
- شروط Domain precondition ومصدرها.
- النتيجة المسموحة وأحداث Domain الناتجة.
- هل ينتج snapshot revision أو event cursor.
- سياسة الرفض وهل يستهلك sequence.
- صلاحيات قراءة النتيجة لكل لاعب.
- timeout/cancellation semantics.

شكل نتيجة محايد مقترح:

- `Accepted`: قُبل تقنياً فقط؛ لا يعني أن Gameplay اكتمل.
- `Rejected`: رفض موثق قبل أي Domain mutation.
- `Committed`: Domain operation اكتملت وتوجد نتيجة نهائية.
- `Faulted`: لا يمكن إثبات اكتمال العملية؛ Match runtime معزول/موقوف وفق سياسة الفشل.

لا تستخدم `Accepted` أو نجاح enqueue كإقرار بنجاح فعل اللعب.

## 9. حدود الذرية والفشل

### ما يضمنه التصميم وما لا يضمنه

- FIFO + single consumer يضمنان ترتيب دخول work items إلى owner loop، لا atomic rollback.
- `MatchExecutionGate` يمنع التداخل/reentrancy ضمن نفس instance، لا يصنع transaction.
- validation قبل mutation يقلل مسارات الرفض بعد التغيير، لكنه لا يمنع exception أثناء mutation.
- لا يجوز نشر `Committed` قبل اكتمال العملية وكل invariant postcondition.

### بروتوكول التنفيذ المستهدف

1. تحقق من كل المدخلات والهوية والعضوية وsequence والـpreconditions قبل mutation.
2. أنشئ خطة تغيير/قيمة وسيطة immutable لا تلمس aggregate (إذا كان ذلك ممكناً وفق API).
3. نفذ mutation واحدة أو عملية Domain مصممة لتكون all-or-nothing.
4. تحقق من postconditions وحدث revision/event trace وفق عقد معتمد.
5. أرسل النتيجة بعد اكتمال الخطوات السابقة.

### Exception policy

- Exception قبل mutation: سجل fault، أعد رفضاً/خطأً مضبوطاً، وتحقق أن snapshot/revision/events لم تتغير.
- Exception بعد بداية mutation أو عند غموض موضعها: لا تعلن نجاحاً ولا تعاود تنفيذ الأمر تلقائياً؛ انقل Match Host إلى `Faulted`, أوقف mutations اللاحقة، واحفظ diagnostics غير حساسة.
- لا تدّعِ أن هذه السياسة أعادت الحالة السابقة. قد تكون الحالة في الذاكرة جزئية؛ لا تستأنف اللعب قبل آلية recovery معتمدة.
- لا يثبت no-half-applied-state حتى توفر Domain operations ذرية أو transaction/commit model مثبتاً باختبارات fault injection.

### معيار #66

كل رفض يجب أن يثبت عدم تغير canonical snapshot وrevision وevent count. وكل نجاح يجب أن يغير الحالة مرة واحدة. يجب اختبار الفشل قبل/بعد نقطة mutation. إذا لم يستطع التصميم الحالي إثبات عدم وجود partial mutation، تبقى بوابة #66 غير مغلقة.

## 10. Snapshot وRevision وEvents

- لا تُمرر أي مرجع Domain داخلي أو aggregate إلى مستهلك خارجي؛ استخدم DTO projection immutable منشأ داخل owner turn.
- D-03 مغلق بقرار ADR-105 ومطبق عبر PR #106: `Players/Events/Votes/Debuffs` أصبحت واجهات قراءة فقط وEcho membership query-only. ما زال Host يحتاج immutable projection/snapshot/revision contract داخل owner turn.
- يمكن تصميم Host read model كنسخة immutable منفصلة، منشأة داخل owner turn، مع تصفية حسب صلاحية اللاعب.
- لا تسجل revision كضمان متين قبل تعريف نقطة commit: متى يزيد؟ هل الرفض لا يغيره؟ كيف يرتبط بDomain events؟
- ADR-101 حسم Domain event ordering بوصفه canonical؛ adapter إلى EventSequenceId/ServerTick والتخزين/replay عبر restart ما زالت فجوات تنفيذية.
- snapshot لا يصبح persistence ولا recovery point بمجرد كونه immutable.

## 11. Idempotency وRetention وRestart

- Core sequence/replay الحالي per-session وذاكري؛ لا يثبت idempotency عبر reconnect أو restart. Host runtime الحالي process-local.
- D-04/F-003 ما زالا مفتوحين: مدة الاحتفاظ، الحد الأقصى، eviction، نتيجة الأمر المخزنة، وربطها بالأحداث وإعادة التشغيل لم تعتمد.
- لا تضف TTL أو LRU أو cap أو cleanup behavior من تلقاء نفسك.
- لا تعِد تنفيذ command عند timeout غير محسوم؛ يجب أن يكون للعميل مسار query/result أو سياسة retry معتمدة قبل transport production.
- لا تعد باستمرارية mapping أو sessions أو replay بعد restart؛ identity registry الحالي process-local.

## 12. Disconnect وReconnect وCleanup

- callback الشبكة يوقف ingress ويضع disconnect work item؛ لا يعدل Domain/Core registries مباشرة.
- ينفذ detach/cleanup داخل owner loop، مع drain scoped للجلسة المغادرة، دون انتظار طابور المباراة كله إذا لم تكن المباراة تنهى.
- لا تزل mailbox للمباراة عند مغادرة لاعب واحد.
- لا تقبل commands بعد detach أو من generation قديم.
- D-R3 مفتوح: SessionId جديد بعد disconnect، إعادة اللاعب إلى roster/vote، multi-session، lease/TTL، واستعادة match كلها تحتاج قرار مالك.
- لا تطبق reconnect semantics أو تنقل لاعباً بين حالات Domain بسبب انقطاع الشبكة قبل اعتماد القرار.

## 13. الأمن والموارد

- لا ActorId/MatchId/Domain Guid أو role من العميل كمرجع موثوق.
- credential verification في Host provider، وليس Core `TryAuthenticate`.
- frame bytes وdecompressed bytes وserialization depth/count محدودة قبل parsing الكامل.
- pending auth TTL ومحاولات auth وconnections/sessions/matches/mailbox/outbound queue لها caps واضحة بعد قرار/اختبار.
- rate limits per connection/session/actor/match/global وفق threat model.
- immutable command envelope بعد validation.
- لا log tokens/passwords/raw payloads أو معرفات شخصية غير لازمة.
- عزل Match scope في جميع registries/queues/ledgers ومنع cross-match reuse.
- إغلاق fail-closed عند stale binding أو missing identity mapping أو capacity exhaustion.
- لا مزود auth أو transport أو hosting مختار في هذا التصميم.

## 14. Observability والتشغيل

المقاييس المقترحة ذات cardinality محدودة:

- active matches/connections/sessions وpending auth age.
- ingress accepted/rejected حسب reason code، frame size rejects، rate-limit events.
- mailbox depth/full count/wait time، handler duration، tick duration/missed deadlines.
- Domain commit/reject/fault counts، match faulted count، snapshot projection duration.
- per-session cleanup latency وstale binding rejects.
- outbound queue depth/drops/slow consumer disconnects.
- process CPU/RSS/GC allocations وresource budget exhaustion.

كل benchmark/test report يسجل commit SHA وruntime/OS/config/seed/workload. لا تسجل قيم Vitality أو تفاصيل قرارات اللاعب في logs العامة إلا إذا كان ذلك مطلوباً ومسموحاً بسياسة D7/D4.

## 15. خطة الاختبارات والقبول

| المجموعة | حالات إلزامية | دليل القبول |
|---|---|---|
| Composition | create/duplicate create/dispose/partial create failure | لا تسرب resource ولا Match directory نصف مكتمل |
| Single writer | concurrent ingress/tick/disconnect submissions | consumer واحد؛ لا overlapping Domain/Core mutation |
| Identity | missing/duplicate/cross-match/stale mapping | fail closed قبل Domain |
| Session | pending/authenticated/disconnected/closed/expiry | لا command بلا session binding صالح |
| Admission | invalid sequence/duplicate/replay/queue full | لا Domain mutation؛ sequence semantics وفق Core contract |
| Domain authorization | dead/Spirit/phase-invalid/unknown player | يقرأ Domain canonical state؛ لا Core vitality mirror |
| Rejection invariants | كل rejection class | snapshot/revision/events unchanged |
| Success | accepted gameplay command | Domain transition/event واحدة فقط |
| Payload | oversized/decompression bomb/depth/count/mutable-after-handoff | bounded decode وثبات envelope |
| Cleanup | disconnect مع in-flight handler وأوامر جلسات أخرى | cleanup scoped؛ لا حذف مبكر أو block عالمي |
| Tick ordering | Tick قبل/بعد command وdisconnect | ترتيب owner loop deterministic؛ D-06 skip semantics معتمدة؛ تبقى bounded delta وtickInterval/clock alignment بحاجة تحقق |
| Fault injection | throw قبل mutation وأثناءها وبعدها | pre-mutation unchanged؛ post-mutation faulted/no false success |
| Isolation | حمل متزامن على Match A/B | لا state/identity/queue leakage |
| Restart | process termination/restart | لا ادعاء persistence/replay ما لم يضاف adapter وعقد |
| Determinism | نفس seed + ordered commands + ticks | snapshot وevent trace متطابقان |
| Security | spoofed identity, stale connection, flood, malformed frame | fail closed وحدود موارد قابلة للقياس |
| Performance | mailbox wait, command latency, tick budget, memory | workload موثق وP50/P95/P99؛ لا أرقام إنتاجية قبل القياس |

**قواعد الدليل:** CI على exact head SHA؛ لا تذكر نجاح اختبار لم يظهر في GitHub Actions. لا build محلياً أو Unity/Android/network integration مفترضاً.

## 16. خطة التنفيذ H0–H7

| الشريحة | النطاق | المخرجات | بوابة الدخول/التوقف |
|---|---|---|---|
| H0 — Composition skeleton | Host-only composition وlifecycle states وresource ownership | TrustedMatchRuntime يملك Domain.Match وCore membership/mapping وmailbox single-consumer لمسارات محددة | PARTIAL / MERGED عبر PR #91؛ multi-match lifecycle وteardown/isolation أوسع مطلوبان |
| H1 — Serialized owner loop | توصيل bounded mailbox إلى owner واحد لكل Match واختبارات ordering | AddPlayer/Start/Tick/Actor operations تمر عبر consumer واحد | PARTIAL / MERGED؛ `TryExecuteForActor<T>` ما زال يقبل delegate عام موثوقاً، وليس typed handlers؛ full ingress integration وfault-injection ordering ما زالت مطلوبة |
| H2 — Trusted session binding | Host connection/session/actor/match binding باستخدام test identity adapter | اختبارات spoof/stale/cross-match/cleanup | لا يوجد credential-verified session→actor adapter في Host؛ لا provider production ولا reconnect policy؛ D-R3 وD5b مفتوحان |
| H3 — Domain safety boundary | إكمال identity-only Core membership وإسقاط Domain projection وsnapshot/revision | contract tests تثبت Domain مصدر الحقيقة | ADR-101/105 معتمدان؛ PR #121 يزيل legacy account registry/factory (CI أخضر، غير مدمج)؛ snapshot/revision contract ما زال مطلوباً |
| H4 — Command contract/handlers | اعتماد F-001 ثم typed command envelopes/policies/handlers | handlers للأوامر المعتمدة فقط | ممنوع قبل F-001-B owner approval |
| H5 — Commit/failure semantics | all-or-nothing Domain operation، result publication، idempotency | rejection-no-mutation + success-once + fault injection | OPEN؛ D-04/F-003 وF-001/typed handlers وعقد commit؛ fail-stop الحالي ليس rollback |
| H6 — Deterministic transport harness | in-memory/loopback adapter واختبارات loss/reorder/duplicate/disconnect | evidence for #33 and command ordering | لا production transport selection |
| H7 — Benchmark/provider decision | benchmark adapter candidates and hosting implications | report + ADR recommendation | D5b/D6 owner decision؛ لا اختيار تلقائي |

### ترتيب الاعتماديات

```text
ADR-101 ACCEPTED (Domain/Core/Host ownership and contracts)
             |
      +------+------+
      |             |
      v             v
H0/H1 partial     ADR-105 / D-03
Host runtime      collections encapsulated
      |             |
      +------+------+
             v
H2 trusted session binding
             |
             v
H3 immutable projections / revision
             |
             v
F-001-B approval -> H4 typed gameplay handlers
             |
             v
D-04/F-003 -> H5 commit, atomicity and idempotency
             |
             v
H6 deterministic transport/reconnect harness
             |
             v
H7 measured benchmark -> D5b / D6 decisions
```

## 17. القرارات المعتمدة والفجوات التنفيذية المفتوحة ذات الصلة

| القرار | ما يلزم حسمه | ما يمنع |
|---|---|---|
| ADR-101 (ACCEPTED) | ملكية Domain/Core/Host، الهوية، monotonic time formula، request/sequence، ترتيب الأحداث | تنفيذ adapters/migration والتحقق وفق §4 من DOMAIN_CORE.md |
| ADR-105 (ACCEPTED) / D-03 | encapsulation للمجموعات الخمس محسوم ومطبق | Host snapshots/projections وrevision contract |
| D-04/F-003 (OPEN) | retention/caps/idempotency/result storage/restart | retry/result guarantees وH5 الكامل |
| ADR-106 (ACCEPTED) / D-06 | skip semantics محسومة؛ PR #125 يطبّقها في Domain بعد أن أبقى PR #63 catch-up تاريخياً | PR #125: جميع بوابات CI ناجحة على `63e16b74…` (غير مدمج). PR #122: جميع البوابات ناجحة على `07c5dd47…` (غير مدمج)؛ اختر frame signal/tickInterval واختبر clock alignment/jitter |
| F-001-B | قائمة Gameplay commands والسياسات المعتمدة | H4 |
| F-002 | Trusted Betrayal handler/ledger boundary | PR #124 يزيل المقارنة الرقمية الخاطئة بين typed IDs؛ جميع بوابات CI ناجحة على `9c37392d…` (غير مدمج). لا يزال roster/self-target resolution داخل Host مطلوباً |
| D-R3 | reconnect/multi-session/roster/vote effects | reconnect production |
| D5a | Unity/editor/version/AOT | Unity client integration |
| D5b | transport/serialization/credential provider | production ingress/egress |
| D6 | hosting/operations/data residency | deployment |
| D7 | privacy/consent/deletion implementation | human playtest collection |
| D9 | pre-production exit criteria | إعلان الجاهزية |

## 18. ما لا يدخل في هذه الموافقة

- أي تغيير في Domain/Core contracts أو project references يجب أن يلتزم ADR-101 المقبول وشروط الترحيل والاختبارات في DOMAIN_CORE.md.
- لا gameplay handlers أو command DTOs قبل اعتماد F-001-B.
- لا تغيير في Vitality/Betrayal/balance أو قواعد التصويت/Collapse دون قرار المنتج.
- لا reconnect/multi-session policy؛ D-R3 ما زال مفتوحاً.
- لا catch-up/replay لintervals فائتة خلاف ADR-106؛ يلزم دمج/مراجعة `maximumFrameDeltaSignalSeconds` (حد إشارة caller فقط)، واختيار tickInterval والـclock alignment والتحقق من jitter قبل scheduler production؛ PR #125 هو تصحيح تطبيق skip نفسه.
- لا retention/eviction/idempotency TTL قبل إغلاق D-04/F-003.
- لا production transport/credential provider أو Unity package أو hosting vendor قبل بوابات D5a/D5b/D6.
- لا persistence/recovery أو ادعاء no-half-applied-state قبل design واختبارات H5.
- PR #87 أُغلق دون دمج؛ التنفيذ الجزئي على main عبر PR #91. PR #121 (legacy Core membership cleanup)، وPR #122 (frame-delta signal bound)، وPR #124 (typed Betrayal IDs)، وPR #125 (ADR-106 skip implementation) جميعها Draft مفتوحة وغير مدمجة، وكل بوابات CI على رؤوسها النهائية ناجحة.

## 19. معايير الخروج من التصميم

يمكن اعتبار التصميم الهندسي مغطى عندما:

1. يكون مصدر الحقيقة وملكية كل نوع state محددين بلا ازدواجية.
2. يكون ingress-to-commit sequence موثقاً، بما فيه auth/session/identity/queue/admission/handler/publish.
3. تكون حالات failure/cleanup/retirement وresource ownership موثقة.
4. تكون الذرية والـsnapshot/revision/idempotency وحدود ما لا يضمنه التصميم صريحة.
5. تكون مصفوفة الاختبارات والـH0–H7 والاعتماديات قابلة للتتبع إلى #66 والقرارات المفتوحة.
6. لا تتحول أي مسألة OPEN إلى APPROVED بسبب وجود هذا الملف.

**الحالة الحالية:** التصميم ما زال blueprint مقترحاً للتكامل الكامل، لكن H0/H1 وidentity mapping وDomain collection encapsulation أصبحت جزئياً/كلياً على main. تبقى H2 session binding، H3 projections/snapshot/revision وlegacy cleanup، H4 F-001 handlers، H5 atomicity/idempotency، H6 end-to-end reconnect harness، وH7 benchmark/provider decision مفتوحة.
