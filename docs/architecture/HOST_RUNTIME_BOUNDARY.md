# عقد حدّ تشغيل الخادم — خط أساس التنفيذ وتصميم التكامل

> **حالة التنفيذ على main قبل PR #197 عند SHA `62ddf142ba6369ae35d4e44138979ffd6ff6f9de` (2026-12-26):** يملك `TrustedMatchRuntime` الأولي `Domain.Match` داخلياً ويمرر إضافة اللاعب وبدء المباراة وTick وعمليات Actor عبر `MatchMailbox` محدود السعة بمستهلك واحد. يعيد مسار Actor التحقق من عضوية Core وربط الهوية ووجود لاعب Domain داخل الدور المتسلسل. يحجز Runtime موارد المباراة والطابور عند توفر الميزانية. اكتمل harness النقل الحتمي المتصل بـHost في PR #175، واكتمل benchmark محدود مع artifact وسجل قرار في PR #176؛ لا يختار أي منهما مزود نقل إنتاجياً.
>
> هذا لا يساوي Host إنتاجياً أو اكتمال #66: `TryExecuteForActor<T>` ما زال يقبل delegate عاماً بدلاً من كتالوج handlers typed؛ وفشل غير متوقع يؤدي إلى fail-stop وتنظيف الموارد، لا rollback أو atomic mutation. لا يوجد بعد transport/session authentication integration أو reconnect أو persistence/recovery أو **تكامل Host مكتمل** لإسقاط Domain إلى Snapshot مع مالك Revision ودلالات commit. توضيح مهم: توجد بالفعل عقود Core أولية (`IMatchGameplayProjection`, `IMatchRosterSnapshotBuilder`, `MatchRosterSnapshot`) و`MatchRosterSnapshotBuilder` factory داخل `CoreComposition`؛ لكنها لا توفر بمفردها إسقاط Domain من Host ولا تحدد من يملك/يزيد `StateRevision`.

## التنفيذ المدمج جزئياً على main

- Runtime ينشئ Domain.Match ويمتلكه داخلياً؛ لا يعيد مرجع Aggregate إلى المستهلكين.
- يمتلك MatchMailbox محدود السعة ويشغّل مستهلكاً واحداً فقط.
- تمر إضافة اللاعب وبدء المباراة وTick وعمليات Actor الموثوقة عبر الطابور نفسه.
- يعيد فحص عضوية Core وربط ActorId بهوية Domain Player ووجود اللاعب داخل Domain أثناء التنفيذ المتسلسل.
- **ملكية العضوية — مُعالجة في PR #188 (2026-12-21):** يطلب `TrustedMatchRuntime` الآن سجل `MatchPlayerRegistry` القياسي من `CoreComposition` ويحصل على `IMatchMembershipOwner` حصري قبل بدء التنفيذ. أثناء امتلاك Runtime للسجل، تفشل استدعاءات `Register` و`Remove` العامة عبر أي alias بنتيجة `Unauthorized`؛ وتتم الإضافة والتعويض والتنظيف من خلال capability داخل Host. اختبارات Core وHost تغطي الحيازة المكررة والسجل غير الفارغ ومنع الكتابة عبر alias واستعادة الكتابة بعد إيقاف Runtime. هذا يغلق مسار التعديل الخارجي لعضوية هذا السجل، لكنه لا يثبت بعد أن كل `IdentityMappingRegistry` أو كل دورة حياة Session/Core تمر بالـowner loop نفسه.
- **ملكية خرائط الهوية — مُعالجة في PR #189 (2026-12-21):** دمج حجزاً حصرياً لزوج Core `MatchId` وDomain `Guid` ومنع alias writes على النطاق المملوك من `IdentityMappingRegistry` عبر `TrustedMatchRuntime`. تبقى النطاقات غير المملوكة قابلة للتعديل، ولا يثبت ذلك session→actor binding أو atomicity عامة.
- يحجز مورد المباراة النشطة من ServerResourceBudget وميزانية الأوامر المعلقة عند تمرير المورد.
- أي استثناء غير متوقع يوقف Runtime بحالة Faulted؛ تتلقى العملية النشطة استثناءها وتُهمل العمليات المقبولة المنتظرة. هذا Fail-stop وليس Rollback أو Atomic Mutation.
- اختبارات `TrustedMatchRuntimeAtomicityTests` تغطي رفضاً قبل التغيير دون اختلاف في الحالة/الأحداث، كما تغطي fault بعد نجاح `Match.TryTransfer`: لا يُعلن نجاح العملية وتُوقف المباراة وتُهمل الأعمال اللاحقة. الاختبار يثبت **fail-stop بعد mutation** ولا يثبت rollback؛ وقد تبقى آثار التغيير داخل aggregate المعطوب. لذلك لا يوجد ضمان `no-half-applied-state` عاماً لكل Host delegate.
- عند انتهاء المستهلك أو تعطله، تُنظف العضوية وربط الهوية وحصة المباراة النشطة.

