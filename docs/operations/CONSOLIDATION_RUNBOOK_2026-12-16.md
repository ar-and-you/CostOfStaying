# دليل تشغيل توحيد المستودع — 2026-12-16 (Runbook)

> **الغرض:** خطة تشغيلية تنفيذية لدمج الـ 28 PR المفتوحة في `main` نظيف واحد، مبنية على فرز موثق بالملفات (تقاطعات `#145` مع كل PR). هذا الدليل لا يعتمد قراراً معمارياً؛ وهو مكمل تشغيلي لقرارات [ADR-103](../adr/ADR-103_BRANCH_AND_PR_POLICY.md) (سياسة الفروع) و[ADR-102](../adr/ADR-102_ADR_NUMBERING_AND_ARCHIVE_CONFLICTS.md) (الترقيم).

## 1. المخطط — سير الدمج

```mermaid
flowchart TD
    A[بداية: main @ f76f27c\n+ 28 PR مفتوحة] --> B{"#155\nإصلاح hygiene test\nCI 19 pass"}
    B -->|merge| C["المستقلة الخضراء\n#152 #149 #127 #135 #137 #138"]
    C -->|merge واحد تلو الآخر| D{"#145\nالتكامل الشامل 94 ملفاً"}
    D -->|تعارض README / CI_MATRIX| D1[الثقة بنسخة #145]
    D -->|تعارض Match.cs أو TrustedMatchRuntime.cs| X[STOP — توقف فوري\nولا حل يدوي]
    D -->|merge| E["#150\nجناح parity السيناريوي"]
    E -->|CodeQL أحمر؟| E1[Re-run failed jobs ثم merge]
    E -->|merge| F{"#154\nمسودات ADR-108/109/110"}
    F -->|تعارض فهرس docs/adr/README.md| F1[إعادة أساس — تحفظ صفوف المسودات]
    F -->|merge| G["#136 ثم #156 ثم #157"]
    G --> H[إغلاق المستوعَبة:\n#121-#126 #128 #129 #131 #139 #141 #142 #143]
    H --> I{#151:\nمحتواها داخل #145؟}
    I -->|نعم| J[إغلاق Superseded]
    I -->|جزئياً| K[إعادة أساس ودمج]
    H --> L{#133 / #134\nbump Test.Sdk}
    L -->|Dependabot أعاد الأساس| M[دمج]
    L -->|لا يزال قديماً| N[إغلاق obsolete]
    J --> O[تحقق نهائي:\nCI أخضر + فرع واحد + حذف الفروع المدمجة]
    K --> O
    M --> O
    N --> O
```

## 2. قائمة الدمج التفصيلية (بالأدلة)

| # | PR | الحالة عند التحضير | مبرر الموضع | تعارض متوقع |
|---|---|---|---|---|
| 1 | #155 إصلاح `test_workflow_hygiene.py` | CI 19 pass | يفك قفل #136؛ ملف اختبار واحد، صفر تراكب | لا شيء |
| 2 | #152 `pyproject.toml` | CI أخضر | ملف جديد واحد | لا شيء |
| 3 | #149 قوالب issues + `CHANGELOG.md` | CI أخضر | ملفات جديدة كلياً (0/5 تراكب مع #145) | لا شيء |
| 4 | #127 `SessionCleanupServiceTests` | CI أخضر | ملف واحد (0/1 تراكب) | لا شيء |
| 5–7 | #135 #137 #138 bumps | CI أخضر | workflow واحد لكل منها | لا شيء |
| 8 | **#145** التكامل الشامل | CI أخضر (Codacy خارجي) | يمتص 13 PR (#121–#126، #128، #129، #131، #139، #141، #142، #143 — تقاطع ملفات كامل 100%) | `README.md`/`docs/quality/CI_MATRIX.md` مع #151 → **الثقة بـ #145** |
| 9 | **#150** parity suite | 15 pass (CodeQL stale + أداتان خارجيتان) | صفر تراكب مع #145 (0/23) | لا شيء متوقع |
| 10 | #154 مسودات ADR-108/109/110 | CI 17 pass | docs فقط؛ `docs/adr/README.md` يعيد #145 كتابته → بعد #145 | صفوف الفهرس → إعادة أساس |
| 11 | #136 bump `create-github-app-token` | يصبح أخضر بعد #155 | يعتمد على #155 | لا شيء |
| 12 | #156 ADR-111 | CI 17 pass | docs فقط | `docs/adr/README.md` مع #154 → تباع متتاليتين |
| 13 | #157 جرد دلالات Echo | 16 pass (Codacy خارجي) | docs فقط؛ مدخل قرار ADR-110 | `docs/README.md` محتمل (سطر واحد) |

## 3. قواعد التعارض (قرارات محسومة مسبقاً)

