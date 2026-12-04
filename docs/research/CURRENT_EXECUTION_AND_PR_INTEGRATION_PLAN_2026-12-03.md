# خطة التنفيذ والتكامل الحالية — CostOfStaying

**تاريخ اللقطة:** 2026-12-03  
**مرجع المستودع:** `main` عند `166f9b001c8da44941c9783f64324fe8892ebf08`  
**الغرض:** تحويل البحث المعماري والخطط السابقة إلى ترتيب عمل قابل للتنفيذ، ومنع فقد التغييرات أو دمج فروع متقادمة أو تكرار أعمال سبق تنفيذها.  
**الحالة:** وثيقة تنسيق مقترحة؛ لا تعتمد قرارات تصميم المنتج أو اختيار النقل/المزود، ولا تثبت أن أي خدمة تشغيلية أصبحت جاهزة.

## 1. قواعد العمل الحاكمة

1. `main` هو مرجع الحالة الحالية؛ لا تجرِ تعديلات مباشرة عليه.
2. كل مهمة تبدأ بتسجيل SHA الأساس، الملفات المسموح تعديلها، الاختبارات، وشرط القبول.
3. لا يُدمج PR بناءً على وصفه أو حالة `mergeable` وحدها؛ يلزم فحص diff وCI على SHA الرأس الحالي ومراجعة أثره على `main`.
4. لا يُحذف فرع أو PR قبل حفظ كل تغيير فريد والتحقق من وجوده في فرع بديل.
5. التعديلات المتزامنة على الملف نفسه تُرتب تسلسلياً، لا بالتوازي.
6. لا يُعتبر التوثيق تنفيذاً؛ ولا تعتبر Unit Tests إثباتاً لتشغيل multiplayer end-to-end.
7. لا يتم اختيار مكتبة أو مزود أو بروتوكول قبل spike متساوي الشروط وقرار ADR معتمد.
8. تحفظ الأدلة مع SHA وتاريخ التشغيل وإعدادات البيئة؛ لا تنقل نتائج SHA قديم إلى HEAD أحدث.

## 2. لقطة الفروع وطلبات الدمج

هذه لقطة API وقت إعداد الخطة، ويجب تحديثها قبل كل قرار دمج.

| PR | الموضوع | الفرع | فرق الفرع عن main | حالة GitHub وقت اللقطة | التوجيه |
|---:|---|---|---:|---|---|
| #47 | استقبال مسودات ADR وتعارضات الأرشيف | `docs/adr-intake-2026-12-03` | +11 / -0 | مفتوح، Draft | مراجعة مصدر كل ADR والتأكد من عدم تحويل مسودة إلى قرار نافذ؛ تحقق من عدم تكرار ما في main |
| #46 | تصحيح عدد Workflows ونطاق Gitleaks | `docs/fix-workflow-count-and-test-command` | +1 / -0 | مفتوح | تحقق من العدد الفعلي وأوامر الاختبار في CI قبل الدمج |
| #45 | تحديد حد تخزين Transfer Idempotency | `fix/domain-bounded-transfer-idempotency` | +4 / -0 | مفتوح، Draft | دمج بعد تكامل اختبارات التوقيت والحتمية؛ توثيق نافذة الضمان وحدودها |
| #44 | معالجة Tick الطويل عند حدود الأحداث | `fix/domain-event-accurate-long-ticks` | +9 / -0 | مفتوح، Draft | يتشارك ملفات مع #43؛ يعاد تأسيسه/دمجه بعد #43 مع حل تعارض دلالي واختبارات تكافؤ |
| #43 | جعل معرّفات Collapse حتمية | `fix/domain-deterministic-debuff-ids` | +2 / -0 | مفتوح، Draft | المرشح الأول للتكامل في Domain؛ تحقق من عدم التصادم ومن ثبات replay |
| #39 | تحديث Microsoft.NET.Test.Sdk | فرع Dependabot | + غير محسوم في هذه الخطة | مفتوح | افحص توافق SDK ونتائج كامل الاختبارات؛ لا تخلط تحديث الحزمة مع تغييرات Domain |
| #35 | نموذج Playtest حتمي لأربعة لاعبين | `prototype/vertical-slice-logic` | +41 / -2 | مفتوح | فرع متباعد عن main؛ حافظ على عمله، أعد تأسيسه على main بعد حسم الإصلاحات المتداخلة |
| #29 | مراجعة مستودع آلية للقراءة فقط | `automation/opencode-readonly-review` | لم يُقَس هنا | مفتوح | مراجعة الصلاحيات والأسرار ومخرجات الوكيل؛ يبقى read-only |
| #28 | Match Mailbox وServer Runtime | `feature/server-runtime-mailbox` | +40 / -156 | مفتوح، Draft، `mergeable=false` | لا تحاول دمجه مباشرة؛ استخرج التغييرات الفريدة وأعد تطبيقها تدريجياً على main الحالي |
| #27 | عقد حد المضيف | `docs/host-runtime-boundary` | لم يُقَس هنا | مفتوح | قارن مع Host Contract الحالي؛ لا تحتفظ بنسخ متعارضة |
| #26 | مقارنة معمارية Multiplayer | `research/multiplayer-architecture-benchmark` | +6 / -156 | مفتوح، Draft | فرع بحث قديم متباعد؛ لا تضف إليه أعمالاً جديدة قبل إعادة تأسيس الوثيقة على main الحالي |

