# بحث مقارن: بنية الخادم واللعب الجماعي لمشروع CostOfStaying

**تاريخ البحث:** 2026-12-01  
**مرجع المقارنة:** `main` عند `5949e915626c87cf10259782bdf063527206305e`  
**الحالة:** بحث هندسي أولي قابل للتنفيذ؛ ليس اعتماداً لمزود أو بروتوكول أو قواعد لعب.

## 1. خلاصة تنفيذية

المشروع حالياً في مرحلة pre-production. توجد مكتبتا Domain وCore واختبارات، لكن لا يوجد في الشجرة الحالية تطبيق Unity، أو transport adapter، أو Dedicated Server قابل للتشغيل، أو تكامل مصادقة، أو نشر تشغيلي. لذلك لا يصح اختيار Nakama/Colyseus/Photon أو إدخال مكتبة شبكة الآن باعتبارها إصلاحاً مباشراً.

التوصية المرحلية:
1. إبقاء Domain/Core مستقلين عن مزود الشبكة.
2. بناء Host تجريبي صغير .NET يملك دورة حياة المباراة والـsingle-writer execution، ويستدعي Core بعد التحقق من ingress.
3. قياس نموذج اللعبة الفعلي (جلسات قليلة، tick منخفض، أوامر turn-based/real-time حسب قرار التصميم).
4. إجراء spike مقارن فقط بعد وجود host prototype: custom .NET host مقابل Nakama كخدمات backend/authoritative runtime، مع Colyseus كمرجع معماري وليس توصية نقل stack.
5. عدم إضافة Kubernetes/Agones أو Redis أو event store قبل وجود احتياج حمل/تشغيل مثبت.

هذا يتوافق مع وثائق المشروع الحالية التي تصف الشبكة والاستضافة كقرارات مستقبلية، وتمنع تحويل المقترحات إلى قرارات نافذة.

## 2. جرد الوضع الحالي والفجوة

| المجال | الحالة في المصدر الحالي | المطلوب قبل Alpha |
|---|---|---|
| Domain rules | مكتبة منطق واختبارات | تثبيت قرارات المنتج D-R1..D-R7 وربط كل قاعدة بأمر وسياسة واختبار |
| Core ingress | Sessions, authorization, payload validation, bounded queue, replay coordination | Host يستدعي المسار بالترتيب الصحيح؛ إثبات serialization |
| Transport | غير موجود | adapter مع frame limits، quotas، TLS، protocol versioning |
| Identity | لا credential provider | مصادقة فعلية وربط account إلى ActorId خادمي |
| Session/reconnect | primitives فقط؛ Disconnected لا يعاد تفعيله على SessionId نفسه | قرار D-R3 ثم reconnect coordinator وTTL واختبارات انقطاع |
| Rate limiting | غير موجود في Core/host | حدود auth/session/connection/command على مستوى المضيف |
| Global resource budgets | لا حد عالمي للمباريات أو الجلسات | caps + backpressure + payload/decompression limits |
| Persistence/recovery | لا عقد persistence/recovery شامل | قرار retention/idempotency ثم اختيار storage عند الحاجة |
| Observability | لا تشغيل حي مثبت | structured logs, metrics, tracing, audit events |
| Deployment | لا Dedicated Server production | graceful shutdown, health/readiness, crash recovery, deployment ADR |
| Performance | لا build/host قابل للقياس | benchmark موثق على سيناريو حمل وأجهزة/بيئة محددة |

## 3. المشاريع المرجعية: ما الذي نقتبسه وما الذي لا ننسخه

### 3.1 Nakama — مرجع authoritative match lifecycle

المصدر: Heroic Labs، Authoritative Multiplayer وMatchmaker.

- يدعم match handlers بخطوات lifecycle واضحة: init, join attempt, join, leave, loop, terminate, signal.
- كل match state مملوك لعقدة واحدة لتقليل reconciliation وتوفير consistency.
- match loop ذو tick محدد؛ يجب أن ينتهي قبل موعد tick التالي، والتأخر المتكرر قد ينهي المباراة.
- قواعد gameplay نفسها يكتبها مطور اللعبة؛ الإطار لا يقرر عدد اللاعبين أو شروط الانضمام/النهاية.
- Matchmaker tickets لها دورة حياة، وإلغاء عند disconnect، ولا تعود تلقائياً بمجرد reconnect.

**ما يفيد CostOfStaying:** تعريف lifecycle صريح للمباراة، owner واحد لحالة المباراة، tick budget، فصل matchmaking عن match execution، وتوثيق disconnect semantics.

