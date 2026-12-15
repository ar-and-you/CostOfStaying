# تقرير تدقيق حالة المستودع وخطة التسوية — 2026-12-13

## النطاق والمرجع

- المستودع: `ar-and-you/CostOfStaying`.
- الفرع الافتراضي: `main`.
- SHA الأساس الظاهر في رؤوس PRs المفتوحة: `f76f27c5d31434e0d83a9f6b99b3d1e8c390e71b`.
- فرع التوثيق الذي يحمل هذا التقرير: `docs/diagrams-research-root-archive-2026-12-10`.
- هذا التقرير لقطة مؤرخة؛ يجب إعادة قراءة GitHub قبل أي دمج أو حذف.
- لا يوجد هنا أي تغيير في قواعد اللعب أو التوازن أو قرار النقل أو المعمارية.

## نتيجة الجرد الحي

| البند | النتيجة | التفسير |
|---|---:|---|
| فروع GitHub | 11 | `main` + 10 فروع عمل |
| PRs المفتوحة | 9 | #121–#129، وكلها Draft في القراءة الحالية |
| صلاحية الحساب | push=true, admin=false, maintain=false | لا توجد صلاحية إدارية مثبتة لتغيير قواعد المستودع |
| مراجعات GitHub المسجلة | لا توجد مراجعات في #128 و#129 | التعليقات ليست موافقة Review |
| فرع دائم مقترح | `main` فقط | فروع PR المؤقتة تبقى حتى حسم التغييرات ثم تزال |

### فروع العمل وطلبات الدمج

| PR | الفرع | Ahead عن main | الحالة / الملاحظة |
|---:|---|---:|---|
| #121 | `refactor/core-identity-only-membership-2026-12-07` | 13 | Draft؛ تغيير Core وServer Runtime، يحتاج مراجعة هندسية واختبارات exact-head |
| #122 | `feat/host-bounded-tick-delta-2026-12-07` | 6 | Draft؛ تغيير Host، يحتاج مراجعة دلالات الوقت والـtick |
| #123 | `docs/reconcile-live-status-v2-2026-12-07` | 59 | Draft؛ تسوية وثائق وADR-107، ويجب مراجعة التداخل مع #128 |
| #124 | `fix/betrayal-id-domain-comparison-2026-12-07` | 4 | Draft؛ تغيير Core/Domain identity semantics |
| #125 | `fix/domain-enforce-adr106-collapse-skip-2026-12-07` | 4 | Draft؛ يطبق ADR-106 المقبول، يتطلب تحقق Domain exact-head |
| #126 | `fix/sweep-report-zero-outcome-bounds-2026-12-07` | 7 | Draft؛ أداة إحصائية واختبارات Python |
| #127 | `test/core-cross-composition-replay-cleanup-2026-12-07` | 1 | Draft؛ اختبار Core فقط |
| #128 | `docs/diagrams-research-root-archive-2026-12-10` | 7 | Draft؛ مخططات، خطة تنفيذ، بحث متخصصين، ونقل 12 تقريراً تاريخياً إلى الأرشيف |
| #129 | `test/host-executor-atomicity-66-2026-12-10` | 2 | Draft؛ اختبار Host، لكنه يتضمن أيضاً تغييرات التوثيق/الأرشفة المتداخلة مع #128 |
| — | `fix/renumber-unity-networking-adr-107-2026-12-07` | 5 | لا يوجد PR مفتوح مرتبط في الجرد؛ يتقاطع موضوعه مع ADR-107 في #123، ولا يُحذف قبل إثبات أن محتواه محفوظ |

الأعداد أعلاه هي عدد commits لكل مقارنة فرع مع `main`، وقد تتداخل commits بين الفروع؛ لا تجمعها بوصفها عدداً فريداً.

## أدلة CI المتاحة

### PR #128 — SHA `a2c027aedffd540776205efe0e3d2875be9fef6d`

| Workflow | Run ID | النتيجة |
|---|---:|---|
| Security & Workflow Hardening | 48794800598 | PASS |
| Security and maintenance research | 48794800485 | PASS |
| Documentation Governance | 48794800566 | PASS |
| Server Runtime CI (.NET 10) | 48794800503 | PASS |
| Core CI (.NET 10) | 48794800443 | PASS |
| Branch lifecycle policy | 48794800508 | PASS |
| Domain and Python CI | 48794800638 | PASS |