**ملاحظة:** +X / -Y تعني ahead/behind وفق GitHub compare وقت اللقطة، وليست عدد الملفات أو commits التي ينبغي نقلها. لم تُفحص في هذه الخطة جميع تفاصيل كل PR أو كل CI logs؛ حالة «مفتوح» لا تعني «جاهز».

## 3. تحليل التعارضات والاعتماديات

### 3.1 مجموعة Domain المتداخلة: #43 و#44 و#45

الملفات المشتركة:
- `src/CostOfStaying.Domain/Match.cs`
- `tests/CostOfStaying.Domain.Tests/CollapseTests.cs`

كما يضيف #45 تغييرات إلى:
- `src/CostOfStaying.Domain/MatchConfig.cs`
- `tests/CostOfStaying.Domain.Tests/TransferTests.cs`

ترتيب التكامل المقترح:

1. مراجعة #43 مستقلاً: هوية debuff deterministic، نطاق sequence لكل Match، overflow behavior، replay equivalence، uniqueness.
2. إدخال #43 على فرع تكامل مبني على main الحالي، ثم تشغيل كامل Domain/Core suite.
3. إعادة تأسيس #44 فوق ناتج #43 (لا دمج نسخته القديمة آلياً). حل التعارضات دلالياً، لا نصياً فقط.
4. اختبارات #44 يجب أن تغطي long tick مقابل segmented ticks، حدود الأحداث المتزامنة، ترتيب death/collapse، إعادة الجدولة بعد تغير roster، timestamps، vote deadline وmatch time limit.
5. إدخال #45 بعد تثبيت التغييرات السابقة، والتحقق من أن FIFO eviction لا تخلق إعادة قبول غير مقصودة ضمن نافذة replay المتفق عليها.
6. تشغيل جميع اختبارات Domain وCore وPlaytest وأي mutation/coverage gates مطلوبة على رأس التكامل.
7. تحديث كل وثيقة تشرح semantics لتطابق التنفيذ الجديد.

لا يُعد الترتيب موافقة على semantics جديدة في المنتج؛ إذا كان ترتيب death/collapse أو مدة الاحتفاظ قراراً مفتوحاً، يسجل كقرار مطلوب قبل اعتماد السلوك.

### 3.2 Server Runtime #28

المقارنة الحالية تظهر أن الفرع متأخر 156 commit عن main، ولذلك فإن `mergeable=false` ليس مفاجئاً ولا يعالج بمجرد حل conflict واحد.

