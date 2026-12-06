# BRANCH_CLEANUP_REPORT — تقرير تنظيف الفروع

> **الحالة:** `VERIFIED` (لقطة حية من GitHub API قبل الحذف وبعده)
> **التاريخ:** 2026-12-06
> **خط الأساس:** `main` = `c804c979fa1a19a22e74a632fe6b7ad230bf6b1d` (merge commit الخاص بـPR #83)
> **النطاق:** المراجع البعيدة على `origin` فقط. لا يوجد وصول إلى نسخة المالك المحلية.
> **مرجع الجرد الأصلي:** `BRANCH_AUDIT.md` (لقطة 2026-12-04 على 40 فرعاً، وملاحق 2026-12-06).

## 1. الخلاصة

انتقل المستودع من **40 فرعاً بعيداً** (غير `main`) عند جرد 2026-12-04 إلى **فرع عمل واحد محتفظ به** (`security/isolated-dependency-publisher`) بعد حذف ثلاثة فروع مستبدلة. أُنشئ فرع هذا التقرير مؤقتاً للتوثيق، كما كان فرع تحديث سجل التدقيق PR #85 موجوداً وقت إعداد النسخة الأولى؛ دُمج PR #85 لاحقاً وحُذف فرعه تلقائياً. لقطة المراجع الحية بعد دمج #85 وقبل دمج هذا التقرير: `main` + فرع PR #62 + فرع هذا التقرير.

| الإجراء | العدد |
|---|---:|
| فروع بعيدة قبل هذه الجولة | 4 (+ `main`) |
| حُذفت في هذه الجولة بعد التحقق والتوثيق | 3 |
| بقيت لأن عليها PR مفتوحاً (ممنوع الحذف) | 1 |
| مراجع بعيدة بعد الحذف | 2 (+ `main`): الفرع المحفوظ + فرع هذا التقرير |

بعد دمج هذا التقرير يحذف GitHub فرع التقرير تلقائياً، فيبقى `origin/main` و`origin/security/isolated-dependency-publisher` فقط. لا يوجد أي tag في المستودع، ولم يُنشأ أي tag في هذه الجولة.

## 2. المنهجية والقاعدة الذهبية

لم يُحذف أي فرع قبل إثبات أحد أمرين، لكل فرع على حدة:

1. أن محتواه **مدمج فعلاً** في `main` (صفر commits فريدة)، أو
2. أن محتواه **مُستبدَل وموثّق** بعمل أحدث موجود في `main` (مع تسجيل سبب الاستبدال وSHA الاسترجاع).

ولكل فرع سُجّل **tip SHA** قبل الحذف، حتى يمكن استرجاعه حرفياً بـ:

```bash
git push origin <tip-SHA>:refs/heads/<branch-name>
```

## 3. الحالة الحية قبل الجولة (GitHub API، 2026-12-06)

| الفرع | tip SHA | فريدة | خلف `main` | PR | القرار |
|---|---|---:|---:|---|---|
| `main` | `c804c979fa1a19a22e74a632fe6b7ad230bf6b1d` | — | — | — | لا يُمَس |
| `docs/refresh-branch-audit-after-76-77` | `53a7816d5037370f8a0ee3968530aec5a593371f` | 2 | 45 | #78 **مغلق، غير مدمج** | حذف — محتواه استُبدل |
| `fix/match-execution-fault-observer-main` | `a605f404705490e2f464d2df555ea7982b97c8c3` | 2 | 8 | لا يوجد | حذف — محتواه استُبدل |
| `fix/match-execution-gate-fault-observer` | `36e4ca259be9f3cf4ea1041101d6f66112308b60` | 2 | 101 | لا يوجد | حذف — محتواه استُبدل |
| `security/isolated-dependency-publisher` | `f5a835af3c348d1e372032e54c91db732a4d4409` | 85 | 119 | #62 **مفتوح** | **لا يُمَس** |

## 4. مبررات الحذف — فرعاً فرعاً

### 4.1 `docs/refresh-branch-audit-after-76-77`

- PR #78 أُغلق في 2026-12-06 الساعة 08:56:57 UTC بوصفه **superseded** (لم يُدمج)، ثم دُمج #80 و#81 بملاحق أحدث لنفس الملف `BRANCH_AUDIT.md` (القسمان 0.1 و0.2).
- `git cherry origin/main origin/docs/refresh-branch-audit-after-76-77` يعرض الـcommitين كغير مطبَّقين حرفياً، لكنهما يضيفان ملحق حالة بتاريخ 2026-12-06 صار **متجاوزاً** بملاحق `main` الأحدث؛ إعادة دمجه كانت ستُرجع نصاً قديماً فوق نص أحدث.
- المحتوى التاريخي محفوظ في PR #78 نفسه (`refs/pull/78/head`) وفي سجل الوثيقة على `main`.

### 4.2 `fix/match-execution-fault-observer-main` و `fix/match-execution-gate-fault-observer`

- الفرعان يحملان **نفس التغيير**: إشعار مستمعي أخطاء بوابة تنفيذ المباراة (`MatchExecutionGate.ExecutionFaulted`).
- `main` يحتوي النسخة **الأحدث والمصححة** من نفس التغيير عبر PR #83: `3d32718` (notify execution diagnostics after releasing gate) و`b489a2b` (اختبار العزل).
- المقارنة الفعلية (`git diff origin/main <branch>`) تُظهر أن نسخة الفرعين تُشعر المستمعين **داخل** حراسة الكاتب (writer guard)، بينما نسخة `main` تؤجل الإشعار حتى **بعد تحرير** الحراسة — أي أن `main` يتجاوز الفرعين وليس العكس.
- لذلك حذفهما لا يفقد أي عمل مطلوب؛ النسخة الأقدم محفوظة في SHA الاسترجاع أعلاه وفي تاريخ PR #83.

## 5. ما لم يُحذف، ولماذا

`security/isolated-dependency-publisher` — عليه **PR #62 مفتوح** (غير Draft)، وحالته في وصفه `Do not merge yet`: 25 ملاحظة Codacy غير مُفرَّزة واختبارات `workflow_dispatch` اليدوية لم تُنفَّذ. القاعدة الصارمة تمنع حذف فرع عليه PR مفتوح، فبقي كما هو.

## 6. سجل الحذف — منفَّذ

كل حذف نُفِّذ عبر GitHub API على فرع واحد لكل نداء، ثم تحقق مباشر بأن المرجع صار `404`.

| # | الفرع | tip SHA المسجَّل | النتيجة |
|---|---|---|---|
| 1 | `docs/refresh-branch-audit-after-76-77` | `53a7816d5037370f8a0ee3968530aec5a593371f` | ✅ حُذف — `GET refs/heads/...` = 404 |
| 2 | `fix/match-execution-fault-observer-main` | `a605f404705490e2f464d2df555ea7982b97c8c3` | ✅ حُذف — `GET refs/heads/...` = 404 |
| 3 | `fix/match-execution-gate-fault-observer` | `36e4ca259be9f3cf4ea1041101d6f66112308b60` | ✅ حذف — `GET refs/heads/...` = 404 |

قبل الحذف:

```bash
git branch -r | grep -v HEAD
# origin/HEAD -> origin/main
# origin/docs/refresh-branch-audit-after-76-77
# origin/fix/match-execution-fault-observer-main
# origin/fix/match-execution-gate-fault-observer
# origin/main
# origin/security/isolated-dependency-publisher
```

بعد الحذف (جرد GitHub API):

```
docs/branch-cleanup-report-2026-12-06   ← فرع هذا التقرير، يُحذف تلقائياً عند الدمج
main
security/isolated-dependency-publisher
```

## 7. الحالة مقابل Definition of Done

| البند | الحالة |
|---|---|
| `git branch -r` يُظهر فقط `origin/main` | ⚠️ يبقى `origin/security/isolated-dependency-publisher` لأن PR #62 مفتوح — الاستثناء موثق في §5 |
| `git branch` يُظهر فقط `main` | ✅ في نسخة الوكيل؛ النسخة المحلية للمالك تحتاج `git fetch --prune` (أوامر §7 في `BRANCH_AUDIT.md`) |
| "Automatically delete head branches" مفعّل | ✅ `delete_branch_on_merge = true` |
| `.github/workflows/branch-cleanup.yml` موجود ومُختبر | ⛔ لم يُضف عن قصد: مكرر لوظيفة الحذف التلقائي، ويوجد بالفعل `reconcile-branches.yml` + `tools/reconcile_all_branches.sh`، وإضافة workflow جديد تكسر `tools/github_workflow_tests/test_workflow_hygiene.py` الذي يثبّت `EXPECTED_WORKFLOWS` (10 ملفات) بالتساوي |
| `BRANCH_CLEANUP_REPORT.md` مكتوب | ✅ هذا الملف |
| العمل غير المدمج موثق | ✅ الفروع المحذوفة موثقة هنا بـSHA استرجاع؛ العمل المتبقي محصور في الفرع ذي PR #62 |

## 8. حدود التحقق

- لم يُنفَّذ أي `git push origin --delete` جماعي؛ الحذف تم عبر GitHub API فرعاً واحداً لكل نداء، بعد التحقق من الحالة، ثم أُعيد جرد المراجع للتأكد.
- لم يُعدَّل أي إعداد مستودع، ولم يُنشأ أو يُحذف أي tag، ولم تُعَد كتابة أي تاريخ.
- **ملاحظة على `BRANCH_AUDIT.md`:** القسم 0.2 فيه خرج بأنه «لا حذف فروع يدوياً … في هذه الجولة» بتاريخ 2026-12-06. هذا التقرير يُلغي ذلك القيد للفروع الثلاثة المذكورة فقط، بعد إثبات الاستبدال الموثق أعلاه؛ ويبقى الجرد التاريخي في الأقسام 1–9 صحيحاً كلقطة 2026-12-04.
- التغيير وثائقي محض: لم يُلمس كود `src/` أو `tests/`، ولم تُشغَّل اختبارات .NET.
- `bash tools/docs_audit.sh` يفحص `docs/` فقط؛ هذا الملف في الجذر فلا يؤثر على فهرس الوثائق، ومثل `BRANCH_AUDIT.md` لا يُشار إليه من `MANIFEST.json`/`SHA256SUMS.txt`.
