# الحالة التشغيلية للمستودع — 2026-12-19

هذه لقطة موثقة للحالة الحية على `main` عند `b2400bb825582ba9d60df1e5c78d453a21392618`. أُخذت قبل فتح PR التوثيق الذي يضيف هذا السجل؛ لا تستبدل اللقطات السابقة ولا تمحو تاريخ Git.

## الحالة الأساسية والحوكمة

- قبل فتح PR التوثيق: كان `main` الفرع الدائم الوحيد على GitHub، ولم تكن هناك PRs مفتوحة. الفروع المؤقتة لطلبات السحب مسموحة، وتحذف بعد الدمج عندما يكون `delete_branch_on_merge=true`.
- إعداد حماية `main` المقروء مباشرة عبر GitHub API يفرض PR إلى الفرع، ويشترط تحديث الفرع إلى أحدث قاعدة (`strict=true`). إنفاذ القاعدة على المسؤولين مفعّل؛ الدفع القسري وحذف الفرع غير مسموحين. عدد الموافقات المطلوبة هو صفر، ولا يشترط Code Owner review.
- الفحوص الإلزامية الثمانية، بأسمائها الدقيقة:
  1. `Build and test standalone Core`
  2. `Build and test Server Runtime`
  3. `Domain (.NET 10) and simulator regressions (Python)`
  4. `Ruff Lint & Format Check`
  5. `Validate pull request branch policy`
  6. `CodeQL`
  7. `Gitleaks Pull Request / Push Scan`
  8. `Codacy Static Code Analysis`
- تطبيقات checks المقروءة: GitHub Actions `app_id=15368`، CodeQL `app_id=57789`، وCodacy Production `app_id=56611`. أُدرج Codacy كبوابة ثامنة بعد ثبات سياقه على PRs المدمجة #151 و#154 و#156 و#157 و#158 و#167.
- إعداد GitHub `delete_branch_on_merge=true`. سياسة المشروع تظل تمنع الدفع المباشر إلى `main` وإعادة كتابة التاريخ، سواء تغيرت إعدادات GitHub أم لا.

## أدلة التشغيل على SHA الأساس

أظهرت check-runs المرتبطة بـ`b2400bb825582ba9d60df1e5c78d453a21392618` نجاح Core وServer Runtime وDomain/Python وRuff وتحليلات CodeQL للغات C# وPython وActions وفحوص Gitleaks (بما فيها مسح التاريخ الكامل) وactionlint وzizmor وتدقيق الوثائق. `Dependency Review` متخطٍ على حدث push؛ لا يُسجل ذلك كنجاح للفحص على حدث PR. نتائج Codacy على رؤوس PRs المشار إليها أعلاه منفصلة عن check-runs الخاصة بدمج `main`.

أُجري تحقق محلي مستقل على clone نظيف عند SHA نفسه، ببيئة .NET SDK 10 وPython 3.12.3 وأدوات Python المثبتة حسب الإصدارات المقفلة في CI:

| الفحص | النتيجة |
|---|---|
| `dotnet build CostOfStaying.sln -c Release --no-restore` | نجاح |
| NUnit: Core / Domain / Host / Server Runtime | 96 + 63 + 275 + 32 = **466/466 ناجحة** |
| `tools/github_workflow_tests` | **30/30 ناجحة** |
| `tools/repo_boundary_tests` | **6/6 ناجحة** |
| `compileall` لمجلدي الأدوات المحددين في CI | نجاح |
| `ruff format --check tools/` | نجاح؛ 25 ملفاً منسقاً |
| `ruff check tools/` | نجاح؛ لا مخالفات |
| `tests/parity/run_scenarios.py` | **7/7 سيناريوهات ناجحة** |
| `tools/docs_audit.sh` | نجاح؛ 263 وثيقة Markdown، بلا روابط مكسورة، وكلها قابلة للوصول من الفهرس |

هذه النتائج مقيدة بالـSHA والبيئة المذكورين. لا تثبت وجود مشروع Unity أو بناء Android أو مزود نقل/خادم إنتاجي أو جلسات لعب بشرية.

## إعدادات التنبيهات وحدود القراءة

- أعاد `GET /repos/ar-and-you/CostOfStaying/vulnerability-alerts` الرمز `204 No Content`، وهو دليل أن Dependabot vulnerability alerts مفعّلة.
- أعاد `GET /repos/ar-and-you/CostOfStaying/automated-security-fixes` القيمة `enabled=true`.
- أعادت قوائم Dependabot alerts وCode Scanning alerts وSecret Scanning alerts `403 Resource not accessible by integration`. لذلك محتوى هذه القوائم وعدد التنبيهات **غير معلومين**؛ ولا يجوز وصف أي منها بأنه خالٍ.

## الأعمال والقرارات التي تبقى مفتوحة