إجراء آمن:
1. جرد الملفات الفريدة في PR #28 وتحديد ما دخل main لاحقاً.
2. مقارنة كل ملف مع نظيره في main الحالي.
3. نقل المكونات غير الموجودة فقط إلى فرع جديد على main.
4. عدم نقل ملفات workflow أو solution أو docs القديمة دون مصالحة مع النسخ الحالية.
5. بناء المشروع واختباراته بعد كل مجموعة صغيرة: mailbox، registry، resource leases/budgets، ingress limits، rate limiter، telemetry.
6. إضافة Host executable وcomposition wiring فقط بعد تثبيت عقد ترتيب ingress.
7. لا يوصف PR #28 بأنه خادم مكتمل: primitives وmailbox ليست transport ولا authentication provider ولا persistence ولا dedicated server منشوراً.

### 3.3 Playtest #35

الفرع ahead 41 وbehind 2. قبل إعادة التأسيس:
- احفظ كل ملف وتغيير فريد.
- راجع workflow الخاص به مقابل workflows الحالية.
- أعد تشغيل deterministic seeded CLI checks.
- تأكد أن harness يستعمل Domain الحقيقي ولا يكرر قواعده.
- لا تعرض نتائج المحاكي على أنها نتائج لاعبين بشريين أو اعتماد balance.
- أبقِ حدود الثقة واضحة: distance/time/identity يجب أن تكون server-derived في المضيف الحقيقي.

### 3.4 Research #26 وHost Boundary #27

PR #26 متأخر 156 commit عن main. البحث السابق مفيد كمرجع، لكن فرعه ليس قاعدة صالحة لتطوير جديد دون إعادة تأسيس.
- حافظ على المصادر والمقارنات المفيدة فقط.
- أزل المراجع إلى PRs القديمة #23/#24 إذا لم تعد هي الحالة الفعلية.
- حدّث جرد الفجوات على SHA حديث.
- افصل facts عن claims ذاتية من README وعن القرارات المقترحة.
- راجع الترخيص قبل أي إعادة استخدام كود.
- لا تكرر وثائق Host Contract الموجودة؛ اربطها أو وحّد التعريفات.

## 4. خطة التنفيذ بحسب بوابات الاعتماد

### Gate 0 — Repository reconciliation

**المهام**
- تحديث قائمة الفروع وPRs وحالات CI.
- تسجيل SHA main وSHA كل head.
- فحص الملفات المشتركة والتعارضات.
- فحص commits التي دخلت main منذ أساس الفروع القديمة.
- إعداد سجل provenance لكل تغيير فريد.

**القبول**
- لا توجد تغييرات فريدة غير مصنفة.
- كل فرع متقادم له خطة: إعادة تأسيس، نقل انتقائي، أو إغلاق بعد إثبات عدم فقد المحتوى.
- لا يوجد merge مباشر إلى main.

### Gate 1 — Domain semantic correctness

**المهام**
- تكامل #43/#44/#45 بالتسلسل.
- مراجعة قرار encapsulation D-03 قبل تعديل public API.
- اختبارات زمنية وحتمية وIdempotency وحدود الذاكرة.
- مراجعة آثار تغيير MatchConfig على جميع call sites.
- فحص overflow وnegative/non-finite delta والحد الأقصى للـtick وفق سياسة معتمدة.

**القبول**
- Domain tests خضراء على commit واحد جامع.
- الاختبارات تقارن الأحداث وترتيبها وتوقيتها، لا الحالة النهائية فقط.
- لا breaking API change غير موثق.
- لا retention behavior مبهم.

### Gate 2 — Core trust and admission

**المهام**
- توثيق تسلسل ingress.
- التحقق من authorization وpayload validation وsequence/replay.
- اختبار post-dequeue revalidation.
- اختبار race بين disconnect وqueued commands.
- اختبار session cleanup دون انتظار خمول المباراة كلها.
- تثبيت bounded queue وbackpressure semantics.

**القبول**
- كل mutation تمر بمسار موثوق واحد.
- لا يستطيع transport callback تغيير Core state خارج مالك المباراة.
- كل queue ذات حد وسلوك رفض/إغلاق موثق.

### Gate 3 — Host runtime executable

**المهام**
- استعادة المكونات الصالحة من #28 فوق main.
- إضافة process host قابل للتشغيل محلياً.
- Match lifecycle: create/join/start/run/end/dispose.
- mailbox واحد لكل Match مع single consumer.
- resource budgets عالمية للمباريات والاتصالات والجلسات والأوامر.
- graceful drain/shutdown.
- telemetry منخفضة cardinality.
- loopback integration tests.

