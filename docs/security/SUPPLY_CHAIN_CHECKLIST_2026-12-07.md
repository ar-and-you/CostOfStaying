# قائمة تدقيق الأمن وسلسلة التوريد — 2026-12-07

**الحالة:** قائمة تحقق؛ لا تمثل نتيجة تدقيق أو شهادة خلو من الثغرات.

1. **Actions:** تثبيت كل Action خارجي على SHA كامل ومراجعة tag/SHA ومصدره قبل التحديث. دُمج تحديث setup-uv عبر PR #109 وsetup-go عبر PR #112؛ لا تنسب هذه الحالة إلى PR #110 المغلق دون دمج.
2. **Workflow permissions:** أقل صلاحيات ممكنة لكل job؛ لا تمنح `security-events: write` أو `contents: write` على مستوى workflow دون حاجة محددة.
3. **Dependency publisher:** افحص allowlist للمسارات، والتحقق من hash، وNuGet source، وعدم تطبيق patch غير متوقع. PR #100 ما زال يحتاج إعادة تأسيس ومراجعة؛ لا تعتبر الناشر جاهزاً.
4. **Secret scanning:** راجع نتائج الفحص الحي على الرأس المستهدف، وميّز incremental scan عن full-history scan. لا تستنتج خلو التنبيهات من نجاح workflow فقط.
5. **Workflow analyzers:** شغّل actionlint/zizmor على جميع workflows الحالية، وسجّل الإصدارات والنتائج؛ لا تضف أدوات إضافية غير مثبتة أو pip installs غير مقيدة دون مراجعة.
6. **Artifacts:** اربط كل artifact بـcommit SHA ونتائج CI، واحسب SHA-256، وحدد retention؛ لا ترفع APK أو release package قبل نجاح build فعلي على المنصة.
7. **Dependabot:** افصل تحديثات الإصدارات عن security alerts؛ تحقق من PR head والـbase والـCI بعد أي إعادة تأسيس.
8. **Evidence:** سجّل workflow run IDs وcommit SHA وscope؛ لا تنقل نجاح CI من commit إلى آخر.
