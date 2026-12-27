# سجل الحالة المختصر للمشروع

**تاريخ إعادة الفحص:** 2026-11-24. **الفرع المرجعي قبل دمج الوثائق:** `main` عند `1b209b79261cba617bb68615746f115970422a8f`. هذه لقطة مؤرخة وليست ضماناً للحالة المستقبلية.

| النطاق | الحالة والأدلة |
|---|---|
| المنتج | Pre-production |
| قواعد اللعب | `PROPOSED FOR PLAYTEST`؛ لم تُعتمد القواعد أو قيم التوازن نهائياً |
| Domain | منطق Domain واختباراته موجودة؛ شغّل GitHub Actions الاختبارات على SHA الأساس (run `44966048222`) |
| Core | مشروع وخدمات/عقود منفصلة؛ شغّل GitHub Actions اختبارات Core على SHA الأساس (run `44966048268`) |
| انتقال Domain إلى Core | غير منفذ وقرار حد المشروعين ما زال مفتوحاً |
| محاكي Python | موجود لأغراض استكشافية؛ `test_parity.py` لا يقارن C# بـPython |
| جلسات اللعب الآلية | مولد محاكاة؛ لا تمثل جلسات بشرية ولا تحقق بوابة اللعب |
| Unity وAndroid/iOS | لا يوجد مشروع Unity أو build موثق في الشجرة التي فُحصت |
| الشبكة والخادم والخدمات الإنتاجية | لا يوجد adapter أو Dedicated Server أو Backend إنتاجي موثق |
| Domain/Python CI | `completed/success` على SHA الأساس، run `44966048222`؛ النطاق هو الوظيفة المحددة فقط |
| Core CI | `completed/success` على SHA الأساس، run `44966048268`؛ النطاق هو وظيفة Core المحددة فقط |
| CodeQL | إعداد GitHub default setup مسجل في فحص 2026-11-22؛ نجح run `45004680726` على SHA الأساس. لم يُعد فحص إعداد CodeQL في 2026-11-24، ولا تثبت نتيجة التشغيل خلو التنبيهات |
| Secret scanning وPush protection | مفعّلان في إعدادات المستودع عند إعادة الفحص في 2026-11-24؛ فحوص الأنماط غير التابعة لمزود وصلاحية الأسرار معطّلة |
| Dependabot security updates | معطّلة عند إعادة الفحص؛ لم يُضف `dependabot.yml` ولم تُفعّل PRs آلية |
| قوائم Dependabot وCode Scanning | أعادت واجهتا API `403 Resource not accessible by integration`؛ لا يُعرف عدد التنبيهات أو محتواها، ولا يجوز القول إنها غائبة أو خالية |
| حماية `main` وrepository rulesets | أعاد فحص 2026-11-24 حالة `Branch not protected` وكانت قائمة rulesets فارغة؛ هذه لقطة إعداد مؤرخة لا سياسة دائمة ولا إذن لتغييرها |
| جلسات بشرية، أداء، وتوافق أجهزة | لا دليل مكتمل؛ تبقى عناصر مفتوحة |

نتائج التشغيل المذكورة أعلاه مرتبطة بالـSHA المحدد فقط. تنص `docs/operations/GITHUB_TOOLING.md` و`docs/quality/VERIFICATION_SCOPE_NOTE_2026-11-23.md` على تفاصيل النطاق والقيود. تُحدّث هذه اللقطة بإضافة سجل جديد مؤرخ بدلاً من إعادة كتابة الوقائع التاريخية.

 
## تحديث الحالة الحية — 2026-12-27

**مرجع الشجرة:** `main@62ddf142ba6369ae35d4e44138979ffd6ff6f9de`.  
**طريقة التحقق:** قراءة GitHub API وملفات المشروع وسجلات Actions وPull Requests بتاريخ 2026-12-27. لا تستبدل هذه الإضافة اللقطة التاريخية أعلاه.

