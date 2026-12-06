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

**الحالة:** `PROPOSED` — مواصفة تنفيذية للمرحلة B، وليست ADR مقبولاً أو خادماً منفذاً.
**النطاق:** مسؤوليات Host/Application/Transport حول مكتبات Domain وCore الحالية دون اختيار مزود هوية أو نقل أو استضافة.

## 1. الوضع المثبت

- `CostOfStaying.Domain` و`CostOfStaying.Core` مكتبتان داخل العملية، وليستا عملية خادم قابلة للنشر.
- لا يوجد Transport Adapter أو Dedicated Server أو Credential Provider أو Match Host في `main`.
- Core وDomain يصرحان بعقد `single-writer/server-serialized`؛ هذا لا يعني thread-safe.
- `SessionLifecycle` لا يعيد تفعيل جلسة `Disconnected`. أي reconnect يحتاج SessionId جديداً وتفويضاً من طبقة التطبيق.
- `ConnectionSessionRegistry` يربط ConnectionId بجلسة واحدة ولا يفرض سياسة تعدد الجلسات لكل ActorId.
- `ConnectionAwareSessionCleanupService` يمنع إزالة الجلسة ما دام اتصالها مربوطاً، لكنه لا ينفذ transport close أو pending TTL أو reconnect.

هذه المواصفة لا تغيّر تلك العقود ولا تدّعي وجود تكامل شبكي.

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

## 10. خطة التنفيذ التالية

1. Host process محلي محايد النقل يثبت ownership/mailbox وlifecycle دون provider SDK.
2. اختبارات integration لـingress/auth/disconnect/cleanup/backpressure باستخدام adapters وهمية.
3. Network adapter بعد مقارنة النقل والserialization والترخيص وقياس prototype.
4. قياس حمل متعدد المباريات وتحديد budgets.
5. مقارنة Nakama/Colyseus/Orleans/custom .NET وفق سيناريو موحد، ثم ADR اختيار أو استمرار custom host.
6. لا ترفع المشروع إلى Alpha قبل إغلاق D5/D6/D9 والخصوصية والأمن والاختبارات الشاملة.

**الحالة النهائية:** مواصفة مقترحة جاهزة للمراجعة الفنية؛ لا تثبت وجود Host أو Transport أو Authentication أو reconnect أو load-test منفذ.
