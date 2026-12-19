# خريطة الأدوات — الموجود والفجوات

> تنبيه حوكمي: أرقام ADR المشار إليها في نسخ سابقة هي مواد أرشيفية ما لم توجد في `docs/adr/` بحالة مقبولة على `main`.

**لقطة بداية مراجعة PR #14 (2026-11-29):** `5949e915626c87cf10259782bdf063527206305e`. نتائجها تاريخية ولا تصف الحالة الحالية.

## الحالة الحية — 2026-12-19

`main` عند SHA `b2400bb825582ba9d60df1e5c78d453a21392618`. حماية الفرع مفعّلة وتفرض PR و`strict=true` وثمانية checks؛ إنفاذ المسؤولين مفعّل، force push والحذف ممنوعان، وعدد الموافقات المطلوبة صفر. الفروع التلقائية بعد الدمج مفعّلة. راجع [سجل الحالة التشغيلية](REPOSITORY_STATE_2026-12-19.md) للأسماء ونتائج التحقق. تدقيق محلي نظيف على هذا SHA نجح: build، NUnit 466/466، Python workflow tests 30/30، boundary 6/6، Ruff، parity 7/7، وتدقيق 263 وثيقة.

قوائم Dependabot وCode Scanning وSecret Scanning أعادت 403 في القراءة الحالية؛ محتواها مجهول وليس خالياً. vulnerability alerts وautomated security fixes مفعّلان. أدلة PR والتشغيلات في الصفوف والتقارير التالية تبقى مقيدة بتاريخها وSHA الخاص بها.

| المجال | الموجود | ما لا يثبته |
|---|---|---|
| Git/GitHub | حماية `main` الحالية تتطلب PR وثمانية status checks بأسماء موثقة في سجل 2026-12-19؛ قواعد الإنفاذ والحذف موضحة في القسم أعلاه | لا يعني ذلك أن الموافقات البشرية مطلوبة من GitHub (العدد المطلوب صفر)، ولا يثبت أي صلاحيات/تنبيهات لم تُقرأ |
| Domain | C# `netstandard2.1` واختبارات NUnit/.NET 10 | لا يثبت تشغيل خادم أو Unity |
| Core | C# `netstandard2.1` وخدمات/عقود واختبارات NUnit/.NET 10 | لا يثبت دمج قواعد Domain داخل Core |
| Domain/Python CI | `ci.yml`؛ run `45283036745` `completed/success` على SHA `589e3be` | يثبت الوظائف المحددة في workflow فقط؛ لا يثبت الأمن أو التوازن أو الشبكة |
| Core CI | `core-ci.yml`؛ run `45283036869` `completed/success` على SHA `589e3be` | يثبت بناء واختبارات Core المحددة فقط؛ لا يثبت Unity أو server integration |
| CodeQL | تشغيل إعداد افتراضي ديناميكي `45283036409` `completed/success` على SHA `589e3be` | لا يوجد workflow متتبع؛ نجاح التشغيل لا يثبت خلو التنبيهات |
| محاكي Python | simulate/presets/sweep/test | لا يمثل قواعد C# ولا توازناً معتمداً |
| Playtest harness | جلسات محاكاة | ليست جلسات بشرية |
| Security / Python quality | PR #15 head `80f858d` نجح فيه Gitleaks PR scan وactionlint وzizmor وRuff؛ فحص تاريخ مستقل على فرع تحقق فحص 713 commits دون اكتشافات | full-history run `46625311967`؛ يلزم تكراره على main بعد الدمج |

## ملاحظات وفجوات اللقطات التاريخية حتى 2026-12-01

Gitleaks وactionlint وzizmor وRuff أضيفت في PR #15 ونجحت فحوص PR scan/lint على SHA `80f858db781f016c064a858608438712ceb54174`. فحص تاريخي منفصل على فرع تحقق `be43396316a50bc961b3afec4698fac22cd0718b` شمل 713 commits (~5.24 MB) دون اكتشافات (run `46625311967`); كرره على main بعد الدمج. لا تُسجل الأدوات كفعالة على main قبل الدمج. PR #16 head `115408b916b9b22eff862def19fb2958c49c9fef` نجح في Core/Domain/Python/Docs/security وCodacy؛ أضيف MatchId إلى SessionRegistry واختبارات تمنع مشاركته بين compositions. يظل ذلك دليلاً على فرع PR فقط، لا على main. ما زالت CODEOWNERS وفحوص network integration وUnity Test Framework وبناء/أداء Android وDedicated Server وBackend وhuman playtest غير متاحة/غير منفذة. Secret scanning وPush protection مفعّلان في فحص 2026-11-24. كانت تنبيهات Dependabot ورسم الاعتماديات مسجلتين على أنهما مفعّلان في فحص 2026-11-22، لكن لم يُعد فحص إعداد التنبيهات؛ كما تعذرت قراءة قائمة التنبيهات في 2026-11-24 بسبب `403 Resource not accessible by integration`، ولا يُعرف محتواها أو عددها. Dependabot security updates معطّلة ولا يوجد `dependabot.yml`. تعذرت أيضاً قراءة تنبيهات Code Scanning بسبب 403. رفض GitHub الدفع المباشر إلى `main` في 2026-12-01 وأكد الحماية واشتراط 3/3 status checks؛ endpoint تفاصيل الحماية ما زال يعيد 403، لذلك لا تُخمن أسماء الفحوص أو تفاصيل القاعدة.