Codacy علّق بنتيجة 0 findings على هذا الرأس. لم تظهر مراجعة GitHub مستقلة مسجلة على PR #128. هذه النتائج تثبت نجاح هذه التشغيلات على SHA المحدد فقط؛ ولا تثبت مراجعة بشرية أو اعتماد قرارات المنتج.

### PR #129 — SHA `f47e818e8e95d203f241a3ce51e67285fd12d1c4`

| Workflow | Run ID | النتيجة |
|---|---:|---|
| Core CI (.NET 10) | 48638795008 | PASS |
| Security and maintenance research | 48638794931 | PASS |
| Server Runtime CI (.NET 10) | 48638795026 | PASS |
| Domain and Python CI | 48638794911 | PASS |
| Security & Workflow Hardening | 48638795172 | PASS |
| Documentation Governance | 48638795136 | PASS |
| Branch lifecycle policy | 48638794989 | PASS |

**BLOCKED للدمج:** توجد ملاحظة Codacy على الرأس تفيد بـ14 finding جديدة (12 BestPractice و2 CodeStyle) و`action_required`. كما توجد ملاحظة اعتماد موثقة: #129 يتضمن تغييرات التوثيق/الأرشفة الموجودة في #128 إضافة إلى اختبار Host؛ لا تدمج #129 قبل حسم #128 وإعادة مقارنة diff. لا توجد مراجعة GitHub مستقلة مسجلة على #129.

### بقية PRs #121–#127

**NOT VERIFIED في هذا التقرير:** لم تُربط هنا جميع check-runs لكل SHA حديث، ولم تُقرأ كل سجلات الوظائف ومراجعات كل طلب. لا تنقل نتائج CI قديمة أو نتائج فرع إلى رأس آخر.

## نتائج فحص الوثائق والمعمارية

- `AGENTS.md` و`ROADMAP.md` يؤكدان أن المشروع Pre-production، وأن `main` هو الفرع الدائم، وأن تغييرات قواعد اللعب/التوازن والقرارات الحساسة تتطلب مراجعة بشرية.
- `README.md` يصرح بعدم وجود مشروع Unity أو Android/iOS build أو خادم شبكي قابل للتشغيل في خط الأساس الحالي.
- توجد خطة تنفيذ رئيسية ومخططات معمارية/دورة حياة/دخول أوامر/CI في PR #128.
- تقرير مراجعة المصادر المتخصصة يظل `PROPOSED`: لا يوجد تواصل مثبت مع مهندس Unity/networking أو مختص أمن أو خصوصية أو مصمم ألعاب مستقل.
- `docs/quality/CI_MATRIX.md` يوضح أن وجود Workflow لا يثبت نجاح تشغيله، وأن نجاح اختبار Python لا يثبت تكافؤ Python وC#.
- بيانات المستودع أظهرت صلاحية `push` دون `admin` أو `maintain`. لا يمكنني من هذه الصلاحيات تأكيد/فرض branch protection أو rulesets.

## مخطط التسوية المعتمد إجرائياً

```mermaid
flowchart TD
    A[تجميد لقطة main وrefs] --> B[تصنيف كل PR والفرع]
    B --> C[فحص diff والاعتماديات والتعليقات]
    C --> D[فحص CI على SHA الدقيق]
    D --> E{مراجعة بشرية مطلوبة؟}
    E -->|نعم| F[طلب مراجعة مختص مستقل]
    F --> G{موافقة وملاحظات محلولة؟}
    E -->|لا| G
    G -->|لا| H[إصلاح أو إبقاء Draft]
    H --> C
    G -->|نعم| I[إخراج PR من Draft]
    I --> J[دمج PR مستقل وفق سياسة السجل]
    J --> K[تحقق ما بعد الدمج على main]
    K --> L[إغلاق Issue عند استيفاء معيارها]
    L --> M[حذف فرع العمل بعد التأكد من حفظ commits]
    M --> N[إعادة جرد refs حتى يبقى main فقط]
```

## ترتيب التسوية المقترح

