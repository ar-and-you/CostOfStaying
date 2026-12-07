# عقد حدّ تشغيل الخادم — مواصفة مقترحة


> **حالة التنفيذ (2026-12-07):** لا يزال main عند مستوى المواصفة. يضيف Draft PR #91 تنفيذاً أولياً غير مدمج داخل TrustedMatchRuntime. ما يلي يصف فرع العمل، ولا يعني أن القدرة أصبحت جزءاً من الإصدار أو جاهزة للإنتاج.

## التنفيذ الجزئي في Draft PR #91

- ينشئ Runtime كائن Domain.Match ويمتلكه داخلياً؛ لا يعيد مرجع Aggregate إلى المستهلكين.
- يمتلك MatchMailbox محدود السعة ويشغّل مستهلكاً واحداً فقط.
- تمر إضافة اللاعب وبدء المباراة وTick وعمليات Host المرتبطة باللاعب عبر الطابور نفسه.
- يعيد فحص عضوية Core وربط ActorId بهوية Domain Player ووجود اللاعب داخل Domain أثناء التنفيذ المتسلسل.
- يحجز مورد المباراة النشطة من ServerResourceBudget، ويستخدم ميزانية الطابور المعلّقة عند تمرير المورد.
- أي استثناء غير متوقع في عملية Domain يوقف Runtime بحالة Faulted؛ تتلقى العملية النشطة استثناءها، وتُستكمل العمليات المقبولة المنتظرة بخطأ MatchOperationAbandonedException. هذا Fail-stop وليس Rollback أو Atomic Mutation.
- عند انتهاء المستهلك أو تعطله، تُنظف العضوية وربط الهوية وحصة المباراة النشطة.

هذا تنفيذ أولي لحد التنفيذ فقط، وليس Host مكتملاً. ما زال غير منفذ: مدير مركزي لعدة مباريات ودورة حياتها، محول النقل والجلسات المصادق عليها، سياسة الانقطاع وإعادة الاتصال، لقطات Domain غير قابلة للتعديل، كتالوج الأوامر ومعالجات Gameplay، التخزين والاستعادة، Idempotency دائم، التعديل المعاملاتي أو المرحلي، وقيم السعة المبنية على القياس. تظل المجموعات العامة القابلة للتعديل في Domain موضوع D-03؛ كما أن delegates العمليات مخصصة لكود Host موثوق ولا يجوز بناؤها من مدخلات العميل.

**الحالة:** `IMPLEMENTATION BASELINE + PROPOSED INTEGRATION DESIGN` — تصف اللبنات المدمجة في `main` وتحدد تصميم ربطها؛ ليست ADR مقبولاً ولا تعني وجود خادم إنتاجي.
**النطاق:** مسؤوليات Host/Application/Transport حول مكتبات Domain وCore الحالية دون اختيار مزود هوية أو نقل أو استضافة.

## 1. خط الأساس المثبت على main

المرجع الحي الذي راجعته هذه الوثيقة: `main@6e2b7d66252525aee847b65e5bc3a45b247abf24`.

| المشروع/المكوّن | ما هو موجود فعلاً | ما لا يثبته |
|---|---|---|
| `CostOfStaying.Domain` | `Match` و`Player` وقواعد اللعبة الحالية، و`IMatchClock` مع `MonotonicClock` و`ManualClock` | لا transport أو authentication أو persistence أو thread safety؛ المجمع ما زال يعرض مجموعات عامة قابلة للتعديل |
| `CostOfStaying.Core` | `CoreComposition` لكل Match scope، جلسات وتسلسل وadmission/authorization، ونسخة مشتركة من `MatchExecutionGate` | الـgate ليس FIFO ولا transaction ولا rollback، ولا يحمي استدعاءً يتجاوز النسخة المشتركة |
| `CostOfStaying.Host` | مشروع `net10.0` يراجع Core وDomain؛ `IdentityMappingRegistry` ثنائي الاتجاه ومحدد بنطاق المباراة | سجل الهوية process-local فقط؛ لا يملك بعد دورة حياة Domain Match أو session→actor binding أو actor loop |
| `CostOfStaying.Server.Runtime` | `MatchMailbox<T>` bounded FIFO بمستهلك واحد، `MatchMailboxRegistry`، resource budgets، ingress limits، rate limiter، telemetry، وعقد `ITransportAdapter` | لا يوجد مزود نقل فعلي، ولا ربط بين mailbox وDomain aggregate أو Host composition؛ عقد النقل ليس socket implementation |
| الاختبارات | NUnit لخطوط Domain/Core/Host/Server.Runtime، واختبارات transport حتمية داخل الذاكرة | لا تثبت شبكة فعلية أو reconnect إنتاجياً أو حمل end-to-end |