كانت Issues المفتوحة في لقطة الفحص: #30 و#33 و#34 و#66 لأعمال Host/transport والقياس، و#144 لتعارض ترقيم ADR الذي يتطلب اتباع قرار الحوكمة، و#146 لتدقيق أمني يظل فيه محتوى التنبيهات مجهولاً. يبقى تنفيذ typed gameplay handlers مشروطاً باعتماد F-001-B؛ كما تبقى قرارات D-R1..D-R7 وD-04/F-003 وD5a/D5b وD6 وD9 وغيرها وفق سجل القرارات. لا تعتمد هذه الوثيقة قواعد لعب أو سياسة احتفاظ أو مزود نقل، ولا تسمح ببدء لعب بشري قبل استيفاء بواباته.

للقواعد والقرارات الحية، راجع [سجل القرارات المفتوحة](../governance/OPEN_DECISION_REGISTER.md)، و[سياسة Git والدمج](../governance/GIT_AND_MERGE_POLICY.md)، و[أدوات GitHub](GITHUB_TOOLING.md). جميع نتائج API وCI في هذه الوثيقة لقطات مؤرخة؛ أعد قراءتها قبل أي قرار لاحق.


---

## ملحق الحالة الحية — 2026-12-27

**مرجع التحقق:** `main@62ddf142ba6369ae35d4e44138979ffd6ff6f9de`.  
هذا الملحق أحدث من لقطة 2026-12-19 في أعلى الوثيقة، ولا يغيّر نتائجها التاريخية أو SHA الذي اختُبرت عليه.

### الحالة الإدارية الحية

- GitHub Repository API يعيد `visibility=public`، و`main` هو الفرع الافتراضي.
- `GET /branches/main` يعيد `protected=false` و`protection.enabled=false`.
- `protection.required_status_checks.enforcement_level=off` مع `contexts=[]` و`checks=[]`.
- `GET /rulesets?includes_parents=true` يعيد `[]`.
- الاستنتاج: لا تظهر حماية فعالة على `main` عبر واجهات API التي تمت قراءتها في 2026-12-27. لذلك فإن حالة الحماية وrequired checks الواردة في لقطة 2026-12-19 تاريخية وقد تجاوزها التحقق الأحدث.
- سياسة المشروع نفسها لم تتغير: العمل عبر فروع وPull Requests؛ لا دفع مباشر ولا force-push ولا إعادة كتابة التاريخ. Issue #201 يتتبع إعادة تفعيل الحماية والتحقق منها. لم يتم تعديل الإعدادات الإدارية في هذه المراجعة.

### CI المرتبط بـmain

نجحت تشغيلات 2026-12-26 على SHA الدقيق أعلاه:
 
| Workflow | Run ID | النتيجة |
|---|---:|---|
| Domain and Python CI | 51944560921 | success |
| Core CI (.NET 10) | 51944561010 | success |
| Server Runtime CI (.NET 10) | 51944560988 | success |
| Security & Workflow Hardening | 51944560987 | success |
| Documentation Governance | 51944560963 | success |
| Security and maintenance research | 51944560957 | success |
| Push on main orchestration | 51944560167 | success |

نجح كذلك Security and maintenance research على SHA نفسه في run `52130043364` بتاريخ 2026-12-27. لا تنقل نجاح أي تشغيل إلى SHA آخر، ولا تعامل فحصاً متخطياً على حدث push كأنه Dependency Review ناجح على PR.

### Pull Requests المفتوحة وقت التحقق

| PR | الحالة | الملاحظة |
|---:|---|---|
| #197 | Draft / open | Domain AggregateChangeVersion؛ CI المرصود ناجح على الرأس `63f39bf5df57560b454a2cc8ec9af673997e5027`؛ لم يدمج ولا يثبت atomic rollback |
| #202 | Draft / open | دمج توثيقي مقترح للتقنية والتوسع والاستراتيجية؛ يجمع أعمال #192/#199/#200 |
| #200 | Draft / open | استراتيجية المنتج والنمو؛ فرضيات وليست بيانات تحقق سوقي |
| #199 | Draft / open | تدقيق التوسع والاعتمادية؛ لا يوجد اختبار حمل 1,000 عميل |
| #192 | Draft / open | سجل إعادة استخدام التقنية وتدقيق الاعتماديات ودليل التنفيذ؛ يجري استيعاب محتواه في #202 |
| #195 | Draft / open | ثلاثة ملفات placeholders فقط؛ لا تنفيذ برمجي لـHost typed handlers |

كان رأس PR #202 هو `15f6891968eb8d45e7c4903b746504947d524b3b` وCI بدأ عليه في وقت إعداد هذا الملحق؛ لم تُسجل نتيجته النهائية هنا.

### Issues المفتوحة ذات الأولوية

