# خريطة workflows و بوابات CI — 2026-12-10

الحالة: مستمد من `.github/workflows/` على `main` (16 ملفاً). المخطط وصفي؛ المصفوفة المرجعية المعتمدة تبقى [مصفوفة CI الفعلية](../quality/CI_MATRIX.md).

## سير العمل داخل PR إلى main

```mermaid
flowchart LR
    DEV["وكيل/مطوّر"] -->|فرع عمل + Push| PR["Pull Request إلى main"]
    PR --> G1{"بوابات آلية"}
    subgraph CHECKS["فحوصات PR"]
        DOTNET["ci.yml + core-ci.yml +<br/>server-runtime-ci.yml: بناء واختبارات C#"]
        PY["python-quality.yml +<br/>playtest-prototype.yml: محاكاة واختبارات Python"]
        DOCS["docs-governance.yml:<br/>docs_audit — روابط وأيتام"]
        SEC["security-hardening.yml +<br/>security-research.yml"]
        BRANCHP["branch-policy.yml +<br/>reconcile-branches.yml: حوكمة الفروع"]
        REVIEW["opencode-review.yml:<br/>مراجعة آلية"]
    end
    G1 --> CHECKS
    CHECKS --> GREEN{"كل الفحوصات خضراء؟"}
    GREEN -->|نعم| MERGE["دمج المالك فقط +<br/>حذف الفرع تلقائياً"]
    GREEN -->|لا| FIX["إصلاح على نفس الفرع"]
    FIX --> PR
```

## جرد الـ 16 workflow

| Workflow | الدور المستمد من الاسم والملف |
|---|---|
| `ci.yml` | بوابة PR الأساسية للبناء والاختبارات |
| `core-ci.yml` | اختبارات Core/Domain المركزة |
| `server-runtime-ci.yml` | اختبارات Server.Runtime |
| `python-quality.yml` | جودة أدوات Python (ruff + unittest) |
| `playtest-prototype.yml` | محاكاة اللعب واختبارات الأدوات |
| `docs-governance.yml` | تدقيق الوثائق: روابط مكسورة وأيتام خارج الفهرس |
| `security-hardening.yml` | فحوصات صلابة الأمن |
| `security-research.yml` | مسح أمني بحثي |
| `dependency-inventory.yml` | جرد التبعيات |
| `dependency-updates.yml` | تحديثات التبعيات |
| `branch-policy.yml` | سياسة أسماء/مصير الفروع |
| `reconcile-branches.yml` | مصالحة الفروع القديمة |
| `release-package.yml` | تجميع حزمة الإصدار |
| `brand-asset-verification.yml` | التحقق من tokens والتباين وأصول العلامة |
| `transport-benchmark.yml` | benchmark نقل حتمي bounded وevidence artifact |
| `opencode-review.yml` | مراجعة OpenCode للـPRs العامة |

## قواعد الحوكمة المرتبطة

- الدمج إلى `main` يتم عبر PR فقط بقرار المالك؛ الحذف التلقائي للفرع بعد الدمج مفعّل — راجع [سياسة دورة حياة الفروع](../governance/BRANCH_LIFECYCLE_POLICY.md) و[سياسة Git والدمج](../governance/GIT_AND_MERGE_POLICY.md).
- أي وثيقة جديدة تحت `docs/` يجب أن تكون قابلة للوصول من [فهرس الوثائق](../README.md) وإلا فشل `docs_audit` كأيتام.
- لا يعتمد سير العمل الواحد نتيجة توازن أو قرار تصميمي؛ قيم التوازن تبقى قرارات مالك محجوزة.