ما زال غير مكتمل: مدير مركزي متعدد المباريات، session→actor binding من مصدر مصادقة موثوق، transport provider، reconnect، Host Domain projection adapter وربطه بـCore snapshot builder مع ملكية revision/commit، كتالوج الأوامر ومعالجات Gameplay typed، idempotency دائم، mutation ذرية/مرحلية، persistence/recovery، وقياسات سعة end-to-end. delegates العمليات الحالية مخصصة لكود Host موثوق ولا يجوز بناؤها من مدخلات العميل.

**الحالة:** `PARTIAL IMPLEMENTATION + INTEGRATION DESIGN` — تصف اللبنات المدمجة في `main` وحدودها؛ ليست ADR مستقلاً ولا تعني وجود خادم إنتاجي.
**النطاق:** مسؤوليات Host/Application/Transport حول مكتبات Domain وCore الحالية دون اختيار مزود هوية أو نقل أو استضافة.

## 1. خط الأساس المثبت على main

خط الأساس الذي روجعت عليه هذه الوثيقة قبل PR #197: `main@62ddf142ba6369ae35d4e44138979ffd6ff6f9de` (2026-12-26).

| المشروع/المكوّن | ما هو موجود فعلاً | ما لا يثبته |
|---|---|---|
| `CostOfStaying.Domain` | `Match` و`Player` وقواعد اللعبة الحالية، و`IMatchClock` مع `MonotonicClock` و`ManualClock`؛ مجموعات Domain العامة الخمس مغلفة للقراءة فقط بعد PR #106 | لا transport أو authentication أو persistence أو thread safety؛ لا يعني encapsulation أن كل Domain operations أصبحت atomic |
| `CostOfStaying.Core` | `CoreComposition` لكل Match scope، جلسات وتسلسل وadmission/authorization، ونسخة مشتركة من `MatchExecutionGate`؛ أزال PR #121 تخزين/واجهة VitalityAccount القديمة من سجل العضوية ومصنع CoreComposition | الـgate ليس FIFO ولا transaction ولا rollback، ولا يحمي استدعاءً يتجاوز النسخة المشتركة |
| `CostOfStaying.Host` | مشروع `net10.0` يراجع Core وDomain؛ `IdentityMappingRegistry` و`TrustedMatchRuntime` يملكان mapping وDomain.Match داخل runtime مع mailbox single-consumer | التنفيذ process-local؛ لا session→actor authentication pipeline أو typed gameplay catalog أو atomic mutation أو persistence/recovery |
| `CostOfStaying.Server.Runtime` | `MatchMailbox<T>` bounded FIFO بمستهلك واحد، `MatchMailboxRegistry`، resource budgets، ingress limits، rate limiter، telemetry، وعقد `ITransportAdapter` | يستهلكه TrustedMatchRuntime داخلياً؛ لا يوجد مزود نقل فعلي أو socket implementation أو reconnect flow |
| الاختبارات | NUnit لخطوط Domain/Core/Host/Server.Runtime، واختبارات transport حتمية داخل الذاكرة | لا تثبت شبكة فعلية أو reconnect إنتاجياً أو حمل end-to-end |

