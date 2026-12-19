# ملحق تحقق حي — 2026-11-30

> هذا الملحق أحدث من لقطات 2026-11-27 أدناه، ولا يعيد كتابة نتائجها التاريخية.

## حالة ruleset الفعلية للفرع الافتراضي

- أعادت قراءة `GET /repos/ar-and-you/CostOfStaying/rulesets` قائمة تحتوي ruleset واحداً باسم `main`، ID `28387274`، `target=branch`، `source_type=Repository`، `enforcement=active`، والشرط `ref_name.include=["~DEFAULT_BRANCH"]`.
- القواعد المقروءة: منع حذف الفرع، منع non-fast-forward، اشتراط Pull Request مع موافقة واحدة على الأقل، إبطال الموافقات القديمة عند تحديث PR، واشتراط حل review threads.
- قائمة `required_status_checks` داخل ruleset **فارغة**؛ لذلك لا يوجد دليل أن Domain/Python وCore وDocumentation Governance مفروضة كـRequired Status Checks حتى الآن.
- `current_user_can_bypass=never`.
- `GET /branches/main/protection` ما زال يعيد 403 للتكامل المتاح؛ لا نستنتج منه أن branch protection التقليدي مفعّل أو معطل. قراءة organization-level rulesets لم تتوفر.
- **القرار التشغيلي:** الحماية repository-level ليست فارغة كما في اللقطات الأقدم؛ يوجد ruleset نشط لكنه لا يفرض checks المطلوبة. تبقى D3 مفتوحة جزئياً حتى يراجع مسؤول إداري القواعد الفعالة ويضبط أسماء الفحوص الثلاثة كـRequired Status Checks.

## قراءة حية لاحقة — 2026-12-19

تغلب هذه القراءة على وصف إعداد الحماية الوارد في الأقسام الأقدم، ولا تغير نتائجها التاريخية:

- `main` عند `b2400bb825582ba9d60df1e5c78d453a21392618`. قبل فتح PR التوثيق الحالي كان `main` الفرع الوحيد ولا توجد PRs مفتوحة.
- قرأت GitHub API حماية `main` مباشرةً: PR إلزامي، `strict=true`، إنفاذ المسؤولين مفعّل، الدفع القسري والحذف ممنوعان، و`required_approving_review_count=0`. سياقات الحماية الثمانية هي: `Build and test standalone Core`، `Build and test Server Runtime`، `Domain (.NET 10) and simulator regressions (Python)`، `Ruff Lint & Format Check`، `Validate pull request branch policy`، `CodeQL`، `Gitleaks Pull Request / Push Scan`، و`Codacy Static Code Analysis`. Codacy Production (`app_id=56611`) ثُبّت بعد ثبات السياق على PRs المدمجة #151 و#154 و#156 و#157 و#158 و#167.
- check-runs على SHA الأساس تثبت نجاح Core وServer Runtime وDomain/Python وRuff وتحليلات CodeQL وGitleaks PR/push ومسح التاريخ الكامل وactionlint وzizmor وتدقيق الوثائق. `Dependency Review` كان `skipped` على حدث push؛ لا يُعامل كنجاح لحدث PR.
- `vulnerability-alerts` أعاد HTTP 204، و`automated-security-fixes` أعاد `enabled=true`. قوائم Dependabot alerts وCode Scanning alerts وSecret Scanning alerts أعادت 403؛ العدد والمحتوى غير معلومين، ولا تصفها بأنها خالية.
- تحقق محلي نظيف على SHA نفسه: build .NET نجح؛ NUnit 466/466؛ اختبارات workflow 30/30؛ boundary 6/6؛ Ruff format/lint وparity 7/7 وdocs audit (263 وثيقة) نجحت. التفاصيل والحدود في [سجل الحالة التشغيلية](REPOSITORY_STATE_2026-12-19.md).
- سياسة `delete_branch_on_merge=true` مؤكدة. لا يتغير حظر الدفع المباشر إلى `main` أو منع إعادة كتابة التاريخ.

## تحقق PR #3 بعد تحديث أدلة الحماية