1. `README.md` / `docs/quality/CI_MATRIX.md` (بين #145 و#151): **الإصدار النسخة المصالَحة في #145** — ثم يُقيَّم محتوى #151 بعد الدمج.
2. `src/CostOfStaying.Domain/Match.cs` أو `src/CostOfStaying.Host/TrustedMatchRuntime.cs`: **توقف فوري** — لا حل يدوي دون مراجعة (الملفات تحت منطق لعب).
3. `docs/adr/README.md` و`docs/README.md` (بين مسوداتنا): إعادة أساس تحفظ كل الصفوف — إضافات لا تنافس.
4. أي تعارض غير مذكور: توقف واسأل.

## 4. بعد الدمج — خطوات التنظيف نحو "فرع واحد نظيف"

1. إغلاق الـ 13 PR المستوعَبة بتعليق `Superseded by #145` (بالأدلة في الجدول أعلاه).
2. حذف الفروع المدمجة من `Settings → Branches` (أو زر Delete branch في كل PR) — بما فيها `vibe/adr-proposals-27f070` اليتيمة.
3. `#133`/`#134`: إن أعاد Dependabot أساسهما تلقائياً بعد #143 (داخل #145) تُدمج؛ وإلا تُغلق `obsolete` (الترقية تُعاد لاحقاً).
4. التحقق النهائي: CI أخضر على main، `python3 -m unittest discover` للأدوات، `docs_audit.sh`، وعدّ الفروع الباقية (المستهدف: `main` + فروع العمل النشطة فقط).

## 5. ما بعد التوحيد (مجدول ومعلق على قرارات)

| الخطوة | الشرط |
|---|---|
| سيناريوهات parity: `hint-cooldown.json` + `spirit-transition.json` | دمج #150 |
| تنفيذ ADR-109 (حذف أنواع Vitality legacy) | دمج #145 + اعتماد المالك |
| مسودة provider حقيقي وفق ASVS/NIST 800-63b (بعد ADR-111) | اعتماد المالك + تحديد ASVS Level/AAL |
| نمذجة Echo في MatchSim + سيناريو `echo-collection.json` | اعتماد ADR-110 + دمج #150 |
| تقرير الجاهزية النهائي | إغلاق كل ما سبق |

## 6. تحديث التدقيق العميق — 2026-12-16 (جولة ثانية)

### 6.1 حالة القابلية للدمج الرسمية (GitHub `mergeable` لحظة الفحص)
| PR | mergeable | mergeState | التفسير |
|---|---|---|---|
| #145 #150 #152 #157 | MERGEABLE | UNSTABLE | لا تعارضات؛ UNSTABLE = فحوص خارجية فاشلة فقط (CodeFactor/Codacy/CodeQL stale) |
| #151 #154 #155 #156 #158 | MERGEABLE | **CLEAN** | جاهزة للدمج فوراً بلا أي عائق |

**لا يوجد أي PR بتعارض حالياً** — إذن الترتيب أعلاه يعمل كما هو، والتعارضات المحتملة كلها "تالية للدمج" (تظهر فقط بعد دمج #145).

### 6.2 حسم قضية #151 (تصحيح لافتراض سابق)
مقارنة محتوى فعلية: فرع #145 **لا يحتوي** أسطر #151 الخمسة (صفر تكرارات لـ `Server.Runtime`/`Host.Tests`/`tests/parity`/`prototypes` في README) ولا صف `branch-policy.yml` في `CI_MATRIX.md`. **القرار المحسوم: #151 ليست مستوعَبة — تُدمج**، في الموضع المعدل: بعد دمج #145 تُعاد أساسها على main الجديد (سأنفّذ إعادة الأساس بنفسي عبر PR فرعي، فالإضافات 5 أسطر فقط)، ثم تُدمج. لا تُغلق.

### 6.3 توجيه Dependabot (#133/#134) — مستند إلى مصادر متخصصة
- أفضل الممارسات (nesbitt.io "16 Best Practices for Reducing Dependabot Noise"): PRs تبعيات راكدة ~30 يوماً → إغلاق لتنظيف القائمة؛ Dependabot يعيد فتحها بفرع معاد الأساس تلقائياً عند الحاجة: <https://nesbitt.io/2026/01/10/16-best-practices-for-reducing-dependabot-noise.html>
- نقاش مجتمع GitHub الرسمي عن إدارة backlog الـ PRs (stale-bot والتنظيف الدوري): <https://github.com/orgs/community/discussions/163134>
- تحليل "Dependency Bot Backlog" (keypup.io): معظم PRs الاعتماديات المتراكمة لا تُدمج أبداً — التنظيف الدوري أفضل من التراكم: <https://www.keypup.io/blog/dependency-bot-backlog-dependabot-renovate-pull-requests/>

**التطبيق:** بعد دمج #145 (الذي يتضمن #143 بإدارة الحزم المركزية، و`Test.Sdk` ما زال `18.12.0` في `Directory.Packages.props` على main و#145 معاً): أغلق #133/#134 — وسيُعاد إنشاء bump نظيف تلقائياً من Dependabot على الأساس الجديد إن كان 18.13.0 ما زال متاحاً.

### 6.4 تحسين هيكلي مستقبلي — Merge Queue (مستند إلى GitHub Docs)
<https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/configuring-pull-request-merges/managing-a-merge-queue>
بعد حسم GOV-001 (branch protection): تفعيل **merge queue** على `main` يعطي فائدة "require up-to-date" دون انتظار يدوي لكل PR — ينطبق مباشرة على نمط التراكم الحالي. قرار مالك (لا يمكنني تغيير إعدادات الحماية).

### 6.5 ترتيب الدمج المعدل (نهائي)
```
#155 → #152 → #149 → #127 → #135 → #137 → #138
→ #145 → #150 → #151(بعد إعادة أساس آلية) → #154 → #136 → #156 → #157 → #158
→ إغلاق: #121-#126, #128, #129, #131, #139, #141, #142, #143 (Superseded by #145)
→ إغلاق: #133, #134 (obsolete — Dependabot يعيدها نظيفة)
```
