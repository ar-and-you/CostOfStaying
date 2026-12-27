# سجل إعادة استخدام التقنيات والحلول الجاهزة — 2026-12-22

**الحالة:** جرد أولي موثق (INITIAL INVENTORY) — ليس قرار اعتماد نهائي ولا إذناً بإضافة تبعيات أو تغيير المعمارية.
**المالك:** مالك CostOfStaying.
**النطاق:** تقليل إعادة اختراع العجلة عبر إعادة استخدام محركات ومكتبات وأدوات وأصول ناضجة، مع حماية قواعد اللعبة والكود الخاص.
**القيود الحالية:** ميزانية مجانية قدر الإمكان؛ رسومات 3D؛ Android أولاً ثم iOS والكمبيوتر لاحقاً؛ لا يتوفر لدى المالك حاسوب محلي حالياً؛ الاستفادة من GitHub المجاني؛ لا خدمات تشغيل مدفوعة ولا تراخيص مدفوعة في القرارات المعلقة ما لم يغيّر المالك القيد صراحةً.

> هذا السجل يميّز بين: **موجود ومثبت في المستودع**، **موثق فقط/مقترح**، **مرشح خارجي يحتاج تجربة**، و**معتمد**. ذكر مكتبة هنا لا يعني أنها أضيفت أو جرى اختبارها.

## 1. قواعد العمل الحاكمة

1. لا نكتب نظاماً عاماً من الصفر إذا كان هناك حل ناضج يحقق المتطلبات والترخيص والتكلفة والأداء بصورة أفضل.
2. لا نستبدل كوداً خاصاً باللعبة بمكتبة عامة لا تفهم دلالات CostOfStaying.
3. لا نعتمد تقنية بسبب الشهرة أو ادعاءات الأداء وحدها؛ يلزم prototype قابل للتكرار على نفس السيناريو.
4. لا تُضاف خدمة مدفوعة أو ترخيص مدفوع أو اعتماد سحابي ملزم دون موافقة المالك.
5. لا تُغيّر قواعد اللعب أو أرقام التوازن أو ADR بحجة التوافق مع مكتبة.
6. لا حذف ولا ترحيل واسع قبل جرد المستهلكين، خطة التوافق، اختبارات parity، وخطة رجوع.
7. كل أصل فني أو صوتي أو خط أو حزمة يجب أن يسجل مصدره وإصداره ورخصته وشروط النسبة والاستخدام التجاري.
8. لا أسرار أو مفاتيح API أو بيانات اعتماد داخل Git.
9. لا يعلن دعم Android/iOS أو نجاح بناء Unity/IL2CPP إلا بعد وجود بناء واختبار فعلي موثق على SHA محدد.
10. كل قرار معماري طويل الأثر يمر عبر ADR وفق سجل ADR وسياسة المالك.

## 2. خط الأساس الموجود في المستودع

| المكوّن | الموجود حسب الملفات المفحوصة | حدود الإثبات |
|---|---|---|
| `src/CostOfStaying.Domain` | مكتبة C# تستهدف `netstandard2.1`، تمثل منطق المجال وقواعد المباراة | ليست Unity client ولا خادماً منشوراً |
| `src/CostOfStaying.Core` | مكتبة C# مستقلة تستهدف `netstandard2.1` | لها عقود وقرارات توافق؛ لا تدمج أو تحذف تلقائياً |
| `src/CostOfStaying.Host` | Host أولي يستهدف `net10.0` ويرتبط بـCore وDomain وServer.Runtime | لا يثبت وجود ingress شبكي إنتاجي أو auth أو persistence |
| `src/CostOfStaying.Server.Runtime` | مكتبة runtime أولية تستهدف `net10.0` | لا تساوي خادم Dedicated Server منشوراً |
| `tests/*` | اختبارات NUnit لمكونات المشروع | نجاح تاريخي في تقارير SHA سابقة ليس تحققاً حياً لهذا السجل |
| `tools/balance_simulator` | محاكي توازن Python | مخرجاته استكشافية وليست اعتماداً لقواعد أو توازن |
| `tools/playtest` وprototypes | أدوات وسجلات لعب اصطناعية وprototypes | لا تساوي جلسات بشرية أو Unity project مكتمل |
| `prototypes/CostOfStaying.UnityPrototype` | سكربتات محلية أولية | لا توجد `ProjectSettings/ProjectVersion.txt` ولا `Packages/manifest.json`؛ ليس مشروع Unity قابل للبناء |
| GitHub workflows | CI وأدوات جودة/أمن موثقة في المستودع | وجود workflow لا يعني نجاحه الآن؛ يلزم ربط كل نتيجة بـSHA |

