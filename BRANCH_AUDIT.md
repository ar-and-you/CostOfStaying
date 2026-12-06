# BRANCH_AUDIT — جرد الفروع وتصنيفها

> **الحالة:** `PROPOSED` — تقرير جرد فقط. **لم يُحذف أي فرع، ولم يُدمج أي PR.**
>
> **التاريخ:** 2026-12-04
> **خط الأساس:** `main` = `a995151ccc4b45b50ce6897b012c436bbcf7229f`
> **النطاق:** الفروع البعيدة على `origin` فقط. لا يوجد وصول إلى نسخة المالك المحلية.

## 0. تحديث الحالة — 2026-12-06 (بعد دمج PR #76 و#77)

> هذا القسم يلغي الأرقام والحالات الواردة في الأقسام 1–8 أدناه بوصفها **لقطة تاريخية بتاريخ 2026-12-04**. لا تُستخدم جداولها القديمة لاتخاذ قرار حذف حالي.

- رأس `main` عند إعداد هذا التحديث: `e083e28d2904a720c5a9076fb783b870e392db57`.
- دُمجت PRs التالية على `main` في 2026-12-06: #74 و#73 و#75 و#65 و#69 و#76 و#77.
- حذف GitHub تلقائياً فروع PRs المدمجة #76 و#77؛ إعداد الحذف عند الدمج كان مفعلاً.
- الجرد الحي بعد الدمج: **5 فروع بعيدة إجمالاً، منها `main`، و4 فروع عمل**.
- الفروع البعيدة المتبقية:

| الفرع | الحالة التي تم التحقق منها |
|---|---|
| `security/isolated-dependency-publisher` | PR #62 مفتوح؛ لا يُحذف قبل معالجة بوابة Codacy واستكمال اختبارات التشغيل اليدوي |
| `docs/ai-agent-capability-expansion-2026-12` | PR #72 مفتوح ومسودة؛ ينتظر مراجعة بشرية مستقلة |
| `feat/trusted-match-executor` | فرع عمل بلا PR مفتوح ظاهر في الجرد؛ يلزم فحص commits الفريدة ومقارنته بعقد #66 قبل أي قرار |
| `docs/update-trusted-host-contract-after-d2` | فرع عمل بلا PR مفتوح ظاهر في الجرد؛ لا يُحذف قبل مقارنة محتواه الحالي مع `main` |

- PR #76 أضاف Host Identity Mapping Registry إلى `main`؛ يظل ذلك **حدّ ترجمة هويات فقط** ولا ينجز Trusted Match Host أو session binding أو persistence أو revision/snapshot strategy.
- PR #77 صحح جرد Workflows إلى 14، لكن هذا التحديث يصحح أيضاً قائمة الفروع في هذا الملف بعد دمج #76 و#77.
- لا تستنتج أن الفروع الأربعة المتبقية آمنة للحذف من غياب PR مفتوح؛ يجب مقارنة كل tip مع `main` وتوثيق commits الفريدة أولاً.
- لم يُنفذ حذف تاريخ Git أو force-push أو حذف لأي commit.

- ما يزال إعداد الحذف التلقائي عند الدمج مفعلاً وفق آخر بيانات الإعداد المتاحة؛ لا يعني ذلك أن جميع الفروع القديمة قد حُذفت.


## 1. الملخص

المستودع يحتوي **40 فرعاً بعيداً** غير `main`، و**صفر tags**.

| الفئة | العدد | الإجراء |
|---|---:|---|
| مدمج فعلاً في `main` (0 commits فريدة) | 3 | آمن من ناحية التاريخ — ينتظر تأكيد المالك لأنه فرع نسخة احتياطية/سجل دمج |
| غير مدمج + PR مفتوح | 18 | **لا يُمَس** |
| غير مدمج بلا PR مفتوح | 19 | ينتظر قرار المالك |
| أقدم من 30 يوماً | 0 | قاعدة الأرشفة لا تنطبق على أي فرع |