- PR #3 head: `a7bf65dcb32fa8122c7c7011a56ec18f5800d99d`.
- Domain/Python CI: Run `46477631381` — completed/success على SHA نفسه.
- Core CI (.NET 10): Run `46477631199` — completed/success على SHA نفسه.
- Documentation Governance: Run `46477631229` — completed/success على SHA نفسه.
- CodeFactor: completed/success، بلا issues.
- CodeQL dynamic Run `46477625961`: Python وActions completed/success؛ C# ما زال in_progress عند آخر قراءة. Check run التجميعي `142056377393` أعاد `neutral` بعنوان `1 configuration not found` ويذكر `/language:csharp`; لا تصنف CodeQL كـVERIFIED حتى يكتمل C# وتُحل/تُفسر مشكلة الإعداد.
- Codacy Static Code Analysis: `action_required` — خمس مخالفات CodeStyle minor؛ لم تُعرض تفاصيل المخالفات الخمس كاملة، فلا يمكن إغلاقها بالتخمين.
- هذه الأدلة تخص رأس PR #3 فقط، ولا تثبت فرض required checks أو وجود موافقة بشرية مستقلة.

---

# تحديث حالة الرأس — 2026-11-27

- `main` HEAD عند آخر قراءة: `60d15bc8f7aafb99f31ea2d61a6fd750719e53d8`.
- تم التحقق من check-runs المرتبطة بهذا SHA: Domain/Python CI وCore CI وDocumentation Governance وCodeQL dynamic اكتملت جميعها `completed/success`؛ التفاصيل في القسم 0.7 أدناه.
- نتائج التشغيلات مقيدة بالـSHA المذكور، ولا تثبت وجود Unity أو Android أو transport/server runtime أو خلو تنبيهات CodeQL.
- آخر قراءة branch-protection بتاريخ 2026-11-27 أعادت 403؛ الحالة UNKNOWN/NOT VERIFIED. قراءة repository rulesets أعادت `[]` ضمن النطاق المتاح ولا تحسم قواعد المؤسسة أو الحماية الموروثة.
- لم تُغيّر إعدادات GitHub في هذه المراجعة.

## 0.6 تحقق CI حي على SHA السابق — `94b341a681930e875fdbeee6ff3ccecb77476a14` (2026-11-27)

| الفحص | Run ID | Job ID | النتيجة |
|---|---:|---:|---|
| Domain and Python CI | 45919285815 | 140245891186 | success — Domain NUnit 62/62؛ Python simulator 11/11؛ workflow hygiene 6/6 |
| Core CI (.NET 10) | 45919285831 | 140245891232 | success — Core NUnit 248/248 |
| Documentation Governance | 45919285865 | 140245891424 | success |
| CodeQL dynamic — C# | 45919285741 | 140245895248 | success |
| CodeQL dynamic — Python | 45919285741 | 140245895605 | success |
| CodeQL dynamic — Actions | 45919285741 | 140245895659 | success |

هذه النتائج مرتبطة حصراً بـSHA `94b341a681930e875fdbeee6ff3ccecb77476a14`. سجلات الوظائف تؤكد 62/62 Domain، و248/248 Core، و11 اختبار simulator، و6 اختبارات workflow hygiene. نجاح CodeQL لا يكشف قائمة alerts ولا يثبت خلوها. لم تتغير إعدادات GitHub؛ قراءة branch protection والتنبيهات ما زالت محدودة الصلاحيات.

---



## 0.7 تحقق CI وCodeQL على HEAD الحالي — SHA `60d15bc8f7aafb99f31ea2d61a6fd750719e53d8` (2026-11-27)

