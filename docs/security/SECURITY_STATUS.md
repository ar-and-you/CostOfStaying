# حالة الأمان — لقطة تاريخية مؤرخة

> لقطة توثيقية وليست تقريراً حياً مستمراً. لا تُحوّل الحالة التاريخية أو تعذر القراءة إلى استنتاج بأن المستودع خالٍ من التنبيهات.
> مرجع اللقطة: `e7e5b5e54f46490c44aaf30888280d55239bb670` — التاريخ: 2026-11-28.

## الحالة المسجلة

| الفحص | الحالة المسجلة | نوع الدليل | التاريخ | التفسير |
|---|---|---|---|---|
| Code Scanning / CodeQL alerts | UNKNOWN | تعذرت قراءة قائمة التنبيهات عبر التكامل | 2026-11-27 | نجاح تحليل CodeQL لا يثبت أن قائمة التنبيهات فارغة. |
| Secret Scanning alerts | UNKNOWN | تعذرت قراءة قائمة التنبيهات | 2026-11-27 | لا يُستنتج خلوّها. |
| Dependabot alerts | UNKNOWN | تعذرت قراءة قائمة التنبيهات | 2026-11-27 | لا يُستنتج خلوّها. |
| Dependabot security updates | Disabled (آخر قراءة موثقة) | لقطة إعدادات تاريخية | 2026-11-24 | ليست تأكيداً للحالة الحالية. |
| Secret scanning / Push protection | Active (آخر قراءة موثقة) | لقطة إعدادات تاريخية | 2026-11-24 | ليست تأكيداً للحالة الحالية. |
| حماية فرع main | `protected=false` في استجابة branch API | قراءة API مباشرة لفرع main | 2026-11-28 | هذه إشارة الفرع التي أعادها endpoint؛ لم تُثبت هذه القراءة حالة كل rulesets أو سياسات المؤسسة. |
| فحص تاريخ Git بحثاً عن أسرار | NOT RUN | لم يُنفّذ | 2026-11-27 | محاولة المرحلة 76 تعذرت بسبب فشل DNS عند الوصول إلى `github.com`. |
| Gitleaks في Workflows المتتبعة | غير موجود في الملفات الثلاثة المفحوصة (baseline) | فحص ملفات `.github/workflows/` | 2026-11-28 | baseline لا يشمل فرع حزمة الأمان والجودة الجاري مراجعتها؛ يضيف ذلك الفرع workflow مستقلاً، ولا يصبح فعالاً على main قبل الدمج. |\n| Gitleaks / actionlint / zizmor | مضافة في فرع PR المقترح، غير نافذة على main بعد | ملفات workflow في فرع `security-quality-hardening` | 2026-12-01 | لم تُشغّل CI بعد؛ لا يُسجل نجاح scan أو lint قبل run فعلي. |

## تحديث لاحق — 2026-12-01 (فرع PR #15، وليس main)

- رفض GitHub تحديثاً مباشراً إلى `main` وأفاد بأن الفرع محمي ويتطلب 3/3 required status checks. تعذر قراءة تفاصيل القاعدة وأسماء الفحوص بسبب 403؛ لا تُخمنها.
- أضيف في فرع PR #15 Gitleaks Action v3.0.0 لفحص نطاق PR/push ومهمة CLI منفصلة لـGitleaks v8.30.1 لمسح التاريخ الكامل بعد الدمج، إضافة إلى actionlint 1.7.12 وzizmor 1.33.1 وRuff 0.17.6. لا تصبح هذه الإضافات نافذة على `main` قبل الدمج.
- نجحت فحوص Domain/Python وCore وDocs وGitleaks PR scan وactionlint وzizmor وRuff على PR #15 SHA `80f858db781f016c064a858608438712ceb54174`. مهمة full-history كانت skipped على pull_request عمداً؛ فحص push منفصل `46625311967` مسح 713 commits (~5.24 MB) دون اكتشافات، ويلزم تكراره على main بعد الدمج.
- نجحت فحوص Core/Domain/Python/Docs/Gitleaks PR/actionlint/zizmor وCodacy على PR #16 SHA `115408b916b9b22eff862def19fb2958c49c9fef`؛ يشمل هذا الرأس ربط SessionRegistry بـMatchId ومنع إعادة استخدامها عبر compositions. F-004 verified على فرع PR هذا فقط؛ لا يُنسب إلى main قبل الدمج.
- بقيت قوائم Dependabot وCode Scanning alerts غير مقروءة، وحالة Dependabot security updates آخر ما وثق عنها أنها معطلة في 2026-11-24. لم تُغيّر إعدادات GitHub في هذه الدفعة.

## قيود التفسير

- `UNKNOWN` لا تعني صفراً من التنبيهات.
- نجاح Workflow أو تحليل CodeQL لا يعادل قراءة قائمة التنبيهات.
- `protected=false` هي قيمة استجابة branch endpoint بتاريخ اللقطة، ولا تعني أن كل إعدادات rulesets أو الحماية على مستوى المؤسسة قد فُحصت.
- لا توصف الإعدادات المؤرخة في 2026-11-24 بأنها حالية دون قراءة جديدة.
- نجح أول تشغيل تاريخي كامل على فرع تحقق؛ يلزم تكراره على main بعد الدمج. راجع [خطة فحص تاريخ Git](GIT_HISTORY_SCAN_PLAN.md).

## تحديث نطاق العزل — PR #16

أضاف PR #16 ربط `ISessionRegistry.MatchId` بـCoreComposition، ورفض استخدام SessionRegistry من composition آخر في مصانع connection/admission/authorization/cleanup. هذا تعديل مصدر واختبارات على فرع PR فقط؛ لا يثبت نجاحه حتى تكتمل فحوص الرأس الجديد.

## شروط تحديث هذه اللقطة

أي تحديث لاحق يجب أن يسجل تاريخ القراءة، وSHA المرجعي، ومصدر API أو Workflow، ونتيجة القراءة. إذا تعذر الوصول، تبقى الحالة `UNKNOWN` مع سبب التعذر.