### قرارات وحدود نافذة

- D2 وD-07 **معتمدان** عبر ADR-101 (ACCEPTED 2026-12-07): Option A للهوية، Domain double كمصدر Vitality، Domain-owned lifecycle، Host monotonic clock مع adapter إلى ServerTick، فصل RequestId عن CommandSequenceId، وترتيب الأحداث canonical داخل Domain. لا يعني الاعتماد أن persistence/replay أو كل API adapters قد نُفذت.
- Core وDomain يبقيان مستقلين؛ Host هو طبقة التركيب التي تعتمد عليهما. لا تضف ProjectReference من Domain إلى Core أو العكس.
- `MatchExecutionGate` يرفض الدخول المتزامن/reentrant ويبلغ `ExecutionFaulted` بعد تحرير الحارس. لا يقدم انتظار FIFO أو إعادة محاولة أو rollback.
- `MatchMailbox<T>` primitive bounded FIFO يستهلكه `TrustedMatchRuntime` لبعض مسارات AddPlayer/Start/Tick/Actor. لا تفترض أن كل مسارات lifecycle أو كل أوامر Gameplay typed تمر به حتى استكمال التكامل.
- `SessionLifecycle` لا يعيد تفعيل Session بحالة `Disconnected`; سياسة reconnect واستعادة roster والتصويت ما زالت قرار منتج D-R3.
- لا يوجد Credential Provider أو Network Transport Provider أو Persistence Adapter أو Dedicated Server منشور.
- D-03 **DECIDED_IMPLEMENTED** عبر ADR-105 وPR #106: مجموعات Domain العامة الخمس أصبحت واجهات قراءة فقط أو استعلاماً. يوجد أساس Core immutable snapshot/builder؛ يبقى تنفيذ Domain projection في Host وربطه بالـbuilder وامتلاك Revision/commit عملاً تنفيذياً منفصلاً. لا تنشئ DTO أو builder موازياً في Host/Core.
- F-001 كتالوج أوامر Gameplay ما زال بانتظار موافقة مالك المنتج؛ لا تنشئ DTOs أو Policies أو Handlers فعلية للأوامر الحساسة قبله.
- D-04/F-003 للاحتفاظ وIdempotency ما زالت بوابة مفتوحة. D-06 **CLOSED_DECIDED** عبر ADR-106 (skip semantics)، وD2/D-07 مغلقتان عبر ADR-101. كتالوج F-001 وقرارات المنتج D-R1..D-R7 وD-R3 reconnect ما زالت منفصلة.

هذه الوثيقة تميّز بين التنفيذ الجزئي والتكامل المقترح. لا تدّعي وجود خادم متصل أو اكتمال معايير #66.

## مبدأ ملكية الحالة — ADR-101 ACCEPTED في 2026-12-07

اعتمد ADR-101 أن `Domain.Match` هو المصدر الوحيد لحالة اللعب، بما فيها Vitality وLifecycle؛ وأن `Core` يملك الجلسات والعضوية التقنية والتسلسل والقبول التقني، دون أن يستنتج أهلية Gameplay من `IVitalityAccount`؛ وأن `Host` يربط الهوية التقنية بـDomain وينفذ قرارات اللعب داخل دور متسلسل. يظل التنفيذ المرحلي محكوماً بشروط §4 في [DOMAIN_CORE.md](DOMAIN_CORE.md)، ولا يجيز الاعتماد نقل API أو حذف توافق قائم دون اختبارات. يشرح [التصميم الهندسي الشامل](MATCH_HOST_ENGINEERING_BLUEPRINT.md) خطة H0–H7 والفجوات التنفيذية.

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
- D-06: مغلق بقرار ADR-106؛ تبقى قيم الزمن والـtick interval النهائية خاضعة لقرارات اللعب والاختبار البشري.