### قرارات وحدود نافذة

- D2 **معتمد جزئياً**: Option A فقط — Host-owned identity mapping بين Core typed IDs وDomain Guids. التنفيذ موجود على `main` بعد دمج PR #70 ومزامنته في PR #76. لا يشمل اعتماد D2 تحويل الوقت أو Vitality أو Lifecycle أو Events/Sequence أو persistence.
- Core وDomain يبقيان مستقلين؛ Host هو طبقة التركيب التي تعتمد عليهما. لا تضف ProjectReference من Domain إلى Core أو العكس.
- `MatchExecutionGate` يرفض الدخول المتزامن/reentrant ويبلغ `ExecutionFaulted` بعد تحرير الحارس. لا يقدم انتظار FIFO أو إعادة محاولة أو rollback.
- `MatchMailbox<T>` هو primitive منفصل حتى يوصله Host. لا تفترض أن وجوده يعني أن كل تغييرات المباراة تمر عبره.
- `SessionLifecycle` لا يعيد تفعيل Session بحالة `Disconnected`; سياسة reconnect واستعادة roster والتصويت ما زالت قرار منتج D-R3.
- لا يوجد Credential Provider أو Network Transport Provider أو Persistence Adapter أو Dedicated Server منشور.
- D-03 ما زال مفتوحاً: `Match.Players` و`Match.Events` و`Match.Votes` و`Player.Debuffs` و`Player.CollectedEchoIds` واجهات عامة قابلة للتعديل. `ProcessedRequestIds` لقطة read-only وليست مجموعة عامة قابلة للتعديل.
- F-001 كتالوج أوامر Gameplay ما زال بانتظار موافقة مالك المنتج؛ لا تنشئ DTOs أو Policies أو Handlers فعلية للأوامر الحساسة قبله.
- D-04/F-003 للاحتفاظ وIdempotency، وD-06 لسياسة Tick المتأخر، وبقية D2/D-07 للوقت والحالة والأحداث، ما زالت بوابات مفتوحة.

هذه الوثيقة تميّز بين اللبنات المدمجة والتكامل المقترح. لا تدّعي وجود خادم متصل أو تنفيذ كامل لـ#66.

## مبدأ ملكية الحالة — موافقة المالك 2026-12-06

اعتمد المالك أن `Domain.Match` هو المصدر الوحيد لحالة اللعب، بما فيها Vitality وLifecycle؛ وأن `Core` يملك الجلسات والعضوية التقنية والتسلسل والقبول دون إنشاء حالة Vitality/Lifecycle موازية؛ وأن `Host` ينسق دورة حياة المباراة ويربط الهويات دون امتلاك قواعد اللعب. هذه موافقة محددة على مبدأ الملكية، وليست ADR مقبولاً أو إغلاقاً لبقية D2/D-07. يجب توثيق ADR رسمي قبل تعديل Core/Domain contracts. يشرح [التصميم الهندسي الشامل](MATCH_HOST_ENGINEERING_BLUEPRINT.md) آثار القرار، بما فيها تعارض اعتماد Core الحالي على `IVitalityAccount` مع الهدف، وخطة H0–H7.

## 2. نموذج المسؤوليات

| الحد | المسؤولية | ما لا يملكه |
|---|---|---|
| Transport Adapter | استقبال/إرسال frames، إنشاء ConnectionId خادمي، حدود frame/decompression، رصد disconnect | لا يقرر ActorId ولا يعدّل Domain state |
| Host Session Boundary | إنشاء Pending Session، binding، credential validation، pending expiry، فصل الاتصال | لا يخترع قواعد تعدد الجلسات أو استعادة المباراة |
| Match Host / Mailbox | مالك واحد لتغيير حالة Match وCore لكل MatchId، ترتيب الأوامر، dequeue/revalidation/handler | لا يسمح بتنفيذ متوازٍ على نفس حالة المباراة |
| Domain/Core | قواعد اللعبة وprimitives التحقق والجلسات والطوابير | لا sockets أو credentials أو provider SDK أو persistence |
| Infrastructure | تخزين/metrics/config/health عند اعتمادها | لا تصبح مصدر حقيقة لحالة Tick المباراة دون ADR |

يُنشأ نطاق Core واحد لكل Match scope وفق حدود `CoreComposition` الحالية. لا تُشارك mutable match state بين mailboxes.

## 3. تسلسل ingress الإلزامي

