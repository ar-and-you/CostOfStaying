# ADR-111 — تجريد Credential Provider لطبقة المصادقة في Host

> تنبيه حوكمي: أرقام ADR المشار إليها في نسخ سابقة هي مواد أرشيفية ما لم توجد في `docs/adr/` بحالة مقبولة على `main`.

**الحالة:** PROPOSED | **التاريخ:** 2026-12-16 | **المالك:** مالك المشروع (جهة الاعتماد) | **النطاق:** واجهة تجريد للمصادقة في `Host` — تصميم فقط، لا كود قبل الاعتماد

## السياق والمشكلة

[ADR-101](ADR-101_DOMAIN_CORE_BOUNDARY.md) (القرار 2، فقرة Host) ينص صراحة: «المصادقة الفعلية تحتاج Credential Provider لم يُختر بعد». الفحص الحي يؤكد الفجوة:

- سلسلة الثقة `ConnectionId → SessionId → ActorId → PlayerId` مفروضة تقنياً ومكتملة (`ConnectionSessionRegistry.cs`، `MatchCommandAuthorizationService.cs:101–110`، `IdentityMappingRegistry.cs`، `TrustedMatchRuntime.cs:215`)، لكنها تثبت **الهوية التقنية فقط** — لا توجد نقطة تحقق من اعتماد (credential) حقيقي: أي طرف يستطيع فتح connection وطلب session اليوم.
- لا يوجد أي تجريد للمصادقة في `src/CostOfStaying.Host/` (ملفان فقط: `TrustedMatchRuntime.cs`، `IdentityMappingRegistry.cs`).

الخطر: الفجوة موثقة ومقصودة كمرحلة، لكن غياب **نقطة الدمج** (seam) يجعل إضافة مصادقة لاحقاً تعديلاً بنيوياً على مسار التنفيذ بدل تركيب مكوّن.

