# تقرير البحث المقارن وخطة التنفيذ لمشروع CostOfStaying

## النتيجة العملية

المشروع يملك أساسًا مناسبًا للتوسع: منطق `Domain` و`Core` منفصل عن محرك اللعبة، اختبارات NUnit، أدوات Python للمحاكاة وplaytest، وطبقة GitHub Actions تشمل الاختبارات وRuff وGitleaks وCodeQL وDependency Review وDependabot. البحث لا يبرر إدخال Unity أو Nakama أو خادم خارجي إلى الكود الآن؛ الأفضل تثبيت عقد المجال، حتمية المحاكاة، واختبارات حدود الثقة قبل اختيار طبقة النقل أو مزود التشغيل.

أضيف في هذه الدورة تحسين supply-chain منخفض المخاطر إلى Workflow الإصدار: توقيع provenance للحزمة النهائية عبر GitHub Artifact Attestations. أما مراحل الشبكات ومحرك Unity فتظل مراحل لاحقة مرتبطة بقرار المنتج وباختبار نموذج أولي.

## الأدلة والمشاريع المقارنة

### خوادم الألعاب والمنصات

- [PlayFab Custom Game Server](https://github.com/PlayFab/PlayFabGameServer) يوضح نمط خادم Unity headless authoritative مع إدارة الاتصال والانفصال، قراءة معاملات سطر الأوامر، تسجيل الأحداث، والتشغيل المحلي. أهم درس للمشروع هو فصل startup/configuration عن وحدات منطق اللعبة بدل وضع كل شيء في نقطة دخول واحدة.
- [Nakama](https://github.com/heroiclabs/nakama) يقدم خادمًا مفتوح المصدر متعدد اللاعبين مع matchmaking وstorage وparties وleaderboards وواجهات .NET/Unity، ويستخدم Docker واختبارات تكامل مع قاعدة بيانات. هذا يجعله خيارًا معماريًا لاحقًا، وليس اعتمادًا مناسبًا قبل تحديد الحاجة إلى backend دائم.
- [FishNet Documentation](https://github.com/FirstGearGames/FishNet-Documentation) يصف تصميمًا server-authoritative مع dedicated servers، وإتاحة host mode للتطوير، ونموذج دعم إصدارات يحاول تقليل كسر API. الدرس القابل للتطبيق الآن هو تعريف حدود server/client في العقود والاختبارات؛ لا يعني ذلك إضافة FishNet قبل وجود عميل Unity.
- [Mirror](https://github.com/MirrorNetworking/Mirror) يذكر interest management، spatial hashing، distance checking، latency simulation، snapshot interpolation، وserver/client authority على مستوى المكونات. هذه أفكار مهمة لمرحلة التزامن لاحقًا، لكن المشروع الحالي ما زال في طبقة domain/core ولا يملك world transport أو physics adapter.

### Unity والـNetworking

الوثائق الرسمية لـ[Unity Netcode](https://docs.unity.com/en-us/multiplayer/netcode/netcode) تميز بين Unity Netcode المبني على DOTS للألعاب الكبيرة عالية الأداء، وNetcode for GameObjects للألعاب الأصغر أو المشاريع القائمة على GameObjects. كما تصف الحلول server-authoritative وclient prediction. القرار الصحيح لمشروع CostOfStaying هو تأجيل الاختيار حتى تثبيت حجم الجلسة، نموذج الـtick، ونوع العميل.

### الحالة الخاصة لكل لاعب

نقاش [GameDev على Reddit حول authoritative server وworld states المختلفة](https://www.reddit.com/r/gamedev/comments/wvd88d/multiplayer_architecture_for_authoritative_server/) يطرح مشكلة العناصر التي تختفي للاعب دون غيره. الحلول العملية المتكررة هي تخزين state المشترك مرة واحدة مع projection أو flags لكل لاعب، وعدم نسخ الكيانات كاملة بلا حاجة، مع الانتباه إلى collision وvisibility. يطابق ذلك احتياجًا محتملًا في أنظمة CostOfStaying: يجب تعريف `public state` و`player-scoped state` على مستوى domain قبل ربطهما بالشبكة.

### CI والأمن وسلسلة التوريد

وثائق GitHub عن [CodeQL](https://docs.github.com/code-security/code-scanning/introduction-to-code-scanning/about-code-scanning-with-codeql) تميز بين Default setup وAdvanced setup. لا يجوز تشغيل التحليل المتقدم مع Default setup في المستودع نفسه؛ وهذا يفسر سبب إزالة CodeQL المكرر من `security-research.yml` والإبقاء على التحليل الرسمي العامل.

وثائق [Artifact Attestations](https://docs.github.com/en/actions/concepts/security/artifact-attestations) توضح أن provenance يربط artifact بالـworkflow والمستودع والـcommit وحدث التشغيل، وتوصي بتوقيع الإصدارات التي سيتنزلها المستخدمون، لا كل build اختبار. لذلك أضيف التوقيع إلى حزمة الإصدار فقط.

يوضح [Dependency Review Action](https://github.com/marketplace/actions/dependency-review) أنه يفحص تغييرات الاعتماديات في Pull Requests ويستطيع إيقاف PR عند vulnerabilities أو licenses غير مقبولة. الإعداد الموجود في المشروع يستخدم threshold `high` وتعليقًا في PR، وهو مناسب كبداية مع بقاء مراجعة التراخيص قرارًا مستقلًا.

## الفجوات ذات الأولوية

1. لا توجد بعد طبقة عميل/نقل أو عقد رسائل؛ لذلك لا يمكن تقييم Netcode أو FishNet أو Mirror بصدق داخل الكود الحالي.
2. توجد اختبارات قوية نسبيًا للـCore وDomain، لكن يلزم تحويل متطلبات الحتمية وidempotency ورفض الأوامر غير المصرح بها إلى اختبارات صريحة قابلة للتتبع.
3. توجد أدوات playtest ومحاكاة، لكن يلزم حفظ artifacts منظمة عند تشغيلها في CI حتى يمكن مقارنة النتائج بين commits.
4. توجد تقارير أمنية وجرد واعتماديات وDependabot، وأضيف الآن provenance للإصدارات. يبقى SBOM والتحقق المستقل من attestation مرحلة لاحقة بعد استقرار شكل artifact.
5. الاختيار بين Unity Netcode وFishNet وMirror وNakama يجب أن يعتمد على prototype يقيس session size وlatency وstate replication، لا على شهرة الأداة.

## مراحل التنفيذ بالترتيب

### المرحلة 1: الحماية والـbaseline — منفذة

- الحفاظ على `Domain` و`Core` مستقلين عن Unity والنقل.
- تثبيت Actions على SHAs، تشغيل Ruff وCodeQL وGitleaks وDependency Review، وتفعيل Dependabot.
- إضافة Workflows للجرد، التحديثات المعزولة، المصالحة، وحزمة الإصدار.
- إضافة provenance attestation لحزمة الإصدار النهائية.

شروط النجاح: لا أسرار في المستودع، لا force push، وكل تغيير يمر عبر PR وفحوصه.

### المرحلة 2: عقود الحالة والثقة

- تعريف أنواع منفصلة للحالة المشتركة والحالة الخاصة باللاعب إذا احتاج التصميم ذلك.
- إضافة اختبارات للأوامر المكررة، sequence numbers، authorization، replay، وفشل الاتصال.
- إضافة اختبارات property أو data-driven حول الانتقالات الأساسية بدل اختبار أمثلة قليلة فقط.

شروط النجاح: كل command غير صالح يُرفض دون تغيير الحالة، وإعادة نفس command لا تضاعف الأثر.

### المرحلة 3: حتمية المحاكاة والـplaytest

- تثبيت seed وclock وversion schema في أدوات Python والـCore.
- رفع نتائج parity وsmoke كـArtifacts في CI مع commit SHA وبيئة التشغيل.
- مقارنة snapshots بدل مقارنة نصوص عشوائية، وتحديد budget زمني للـsmoke.

شروط النجاح: نفس المدخلات تعطي snapshot متطابقًا، وأي اختلاف يظهر في تقرير قابل للتنزيل.

### المرحلة 4: prototype نقل واحد

- اختيار سيناريو صغير: جلسة محدودة، اتصال/انفصال، command admission، ومزامنة state.
- قياس latency، packet loss، reconnect، وعدد الرسائل والذاكرة.
- مقارنة Unity Netcode for GameObjects أو FishNet أو Mirror حسب نوع العميل، مع إبقاء Domain/Core خلف adapter.

شروط النجاح: قرار موثق بالأرقام، لا مجرد تفضيل، ولا إدخال dependency قبل نجاح prototype.

### المرحلة 5: backend وتشغيل دائم — مؤجلة

إذا احتاج المنتج matchmaking أو storage دائمًا أو chat أو leaderboards، يمكن تقييم Nakama أو backend مخصص. يجب أولًا تعريف retention والخصوصية ومصدر الحقيقة، ثم اختبار التكلفة والنسخ الاحتياطي والمراقبة.

شروط النجاح: threat model، مخطط بيانات، runbook للاستعادة، ومراقبة قابلة للتجربة قبل أي production deployment.

## ما نُفذ في هذه الدورة

- أُنشئ هذا التقرير داخل المستودع.
- أضيف provenance attestation إلى Workflow حزمة الإصدار باستخدام `actions/attest` المثبت على SHA.
- لا تُضاف Unity أو FishNet أو Mirror أو Nakama إلى dependencies الحالية.

## ما لم يُنفذ ولماذا

لم تُضف خدمة backend أو شبكة فعلية لأن المشروع لا يملك بعد عميلًا أو مواصفات نقل أو قرارًا بشأن session size والـtick والـlatency. ولم يُفرض SBOM جديد لأن شكل artifact الحالي source tarball، بينما توصي وثائق GitHub بتوقيع artifacts التي سيستهلكها المستخدمون وتحقق provenance، ويجب تصميم SBOM بما يطابق artifact النهائي.

## المراجع

- [1]: https://github.com/PlayFab/PlayFabGameServer "PlayFab Custom Game Server"
- [2]: https://github.com/heroiclabs/nakama "Nakama open-source game backend"
- [3]: https://github.com/FirstGearGames/FishNet-Documentation "FishNet Documentation"
- [4]: https://github.com/MirrorNetworking/Mirror "Mirror Networking"
- [5]: https://docs.unity.com/en-us/multiplayer/netcode/netcode "Unity netcode packages"
- [6]: https://www.reddit.com/r/gamedev/comments/wvd88d/multiplayer_architecture_for_authoritative_server/ "Authoritative server world states discussion"
- [7]: https://docs.github.com/code-security/code-scanning/introduction-to-code-scanning/about-code-scanning-with-codeql "CodeQL code scanning"
- [8]: https://docs.github.com/en/actions/concepts/security/artifact-attestations "GitHub artifact attestations"
- [9]: https://github.com/marketplace/actions/dependency-review "Dependency Review Action"
- [10]: https://github.com/actions/attest "actions/attest usage and permissions"