| النطاق | الحالة الحالية على main |
|---|---|
| المنتج والقواعد | Pre-production؛ القواعد وقيم التوازن `PROPOSED FOR PLAYTEST` وليست معتمدة نهائياً |
| Domain | مكتبة C# مستقلة `netstandard2.1`؛ قواعد المباراة وحالات اللاعب موجودة |
| Core | مكتبة مستقلة `netstandard2.1`؛ جلسات وهوية وتسلسل وقبول أوامر عامة؛ تبقى منفصلة عن Domain وفق ADR-101 |
| Host | `net10.0`؛ `TrustedMatchRuntime` وIdentityMappingRegistry أوليان؛ لا يثبت اكتمال typed gameplay handlers أو credential session binding أو atomic rollback |
| Server Runtime | `net10.0`؛ mailbox وموارد وحدود ingress/rate limiting/telemetry وعقد transport adapter؛ لا يوجد transport provider أو Dedicated Server منشور |
| الاختبارات | أربعة مشاريع NUnit لـDomain/Core/Host/Server Runtime تستهدف .NET 10 |
| Python | محاكي وأدوات جودة/اختبار استكشافية؛ لا تمثل مخرجاتها اختباراً بشرياً ولا تكافؤاً شاملاً مع C# |
| Unity/Android | مجلد Unity prototype يحتوي سكربتات فقط؛ لا Unity project قابل للبناء ولا Android APK/IL2CPP مثبت |
| الشبكة والاستضافة | لا يوجد Network Adapter إنتاجي أو Credential Provider أو Backend أو persistence/recovery production |
| اللعب البشري | لا توجد جلسات بشرية صالحة مثبتة؛ بوابات D7/D8 لم تكتمل |

### أدلة CI على main

نجحت التشغيلات التالية على SHA الأساس المذكور أعلاه في 2026-12-26:

- Domain and Python CI — run `51944560921`.
- Core CI (.NET 10) — run `51944561010`.
- Server Runtime CI (.NET 10) — run `51944560988`.
- Security & Workflow Hardening — run `51944560987`.
- Documentation Governance — run `51944560963`.
- Security and maintenance research — run `51944560957`.
- Push on main orchestration — run `51944560167`.

ونجح تشغيل Security and maintenance research إضافي على SHA نفسه في 2026-12-27 — run `52130043364`. نتائج هذه التشغيلات مرتبطة بذلك SHA ونطاق كل Workflow فقط؛ لا تثبت وجود Unity/Android أو الشبكة الإنتاجية أو اختبار حمل 1,000 عميل.

### طلبات الدمج والمهام المفتوحة في 2026-12-27

- **PR #197** (`feat/domain-aggregate-change-version`) يضيف Domain AggregateChangeVersion واختبارات مركزة. رأسه `63f39bf5df57560b454a2cc8ec9af673997e5027` اجتاز التشغيلات العشرة المرصودة، لكنه ما زال Draft وغير مدمج؛ والمؤشر ليس transaction ولا rollback ولا Host StateRevision.
- **PR #202** يجمع تغييرات التقنية والتوسع والاستراتيجية. الرأس `15f6891968eb8d45e7c4903b746504947d524b3b` كان CI عليه قيد التشغيل وقت تحديث هذا السجل؛ لا تنسب إليه نجاح الرأس السابق بعد تغيّره. PR #192 و#199 و#200 ما زالت طلبات منفصلة مفتوحة إلى أن تتم مراجعة وتسوية التكامل.
- **PR #195** يحتوي حالياً على ثلاثة ملفات placeholders فقط (9 أسطر مضافة)، ولا ينفذ typed handlers أو dispatch أو persistence.
- **Issue #66** هو أعلى فجوة تنفيذية في Host: handlers typed، الفصل بين admission/mutation، سياسة commit/revision، الإسقاطات، failure semantics، وربط session/actor؛ بعض أوامره الحساسة محجوبة بقرار F-001-B.
- **Issue #30** يبقي قرار adapter/provider مفتوحاً. نتائج benchmark الحالية in-memory وليست قياساً لشبكة فعلية.
- **Issue #201** يتتبع عدم وجود حماية فعالة حالياً لفرع main.