1. **#128 أولاً:** توثيق ومخططات وأرشفة. CI المتاح ناجح وCodacy على الرأس يعرض 0، لكن يلزم مراجعة بشرية للتأكد من صحة المخططات وروابط الأرشيف قبل جعله Ready.
2. **#123:** مراجعة مستقلة للوثائق وADR-107 وتعارض التسمية؛ يجب مقارنة الملفات مع #128 وتحديد نسخة واحدة فقط من التوثيق النهائي.
3. **#129:** لا يدمج بصورته الحالية. بعد حسم #128، أعد تأسيس اختبار Host على أحدث `main` أو أثبت diff نظيفاً، وفرز 14 finding، ثم اطلب مراجعة Host مستقلة.
4. **#121 و#122 و#124 و#125:** مراجعات منفصلة حسب المجال (Core/Domain/Host)؛ لا دمج جماعي. يجب مراجعة semantics ونتائج exact-head.
5. **#126 و#127:** مراجعة الاختبارات/أداة المحاكاة والتحقق من عدم تغيير ادعاءات parity أو قواعد المنتج.
6. بعد حسم كل PR: تحقق من أن كل commit/تغيير فريد محفوظ في `main`، ثم احذف branch المرتبط فقط. أغلق PR غير المدمج مع سبب موثق بدلاً من حذف تاريخ Git.
7. احذف الفرع غير المرتبط الخاص بـADR-107 فقط بعد التأكد من أن كل تغيير فريد فيه موجود في النسخة النهائية المدمجة.

## قرار تاريخ Git والفروع

- الهدف هو فرع دائم واحد: `main`.
- لا يُعاد كتابة تاريخ `main`، ولا تستخدم force-push.
- **Merge commit** يحافظ على commits الأصلية كجزء من تاريخ `main`. **Squash merge** يحفظ التغيير النهائي في commit واحد لكنه لا يحتفظ بكل commits الفرع كـcommits منفصلة على `main`. لذلك إذا كان شرط المالك هو الاحتفاظ بكل commits الأصلية، فاختر merge commit للطلبات التي تكون commits فيها ذات معنى، بعد التحقق من سياسة المشروع.
- حذف branch ref بعد الدمج لا يمحو commits التي أصبحت reachable من `main`. أما PRs المغلقة/المُدمجة فتبقى سجلات GitHub؛ لا يوجد إجراء آمن يعيدها إلى حالة «لم توجد».

## مراجعة خارجية ومصادر

المصادر الأولية التي استُخدمت لتحديد بوابات الدمج والتوثيق:

- GitHub protected branches and required reviews/checks: https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches
- GitHub merge strategies and history preservation: https://docs.github.com/en/pull-requests/collaborating-with-pull-requests/incorporating-changes-from-a-pull-request/about-pull-request-merges
- GitHub stacked PR ordering: https://docs.github.com/en/pull-requests/get-started/about-stacked-prs
- GitHub rulesets: https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/about-rulesets
- MADR: https://adr.github.io/madr/
- .NET Channels: https://learn.microsoft.com/en-us/dotnet/core/extensions/channels
- Unity NGO authority: https://docs.unity.cn/Packages/com.unity.netcode.gameobjects%402.5/manual/terms-concepts/authority.html
- LiteNetLib: https://github.com/RevenantX/LiteNetLib
- FishNet: https://fish-networking.gitbook.io/docs

بحث المجتمع مفيد لاشتقاق أسئلة واختبارات، لكنه لا يساوي مراجعة مستقلة أو قياساً قابلاً لإعادة الإنتاج. لم يتم التواصل مع أي خبير بشري أو طلب موافقة خارجية في هذه الجولة.

## سجل التنفيذ والقيود

| العنصر | الحالة |
|---|---|
| قراءة metadata والفروع وPRs المفتوحة | PASS |
| قراءة تعليمات الوكلاء وREADME وROADMAP وCI matrix | PASS |
| فحص CI الدقيق لـ#128 و#129 | PASS للتشغيلات المذكورة |
| فحص مراجعات GitHub لـ#128 و#129 | PASS: لا توجد مراجعات مسجلة |
| Codacy لـ#128 | PASS: 0 findings على الرأس المذكور |
| Codacy لـ#129 | FAIL/BLOCKED: 14 findings وaction_required |
| فحص كل PRs #121–#127 على رؤوسها الدقيقة | NOT RUN في هذه الدفعة |
| تواصل مع مختصين بشريين | NOT RUN |
| تغيير قواعد GitHub / branch protection | BLOCKED: لا توجد admin/maintain |
| دمج PRs أو حذف فروع | NOT RUN: طلبات الدمج Draft وبوابات المراجعة لم تكتمل |
| تغيير كود اللعبة أو قواعدها | NOT RUN |

**الخطوة التالية:** مراجعة exact-head لـ#121–#127، ثم إصلاح التداخل بين #123/#128/#129 وتحديث هذه الخطة بأدلة CI الجديدة. لا تُعتبر هذه المرحلة تصريحاً بدمج غير مراجع أو حذف refs.
