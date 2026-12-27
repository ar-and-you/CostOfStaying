# دليل التنفيذ والتشغيل المرحلي — 2026-12-22

**الحالة:** خطة تنفيذ تشغيلية مقترحة مبنية على خط الأساس الحي؛ لا تتجاوز ADRs أو قرارات المالك.
**الفرع الدائم:** `main` فقط.
**فروع العمل:** قصيرة العمر، فرع لكل PR، ثم حذف تلقائي بعد الدمج وفق سياسة المستودع.
**الهدف:** بناء لعبة 3D جماعية على Android أولاً، مع الحفاظ على سلطة Domain، والاستفادة من GitHub المجاني، وعدم افتراض وجود حاسوب محلي.

## 1. نموذج التشغيل

### مصادر الحقيقة وترتيبها
1. كود `main` ونتائج CI المرتبطة بالـSHA.
2. ADRs المقبولة ومواصفات Domain/Core وHost.
3. سجلات القرارات المفتوحة والسياسات النافذة.
4. وثائق التنفيذ والخطط المقترحة.
5. نتائج البحث الخارجي، ثم آراء المجتمع باعتبارها إشارات لا أحكاماً.

إذا تعارضت وثيقة مع كود أحدث أو ADR مقبول، يُفتح عمل مصالحة منفصل ولا يُخفى التعارض.

### قاعدة الفرع الواحد
- `main` هو الفرع الدائم الوحيد؛ لا نحتفظ بـdevelop/release/staging طويل العمر.
- كل تغيير يمر بفرع مؤقت وPR إلى main؛ هذا ليس خرقاً لقاعدة الفرع الواحد.
- لا direct push إلى main، لا force push، ولا إعادة كتابة للتاريخ.
- لا يُحذف أي فرع قبل إثبات أنه غير مرتبط بـPR مفتوح، وغير متقدم على main، ولا يحتوي commits غير مدمجة.
- PR #191 و#192 مفتوحان في لقطة 2026-12-22؛ لا تدمج أو تغلق أي منهما لمجرد تقليل العدد.
- الفروع القديمة تُراجع بقاعدة: merged/ancestor → قابل للحذف بعد توثيق؛ unique commits → salvage PR أو أرشفة SHA؛ unclear → لا حذف.

## 1.1 تدقيق الفروع الحي — 2026-12-22

تم فحص جميع الفروع الستة الظاهرة في GitHub ومقارنتها مع `main@724f5820e0a155d1b05cab5cdbd657ceb975f09c`. حالة الفروع غير `main` غير محمية (protected=false).

| الفرع | HEAD | Ahead / Behind عن main | PR مفتوح | الإجراء |
|---|---|---:|---|---|
| `main` | `724f5820` | المرجع | — | الفرع الدائم؛ حماية الفرع غير مؤكدة في فحص 2026-12-26 |
| `docs/agent-skill-governance-4379c3` | `c26773b2` | 1 / 0 | #191 مفتوح | احتفظ به حتى مراجعة/دمج/إغلاق PR |
| `docs/technology-reuse-register-2026-12-22` | `c22989d6` | 3 / 0 | #192 مفتوح Draft | احتفظ به حتى إكمال CI والمراجعة |
| `docs/refresh-host-boundary-status` | `e89beba3` | 1 / 65 | لا يظهر PR مفتوح | commit وحيد يحدّث لقطة Host قديمة؛ main يحتوي معلومات أحدث عن ملكية Core/Identity. لا تدمج النسخة القديمة. مرشح حذف بعد حفظ SHA وتأكيد عدم وجود PR/مرجع مطلوب |
| `skills/agent-skills-batch-2026-12-19` | `957911c8` | 0 / 74 | لا يظهر PR مفتوح | لا commits فريدة مقارنة بـmain؛ مرشح حذف بعد تأكيد عدم وجود PR أو tag يعتمد عليه |
| `vibe/transport-e2e-27f070` | `3bd85e76` | 0 / 81 | لا يظهر PR مفتوح | لا commits فريدة مقارنة بـmain؛ مرشح حذف بعد تأكيد عدم وجود PR أو tag يعتمد عليه |


> ملاحظة زمنية: جدول الفروع أعلاه لقطة جرد عند 15:48 UTC قبل commits التوثيق اللاحقة في PR #192. رأس PR #192 الحالي يُراجع مباشرةً من GitHub؛ لا تعتبر SHA القديم في الجدول هو الرأس الحالي.