- #66: Host typed command execution وatomic mutation/failure semantics وsnapshot/revision.
- #30: authoritative transport prototype وقرار adapter/provider.
- #201: إعادة تفعيل حماية main والتحقق من إعداداتها الحية.
- #193: مراجعة قانونية لتاريخ MIT ومساهمات الملكية الفكرية وخيارات الترخيص المستقبلي.
- #194: فرز Codacy findings على PR #192؛ لا تخمّن remediation دون rule/file/line evidence.

### الفروع والأعمال غير المدمجة

كانت هناك عشرة فروع ظاهرة بما فيها `main` عند الفحص. لم يُحذف أي فرع؛ بعض الفروع مرتبطة بطلبات السحب المفتوحة أو أعمال التكامل. لا يثبت `protected=false` أن حذف فرع آمن، ولا يبرر حذف فرع مفتوح أو force-push.

### حدود التحقق

- لا يوجد في هذه الجلسة clone محلي أو .NET SDK؛ الاختبارات المحلية **UNABLE TO RUN**.
- نجاح GitHub Actions أعلاه هو الدليل التنفيذي المتاح على SHA المحدد فقط.
- لم يثبت Unity Editor project أو Android/IL2CPP build أو Dedicated Server أو transport provider أو backend أو persistence/recovery.
- لا توجد جلسات لعب بشرية موثقة؛ محاكاة Python وسجلات playtest الآلية لا تحقق D8.
- ظلت قوائم بعض التنبيهات الأمنية غير مقروءة في لقطات سابقة بسبب 403؛ لا يُعلن خلوها دون قراءة ناجحة وحديثة.


### متابعة حالة الفروع وCI — 2026-12-27

- أصبح عدد الفروع 11 بعد إنشاء فرع `docs/current-repository-state-2026-12-27` لطلب الدمج #203.
- توجد 7 PRs مفتوحة وجميعها Draft: #203 و#202 و#197 و#200 و#199 و#192 و#195.
- PR #202: جميع التشغيلات العشرة المرصودة على الرأس `15f6891968eb8d45e7c4903b746504947d524b3b` نجحت؛ job Dependency Review نجح في run `52134707297`.
- PR #197: جميع التشغيلات العشرة المرصودة على الرأس `63f39bf5df57560b454a2cc8ec9af673997e5027` نجحت.
- PR #203: على الرأس `8adab19a11275f242f774f76256c4a6316ea615e` نجح Documentation Governance وSecurity & Workflow Hardening؛ كانت بقية فحوص PR قيد التنفيذ/الانتظار في آخر قراءة. أعد التحقق من الرأس النهائي قبل أي وصف لاكتمال CI.


---

## ملحق إعادة التحقق — 2026-12-27 17:09 UTC

**المصدر الحي:** GitHub API. **main:** `62ddf142ba6369ae35d4e44138979ffd6ff6f9de`.  
هذه لقطة أحدث من الملحقات السابقة في هذه الوثيقة؛ لا تعيد كتابة التاريخ ولا تنسب نتائج فحص إلى SHA مختلف.

### Git والحماية

- الفرع الافتراضي `main` لا يزال عند SHA أعلاه.
- `protected=false` و`protection.enabled=false`، مع required checks غير مفروضة. Issue #201 لا يزال مفتوحاً.
- سياسة المشروع نفسها تفرض branch + PR وتمنع direct push/force-push، حتى مع غياب enforcement الإداري.
- لم تتغير إعدادات الحماية في هذه المتابعة.

### الفروع وطلبات السحب

أعادت قراءة GitHub API تسعة PRs مفتوحة وكلها Draft، و13 فرعاً ظاهراً بما فيها `main`:

| PR | الرأس | النطاق | CI الحالي |
|---:|---|---|---|
| #205 | `eb4175157c3ef49869115611ec23b4d85e811d56` | H2 credential-to-session binding داخل Host mailbox | PASSED؛ لم يدمج |
| #204 | `a6219f939e0a01bdd9c3cb55b008be35d0ac1fe1` | ADR-111 credential result invariants | PASSED؛ لم يدمج |
| #203 | `bd8f0b3eb13018c2ebceef35cbe4a420f8627f05` | تحديث الحالة/المعمارية/الحوكمة | Draft؛ التحديث الحالي يُختبر بعد توثيقه |
| #202 | `15f6891968eb8d45e7c4903b746504947d524b3b` | technology/scale/product documentation | PASSED؛ لم يدمج |
| #197 | `63f39bf5df57560b454a2cc8ec9af673997e5027` | Domain AggregateChangeVersion | PASSED؛ لم يدمج |
| #200 | — | استراتيجية المنتج والنمو | Draft / open |
| #199 | — | تدقيق التوسع والاعتمادية | Draft / open |
| #192 | `bbdbf920ea66c2fb9758fef8e70ad3e7a5fd1d47` | technology reuse/dependency/execution docs | CI PASSED؛ Codacy remains open |
| #195 | — | Host notes placeholders | Draft / open؛ ليس تنفيذ Host مكتمل |

