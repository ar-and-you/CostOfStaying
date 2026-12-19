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
