# مراجعة المصادر المتخصصة — خيارات Host والنقل وUnity وADR

**الحالة:** بحث استشاري **PROPOSED**، وليس مراجعة بشرية مستقلة أو اعتماد ADR أو قرار شراء/ترخيص. لا يوجد في هذه الجولة تواصل مباشر مثبت مع مهندس خارجي أو خبير قانوني/أمني.

**النطاق:** دعم قرارات D2/D5b/D6 ومرحلة Unity اللاحقة. الهدف تحديد ما تثبته المصادر وما لا تثبته، ثم تحديد التجارب المطلوبة قبل الاختيار.

## 1. سلطة الخادم

### ما تثبته المصادر

- توثيق Unity Netcode for GameObjects 2.5/2.6 يشرح نموذج client-server حيث تكون للخادم السلطة النهائية على حالة اللعبة، ويشرح أيضاً نماذج authority أخرى مثل distributed authority. لذلك لا يصح وصف كل إعدادات NGO بأنها server-authoritative تلقائياً؛ يجب اختيار topology/model صراحةً.
- وثائق Unity Multiplayer تفرق بين Netcode for Entities (server-authoritative مع client prediction وموجه لـDOTS) وNetcode for GameObjects (إطار أعلى مستوى لإرسال GameObjects وبيانات العالم).
- توثيق FishNet يصف بنية client-server، ويدعم dedicated server وlisten server، مع طبقة Transport قابلة للتبديل.

### دلالة ذلك للمشروع

الاتجاه الصحيح هو إبقاء Domain.Match هو مصدر الحقيقة، وألا يمنح العميل سلطة تعديل حالة المباراة. لكن وجود `TrustedMatchRuntime` لا يعني أن المصادقة أو مزود النقل أو خادم الإنتاج مكتمل؛ هذه حدود منفصلة يجب إثباتها بالاختبارات والتكامل. لا نستنتج من وثائق إطار شبكي أن تكامل المشروع نفسه آمن أو مكتمل.

## 2. مقارنة خيارات النقل والشبكات

| الخيار | ما يقدمه المصدر الرسمي | ما لا يحسمه المصدر | اختبار المشروع المطلوب |
|---|---|---|---|
| Unity Netcode for GameObjects | إطار Unity عالي المستوى لمزامنة GameObjects؛ يدعم client-server وdistributed authority | ملاءمته لعقود الرسائل الحالية، عبء الاعتماد على Unity، أداء السيناريو الخاص بنا | prototype لرسائل الأوامر/النتائج، dedicated server، reconnect، IL2CPP، latency وbandwidth |
| FishNet | إطار Unity متعدد الاستخدامات؛ dedicated/listen server وTransport abstraction | دعم/تكلفة الصيانة على المدى الطويل، توافق كل المنصات والإصدارات، تكامل Domain الحالي | نفس سيناريو NGO مع قياس وقت التطوير، التوافق، التحديثات، النقل، وعمليات الخادم |
| LiteNetLib 2 | مكتبة UDP موثوقة منخفضة المستوى؛ README الحالي يذكر .NET Standard 2.1 وUnity 2021.2+ وميزات reliability channels وNAT hole punching | ليست طبقة لعبة جاهزة؛ لا توفر وحدها بروتوكول التطبيق أو المصادقة أو إدارة الجلسات أو snapshots أو سياسات اللعب | adapter صغير خلف `ITransportAdapter`، ثم قياس loss/reorder/jitter/reconnect/MTU/CPU/allocations؛ اختبار مصادر المكتبة على منصات Unity المستهدفة |

**لا توجد توصية نهائية لأي خيار.** لا تكفي خفة المكتبة أو شعبية إطار أو توافق Target Framework لاتخاذ القرار. يبقى LiteNetLib خياراً منخفض المستوى للتجربة، وNGO/FishNet خيارين أعلى مستوى للمقارنة، لا ترتيباً للفائزين.

## 3. توافق .NET Standard 2.1 مع Unity

- توثيق Unity 6 يذكر .NET Standard 2.1 كـAPI Compatibility Level افتراضي، ويذكر أن مكتبات .NET Standard يمكن استخدامها ضمن هذا المستوى.
- التوثيق نفسه يوضح أن مكتبات .NET Core لا تُدعم كـmanaged plugins على مستوى API compatibility، وأن التوافق يختلف باختلاف profile والمنصة.
- توثيق Unity يحذر من أن IL2CPP/AOT لا يدعم بعض أنماط توليد الكود الديناميكي، وأن مكتبات الطرف الثالث تحتاج اختباراً عبر تكوينات Unity والمنصات المستهدفة.

**النتيجة:** استهداف Domain/Core لـ`netstandard2.1` أساس توافق معقول، لكنه ليس إثباتاً أن كل الاعتماديات أو APIs أو serialization أو reflection تعمل على Android/iOS/IL2CPP/WebGL. لا يوجد Unity codebase في خط الأساس الحالي، لذلك لا يجوز ادعاء توافق Unity قبل بناء مصفوفة CI فعلية.

## 4. ADR / MADR