**القبول**
- تشغيل مباراة محلية بأربعة لاعبين اصطناعيين عبر ingress موحد.
- إثبات عدم تداخل mutation.
- اختبارات امتلاء queue وإلغاء/إيقاف ومنافسة التسجيل.
- لا ادعاء شبكة عامة أو مصادقة إنتاجية قبل إضافتها.

### Gate 4 — Identity, session and reconnect

**المهام**
- اختيار/بناء Identity Provider بعد ADR.
- ربط الحساب بـPlayerId خادمي.
- تعريف pending/authenticated/connected/disconnected/final-leave.
- reconnect lease/token وTTL.
- منع إعادة استخدام صلاحيات connection قديمة.
- اختبارات races وإعادة الإرسال بعد reconnect.

**القبول**
- سيناريوهات reconnect ضمن/بعد المهلة موثقة ومختبرة.
- لا يستطيع العميل اختيار هوية لاعب آخر أو استعادة جلسة انتهت.
- فصل مؤقت disconnect عن final leave.

### Gate 5 — Transport selection spike

**المرشحون**
- WebSocket/TCP.
- UDP library (مثل LiteNetLib أو Riptide) بعد تدقيق التوافق.
- SetNet كمرشح .NET شامل يحتاج تدقيق نضج وAOT/license/dependencies.
- Nakama/Colyseus كبدائل backend/room runtime ضمن مقارنة منفصلة، لا كأنها transports.

**الاختبارات المشتركة**
- latency P50/P95/P99.
- packet loss/reorder/duplication.
- reconnect.
- frame and decoded payload limits.
- flood/backpressure.
- CPU, allocations, memory, bandwidth.
- Unity platform/AOT compatibility بعد تثبيت المحرك.

**القبول**
- تقرير قابل لإعادة الإنتاج يحدد SHA والأجهزة والإعدادات والسيناريو.
- قرار ADR يوضح التكلفة والتشغيل والترخيص والترحيل وخطة الرجوع.
- لا اعتماد بسبب benchmark تسويقي أو عدد stars.

### Gate 6 — Client vertical slice

**المهام**
- تثبيت Unity version وpackage lock.
- Lobby لأربعة لاعبين.
- ربط transport adapter.
- عرض authoritative state.
- Vitality/Collapse/Transfer/Betrayal/Spirit/Echo/Vote/Endgame.
- reconnect UX.
- فصل presentation عن game rules.

**القبول**
- دورة مباراة كاملة من الدخول حتى النتيجة.
- لا توجد قرارات gameplay حاسمة محلية فقط.
- build قابل للتثبيت على المنصة المستهدفة.

### Gate 7 — Balance and human playtest

**المهام**
- اختبار parity بين Python وC# على نفس السيناريوهات.
- deterministic sweeps.
- تحديد فرضيات التوازن قبل الجلسات.
- جلسات بشرية بموافقة وخصوصية واضحة.
- تسجيل النتائج والملاحظات دون بيانات تعريفية غير لازمة.

**القبول**
- لا يُعلن التوازن من محاكاة آلية وحدها.
- توجد أدلة جلسات بشرية قابلة للمراجعة.
- كل تعديل توازن له فرضية ونتيجة مقارنة.

### Gate 8 — Security, performance and operations

**المهام**
- Threat model محدث.
- auth/session abuse tests.
- packet fuzzing وpayload abuse.
- load/stress/soak.
- backup/restore وcrash behavior.
- structured logs, metrics, tracing.
- Docker deployment وhealth/readiness.
- secret scanning وdependency review.

**القبول**
- لا توجد findings حرجة مفتوحة.
- سلوك الفشل والاستعادة محدد ومختبر.
- ميزانية الأداء مبنية على workload واقعي.
- Alpha gate موقّع مع قائمة Known Limitations.

## 5. تقسيم العمل إلى مسارات متوازية آمنة