### Git والحماية والتحقق المحلي

- المستودع عام، والفرع الافتراضي `main`. أعادت قراءة الفرع الحية `protected=false` و`protection.enabled=false`، وقراءة rulesets مع `includes_parents=true` أعادت قائمة فارغة. لذلك لا توجد حماية فرع فعالة ظاهرة عبر GitHub API في 2026-12-27؛ راجع Issue #201.
- سياسة المشروع المعتمدة ما زالت تتطلب فروع عمل وPull Requests، وتمنع الدفع المباشر وforce-push وإعادة كتابة التاريخ، حتى عند غياب حماية GitHub الإدارية.
- لم يتم تعديل إعدادات الحماية أو حذف فروع أو دمج طلبات سحب في هذه المراجعة.
- **التحقق المحلي: UNABLE TO RUN** في بيئة هذه الجلسة؛ .NET SDK غير متاح وتعذر clone من GitHub. لا تُسجل اختبارات محلية ناجحة.

### ترتيب العمل الحالي

1. إعادة تفعيل حماية `main` والتحقق من required checks وPR review وفق Issue #201 قبل أي merge.
2. مراجعة PR #197 مستقلاً؛ عدم ادعاء atomicity من AggregateChangeVersion.
3. تنفيذ أجزاء #66 غير المحجوبة، مع إبقاء F-001-B وسياسات المنتج دون افتراض أو اعتماد تلقائي.
4. حسم عقود Host projection وStateRevision وVitality/lifecycle mapping قبل نشر snapshots.
5. تنفيذ spike نقل واقعي على Unity/Android بعد وجود بيئة بناء فعلية، ثم تحديث ADR-107 بالأدلة.
6. عدم بدء persistence أو reconnect policy أو human playtest قبل بوابات D-04/F-003 وD-R3 وD7/D8.


## متابعة تشغيلات PRs بعد فتح PR #203 — 2026-12-27

- PR #202، الرأس `15f6891968eb8d45e7c4903b746504947d524b3b`: اكتملت التشغيلات العشرة المرصودة بنجاح (فحوص PR، تشغيل security research على push، وdynamic PR run). داخل run `52134707297` نجح job `Dependency Review`؛ job `Dependency Review Availability` متخطٍ لأن المستودع عام. هذا تحقق خاص بهذا الرأس.
- PR #197، الرأس `63f39bf5df57560b454a2cc8ec9af673997e5027`: اكتملت التشغيلات العشرة المرصودة بنجاح؛ بقي PR مسودة ولم يدمج.
- PR #203، الرأس الذي فُحص `8adab19a11275f242f774f76256c4a6316ea615e`: نجح Documentation Governance وSecurity & Workflow Hardening؛ كانت Branch lifecycle policy وCore CI وDomain/Python CI وServer Runtime CI وPython Quality قيد التنفيذ، وكان Security research وdynamic PR run في الانتظار. لا تسجل PR #203 كاجتياز كامل قبل ظهور نتيجة كل تشغيل على رأسه النهائي.
- بعد إنشاء فرع PR #203 أصبح عدد الفروع الظاهرة 11، وعدد Pull Requests المفتوحة 7 (#203 و#202 و#197 و#200 و#199 و#192 و#195)، وجميعها Draft. لا تحذف أي فرع أو تغلق أي PR لمجرد التكرار الظاهري؛ يجب حسم الدمج ومراجعة التداخل أولاً.


## إعادة تحقق وملخص H2 — 2026-12-27 17:09 UTC

**مرجع main:** `62ddf142ba6369ae35d4e44138979ffd6ff6f9de` (لم يتغير عند إعادة التحقق).  
**التمييز الحاكم:** جميع التغييرات التالية ما زالت على فروع PR، ولا توجد منها تغييرات مدمجة في `main`.

### طلبات الدمج المفتوحة

أعادت قراءة GitHub API في 2026-12-27 تسعة طلبات سحب مفتوحة، وجميعها Draft:

| PR | الموضوع | الرأس | الحالة |
|---:|---|---|---|
| #205 | H2: credential-to-session binding عبر TrustedMatchRuntime mailbox | `eb4175157c3ef49869115611ec23b4d85e811d56` | CI PASSED؛ Draft / unmerged |
| #204 | invariants لنتيجة CredentialVerificationResult | `a6219f939e0a01bdd9c3cb55b008be35d0ac1fe1` | CI PASSED؛ Draft / unmerged |
| #203 | تحديث حالة المشروع والمعمارية والحوكمة | `bd8f0b3eb13018c2ebceef35cbe4a420f8627f05` | Draft / unmerged |
| #202 | تدقيق التقنية والتوسع واستراتيجية المنتج | `15f6891968eb8d45e7c4903b746504947d524b3b` | CI PASSED؛ Draft / unmerged |
| #197 | Domain AggregateChangeVersion | `63f39bf5df57560b454a2cc8ec9af673997e5027` | CI PASSED؛ Draft / unmerged |
| #200 | استراتيجية المنتج والنمو | لم يتغير في هذه المراجعة | Draft / unmerged |
| #199 | الجاهزية للتوسع والاعتمادية | لم يتغير في هذه المراجعة | Draft / unmerged |
| #192 | سجل إعادة استخدام التقنية وتدقيق الاعتماديات | `bbdbf920ea66c2fb9758fef8e70ad3e7a5fd1d47` | CI PASSED؛ Codacy triage مفتوح |
| #195 | ملاحظات Host أولية | لم يتغير في هذه المراجعة | Draft / unmerged؛ placeholders فقط |

عدد الفروع الظاهرة 13 بما فيها `main`. لم تُحذف فروع ولم تُدمج طلبات سحب.

### تحقق PR #204 — ADR-111 result invariants

الرأس الدقيق `a6219f939e0a01bdd9c3cb55b008be35d0ac1fe1` اجتاز 10 تشغيلات Actions مرصودة. نتائج NUnit من سجلات CI: Core 277/277، Domain 96/96، Host 44/44، Server Runtime 65/65؛ صفر فشل وصفر تخطٍ في هذه التجميعات. PR #204 بقي Draft ومفتوحاً، ولم يغيّر `main`.

### تحقق PR #205 — شريحة H2

الرأس النهائي `6dd65cf5b146d62b2464593d3805bb52e815aec2` اجتاز 12 تشغيل Actions مرصودة بنجاح، بما فيها Core/Domain/Host/Server Runtime وPython Quality وDocumentation Governance وSecurity/Workflow وBranch Lifecycle وDependency Review/Research وCodeQL/dynamic PR.

نتائج NUnit الفعلية من سجلات exact-head CI:
- Core: 277/277.
- Domain: 96/96.
- Server Runtime: 65/65.
- Host: 62/62.