**ما لا ننسخه الآن:** نقل Core إلى Go أو اعتماد Nakama قبل إثبات الحاجة إلى حسابات/اجتماعيات/matchmaking مستضافة. يمكن استخدام Nakama لاحقاً كـmeta-backend مع host مخصص إذا كان ذلك أفضل.

### 3.2 Colyseus — مرجع rooms/reconnect/state synchronization

المصادر: الوثائق الرسمية وGitHub.

- Room instance واحدة لها process owner.
- مزامنة الحالة server-defined، وdelta patches.
- reconnection تحتفظ بمقعد اللاعب ضمن مهلة محددة؛ يجب ألا تُحذف بيانات اللاعب عند drop مباشرة، بل عند leave/انتهاء مهلة الاستعادة.
- التوسع عبر عمليات يتطلب Presence/Driver مشتركين (مثل Redis) وتوجيه اتصال العميل إلى العملية المالكة للغرفة.

**ما يفيد المشروع:** فصل disconnect المؤقت عن leave النهائي، reconnect token/lease، ووضوح ملكية room/process.

**التحفظ:** Colyseus TypeScript/Node، ويضيف تغيير stack؛ يستخدم كمرجع تصميم أو spike منفصل، لا كاعتماد افتراضي.

### 3.3 Agones + Open Match — مرجع تشغيل fleets لا منطق اللعبة

Agones يعالج دورة حياة Dedicated Game Servers وFleet allocation/autoscaling فوق Kubernetes. Open Match يعالج matchmaking كخدمة مستقلة.

**ما يفيد المشروع:** إذا أصبح لكل مباراة خادم مستقل واحتجنا تخصيصاً وتوسيعاً آلياً، فهذه أدوات مرشحة للبنية التشغيلية.

**ما لا يفيد الآن:** لا توجد لعبة منشورة أو حمل يبرر Kubernetes؛ إدخاله مبكراً يزيد التعقيد التشغيلي.

### 3.4 .NET Orleans — مرجع single-writer/actor scheduling

توثيق Orleans يشرح أن grain activation تنفذ المهام بالتتابع دون تنفيذ متوازٍ داخل activation، حتى لو تغير thread الفعلي.

**ما يفيد المشروع:** نموذج actor-per-match أو match mailbox يمكن أن يحقق single-writer بصورة بنيوية بدلاً من الاعتماد على تعليق توثيقي فقط. يجب تقييم reentrancy وasync boundaries وعدم افتراض أن كل إعداد Orleans يمنع التداخل تلقائياً.

**القرار:** لا نضيف Orleans الآن. نثبت أولاً host loop/actor بسيطاً ونختبر التداخل، ثم نقارن كلفة Orleans مع mailbox داخلي محدود.

### 3.5 مكتبات .NET networking

قوائم GameNetworkingResources تجمع خيارات مثل LiteNetLib وLidgren.Network وRiptideNetworking وMagicOnion. هذه ليست بدائل متكافئة: بعضها UDP transport، وبعضها RPC/realtime framework، وبعضها مكتبة networking منخفضة المستوى.

**القاعدة:** اختيار transport يتبع latency/reliability/packet model والعميل/المنصة، وليس شعبية المكتبة. لا نضيف واحدة قبل spike يقيس handshake، loss/reorder، payload caps، reconnect، وUnity compatibility عند اختيار المحرك.

### 3.6 SetNet — مرشح .NET يحتاج تدقيق نضج وتوافق

المصدر: مستودع SetNet ووثائقه الرسمية، بترخيص MIT.

- يعلن دعم TCP وUDP وcombined transport، وreliable UDP، وWebSockets، وin-memory transport.
- يوفّر وحدات اختيارية لـAuth/session/reconnect، rooms/lobbies، matchmaking، state sync، rate limiting، TLS/TCP، frame caps، bounded inbound queues، metrics، وUnity helper.
- يعلن المستودع نحو 1.6M messages/sec مع send batching، ونحو 230k في الوضع الافتراضي، وحوالي 10 KB لكل endpoint. هذه أرقام self-reported من benchmark داخل المشروع وليست قياساً مستقلاً أو قابلاً للمقارنة مباشرة مع CostOfStaying.
- يصف README استهداف المكتبة بـ. NET Standard 2.1، لكن التوافق الفعلي مع .NET 10 وUnity/IL2CPP يجب إثباته ببناء واختبارات في prototype.
- مؤشرات المشروع الظاهرة وقت البحث: مستودع صغير نسبياً (96 commits و8 stars في لقطة GitHub التي جرى فحصها). لا تكفي هذه المؤشرات وحدها للحكم على الجودة، لكنها تمنع تصنيفه كخيار ناضج مثبت دون مراجعة source/tests/issues/releases.