1. **Frame boundary:** رفض frame أكبر من حد مضبوط قبل parsing؛ فرض decompressed-size وdepth/count quotas قبل إنشاء DTOs. هذه فحوصات framing فقط ولا تعد تفويضاً أو admission.
2. **Connection identity:** إنشاء ConnectionId من الخادم فقط؛ لا يقبل قيمة يرسلها العميل. يجب منع إعادة استخدامه طوال عمر عملية الخادم، أو إضافة generation/fencing identity قبل السماح بإعادة الاستخدام.
3. **Pending session:** إنشاء SessionId خادمي، تسجيله ضمن السعة، ثم ربطه بالاتصال. فشل أي خطوة يعكس الموارد التي أنشأتها الخطوات السابقة.
4. **Authentication:** التحقق من credential في Host/Identity Adapter؛ لا تستنتج هوية اللاعب من payload. يربط Host الحساب بـActorId خادمي بعد نجاح التحقق فقط.
5. **Pending controls:** حد زمني للجلسة Pending، حد لمحاولات المصادقة، وحد عالمي/لكل اتصال وفق سياسة الأمن. هذه الضوابط غير موجودة في Core حالياً.
6. **Core authentication:** استدعاء `TryAuthenticate` فقط بعد credential verification. هذه الدالة تثق في ActorId الذي يمرره التطبيق ولا تتحقق من credential.
7. **Transport decode:** فك framing/serialization ضمن حدود الحجم والعمق. أنشئ immutable command envelope أو امنح mailbox ملكية حصرية للـpayload؛ لا تحتفظ بمراجع mutable يمكن للعميل أو callback آخر تعديلها بعد handoff.
8. **Mailbox routing:** يحدد Host الـMatchId من binding خادمي موثوق للاتصال/الجلسة، وليس من MatchId يرسله العميل. ثم يرسل envelope إلى mailbox المباراة. لا تنفذ Core authorization أو admission أو Replay mutation على transport callback/thread.
9. **Admission داخل المالك:** داخل consumer الوحيد للـMatch mailbox، أعد التحقق من connection/session binding وSession state وActorId وMatchId والعضوية والصلاحية، ثم نفّذ payload validation وsequence/replay وCore admission. كل قراءة/كتابة لحالة Core المشتركة تحدث هنا فقط. إذا كان Core يحتفظ بـ`CommandAdmissionQueue` داخلية، فلا يلمسها إلا هذا consumer.
10. **Dequeue/handler داخل المالك:** من نفس consumer، نفّذ dequeue وإعادة التحقق من العضوية والسياسة والpayload، ثم handler خادمي. لا تستدعِ handler من callback شبكة أو thread pool مباشرة. client input هو intent وليس نتيجة محسوبة أو تحديثاً مباشراً للصحة/المخزون/التصويت/الاقتصاد.
11. **Tick/lifecycle events:** tick وdisconnect وcleanup وretirement أحداث مالك للمباراة أيضاً؛ تُجدول عبر mailbox نفسه ولا تنفذ بالتوازي مع admission أو handler.

ينشئ Transport `ReceivedAt` من ساعة خادمية monotonic عند الاستقبال، وينشئ Match owner `ServerTick` عند معالجة الأمر. لا يقبل توقيت العميل كمرجع للترتيب أو العدالة.

## 4. Single-writer وMatch mailbox

- كل MatchId له مالك تنفيذ واحد في كل لحظة.
- **كل Core admission يجب أن يحدث داخل mailbox**؛ تمرير الأمر إلى mailbox بعد admission متأخر وغير آمن، لأن authorization/admission تقرأ وتعدل session/roster/queue/sequence state التي ليست thread-safe.
- جميع mutations التي تمس Match/Player/Session/Replay/Ledger المرتبطة بالمباراة تمر عبر تسلسل واحد: ingress admission، dequeue/revalidation، handler، tick، disconnect، cleanup، retirement.
- لا تتداخل admission أو dequeue أو cleanup أو retirement بالتوازي على نطاق الملكية نفسه. callbacks الشبكة تقتصر على framing محدود والتوجيه إلى mailbox.
- لا تمسك mutable Domain state أثناء I/O؛ افصل العمل الخارجي ثم أعد التحقق من version/ownership داخل mailbox قبل تطبيق النتيجة.
- بعد handoff، يجب أن يكون command payload immutable أو مملوكاً حصرياً للـmailbox/handler؛ لا تعدّل `TCommand` بين validation وhandler، ولا تسمح بمراجع mutable خارجية.
- حدود mailbox والرسائل الواردة والصادرة محدودة. امتلاء mailbox ينتج backpressure صريحاً ولا يسمح بنمو غير محدود للذاكرة.
- لا تضف `lock` عشوائياً لإخفاء تعدد المالكين؛ إثبات single-writer من Host هو العقد الأساسي. أي concurrency لاحقة تحتاج تصميماً واختبارات مستقلة.

## 5. Disconnect وcleanup

