# مصفوفة CI — ملفات Workflows الفعلية

> مصدر الحقيقة: ملفات `.github/workflows/` في الشجرة المدمجة على `main`.
> تصف هذه المصفوفة Workflows المتتبعة بعد دمج حزم التكامل؛ وتظل نتائج التشغيلات مرتبطة بالـSHA وRun ID المسجلين لكل نتيجة.
> يجب تحديث هذه المصفوفة عند تغيير أي Workflow.

## Workflows المتتبعة

- `server-runtime-ci.yml`: اختبارات Server Runtime على .NET 10.
- `playtest-prototype.yml`: فحوص نموذج اختبار اللعب.
- `transport-benchmark.yml`: benchmark نقل حتمي bounded على pushes لـmain (paths محددة) وworkflow_dispatch؛ يرفع evidence artifact بمدة احتفاظ 90 يومًا.
- `opencode-review.yml`: مراجعة يدوية مشروطة بفرع مخصص؛ لا تعمل من `main`.
- `branch-policy.yml`: فحص وجهة PR وتسمية فرع المصدر على Pull Requests؛ لا يعمل من `main`.
- `brand-asset-verification.yml`: يفحص design tokens والتباين وأصول العلامة عند تغيّر `docs/brand/` أو `tools/brand/`، أو عند التشغيل اليدوي.

### `ci.yml` — Domain, Server Runtime, Host, Python and parity CI

الخطوات الفعلية وفق الملف:

1. إعداد .NET SDK من `global.json` الجذري وPython 3.12 وGo 1.26.
2. تثبيت actionlint 1.7.12 وzizmor 1.33.1 وتشغيل فحوص Workflow داخل خط Domain/Python.
3. `python3 -m compileall -q tools/balance_simulator tools/playtest` — فحص صياغة Python.
4. تثبيت `defusedxml==0.7.1` وتشغيل Workflow Hygiene وRepo Boundary regression tests.
5. تشغيل NUnit لـDomain وServer Runtime وHost identity mapping على .NET 10.
6. `python3 tools/balance_simulator/test_parity.py` — اختبارات محاكي Python فقط.
7. تشغيل comparator unit tests في `tests/parity`.
8. تشغيل C# `ParityRunner` وPython snapshot exporter على fixture واحد (250 خطوة × 0.1 ثانية)، ثم مقارنة snapshots عبر `tests/parity/compare_parity.py`. هذا direct cross-language check محدود بfixture واحد، لا يغطي كامل gameplay.
9. تشغيل balance sweep statistics وbot-voting assumption tests، ثم إنشاء artifacts استكشافية للـpresets الثلاثة ورفعها لمدة 14 يوماً.
10. تشغيل simulated-playtest CLI tests وtransport-contract validation وbounded smoke test، ثم إنشاء ورفع evidence محاكاة آلية لمدة 14 يوماً.

### `core-ci.yml` — Core CI (.NET 10)

- إعداد .NET SDK `10.0.100` من `global.json` الجذري، كما في خط Domain.
- تشغيل NUnit من مجلد `tests/CostOfStaying.Core.Tests` باستخدام `dotnet test CostOfStaying.Core.Tests.csproj --configuration Release`.

### `docs-governance.yml` — Documentation Governance

- Checkout مع `fetch-depth: 0`.
- حارس نطاق PR خاص بفرع `docs/stabilization` عند تحقق شرطه.
- تشغيل `bash tools/docs_audit.sh` لفحص روابط Markdown الداخلية وقابلية الوصول إلى وثائق `docs/` من `docs/README.md`.

### `security-hardening.yml` — Security & Workflow Hardening

- Gitleaks Action v3.0.0 يفحص نطاق PR/push بصلاحيات `contents: read` و`pull-requests: read` فقط. مهمة `gitleaks-history` منفصلة تستخدم Gitleaks CLI v8.30.1، وcheckout بعمق كامل، و`git log --all` على push إلى main والجدولة الأسبوعية والتشغيل اليدوي؛ أول مسح تاريخي فعلي يظل معلقاً حتى تشغيل المهمة على main بعد الدمج.
- actionlint 1.7.12 يُنزّل من الإصدار الرسمي ويُتحقق من SHA-256 قبل التشغيل.
- zizmor 1.33.1 يفحص ملفات Workflows في وضع offline.
- صلاحيات Workflow الافتراضية `contents: read` فقط؛ لا تُمنح صلاحيات كتابة للتعليقات أو إعدادات المستودع.

### `python-quality.yml` — Python Quality

- يعمل عند تغيّر ملفات Python أو ملف Workflow نفسه أو ملفات إعداد Ruff.
- يثبت Python 3.12 وRuff 0.17.6.
- ينفذ `ruff format --check tools/` ثم `ruff check tools/ --output-format=github`.

### أدوات يدوية خارج CI

- `stryker-config.json` يجهز Mutation Testing لمشروع Domain فقط باستخدام Stryker.NET 5.1.0. لم يُضف Stryker إلى CI ولم تُسجل نتيجة Mutation Score؛ لا تعتبر وجود الإعداد تحققاً.

### Workflows الصيانة والإصدار

- `dependency-inventory.yml`: تشغيل أسبوعي أو يدوي لجرد .NET/Python/Node وأدوات GitHub Actions؛ يمرر `GH_TOKEN` لطلبات GitHub API.
- `dependency-updates.yml`: تشغيل يدوي لتحديث NuGet على فرع معزول، وتشغيل الاختبارات قبل فتح PR اختياري.
- `reconcile-branches.yml`: تشغيل يدوي مع أسماء فروع صريحة؛ ينشئ فرع تكامل وPR ولا يدفع إلى `main`.
- `release-package.yml`: تشغيل يدوي أو عند وسم إصدار؛ يستعيد ويبني ويختبر الحل ثم يرفع أرشيف المصدر وبصمة SHA-256.
- `security-research.yml`: يجمع تقرير صيانة وأمن، ويشغّل Dependency Review على PR. ملخص التعليق في PR معطّل حتى تبقى صلاحياته للقراءة فقط.

## عناصر منفصلة عن Workflows المتتبعة

- **CodeQL:** ظهرت تشغيلات ديناميكية في GitHub، لكن لا يوجد ملف Workflow CodeQL رابع متتبع في الشجرة المفحوصة. راجع [حالة الأمان](../security/SECURITY_STATUS.md).
- لا تُدرج `tools/audit.py` كخطوة CI؛ `ROADMAP.md` يذكر أنه غير موجود في شجرة `tools/` الحية وفق آخر مراجعة.
- لا تُدرج `run_sessions.py` كخطوة Workflow مستقلة؛ الموجود في CI هو اختبار smoke المحدود `test_smoke.py`.

## ما لا تثبته هذه المصفوفة

- تثبت مقارنة C#↔Python fixture واحداً فقط؛ لا تثبت التكافؤ الشامل أو توازن اللعب. راجع [خطة التكافؤ](PARITY_PLAN.md) و[تقرير fixture](PYTHON_CSHARP_PARITY_REPORT_2026-12-07.md).
- وجود مهمة الفحص الكامل لا يثبت تنفيذها؛ يلزم Run ناجح على main وتوثيق refs والنتائج قبل أي استنتاج عن التاريخ.
- لا تثبت إجراء اختبار لعب بشري؛ المحاكاة الآلية ليست دليلاً بشرياً.
- وجود Workflow لا يثبت نجاحه. يجب ربط كل نتيجة تشغيل بـSHA كامل وRun ID.