قبل إضافة أي أداة: وثّق سبب الحاجة، الترخيص، الإصدار المثبت، صلاحيات التشغيل، مسارات CI، وكيفية التعامل مع false positives. لا تضف خدمة مدفوعة بلا موافقة مالك.


## فحص ثابت لسلامة Workflows

أضيفت `tools/github_workflow_tests/` واختباراتها ضمن `ci.yml` باستخدام Python standard library فقط. تتحقق من:
- صلاحية `contents: read` على مستوى Workflow.
- تثبيت مراجع Actions على SHA كامل من 40 خانة.
- timeout موجب لكل Job.
- تعطيل `persist-credentials` في خطوات checkout.
- عدم إدخال `pull_request_target` أو `workflow_run` دون مراجعة أمنية مستقلة.

هذا فحص ثابت ضيق لنمط الملفات الحالية؛ لا يحل محل actionlint أو zizmor أو قراءة إعدادات GitHub أو Secret Scanning، ولا يثبت سلامة runtime.


## تحقق حي حديث — 2026-11-27

على SHA `bfbed74ae24e8e5e49baff84e7a18b0e99b55807`: Domain/Python CI run 45918459199، Core CI run 45918459203، وDocumentation Governance run 45918459124 اكتملت جميعها بنجاح. Domain/Python شغّل أيضاً `tools/github_workflow_tests` ونجحت. CodeQL dynamic run 45918459371 كان قيد التنفيذ عند آخر قراءة؛ لا تُسجل له نتيجة نجاح بعد. راجع [GITHUB_TOOLING.md](GITHUB_TOOLING.md) لسجل التشغيلات والحدود.


## إعدادات GitHub — قراءة محدودة الصلاحيات (2026-11-27)

Branch protection endpoint أعاد 403، لكن محاولة تحديث `main` في 2026-12-01 رُفضت صراحةً لأن الفرع محمي ويتطلب 3/3 required status checks. تفاصيل القاعدة وأسماء الفحوص غير مقروءة. Repository rulesets أعادت `[]` ضمن نطاق القراءة. Endpoints الخاصة بتنبيهات Dependabot وCode Scanning وSecret Scanning غير متاحة؛ لا يمكن الجزم بوجود التنبيهات أو خلوها. Secret scanning وPush protection آخر حالة موثقة لهما تعود إلى 2026-11-24 ولم تُؤكد مجدداً. لم تُغيّر الإعدادات. التفاصيل في [GITHUB_TOOLING.md](GITHUB_TOOLING.md) وتقرير المرحلة 54.


## تحقق حي أحدث — 2026-11-27 — SHA `94b341a681930e875fdbeee6ff3ccecb77476a14`

- Domain/Python CI run 45919285815: Domain NUnit 62/62، Python simulator 11/11، وworkflow hygiene 6/6؛ success.
- Core CI run 45919285831: NUnit 248/248؛ success.
- Documentation Governance run 45919285865: success.
- CodeQL dynamic run 45919285741: C# وPython وActions جميعها completed/success.
- هذه نتائج على SHA المحدد فقط. CodeQL success لا يثبت خلو alerts؛ إعدادات branch protection وDependabot/Code Scanning/Secret Scanning alerts لا تزال غير قابلة للتحقق من صلاحيات التكامل الحالية.


## تحقق CI حي على رأس main — 2026-11-27 — SHA `60d15bc8f7aafb99f31ea2d61a6fd750719e53d8`

| الفحص | Run ID | Check run IDs | النتيجة |
|---|---:|---|---|
| Domain and Python CI | 45979032679 | 140440309145 | completed / success |
| Core CI (.NET 10) | 45979032628 | 140437943795 | completed / success |
| Documentation Governance | 45979032548 | 140440278573 | completed / success |
| CodeQL dynamic — C# / Python / Actions | 45979033244 | 140437951581 / 140437950908 / 140437951445 | completed / success |

جميع التشغيلات الأربعة أعلاه حدثت على SHA نفسه، وهو main HEAD في لقطة الفحص. نجاح Domain/Python وCore يثبت فقط الاختبارات المحددة في Workflows؛ ونجاح Documentation Governance يثبت فحوص الحوكمة المهيأة. اسم تشغيل CodeQL في Actions هو `Push on main`، لكن check-runs الفعلية تُظهر ثلاث وظائف Analyze (csharp/python/actions) مكتملة بنجاح. لا يثبت نجاح CodeQL خلو قائمة التنبيهات. كما لا يثبت أي من هذه التشغيلات وجود Unity أو Android build أو transport/network runtime أو Dedicated Server أو human playtest.