**الخلاصة:** لا يوجد سوى 3 فروع يمكن حذفها دون فقدان أي commit، وكلها فروع نسخ احتياطي/تنظيف. الهدف المعلن — "دمج كل الفروع النشطة في فرع واحد ثم حذف الباقي" — **غير قابل للتحقيق بأمان** في الحالة الراهنة، لأن 37 فرعاً تحمل commits غير موجودة في `main`، بعضها 131–198 commit متباعدة. تفاصيل ذلك في §2 و §6.

## 2. نتائج تُغيّر خطة التنفيذ — تُقرأ قبل أي حذف

1. **سياسة `main` تمنع الدفع المباشر.** ينص `AGENTS.md` §7 و`ROADMAP.md` على أن `main` فرع دائم محمي، وأن كل تغيير يمر عبر فرع عمل + Pull Request، ويحظر تجاوز حماية الفرع أو required checks. لذلك أُضيف هذا الملف عبر فرع `governance/branch-audit-2026-12-04` وPR، **لا** كالتزام مباشر على `main` كما تقترح التعليمات الأصلية.
2. **الحذف التلقائي عند الدمج مفعّل مسبقاً.** `delete_branch_on_merge = true` في إعدادات المستودع، أي أن المرحلة 5أ منجزة فعلاً ولا تحتاج أي إجراء.
3. **لم يُضف `.github/workflows/branch-cleanup.yml`، لسببين ملموسين:**
   - إنه مكرر تماماً لوظيفة `delete_branch_on_merge` المفعّلة أعلاه، وإضافة workflow زائد يخالف مبدأ أقل تغيير.
   - `tools/github_workflow_tests/test_workflow_hygiene.py` يثبّت `EXPECTED_WORKFLOWS` كمجموعة محددة ويقارنها **بالتساوي**؛ إضافة workflow دون تحديث ذلك الاختبار و`AGENTS.md` §5 (جرد العشرة workflows) تُفشل CI على أي PR لاحق.
   - إن أراد المالك الـworkflow رغم التكرار، فالتغيير المطلوب هو commit واحد يشمل: الـworkflow + تحديث `EXPECTED_WORKFLOWS` + تحديث جرد `AGENTS.md` §5 ورديفه في `docs/`. هذا خارج نطاق تقرير الجرد الحالي.
4. **"الدمج النهائي في فرع واحد" مستحيل بأمان هنا.** 37 فرعاً غير مدمج، وأكبرها `security/core-trust-boundaries-phase0` (131 commit فريدة، 198 خلف `main`) و`feature/server-runtime-mailbox` (40 فريدة). دمجها كلها "يدوياً" هو بالضبط ما تصفه التعليمات بأنه غير ممكن؛ والبديل الوحيد هو إسقاط العمل أو توثيق التخلي عنه.
5. **صلاحيات التكامل محدودة.** `admin = false`, `maintain = false`؛ لا يمكن تعديل إعدادات المستودع من هنا (ولا حاجة، لأن البند 2 منجز).
6. **لا وصول إلى النسخة المحلية.** المرحلة 4 من التعليمات (حذف الفروع المحلية) لا يمكن تنفيذها من هنا؛ الأوامر جاهزة في §7 للمالك.

## 3. أوامر الجرد المنفذة ونتائجها

```bash
git clone https://github.com/ar-and-you/CostOfStaying.git
git fetch --all --prune
git log -1 --format='%H %ci' origin/main
# → a995151ccc4b45b50ce6897b012c436bbcf7229f 2026-12-04 01:59:21 +0200

git branch -r --merged origin/main | grep -v 'origin/main\|origin/HEAD'
# → 3 فروع: audit-baseline-backup, backup-full-merge-2026-11-30, integration/final-cleanup

git branch -r --no-merged origin/main
# → 37 فرعاً

git tag | wc -l
# → 0
```

لكل فرع حُسبت `git rev-list --count origin/main..<branch>` (commits فريدة) و`<branch>..origin/main` (خلف main)، ثم طابقت رؤوس الفروع مع رؤوس PRs المفتوحة عبر GitHub API.

