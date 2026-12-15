# CostOfStaying

لعبة بقاء نفسي جماعية؛ تستنزف `Vitality` بمرور الوقت، ويؤخر نقل المعاناة الانهيار لكنه يضيف كلفة `Betrayal`. المشروع في مرحلة ما قبل الإنتاج؛ القواعد وقيم التوازن المقترحة ليست قرارات نهائية.

## الحالة الفعلية للمشروع

- `src/CostOfStaying.Domain/`: منطق المجال المستقل عن Unity، ويستهدف `netstandard2.1`.
- `src/CostOfStaying.Core/`: طبقة Core منفصلة حالياً، وتستهدف `netstandard2.1`.
- `src/CostOfStaying.Server.Runtime/`: بلاطات Server Runtime (`MatchMailbox`، ingress limits، rate limiter، telemetry) وعقد `ITransportAdapter`؛ ليست مزود نقل فعلياً ولا خادماً شبكياً عاملين.
- `tests/CostOfStaying.Domain.Tests/`: اختبارات NUnit تستهدف `.NET 10`.
- `tests/CostOfStaying.Core.Tests/`: اختبارات NUnit تستهدف `.NET 10` وتستخدم SDK الجذري نفسه المحدد في `global.json`.
- `tests/CostOfStaying.Host.Tests/` و`tests/CostOfStaying.Server.Runtime.Tests/`: اختبارات NUnit تستهدف `.NET 10` بخط CI مستقل.
- `tests/parity/`: مقارن وسجل سيناريوهات مسودة parity بين C# Domain ومحاكي Python؛ الحالة موثقة في `tests/parity/README.md`.
- `prototypes/`: نماذج تنفيذية (`UnityPrototype` و`Playtest` و`ParityRunner`)؛ وجودها لا يثبت تكامل Unity أو بناء Android.
- `tools/balance_simulator/`: محاكي Python وملفات presets ومسح المعاملات.
- `tools/playtest/`: مولد سجلات جلسات محاكاة آلية؛ لا ينتج جلسات لعب بشرية.
- `test_parity.py` يختبر سلوك محاكي Python فقط؛ لا يشغّل C# ولا يثبت التكافؤ بين اللغتين.
- لا يوجد مشروع Unity أو بناء Android/iOS أو خادم شبكي قابل للتشغيل في هذا المستودع حتى تاريخ هذه المراجعة.

## التحقق المحلي

من جذر المستودع، شغّل خط Domain وPython:

```bash
dotnet restore CostOfStaying.sln
dotnet build CostOfStaying.sln --configuration Release --no-restore
dotnet test CostOfStaying.sln --configuration Release --no-build
python3 tools/balance_simulator/test_parity.py
```

اختبارات Core تستخدم SDK الجذري نفسه. شغّلها من مجلد الاختبارات لتنفيذ أوامر المشروع في موضعها المعتاد؛ سيكتشف .NET ملف `global.json` الجذري:

```bash
cd tests/CostOfStaying.Core.Tests
dotnet restore CostOfStaying.Core.Tests.csproj
dotnet build CostOfStaying.Core.Tests.csproj --configuration Release --no-restore
dotnet test CostOfStaying.Core.Tests.csproj --configuration Release --no-build --no-restore
```

لتشغيل الأدوات الاستكشافية:

```bash
python3 tools/balance_simulator/simulate.py --preset default --seed 42
python3 tools/balance_simulator/sweep.py --runs 20
python3 tools/playtest/run_sessions.py --sessions 10 --preset default
```

كل مخرجات المحاكاة فرضيات استكشافية فقط؛ لا تمثل جلسات لعب بشرية ولا تثبت توازناً معتمداً.

## Git وCI