### القيود المعمارية الملزمة حالياً

- ADR-101: Domain/Core boundaries والهوية والوقت والأحداث معتمدة؛ لا تدمج المكتبتين لمجرد تقليل المشاريع.
- ADR-107: اختيار Unity networking provider ما زال **PROPOSED**؛ لا NGO ولا FishNet ولا Mirror معتمد حالياً.
- ADR-108 إلى ADR-113 تتضمن قرارات مقبولة ونطاقات تنفيذ محددة؛ لا تتجاوز نطاقها.
- `BACKEND_AND_HOSTING.md`: لا Backend أو قاعدة بيانات أو استضافة إنتاجية مختارة.
- `DATA_ARCHITECTURE.md`: معمارية البيانات مقترحة، ولا يوجد مخطط تخزين إنتاجي معتمد.
- قواعد اللعب والتوازن تبقى **PROPOSED FOR PLAYTEST** حيثما حددت الوثائق ذلك.

## 3. مصفوفة الإبقاء/الاستبدال الأولية

| المجال | الموجود داخل المشروع | حل جاهز/بديل مرشح | التوصية الحالية | ما يلزم قبل الحسم |
|---|---|---|---|---|
| قواعد اللعبة | Domain + Core | لا يوجد بديل عام يملك دلالات اللعبة | **KEEP** | الحفاظ على اختبارات Domain وCore وparity |
| تنفيذ المباراة | TrustedMatchRuntime وmailbox أولي | actor/mailbox primitives أو إطار server runtime | **KEEP + REVIEW** | إثبات single-writer، bounded queue، backpressure، atomicity، failure/recovery |
| شبكة Unity | لا تكامل إنتاجي | Mirror، FishNet Free Core، NGO، LiteNetLib | **REPLACE/ADOPT ONLY AFTER SPIKE** | مقارنة نفس السيناريو، Android/IL2CPP، reconnect، packet loss، الترخيص |
| حسابات ومطابقة | غير منفذة إنتاجياً | Nakama أو بناء ذاتي صغير | **EVALUATE LATER** | إثبات توافق Domain authority، التكلفة، الاستضافة، الخصوصية، وخطة الخروج |
| محرك 3D | لا يوجد مشروع Unity كامل | Unity + URP أو Godot | **UNITY IS LEADING CANDIDATE, NOT YET LOCKED** | نسخة Editor، اختبار بناء Android، تحقق الرخصة والأداء |
| واجهة الهاتف | نموذج أولي محدود | Unity UI Toolkit/uGUI، TextMeshPro، Input System | **USE ENGINE TOOLING** | اختبار RTL والعربية، أحجام الشاشات، الوصول والأداء |
| الكاميرا | غير مثبت تكاملها | Cinemachine | **USE IF NEEDED** | لا تضف package إن لم توجد كاميرا/حركة تستفيد منه |
| الاختبارات | NUnit وPython وparity | Unity Test Framework واختبارات تكامل/أجهزة | **KEEP + EXTEND** | إضافة Unity EditMode/PlayMode واختبارات Android فعلية |
| مراقبة الأعطال | لا منصة إنتاجية | أدوات مفتوحة المصدر أو خدمة مجانية محدودة | **DEFER** | تحديد البيانات والخصوصية والتكلفة قبل اختيارها |
| قاعدة البيانات | غير موجودة | PostgreSQL أو مخزن Nakama | **DEFER** | لا تخزن ticks؛ حدد البيانات والغرض والاحتفاظ أولاً |
| أصول 3D وصوت | لا حزمة أصول نهائية مثبتة | Poly Haven، Kenney، Quaternius، Sonniss وغيرها | **REUSE LICENSED ASSETS** | سجل أصل-بأصل للرخصة والنسبة والتعديل والاستخدام التجاري |