## 4. جدول التصنيف الكامل (40 فرعاً)

| الفرع | commits فريدة | خلف main | آخر commit | tip | PR | التصنيف |
|---|---:|---:|---|---|---|---|
| `audit-baseline-backup` | 0 | 168 | 2026-11-29 | `0deea09e0a` | — | مدمج في main — مرشح للحذف |
| `audit/phase-0-baseline` | 30 | 168 | 2026-11-30 | `c5fbb1a983` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `audit/phase-0-baseline-v2` | 68 | 158 | 2026-11-30 | `6065c7a975` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `automation/opencode-readonly-review` | 19 | 158 | 2026-12-03 | `84c79754a1` | #29 | غير مدمج + PR مفتوح — لا يُمَس |
| `backup-full-merge-2026-11-30` | 0 | 167 | 2026-11-30 | `e2684b4aa2` | — | مدمج في main — مرشح للحذف |
| `chore/prep-parity-infra` | 3 | 158 | 2026-11-30 | `a4b556a04c` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `ci/enable-stacked-core-checks` | 2 | 158 | 2026-12-01 | `2af98d5aaa` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `core/match-scope-isolation` | 1 | 128 | 2026-12-01 | `0c75fc6bbf` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `dependabot/nuget/Microsoft.NET.Test.Sdk-18.12.0` | 3 | 2 | 2026-12-03 | `c7022200a4` | #39 | غير مدمج + PR مفتوح — لا يُمَس |
| `dependabot/nuget/NUnit-5.0.0` | 1 | 4 | 2026-12-03 | `280ecf0b3f` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `docs/adr-intake-2026-12-03` | 14 | 2 | 2026-12-03 | `ecad2fe8f2` | #47 | غير مدمج + PR مفتوح — لا يُمَس |
| `docs/current-execution-plan-2026-12-03` | 2 | 2 | 2026-12-03 | `e5b48cc197` | #48 | غير مدمج + PR مفتوح — لا يُمَس |
| `docs/execution-plan-2026-12-04` | 10 | 0 | 2026-12-04 | `91de28e279` | #51 | غير مدمج + PR مفتوح — لا يُمَس |
| `docs/fix-net8-to-net10` | 8 | 158 | 2026-11-30 | `0a82fb644d` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `docs/forum-research-reference-2026-12-04` | 3 | 0 | 2026-12-04 | `c3c34d8aad` | #58 | غير مدمج + PR مفتوح — لا يُمَس |
| `docs/host-runtime-boundary` | 4 | 158 | 2026-12-01 | `7e87daeee9` | #27 | غير مدمج + PR مفتوح — لا يُمَس |
| `docs/proposed-playtest-scenarios-2026-12-04` | 1 | 0 | 2026-12-04 | `e981fccf2c` | #53 | غير مدمج + PR مفتوح — لا يُمَس |
| `docs/reconcile-d7-index-status` | 2 | 158 | 2026-12-01 | `68874c6dca` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `docs/status-and-evidence-state-vocabulary` | 4 | 2 | 2026-12-04 | `7359b35247` | #59 | غير مدمج + PR مفتوح — لا يُمَس |
| `feat/python-csharp-parity-gate` | 31 | 158 | 2026-11-30 | `cde0dd8e5f` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `feat/simulator-sweep-final` | 4 | 0 | 2026-12-04 | `ad1b991ad9` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `feat/simulator-sweep-statistics` | 28 | 0 | 2026-12-04 | `39bfec23f9` | #52 | غير مدمج + PR مفتوح — لا يُمَس |
| `feature/server-runtime-mailbox` | 40 | 158 | 2026-12-02 | `e066970953` | #28 | غير مدمج + PR مفتوح — لا يُمَس |
| `fix/corecomposition-match-scope-isolation` | 52 | 158 | 2026-11-30 | `7806065535` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `fix/domain-bounded-transfer-idempotency` | 6 | 2 | 2026-12-03 | `9fc4717bb4` | #45 | غير مدمج + PR مفتوح — لا يُمَس |
| `fix/domain-deterministic-debuff-ids` | 2 | 2 | 2026-12-03 | `f7f1667f5b` | #43 | غير مدمج + PR مفتوح — لا يُمَس |
| `fix/domain-event-accurate-long-ticks` | 9 | 2 | 2026-12-03 | `42324d457a` | #44 | غير مدمج + PR مفتوح — لا يُمَس |
| `fix/domain-monotonic-clock-cursor-and-bounded-catchup` | 7 | 2 | 2026-12-04 | `4296103c00` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `governance/task-branch-policy` | 38 | 158 | 2026-11-30 | `83c64dba38` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `integration/domain-deterministic-collapse-ids` | 2 | 2 | 2026-12-04 | `d46199a872` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `integration/domain-deterministic-ids-event-accurate-tick` | 5 | 2 | 2026-12-04 | `b11e06aa9b` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `integration/domain-deterministic-ticks-transfer` | 3 | 0 | 2026-12-04 | `5440087027` | #57 | غير مدمج + PR مفتوح — لا يُمَس |
| `integration/domain-tick-cursor-current-main` | 4 | 0 | 2026-12-04 | `b9c433aa11` | #56 | غير مدمج + PR مفتوح — لا يُمَس |
| `integration/final-cleanup` | 0 | 75 | 2026-12-01 | `bb738eadd8` | — | مدمج في main — مرشح للحذف |
| `prep/playtest-determinism-preflight` | 2 | 158 | 2026-11-30 | `742de0b86b` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `prototype/vertical-slice-logic` | 41 | 4 | 2026-12-03 | `37fd0b80c6` | #35 | غير مدمج + PR مفتوح — لا يُمَس |
| `research/multiplayer-architecture-benchmark` | 6 | 158 | 2026-12-01 | `7103b86fdc` | #26 | غير مدمج + PR مفتوح — لا يُمَس |
| `security-quality-hardening` | 14 | 158 | 2026-12-01 | `c1bfd84a5d` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `security/core-trust-boundaries-phase0` | 131 | 198 | 2026-11-28 | `2740259b1a` | — | غير مدمج بلا PR — ينتظر قرار المالك |
| `security/history-scan-validation` | 1 | 139 | 2026-12-01 | `be43396316` | — | غير مدمج بلا PR — ينتظر قرار المالك |