**الاستنتاج:** أقوى مرشح .NET شامل يستحق spike مقارنةً ببناء النقل داخلياً، لكنه لا يُعتمد قبل تدقيق license/dependencies/API stability/security tests/AOT support، وإعادة إنتاج benchmarks واختبارات flood/reconnect/backpressure. لا نضيف كل وحداته لمجرد توفرها.

### 3.7 Riptide Networking — خيار transport منخفض المستوى

المصدر: RiptideNetworking/Riptide، بترخيص MIT.

- مكتبة C# خفيفة توفر UDP وTCP وSteam transport، وتترك تصميم الرسائل وتوقيت الإرسال للتطبيق.
- لا ينبغي معاملتها كبديل لـmatch lifecycle أو authentication أو matchmaking أو persistence؛ هذه مسؤوليات Host/Backend.
- سجل المستودع الظاهر: 479 commits؛ أحدث release ظاهر عند البحث v2.2.1 بتاريخ 2026-07-14. يجب تثبيت نسخة محددة وإعادة فحص التوافق قبل تجربة.
- تصلح كمرشح transport إذا أثبتت اختبارات latency/loss/reorder وUnity compatibility حاجتنا لها، لا كاختيار افتراضي.

### 3.8 مشروع RPG MMO .NET 10 — مرجع تكامل end-to-end لا مصدر نسخ

المصدر: Cuvara/rpg-mmo-server.

- يعرض تركيباً عملياً متعدد الخدمات: Unity client، gateway، C# .NET 10 authoritative game server، Nakama لخدمات الحسابات/الاقتصاد/الاجتماعيات، Redis، PostgreSQL، Docker وAgones.
- يشرح فصل gateway عن اتصال اللعب المباشر، واستخدام join token، وإرسال client intent واستقبال server snapshots.
- يحتوي بحسب README على smoke flow واختبارات تكامل ومقاييس مؤرخة ذاتياً؛ يجب إعادة تشغيلها وفحص scripts/workflows قبل اعتبارها دليلاً مستقلاً.
- يصرح README بأن الترخيص Private / all rights reserved؛ لذلك هو مرجع معماري/اختباري فقط، وليس مصدراً لإعادة استخدام الكود أو نسخه إلى CostOfStaying.

## 4. معايير المقارنة المطلوبة في spike

| المعيار | الاختبار المطلوب | معيار النجاح |
|---|---|---|
| Match ownership | 2+ clients يرسلون أوامر متزامنة | لا يحدث mutation متوازٍ أو ترتيب غير حتمي |
| Replay/idempotency | duplicate, delayed, reordered command | لا يتكرر الأثر؛ لا يُقبل sequence غير صالح |
| Reconnect | drop ثم resume ضمن/بعد المهلة | استعادة صحيحة أو رفض واضح؛ لا توريث صلاحيات قديمة |
| Backpressure | burst فوق queue capacity | رفض/تهدئة صريحة دون نمو غير محدود |
| Payload abuse | oversized frame/compressed payload | الرفض قبل allocation/deserialize المكلف |
| Fairness | spam من لاعب مقابل لاعب هادئ | لا يحتكر لاعب واحد كل موارد المباراة |
| Failure recovery | قتل host أثناء match | سلوك معروف: إنهاء آمن أو استعادة موثقة؛ لا ادعاء persistence غير موجود |
| Observability | تشغيل سيناريوهات معطوبة | correlation IDs ومقاييس queue/tick/auth/reconnect |
| Portability | تشغيل محلي ثم بيئة Linux | إعدادات قابلة للتكرار وعدم ربط Domain/Core بالمزود |
| Cost | أحجام CCU ومناطق فعلية | تكلفة شهرية قابلة للتفسير، لا تقدير تسويقي فقط |

لا تُحدد أرقام P95 أو CCU قبل تعريف السيناريو والبيئة؛ توضع الأرقام بعد baseline قابل للتكرار.

## 5. خطة تنفيذ متتابعة وبوابات خروج

### المرحلة A — إغلاق أساس Core الحالي
- مراجعة PR #23 ونتائج CI على SHA الدقيق؛ لا دمج تلقائي.
- مراجعة PR #24 لتصحيح تشغيل Core CI على stacked branches.
- إثبات single-writer في host integration، لا الاكتفاء بتعليق CoreComposition.
- اختبارات queue retirement وmulti-queue cleanup وsession lifecycle.
- PR #23 يعالج تنسيق Replay cleanup متعدد الطوابير؛ PR #24 يصحح pull_request branch filters، وكلاهما ما زال غير مدمج.
- نتيجة الخروج: كل check مطلوب أخضر على SHA الحالي، وCodex review مكتمل بلا findings غير محلولة.

