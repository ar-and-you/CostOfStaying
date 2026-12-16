# نقل تقارير الجذر التاريخية إلى الأرشيف — 2026-12-10

الحالة: EXECUTED — تنفيذ التفريج المعتمد في §7.9 من [تتبع المصالحة على مستوى الملف 2026-11-26](FILE_LEVEL_RECONCILIATION_PROGRESS_2026-11-26.md) بعد إغلاق مصالحة الأرشيف المرفوع ([UPLOAD_ARCHIVE_RECONCILIATION_2026-12-07](UPLOAD_ARCHIVE_RECONCILIATION_2026-12-07.md)).

## ما نُفّذ

نُقلت 12 ملفاً من جذر المستودع إلى `docs/archive/` بـ`git mv` (تاريخ الملفات محفوظ، محتوى غير معدّل إلا روابط `BRANCH_CLEANUP_REPORT.md` الداخلية):

| الملف | التصريف في §7.9 | السبب |
|---|---|---|
| `ACCESS_RETRY_RESULT.md` | KEEP_HISTORY | سجل رفض كتابة 403 على SHA تاريخي |
| `APPLY_AND_VERIFY.md` | KEEP_HISTORY | سجل تطبيق وتحقق لحزمة نوفمبر 2026 |
| `APPLY_NOTES_AR.md` | ARCHIVE_CANDIDATE | ملاحظات تحديث أمني منتهية الدور |
| `AUDIT_REPORT_2026-11-21.md` | KEEP_EVIDENCE | دليل تدقيق خط الأساس |
| `PHASE_SUMMARY_AR.md` | KEEP_HISTORY | ملخص تسليم تاريخي |
| `RESEARCH_IMPLEMENTATION_PLAN_AR.md` | KEEP_HISTORY | خطة بحث تاريخية |
| `BRANCH_AUDIT.md` | KEEP_HISTORY | جرد الفروع التاريخي |
| `BRANCH_CLEANUP_REPORT.md` | KEEP_HISTORY | تقرير تنظيف الفروع |
| `UPLOAD_PACKAGE_NOTES.md` | KEEP_PROVENANCE | أسبقية main وحدود استيراد الحزمة |
| `MANIFEST.json` | KEEP_MANIFEST | بيانات حزمة سابقة |
| `SHA256SUMS.txt` | KEEP_CHECKSUM_EVIDENCE | بصمات نطاق إصلاح توثيقي محدد |
| `SHA256SUMS_ORIGINAL_PACKAGE.txt` | KEEP_HISTORICAL_CHECKSUMS | بصمات الحزمة الأصلية |

## تعديلات الروابط الوحيدة

في `docs/archive/BRANCH_CLEANUP_REPORT.md`:
- `](docs/governance/GIT_AND_MERGE_POLICY.md)` → `](../../docs/governance/GIT_AND_MERGE_POLICY.md)`
- `](docs/governance/BRANCH_LIFECYCLE_POLICY.md)` → `](../../docs/governance/BRANCH_LIFECYCLE_POLICY.md)`
- رابط `BRANCH_AUDIT.md` بقي صحيحاً (نُقل الملفان معاً).

## التحقق قبل النقل

- لا توجد أي مرجع markdown وارد من `docs/` أو `README.md`/`ROADMAP.md`/`AGENTS.md` إلى هذه الملفات (الإشارات النصية بين backticks تاريخية ولا تُعد روابط).
- لا توجد مرجعيات في `.github/workflows/*.yml` أو `tools/*.sh` لمسارات هذه الملفات.
- `tools/docs_audit.sh` يجتاز بعد النقل: صفر روابط مكسورة وصفر أيتام (الأرشيف خارج فحص الأيتام وفق سياسته).
