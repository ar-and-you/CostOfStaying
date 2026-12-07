# ADR-107 — إطار الشبكة في Unity وحدود جسر Domain

**الحالة:** PROPOSED — لا يختار مزوداً ولا يغلق D5a/D5b.  
**التاريخ:** 2026-12-07  
**المالك:** مالك المشروع  
**النطاق:** Unity client/bridge، النقل، relay، وربط Domain Host.

## السياق

لا يحتوي المستودع حالياً على مشروع Unity قابل للتشغيل يحدد إصدار Editor عبر `ProjectSettings/ProjectVersion.txt` أو يثبت الحزم عبر `Packages/manifest.json`. لذلك لا يمكن تثبيت إصدار NGO/UTP صالح أو إعلان توافق Android/IL2CPP.

كما أن `Domain.Match` يجب أن يبقى مالك قواعد اللعب. لا يجوز أن تستدعي RPCs أو MonoBehaviours عمليات Domain مباشرة خارج Host mailbox، ولا أن يرسل العميل قيماً موثوقة مثل المسافة المحسوبة أو هوية اللاعب المصدر.

## الخيارات قيد التقييم

1. **Netcode for GameObjects + Unity Transport + Unity Relay:** خيار Unity الرسمي لتطبيقات GameObject/MonoBehaviour؛ يجب اختيار خط الإصدار وفق Editor الفعلي. تسجل قائمة Unity الرسمية NGO 3.2.1 كإصدار Released لـUnity Editor 6000.7، وتسجل NGO 2.13.3 لـUnity 6000.5؛ هذه أمثلة مرتبطة بإصدارات Editor محددة ولا يجوز تعميمها على إصدار آخر. يدعم Relay العمل مع NGO وUTP، وتختلف بروتوكولات Relay المتاحة بحسب التكوين.
2. **FishNet مع FishyUnityTransport/Relay:** بديل يستحق prototype مستقل؛ لا توجد مقارنة أداء أو توافق أو كلفة موثقة للمشروع حتى الآن.
3. **Transport مخصص أو WebSocket/WSS:** لا يُختار قبل تحديد hosting/topology وقياس latency والاعتمادية ومتطلبات المصادقة.

## القيود المعمارية

- Domain وCore لا يعتمدان على Unity أو مزود نقل.
- الهدف أن تمر كل mutation وTick وdisconnect عبر Match Host واحد وMailbox واحد. على `main` يوجد `TrustedMatchRuntime` أولي يمرر AddPlayer/Start/Tick/Actor operations عبر bounded mailbox؛ لا يوجد بعد transport ingress أو session binding أو disconnect/teardown integration كامل.
- العميل يرسل intent فقط؛ الخادم يحسب المسافة ويتحقق من العضوية والصلاحيات.
- لا credentials أو MatchId/ActorId/DomainPlayerId موثوقة من payload.
- لا ادعاء Android/IL2CPP حتى وجود مشروع Unity محدد وبناء فعلي واختبارات على الجهاز.

## قرار مؤجل

لا نعتمد NGO 2.x أو 3.x أو FishNet الآن. يلزم أولاً:

1. تحديد Unity Editor وإصدار LTS المستهدف ومنصات البناء.
2. إنشاء Unity project حقيقي وتثبيت نسخ الحزم المتوافقة.
3. تنفيذ prototype لكل خيار قابل للتطبيق وربط Relay/UTP حيث يلزم.
4. قياس latency/reconnect/packet loss/CPU/memory على أجهزة Android المستهدفة.
5. مراجعة حدود الثقة والـHost mailbox وRPC authorization قبل اختيار provider.

## مراجع أولية

- Unity NGO compatibility/release: <https://docs.unity.com/en-us/engine/6000.7/manual/packages-list/packages-all/pack-safe/com-unity-netcode-gameobjects>
- Unity NGO 2.5 docs: <https://docs.unity.cn/Packages/com.unity.netcode.gameobjects%402.5/index.html>
- Unity Relay integrations: <https://docs.unity.com/relay/integration>
- Unity Relay protocols: <https://docs.unity.com/relay/networking>
- FishNet Unity Transport/Relay compatibility: <https://fish-networking.gitbook.io/docs/fishnet-building-blocks/transports/fishyunitytransport>

**هذه المسودة لا تمثل موافقة على مزود أو بنية استضافة.**
