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