أي اختيار من هذه القائمة يحتاج ADR/قرار مالك مستقل. لا تعتمد هذه المواصفة أياً منها ضمنياً؛ D2/D-07/D-03/D-06 لم تعد ضمن القرارات المفتوحة. دُمج PR #122 في 2026-12-16 لإضافة حد إشارة `maximumFrameDeltaSignalSeconds` والتحقق منه؛ وهو لا يحد الزمن الفعلي المقروء من الساعة. ودُمج PR #125 في التاريخ نفسه لمواءمة تنفيذ Collapse مع دلالات skip المعتمدة في ADR-106. لا يغير أي منهما قرار مزود النقل أو سياسة reconnect.

## 10. ترتيب التنفيذ المقترح — من baseline الجزئي إلى التكامل الكامل

1. استكمال lifecycle ومدير multi-match فوق `TrustedMatchRuntime` الأولي المدمج؛ لا provider SDK ولا Gameplay Handlers غير معتمدة.
2. توسيع تكامل mailbox الحالي ليشمل كل ingress/tick/disconnect/retirement، وتحديد علاقة Core queue/gate بالـowner مع اختبارات ordering وbypass.
3. تنفيذ Session→Actor binding من مصدر هوية موثوق؛ يبدأ الاختبار بمزوّد test-only ولا يُعلن Authentication إنتاجي.
4. بعد F-001-B وD-04/F-003، إضافة typed command handlers وsnapshot/revision ونتائج idempotency واختبارات failure injection. قرارات D-03 وD-06 وD2/D-07 محسومة بالفعل.
5. اكتمل harness النقل الحتمي المتصل بـTrustedMatchRuntime في PR #175 (إغلاق #33)، واكتمل benchmark محدود مع CI evidence artifact وسجل قرار في PR #176 (إغلاق #34). يبقى اختيار adapter/provider قراراً مفتوحاً في #30 وD5b، ولا تثبت أرقام in-memory أداء مزود إنتاجي.
6. اختيار Unity/editor وtransport/serialization/hosting في قرارات مستقلة D5a/D5b/D6؛ لا تضف مزوداً إنتاجياً قبل prototype وADR.
7. لا ترفع المشروع إلى Alpha قبل إغلاق D5/D6/D9 والخصوصية والأمن والاختبارات الشاملة.

**الحالة الحالية:** يوجد Domain-owning `TrustedMatchRuntime` أولي وactor mailbox single-consumer لمسارات محددة. لا يكتمل بعد typed command catalog أو session authentication pipeline أو atomic mutation/rollback أو reconnect أو transport provider أو persistence/recovery أو multi-match manager. لا يُعلن ضمان no-half-applied-state.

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

هذا مخطط target وليس وصفاً كاملاً للتنفيذ. `TrustedMatchRuntime` يربط `MatchMailbox` المحدود بـDomain.Match لمسارات AddPlayer/Start/Tick/Actor فقط. أما `ITransportAdapter` فهو عقد دون provider فعلي، و`MatchExecutionGate` يظل primitive منفصلاً في Core وليس جزءاً من transaction أو rollback موصولاً بالـDomain runtime.

### 11.3 ملكية التنفيذ وترتيب الرسائل

- **التصميم المستهدف:** يكون `MatchMailbox` المنظم FIFO الوحيد لكل الرسائل التي قد تغير Match: أمر وارد، Tick، disconnect، انتهاء مهلة، teardown. التنفيذ الحالي يمرر AddPlayer/Start/Tick/Actor operations فقط عبره.
- يبدأ consumer واحد فقط لكل mailbox؛ لا ينفذ callback الشبكة Core admission أو Domain mutation مباشرة.
- في التصميم المستهدف، ينفذ owner admission/revalidation ثم handler داخل نفس serialized turn. `MatchExecutionGate` primitive منفصل حالياً؛ لا تدّعِ أنه يشارك بالفعل مع Domain Tick أو mutation في `TrustedMatchRuntime`.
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