1. **Stop ingress:** أوقف استقبال رسائل جديدة من الاتصال، واجعل transport route يرفض أي frame لاحق من ConnectionId المفصول.
2. **Serialize detach:** أرسل حدث disconnect إلى Match mailbox ونفّذ `TryDetach` داخل المالك؛ Pending تصبح Closed وAuthenticated تصبح Disconnected. لا تعدّل registry أو Core session state من callback الشبكة.
3. **Per-session drain:** انتظر انتهاء handler الجاري الخاص بالجلسة، ثم دع mailbox يواصل معالجة أعمال بقية اللاعبين. لا تشترط أن يصبح إجمالي `CommandAdmissionQueue` فارغاً؛ يجب أن يكون شرط الانتظار scoped إلى أوامر SessionId المغادرة فقط.
4. **Replay cleanup:** بعد زوال الأوامر المعلقة الخاصة بتلك الجلسة، نفّذ reset/cleanup الخاص بـSessionId عبر Core. إذا رفض Core reset لوجود أوامر تخص الجلسة، أبقها مغلقة وغير قابلة للـingress وأعد المحاولة بعد تقدم queue؛ لا تحتجز cleanup لبقية اللاعبين.
5. **Match queue retirement:** لا تستدعِ `RetireCommandAdmissionQueue` عند خروج لاعب عادي. هذه عملية إنهاء mailbox/queue للمباراة كلها فقط، وتنتظر drain لكل الأعمال المقبولة وتوقف consumer قبل تحرير slot المباراة.
6. **Failure path:** أي timeout أو تعذر drain للجلسة ينتج حالة فشل تشغيلية صريحة مع إبقاء session غير قابلة للأوامر؛ لا تحذفها بصمت ولا تسمح بإعادة استخدام صلاحياتها.

**غير محسوم:** هل reconnect ينشئ SessionId جديداً، وهل يعيد اللاعب إلى نفس Match/Roster/Vote، وما مهلة الاستعادة، وهل يسمح بأكثر من Session نشطة لكل ActorId. هذه قرارات مالك المنتج D-R3 وليست افتراضات تنفيذية.

## 6. ميزانية الموارد

يجب أن تكون الحدود التالية قابلة للضبط ومحدودة ومتحققاً منها عند بدء التشغيل:

- أقصى اتصالات وجلسات Pending/Authenticated إجمالاً.
- أقصى جلسات لكل Match وأقصى Matches نشطة.
- أقصى أوامر معلقة لكل mailbox وإجمالياً.
- أقصى frame bytes قبل/بعد فك الضغط، وأقصى عمق/عدد عناصر serialization.
- أقصى معدل اتصالات ومحاولات مصادقة وأوامر لكل اتصال/Actor/Match.
- أقصى outbound queue لكل اتصال، وسياسة موثقة للعميل البطيء.
- سقف CPU/وقت tick/allocations وحدود timeout للعمليات الخارجية.

لا توجد أرقام إنتاجية معتمدة بعد. تُستخرج القيم من حمل قابل لإعادة الإنتاج؛ سعة Queue واحدة لا تحد موارد الخادم إجمالاً.

## 7. المقاييس والتشغيل

يجب أن يسجل Host مقاييس قابلة للتجميع دون بيانات شخصية غير لازمة:

- active connections/sessions/matches، pending auth count/age، auth failures/rate-limit rejects.
- ingress accepted/rejected حسب السبب، frame-size rejects، queue depth/full count.
- mailbox wait time، handler duration، tick duration وmissed deadlines.
- reconnect attempts/outcomes بعد اعتماد السياسة، cleanup latency، stale binding count.
- outbound queue depth/drops/disconnects، CPU/RSS/GC allocations.
- build SHA وruntime/OS/config fingerprint لكل اختبار حمل.

لا تسجل credentials أو tokens أو raw payloads الحساسة. سجلات اللعب المجهولة وسياسة الاحتفاظ تخضعان لـD7/F-003.

## 8. بوابات التحقق قبل prototype

| البوابة | اختبار القبول |
|---|---|
| Ownership | منع مالكين متزامنين لنفس MatchId؛ كل mutation عبر mailbox واحد |
| Ingress | oversized/compressed payload وinvalid DTO لا تنشئ mutation ولا تستهلك sequence |
| Mailbox ordering | تزامن ingress/tick/disconnect لا ينفذ Core admission خارج owner mailbox |
| Authentication | لا أمر قبل auth؛ انتهاء Pending يغلق binding ويحرر السعة |
| Authorization | تبديل Session/Actor/Match والعضوية المنتهية يرفض داخل mailbox عند admission وعند dequeue |
| Replay | duplicate/reordered/gap/sequence reuse واختبارات reset/retirement بعد drain |
| Payload ownership | تغيير command بعد handoff لا يغير البيانات التي تمت مراجعتها |
| Per-session cleanup | خروج Session A لا ينتظر queue أعمال Session B؛ reset A بعد drain الخاص بها |
| Match retirement | إزالة mailbox للمباراة لا تتم إلا بعد اكتمال handler وdrain لكل الأعمال |
| Disconnect | لا أمر بعد detach؛ لا cleanup قبل انتهاء handler الخاص بالجلسة |
| Backpressure | حدود per-match وglobal؛ لا unbounded accumulation؛ سلوك الامتلاء موثق |
| Isolation | حمل Match لا يغير حالة Match آخر |
| Resilience | process restart لا يدّعي replay/persistence دون مخزن دائم |
| Observability | المقاييس مرتبطة بـSHA والإعدادات دون أسرار |

