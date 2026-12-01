# عقد حدّ تشغيل الخادم — مواصفة مقترحة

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

1. **Frame boundary:** رفض frame أكبر من حد مضبوط قبل parsing؛ فرض decompressed-size وdepth/count quotas قبل إنشاء DTOs.
2. **Connection identity:** إنشاء ConnectionId من الخادم فقط؛ لا يقبل قيمة يرسلها العميل. يجب منع إعادة استخدامه طوال عمر عملية الخادم، أو إضافة generation/fencing identity قبل السماح بإعادة الاستخدام.
3. **Pending session:** إنشاء SessionId خادمي، تسجيله ضمن السعة، ثم ربطه بالاتصال. فشل أي خطوة يعكس الموارد التي أنشأتها الخطوات السابقة.
4. **Authentication:** التحقق من credential في Host/Identity Adapter؛ لا تستنتج هوية اللاعب من payload. يربط Host الحساب بـActorId خادمي بعد نجاح التحقق فقط.
5. **Pending controls:** حد زمني للجلسة Pending، حد لمحاولات المصادقة، وحد عالمي/لكل اتصال وفق سياسة الأمن. هذه الضوابط غير موجودة في Core حالياً.
6. **Core authentication:** استدعاء `TryAuthenticate` فقط بعد credential verification. هذه الدالة تثق في ActorId الذي يمرره التطبيق ولا تتحقق من credential.
7. **Typed payload validation:** validator محدود ومتزامن وحتمي وبلا I/O؛ parsing الثقيل وفك الضغط خارج Core.
8. **Authorization/admission:** التحقق من session state وActorId وMatchId والعضوية والسياسة، ثم sequence/replay والحد الأقصى للطابور. الرفض قبل admission بلا mutation جزئي.
9. **Match mailbox:** تمرير الأمر المقبول إلى mailbox المالك للمباراة؛ إعادة التحقق من العضوية والسياسة والpayload عند dequeue قبل handler.
10. **Handler:** handler خادمي فقط؛ client input هو intent وليس نتيجة محسوبة أو تحديثاً مباشراً للصحة/المخزون/التصويت/الاقتصاد.

ينشئ Host `ReceivedAt` و`ServerTick` من مصدر وقت خادمي موثوق/monotonic. لا يقبل توقيت العميل كمرجع للترتيب أو العدالة.

## 4. Single-writer وMatch mailbox

- كل MatchId له مالك تنفيذ واحد في كل لحظة.
- جميع mutations التي تمس Match/Player/Session/Replay/Ledger المرتبطة بالمباراة تمر عبر تسلسل واحد.
- لا تتداخل admission أو dequeue أو cleanup أو retirement بالتوازي على نطاق الملكية نفسه.
- لا تستدعِ handler من callback شبكة أو thread pool مباشرة.
- لا تمسك mutable Domain state أثناء I/O؛ أعد التحقق من version/ownership قبل تطبيق أي نتيجة خارجية.
- حدود mailbox والرسائل الواردة والصادرة محدودة. امتلاء mailbox ينتج backpressure صريحاً ولا يسمح بنمو غير محدود للذاكرة.
- لا تضف `lock` عشوائياً لإخفاء تعدد المالكين؛ إثبات single-writer من Host هو العقد الأساسي. أي concurrency لاحقة تحتاج تصميماً واختبارات مستقلة.

## 5. Disconnect وcleanup

1. إيقاف قبول الرسائل الجديدة من الاتصال.
2. تنفيذ `TryDetach` على مالك الجلسة؛ Pending تصبح Closed وAuthenticated تصبح Disconnected.
3. رفض أي ingress لاحق من ConnectionId المفصول.
4. انتظار اكتمال handler الجاري، ثم تفريغ/رفض الأوامر المتبقية وفق سياسة موثقة.
5. لا تُزل Session قبل إغلاقها، وعدم ارتباط اتصال بها، وانتهاء الأوامر المعلقة، وتحرير Replay state عبر cleanup المنسق.
6. retire queue فقط بعد drain وفق API Core الحالية؛ لا تتجاوز شرط pending=0.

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
| Authentication | لا أمر قبل auth؛ انتهاء Pending يغلق binding ويحرر السعة |
| Authorization | تبديل Session/Actor/Match والعضوية المنتهية يرفض عند admission وعند dequeue |
| Replay | duplicate/reordered/gap/sequence reuse واختبارات reset/retirement بعد drain |
| Disconnect | لا أمر بعد detach؛ لا cleanup قبل انتهاء handler والqueue |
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