### 11.5 حد ملكية Vitality وLifecycle بين Domain وCore

القرار المعتمد لا يسمح بوجود مصدرين لحالة اللعب:

- Domain `Match/Player` هو المصدر الوحيد لقيم Vitality (`double`) وحالة اللاعب الفعلية.
- Core لا يملك حساب Vitality مستقلاً ولا يقرر أهلية Gameplay. أزال PR #121 واجهة/مخزن `IVitalityAccount` من سجل العضوية ومصنع `CoreComposition`.
- ADR-112/ADR-113 أبقيا `PlayerGameplayState` و`PlayerLifecycleState` و`IMatchGameplayProjection` كعقود عرض قيمية للقراءة فقط؛ لا تمثل هذه العقود مخزناً canonical ولا تسمح لـCore بتعديل Domain.
- عقد العرض الحالي يستخدم `uint` لـ`CurrentVitality` و`MaximumVitality`، بينما Domain يستخدم `double`. لم يُعثر في ADRs أو المصدر أو الاختبارات على تحويل معتمد يحدد الدقة أو التقريب أو overflow أو كيفية تمثيل maximum. لذلك لا يجوز cast/round صامت، ولا تغيير أنواع العقد الحي دون مراجعة توافق وقرار مستقل وفق `DOMAIN_CORE.md §4`. إسقاط Vitality إلى snapshot يظل محجوباً حتى حسم هذا العقد.
- Domain `PlayerState` يحتوي `Connecting/Alive/Dead/Spirit/Disconnected/Spectating`؛ المسار النشط عند الصفر هو `Alive → Spirit`. Core `PlayerLifecycleState` يحتوي فقط `Alive/Spirit/Eliminated`. يوجد تعارض نصي في توصية ADR-101 §ب3 التي تذكر `Dead → Dead` رغم عدم وجود `Dead` في enum Core. لا تضف حالة أو تحوّل `Dead` إلى `Eliminated` أو `Spirit` دون توضيح معتمد. الإسقاط الأولي الممكن من أدلة التنفيذ يقتصر على `Alive → Alive` و`Spirit → Spirit`، مع رفض الحالات الأخرى fail-closed.
- لا تستخدم قيم Core للعرض كمدخل لتفويض Gameplay أو قواعد الأهلية. مسارات admission/authorization تعتمد `IMatchMembershipRegistry` ولا تتضمن Vitality/Lifecycle/Gameplay phase في authorization context.

**الحالة المعمارية:** عقود Core الحالية KEEP وفق ADR-113؛ لا يوجد Host Domain projection adapter. يظل بناء adapter متوقفاً على عقد تحويل Vitality وتوضيح lifecycle mapping، إضافة إلى ملكية Revision/commit semantics.

### 11.6 عقد الزمن

- Host وحده يقرأ monotonic clock؛ لا wall-clock ولا client timestamp لتقدم المحاكاة.
- `IMatchClock.NowSeconds` هو الزمن الذي يراه Domain. لا تفترض أن `ServerTick` في Core يساوي ثانية أو يطابقه واحداً لواحد.
- Tick رسالة داخل mailbox، لا callback مباشر إلى `Match.Tick`.
- ADR-106 حسم D-06 باعتماد skip semantics: لا replay لكل interval فائت، وتطبق Collapse واحدة بحد أقصى لكل لاعب حي في Tick ثم تعاد الجدولة من الوقت الحالي. لا تضف catch-up/replay يغير هذه الدلالة. يبقى ضبط `tickInterval` وحد إشارة `maximumFrameDeltaSignalSeconds` ومحاذاة الساعة واختبارات jitter/pause مطلوباً؛ PR #122 يضيف التحقق من الإشارة فقط، وPR #125 يصلح تطبيق skip في Domain.
- اختبار Host يستخدم ManualClock وتقدمات زمنية صريحة قابلة للتكرار.

### 11.7 commit والذرية وState Revision