جميعها صفر Failed وصفر Skipped. كما نجحت parity scenarios (C# مقابل Python مقابل golden)، وفحوص محاكي Python، وإحصاءات balance sweep، وافتراضات bot-voting، وفحوص CLI وtransport contract وsimulated-playtest smoke، مع توليد ورفع artifacts. هذه اختبارات آلية استكشافية، وليست اعتماداً للتوازن ولا اختبار لعب بشري.

**نطاق H2 المنفذ على فرع PR #205 فقط:**
- خدمة Host تربط نتيجة verifier بجلسة Pending مستخرجة من `TransportConnectionId` خادمي؛ لا يقبل المسار SessionId أو ActorId من payload.
- المصادقة تمر عبر mailbox المالك نفسه في `TrustedMatchRuntime`، لا عبر استدعاء جانبي خارج حلقة المباراة.
- التحقق من تطابق CoreComposition بين session/membership registries، والتأكد من exact registry backing، وربط الخدمة بمالك Runtime المحدد.
- حد حجم payload مطلوب من configuration ونسخ payload قبل enqueue، ثم إعادة التحقق من connection/session قبل تحويل الحالة إلى Authenticated.
- `TryAddAuthenticatedPlayer` يستخرج ActorId من الجلسة المصادق عليها، ويولّد Domain Player Guid خادمياً، ثم ينفذ roster validation وCore membership وActorId→Domain Player mapping و`Domain.Match.AddPlayer` داخل mailbox واحد.
- `TryExecuteForAuthenticatedConnection<T>` يستخرج ActorId من الاتصال المرتبط بجلسة Authenticated، ثم يعيد التحقق من membership والهوية ولاعب Domain داخل mailbox قبل تنفيذ trusted Host delegate؛ لا يقبل ActorId أو SessionId من المستدعي.
- `TryDetachConnection` يمرر الفصل عبر mailbox ويطبق Core semantics الحالية فقط: Pending→Closed وAuthenticated→Disconnected، دون إزالة Domain Player أو اختيار سياسة reconnect/roster/vote.
- اختبار ترتيب يثبت أن detach الموضوع في الطابور قبل authenticated Host operation يجعل العملية اللاحقة تفشل دون استدعاء delegate.
- أخطاء verifier تفشل مغلقاً دون كشف تفاصيل الاستثناء.

**ما لم يُنفذ:** لا provider حقيقي، ولا transport listener أو connection-ID allocator، ولا account store أو rate limiting/lockout، ولا session persistence أو durable Session→Domain Player mapping، ولا reconnect/multi-session policy، ولا typed gameplay handlers أو gameplay authorization. `TryExecuteForAuthenticatedConnection<T>` يقبل trusted Host delegate فقط؛ F-001-B ما زال شرطاً سابقاً لأي typed gameplay command. ربط ActorId بـDomain Player في PR #205 process-local فقط ولا يستمر بعد restart. verifier الحالي synchronous ويجب أن يظل bounded/local؛ provider بعيد يحتاج تصميماً async مستقلاً. لا يعني H2 أن نظام المصادقة إنتاجي.

### حالة main والحوكمة

إعادة التحقق الحية أعادت `protected=false` و`protection.enabled=false` للفرع `main`. لذلك ما زال Issue #201 مفتوحاً لإعادة تفعيل الحماية. نتائج CI الخضراء لا تحل محل حماية الفرع أو مراجعة بشرية مستقلة. لم يُدمج #204 أو #205 في main.

### أولويات التنفيذ المحدّثة

1. استعادة حماية `main` والتحقق من required checks وPR review وفق #201 قبل أي merge.
2. إبقاء #204 و#205 Draft حتى المراجعة البشرية المستقلة؛ عدم اعتبار H2 مصادقة إنتاجية.
3. مواصلة #66 بما لا يعتمد على F-001-B: تحديد إسقاطات القراءة وStateRevision/commit contract، مع عدم اختراع قواعد Gameplay.
4. إبقاء F-001-B وD-04/F-003 وD-R3 وD5b/D6 وD7/D8 بوابات مستقلة كما هي.
5. عدم بدء Unity/Android/network provider production work قبل بيئة بناء فعلية وقرار ADR/اختبار مقارن.


### تحقق PR #203 بعد توثيق H2 — 2026-12-27

الرأس `b764cde13fafeef4cad6146e41c53cf2d089fd92` اجتاز 11 تشغيل Actions مرصودة بنجاح: Documentation Governance، Core CI، Domain and Python CI، Server Runtime CI، Python Quality، Security & Workflow Hardening، Security and maintenance research، Branch lifecycle policy (تشغيلان)، dynamic PR run، وpush security research.

نتائج NUnit من سجلات exact-head:
- Core: 277/277.
- Domain: 96/96.
- Server Runtime: 65/65.
- Host: 36/36.
كلها دون Failed أو Skipped. كما نجحت parity C#/Python/golden، محاكي Python، sweeps الاستكشافية، simulated-playtest CLI/smoke وتوليد/رفع evidence، وفحوص النقل والأمن.

هذه نتيجة توثيق PR #203 على فرعه فقط؛ لا تعني أن محتواه أو PR #204/#205 أصبح في `main`.