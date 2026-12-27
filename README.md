# CostOfStaying

لعبة بقاء نفسي جماعية؛ تستنزف `Vitality` بمرور الوقت، ويؤخر نقل المعاناة الانهيار لكنه يضيف كلفة `Betrayal`. المشروع في مرحلة ما قبل الإنتاج؛ القواعد وقيم التوازن المقترحة ليست قرارات نهائية.

## الحالة الفعلية للمشروع

- `src/CostOfStaying.Domain/`: منطق المجال المستقل عن Unity، ويستهدف `netstandard2.1`.
- `src/CostOfStaying.Core/`: طبقة Core منفصلة حالياً، وتستهدف `netstandard2.1`.
- `src/CostOfStaying.Host/`: نقطة تركيب Host تحتوي سجل ربط الهوية ونموذج Trusted Match Runtime/serialization أولياً؛ ليست خادماً شبكياً إنتاجياً ولا تثبت اكتمال gameplay handlers أو atomicity أو reconnect/persistence.
- `src/CostOfStaying.Server.Runtime/`: primitives أولية للـmailbox وحدود ingress والموارد ومعدل الأوامر والـtelemetry وعقد transport adapter؛ لا تمثل listener أو provider شبكياً إنتاجياً.
- `tests/CostOfStaying.Domain.Tests/`: اختبارات NUnit تستهدف `.NET 10`.
- `tests/CostOfStaying.Core.Tests/`: اختبارات NUnit تستهدف `.NET 10` وتستخدم SDK الجذري نفسه المحدد في `global.json`.
- `tests/CostOfStaying.Host.Tests/` و`tests/CostOfStaying.Server.Runtime.Tests/`: اختبارات NUnit تستهدف `.NET 10` لطبقتي Host وServer Runtime.
- `tests/parity/`: اختبارات comparator وأدوات مقارنة لقطة C# وPython واحدة؛ لا تثبت تكافؤاً عاماً بين التنفيذين.
- `prototypes/`: نماذج `ParityRunner` و`Playtest` وUnity محلية؛ وجودها لا يثبت اكتمال تكامل Unity أو بناء Android.
- `tools/balance_simulator/`: محاكي Python وملفات presets ومسح المعاملات.
- `tools/playtest/`: مولد سجلات جلسات محاكاة آلية؛ لا ينتج جلسات لعب بشرية.
- `tools/balance_simulator/test_parity.py` يختبر محاكي Python فقط؛ مقارنة اللغتين محصورة في fixture واحد موثق في `docs/quality/CI_MATRIX.md`.
- `prototypes/CostOfStaying.UnityPrototype/` يحتوي سكربتات محلية فقط، وليس مشروع Unity كاملاً؛ لا يوجد بناء Android/iOS أو خادم شبكي قابل للتشغيل في المستودع.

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

- `main` هو الفرع الدائم والمرجع الرسمي؛ سياسة المشروع تفرض الفروع وPull Requests ولا تسمح بالدفع المباشر. إعادة التحقق من GitHub API بتاريخ 2026-12-27 أعادت `protected=false` و`protection.enabled=false` وrequired checks غير مفروضة وقائمة rulesets فارغة. لذلك لا توجد حماية فرع فعالة ظاهرة حالياً؛ يتتبع Issue #201 إعادة تفعيلها. لا تتجاوز أي حماية أو فحوص عند تفعيلها.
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
- توجد سجلات ADR من `ADR-101` إلى `ADR-113`؛ `ADR-107` ما زال `PROPOSED` لاختيار شبكة Unity، بينما القرارات الأخرى مقبولة ضمن نطاقاتها المسجلة في `docs/adr/README.md`. اعتماد ADR-101 يحسم حدود Domain/Core ولا يعني اكتمال Host/transport أو اعتماد قواعد لعب جديدة.
- السياسات الإجرائية الحالية وفهرسها موجودة في `docs/governance/`؛ أما قواعد اللعب وحد Domain/Core وبعض السياسات التقنية فما زالت مقترحة أو مفتوحة.
- يحدد `docs/quality/VERIFICATION_SCOPE_NOTE_2026-11-23.md` SHA ونطاق تشغيلات CI وCodeQL وحدود قراءة التنبيهات.

## حدود التحقق

نتائج الفحص المحلي المسجلة في التقارير السابقة تخص النسخ والبيئات التي فُحصت وقتها. لا تُنسب إلى `main` أو إلى GitHub Actions إلا إذا ارتبطت بالالتزام الصحيح وظهرت نتيجة التشغيل الفعلية.

## تعليمات وكلاء الذكاء الاصطناعي

- راجع `AGENTS.md` قبل أي تغيير آلي في المستودع.
- عند اختلاف تعليمات الوكيل مع قرار معماري أو سياسة موثقة، ارجع إلى ترتيب مصادر الحقيقة المذكور في `AGENTS.md` وإلى القرار/الوثيقة الأعلى أولوية.
- اتبع سياسة Git الحالية في `ROADMAP.md`؛ لا تعتبر وجود AGENTS.md تغييراً تلقائياً لسياسة الفروع أو الدمج.