`MatchExecutionGate` يمنع التداخل لكنه **لا يوفر rollback**. لذلك يلتزم التنفيذ المرحلي بما يلي:

1. Decode/validate/authenticate قبل لمس Domain.
2. إعادة التحقق من session/match/membership/phase داخل owner turn وقبل mutation.
3. رفض الطلب قبل mutation. مسار `TryTransferWithoutRejectionEvents` يثبت هذا النمط للتحويل فقط؛ لا يعمم على بقية العمليات.
4. لا يعلن Host نجاحاً ولا ينشر event خارجيّاً قبل عودة Domain operation بنتيجة نجاح.
5. أضاف Domain الآن `Match.AggregateChangeVersion` كمؤشر تغيّر رتيب، وليس كـHost `StateRevision` ولا كعدد commits. يزداد قبل mutations في roster/lifecycle/transfer/vote/collapse/endgame وعمليات Echo/Hint، كما يزداد عند إضافة Domain Event. `VitalityAdvancer` يبلغ Match قبل كل تغيير فعلي في Vitality أو مدة/وجود Debuff؛ لذلك يلتقط التغير المستمر الذي لا يصاحبه Event. كما تُسجّل تغييرات `_simulationCursorSeconds` و`_simulationCatchUpPending` عبر setters داخل Match؛ فتقدم محرك المحاكاة وحالة catch-up جزء من حالة التنفيذ المؤثرة في admission/recovery حتى عندما لا يتغير Vitality ولا يصدر Event. كما أن `CollapseScheduler.RescheduleCollapses` يرفع المؤشر قبل أول تعديل فعلي لجدول أي لاعب، ولا يرفعه إذا لم تتغير الجداول؛ فلا يعتمد هذا المسار على أن مستدعيه سبق أن رفع المؤشر. قد يزيد المؤشر أكثر من مرة في mailbox operation واحدة؛ على Host مقارنة القيمة قبل/بعد فقط، ثم رفع StateRevision مرة واحدة عند اختلافها وفق عقد commit المعتمد. Event-only rejection يرفع المؤشر فقط عندما يُسجل `TransferRejected` في Events؛ الرفض الصامت لا يغيره. المؤشر لا يوفر rollback ولا يجعل الاستثناء بعد mutation آمناً. اختبارات `AggregateChangeVersionTests` تغطي الآن 11 حالة مركزة تشمل roster/start وTick/دقة Vitality وDebuff وSimulation cursor وCollapse application/rescheduling ونجاح/رفض Transfer وعمليات Spirit والتصويت والنهاية الجماعية؛ وتظل هذه اختبارات Domain وليست إثباتاً لالتزام Host revision أو atomic rollback.
6. بعد اعتماد هذا المؤشر، يقارن Host قيمته قبل/بعد كل عمل متسلسل؛ يرفع Host-owned revision مرة واحدة فقط عند تحقق commit وفق العقد، ولا يرفعها لقراءة أو no-op. يظل Revision مختلفاً عن ServerTick وDomain event order وCore EventSequenceId. Overflow يجب أن يفشل مغلقاً قبل نشر snapshot.
7. إذا رمى handler استثناء بعد بدء mutation، لا يدعي Host rollback. يدخل match runtime حالة Faulted، يوقف الأوامر الجديدة، ولا ينشر نجاحاً أو snapshot جديداً؛ وقد تبقى آثار جزئية داخل aggregate المعطوب. يلزم قرار/تصميم إضافي لاستعادة المباراة أو إسقاطها.
8. لا يعلن no-half-applied-state حتى توجد عملية Domain ذات commit آمن أو staged state/rollback contract واختبارات failure injection لكل mutation path.

### 11.8 إسقاط الحالة والقراءات

