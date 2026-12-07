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
- يوجد Domain-owning `TrustedMatchRuntime` أولي مدمج على `main` عبر PR #91؛ يملك Domain.Match ويستخدم bounded single-consumer mailbox لمسارات AddPlayer/Start/Tick/Actor مع إعادة التحقق من membership/mapping. هذا لا يمثل Host إنتاجياً ولا end-to-end ingress/network integration؛ ما زالت typed handlers، session→actor binding، atomicity، reconnect، persistence/recovery وmulti-match lifecycle غير مكتملة.
- لا توجد سياسة reconnect/persistence/recovery معتمدة.
- لا توجد Unity RPCs إنتاجية أو Android build.

## ملاحظات على ملفات الأرشيف غير المرفوعة

- النسخة المؤرشفة من `TrustedMatchRuntime.cs` التي روجعت وقت إعداد الأرشيف كانت تشير إلى `IMatchMembershipRegistry` غير الموجود حينها وتستدعي `MatchConfig.CreateValidatedSnapshot` الداخلي من مشروع Domain؛ لذلك لم تُرفع تلك النسخة ولم تكن قابلة للبناء. **تحديث 2026-12-07:** أُعيد تنفيذ حد Host بصورة مستقلة ومراجعة ثم دُمج في PR #91؛ هذا لا يجعل النسخة الأرشيفية نفسها صالحة ولا يثبت اكتمال Host الإنتاجي.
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
