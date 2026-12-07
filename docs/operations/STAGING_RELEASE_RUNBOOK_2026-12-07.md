# دليل Staging وRelease — بوابات مقترحة (2026-12-07)

**الحالة:** PROPOSED؛ لا توجد بيئة staging أو جاهزية إطلاق مثبتة في هذه الوثيقة.

## شروط البدء

- إكمال Domain-owning Host وMailbox integration مع اختبارات ownership/single-writer.
- وجود transport/authentication adapter فعلي وقرارات D5/D6 المعتمدة.
- سياسة lifecycle/reconnect/retirement وresource limits مع اختبارات الفشل.
- observability آمنة مرتبطة بـcommit SHA، دون secrets أو raw session tokens أو PII.
- backup/restore/recovery runbook مجرب على بيانات اختبار اصطناعية.
- بناء Unity/Android فعلي على Editor/SDK versions مثبتة.
- إغلاق بوابات الخصوصية D7/D8 قبل أي playtest بشري.

## بوابات Go/No-Go

1. كل CI المطلوب ناجح على SHA واحد محدد؛ لا تُنقل نتائج SHA سابق.
2. جميع unit/integration tests ناجحة؛ وتُراجع نتائج fault injection.
3. benchmark end-to-end يعرض p50/p95/max وmemory/CPU/reconnect/loss مع إعدادات قابلة للتكرار.
4. فحص الأمن وسلسلة التوريد مكتمل مع فرز التنبيهات، وليس مجرد نجاح workflow.
5. artifacts تحمل SHA-256 وcommit provenance وتُحتفظ وفق سياسة معتمدة.
6. تحقق build على المنصة المستهدفة واختبارات تشغيل فعلية.
7. human playtest فقط بعد D8؛ نتائج المحاكاة لا تعوضه.

## الإيقاف والاستعادة

لا تعتمد `MultiMatchRuntimeManager.DisposeAsync` أو أي runtime غير مدمج كآلية إغلاق فعلية. يجب اختبار drain للـmailbox، تحرير leases، إغلاق النقل، استعادة الحالة، وسلوك الفشل قبل اعتماد runbook إنتاجي.

**لا يجيز هذا الدليل نشر إصدار أو تشغيل خدمة عامة.**