ابدأ باختبارات in-process deterministic، ثم loopback integration، ثم fault injection (latency/loss/disconnect/reorder)، ثم حمل متعدد المباريات. كل نتيجة مرتبطة بـcommit SHA وبيئة التشغيل.

## 9. القرارات المفتوحة

- D-R3: reconnect/session restoration/multi-session/player vote effects.
- D-R1/R2/R4/R5/R6/R7: الفوز ودورة اللاعب والتصويت والتوازن واقتصاد Spirit وتجربة المعلومات.
- D5a/D5b: Unity/editor، transport، credential provider، serialization/protocol.
- D6: hosting/cloud/orchestration/data residency.
- D-04/F-003: retention/idempotency/persistence وسقف سجل BetrayalLedger.
- D-06: سياسة تعويض tick المتأخر.

أي اختيار من هذه القائمة يحتاج ADR/قرار مالك مستقل. لا تعتمد هذه المواصفة أياً منها ضمنياً.

## 10. ترتيب التنفيذ المقترح

1. إكمال Domain-owning Host composition محلياً ومحايداً للنقل، دون provider SDK ودون Gameplay Handlers غير معتمدة.
2. توصيل Match mailbox وCore gate وDomain aggregate ضمن lifecycle واحد، مع اختبار أن كل Tick وmutation وdisconnect يمر عبر المالك نفسه.
3. تنفيذ Session→Actor binding من مصدر هوية موثوق؛ يبدأ الاختبار بمزوّد test-only ولا يُعلن Authentication إنتاجي.
4. بعد قرارات D-03 وF-001 وD-04 وD-06 وD-07، إضافة command handlers وsnapshot/revision ونتائج idempotency واختبارات failure injection.
5. بناء deterministic in-memory transport/reconnect harness (#33)، ثم قياس النقل end-to-end (#34) بعد وجود adapter فعلي.
6. اختيار Unity/editor وtransport/serialization/hosting في قرارات مستقلة D5a/D5b/D6؛ لا تضف مزوداً إنتاجياً قبل prototype وADR.
7. لا ترفع المشروع إلى Alpha قبل إغلاق D5/D6/D9 والخصوصية والأمن والاختبارات الشاملة.

**الحالة النهائية:** توجد الآن Host identity mapping وCore single-writer gate وServer.Runtime mailbox/transport contracts كلبنات منفصلة؛ لم يكتمل بعد Domain-owning Match Host أو actor loop أو auth provider أو transport provider أو persistence أو ضمان no-half-applied-state.

## 11. التصميم الهندسي المستهدف لـMatch Host

### 11.1 شكل التركيب

يوجد **Match Host واحد لكل MatchId**. هو مالك المراجع القابلة للتعديل، وليس مجرد facade يمرر الاستدعاءات:

- `Domain.Match`: مصدر الحقيقة الوحيد لقواعد اللعب وحالة اللاعب والمباراة.
- `CoreComposition`: نطاق Core للمباراة، ويعطي نسخة `MatchExecutionGate` واحدة مشتركة.
- `IdentityMappingRegistry`: ترجمة Core MatchId/ActorId إلى Domain Guid وفق D2 Option A.
- `SessionRegistry` و`ConnectionSessionRegistry`: دورة حياة الجلسة والاتصال في Core.
- `MatchMailbox<MatchWorkItem>`: طابور الرسائل المحدود الذي يحدد ترتيب Tick وingress وdisconnect وretirement.
- `IMatchClock`: ساعة monotonic واحدة للمباراة؛ في الاختبارات تستخدم `ManualClock`.
- Host-owned session/actor binding: سجل مستقل يربط SessionId الموثق بـActorId داخل Match scope. هذا الجزء **غير منفذ**.

كل هذه المراجع تبقى خاصة داخل كائن Host. لا يعاد `Domain.Match` أو `Player` أو المجموعات القابلة للتعديل إلى Transport أو UI أو caller خارجي.

### 11.2 مخطط الاعتماد

```mermaid
flowchart LR
    Client[Untrusted Client] --> Adapter[ITransportAdapter contract]
    Adapter --> Ingress[Host ingress and identity boundary]
    Ingress --> Mailbox[Bounded MatchMailbox]
    Mailbox --> Owner[Match Host single consumer]
    Owner --> Gate[Core MatchExecutionGate]
    Owner --> Core[CoreComposition and session/admission state]
    Owner --> Domain[Domain Match aggregate]
    Owner --> Mapping[IdentityMappingRegistry]
    Owner --> Binding[Session to Actor binding]
    Adapter -. no direct state access .-> Domain
```

هذا مخطط target. `ITransportAdapter` عقد فقط؛ لا يوجد provider فعلي. كما أن Host لا يربط حالياً `MatchMailbox` أو `MatchExecutionGate` بـDomain Match.

### 11.3 ملكية التنفيذ وترتيب الرسائل

- `MatchMailbox` هو **المنظم FIFO الخارجي الوحيد** لكل الرسائل التي قد تغير Match: أمر وارد، Tick، disconnect، انتهاء مهلة، teardown.
- يبدأ consumer واحد فقط لكل mailbox؛ لا ينفذ callback الشبكة Core admission أو Domain mutation.
- داخل consumer، ينفذ Host admission/revalidation ثم handler على نفس `MatchExecutionGate` الذي يستخدمه Tick. الـgate دفاع إضافي ضد أي مسار يتجاوز mailbox، وليس بديلاً عن mailbox.
- لا تستدعِ `TryAdmit` من thread النقل. كل عمليات Core التي تقرأ/تغير Session/roster/sequence/queue state تنفذ من owner consumer.
- إذا استُخدمت `CommandAdmissionQueue` الحالية، فهي staging داخلي لتسلسل/إعادة تحقق Core، وليست طابوراً مستقلاً لتأجيل التنفيذ: ينجز owner admission ثم dequeue/handler داخل نفس turn. لا يسمح بمنتجين مستقلين أو بترك أوامر Core pending بلا pump.
- يجب أن تبقى حدود mailbox وCore queue وglobal pending-command budget متسقة. امتلاء أي حد يرجع backpressure صريحاً؛ لا يسقط الأمر بصمت ولا يستهلك sequence قبل نجاح admission.
- `Conflict` من gate أثناء عمل consumer يعني خرق single-writer invariant أو وجود مسار bypass؛ يسجل كخلل داخلي fail-closed ولا يعالج بإعادة محاولة عشوائية.

### 11.4 ingress والمصادقة

1. Transport يفرض frame-size limit ويصدر ConnectionId خادمياً فريداً، ثم يمرر نسخة immutable من frame.
2. Host يربط ConnectionId بجلسة Pending ضمن السعات المحددة؛ لا يقبل ConnectionId أو MatchId أو ActorId من payload.
3. Credential validation تنفذ في Host/Identity Adapter مستقبلي؛ Core `TryAuthenticate` لا يتحقق من credentials، بل يثق في ActorId الذي يمرره Host.
4. بعد نجاح التحقق فقط، يربط Host SessionId بـActorId، ثم يحل ActorId إلى Domain Player Guid عبر D2 registry.
5. يحدد Host MatchId من binding خادمي موثوق. لا يختار العميل المباراة ولا اللاعب المصدر.
6. Frame callback ينسخ/يوجه الرسالة إلى mailbox؛ فك serialization وحدود decoded payload تتم قبل إنشاء command DTO وبميزانية CPU/bytes محدودة.
7. بعد موافقة F-001 فقط، تنشأ DTOs وauthorization policies وhandlers للأوامر الحساسة. لا توجد حالياً أوامر Gameplay معتمدة تسمح بملء هذا المسار إنتاجياً.

### 11.5 تعارض مصدر الحقيقة بين Domain وCore

هذه فجوة تصميمية يجب حلها قبل توصيل gameplay authorization:

- Domain `Player` يملك Vitality وPlayerState الفعليين لقواعد اللعبة.
- Core `VitalityAccount` يملك نموذجاً منفصلاً من `uint` و`PlayerLifecycleState`.
- `MatchPlayerRegistry` الحالي يخزن `IVitalityAccount`، ومسارا admission/authorization يستخدمان حالة الحساب للتحقق من العضوية/Alive.
- لا يوجد عقد تحويل معتمد بين Domain `double` وCore `uint` أو بين Lifecycle enums؛ إنشاء Core VitalityAccount مرآةً لكل Domain Player قد يصنع حالتي حقيقة تتباعدان.

**التوصية المعمارية المقترحة:** إبقاء Domain Match المصدر الوحيد لحالة Gameplay، وفصل عضوية Actor في Core عن Vitality/Lifecycle. يلزم تصميم contract عضوية مستقل (مثلاً `IMatchActorMembership` لا يعيد `IVitalityAccount`)؛ وتبقى قرارات Alive/Spirit/Eliminated داخل Host policy تقرأ Domain Player بعد حل الهوية، تحت نفس owner/gate. لا تنفذ هذا الفصل أو تغير Core API قبل ADR/موافقة مالك ومراجعة توافق.

### 11.6 عقد الزمن

- Host وحده يقرأ monotonic clock؛ لا wall-clock ولا client timestamp لتقدم المحاكاة.
- `IMatchClock.NowSeconds` هو الزمن الذي يراه Domain. لا تفترض أن `ServerTick` في Core يساوي ثانية أو يطابقه واحداً لواحد.
- Tick رسالة داخل mailbox، لا callback مباشر إلى `Match.Tick`.
- يحدد D-06 لاحقاً tick cadence وmaximum delta وcatch-up/backlog policy. حتى ذلك الحين لا تضف skip/replay/catch-up جديداً ولا تعتبر Tick كبيراً مكافئاً لسلسلة Ticks صغيرة.
- اختبار Host يستخدم ManualClock وتقدمات زمنية صريحة قابلة للتكرار.

### 11.7 commit والذرية وState Revision

`MatchExecutionGate` يمنع التداخل لكنه **لا يوفر rollback**. لذلك يلتزم التنفيذ المرحلي بما يلي:

1. Decode/validate/authenticate قبل لمس Domain.
2. إعادة التحقق من session/match/membership/phase داخل owner turn وقبل mutation.
3. رفض الطلب قبل mutation. مسار `TryTransferWithoutRejectionEvents` يثبت هذا النمط للتحويل فقط؛ لا يعمم على بقية العمليات.
4. لا يعلن Host نجاحاً ولا ينشر event خارجيّاً قبل عودة Domain operation بنتيجة نجاح.
5. بعد نجاح mutation فقط، يزيد Host revision محلياً مرة واحدة وينشئ immutable result/projection. تعريف revision لا يحل مشكلة exception بعد mutation ولا يساوي EventSequenceId.
6. إذا رمى handler استثناء بعد بدء mutation، لا يدعي Host rollback. يدخل match runtime حالة Faulted، يوقف الأوامر الجديدة، يحفظ التشخيص الداخلي، ولا ينشر نجاحاً. يلزم قرار/تصميم إضافي لاستعادة المباراة أو إسقاطها.
7. لا يعلن no-half-applied-state حتى توجد عملية Domain ذات commit آمن أو staged state/rollback contract واختبارات failure injection لكل mutation path.

### 11.8 إسقاط الحالة والقراءات

- لا يخرج aggregate أو collection mutable من Host.
- لا يبنى canonical snapshot قبل حسم D-03: live view أم immutable copy، طريقة fixture/setup، وdeprecation/breaking-change policy.
- بعد اعتماد projection، تكون القراءة DTO immutable ومحددة الحقول ومناسبة للمستلم؛ لا تسرب بيانات لاعب/مباراة غير مصرح بها.
- StateRevision وDomain Event order وCore EventSequenceId مفاهيم مختلفة حتى يصدر عقد يربطها؛ لا توحّدها ضمنياً.

## 12. مصفوفة المكونات والتنفيذ

| المكوّن | موقعه الحالي | الحالة | مسؤولية التكامل التالية |
|---|---|---|---|
| Domain aggregate | `src/CostOfStaying.Domain` | IMPLEMENTED | يبقى gameplay authority؛ يلزم encapsulation وsafe operation contracts |
| Core composition/gate | `src/CostOfStaying.Core` | IMPLEMENTED | نفس gate لكل Tick/handler؛ لا rollback |
| Identity mapping | `src/CostOfStaying.Host/IdentityMappingRegistry.cs` | IMPLEMENTED / D2 APPROVED | أضف session→actor binding موثوقاً |
| Host match owner | `src/CostOfStaying.Host` | NOT IMPLEMENTED | MatchRuntime lifecycle + private aggregate ownership |
| Server mailbox | `src/CostOfStaying.Server.Runtime` | IMPLEMENTED PRIMITIVE | وصله بمالك المباراة؛ لا duplicate owner/registry |
| Transport adapter | `ITransportAdapter` | CONTRACT ONLY | provider spike وadapter contract tests |
| Credential provider | لا يوجد | NOT IMPLEMENTED | D5b/قرار أمن وخصوصية |
| Gameplay handlers | لا يوجد معتمد | BLOCKED BY F-001 | موافقة catalog ثم typed handlers |
| Session→Actor binding | لا يوجد | NOT IMPLEMENTED | Host-owned mapping بعد credential validation |
| Snapshot/revision/commit | لا يوجد عقد كامل | OPEN DESIGN | D-03 + mutation atomicity + failure tests |
| Persistence/recovery | لا يوجد | OPEN / NOT APPROVED | D-04/F-003 + D6/data architecture |

## 13. خطة شرائح تنفيذ قابلة للمراجعة

| الشريحة | نطاقها | ما يسمح بالبدء | معيار الخروج |
|---|---|---|---|
| H0 — Host composition skeleton | MatchRuntime يملك Domain Match وCoreComposition وidentity mapping وmailbox private؛ لا Gameplay DTOs | D2 Option A (متحقق)؛ لا حاجة لاختيار provider | match-scoped lifecycle، منع duplicate MatchId، teardown مرتب، واختبارات ownership/isolation |
| H1 — serialized owner loop | consumer واحد يمرر Tick/lifecycle/messages عبر gate نفسها | لا اختيار catch-up؛ يظل Tick test-driven فقط حتى D-06 | FIFO deterministic، لا mutation خارج owner، gate conflict يعتبر invariant fault |
| H2 — trusted session binding | Connection→Session→Actor→Domain Player | credential interface تجريدي ومصدر Actor موثوق؛ D-R3 reconnect يبقى خارج النطاق | forged/stale/cross-match binding fail-closed؛ لا reconnect policy |
| H3 — Domain safety/projections | D-03 encapsulation، read-only DTOs، test builder، canonical snapshot | قرار D-03 وخطة توافق API | لا collection mutable تتسرب؛ snapshots مستقرة؛ اختبار no mutation on reject |
| H4 — command contract/handlers | typed intents + policies + Domain operations | موافقة F-001 وقرارات D-R2/D-R4/D-R6 ذات الصلة | validate-before-mutate، auth at dequeue، replay semantics محددة |
| H5 — failure/commit semantics | revision/result/event publication and exception strategy | D-04/F-003 وD-07 وقرار commit strategy | fault injection يثبت atomicity ضمن نطاق معلن؛ وإلا يبقى no-half-applied-state غير محقق |
| H6 — deterministic transport harness | loss/reorder/duplicate/disconnect/reconnect harness | H0–H5 بالحد الأدنى، مع فصل سياسة reconnect | اختبارات #33 حتمية؛ لا network provider |
| H7 — benchmark/provider decision | loopback/real adapter measurements | H6 + D5b provider decision | #34 artifacts قابلة للتكرار وADR نقل/تأجيل |

**البدء الموصى به:** H0 ثم H1 بعمليات lifecycle وTick الاختبارية فقط؛ لا gameplay handlers ولا reconnect أو persistence أو catch-up policy.

## 14. معايير القبول المعمارية

- MatchId واحد يقابله HostedMatch واحد، وDomain Match واحد، وCoreComposition واحد، وGate واحد، وMailbox واحد.
- لا يمكن لأي public API في Host إرجاع مرجع Domain mutable.
- كل رسالة تؤثر في Match تدخل mailbox owner نفسه؛ جميع Core admission/dequeue/cleanup وDomain mutation/Tick تتم داخل consumer.
- كل command يحمل server-resolved SessionId/ActorId/MatchId؛ لا تُقبل هويات أو timestamps أو نتائج محسوبة من العميل.
- Match mailbox وCore queue والـglobal budget محدودة، ولها backpressure وmetrics.
- لا توجد مزامنة صامتة بين Core VitalityAccount وDomain Player.
- رفض الأمر لا يغير Domain state أو events أو revision في المسار الذي يعلن هذا الضمان؛ لا تعميم قبل اختبارات كل handler.
- أي exception بعد mutation يوقف runtime ويمنع إعلان النجاح ما لم يوجد commit/rollback contract مثبت.
- لا Persistence/Recovery claim دون store adapter وrestart tests.
- لا Transport/Authentication/Unity/Android production claim دون provider/build واختبارات فعلية.

## 15. القرارات التي لا يحسمها هذا التصميم

D-03 collection encapsulation/API compatibility؛ D-04/F-003 retention/idempotency؛ D-06 delayed Tick policy؛ D-07 time/state/event contract؛ D-R1..R7 product rules؛ F-001 gameplay command catalog؛ D-R3 reconnect/multi-session; D5a Unity/editor؛ D5b transport/serialization/credential provider؛ D6 hosting/data residency؛ D9 pre-production exit. هذا التصميم لا يغلق أياً منها ولا يختار مزوداً أو أرقام توازن.

## 16. سجل التغيير

- 2026-12-06: تحويل هذه الوثيقة من مواصفة Host مستقبلية عامة إلى خط أساس مطابق لـmain وتصميم تكامل مرحلي مبني على Host identity mapping وCore gate وServer.Runtime primitives. لا تغيير مصدر أو قواعد لعب في هذا التحديث.