- `main` هو الفرع الدائم المحمي. تُنفذ التغييرات عبر فروع عمل قصيرة العمر وPull Requests إلى `main`؛ لا تدفع مباشرة إلى `main` ولا تتجاوز الفحوص أو المراجعة المطلوبة.
- يوضح [جدول فحوص CI](docs/quality/CI_MATRIX.md) نطاق الاختبارات والأتمتة؛ وجود ملف Workflow لا يعني نجاح آخر تشغيل.
- يفحص Gitleaks نطاق PR/push، وتوجد مهمة CLI منفصلة لمسح كل تاريخ Git المتاح عبر `git log --all` على main والجدولة والتشغيل اليدوي؛ لا يُعلن اكتمال المسح التاريخي قبل أول تشغيل ناجح وفرز نتائجه. ويفحص actionlint تعريفات Workflows، ويفحص zizmor مخاطر GitHub Actions. مراجع Actions مثبتة على SHAs كاملة، وzizmor مثبت على 1.33.1.
- يثبت خط Python أداة Ruff على 0.17.6 ويفحص التنسيق والمخالفات في `tools/`. للتشغيل المحلي بعد تثبيت Ruff:

  ```bash
  ruff format --check tools/
  ruff check tools/
  ```

- إعداد `stryker-config.json` مخصص لتجربة Mutation Testing في Domain يدوياً، وليس خطوة CI أو دليلاً على جودة الاختبارات. بعد تثبيت الأداة 5.1.0:

  ```bash
  dotnet tool install --global dotnet-stryker --version 5.1.0
  cd tests/CostOfStaying.Domain.Tests
  dotnet stryker --config-file ../../stryker-config.json
  ```

- إعداد Workflow لا يثبت نجاح CI. يجب التحقق من نتيجة GitHub Actions الفعلية وربطها بـcommit SHA قبل وصف الفحوص بأنها `VERIFIED`.
- آخر قراءة موثقة لإعدادات Secret scanning وPush protection كانت بتاريخ 2026-11-24؛ لا يوجد استنتاج بأن التنبيهات خالية. تعذرت قراءة Dependabot وCode Scanning alerts بسبب قيود صلاحيات التكامل. لا يُفعّل Dependabot security updates تلقائياً في هذه الدفعة.

## التوثيق والمساهمة

- راجع `CONTRIBUTING.md` لسياسة المساهمة والاختبارات، و`docs/README.md` لفهرس الوثائق.
- توجد على `main` سجلات ADR معتمدة (`ADR-102` و`ADR-103` و`ADR-104` اعتباراً من 2026-12-07) ومسودة واحدة `PROPOSED` (`ADR-101`)؛ يوضح `docs/adr/README.md` الحالة وطريقة التعامل مع المصادر الأرشيفية المتعارضة.
- السياسات الإجرائية الحالية وفهرسها موجودة في `docs/governance/`؛ أما قواعد اللعب وحد Domain/Core وبعض السياسات التقنية فما زالت مقترحة أو مفتوحة.
- يحدد `docs/quality/VERIFICATION_SCOPE_NOTE_2026-11-23.md` SHA ونطاق تشغيلات CI وCodeQL وحدود قراءة التنبيهات.

## حدود التحقق

نتائج الفحص المحلي المسجلة في التقارير السابقة تخص النسخ والبيئات التي فُحصت وقتها. لا تُنسب إلى `main` أو إلى GitHub Actions إلا إذا ارتبطت بالالتزام الصحيح وظهرت نتيجة التشغيل الفعلية.

## تعليمات وكلاء الذكاء الاصطناعي

- راجع `AGENTS.md` قبل أي تغيير آلي في المستودع.
- عند اختلاف تعليمات الوكيل مع قرار معماري أو سياسة موثقة، ارجع إلى ترتيب مصادر الحقيقة المذكور في `AGENTS.md` وإلى القرار/الوثيقة الأعلى أولوية.
- اتبع سياسة Git الحالية في `ROADMAP.md`؛ لا تعتبر وجود AGENTS.md تغييراً تلقائياً لسياسة الفروع أو الدمج.