المرجع الحاكم للتقييم عند اختيار provider: [OWASP ASVS v4.0.3 — الفصل 5 V2 (Authentication) وV3 (Session Management)](https://owasp.org/www-project-application-security-verification-standard/) كقائمة تحقق لمتطلبات التحقق من الهوية وإدارة الجلسات؛ ومبدأ الخادم الموثوق (authoritative server) المطبق أصلاً في المستودع: العميل لا يُصدَّق أبداً، وكل أمر يُعاد التحقق منه من حالة `Domain.Match` داخل مسار Host.

## القرار (PROPOSED — بانتظار موافقة المالك قبل أي كود)

1. **تعريف واجهة تجريد فقط في `Host`** (ليس في `Core` — ADR-101 يمنع معرفة Core بالمصادقة/I/O): `ICredentialVerifier` بواجهة تقبل معطيات الاعتماد المعماة وتعيد نتيجة قرار (`ActorId`/هوية + نطاق) — بلا أي تنفيذ حقيقي.
2. **Default آمن رفض-افتراضي**: تركيب `TrustedMatchRuntime`/مسار ingress يتطلب provider صريحاً؛ التنفيذ الافتراضي الوحيد المرفق `DenyAllCredentialVerifier` الذي يرفض كل تحقق — أي لا يتغير أي سلوك تشغيلي، وتصبح نقطة الدمج إلزامية بدل ضمنية.
3. **اختيار provider الحقيقي (JWT/OAuth/App-based) قرار لاحق منفصل** يُسجل في ADR مستقل مع تقييم وفق ASVS V2/V3.
4. **لا أسرار ولا مواد اعتماد تعبر إلى `Core` أو `Domain` إطلاقاً** — تبقى في Host/النقل.

## البدائل المدروسة

| البديل | المزايا | المخاطر/العيوب | سبب القبول/الرفض |
|---|---|---|---|
| واجهة + deny-by-default في Host (مقترح) | seam إلزامي؛ سلوك متغير = صفر؛ جاهزية لاختيار provider | واجهة جديدة تحتاج مراجعة توقيعات | مرشح للقبول |
| تنفيذ provider حقيقي الآن | يغلق SEC-7.1 نهائياً | اختيار تقنية قبل متطلبات الهوية = قرار مبكر يخالف روح ADR-101 | مرفوض حالياً |
| إبقاء الوضع (لا seam) | صفر كود | أي مصادقة لاحقة = تعديل بنيوي على مسار التنفيذ | بديل الوقوف الافتراضي |

## التبعات

- إيجابية: نقطة دمج مصادقة إلزامية وموثقة؛ سلوك تشغيلي لا يتغير؛ جاهزية ASVS.
- سلبية: واجهة عامة جديدة في Host تحتاج صيانة.
- أمن/خصوصية: تحسين بنيوي؛ **صفر** تعامل مع أسرار في التنفيذ المقترح.
- صيانة/ترخيص/تشغيل: لا تبعيات جديدة.

## التنفيذ والتحقق (بعد الاعتماد فقط)

- الملفات المتوقعة: واجهة + `DenyAllCredentialVerifier` في `src/CostOfStaying.Host/`، تركيب في `TrustedMatchRuntime`، اختبارات وحدة تثبت الرفض الافتراضي وعدم تغيّر مسار العضوية القائم.
- التحقق: `dotnet build`/`dotnet test` كاملة؛ اختبارات `Server.Runtime` و`Host` خضراء؛ صفر تغيير في سلوك الـ parity.

## الترحيل والتراجع

PR واحد؛ التراجع = إزالة الواجهة والتركيب الافتراضي (لا حالة ولا بيانات).

## المراجع

- [ADR-101 — حد Domain/Core (القرار 2: Host)](ADR-101_DOMAIN_CORE_BOUNDARY.md)
- [OWASP ASVS v4.0.3 — V2 Authentication, V3 Session Management](https://owasp.org/www-project-application-security-verification-standard/)
- فجوة SEC-7.1 الموثقة في تقارير الفحص؛ مسار الهوية المفروض (`ConnectionId → SessionId → ActorId → PlayerId`).

## المصادر المراجعة (بحث ويب — 2026-12-16)

- OWASP ASVS v4.0.3 — V2 Authentication (المصدر الرسمي على GitHub): <https://github.com/OWASP/ASVS/blob/v4.0.3/4.0/en/0x11-V2-Authentication.md> — يؤكد أن V2 (Authentication) وV3 (Session Management) وV4 (Access Control) مبنيون كـ subset متوافق من ضوابط **NIST 800-63b**؛ أي أن اختيار provider الحقيقي لاحقاً يجب أن يحدد المستوى المستهدف (ASVS Level 1–3 + Authentication Assurance Level AAL وفق NIST 800-63b) قبل المقارنة بين الخيارات (JWT/OAuth/App token).
- ASVS 4.0.3 (PDF الرسمي): <https://raw.githubusercontent.com/OWASP/ASVS/v4.0.3/4.0/OWASP%20Application%20Security%20Verification%20Standard%204.0.3-en.pdf> — اختيار المستوى قرار مالك (حسب حساسية التطبيق ومتطلباته التنظيمية)، لا قراراً هندسياً افتراضياً؛ يدعم فصل هذا السجل (seam فقط) عن قرار provider والمستوى (ADR لاحق).

**أثر المراجعة على هذا القرار المقترح:** لا تغيير في التوصية (seam + deny-by-default)؛ أُضيف شرط صريح لمسار ما بعد الاعتماد: مسودة provider الحقيقية يجب أن تنص على ASVS Level وAAL المستهدفين وفق NIST 800-63b قبل تقييم البدائل التقنية.

- المرجع التخصصي لنموذج الخادم الموثوق (authoritative server): Gabriel Gambetta, "Client-Server Game Architecture": <https://www.gabrielgambetta.com/client-server-game-architecture.html> و Glenn Fiedler, "Networked Physics": <https://gafferongames.com/post/networked_physics_2004/> — المبدأ الحاكم: الخادم هو المُقرِّر الوحيد لحالة اللعب، وكل ادعاء عميل يُعاد التحقق منه. التصميم الحالي في المستودع يطبّق هذا أصلاً (كل أمر يُتحقق من `Domain.Match` داخل مسار `TrustedMatchRuntime`)؛ واجهة الاعتماد المقترحة هنا تغلق الحلقة الأخيرة: إثبات **من** يخاطب الخادم قبل السماح له بالمساهمة في الحالة. وتجدر الإشارة إلى أن server-authority يمنع غش "الكذب على الخادم" لكنه لا يمنع غش المدخلات (aimbots) — لذلك يجتمع هنا مع ASVS V2/V3: إثبات هوية الجلسة (هذا السجل) منفصل عن تحقق صلاحية الفعل (المطبق في Domain).
