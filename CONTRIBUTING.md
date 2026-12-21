# المساهمة في CostOfStaying

## الحالة ومصادر الحقيقة

المشروع في مرحلة ما قبل الإنتاج. قبل أي تعديل، اقرأ `AGENTS.md` و`README.md` و`ROADMAP.md`، ثم راجع سجل السياسات ومواصفة النظام والقرار المعماري ذي الصلة إن كان مقبولاً على `main`. عند التعارض، اتبع قرار المالك المكتوب ومصادر الحقيقة في `docs/governance/PROJECT_GOVERNANCE.md`؛ رقم ADR بلا سجل مقبول لا يحمل سلطة. لا تعامل الأرشيفات على أنها قرارات نافذة؛ راجع `docs/adr/README.md` و`docs/operations/RECONCILIATION_2026-11-21.md`.

لا تعتمد قيماً مقترحة للتوازن أو تغيّر قواعد اللعب على أنها نهائية دون قرار صريح. استخدم حالات المشروع مثل `PROPOSED` و`PROPOSED FOR PLAYTEST` و`APPROVED` و`IMPLEMENTED` و`VERIFIED` و`TBD` بدقة. لا تصف المحاكاة بأنها اختبار لعب بشري، ولا تصف اختبار Python بأنه مقارنة parity بين C# وPython.

## Git والتحديثات

الفرع الدائم هو `main`، وهو المرجع الرسمي. تفرض سياسة المشروع استخدام فرع عمل قصير العمر وفق `docs/governance/BRANCH_LIFECYCLE_POLICY.md` وفتح Pull Request إلى `main`، ولا تسمح بالدفع المباشر. تحققت حماية الفرع مباشرةً في 2026-12-19: PR إلزامي، و`strict=true`، والإنفاذ على المسؤولين مفعّل، والدفع القسري والحذف ممنوعان، وثمانية status checks مطلوبة؛ عدد الموافقات المطلوبة صفر. راجع [سجل الحالة الحية](docs/operations/REPOSITORY_STATE_2026-12-19.md) للأسماء الدقيقة وحدود التحقق. لا تتجاوز أي حماية أو checks. لا تدمج PR إلا بعد نجاح الفحوص المطلوبة ووجود التفويض المناسب للمهمة. الحذف التلقائي لفروع المصدر مفعّل (`delete_branch_on_merge=true`). إذا رُفض إنشاء الفرع أو PR أو ظهر تعارض، أوقف العملية ووثّق السبب. يحظر `force push` واستبدال تاريخ Git أو مجلد `.git`.

تُطبّق آلية مراجعة المالك المنفرد والاستثناء الموثق كما هي محددة في `docs/governance/GIT_AND_MERGE_POLICY.md`؛ المراجعة الآلية فحص مساعد وليست مراجعة بشرية مستقلة، ولا تعفي من أي شرط حماية إلزامي.

اجعل كل تغيير محدوداً وقابلاً للمراجعة. لا ترفع أسراراً أو ملفات `.env` أو شهادات توقيع أو مخرجات محاكاة. حدّث الفهارس والتقارير والبصمات ذات الصلة عندما تتغير الوثائق أو إعدادات CI.

## التحقق المحلي

اختبارات Domain تستهدف .NET 10؛ شغّلها من جذر المستودع حتى يُقرأ `global.json` الجذري:

```bash
dotnet test tests/CostOfStaying.Domain.Tests/CostOfStaying.Domain.Tests.csproj --configuration Release
python3 tools/balance_simulator/test_parity.py
```

اختبارات Core تستهدف .NET 10 وتستخدم `global.json` الجذري نفسه. شغّلها من مجلد الاختبارات:

```bash
cd tests/CostOfStaying.Core.Tests
dotnet test CostOfStaying.Core.Tests.csproj --configuration Release
```

`test_parity.py` يختبر محاكي Python فقط. لا تشغّل `tools/playtest/run_sessions.py` ضمن CI؛ مخرجاته محاكاة اصطناعية وليست جلسات بشرية أو فحص CI.

## GitHub Actions

توجد ستة عشر Workflow في `.github/workflows/`: `ci.yml` لـDomain/Python، و`core-ci.yml` لـCore/.NET 10، و`docs-governance.yml` لتدقيق الوثائق، و`security-hardening.yml` لفحوص Gitleaks/actionlint/zizmor، و`python-quality.yml` لفحوص Ruff، و`security-research.yml` للبحث الأمني ومراجعة التبعيات، و`dependency-inventory.yml` لجرد التبعيات، و`dependency-updates.yml` للتحديثات المعزولة، و`reconcile-branches.yml` لتجميع فروع محددة عبر PR، و`release-package.yml` للتحقق وتجهيز حزمة إصدار، و`branch-policy.yml` للتحقق من وجهة Pull Request وتسمية فرع المصدر، و`server-runtime-ci.yml` لاختبارات Server Runtime، و`brand-asset-verification.yml` للتحقق من tokens والتباين والأصول، و`playtest-prototype.yml` لفحوص نموذج اختبار اللعب، و`transport-benchmark.yml` لbenchmark نقل حتمي، و`opencode-review.yml` لمراجعة قراءة فقط مشروطة بفرع مخصص. الجرد الدقيق مثبت في `EXPECTED_WORKFLOWS` داخل `tools/github_workflow_tests/test_workflow_hygiene.py`. يستخدم فحص الأمن صلاحيات قراءة فقط؛ يفحص Gitleaks نطاق PR/push، بينما يعمل مسح كامل تاريخ Git على push إلى `main` والجدولة والتشغيل اليدوي، ولا يُعلن اكتماله قبل أول تشغيل ناجح وفرز نتائجه. ويثبت خط Python إصدار Ruff على 0.17.6 ويفحص `tools/`. للتشغيل المحلي بعد تثبيت Ruff 0.17.6، استخدم `ruff format --check tools/` و`ruff check tools/`. وجود YAML أو نجاح اختبار محلي لا يثبت نجاح GitHub Actions. سجّل نتيجة كل تشغيل مع رابط التشغيل وcommit SHA وإصدارات SDK وعدد الاختبارات. لا تصف CI بأنه `VERIFIED` قبل ظهور تشغيل فعلي ناجح على SHA محدد.

## التوثيق والتصميم

استخدم أسماء الوثائق الموجودة، وأضف روابطها إلى `docs/README.md` وسجلها في `docs/governance/POLICY_REGISTER.md` عند انطباقه. أي قرار معماري جديد يتطلب ADR واضحاً وموافقة موثقة؛ لا تستنتج الاعتماد من تعليق كود أو نسخة أرشيف. يبقى Domain وCore منفصلين كما هما في الشفرة حتى يصدر قرار معتمد بشأن الحد أو الترحيل. راجع `ROADMAP.md` لمعرفة الأعمال المنجزة والمفتوحة وحدود ما جرى اختباره.