لا تحذف فروعاً أو تغلق PRs لمجرد التداخل. يجب أولاً تسوية الملكية والتغييرات المتداخلة ومراجعة كل diff.

### H2 — التحقق من بيانات الاعتماد وربط الجلسة

PR #205 ينفذ شريحة H2 على فرعه فقط. الرأس الحالي `6dd65cf5b146d62b2464593d3805bb52e815aec2` اجتاز 12 تشغيل Actions مرصودة. يشمل H2 credential/session binding وانضمام Domain roster وتنفيذ Host operations من اتصال Authenticated وفصل الاتصال، وجميعها داخل mailbox. نتائج NUnit:
- Core 277/277.
- Domain 96/96.
- Server Runtime 65/65.
- Host 62/62.
كل تجميع: صفر Failed وصفر Skipped.

يشمل الدليل أيضاً parity C#/Python/golden، ومحاكي Python وbalance sweep وbot-voting وtransport-contract وsimulated-playtest CLI/smoke/artifact. هذه نتائج آلية/استكشافية، وليست لعباً بشرياً أو اعتماد توازن.

حدود التنفيذ: لا verifier provider حقيقي أو ingress/listener، لا connection allocator، لا persistence أو account store أو lockout/rate limit، لا reconnect/multi-session policy أو typed gameplay handlers. يربط `TryAddAuthenticatedPlayer` ActorId المعتمد بهوية Domain Player عبر mapping process-local داخل عمر runtime فقط؛ لا يوجد durable mapping أو recovery بعد restart. `TryExecuteForAuthenticatedConnection<T>` يقبل trusted Host delegate فقط ولا يحل محل F-001-B أو typed gameplay command catalogue. `TryDetachConnection` يطبق Core lifecycle transitions فقط ولا يقرر آثار roster/vote/reconnect. اختبار ترتيب يؤكد رفض operation المدرجة بعد detach دون استدعاء delegate. الخدمة synchronous ولا تناسب موفر شبكة بطيئاً أو I/O؛ يلزم تصميم async مستقل عند اختيار provider. لم يدخل أي جزء من PR #205 إلى main.

### ADR-111 — نتيجة verifier

PR #204 يحكم invariants لنتيجة credential verifier. الرأس الدقيق `a6219f939e0a01bdd9c3cb55b008be35d0ac1fe1` اجتاز 10 تشغيلات Actions المرصودة، مع نتائج NUnit Core 277 وDomain 96 وHost 44 وServer Runtime 65، دون فشل أو تخطٍ. لا provider أو ingress فعلي في هذا PR. PR #204 ما زال Draft وغير مدمج.

### ترتيب العمل

1. Issue #201: إعادة تفعيل حماية main والتحقق من required checks.
2. المراجعة البشرية المستقلة لـ#204 و#205 قبل أي merge.
3. Issue #66: مواصلة projection/StateRevision/commit semantics، مع إبقاء F-001-B خارج التنفيذ حتى اعتماد المالك.
4. لا persistence/reconnect قبل D-04/F-003 وD-R3.
5. لا اختيار شبكة إنتاجية قبل spike واقعي وقرار D5b/ADR-107؛ benchmark in-memory لا يكفي.
6. Unity/Android/Playtest بشري تبقى بوابات لاحقة؛ لا يوجد بناء Unity/Android أو جلسات بشرية مثبتة.

### حدود التحقق

- اختبارات محلية: **UNABLE TO RUN** بسبب غياب .NET SDK/clone في جلسة التنفيذ.
- GitHub Actions هي أدلة التشغيل المتاحة، وكل نتيجة مربوطة بالرأس الدقيق المذكور.
- لم يتغير SHA لـmain أثناء هذه المتابعة، ولم يُدمج أي PR من هذه المجموعة.


### أدلة CI على PR #203 بعد توثيق H2 — 2026-12-27

الرأس `b764cde13fafeef4cad6146e41c53cf2d089fd92` اجتاز 11 تشغيل Actions مرصودة بنجاح (PR workflows، dynamic PR run، وpush security research).

نتائج NUnit:
- Core: 277/277؛ صفر فشل/تخطٍ.
- Domain: 96/96؛ صفر فشل/تخطٍ.
- Server Runtime: 65/65؛ صفر فشل/تخطٍ.
- Host: 36/36؛ صفر فشل/تخطٍ.

نجحت كذلك parity scenarios، محاكي Python، balance sweeps، bot-voting assumptions، transport measurement contract، simulated-playtest CLI/smoke وتوليد/رفع evidence. هذه أدلة آلية على رأس PR #203 فقط، وليست على main، ولا تمثل human playtest أو اعتماد توازن.