### المرحلة B — عقد المضيف والـtransport
- إنشاء ADR يحدد Host boundary دون اختيار مزود نهائي.
- تصميم ingress الصحيح: frame limit → bounded decompression/deserialize → server-owned connection lookup للـrouting فقط → immutable envelope → per-match mailbox → داخل mailbox إعادة تحقق session/auth/roster → Core payload validation/admission/sequence/replay → dequeue revalidation → trusted handler.
- لا تنفذ Core authorization/admission من transport callbacks؛ هذه الخدمات تقرأ وتعدل shared state ويجب أن تكون داخل mailbox owner.
- credential verification يحدث في Host قبل Core `TryAuthenticate`؛ لا يعني ذلك السماح لـtransport callback بتغيير Core session state.
- cleanup لجلسة منفردة ينتظر أوامرها المعلقة فقط؛ لا يشترط أن يصبح queue المباراة كله فارغاً. queue retirement للمباراة كلها فقط عند teardown وبعد drain كامل.
- payload command immutable أو exclusive ownership بعد handoff؛ لا تعدّل بين validation وhandler.
- إضافة rate limits منفصلة للمصادقة والاتصال والجلسة والأمر.
- إضافة Pending-session TTL وإغلاق/تنظيف الاتصالات stale.
- إضافة global caps للمباريات والجلسات والاتصالات والأوامر المعلقة.
- إثبات أن كل timestamps وdistance/positions/actor identity مصدرها الخادم.

### المرحلة C — lifecycle والاستعادة
- قرار مالك D-R3: reconnect، multi-session، وما يحدث للتصويت/المباراة عند الانقطاع.
- تصميم reconnect lease/token، مع فصل transient disconnect عن final leave.
- تنفيذ detach/cleanup داخل mailbox؛ per-session Replay reset بعد drain الخاص بالجلسة، دون حجز cleanup بسبب نشاط بقية اللاعبين.
- اختبارات race بين disconnect/reconnect/cleanup، منع replay من جلسة سابقة، ومنع connection ID reuse.
- قرار D-04/F-003 للاحتفاظ وidempotency قبل حذف أو تقليم أي سجل.

### المرحلة D — prototype وقياس
- أول prototype: mailbox bounded single-consumer + registry يفرض key ownership وmaximum active matches؛ التنفيذ الأولي موجود في PR #28 (غير مدمج) ويغطي 10 اختبارات.
- استكمال Host executable/loop وCoreComposition wiring؛ الـmailbox primitive وحده ليس Dedicated Server ولا transport.
- اختبارات integration عبر loopback ثم network fault injection.
- قياس tick P50/P95، queue depth، allocations، CPU/RAM، reconnect success، payload throughput.
- إضافة load scenarios تدريجياً وتسجيل SHA/build/host configuration لكل نتيجة.

### المرحلة E — مقارنة اختيار التكنولوجيا
- مقارنة custom .NET host، Nakama، Colyseus، وOrleans فقط وفق نفس السيناريوهات.
- Agones/Open Match خيار لاحق فقط إذا أثبتت fleet allocation حاجة تشغيلية.
- تسجيل القرار في ADR مع license, operational burden, migration/export, data residency, cost, rollback.
- لا اعتماد لمزود قبل موافقة المالك.

### المرحلة F — بوابة Alpha
- خادم authoritative قابل للنشر، transport موثق، auth حقيقي، reconnect policy، resource budgets، telemetry، backups/recovery policy، security review، واختبارات حمل/فشل.
- لا تُعد محاكاة Python أو اختبارات وحدات Domain دليلاً على تشغيل multiplayer end-to-end.
- لا تبدأ جلسات بشرية قبل استكمال الموافقات والخصوصية وآليات الانسحاب والحذف الواردة في D7/D8.

## 6. المواقع والمجتمعات المتخصصة

هذه مصادر للبحث والنقاش، وليست أدلة اعتماد أو بدائل للمواصفات الرسمية:

