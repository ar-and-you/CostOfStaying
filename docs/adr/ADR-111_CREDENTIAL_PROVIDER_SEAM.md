# ADR-111 — تجريد Credential Provider لطبقة المصادقة في Host

> تنبيه حوكمي: أرقام ADR المشار إليها في نسخ سابقة هي مواد أرشيفية ما لم توجد في `docs/adr/` بحالة مقبولة على `main`.

**الحالة:** ACCEPTED (بتفويض المالك، 2026-12-16) | **التاريخ:** 2026-12-16 | **المالك:** مالك المشروع (جهة الاعتماد) | **النطاق:** واجهة تجريد للمصادقة في `Host` — تصميم فقط، لا كود قبل الاعتماد

## السياق والمشكلة

[ADR-101](ADR-101_DOMAIN_CORE_BOUNDARY.md) (القرار 2، فقرة Host) ينص صراحة: «المصادقة الفعلية تحتاج Credential Provider لم يُختر بعد». يصف ذلك متطلباً لمسار ingress مستقبلي، لا دليلاً بذاته على تعرض خدمة إنتاجية حالية؛ المستودع لا يتضمن ناقلاً إنتاجياً أو Credential Provider.

- تربط مكونات Core وHost معرّفات الاتصال والجلسة واللاعب ضمن سياق خادم موثوق، لكنها لا تتحقق من credential لموفر حقيقي. وتوضح عقود `ConnectionSessionRegistry` أن الربط لا يصادق الجلسة بذاته، كما أن `TrustedMatchRuntime` مخصص لعمليات Host موثوقة.
- لا يوجد تجريد أو موفر اعتماد فعلي في `src/CostOfStaying.Host/`. لا يثبت ذلك أن طرفاً غير موثوق يستطيع الوصول إلى خدمة إنتاجية؛ يخص المقترح إضافة حد تحقق عند بناء ingress فعلي لاحقاً.

المشكلة التصميمية المقترحة هي غياب نقطة دمج محددة لموفر اعتماد مستقبلي. لا يعالج هذا السجل حادثة أو تعرضاً قائماً، ولا يغير مسار التشغيل الحالي.