## 5. قائمة الحذف المطلوب موافقتها (3 فروع فقط)

كل الفروع الثلاثة بها **صفر commits فريدة**: كل محتواها موجود في `main`. لذلك حذفها لا يفقد أي تاريخ، وأي واحد منها يمكن استرجاعه حرفياً بالأمر الموضح.

| الفرع | tip SHA | آخر commit | ملاحظة |
|---|---|---|---|
| `audit-baseline-backup` | `0deea09e0a0dabe6fd70cdd6189a6d1140978042` | 2026-11-29 | اسمه صريح كنسخة احتياطية |
| `backup-full-merge-2026-11-30` | `e2684b4aa2f9f831b5040e6f8e2bfdcf06f1ca53` | 2026-11-30 | ناتج دمج كامل — يشبه سجل دمج |
| `integration/final-cleanup` | `bb738eadd8b11c592951edbe55190802cbb87c63` | 2026-12-01 | فرع تنظيف |

أمر الاسترجاع لأي فرع:

```bash
git push origin <tip-SHA>:refs/heads/<branch-name>
```

**تحفظ:** `AGENTS.md` §9 يمنع "حذف أو استبدال تاريخ أو ملفات مرجعية أو سجلات دمج دون قرار موثق"، وهذه الفروع الثلاثة أسماؤها نسخ احتياطي/دمج. لذلك **لم يُحذف أي منها في هذا التقرير**، وتنتظر موافقة المالك الصريحة على القائمة أعلاه.

## 6. ما لا يمكن حذفه، ولماذا