## 4. مرشحو الشبكة — لا يوجد فائز معتمد

### 4.1 Mirror

- المستودع: <https://github.com/MirrorNetworking/Mirror>
- الرخصة المنشورة في المستودع: MIT؛ يجب فحص ملف LICENSE عند تثبيت إصدار بعينه.
- القيمة: إطار Unity Multiplayer أعلى مستوى من مكتبة UDP خام؛ يقلل كتابة RPC/sync/transport glue.
- المخاطر: يجب إثبات dedicated server، authority boundaries، reconnect، IL2CPP/Android، وسلوك التحديث.
- الحالة: **CANDIDATE — أول مرشح للـspike، وليس اعتماداً**.

### 4.2 FishNet — النواة المجانية (تصحيح 2026-12-26)

- المستودع: <https://github.com/FirstGearGames/FishNet>
- صفحة المشروع: <https://fish-networking.gitbook.io/docs/>
- القيمة: إطار شبكي غني، مع dedicated/listen server وTransport abstraction.
- **نتيجة مراجعة الترخيص المصححة:** سجل مستودع FirstGearGames يثبت أن `LICENSE.md` تغيّر إلى Apache License 2.0 في commit `9de55ee581bffffa08ae91f378b9bc0b08d518d8` بتاريخ 2026-12-10. لذلك فإن قيد المنتجات المنافسة الوارد في النص السابق لا يصف `LICENSE.md` الحالي.
- `LICENSE.Pro.md` منفصل ويخص إصدار Pro؛ لا يُخلط مع ترخيص النواة المجانية.
- المخاطر المتبقية: يلزم فحص إصدار محدد، إشعارات الطرف الثالث والتبعيات، ومتطلبات النسبة/التوزيع؛ كما أن تصحيح الترخيص لا يثبت الملاءمة التقنية أو اعتماد ADR-107.
- الحالة: **TECHNICAL CANDIDATE — Apache-2.0 وفق LICENSE.md الحالي؛ لا اعتماد قبل spike ومراجعة حزمة الإصدار**.
- المصادر: <https://github.com/FirstGearGames/FishNet/commit/9de55ee581bffffa08ae91f378b9bc0b08d518d8> ؛ <https://github.com/FirstGearGames/FishNet/blob/main/LICENSE.md> ؛ <https://github.com/FirstGearGames/FishNet/blob/main/LICENSE.Pro.md>

### 4.3 Unity Netcode for GameObjects (NGO)

- التوثيق: <https://docs.unity.com/multiplayer/netcode>
- المستودع: <https://github.com/Unity-Technologies/com.unity.netcode.gameobjects>
- القيمة: تكامل رسمي ضمن منظومة Unity.
- تحديث 2026-12-22: NGO 3.0.0 يتطلب Unity 6.7 أو أحدث ويضيف Netcode for Entities كتَبعية إلزامية؛ Unity 6.7 package index يسجل 3.3.1 كإصدار Released. إصدارات Unity 6.6 وما دونها تبقى على خط NGO 2.x.
- المخاطر: تغيير major version والتبعيات الإضافية وAOT/IL2CPP؛ لا نثبت الإصدار قبل اختيار Editor.
- الحالة: **CANDIDATE — 2.x/3.x compatibility spike بعد تثبيت Editor**.
- المصادر: <https://discussions.unity.com/t/netcode-for-gameobjects-3-0-0-is-now-available/1736792> ؛ <https://docs.unity.com/en-us/engine/6000.7/manual/packages-list/packages-all/pack-safe/com-unity-netcode-gameobjects>

### 4.4 LiteNetLib

- المستودع: <https://github.com/RevenantX/LiteNetLib>
- القيمة: نقل UDP منخفض المستوى ورخصة MIT؛ مناسب إذا أردنا Transport adapter مخصصاً.
- المخاطر: ليس إطار لعبة جاهزاً؛ سيبقى علينا تنفيذ البروتوكول والجلسات والمصادقة والمزامنة وسياسات الإعادة.
- الحالة: **SECONDARY CANDIDATE — أقل توافقاً مع هدف تقليل البرمجة من إطار أعلى مستوى**.