المرجع الحاكم للتقييم عند اختيار provider: [OWASP ASVS v4.0.3 — الفصل 5 V2 (Authentication) وV3 (Session Management)](https://owasp.org/www-project-application-security-verification-standard/) كقائمة تحقق لمتطلبات التحقق من الهوية وإدارة الجلسات؛ ومبدأ الخادم الموثوق (authoritative server) المطبق أصلاً في المستودع: العميل لا يُصدَّق أبداً، وكل أمر يُعاد التحقق منه من حالة `Domain.Match` داخل مسار Host.

## القرار (ACCEPTED)

1. **تعريف واجهة تجريد فقط في `Host`** (ليس في `Core` — ADR-101 يمنع معرفة Core بالمصادقة/I/O): `ICredentialVerifier` بواجهة تقبل معطيات الاعتماد المعماة وتعيد نتيجة قرار (`ActorId`/هوية + نطاق) — بلا أي تنفيذ حقيقي.
2. **رفض افتراضي عند غياب الإعداد**: إذا أُنشئ ingress مستقبلي، يتطلب تشغيل التحقق provider صريحاً، ويكون `DenyAllCredentialVerifier` إعداداً مغلقاً يرفض كل عملية دخول. إن وُصل هذا الإعداد بمسار دخول عامل، فسيرفض جميع عمليات الدخول إلى أن يُضبط موفر حقيقي؛ لذلك لا يكون محايداً تشغيلياً لمسار عملاء قائم. مجرد دمج هذا المقترح لا ينشئ verifier أو يغير التشغيل.
3. **اختيار provider الحقيقي (JWT/OAuth/App-based) قرار لاحق منفصل** يُسجل في ADR مستقل مع تقييم وفق ASVS V2/V3.
4. **لا أسرار ولا مواد اعتماد تعبر إلى `Core` أو `Domain` إطلاقاً** — تبقى في Host/النقل.

## البدائل المدروسة

| البديل | المزايا | المخاطر/العيوب | سبب القبول/الرفض |
|---|---|---|---|
| واجهة + رفض افتراضي في Host (مقترح) | يحدد نقطة دمج وفشلاً مغلقاً إذا لم يُضبط موفر | عند وصله بـ ingress عامل، يرفض كل دخول حتى إعداد موفر فعلي | يبقى مقترحاً؛ يتطلب تحديد سياق ingress وخطة الإعداد |
| تنفيذ provider حقيقي الآن | يغلق SEC-7.1 نهائياً | اختيار تقنية قبل متطلبات الهوية = قرار مبكر يخالف روح ADR-101 | مرفوض حالياً |
| إبقاء الوضع (لا seam) | صفر كود | أي مصادقة لاحقة = تعديل بنيوي على مسار التنفيذ | بديل الوقوف الافتراضي |

## التبعات

- إيجابية: نقطة دمج مصادقة موثقة لمسار ingress مستقبلي، مع فشل مغلق عند غياب الإعداد.
- سلبية: واجهة عامة جديدة في Host تحتاج صيانة.
- تشغيل: مجرد اعتماد ADR لا يغير السلوك. إذا فُرض verifier الرفض الافتراضي على ingress قائم، فستُرفض كل محاولات الدخول حتى تهيئة موفر حقيقي.
- أمن/خصوصية: لا يتعامل هذا المقترح مع أسرار حالياً؛ تفاصيل حماية الاعتمادات تُحدد عند اختيار الموفر.
- صيانة/ترخيص/تشغيل: لا تبعيات جديدة.

## التنفيذ والتحقق (بعد الاعتماد فقط)

- الملفات المتوقعة بعد الاعتماد: واجهة وموفر رفض افتراضي في `src/CostOfStaying.Host/`، ثم تكامل منفصل مع ingress عندما يوجد. يجب أن تختبر الوحدة الرفض عند غياب الإعداد، وأن تختبر تكامل ingress إعداد موفر فعلي قبل السماح بالدخول.
- التحقق: `dotnet build`/`dotnet test` كاملة؛ اختبارات `Server.Runtime` و`Host` خضراء؛ صفر تغيير في سلوك الـ parity.

## الترحيل والتراجع

PR واحد؛ التراجع = إزالة الواجهة والتركيب الافتراضي (لا حالة ولا بيانات).

## المراجع

- [ADR-101 — حد Domain/Core (القرار 2: Host)](ADR-101_DOMAIN_CORE_BOUNDARY.md)
- [OWASP ASVS v4.0.3 — V2 Authentication, V3 Session Management](https://owasp.org/www-project-application-security-verification-standard/)
- متطلب Credential Provider في ADR-101 ومسار الهوية التقنية (`ConnectionId → SessionId → ActorId → PlayerId`)، دون افتراض وجود ingress إنتاجي.

## المصادر المراجعة (بحث ويب — 2026-12-16)

- OWASP ASVS v4.0.3 — V2 Authentication (المصدر الرسمي على GitHub): <https://github.com/OWASP/ASVS/blob/v4.0.3/4.0/en/0x11-V2-Authentication.md> — يؤكد أن V2 (Authentication) وV3 (Session Management) وV4 (Access Control) مبنيون كـ subset متوافق من ضوابط **NIST 800-63b**؛ أي أن اختيار provider الحقيقي لاحقاً يجب أن يحدد المستوى المستهدف (ASVS Level 1–3 + Authentication Assurance Level AAL وفق NIST 800-63b) قبل المقارنة بين الخيارات (JWT/OAuth/App token).
- ASVS 4.0.3 (PDF الرسمي): <https://raw.githubusercontent.com/OWASP/ASVS/v4.0.3/4.0/OWASP%20Application%20Security%20Verification%20Standard%204.0.3-en.pdf> — اختيار المستوى قرار مالك (حسب حساسية التطبيق ومتطلباته التنظيمية)، لا قراراً هندسياً افتراضياً؛ يدعم فصل هذا السجل (seam فقط) عن قرار provider والمستوى (ADR لاحق).

**أثر المراجعة على هذا القرار المقترح:** بقي فصل seam عن اختيار provider، مع توضيح أثر الرفض الافتراضي إذا وُصل بـ ingress عامل. يحدد أي اقتراح لاحق لموفر حقيقي ASVS Level وAAL المستهدفين وفق NIST 800-63b قبل تقييم البدائل التقنية.

- المرجع التخصصي لنموذج الخادم الموثوق (authoritative server): Gabriel Gambetta, "Client-Server Game Architecture": <https://www.gabrielgambetta.com/client-server-game-architecture.html> و Glenn Fiedler, "Networked Physics": <https://gafferongames.com/post/networked_physics_2004/> — في ingress مستقبلي، يتحقق الخادم من الأفعال ولا يثق بمدخلات العميل. يصف هذا المقترح فصل إثبات هوية الجلسة عن تفويض أفعال اللعب؛ لا يثبت وجود ingress إنتاجي حالي ولا يدعي أن هذه الوثيقة تنفذ تحققاً.


## ملحق التكامل Host H2 — 2026-12-27

أضيف على فرع H2 (PR #205 المقترح) حد تطبيق يربط قرار verifier بجلسة Core عبر Host:

- `TrustedMatchRuntime.CreateCredentialAuthenticationService` هو المصنع الوحيد للخدمة. يجب أن يكون `SessionRegistry` وHost membership registry من نسخة `CoreComposition` نفسها (opaque scope token)، ويجب أن يعتمد `ConnectionSessionRegistry` على نسخة `SessionRegistry` عينها. تُربط الخدمة كذلك بـowner token الخاص بـTrustedMatchRuntime المحدد؛ لا تقبلها نسخة Runtime أخرى حتى لو تطابق `MatchId`.
- لا يقبل المسار `SessionId` أو `ActorId` من payload؛ يستخرج Pending session من `TransportConnectionId` الخادمي، ويأخذ ActorId فقط من نتيجة verifier.
- `TrustedMatchRuntime.TryAuthenticateConnection` يمرر العملية إلى mailbox الخاص بالمباراة، بالتسلسل نفسه المستخدم لـTick وبقية عمليات المالك.
- يُنسخ payload المشفر بعد التحقق من سقف bytes المكوّن قبل إدخاله إلى mailbox؛ يمنع ذلك تغيير المصفوفة الأصلية بعد enqueue.
- يعاد التحقق من binding والجلسة نفسها بعد عودة verifier؛ أخطاء verifier تفشل مغلقاً بـ`Unavailable` دون كشف نص الاستثناء أو faulting للمباراة.

**الحدود:** لا يوجد provider حقيقي أو transport ingress أو session persistence أو سياسة reconnect أو سياسة multi-session أو ربط Session→Domain Player أو gameplay authorization. هذه الشريحة لا تختار JWT/OAuth ولا تحدد ASVS/AAL أو قيماً تشغيلية غير معتمدة.