| المسار | نطاق الملفات | يسمح بالتوازي مع |
|---|---|---|
| Domain integration | Match.cs، MatchConfig.cs، Domain tests | مراجعة وثائق ومصادر مستقلة فقط |
| Core hardening | Core source/tests | Client UX design، research |
| Host recovery | Server.Runtime وRuntime tests | Domain بعد استقرار عقد API |
| Research refresh | docs/research | كل مسارات الكود |
| Client planning | docs/client أو Unity project بعد اعتماد المحرك | Domain/Core |
| Security review | threat model، security tests، workflow audit | أغلب المسارات مع تنسيق التغييرات |
| QA evidence | test plans، CI matrix، evidence | كل المسارات دون تعديل المصدر المتنازع عليه |

قاعدة الملكية: ملف مصدر واحد = منفذ تعديل واحد في اللحظة نفسها. يمكن للمراجع أن يقرأ ويعلق، لكن لا ينشئ نسخة منافسة من الملف أثناء التنفيذ.

## 6. سياسة الاعتماديات والمشاريع الخارجية

قبل إدخال أي مكتبة:
1. تسجيل الرابط الرسمي والمستودع.
2. التحقق من الترخيص وملفات NOTICE/attribution.
3. مراجعة آخر release والنشاط وopen security issues.
4. مراجعة dependencies وtransitive dependencies.
5. فحص دعم .NET 10 وUnity/IL2CPP/AOT عند اللزوم.
6. اختبار API stability وfailure behavior.
7. إعادة إنتاج benchmark على workload المشروع.
8. كتابة ADR بقرار قبول/رفض/تأجيل.

المرجعيات الحالية: Nakama، Colyseus، Orleans، Agones، Open Match، SetNet، Riptide، .NET Channels، OWASP Game Security Framework، ومجتمعات GameDev.net. هذه مراجع مقارنة وليست اعتمادات نافذة.

## 7. سجل القرارات التي تمنع التنفيذ التخميني

قبل تنفيذ ما يلي يلزم قرار مالك المنتج/المعمارية:
- D-03: Domain encapsulation وقراءة/تعديل collections.
- قواعد تساوي timestamps وترتيب Death/Collapse.
- حد أقصى للـtick وcatch-up policy.
- ضمان Idempotency ومدة الاحتفاظ ومجال uniqueness.
- disconnect/reconnect وmulti-session.
- اختيار المحرك وإصدار Unity.
- اختيار transport/backend/identity provider.
- persistence/recovery requirements.
- متطلبات الخصوصية واللعب البشري.

لا تحوّل قيمة مقترحة في وثيقة أو benchmark إلى قرار نافذ دون موافقة صريحة وتسجيل ADR.

## 8. قالب إغلاق كل مهمة

يجب أن يحتوي PR/التقرير على:
- المشكلة والسلوك السابق.
- السبب الجذري.
- الملفات المتأثرة.
- التغيير المنفذ.
- اختبارات regression.
- أوامر الاختبار ونتائجها.
- SHA الذي تم اختباره.
- حدود ما لم يُختبر.
- المخاطر المتبقية.
- قرار التوافق/الترحيل.
- خطة rollback إن كان التغيير تشغيلياً.

## 9. الحالة غير المدعاة

حتى تاريخ اللقطة:
- لا يوجد ما يثبت أن PRs المدرجة مدمجة لمجرد ظهورها مفتوحة أو قابلة للدمج.
- لا يوجد إثبات في هذه الوثيقة أن Server Runtime أصبح خادماً منشوراً.
- لا يوجد إثبات أن Unity client أو transport أو auth production قد اكتمل.
- لا توجد نتائج benchmark حي جديدة في هذه الخطة.
- لا تُعد المحاكاة الآلية دليلاً على جلسات لعب بشرية.
- جميع الأرقام والحالات قابلة للتغير ويجب تحديثها من GitHub قبل أي دمج.

**الخطوة التنفيذية التالية:** ابدأ Gate 0 ثم تكامل Domain #43 → #44 → #45 في فرع تكامل جديد، مع إبقاء #28 و#35 و#26 محفوظة وعدم دمجها مباشرة قبل إعادة التأسيس.