- لا يخرج aggregate أو collection mutable من Host.
- D-03 حسم تغليف مجموعات Domain العامة بواجهات قراءة فقط. توجد عقود Core immutable roster snapshot وbuilder بالفعل؛ المطلوب هو Host-owned Domain projection وقرار موثق لمالك Revision/الـcommit قبل نشر snapshot. لا تعِد استخدام Core VitalityAccount كمصدر للحالة.
- بعد اعتماد projection، تكون القراءة DTO immutable ومحددة الحقول ومناسبة للمستلم؛ لا تسرب بيانات لاعب/مباراة غير مصرح بها.
- StateRevision وDomain Event order وCore EventSequenceId مفاهيم مختلفة حتى يصدر عقد يربطها؛ لا توحّدها ضمنياً.

## 12. مصفوفة المكونات والتنفيذ

| المكوّن | موقعه الحالي | الحالة | مسؤولية التكامل التالية |
|---|---|---|---|
| Domain aggregate | `src/CostOfStaying.Domain` | IMPLEMENTED؛ D-03 encapsulation ACCEPTED/IMPLEMENTED | يبقى gameplay authority؛ safe operation contracts مطلوبة لكل handler |
| Core composition/gate | `src/CostOfStaying.Core` | IMPLEMENTED؛ لا يستخدم تركيب Core وسجل العضوية حساباً mutable من `VitalityAccount`؛ بقيت `PlayerLifecycleState` و`PlayerGameplayState` كقيم عرض immutable وفق ADR-113 | لا تستنتج Gameplay eligibility من قيم العرض؛ اربط projection المستقبلي بمصدر Domain الموثوق |
| Identity mapping | `src/CostOfStaying.Host/IdentityMappingRegistry.cs` | IMPLEMENTED / D2 APPROVED | أضف session→actor binding موثوقاً |
| Host match owner | `src/CostOfStaying.Host/TrustedMatchRuntime.cs` | PARTIAL IMPLEMENTATION | استكمال typed handlers، lifecycle/session binding، atomicity، projections، multi-match manager |
| Server mailbox | `src/CostOfStaying.Server.Runtime` | IMPLEMENTED PRIMITIVE + integrated in TrustedMatchRuntime | reconnect/session transport integration واختبارات impairment أوسع |
| Transport adapter | `ITransportAdapter` | CONTRACT ONLY | provider spike وadapter contract tests |
| Credential provider | لا يوجد | NOT IMPLEMENTED | D5b/قرار أمن وخصوصية |
| Gameplay handlers | لا يوجد معتمد | BLOCKED BY F-001 | موافقة catalog ثم typed handlers |
| Session→Actor binding | لا يوجد | NOT IMPLEMENTED | Host-owned mapping بعد credential validation |
| Snapshot/revision/commit | Core DTO/builder موجودان؛ Host projection وRevision owner/commit غير مكتملة | PARTIAL / OPEN DESIGN | Domain-backed Host projection + تعريف revision advance بعد حسم mutation semantics + failure tests |
| Persistence/recovery | لا يوجد | OPEN / NOT APPROVED | D-04/F-003 + D6/data architecture |

## 13. خطة شرائح تنفيذ قابلة للمراجعة