- MADR يقدم قوالب Markdown بمستويات تفصيل مختلفة، ويشجع توثيق المشكلة والخيارات والنتيجة وروابط القرارات ذات الصلة.
- الممارسة المناسبة هنا: كل قرار حاسم له سجل مستقل يوضح Context، Options، Decision، Consequences، Status، Evidence، وقرار الاستبدال عند الحاجة.
- لا تعدّل قراراً ACCEPTED بصمت؛ أنشئ قراراً لاحقاً يصرح بأنه supersedes السابق، مع تحديث الفهرس وروابط التنفيذ.

## 5. مراجعة المجتمع والمنتديات

مصادر المجتمع مفيدة لاكتشاف حالات فشل وتجارب تشغيل، لكنها لا تمثل معياراً أو ضماناً:

- Unity Discussions: نقاش حول dedicated server والسلطة؛ يُستخدم لاستخراج أسئلة للمراجعة وليس لإثبات إجماع أو أفضلية تقنية.
- GameDev Stack Exchange: نقاشات عن tick processing وserver-authoritative prediction؛ تصلح لاقتراح سيناريوهات قياس، ولا تحسم بنية مشروع مختلف.
- نقاشات مطوري .NET حول Channels/actor queues: آراء متباينة؛ المعيار القابل للتحقق هو single-consumer ordering وbounded capacity وbackpressure وسلوك الفشل، لا اختيار نوع Queue بعينه.

لا تُنقل أرقام أداء أو ادعاءات «أفضل ممارسة» من نقاش مجتمعي دون إعادة إنتاج القياس في بيئة المشروع.

## 6. خطة المقارنة القابلة للتكرار

1. تثبيت نسخة Unity Editor وUnity packages وإصدارات المكتبات والـlicense لكل مرشح.
2. بناء سيناريو واحد مشترك: نفس عدد اللاعبين، معدل الأوامر، حجم الرسائل، مدة الجلسة، وخادم Linux dedicated.
3. تشغيل loss/jitter/reorder/burst/reconnect مع seed ثابت وإعادة التشغيل.
4. قياس p50/p95/p99 latency، throughput، bytes/sec، CPU، allocations/GC، memory، queue depth، rejected commands، disconnect/recovery time.
5. اختبار Android/iOS/IL2CPP أو المنصات التي يعتمدها المنتج فعلياً؛ لا تُسجل منصة غير مختبرة على أنها مدعومة.
6. فحص الترخيص، وتواتر الإصدارات، وقابلية الصيانة، ووجود ثغرات/سياسة إفصاح، ومسار الترقية.
7. توثيق النتائج في ADR، ومراجعتها مع مهندس Unity/networking مستقل قبل الاعتماد.

## 7. ما يحتاج مراجعة بشرية فعلية

- مهندس Unity networking لمراجعة topology، serialization، transport integration، IL2CPP والمنصات.
- مهندس backend/game server لمراجعة single-writer، matchmaking، reconnect، persistence، والـcapacity.
- مختص أمن لمراجعة auth/session binding، abuse/rate-limit، threat model، secrets، والـincident response.
- مصمم ألعاب/مختبر لعب لمراجعة قواعد اللعب والتوازن ونتائج playtests.
- مختص خصوصية/قانون عند جمع بيانات أشخاص أو تشغيل جلسات بشرية.

لم يتم التواصل مع هؤلاء المختصين في هذه الجولة. يجب تسجيل الاسم/الجهة، النطاق، تاريخ المراجعة، الملاحظات، وتعارض المصالح إن وجدت قبل وصف المراجعة بأنها مستقلة.

## المصادر الأولية

### Unity

- .NET profile support / Unity 6: https://docs.unity.cn/6000.0/Documentation/Manual/dotnet-profile-support.html
- Unity .NET API compatibility levels: https://docs.unity.com/en-us/engine/6000.0/manual/programming-environment/overview-of-dot-net-in-unity/dotnet-profile-support
- Unity .NET system libraries and AOT notes: https://docs.unity.cn/6000.0/Documentation/Manual/dotnetSystemLibraries.html
- Unity netcode packages overview: https://docs.unity.com/multiplayer/netcode/netcode
- NGO authority models: https://docs.unity.cn/Packages/com.unity.netcode.gameobjects%402.5/manual/terms-concepts/authority.html
- NGO network topologies: https://docs.unity.cn/Packages/com.unity.netcode.gameobjects%402.6/manual/terms-concepts/network-topologies.html
- Dedicated Server build: https://docs.unity.cn/6000.3/Documentation/Manual/dedicated-server-build.html

### الشبكات

- LiteNetLib official repository and current README: https://github.com/RevenantX/LiteNetLib
- FishNet official documentation: https://fish-networking.gitbook.io/docs
- FishNet networking models: https://github.com/FirstGearGames/FishNet-Documentation/blob/main/guides/high-level-overview/networking-models.md

### هندسة البرمجيات والأمن

- .NET Channels and backpressure: https://learn.microsoft.com/en-us/dotnet/core/extensions/channels
- Microsoft DDD tactical design: https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd
- MADR: https://adr.github.io/madr/
- OWASP SAMM: https://owaspsamm.org/model/

## حدود الاستنتاج

- لا يُعتمد transport أو إطار Unity من هذا البحث وحده.
- لا يُثبت توافق Unity من `netstandard2.1` وحده.
- لا يُثبت نجاح اختبارات Host أن authentication provider أو production networking أو persistence موجودة.
- لا يُعد البحث المكتبي أو الذكاء الاصطناعي بديلاً عن توقيع مختص مستقل.