### مقارنة عملية مطلوبة

يُنفّذ prototype واحد مشترك لكل مرشح متأهل:
- 4 لاعبين، نفس أوامر اللعب، نفس payloads ومعدل الإرسال.
- Dedicated server موثوق؛ العميل لا يكتب حالة Domain.
- latency/jitter/loss/reorder/reconnect وانقطاع الخادم.
- p50/p95/p99، bytes/sec، CPU، allocations/GC، memory، queue depth، recovery time.
- بناء Android/IL2CPP فعلي، وليس Editor فقط.
- وقت الدمج والتعقيد وعدد أسطر glue المخصصة.
- الترخيص، وتواتر الإصدارات، وقابلية التحديث والخروج.

لا تُنقل أرقام benchmark خارج المشروع كأنها نتائج CostOfStaying.

## 5. مرشح Backend: Nakama

- الموقع: <https://heroiclabs.com/nakama/>
- المستودع: <https://github.com/heroiclabs/nakama>
- القيمة: حسابات، جلسات، matchmaking، presence، storage، وأدوات multiplayer backend.
- نقطة التوافق: خادم Nakama المخصص لا يشغّل مكتبة C#/.NET Domain الحالية مباشرة بوصفها plugin .NET؛ بيئات runtime المعتادة له Go/TypeScript/JavaScript/Lua حسب الإصدار.
- التوصية: لا ننقل Domain إليه. يمكن تقييمه لخدمات الحسابات والمطابقة فقط إذا كان هناك سبب مثبت، مع إبقاء سلطة المباراة في runtime يملك Domain.
- التكلفة: البرنامج مفتوح المصدر لا يجعل الاستضافة مجانية تلقائياً؛ يجب حساب VM/traffic/backups/monitoring قبل أي قرار.
- الحالة: **DEFERRED CANDIDATE**.

## 6. Unity وحزم الواجهة

مرشح المحرك الأول هو Unity لأن الكود الحالي C# ويستهدف Domain/Core `netstandard2.1` ولأن هناك Unity prototype أولياً. هذا توافق مبدئي وليس إثبات تشغيل. بتاريخ 2026-12-22، Unity 6.7 LTS هو أحدث خط LTS معلن، بينما Unity 6.3 LTS مدعوم حتى ديسمبر 2027؛ اختيار 6.7 مبدئي مشروط بتوافق الحزم وبيئة البناء. لا يوجد حتى الآن مشروع Unity كامل أو جهاز Editor متاح للمستخدم.

الحزم/الأدوات المرشحة عند الحاجة:
- Unity Universal Render Pipeline (URP): عرض 3D مناسب لاستهداف أجهزة متنوعة؛ قياس GPU/CPU والذاكرة على هاتف Android فعلي.
- TextMeshPro: عرض النصوص؛ يجب اختبار العربية وRTL وتشكيل الحروف والخلط بين العربية والأرقام.
- Unity Input System: توحيد إدخال اللمس ولوحة المفاتيح ووحدات التحكم.
- Cinemachine: الكاميرا عند وجود احتياج واضح.
- Unity UI Toolkit أو uGUI: اختيار أحدهما وفق طبيعة واجهة اللعبة؛ لا نستخدم الاثنين بلا سبب.

مصادر:
- Unity: <https://unity.com/>
- URP: <https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal/>
- TextMeshPro: <https://docs.unity3d.com/Packages/com.unity.textmeshpro/>
- Input System: <https://docs.unity3d.com/Packages/com.unity.inputsystem/>
- Cinemachine: <https://docs.unity3d.com/Packages/com.unity.cinemachine/>

**بوابة اعتماد Unity:** تحديد إصدار Editor مستقر، تثبيت manifest بإصدارات محددة، إنشاء مشروع حقيقي، استيراد Domain/Core، بناء Android، تشغيل اختبارات، وتسجيل SHA ونتيجة الجهاز. لا يثبت الهاتف وحده القدرة على تشغيل Unity Editor أو بناء APK.

### تحديث تحقق إصدارات المحرك و.NET — 2026-12-27