| الشريحة | نطاقها | ما يسمح بالبدء | معيار الخروج |
|---|---|---|---|
| H0 — Host composition skeleton | TrustedMatchRuntime يملك Domain Match وCore membership/mapping وmailbox | PARTIAL / BASELINE MERGED | lifecycle متكامل، multi-match manager، teardown/ownership/isolation tests |
| H1 — serialized owner loop | consumer واحد يمرر عمليات AddPlayer/Start/Tick/Actor عبر MatchMailbox | PARTIAL / BASELINE MERGED | اختبار ترتيب Tick مقابل كل handler، fault injection، وتحديد commit semantics |
| H2 — trusted session binding | Connection→Session→Actor→Domain Player | credential interface تجريدي ومصدر Actor موثوق؛ D-R3 reconnect يبقى خارج النطاق | forged/stale/cross-match binding fail-closed؛ لا reconnect policy |
| H3 — Domain safety/projections | D-03 collections encapsulation implemented؛ Core snapshot DTO/builder موجودان؛ Host adapter وrevision ownership غير مكتملين | PARTIAL | Domain-backed authorized projection، snapshots مستقرة، وno mutation on reject |
| H4 — command contract/handlers | typed intents + policies + Domain operations | موافقة F-001 وقرارات D-R2/D-R4/D-R6 ذات الصلة | validate-before-mutate، auth at dequeue، replay semantics محددة |
| H5 — failure/commit semantics | revision/result/event publication and exception strategy | OPEN / NOT ATOMIC | fault injection يثبت atomicity ضمن نطاق معلن؛ fail-stop الحالي ليس rollback |
| H6 — deterministic transport harness | harness حتمي متصل بـTrustedMatchRuntime واختبارات loss/duplicate/reorder/delay وno-half-applied-state المحددة في PR #175 | COMPLETED (PR #175 closes #33) | يبقى authentication الإنتاجي وسياسة reconnect/roster خارج النطاق؛ D-R3 ما زال مفتوحاً، ولا يثبت الاختبار شبكة إنتاجية |
| H7 — benchmark/provider decision | benchmark bounded حتمي وartifact CI وسجل قرار موثق في PR #176 | BENCHMARK COMPLETED (PR #176 closes #34); provider decision OPEN under #30/D5b | لا مزود إنتاجي مختار؛ يلزم spike قابل للقياس على adapter فعلي ومراجعة/قرار مالك قبل الاعتماد |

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

القرارات المفتوحة المتبقية: D-04/F-003 retention/idempotency؛ D-R1..R7 product rules؛ F-001 gameplay command catalog؛ D-R3 reconnect/multi-session؛ D5a Unity/editor؛ D5b transport/serialization/credential provider؛ D6 hosting/data residency؛ D9 pre-production exit. D2/D-07 (ADR-101) وD-03 (ADR-105) وD-06 (ADR-106) محسومة؛ لا تُعاد فتحها ضمن هذا التصميم دون دليل/متطلب جديد. هذا التصميم لا يختار مزوداً أو أرقام توازن.

## 16. سجل التغيير

- 2026-12-06: توثيق خط الأساس الأولي لـHost identity mapping وCore gate وServer.Runtime primitives.
- 2026-12-07: تحديث الحالة بعد دمج TrustedMatchRuntime وقرارات ADR-101/105/106؛ فصل ما أصبح مدمجاً عن فجوات typed handlers وatomicity وtransport/reconnect وpersistence. لا تغيير قواعد لعب في هذا التحديث.
- 2026-12-21: تحديث مرجع main إلى `724f5820e0a155d1b05cab5cdbd657ceb975f09c`، وتوثيق دمج PRs #121/#122/#124/#125 و#33/#34 عبر #175/#176، وملكية Core membership عبر #188 وملكية خرائط الهوية عبر #189؛ لا تغيير في قواعد اللعب أو اختيار مزود النقل.
- 2026-12-26: تحديث خط الأساس الذي روجعت عليه الوثيقة قبل PR #196 إلى `main@62ddf142ba6369ae35d4e44138979ffd6ff6f9de`، وتوضيح أن Core لديه بالفعل immutable roster snapshot contracts/builder بينما ينقص Host adapter وrevision ownership/commit semantics؛ لا يتم تكرار Core types ولا اعتماد revision policy قبل ضبط عمليات mutation.
- 2026-12-26: تصحيح القسم 11.5 بعد مطابقة ADR-101/112/113 مع المصدر الحي: إزالة الوصف القديم الذي يوحي ببقاء VitalityAccount في سجل العضوية، وتوثيق تعارض `double`/`uint` وعقد Lifecycle غير المكتمل بما يمنع التحويل الصامت أو الادعاء باكتمال Host projection.
- 2026-12-26: تدقيق القسم 11.7: توثيق أن Domain Tick يغير Vitality تدريجياً دون Event لكل decrement؛ لا يكفي event count أو نجاح Result/mailbox لتحديد mutation. أضيفت بوابة Domain change marker وقرار event-only rejection قبل Host StateRevision.
