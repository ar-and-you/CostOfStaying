# ملحق مراجعة المصادر المتخصصة — قرار ADR-107 (إطار الشبكة) — 2026-12-15

**الحالة:** بحث استشاري **PROPOSED** — لا يقرر ADR-107 ولا يعتمد مزوداً ولا يلغي الحاجة إلى prototype وقياس وقرار مالك. يُقرأ مع [المراجعة الأساسية 2026-12-10](EXTERNAL_SPECIALIST_REVIEW_2026-12-10.md) و[ADR-107](../adr/ADR-107_UNITY_NETWORKING_AND_BRIDGE.md).

**المنهجية:** بحث ويب على مصادر رسمية (Unity، FishNet) وتغطية مجتمعية وتحليلية (Unity Discussions، Asset Store، مقالات مقارنة مؤرخة). المصادر المجتمعية تُستخدم لاستخراج أسئلة قياس لا لإثبات أفضلية، كما في المراجعة الأساسية §5.

## ما تثبته المصادر (بتواريخها)

1. **NGO 3.0.0 صدر 2026-09-14** ويري من الآن فصاعداً اعتماداً **إلزامياً** على Netcode for Entities (`com.unity.netcode` 7.0.0) بكل تبعياته (Entities وBurst وCollections) في أي مشروع يثبت NGO 3.x.
   - المصدر: [Release v3.0.0 — Unity-Technologies/com.unity.netcode.gameobjects](https://github.com/Unity-Technologies/com.unity.netcode.gameobjects/releases/tag/NGOv3.0.0)
2. **NGO 3.3.0 متاح** (تركيز على الاستقرار: معالجة أخطاء callbacks الآمنة، أخطاء codegen قابلة للنقر، توسيع دورة حياة NetworkManager، إصلاحات hybrid mode وtiming وserialization) — أي أن ملاحظة ADR-107 المرجعية (NGO 3.2.1 لـEditor 6000.7) لم تعد أحدث إصدار مسجل.
   - المصدر: [Unity Discussions — NGO 3.3.0](https://discussions.unity.com/t/netcode-for-gameobjects-3-3-0-is-now-available/1743972)
3. **إصلاحات ILPP موجّهة لـdedicated server** في مسار NGO (إصلاح مشاكل ILPP مع CoreCLR وبناءات dedicated server معينة) — ذات صلة بمتطلب خادم موثوق في هذا المشروع لكنها لا تعني دعم production كاملاً.
   - المصدر: [CHANGELOG — com.unity.netcode.gameobjects](https://github.com/needle-mirror/com.unity.netcode.gameobjects/blob/master/CHANGELOG.md)
4. **FishNet انتقل لنموذج تجاري مزدوج:** نواة مجانية + **FishNet Pro** على Asset Store بسعر **$50/seat** (إصدار 4.7.4R Pro، تحديث 2026-10-16)، مع خيارات رعاية GitHub (شهرية أو مدى الحياة) ومنح Pro ضمن مستويات الدعم.
   - المصادر: [FishNet Pro — Asset Store](https://assetstore.unity.com/packages/tools/network/fishnet-pro-networking-evolved-287711)، [Upgrading to FishNet Pro — التوثيق الرسمي](https://fish-networking.gitbook.io/docs/guides/updating-fishnet/upgrading-to-fishnet-pro)
5. **Multiplay Game Server Hosting (الخدمة الأصلية) أُنهيت** في 2026-03-31 وجرى دمج matchmaking وrelay وdedicated hosting ضمن حزمة Unity Gaming Services (UGS) الموحدة؛ وحد Relay المجاني المذكور في التغطية التقنية (150 GiB/شهر) سقف تشغيلي يتجاوزه أي CCU معقول مع state updates متكررة.
   - المصدر: [Unity Multiplay Relay/Lobby 2026 — tech-insider](https://tech-insider.org/unity-multiplay-relay-lobby-setup-2026/)
6. **اتجاه المجتمع 2026** (تغطية تحليلية، ليست مرجعاً حاكماً): NGO هو المعيار الافتراضي لمسار GameObject/MonoBehaviour مع UGS (Relay/Lobby) للمشاريع التعاونية الصغيرة (2–4 لاعبين)؛ بينما تميل توصيات المقارنات المستقلة إلى Fish-Net للألعاب server-authoritative التي تحتاج client-side prediction، وMirror كخيار MIT ناضج.
   - المصادر: [AI Game Dev — مقارنة Fish-Net/Mirror/Photon/NGO (2026-11-26)](https://ai-game.dev/blog/unity-multiplayer-networking-comparison)، [DEV — اختيار حزمة الشبكة لـUnity في 2026](https://dev.to/gamedevtoollab/choosing-the-right-real-time-networking-stack-for-unity-in-2026-29f4)، [Unity Multiplayer الرسمي](https://unity.com/features/multiplayer)

## ما يغيره هذا على شروط ADR-107

- **وزن اعتماد NGO 3.x:** الاعتماد الإلزامي على Netcode for Entities/Burst يوسّع سطح الـIL2CPP/AOT والمساحة اللاحقة لـDomain (netstandard2.1). شروط §3 من المراجعة الأساسية (اختبار IL2CPP/AOT على المنصات المستهدفة) تزداد أهمية، ويصبح المقارنة العادلة: NGO 3.3 مقابل FishNet 4.7.x على **نفس** Editor ومصفوفة البناء نفسها.
- **بوابة ترخيص FishNet:** كلفة $50/seat وحدود رخصة Pro أصبحت عاملاً مسجلاً في جدول القرار المؤجل — قرار شراء يبقى للمالك ولا يستنتج من هذا الملحق.
- **بوابة التشغيل:** أي خطة Relay يجب أن تُقيَّم على أسعار UGS الموحدة بعد 2026-03-31 لا على وثائق Multiplay القديمة؛ وقياس استهلاك Relay إلزامي قبل أي قرار تشغيلي.
- **حجم المصفوفة:** مطابقة الملف الشخصي (لعبة تعاونية بعدد لاعبين صغير) مع توصيات المجتمع لا تغني عن prototype؛ هي فقط ترتّب أولوية القياسات المطلوبة أصلاً في ADR-107 (latency/reconnect/packet loss/CPU/memory على أجهزة Android المستهدفة).

## ما لا يحسمه هذا الملحق

- لا اختيار مزود، ولا بنية استضافة، ولا اعتماد أي إصدار Editor/حزم.
- لا يوجد Unity project قابل للتشغيل في المستودع حتى تاريخه؛ كل ما سبق وثائقي.
- القرار النهائي لـD5a/D5b يبقى لقرار المالك بعد تنفيذ خطوات "قرار مؤجل" الخمس في ADR-107.