- أعلنت Unity عن **Unity 6.7 LTS** بتاريخ 2026-12-09؛ ودليل Unity الحالي يعرض Editor `6000.7` كـLTS. هذه معلومة إصدار وليست اختياراً نهائياً للمشروع، ولا تثبت وجود Editor أو مشروع Unity أو build Android في بيئة المشروع.
- توضح وثائق الترقية الرسمية أن **Netcode for GameObjects 3.0.0 يتطلب Unity 6.7 أو أحدث** ويضيف Netcode for Entities 7.0.0 كتَبعية مطلوبة، مع تغييرات/كسر توافق في بعض APIs. لذلك لا يُعامل NGO 3.x كترقية مجانية متوافقة مع أي Unity 6؛ يلزم اختبار محدد على Editor المختار قبل اعتماده.
- يبقى .NET 10 خط LTS النشط، وآخر patch منشور بتاريخ 2026-12-08 هو `10.0.16`، مع SDK `10.0.405`؛ موعد نهاية الدعم المسجل هو 2028-11-14. نحتفظ بخط .NET 10 الحالي بدلاً من ترقية STS تلقائياً إلى .NET 11 دون حاجة واختبارات.
- مصادر الإصدار الرسمية: <https://unity.com/blog/unity-6.7-lts-is-now-available>؛ <https://docs.unity.com/en-us/engine/6000.7/manual/upgrade-guides/upgrade-guide-unity67>؛ <https://dotnet.microsoft.com/en-us/platform/support/policy>؛ <https://dotnet.microsoft.com/en-us/download/dotnet/10.0>.

## 7. الأصول الفنية والصوتية

مرشحو البحث فقط؛ كل حزمة تُراجع منفردة:
- Poly Haven: <https://polyhaven.com/> — أصول CC0 وفق شروط الموقع؛ تحقق من صفحة الأصل.
- Kenney: <https://kenney.nl/assets> — غالباً أصول permissive؛ راجع ترخيص الحزمة المحددة.
- Quaternius: <https://quaternius.com/> — تحقق من نوع الرخصة لكل حزمة (قد تختلف).
- Sonniss GDC Audio: <https://sonniss.com/gameaudiogdc> — اقرأ شروط الحزمة/السنة المعنية.
- Noto Fonts: <https://fonts.google.com/noto> — تحقق من SIL OFL للخط المحدد.

يُنشأ سجل أصول يتضمن: الاسم، URL الأصلي، المؤلف، تاريخ التنزيل، الإصدار/الحزمة، الترخيص، نص النسبة المطلوبة، السماح التجاري، السماح بالتعديل، الملفات المستخدمة، وSHA-256 إن أمكن. لا تُدمج أصول مجهولة الترخيص.

## 8. الاختبار والجودة — ما نعيد استخدامه وما نضيفه

**نحتفظ بما هو موجود:** NUnit، Python simulator، parity harness، CI workflows، lint/security tooling، وسياسة PR.

**نضيف فقط عند إنشاء Unity project:**
- Unity Test Framework: EditMode وPlayMode.
- Android build smoke test.
- IL2CPP/AOT compatibility test.
- اختبارات RTL والعربية على واجهات حقيقية.
- اختبارات network impairment/reconnect للمرشح المختار.
- اختبارات authority/cheating: العميل لا يستطيع فرض Vitality أو التصويت أو النتيجة.
- اختبارات استعادة المباراة وidempotency عند استكمال persistence.

لا تعتبر محاكاة Python أو اختبارات Editor بديلاً عن اختبار هاتف حقيقي أو جلسات بشرية.

## 9. العمل من هاتف Android وGitHub المجاني

- GitHub Mobile/المتصفح: مراجعة Issues وPRs والملفات.
- GitHub Codespaces: مرشح لتعديل C# والوثائق وتشغيل .NET/Python من متصفح الهاتف وفق حدود الخطة المتاحة وقت الاستخدام.
- GitHub Actions: تشغيل CI والتحقق من المستودع؛ لا يعني وجوده توفير Unity Editor أو Android signing أو build minutes بلا حدود.
- Unity Build Automation: لا يعتمد عليه قبل التحقق من الأهلية والحصص والتكلفة الحالية.