- GameDev.net — منتدى [Networking and Multiplayer](https://gamedev.net/forums/forum/8-networking-and-multiplayer/): نقاشات مباشرة حول matchmaking، scheduling، server load، ticks، snapshot deltas، transport وclock synchronization. أظهرت لقطة البحث قرابة 9,900 موضوع و65,000 مشاركة؛ الأرقام متغيرة وليست مقياس جودة.
- GameDev.net Guild [Networking & Multiplayer](https://gamedev.net/guilds/networking/): مجتمع متخصص أصغر (21 عضواً في لقطة البحث) مفيد للأسئلة المركزة وتبادل الموارد، وليس بديلاً عن مراجعة المصدر والاختبار.
- Multiplayer Networking Resources — فهرس مشاريع ومكتبات ومراجع متعددة اللغات.
- OWASP Game Security Framework — إطار أمني متخصص لألعاب online، authoritative server، network security، game logic/input validation، anti-cheat، privacy. حالته المعلنة Incubator / public review ونسخته v0.5.1؛ استخدمه كقائمة تحقق مرجعية قابلة للتحديث، لا كمعيار امتثال نهائي أو شهادة.
- GitHub issue trackers للمشاريع المرجعية (Nakama, Colyseus, Agones, Orleans): تستخدم لمراجعة حالات الحافة والإصدارات، مع التحقق من الإصلاحات في المصدر/الإصدارات لا اعتماد إجابات النقاش وحدها.

## 7. مصادر أصلية ومراجع

1. OWASP Game Security Framework: https://owasp.org/projects/gamesec-framework
2. OWASP GameSec — Authoritative Server Design: https://owasp.github.io/www-project-gamesec-framework/OGSF.html
3. Nakama Authoritative Multiplayer: https://heroiclabs.com/docs/nakama/concepts/multiplayer/authoritative/
4. Nakama Matchmaker: https://heroiclabs.com/docs/nakama/concepts/multiplayer/matchmaker/
5. Colyseus documentation: https://docs.colyseus.io/
6. Colyseus reconnection: https://docs.colyseus.io/room/reconnection
7. Colyseus scalability: https://docs.colyseus.io/scalability
8. Agones scheduling/autoscaling: https://performance.agones.dev/site/docs/advanced/scheduling-and-autoscaling/
9. .NET Orleans scheduling: https://learn.microsoft.com/en-us/dotnet/orleans/implementation/scheduler
10. GameDev.net forums: https://gamedev.net/forums/
11. GameDev.net Networking and Multiplayer forum: https://gamedev.net/forums/forum/8-networking-and-multiplayer/
12. GameDev.net guilds: https://gamedev.net/guilds/
13. Multiplayer Networking Resources: https://github.com/Anamikeya/Multiplayer-Networking-Resources
14. .NET game networking resource index: https://github.com/flyhex/Game-Networking-Resources
15. Colyseus source: https://github.com/colyseus/colyseus
16. SetNet source (MIT; candidate only): https://github.com/Povstalez/SetNet
17. Riptide Networking source (MIT): https://github.com/RiptideNetworking/Riptide
18. Riptide releases: https://github.com/RiptideNetworking/Riptide/releases
19. Cuvara RPG MMO .NET 10 architecture reference (private license; do not copy): https://github.com/Cuvara/rpg-mmo-server
20. Microsoft .NET Channels bounded queues/backpressure: https://learn.microsoft.com/en-us/dotnet/core/extensions/channels
21. GameDev.net Networking and Multiplayer forum: https://gamedev.net/forums/forum/8-networking-and-multiplayer/
22. GameDev.net Networking & Multiplayer guild: https://gamedev.net/guilds/networking/
23. Agones official Fleet scheduling/autoscaling: https://www.agones.dev/site/docs/advanced/scheduling-and-autoscaling/
24. Nakama Matchmaker ticket lifecycle: https://heroiclabs.com/docs/nakama/concepts/multiplayer/matchmaker/
25. OWASP GameSec project status and public-review phase: https://owasp.github.io/www-project-gamesec-framework/info.html

## 8. ما لم يتم فعله بعد

- لم يتم اعتماد أي framework أو cloud provider أو transport.
- لم يتم إنشاء خادم تشغيل أو Unity project.
- لم تُنفذ rate limiting أو authentication integration أو pending TTL أو global resource caps.
- لم تُحذف أي سجلات أو تُغيّر replay/retention semantics.
- لم يُجر benchmark حي أو اختبار شبكة حقيقي.
- لا تمثل هذه الوثيقة دليلاً على اجتياز Alpha.

**النتيجة:** أفضل خطوة تقنية تالية هي Host prototype .NET محدود مع match mailbox واختبارات ingress/reconnect/backpressure، ثم مقارنة البدائل على قياس فعلي. أما إدخال framework شامل الآن فسيكون قراراً سابقاً لأوانه.
