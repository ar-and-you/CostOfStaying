# نموذج تهديدات الشبكة — الحالة الفعلية والفجوات (2026-12-07)

**الحالة:** REFERENCE / PROPOSED؛ لا يثبت وجود transport أو authentication إنتاجي.

## المكونات الموجودة

- `ITransportAdapter`: عقد تجريدي، وليس مزود نقل فعلياً.
- `MatchMailbox` و`MatchMailboxRegistry`: طوابير محدودة واستهلاك أحادي.
- `MatchCommandIngress`: حدود ingress ومكونات payload/rate limit.
- `IngressPayloadLimits` و`SessionCommandRateLimiter`: primitives واختبارات ضمن Server.Runtime.
- `CommandSequenceTracker` وCore authorization/admission: ضوابط أساسية داخل Core.

## الفجوات غير المنفذة

- لا يوجد transport provider أو listener إنتاجي موصول بالـadapter.
- لا يوجد credential/authentication provider.
- لا يوجد binding مكتمل وموثوق من Connection → Session → Actor → Domain Player داخل Host.
- لا يوجد Domain-owning Trusted Match Host موصول بالـMailbox؛ `HOST_RUNTIME_BOUNDARY.md` و`MATCH_HOST_ENGINEERING_BLUEPRINT.md` يحددان H0–H7 كعمل لاحق.
- لا توجد سياسة reconnect/persistence/recovery معتمدة.
- لا توجد Unity RPCs إنتاجية أو Android build.

## ملاحظات على ملفات الأرشيف غير المرفوعة

- نسخة `TrustedMatchRuntime.cs` المرفقة تشير إلى `IMatchMembershipRegistry` غير الموجود في Core الحالي؛ العقد الحي هو `IMatchPlayerRegistry` ويشترط `IVitalityAccount`. كما تحاول النسخة استدعاء `MatchConfig.CreateValidatedSnapshot` الداخلي من مشروع Host، وهو غير متاح له. لذلك لا يمكن اعتبارها كوداً قابلاً للبناء أو دليلاً على تنفيذ Host.
- نسخة `DomainBridge.cs` تقبل `distanceMeters` من العميل وتستدعي `Domain.Match` مباشرة خارج Mailbox؛ لا تُستخدم في مسار شبكة موثوق.

## الضوابط المطلوبة قبل تشغيل شبكة حقيقية

1. server-generated connection/session/actor binding مع تحقق صلاحية كل رسالة عند dequeue.
2. client intent only؛ حساب المسافة والحالة والنتائج على الخادم.
3. frame/decoded payload limits وrate limiting وbounded queues/backpressure.
4. duplicate/replay/sequence handling ضمن نطاق جلسة موثوقة.
5. mailbox واحد يملك كل Tick وmutation وdisconnect وretirement.
6. اختبارات forged/stale/cross-match identities وfault injection وreconnect.
7. مراقبة دون تسجيل credentials أو session tokens أو بيانات شخصية.

لا تصف أي بند بأنه منفذ إلا بملف كود واختبار ونتيجة CI مرتبطة بـSHA.
