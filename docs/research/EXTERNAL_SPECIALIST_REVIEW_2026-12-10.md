# مراجعة المتخصصين الخارجيين — 2026-12-10

الحالة: **PROPOSED** — مرجع بحثي للقرارات المفتوحة D2/D5b/D6، لا يعتمد خياراً تقنياً ولا يمنح تنفيذاً. القرار النهائي يبقى ببوابة المالك وفق [سجل القرارات المفتوحة](../governance/OPEN_DECISION_REGISTER.md).

## النطاق

ثلاثة أسئلة تحتاج مراجعة بشرية/متخصصة حسب ROADMAP: اختيار طبقة النقل لعميل Unity، ممارسات الخادم الموثوق (dedicated server authority)، وصياغة/تشغيل سجلات القرارات المعمارية (ADR). البحث أُجري عبر مصادر عامة متخصصة؛ التفاصيل أدناه كما نُشرت لدى مصادرها.

## 1. الخادم الموثوق وسلطة المحاكاة

- **Unity Discussions — dedicated server authority thread**: توافق عام على أن العميل لا يملك أبداً حالة المباراة الحاسمة؛ الخادم يعيد إنتاج المدخلات ويصدّر النتائج، والتنبؤ المحلي للعميل مع مصالحة هو تحسين تجربة لا مصدر حقيقة.
- **Unity Netcode client-server documentation**: نموذج server-authoritative هو الافتراضي الموصى به في Netcode for GameObjects؛ الكائنات الشبكية مملوكة للخادم والعميل يطلب التغيير عبر RPC/ServerRPC.
- **MY.GAMES — multiplayer network topology article**: تصنيف عملي لـclient-server مقابل P2P مع relay؛ يوصي بـauthoritative server لأي لعبة تنافسية مع خوادم مخصصة لكل مباراة عند أحجام اللاعبين المتوسطة.
- **kokil.com.np — networking basics**: ملخص تعليمي: always-on authoritative server، client-side prediction، server reconciliation، lag compensation؛ مناسب كقائمة تحقق مفاهيمية.
- **الربط بمشروعنا**: هذا يطابق ما هو منفذ فعلاً في `TrustedMatchRuntime` (حلقة لاعب واحدة، أوامر عبر صندوق بريد، رفض كل تعديل مباشر من العميل) — لا فجوة معمارية هنا، بل تأكيد خارجي للاتجاه الحالي.

## 2. طبقة النقل لعميل Unity

- **LiteNetLib (GitHub + الموقع)**: مكتبة RUDP موثوقة، تدعم `netstandard2.0` (وأيضاً 2.1)، Android/iOS، خفيفة وبلا تبعيات؛ الخيار المفضل في المنتديات للتحكم الدقيق والحزم الصغيرة على الموبايل.
- **HackerNoon — LiteNetLib RUDP overview**: يبرز الموثوقية الاختيارية لكل قناة، وضغط الحزم، وسهولة النقل بين .NET وUnity — يناسب الحاجة الحالية: مشاركة كود `netstandard2.1` مع عميل Unity.
- **randomPoison — sharing code between Unity and .NET (netstandard2.0/2.1)**: ممارسة معتمدة من مهندسي ألعاب: توجيه مشروع C# إلى `netstandard2.1` ليُستهلك من Unity مباشرة؛ ينطبق حرفياً على `CostOfStaying.Domain` و`CostOfStaying.Core`.
- **multiplayernetworking.com — curated library list**: قائمة منسّقة للبدائل (LiteNetLib، FishNet، NGO، Mirror، Photon…) مع ملاحظات الاستخدام؛ تصلح كخريطة مقارنة عند القياس.
- **مقابل NGO/FishNet (ADR-105 المؤجل)**: NGO يعطي تكاملاً أعمق مع Unity لكن يقيّد بنمط كائنات شبكية؛ LiteNetLib يعطي تحكماً خاماً يطابق تصميمنا (transport adapter محايد + ingress صريح). التوصية الاستشارية: قياس LiteNetLib كـ`ITransportAdapter` أولاً لأنه لا يفرض نموذجاً شبكياً على Domain، مع إبقاء NGO/FishNet ضمن المقارنة عند تفعيل Unity Editor.
- **الدلالة للقرارات المفتوحة**: يغطي D5b/D6 (قياس النقل) وD2 (عقد Domain/Core قابل للاستهلاك من Unity عبر netstandard2.1 — مدعوم بمصدر randomPoison).

## 3. سجل القرارات المعمارية (MADR)

- **adr.github.io / MADR 4.0.0 (adr/madr GitHub)**: MADR هو الصيغة الأكثر استخداماً؛ تركيز على «الخيارات التي تم النظر فيها» وروابط القرارات ببعضها بدل سرد إجرائي.
- **hidekazu-konishi — ADR lifecycle article**: يحتفظ بحالات دورة حياة صريحة (proposed → accepted → superseded/deprecated) مع ربط القرار بـpull requests وcommits.
- **openpracticelibrary — Architecture Decision Records**: يوصي بإبقاء ADR غير قابل للتعديل بعد القبول، والتعديل عبر قرار جديد يحيل إلى سابقه.
- **الربط بمشروعنا**: صيغة ADR الحالية (قالب + فهرس + حالات ACCEPTED/PROPOSED + ربط PR/SHA) متوافقة مع MADR 4.0.0 وجدول الحالات أعلاه. الفجوة الوحيدة الملاحظة: إعادة تسمية ADR-105→107 في PR #123 تُظهر الحاجة إلى «سجل استبدال» صريح في فهرس ADR عندما يُعاد ترقيم أو استبدال سجل — مقترح صغير غير ملزم.

## المصادر

- https://discussions.unity.com/t/dedicated-server-and-authority-over-the-game/742096
- https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@latest — وثائق client-server
- https://my-games.com — مقالات هندسية عن topologies
- https://randompoison.github.io/sharing-with-unity/ — netstandard2.0/2.1 مع Unity
- https://github.com/RevenantX/LiteNetLib
- https://hackernoon.com — LiteNetLib reliable UDP overview
- https://multiplayernetworking.com — قائمة مكتبات الشبكات
- https://kokil.com.np — networking basics
- https://github.com/adr/madr — MADR 4.0.0
- https://adr.github.io/madr/
- https://hidekazu-konishi.com — ADR lifecycle
- https://openpracticelibrary.com/practice/architecture-decision-records/

## حدود هذا البحث

- كل النتائج «PROPOSED FOR OWNER GATE»: لا يخوّل اختيار مكتبة نقل أو تغيير عقد Domain/Core.
- التواريخ والإصدارات الخاصة بالمكتبات تتحقق لحظة القياس (مهمة D5b) وليس من هذا الملف.
- مصادر المنتديات (Unity Discussions) آراء مهندسين وليست توثيقاً رسمياً؛ أُستخدمت فقط لتأكيد الاتجاه العام.
