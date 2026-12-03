# المساهمة في CostOfStaying

## الحالة ومصادر الحقيقة

المشروع في مرحلة ما قبل الإنتاج. قبل أي تعديل، اقرأ `AGENTS.md` و`README.md` و`ROADMAP.md`، ثم راجع سجل السياسات ومواصفة النظام والقرار المعماري ذي الصلة إن كان مقبولاً على `main`. عند التعارض، اتبع قرار المالك المكتوب ومصادر الحقيقة في `docs/governance/PROJECT_GOVERNANCE.md`؛ رقم ADR بلا سجل مقبول لا يحمل سلطة. لا تعامل الأرشيفات على أنها قرارات نافذة؛ راجع `docs/adr/README.md` و`docs/operations/RECONCILIATION_2026-11-21.md`.

لا تعتمد قيماً مقترحة للتوازن أو تغيّر قواعد اللعب على أنها نهائية دون قرار صريح. استخدم حالات المشروع مثل `PROPOSED` و`PROPOSED FOR PLAYTEST` و`APPROVED` و`IMPLEMENTED` و`VERIFIED` و`TBD` بدقة. لا تصف المحاكاة بأنها اختبار لعب بشري، ولا تصف اختبار Python بأنه مقارنة parity بين C# وPython.

## Git والتحديثات

الفرع الدائم الحالي هو `main`، وتوثّق `ROADMAP.md` و`docs/governance/GIT_AND_MERGE_POLICY.md` إدخال التغييرات المعتمدة مباشرة إلى `main`. اتبع السياسة الحية وتعليمات مالك المستودع لهذه المهمة. لا تفرض PR-only ولا تنشئ سياسة فروع جديدة من تلقاء نفسك، ولا تتجاوز حماية المستودع. إذا رُفض الدفع أو ظهر تعارض، أوقف العملية ووثّق السبب. يحظر `force push` واستبدال تاريخ Git أو مجلد `.git`.

اجعل كل تغيير محدوداً وقابلاً للمراجعة. لا ترفع أسراراً أو ملفات `.env` أو شهادات توقيع أو مخرجات محاكاة. حدّث الفهارس والتقارير والبصمات ذات الصلة عندما تتغير الوثائق أو إعدادات CI.

## التحقق المحلي

اختبارات Domain تستهدف `net10.0`؛ شغّلها من جذر المستودع حتى يُقرأ `global.json` الجذري (`10.0.100`):

```bash
dotnet test tests/CostOfStaying.Domain.Tests/CostOfStaying.Domain.Tests.csproj --configuration Release
python3 tools/balance_simulator/test_parity.py
```

اختبارات Core تستهدف .NET 10 وتستخدم `global.json` مستقلاً. شغّلها من مجلد الاختبارات:

```bash
cd tests/CostOfStaying.Core.Tests
dotnet test CostOfStaying.Core.Tests.csproj --configuration Release
```

`test_parity.py` يختبر محاكي Python فقط. يشغّل CI اختبار smoke محدوداً يستدعي `tools/playtest/run_sessions.py` لجلسة محاكاة واحدة؛ لا يشغّل التشغيلات الكاملة، ومخرجاته محاكاة اصطناعية وليست جلسات بشرية.

## GitHub Actions

توجد أربعة Workflows: `.github/workflows/ci.yml` لـDomain/Python، و`.github/workflows/core-ci.yml` لـCore/.NET 10، و`.github/workflows/docs-governance.yml` لتدقيق الوثائق، و`.github/workflows/opencode-review.yml` لمراجعة OpenCode اليدوية. يعمل خطا Domain/Python وCore عند الدفع وطلبات الدمج وبجدولة أسبوعية، ويتضمن الأول فحص صياغة ملفات Python عبر `compileall` وفحوص نظافة Workflows. يتطلب OpenCode تشغيلًا يدويًا على فرع المراجعة وتأكيدًا صريحًا لإرسال محتوى المستودع العام إلى مزود النموذج؛ لا يعمل تلقائياً على PRs. يمنح CI صلاحية `contents: read` فقط ويثبت إصدارات Actions على SHAs كاملة، كما يمنع إعداد الوكيل shell والكتابة. وجود YAML أو نجاح اختبار محلي لا يثبت نجاح GitHub Actions. سجّل نتيجة كل تشغيل مع رابط التشغيل وcommit SHA وإصدارات SDK وعدد الاختبارات. لا تصف CI بأنه `VERIFIED` قبل ظهور تشغيل فعلي ناجح على SHA محدد.

## التوثيق والتصميم

استخدم أسماء الوثائق الموجودة، وأضف روابطها إلى `docs/README.md` وسجلها في `docs/governance/POLICY_REGISTER.md` عند انطباقه. أي قرار معماري جديد يتطلب ADR واضحاً وموافقة موثقة؛ لا تستنتج الاعتماد من تعليق كود أو نسخة أرشيف. يبقى Domain وCore منفصلين كما هما في الشفرة حتى يصدر قرار معتمد بشأن الحد أو الترحيل. راجع `ROADMAP.md` لمعرفة الأعمال المنجزة والمفتوحة وحدود ما جرى اختباره.