1. **الفروع الـ18 ذات PRs مفتوحة** (#26، #27، #28، #29، #35، #39، #43، #44، #45، #47، #48، #51، #52، #53، #56، #57، #58، #59): حذف الفرع يُغلق الـPR ويفقد مراجعته. ممنوع قطعاً.
2. **الفروع الـ19 بلا PR لكن بـ commits فريدة:**
   - أقدمها 2026-11-28، والمستودع أُنشئ 2026-11-19 — أي أن **لا فرع بلغ 30 يوماً**، فقاعدة "أرشفة ثم حذف" غير قابلة للتطبيق بعد.
   - بعضها يحمل عملاً كبيراً غير موجود في `main`: `security/core-trust-boundaries-phase0` (131)، `fix/corecomposition-match-scope-isolation` (52)، `prototype` يحتاج PR، `governance/task-branch-policy` (38)، `audit/phase-0-baseline-v2` (68).
   - بعضها يبدو **مستبدلاً** بعمل أحدث لكن ذلك يحتاج تأكيداً من المالك لا استنتاجاً من الوكيل: `feat/simulator-sweep-final` مقابل #52، و`fix/domain-monotonic-clock-cursor-and-bounded-catchup` مقابل #56، و`integration/domain-deterministic-collapse-ids` و`integration/domain-deterministic-ids-event-accurate-tick` مقابل #56/#57.
3. **لا يوجد أي tag** في المستودع، لذا لا توجد أرشيفات جاهزة لأي عمل متروك.

## 7. أوامر المرحلة 4 (محلياً — ينفذها المالك)

لا وصول للوكيل إلى النسخة المحلية، لذا هذه الأوامر لم تُنفَّذ:

```bash
# 1) حذف المراجع البعيدة الميتة محلياً بعد الحذف البعيد
git fetch --prune

# 2) عرض الفروع المحلية المدمجة (مراجعة القائمة قبل التنفيذ)
git branch --merged main | grep -vE '^\*|main|develop'

# 3) حذفها
git branch --merged main | grep -vE '^\*|main|develop' | xargs -r git branch -d

# 4) تحقق نهائي
git branch -a
```

## 8. الحالة مقابل Definition of Done

| البند | الحالة |
|---|---|
| `git branch -r` يُظهر فقط `origin/main` | ❌ لم يتحقق — يحتاج حذف 37 فرعاً غير مدمج، وهو غير آمن |
| `git branch` يُظهر فقط `main` | ⏸️ محلي — يحتاج تنفيذ المالك (§7) |
| "Automatically delete head branches" مفعّل | ✅ **محقق مسبقاً** (`delete_branch_on_merge = true`) |
| `.github/workflows/branch-cleanup.yml` موجود ومُختبر | ⛔ لم يُضف عن قصد — مكرر ويكسر workflow hygiene tests (§2.3) |
| `BRANCH_CLEANUP_REPORT.md` مكتوب | ⏸️ لا ينطبق — لم يُحذف أي فرع بعد. يُكتب بعد موافقة المالك وتنفيذ الحذف |
| العمل غير المدمج موثق في issue/ADR/tag | ⏸️ لم يُنفذ — يحتاج قرار المالك لكل فرع من الـ19 |

## 9. حدود التحقق

- هذا التقرير **لقطة بتاريخ 2026-12-04** على `main@a995151`. أي push جديد يغيّر الأرقام.
- لم يُنفّذ أي حذف، ولا دمج، ولا أرشفة، ولا تعديل على إعدادات المستودع.
- لم تُشغَّل اختبارات .NET أو Python: التغيير وثائقي محض، ولم يُلمس أي كود.
- `bash tools/docs_audit.sh` يفحص `docs/` فقط؛ هذا الملف في الجذر فلا يؤثر على فهرس الوثائق. `SHA256SUMS.txt` مُشار إليه من `MANIFEST.json` فقط ويغطي 11 ملفاً محدداً، وإضافة ملف جديد في الجذر لا تُبطله.
- لم يُتحقق من حالة PRs المغلقة لكل فرع بلا PR مفتوح؛ التصنيف يعتمد على "لا يوجد PR مفتوح"، وهو ما يكفي لمنع الحذف الخاطئ.