لا نعد Codespaces بديلاً عن Unity Editor الرسومي أو اختبار أداء GPU على Android. تبقى عملية بناء Unity/Android بوابة منفصلة.

## 10. سياسة التراخيص والملكية

1. لا نخلط بين كون المصدر مفتوحاً وبين امتلاكنا حقوقه.
2. نسجل تراخيص dependencies في manifest/SBOM عند توفرها، ونحفظ notices المطلوبة.
3. نفضل MIT/Apache-2.0/BSD/CC0 حيث تلائم الوظيفة، مع مراجعة الالتزامات الفعلية لكل إصدار.
4. أي ترخيص copyleft أو قيود attribution/redistribution أو asset-store EULA يحتاج مراجعة قبل الدمج.
5. تحويل المستودع إلى Private لا يلغي حقوق نسخ أو تراخيص سبق منحها عندما كان عاماً؛ لا يُفترض أن الخصوصية تعالج التاريخ السابق.
6. لا نضيف رخصة للمشروع أو نغير رخصته من تلقاء أنفسنا؛ ذلك قرار مالك مستقل.
7. لا نستخدم محتوى أو كوداً من مستودعات خارجية دون مراجعة الترخيص والملكية.

## 11. ترتيب التنفيذ المقترح

| الأولوية | العمل | مخرج قابل للتحقق | الحالة |
|---|---|---|---|
| P0 | جرد دقيق للمكتبات والاعتماديات الحالية وإصداراتها وتراخيصها | Dependency inventory + SBOM/الرخص | OPEN |
| P0 | استكمال وثائق قواعد اللعب/ADR/Host قبل إدخال إطار شبكي | قائمة invariants وحدود authority | OPEN |
| P1 | Mirror spike | فرع prototype + نتائج Android/transport | NOT STARTED |
| P1 | FishNet spike | نفس الاختبارات والسيناريو | NOT STARTED |
| P1 | مقارنة NGO عند توافق Editor/الحزم | matrix موثق | NOT STARTED |
| P2 | قرار ADR-107 بعد الأدلة | ADR محدث بموافقة المالك | BLOCKED ON EVIDENCE/OWNER |
| P2 | تقييم Nakama لخدمات خارج Domain | proof of concept وتكلفة استضافة | DEFERRED |
| P2 | Unity project + URP + UI/Input | مشروع قابل للبناء | BLOCKED ON UNITY BUILD ENVIRONMENT |
| P3 | سجل أصول 3D والصوت | Asset register + license evidence | OPEN |
| P3 | Android device tests | نتائج موثقة على الجهاز المستهدف | NOT STARTED |

## 12. سجل المصادر

المصادر المرجعية الأولية:
- ADR-107: `docs/adr/ADR-107_UNITY_NETWORKING_AND_BRIDGE.md`.
- مراجعة الخيارات: `docs/research/EXTERNAL_SPECIALIST_REVIEW_2026-12-10.md`.
- ملحق خيارات مجانية: `docs/research/EXTERNAL_SPECIALIST_REVIEW_ADR107_ADDENDUM_2026-12-15.md`.
- حدود Domain/Core: `docs/architecture/DOMAIN_CORE.md`.
- Host والاستضافة: `docs/architecture/BACKEND_AND_HOSTING.md`.
- معمارية البيانات: `docs/architecture/DATA_ARCHITECTURE.md`.
- Unity prototype: `prototypes/CostOfStaying.UnityPrototype/README.md`.
- سجل ADR: `docs/adr/README.md`.
- سياسة الوكلاء والتغيير: `AGENTS.md`, `CONTRIBUTING.md`, وملفات الحوكمة في `docs/governance/`.

روابط المرشحين الرسمية مذكورة في الأقسام أعلاه. يجب تحديث الأسعار والإصدارات وشروط الترخيص من المصدر الرسمي يوم اتخاذ القرار؛ هذه الوثيقة ليست تأكيداً آنياً لآخر إصدار أو سعر.

## 13. سجل التغييرات

- 2026-12-22: إنشاء الجرد الأولي من مراجعة ملفات المستودع الحالية. لم تُضف dependencies أو packages أو assets. لا يوجد قرار نهائي لاختيار الشبكة أو Backend أو مزود الاستضافة.