| الفحص | Run ID | Check run IDs | النتيجة |
|---|---:|---|---|
| Domain and Python CI | [45979032679](https://github.com/ar-and-you/CostOfStaying/actions/runs/45979032679) | 140440309145 | completed / success |
| Core CI (.NET 10) | [45979032628](https://github.com/ar-and-you/CostOfStaying/actions/runs/45979032628) | 140437943795 | completed / success |
| Documentation Governance | [45979032548](https://github.com/ar-and-you/CostOfStaying/actions/runs/45979032548) | 140440278573 | completed / success |
| CodeQL dynamic — C# / Python / Actions | [45979033244](https://github.com/ar-and-you/CostOfStaying/actions/runs/45979033244) | 140437951581 / 140437950908 / 140437951445 | completed / success |

أكدت قراءة check-runs أن الوظائف الست كلها مرتبطة بالـSHA نفسه. اسم تشغيل CodeQL في Actions هو `Push on main`؛ أما أسماء الفحوص الفعلية فهي Analyze (csharp)، Analyze (python)، وAnalyze (actions)، وجميعها اكتملت بنجاح. نجاح التحليل لا يكشف قائمة alerts ولا يثبت خلوها. كما لا تثبت هذه التشغيلات تكامل Unity/Android أو transport/Dedicated Server أو human playtest.

# أدوات GitHub — الحالة الفعلية وخطة الاستكمال

## 0.5 تحقق CI بعد تقوية fail-closed dequeue — SHA `d9c4e93e94c38d1c91c25414c96174eb4d8fa78e` (2026-11-27)

| الفحص | Run ID | النتيجة |
|---|---:|---|
| Domain and Python CI | [45918459199](https://github.com/ar-and-you/CostOfStaying/actions/runs/45918459199) | success — 62/62 Domain tests |
| Core CI (.NET 10) | [45918459203](https://github.com/ar-and-you/CostOfStaying/actions/runs/45918459203) | success — 248/248 Core tests |
| Documentation Governance | [45918459124](https://github.com/ar-and-you/CostOfStaying/actions/runs/45918459124) | success |
| CodeQL dynamic | [45918459371](https://github.com/ar-and-you/CostOfStaying/actions/runs/45918459371) | Python وActions success؛ C# in_progress عند آخر قراءة |

هذا التشغيل يتضمن اختبارَي post-dequeue exception المضافين في المرحلة 62. النتائج تخص SHA d9c4e93 فقط؛ CodeQL C# لم يكتمل، ولا يثبت التشغيل خلو alerts أو وجود transport/server/Unity runtime.

## 0.5 قراءة إعدادات GitHub محدودة الصلاحيات — SHA `35ddccfb149ba70b0fdc9c20ecbc6ebf8ccda5ed` (2026-11-27)

- Branch protection endpoint على `main`: HTTP 403 `Resource not accessible by integration`؛ الحالة `UNKNOWN / NOT VERIFIED`.
- Repository rulesets مع `includes_parents=true`: `[]` في نطاق القراءة المتاح.
- Dependabot alerts وCode Scanning alerts وSecret Scanning alerts: endpoints غير مدعومة في GitHub integration الحالي؛ الحالة UNKNOWN، ولا يجوز استنتاج عدم وجود تنبيهات.
- لم تتغير أي إعدادات. راجع [تقرير المرحلة 54](ARCHIVE_RECONCILIATION_STAGE54_GITHUB_SETTINGS_READONLY_2026-11-27.md).


## 0.4 أحدث تحقق مباشر — SHA `bfbed74ae24e8e5e49baff84e7a18b0e99b55807` (2026-11-27)

| الفحص | Run ID | النتيجة |
|---|---:|---|
| Domain and Python CI | [45916990172](https://github.com/ar-and-you/CostOfStaying/actions/runs/45916990172) | `completed / success` |
| Core CI (.NET 10) | [45916990210](https://github.com/ar-and-you/CostOfStaying/actions/runs/45916990210) | `completed / success` |
| Documentation Governance | [45916990106](https://github.com/ar-and-you/CostOfStaying/actions/runs/45916990106) | `completed / success` |
| CodeQL dynamic | [45916990557](https://github.com/ar-and-you/CostOfStaying/actions/runs/45916990557) | `in_progress` وقت التحديث |

تضمنت Domain/Python نجاح Python compileall، واختبارات `tools/github_workflow_tests`، وDomain NUnit، واختبارات محاكي Python وCLI. اكتملت Core NUnit بنجاح. نجح فحص روابط Markdown وإمكانية الوصول من الفهرس؛ خطوة PR scope guard تخطت في Push event كما هو متوقع. هذه النتائج تخص SHA أعلاه فقط. لا يثبت نجاح CodeQL خلو التنبيهات، ولا تثبت هذه التشغيلات وجود Unity أو خادم أو transport أو human playtest.


## 0.3 أحدث تحقق مباشر — SHA `3c4c27ad16a2b5d8547f11a181ea75f3cf54f9fe` (2026-11-26)

تم ربط تشغيلات Push بنتيجة الالتزام نفسه بعد تحديث المهارات الست وفهرسة تقارير مصالحة الأرشيف:

| الفحص | Run ID | النتيجة |
|---|---:|---|
| Core CI (.NET 10) | 45892814768 | `completed / success` |
| Domain and Python CI | 45892814794 | `completed / success` |
| Documentation Governance | 45892814780 | `completed / success` |
| CodeQL dynamic — C# / Python / Actions | 45892814453 | `completed / success` |

تفاصيل التنفيذ: Core NUnit نجح؛ Domain NUnit نجح؛ Python 3.12 syntax ومحاكي Python واختبارات CLI للمحاكاة نجحت؛ فحص روابط Markdown وإمكانية الوصول من فهرس الوثائق نجح. خطوة نطاق التوثيق المقيدة بحدث Pull Request كانت `skipped` في حدث Push، وهو متوقع ولا يمثل فشلاً. وظائف CodeQL للغات C# وPython وGitHub Actions اكتملت بنجاح.

نجاح تحليل CodeQL لا يثبت أن قائمة Code Scanning alerts خالية؛ لم تُقرأ قائمة التنبيهات في هذا التحقق. كما لا يثبت هذا التشغيل وجود Unity أو Android build أو transport/network runtime أو human playtest.


## 0.2 أحدث تحقق حي — SHA `92b63dbaabb3f5cdebaa3fce30f35031fac60e6f` (2026-11-26)

أعيد التحقق من رأس `main` وربط نتائج Actions بالـSHA نفسه. اكتملت جميع التشغيلات التالية بنجاح:

| الفحص | Run ID | النتيجة |
|---|---:|---|
| Domain and Python CI | [45827062818](https://github.com/ar-and-you/CostOfStaying/actions/runs/45827062818) | `completed/success` |
| Core CI (.NET 10) | [45827062740](https://github.com/ar-and-you/CostOfStaying/actions/runs/45827062740) | `completed/success` |
| Documentation Governance | [45827062727](https://github.com/ar-and-you/CostOfStaying/actions/runs/45827062727) | `completed/success` |
| CodeQL dynamic — C# / Python / Actions | [45827062137](https://github.com/ar-and-you/CostOfStaying/actions/runs/45827062137) | `completed/success` |

تفاصيل Domain/Python تؤكد نجاح Python syntax وDomain NUnit واختبارات محاكي Python واختبارات CLI لمحاكاة الجلسات. وتفاصيل Core تؤكد نجاح Core NUnit. نجح تدقيق روابط Markdown وقابلية الوصول من فهرس الوثائق؛ تخطّت خطوة حارس نطاق PR لأنها لم تكن PR event. وأكملت وظائف CodeQL للغات C# وPython وGitHub Actions خطوات التحليل بنجاح.

هذه النتائج تخص SHA `92b63dbaabb3f5cdebaa3fce30f35031fac60e6f` فقط. نجاح CodeQL لا يكشف قائمة التنبيهات ولا يثبت خلوها. كما لا تثبت هذه التشغيلات وجود Unity أو Android أو transport أو Dedicated Server أو تكافؤ C#↔Python أو جلسات لعب بشرية.

**حالة الفرع في القراءة الحية:** `main` عند SHA أعلاه، وGitHub يعيد `protected: false` و`protection.enabled: false` في endpoint الفرع؛ لم تُغيّر إعدادات الحماية. لا تزال نتائج قواعد المؤسسة أو إعدادات غير متاحة خارج نطاق هذه القراءة غير محسومة.

---

## 0.1 أحدث تحقق حي — SHA `ffb45991bb5cce06c7be665f28ef41f160424a3c` (2026-11-26)

أعيد التحقق من رأس `main` وسجلات Actions بعد إضافة تحقق موجب لعدد جلسات أداة المحاكاة واختبارات CLI الخاصة به. اكتملت التشغيلات التالية بنجاح على SHA نفسه:

| الفحص | Run ID | النتيجة |
|---|---:|---|
| Domain and Python CI | [45800901162](https://github.com/ar-and-you/CostOfStaying/actions/runs/45800901162) | `completed/success` |
| Core CI (.NET 10) | [45800901177](https://github.com/ar-and-you/CostOfStaying/actions/runs/45800901177) | `completed/success` |
| Documentation Governance | [45800901295](https://github.com/ar-and-you/CostOfStaying/actions/runs/45800901295) | `completed/success` |
| Push on main (dynamic security workflow) | [45800901845](https://github.com/ar-and-you/CostOfStaying/actions/runs/45800901845) | `completed/success` |

تؤكد تفاصيل وظيفة Domain/Python نجاح خطوات Domain NUnit وPython simulator و`tools/playtest/test_cli.py`. وتؤكد تفاصيل Core CI نجاح اختبارات Core NUnit. تخطّت Documentation Governance خطوة حارس نطاق PR لأنها لم تكن PR event؛ نجح تدقيق روابط Markdown وقابلية الوصول من الفهرس. اسم تشغيل `Push on main` لا يكفي وحده لتسمية الفحص CodeQL؛ لا تُنسب إليه تغطية لغات أو قواعد تحليل محددة دون فحص تفاصيله.

هذه النتائج تخص SHA `ffb45991bb5cce06c7be665f28ef41f160424a3c` فقط. لا تثبت Unity أو Android أو transport أو أداء منصة أو جلسات لعب بشرية أو خلو تنبيهات CodeQL/Dependabot.


**آخر مراجعة قراءة فقط لإعدادات GitHub:** 2026-11-26 (مع endpoint حماية الفرع محجوباً بصلاحية 403)
**SHA الأساسي لنتائج CI وCodeQL الموثقة تاريخياً:** `1b209b79261cba617bb68615746f115970422a8f`
**SHA لتشغيلات المتابعة:** `589e3beb65980f0b11c1207c3a905b76e2f01028`.

تسجل هذه الوثيقة ما فُحص فعلياً وما بقي غير مؤكد. نجاح CI يثبت الاختبارات التي شغّلها فقط؛ ولا يثبت اكتمال الأمن أو الحوكمة. نتائج SHA الأساس التاريخية ونتائج SHA المتابعة منفصلة أدناه.

## 0. لقطة التحقق الحية — SHA `ad22b9ddb21ca48f9e30aa7f3560cf3e56f632c4` (2026-11-26)

أعيدت قراءة رأس `main` وcheck-runs مباشرة. اكتملت الوظائف الست التالية بنجاح على SHA نفسه:

| الفحص | Run ID | النتيجة |
|---|---:|---|
| Domain and Python CI | [45786760809](https://github.com/ar-and-you/CostOfStaying/actions/runs/45786760809) | `completed/success` |
| Core CI (.NET 10) | [45786760709](https://github.com/ar-and-you/CostOfStaying/actions/runs/45786760709) | `completed/success` |
| Documentation Governance | [45786760800](https://github.com/ar-and-you/CostOfStaying/actions/runs/45786760800) | `completed/success` |
| CodeQL dynamic — C# | [45786760616](https://github.com/ar-and-you/CostOfStaying/actions/runs/45786760616) | `completed/success` |
| CodeQL dynamic — Python | [45786760616](https://github.com/ar-and-you/CostOfStaying/actions/runs/45786760616) | `completed/success` |
| CodeQL dynamic — Actions | [45786760616](https://github.com/ar-and-you/CostOfStaying/actions/runs/45786760616) | `completed/success` |

هذه النتائج تثبت تشغيلات SHA أعلاه فقط. نجاح CodeQL لا يكشف قائمة التنبيهات ولا يثبت خلوها.

### قراءة إعدادات حماية الفرع في 2026-11-26

- `GET /branches/main/protection` أعاد `403 Resource not accessible by integration`. لذلك حالة branch protection **UNKNOWN / NOT VERIFIED** في هذه المراجعة؛ لا تُحوّل 403 إلى ادعاء بأن الفرع محمي أو غير محمي.
- `GET /repos/{owner}/{repo}/rulesets` أعاد `[]` في نطاق القراءة المتاح. هذه القراءة لا تحسم وحدها إعدادات الحماية التي تعذر الوصول إليها أو قواعد المؤسسة الموروثة.
- لا يُفعّل ruleset ولا تتغير سياسة الدفع قبل قرار المالك D3 وصلاحية قراءة/كتابة مناسبة.

## 1. لقطة التشغيل التاريخية — SHA `2e0304bf5151b77b618053f664efaf5ad6efdef5`

تحتوي الشجرة على **ثلاثة Workflows متتبعة**، إضافة إلى تشغيل CodeQL الديناميكي الذي لا يقابله ملف Workflow متتبع:

| Workflow | Run ID | الحالة | ما يثبته |
|---|---:|---|---|
| Domain and Python CI | [45704564814](https://github.com/ar-and-you/CostOfStaying/actions/runs/45704564814) | `completed/success` | اختبارات Domain على .NET 8 ومحاكي Python كما يحدده `ci.yml` |
| Core CI (.NET 10) | [45704564923](https://github.com/ar-and-you/CostOfStaying/actions/runs/45704564923) | `completed/success` | بناء واختبارات Core كما يحددها `core-ci.yml` |
| Documentation Governance | [45704564834](https://github.com/ar-and-you/CostOfStaying/actions/runs/45704564834) | `completed/success` | تدقيق روابط Markdown وقابلية الوصول من `docs/README.md` |
| CodeQL default setup (dynamic) | [45704564631](https://github.com/ar-and-you/CostOfStaying/actions/runs/45704564631) | `completed/success` | تشغيل CodeQL الديناميكي؛ ليس Workflow متتبعاً في المستودع |

هذه النتائج تخص SHA المذكور فقط، وهو **الرأس السابق لدفعة الإصلاح الحالية**. لا تُنسب إلى commit الإصلاح حتى تُقرأ تشغيلاته الفعلية. نجاح CodeQL لا يثبت خلو قائمة التنبيهات، كما أن تعذر قراءة التنبيهات بصلاحية API لا يعني عدم وجودها.


## 2. Workflows ونتائج CI

| الملف | الغرض | النتيجة على SHA `1b209b7` |
|---|---|---|
| `.github/workflows/ci.yml` | اختبارات Domain على .NET 8 ومحاكي Python | نجح التشغيل [44966048222](https://github.com/ar-and-you/CostOfStaying/actions/runs/44966048222)، والوظيفة `Domain (.NET 8) and simulator regressions (Python)` نجحت (job `137035203934`) |
| `.github/workflows/core-ci.yml` | اختبارات Core المستقل باستخدام .NET 10 | نجح التشغيل [44966048268](https://github.com/ar-and-you/CostOfStaying/actions/runs/44966048268)، والوظيفة `Build and test standalone Core` نجحت (job `137035204253`) |

كلا التشغيلين `completed/success` ويرتبطان بالـSHA الأساسي `1b209b79261cba617bb68615746f115970422a8f`. يستخدم كل workflow صلاحية `contents: read`، ومراجع Actions مثبتة على commit SHAs كاملة. هذه نتائج على SHA الأساس، وليست تشغيلات على التغييرات الوثائقية الحالية. لا يشغّل هذان الملفان CodeQL أو gitleaks أو فحصاً متخصصاً لسلاسل التوريد.

### تشغيلات متابعة على `main` عند SHA `589e3be`

| الفحص | Run ID | الحالة | النطاق |
|---|---:|---|---|
| Domain and Python CI | [45283036745](https://github.com/ar-and-you/CostOfStaying/actions/runs/45283036745) | `completed/success` | اختبارات Domain على .NET 8 واختبارات محاكي Python المحددة في workflow |
| Core CI (.NET 10) | [45283036869](https://github.com/ar-and-you/CostOfStaying/actions/runs/45283036869) | `completed/success` | بناء واختبارات Core المحددة في workflow |
| CodeQL — تشغيل إعداد افتراضي ديناميكي | [45283036409](https://github.com/ar-and-you/CostOfStaying/actions/runs/45283036409) | `completed/success` | تشغيل CodeQL ديناميكي؛ لا يقابله workflow متتبع في المستودع |

تخص التشغيلات الثلاثة أعلاه SHA `589e3beb65980f0b11c1207c3a905b76e2f01028`، ولا توسّع نطاق الاختبارات المسجل لكل workflow. نجاح CodeQL لا يثبت أن قائمة التنبيهات قُرئت أو أنها خالية.

## 3. إعدادات الأمن والاعتماديات

- **Secret scanning وPush protection:** مفعّلان حسب قراءة إعدادات المستودع في 2026-11-24. فحص الأنماط غير التابعة لمزود وفحوص صلاحية الأسرار معطّلان. لا يوجد تقرير حديث يثبت مسحاً كاملاً لتاريخ Git بأداة متخصصة.
- **Dependabot alerts وقراءة التنبيهات:** كانت المراجعة السابقة بتاريخ 2026-11-22 تسجل أن تنبيهات Dependabot ورسم الاعتماديات مفعّلان. في إعادة التحقق بتاريخ 2026-11-24 أعادت `GET /dependabot/alerts?per_page=1` الخطأ `403 Resource not accessible by integration`؛ لذلك لا يمكن تأكيد عدد التنبيهات أو محتواها أو خلو المستودع منها. حالة تفعيل التنبيهات ورسم الاعتماديات لم تُحسم مجدداً بهذه القراءة.
- **Dependabot security updates:** معطّلة في قراءة 2026-11-24. لم يُضف `.github/dependabot.yml`، ولن تُفعّل التحديثات الأمنية الآلية دون توجيه جديد من مالك المشروع؛ تجنباً لفتح PRs آلية. لا تخلط بين تنبيهات Dependabot (التي لم تُقرأ) والتحديثات الآلية.
- **CodeQL:** أظهرت المراجعة المؤرخة 2026-11-22 إعداد GitHub default setup للغات C# وPython وGitHub Actions، باستخدام query suite `default` وthreat model `remote_and_local`. لا ينتج ذلك ملف workflow في المستودع. اكتمل التشغيل الأول [45004680726](https://github.com/ar-and-you/CostOfStaying/actions/runs/45004680726) بحالة `completed/success` على SHA الأساس `1b209b79261cba617bb68615746f115970422a8f`. لم تُعد قراءة إعداد CodeQL في فحص 2026-11-24.
- **قراءة Code Scanning:** أعادت `GET /code-scanning/alerts?per_page=1` في 2026-11-24 الخطأ `403 Resource not accessible by integration`. نجاح تشغيل CodeQL لا يكشف وحده قائمة التنبيهات؛ لا يمكن الجزم بعدم وجود نتائج.
- في لقطة baseline بتاريخ 2026-11-28 لم تكن Workflows المتخصصة Gitleaks/actionlint/zizmor موجودة. أضيفت هذه الفحوص لاحقاً في PR #15 مع Ruff؛ لا تُعد نافذة على main قبل الدمج. لا توجد اختبارات إعداد GitHub في `tools/github_config_tests/`.

## 4. حماية الفرع والحوكمة

- في 2026-12-01 رفض GitHub تحديثاً مباشراً إلى `main` برسالة صريحة تفيد بأن الفرع محمي ويتطلب 3 من 3 required status checks، وأن التغيير يجب أن يمر عبر Pull Request.
- تعذرت قراءة تفاصيل branch-protection endpoint وأسماء الفحوص المطلوبة بسبب `403 Resource not accessible by integration`. لا تُخمن أسماء الفحوص ولا تعتبر تعذر القراءة دليلاً على غياب الحماية.
- اعتمد المالك في 2026-12-01 مسار فروع العمل القصيرة وPull Requests إلى `main` (GOV-02). لا دفع مباشر، ولا force push، ولا تجاوز للحماية أو الفحوص.
- لم تُغيّر إعدادات branch protection أو rulesets أو required checks. أي تعديل عليها يحتاج قراراً وصلاحية منفصلين.
- التشغيلات التاريخية والقراءات المؤرخة في الأقسام أعلاه تبقى أدلة على تواريخها وSHAs فقط؛ لا تصف السياسة القديمة Direct-to-main بأنها نافذة حالياً.

## 5. التحقق المحلي وحدوده

نجحت اختبارات محاكي Python سابقاً `7/7` في Sandbox باستخدام Python 3.12.3. لم يُشغّل .NET محلياً في تلك المراجعة لعدم توفر SDK؛ نتائج Domain وCore أعلاه من GitHub Actions على SHA الأساس. لا يثبت ذلك تكامل Unity أو parity بين C# وPython أو سلامة تطبيق/خادم شبكي غير موجود. يجب تسجيل أي تشغيل لاحق مع SHA الدقيق والبيئة والأمر والنتيجة.

## 6. ما بقي

تظل مطلوبة مراجعة تنبيهات Dependabot بعد إتاحة صلاحية القراءة، ومراجعة التنبيهات الناتجة من Code Scanning بعد منح صلاحية القراءة، وإعادة قراءة حالة إعداد CodeQL، وحسم إعداد حماية `main` مع المالك. تحديثات Dependabot الأمنية الآلية وملف `dependabot.yml` مؤجلان حتى يعتمد المالك سلوك PRs التلقائية. أضيفت أدوات Gitleaks/actionlint/zizmor/Ruff في PR #15؛ لم تصبح نافذة على main قبل الدمج. نجح مسح تاريخي مستقل على فرع تحقق (713 commits، no leaks؛ run `46625311967`) ويلزم تكراره على main بعد الدمج.

## 7. متابعة حزمة الأمن والجودة — 2026-12-01

- PR #15 مبني فوق PR #14 لتفادي تكرار تغييرات توحيد الحوكمة وSDK. لا تنسب نتائجه إلى `main` قبل دمج السلسلة.
- يحتوي فرع PR #15 على Gitleaks Action v3.0.0 لفحص نطاق PR/push بصلاحيات قراءة محدودة، ومهمة CLI منفصلة لـGitleaks v8.30.1 لمسح التاريخ الكامل بعد الدمج؛ كما يحتوي على actionlint 1.7.12 مع تحقق SHA-256، وzizmor 1.33.1، وRuff 0.17.6.
- PR #15 head `80f858db781f016c064a858608438712ceb54174` passed Domain/Python, Core, Docs, Gitleaks PR scan, actionlint, zizmor 1.33.1, and Ruff 0.17.6. The full-history job was intentionally skipped on pull_request; the first main-history scan remains pending. Do not describe the PR run as a full-history scan.
- PR #16 head `115408b916b9b22eff862def19fb2958c49c9fef` passed Core run `46622079301`, Domain/Python `46622079367`, Docs `46622079333`, Security `46622079431`, and Codacy check `142554723142`. It binds `ISessionRegistry.MatchId` and rejects cross-composition session registry reuse. Gitleaks full-history was skipped on the PR event by design; first full scan remains pending on main.
- PR #17 preflight head `21ece7e0789e696ef49315166eb8239a7e09fd96` passed Docs/Core/Domain/security checks and Codacy reported 0 new issues. A subsequent workflow-only commit enables stacked PR validation; checks on the newer head must be read separately.
- Stryker.NET 5.1.0 يبقى إعداداً يدوياً خارج CI. لا توجد نتيجة mutation testing حتى يُشغّل فعلياً ويُراجع تقريره.
- PR #14 head `66bba4e53a87053bbb7a9df39df678d08651b0cf` passed all nine checks, but GitHub rejected merge because at least one approving review from a write-access reviewer is required. This is a human merge gate, not a failing CI result.
- لا تزال قراءة Dependabot/Code Scanning alerts غير متاحة؛ لم تُفعّل Dependabot security updates ولم تتغير إعدادات الحماية أو الصلاحيات.

