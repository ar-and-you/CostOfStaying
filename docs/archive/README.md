# الأرشيف التاريخي — غير نافذ

كل ما يوجد داخل `docs/archive/` مواد حفظ تاريخية من النسخ والأرشيفات وتقارير محلية ومحاكاة آلية وسجلات ADR مرشحة. قد توجد فيها ادعاءات قديمة أو قرارات متعارضة أو روابط نسبية لا تعمل بعد نقلها.

لا تستخدم هذه المواد كسياسة حالية أو دليلاً على حالة `main`. عند الرغبة في إحياء اقتراح، أعد مراجعته مع الشفرة الحالية وسجل ADR/Policy جديداً بموافقة المالك.

## سجلات المصدر

### تقارير الجذر التاريخية — نُقلت 2026-12-10 (تفريج §7.9)

نُقلت من جذر المستودع بموجب [وثيقة النقل](../operations/ROOT_REPORTS_ARCHIVE_MOVE_2026-12-10.md) وتصريفات §7.9 في FILE_LEVEL_RECONCILIATION_PROGRESS_2026-11-26:

- [ACCESS_RETRY_RESULT.md](ACCESS_RETRY_RESULT.md) — سجل رفض كتابة قديم 403 (KEEP_HISTORY).
- [APPLY_AND_VERIFY.md](APPLY_AND_VERIFY.md) — سجل تطبيق وتحقق حزمة نوفمبر 2026 (KEEP_HISTORY).
- [APPLY_NOTES_AR.md](APPLY_NOTES_AR.md) — ملاحظات تحديث أمني 2026-11-22 (ARCHIVE_CANDIDATE).
- [AUDIT_REPORT_2026-11-21.md](AUDIT_REPORT_2026-11-21.md) — تدقيق خط الأساس (KEEP_EVIDENCE).
- [PHASE_SUMMARY_AR.md](PHASE_SUMMARY_AR.md) — ملخص تسليم تاريخي (KEEP_HISTORY).
- [RESEARCH_IMPLEMENTATION_PLAN_AR.md](RESEARCH_IMPLEMENTATION_PLAN_AR.md) — خطة بحث تاريخية (KEEP_HISTORY).
- [BRANCH_AUDIT.md](BRANCH_AUDIT.md) — جرد الفروع التاريخي (KEEP_HISTORY).
- [BRANCH_CLEANUP_REPORT.md](BRANCH_CLEANUP_REPORT.md) — تقرير تنظيف الفروع (KEEP_HISTORY).
- [UPLOAD_PACKAGE_NOTES.md](UPLOAD_PACKAGE_NOTES.md) — أسبقية main وحدود استيراد الحزمة (KEEP_PROVENANCE).
- [MANIFEST.json](MANIFEST.json) — بيانات حزمة سابقة (KEEP_MANIFEST).
- [SHA256SUMS.txt](SHA256SUMS.txt) — بصمات نطاق إصلاح توثيقي محدد (KEEP_CHECKSUM_EVIDENCE).
- [SHA256SUMS_ORIGINAL_PACKAGE.txt](SHA256SUMS_ORIGINAL_PACKAGE.txt) — بصمات الحزمة الأصلية (KEEP_HISTORICAL_CHECKSUMS).

### لقطات الجرد والمصادر السابقة


- [جرد مصادر ZIP وبصماتها — 2026-11-26](SOURCE_ARCHIVE_INVENTORY.md).
- [جرد ملفات main الحية — لقطة 2026-11-26](LIVE_MAIN_FILE_INVENTORY_2026-11-26.tsv). هذا الجرد يثبت المسارات وGit blob SHA والأحجام عند الالتزام المرجعي المذكور داخله؛ ولا يمثل مصالحة محتوى مع الأرشيفات.
- [تقرير مصالحة الأرشيفات وخطة التحقيق والتنفيذ — 2026-11-26](../operations/ARCHIVE_RECONCILIATION_2026-11-26.md).

ملفات ZIP الأصلية وGit Bundles ليست ملفات تشغيلية للمستودع، ولا تُضمّن في `main`. لا تستبدل ملفات `.git` أو تاريخ `main` بأرشيف. تُحفظ الأرشيفات الأصلية لدى المالك ولا تُحذف قبل اكتمال المصالحة.