**النتيجة التاريخية للّقطة:** الجدول أعلاه لقطة بتاريخ 2026-12-22 وليس جرداً حياً للفروع الحالية. في تحقق 2026-12-26 بقي `main` عند `724f5820e0a155d1b05cab5cdbd657ceb975f09c`، لكن GitHub API أعاد `protected=false` ولم تُعرض Rulesets على مستوى المستودع. محاولة قراءة Branch Protection أعادت `403 Resource not accessible by integration`؛ لذلك حالة الحماية الفعلية غير محسومة ولا نصف `main` بأنه محمي. لم تُحذف أي فروع في هذه المتابعة.

**المتابعة:** Issue [#193](https://github.com/ar-and-you/CostOfStaying/issues/193) يتتبع المراجعة القانونية للـMIT وFishNet. لا تخلط هذا المسار القانوني مع تنظيف الفروع.

## 2. أدوار التنفيذ والوكلاء

| الدور | مسؤوليات مسموحة | ممنوعات |
|---|---|---|
| Repository Auditor | جرد ملفات/فروع/PR/CI وربط النتائج بـSHA | حذف/تغيير إعدادات الإدارة |
| Architecture Reviewer | مراجعة الحدود والعقود وتقديم ADR proposal | اعتماد قرار المالك |
| Dependency/Supply-chain Reviewer | حزم وتراخيص وlockfiles وSBOM | إضافة حزمة أو تغيير رخصة تلقائياً |
| Gameplay/Domain Engineer | تنفيذ مهام Domain محددة واختبارات | تعديل التوازن أو القواعد غير المعتمدة |
| Host/Networking Engineer | بناء adapter/prototype مع authority gates | قبول client-authoritative state |
| Unity/Android Engineer | مشروع Unity، UI، rendering، Android build | إعلان دعم دون جهاز وبناء فعلي |
| QA/Performance Engineer | اختبارات reproducible وقياسات | تحويل محاكاة إلى evidence بشرية |
| Security/Privacy Reviewer | threat model، secrets، consent، retention | جمع بيانات حقيقية دون الموافقات |
| Documentation Maintainer | تحديث الفهارس والمخططات وسجل الأدلة | إنشاء نسخ مكررة أو status claims غير مثبتة |

**سياسة الوكلاء:** أقل صلاحية لازمة؛ قراءة أولاً؛ الكتابة فقط في branch وPR محدود؛ لا مفاتيح/أسرار؛ لا تواصل خارجي أو شراء أو نشر أو حذف أو تغيير إعدادات خصوصية دون إذن مستقل؛ لا merge تلقائي لمجرد نجاح CI.

## 3. بوابات اعتماد لا تتجاوزها الأتمتة

| المجال | صاحب المراجعة البشرية المطلوبة | ما يجب أن يقدمه الوكيل |
|---|---|---|
| حقوق النشر والترخيص | محامٍ برمجيات/ملكية فكرية | inventory، تواريخ، نصوص الرخص، خريطة مساهمات |
| الشبكة والسلطة | مهندس Multiplayer خبير | prototypes متكافئة، threat model، metrics |
| Android والأداء | مهندس Unity mobile QA | APK/IL2CPP، أجهزة فعلية، profiling |
| الخصوصية والموافقة | مختص خصوصية/قانوني | data map، retention/deletion proof |
| تصميم اللعبة والتوازن | مصمم ألعاب/باحث UX مع جلسات بشرية | فرضيات وأسئلة ونتائج جلسات موثقة |
| الأمن | مراجع أمن تطبيقات/بنية | threat model، test evidence، remediation |

لا توجد في هذه الجلسة جهة خارجية تم التعاقد معها أو تم إرسال ملفات إليها. البحث العام لا يساوي مراجعة مهنية تعاقدية.

## 4. مراحل التنفيذ

### Phase 0 — حماية الملكية وإدارة المستودع (P0)
- [ ] المالك/المسؤول الإداري: تحويل المستودع إلى Private بعد مراجعة MIT history وأثر النسخ السابقة.
- [ ] مراجعة ملف LICENSE بواسطة محامٍ؛ لا نغيره آلياً.
- [ ] فحص branch protection وrequired checks وActions quotas بعد الخصوصية.
- [ ] جرد الفروع الستة وPRs المفتوحة؛ حذف ما ثبت أنه stale فقط.
- [ ] تحديث README ليشرح بوضوح حالة المشروع وقيود التشغيل.

**قبول المرحلة:** قرار قانوني مكتوب، حالة visibility موثقة، لا بيانات اعتماد مكشوفة، main هو الفرع الدائم الوحيد، وكل عمل غير مدمج محفوظ.

### Phase 1 — إغلاق فجوات Host وDomain (P0/P1)
- [ ] متابعة Issue #66 (Host) وIssue #30 (adapter/provider) فقط؛ #33 و#34 أُغلقتا عبر PR #175 و#176. F-001-A محسوم، بينما F-001-B ما زال PENDING_OWNER_APPROVAL وF-001-C محجوب به.
- [ ] الحفاظ على Domain/Core ownership وTrustedMatchRuntime mailbox.
- [ ] إكمال typed gameplay handlers فقط بعد القرار المرتبط بـF-001-B.
- [ ] إكمال session binding/credential verification/disconnect teardown وفق ADR-111.
- [ ] اختبار atomicity وsingle-writer وbounded queue وbackpressure وrecovery.
- [ ] اختبار Domain snapshot invariance عبر transport adapter.
- [ ] لا تخزن tick state أو player snapshots في DB قبل اعتماد data/retention decisions.

**قبول المرحلة:** اختبارات Host/Server.Runtime ناجحة على SHA محدد، لا mutation خارج mailbox، ولا client-supplied authority.

### Phase 2 — قرار الشبكة عبر تجربة عادلة (P1)
- [ ] تثبيت Unity Editor المستهدف أولاً.
- [ ] FishNet Free Core: ملف `LICENSE.md` الحالي Apache-2.0 وفق commit 2026-12-10؛ صحّحنا وصف القيد القديم في تدقيق 2026-12-26. يبقى مرشحاً تقنياً غير معتمد حتى مراجعة إصدار محدد وإشعارات الطرف الثالث وتجربة Android/IL2CPP. لا تخلط `LICENSE.Pro.md` بترخيص النواة المجانية.
- [ ] إنشاء Mirror spike؛ لا يعتمد حتى Android/IL2CPP وdedicated server.
- [ ] إنشاء NGO spike على النسخة المتوافقة مع Editor؛ لا خلط NGO 2.x و3.x.
- [ ] LiteNetLib لا يدخل shortlist إلا إذا أثبت أن transport مخصص أقل كلفة من framework.
- [ ] نفس سيناريو 4 لاعبين، نفس payloads ومعدلات الإرسال، نفس أجهزة/بيئة الشبكة.
- [ ] قياس p50/p95/p99 latency، throughput، CPU، memory، GC، queue depth، reconnect، packet loss/reorder.
- [ ] مراجعة security/authorization وthird-party licenses.
- [ ] تحديث ADR-107 بعد النتائج فقط؛ اعتماد المالك مطلوب.

**قبول المرحلة:** benchmark قابل لإعادة التشغيل + مراجعة خبير + ADR محدث، لا شعبية مكتبة ولا benchmark من منتدى.

### Phase 3 — Unity 3D Vertical Slice (P1)
- [ ] اختيار Unity 6.7 LTS مبدئياً أو 6.3 LTS إذا أثبتت الحزم/الأجهزة سبباً تقنياً.
- [ ] تثبيت ProjectVersion وPackages/manifest بإصدارات محددة.
- [ ] استيراد Domain/Core من دون Unity references داخل هذه المكتبات.
- [ ] اختيار URP وUI stack بعد قياس الأداء.
- [ ] بناء شاشة البداية، lobby shell، match scene، player HUD، settings.
- [ ] اختبار Arabic RTL، تشكيل الحروف، النص المختلط، accessibility.
- [ ] بناء Android IL2CPP وتشغيله على هاتف فعلي.
- [ ] إنشاء Unity Test Framework EditMode/PlayMode.
- [ ] سجل كل package/asset license.

**قبول المرحلة:** مشروع Unity حقيقي، build artifact، device smoke test، screenshots/logs، وSHA مرتبط.

### Phase 4 — Backend/Accounts/Matchmaking (P2)
- [ ] لا backend قبل تحديد requirements.
- [ ] تقييم Nakama لخدمات الهوية والمطابقة/presence فقط.
- [ ] إبقاء Domain authority في .NET Host ما لم يثبت بديل معتمد.
- [ ] تصميم data minimization، retention، deletion، backup، restore.
- [ ] احتساب hosting/traffic/database/backup/monitoring.
- [ ] مراجعة privacy/legal/security قبل أي بيانات بشرية.

**قبول المرحلة:** proof-of-concept + cost sheet + threat model + data lifecycle + ADR.

### Phase 5 — محتوى 3D والصوت والهوية (P2)
- [ ] قائمة احتياجات فنية محددة قبل تنزيل الأصول.
- [ ] تجربة أصول CC0/مرخصة مع سجل source/author/license/hash.
- [ ] توحيد polycount/texture budgets/LODs/material count.
- [ ] مراجعة فنية للإضاءة والأداء على Android.
- [ ] اختبار صوت/ترجمة/RTL؛ لا استخدام أصول مجهولة المصدر.
- [ ] لا تضع أصولاً نهائية قبل اعتماد style guide.

**قبول المرحلة:** asset register كامل، legal review، device performance، وart direction sign-off.

### Phase 6 — QA واللعب البشري (P2/P3)
- [ ] unit/integration/parity/host tests.
- [ ] network impairment/reconnect tests.
- [ ] Android performance matrix للأجهزة منخفضة/متوسطة/عالية.
- [ ] مراجعة consent/privacy/withdrawal/deletion.
- [ ] اختبار فهم القواعد، fairness، session length، quit behavior.
- [ ] فصل نتائج bots عن human playtest.
- [ ] تغيير balance فقط عبر قرار المالك/عملية اعتماد القواعد.

**قبول المرحلة:** تقرير QA، جلسات بشرية بموافقة موثقة، وتحليل دون تغيير تلقائي لقيم اللعب.

### Phase 7 — Release readiness (P3)
- [ ] أمن، خصوصية، تراخيص، store policy، support/incident plan.
- [ ] build reproducible، versioning، changelog، backup/restore.
- [ ] release candidate على Android أولاً.
- [ ] rollout محدود، monitoring، crash/telemetry minimization.
- [ ] iOS/PC بعد استقرار Android وخطة build منفصلة.

## 5. معايير الإنجاز

كل مهمة تُغلق فقط عندما:
1. لديها issue أو task ID واضح.
2. لها acceptance criteria قابلة للاختبار.
3. تغييراتها محدودة في PR واحد.
4. اختبارات مناسبة تمت على commit SHA محدد.
5. docs/index/ADR تم تحديثها إذا تأثرت.
6. الرخص/الأصول/الأمن تمت مراجعتها حسب الحاجة.
7. لا يوجد ادعاء دعم منصة أو اعتماد تقنية دون artifact.
8. المراجعة البشرية تمت إذا كانت بوابة المهمة تتطلب ذلك.

## 6. قواعد الأتمتة الدورية

| تكرار | العمل | الأداة الموجودة/المقترحة | مخرج |
|---|---|---|---|
| أسبوعياً | dependency inventory | `dependency-inventory.yml` | Artifact 30 يوماً |
| لكل PR | build/test/docs/security/workflow policy | GitHub Actions الحالية | status checks على SHA |
| أسبوعياً | مراجعة التنبيهات | Dependabot/CodeQL عند توفر الصلاحية | تقرير triage |
| لكل release candidate | SBOM + license review | dotnet + package manifests + SBOM tool بعد اختيار | SBOM/NOTICE |
| شهرياً | مراجعة stale branches وopen PRs | تقرير read-only أولاً | cleanup proposal |
| لكل قرار تقني | مراجعة المصادر الرسمية والمنتديات | research note | evidence + date + recommendation |
| لكل أصل فني | license/asset register | asset audit | provenance record |

لا تُنشأ automation جديدة إذا كانت وظيفة قائمة تغطيها. لا تشغّل cleanup أو dependency publishing من workflow بصلاحيات غير لازمة.

## 7. المخاطر الحالية ذات الأولوية

| الخطر | الشدة | المعالجة |
|---|---|---|
| MIT license الحالي يناقض هدف الحصرية المطلقة للمحتوى السابق | CRITICAL | مراجعة قانونية قبل أي ادعاء أو تغيير |
| المستودع ما زال Public والاتصال لا يملك admin | HIGH | إجراء إداري من المالك |
| FishNet custom license restriction | HIGH | لا دمج قبل رأي قانوني |
| Unity project غير مكتمل ولا يوجد build device proof | HIGH | بيئة Unity/Android فعلية |
| ADR-107 لم يعتمد provider | HIGH | Mirror/NGO spikes ومراجعة خبير |
| لا يوجد backend/hosting production | MEDIUM | لا deploy قبل cost/privacy/security |
| فروع غير main ما زالت موجودة | MEDIUM | audit before deletion |
| CI usage قد يتغير عند Private | MEDIUM | راجع quotas قبل التحويل |

## 8. مخطط القرار العام

```mermaid
flowchart TD
    A[طلب تغيير أو فجوة] --> B[قراءة main وADR وIssues]
    B --> C{هل يوجد قرار معتمد؟}
    C -- لا --> D[بحث رسمي ومراجعة مختص]
    D --> E[ADR أو قرار مقترح]
    E --> F{هل يحتاج موافقة المالك؟}
    F -- نعم --> G[انتظار الاعتماد]
    F -- لا --> H[تجربة محدودة]
    C -- نعم --> H
    G --> H
    H --> I[اختبارات وقياسات]
    I --> J{كل بوابات القبول ناجحة؟}
    J -- لا --> K[تصحيح أو إيقاف مع تقرير]
    J -- نعم --> L[فرع قصير وPR إلى main]
    L --> M[CI + مراجعة بشرية عند اللزوم]
    M --> N{قبول PR؟}
    N -- لا --> K
    N -- نعم --> O[دمج إلى main وحذف الفرع]
    O --> P[توثيق SHA والأدلة وتحديث Roadmap]
```

## 8.1 بوابة جودة PR #192 — Codacy

**الحالة عند 2026-12-22:** أعاد Codacy تعليقاً آلياً على PR #192 أولاً بـ85 finding، ثم حدّثه على رأس لاحق إلى 88 finding جديدة بدرجة Minor:
- آخر قراءة: 48 ضمن BestPractice.
- آخر قراءة: 40 ضمن CodeStyle.
- القراءة السابقة (85 = 47 + 38) تاريخية ولا تمثل الحالة الحالية.
- الرابط التفصيلي: <https://app.codacy.com/gh/ar-and-you/CostOfStaying/pull-requests/192/issues>
- سجل المتابعة: [Issue #194](https://github.com/ar-and-you/CostOfStaying/issues/194).

ملخص GitHub لا يتضمن annotations الفردية (الملف/السطر/قاعدة الفحص)، لذلك لا يمكن عزو التغير من 85 إلى 88 إلى تعديل محدد. لذلك لا يجوز تخمين القاعدة أو إجراء إصلاحات جماعية غير موجهة. يلزم استخراج القائمة التفصيلية من Codacy، ثم تصنيف كل finding إلى: صحيح وقابل للإصلاح، false positive موثق، أو قاعدة تنسيق تحتاج ضبطاً عاماً مع مراجعة أثرها على بقية المستودع. لا تستخدم suppression لإخفاء المشكلة، ولا تغير محتوى قانوني/تقني صحيح لمجرد إسكات الفحص.

**قرار البوابة:** PR #192 يبقى Draft وغير قابل للدمج حتى:
1. حفظ تصدير findings الـ85 أو سجل كامل قابل لإعادة الفحص.
2. ربط كل finding بالملف والسطر والقاعدة.
3. إصلاح findings الصحيحة دون تغيير المعنى.
4. إعادة تشغيل Codacy على رأس PR الجديد والتحقق من النتيجة.
5. مراجعة مستقلة للتغييرات قبل تحويل PR إلى Ready.

## 9. مراجع حية

- `AGENTS.md`
- `docs/adr/ADR-103_BRANCH_AND_PR_POLICY.md`
- `docs/governance/BRANCH_LIFECYCLE_POLICY.md`
- `docs/governance/AI_AND_AUTOMATION_POLICY.md`
- `docs/governance/OPEN_DECISION_REGISTER.md`
- `docs/architecture/HOST_RUNTIME_BOUNDARY.md`
- `docs/architecture/MATCH_HOST_ENGINEERING_BLUEPRINT.md`
- `docs/adr/ADR-107_UNITY_NETWORKING_AND_BRIDGE.md`
- `docs/operations/REPOSITORY_STATE_2026-12-19.md`
- `docs/research/DEPENDENCY_AND_LICENSE_AUDIT_2026-12-22.md`

## 10. سجل التغييرات

- 2026-12-22: تجميع خارطة التنفيذ وبوابات الخبراء وحدود الوكلاء وخطة الأتمتة؛ لا تغيير لقواعد اللعب أو الاعتماديات.
