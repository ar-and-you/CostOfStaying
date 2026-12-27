# تدقيق الاعتماديات وسلسلة التوريد والتراخيص — 2026-12-22

**الحالة:** تدقيق مستندي مباشر لملفات `main` في SHA `724f5820e0a155d1b05cab5cdbd657ceb975f09c` مع مراجعة مصادر خارجية بتاريخ 2026-12-22. لا يمثل فحصاً تنفيذياً محلياً أو رأياً قانونياً.
**الهدف:** معرفة ما يستخدمه المشروع فعلياً قبل إضافة أي مكتبة أو خدمة أو أصل.
**القيود:** Free-first، Android أولاً، 3D، التطوير من هاتف Android، لا خدمات مدفوعة دون موافقة.

## 1. ملخص القرار

1. **لا توجد حاجة حالية لإضافة NuGet أو Python package إلى Domain/Core/Host/Server.Runtime.** ملفات المشاريع المفحوصة لا تحتوي PackageReference؛ الارتباطات داخل الحل هي ProjectReference.
2. تبعيات الاختبار محدودة ومثبتة مركزياً في `Directory.Packages.props`.
3. Python manifest لا يعلن مكتبات runtime؛ Ruff مضبوط في `pyproject.toml`.
4. لا يوجد Unity project قابل للبناء حتى الآن، ولذلك لا يمكن تثبيت أو اعتماد حزم Unity أو networking.
5. **هناك مانع قانوني/ملكية يحتاج مراجعة بشرية عاجلة:** ملف `LICENSE` الحالي يمنح MIT صراحةً. تحويل المستودع إلى Private لاحقاً لا يسحب بأثر رجعي حقوق النسخ التي مُنحت بالفعل بموجب MIT. لا تغيّر الترخيص أو تصف الملكية بأنها حصرية قبل مراجعة محامٍ مختص بالبرمجيات وحقوق المؤلف.
6. **ترخيص FishNet Free Core الحالي هو Apache License 2.0 بحسب `LICENSE.md` upstream الذي تمت مراجعته في 2026-12-27.** الادعاء السابق بوجود قيد منافسة في هذا الملف أصبح قديماً وغير صحيح لوصف النسخة الحالية. `LICENSE.Pro.md` منفصل ولا يصف النواة المجانية. لا يعني ذلك اعتماد FishNet تقنياً أو اكتمال مراجعة كل إصدار وإشعارات الطرف الثالث والتبعيات؛ يبقى مرشحاً يحتاج spike ومراجعة الإصدار المحدد.
7. لا تضاف أدوات أو Workflows جديدة حالياً؛ يوجد بالفعل جرد اعتماديات مجدول أسبوعياً و16 workflow.

### 1.1 حالة المستودع وDependency Review — تصحيح تحقق 2026-12-26

أعاد GitHub Repository API في التحقق الحالي `private=false` و`visibility=public`، والفرع الافتراضي هو `main`. لذلك فإن العبارة السابقة في هذه الوثيقة التي وصفت المستودع بأنه Private كانت غير صحيحة عند التحقق الحالي، ويجب التعامل معها كلقطة تاريخية غير صالحة لوصف الحالة الراهنة.

فشل تشغيل `Dependency Review` السابق على PR #191 برسالة `403 Forbidden` من Dependency Review REST API. هذا رفض وصول إلى خدمة المراجعة، وليس دليلاً على وجود ثغرة في dependency. وبما أن المستودع Public حالياً، يجب أن يعمل شرط الوظيفة `!github.event.repository.private` في `.github/workflows/security-research.yml` على أحداث pull_request. في 2026-12-27 نجح job `Dependency Review` على PR #202 عند الرأس الدقيق `cb400315b1095da546cb7b8fe8630c18a7467c33` ضمن workflow run `52132635610`. هذا يثبت نجاح الفحص لهذا الـPR/SHA فقط، ولا يثبت تلقائياً حالة فروع أخرى أو تشغيلات لاحقة.

الـworkflow يتخطى الوظيفة فقط عندما يكون المستودع Private ولا تكون `ENABLE_PRIVATE_DEPENDENCY_REVIEW=true`. لا يُعامل التخطي كفحص ناجح ولا كدليل على خلو الاعتماديات من الثغرات. كان `Dependency Review Availability` متخطياً في التشغيل نفسه لأن المستودع عام، بينما نجح job الفحص الفعلي. يجب ربط نتيجة أي تشغيل لاحق برأس PR/SHA محدد قبل وصفه بأنه PASSED.

مصادر GitHub الرسمية:
- <https://docs.github.com/en/code-security/concepts/supply-chain-security/dependency-review>
- <https://github.com/actions/dependency-review-action>

## 2. خط الأساس المثبت من ملفات المشروع

| المنطقة | دليل الملف | ما هو مثبت | النتيجة |
|---|---|---|---|
| SDK | `global.json` | .NET SDK `10.0.100`, rollForward `latestFeature` | مثبت |
| Domain | `src/CostOfStaying.Domain/*.csproj` | `netstandard2.1`, C# 9، nullable؛ لا PackageReference | لا حزم NuGet مباشرة |
| Core | `src/CostOfStaying.Core/*.csproj` | `netstandard2.1`, C# 9، warnings as errors؛ لا PackageReference | لا حزم NuGet مباشرة |
| Host | `src/CostOfStaying.Host/*.csproj` | `net10.0`, C# 12؛ ProjectReference إلى Core/Domain/Server.Runtime | لا حزم NuGet مباشرة |
| Server.Runtime | `src/CostOfStaying.Server.Runtime/*.csproj` | `net10.0`, C# 12؛ لا PackageReference | لا حزم NuGet مباشرة |
| Test projects | أربعة ملفات `*.Tests.csproj` | NUnit/Test SDK/Adapter، وcoverlet في Domain tests | تبعيات اختبار فقط |
| NuGet versions | `Directory.Packages.props` | Central Package Management + Transitive Pinning | مصدر مركزي واحد |
| Python | `pyproject.toml` | Python >=3.12، Ruff target py312؛ لا project dependencies معلنة | مكتبات runtime غير معلنة |
| Unity | `prototypes/CostOfStaying.UnityPrototype` | مجلد Assets/README فقط؛ لا manifest ولا ProjectVersion | ليس Unity project قابلاً للبناء |
| GitHub Actions | `.github/workflows` | 16 ملف YAML متعقباً | لا تضف workflow مكرر |

**تحديث إصدار SDK — 2026-12-27:** `global.json` يحدد `10.0.100` مع `rollForward: latestFeature`؛ هذه عتبة دنيا تسمح بأحدث feature band/patch متاح من .NET 10، وليست تثبيتاً صارماً على `10.0.100`. أحدث إصدار موثق في 2026-12-08 هو .NET 10 SDK `10.0.405` مع runtime patch `10.0.16`. يظل .NET 10 خط LTS مدعوماً حتى 2028-11-14. لا نزعم أن كل بيئة CI استخدمت الإصدار الأحدث ما لم يظهر ذلك في سجل بيئة التشغيل. المصادر: <https://dotnet.microsoft.com/en-us/download/dotnet/10.0> و<https://dotnet.microsoft.com/en-us/platform/support/policy> و<https://learn.microsoft.com/en-us/dotnet/core/tools/global-json>.

### 2.1 إصدارات NuGet المعلنة

| الحزمة | الإصدار | الاستخدام الظاهر | توصية |
|---|---:|---|---|
| Microsoft.NET.Test.Sdk | 18.13.0 | تشغيل مشاريع الاختبار | KEEP |
| NUnit | 5.0.0 | إطار الاختبار | KEEP |
| NUnit3TestAdapter | 6.4.0 | ربط NUnit بـdotnet test | KEEP |
| coverlet.collector | 10.1.1 | جمع تغطية Domain tests | KEEP؛ راجع سبب عدم ظهوره في بقية مشاريع الاختبار قبل توحيده |

لا يعني وجود حزمة في central props أنها مستخدمة في كل مشروع. لا تضف حزمة إلى مشروع إنتاجي دون الحاجة واختبارها.

### 2.2 Python وNode

- `pyproject.toml` يعلن الاسم والإصدار وPython requirement وإعداد Ruff فقط؛ لا توجد `[project.dependencies]` أو `[project.optional-dependencies]`.
- أداة `tools/dependency_inventory.sh` تبحث عن `requirements*.txt` و`pyproject.toml` وPipfile وpoetry.lock، كما تبحث عن package.json وnpm/pnpm/yarn lockfiles.
- لا توجد في root manifest Node ظاهرة ضمن الجرد الأولي؛ يجب أن يبقى فحص script الآلي هو مصدر إعادة التحقق بعد أي تغيير.
- لا يثبت غياب lockfile من فحص ملفات منتقاة غيابه من كل شجرة؛ تقرير workflow الآلي يظل مطلوباً قبل SBOM كامل.

### 2.3 أدوات CI المثبتة (ليست اعتماديات تطبيق)

| الأداة | الإصدار المثبت في workflow | الموضع |
|---|---:|---|
| defusedxml | 0.7.1 | `.github/workflows/ci.yml` |
| Ruff | 0.17.6 | `.github/workflows/python-quality.yml` |
| Go | 1.26.0 | `.github/workflows/ci.yml` لتثبيت actionlint |
| actionlint | 1.7.12 | يُثبت عبر `go install` في `ci.yml` |
| uv | 0.13.10 | `ci.yml` مع checksum وrequire-checksums |
| zizmor | 1.33.1 | `ci.yml` عبر `uvx` |
| Gitleaks | 8.30.1 | `security-hardening.yml` مع SHA-256 مثبت |

هذه أدوات تطوير/CI وليست dependencies داخل assemblies. تُحدّث عبر مراجعة مستقلة، مع إبقاء Action references مثبتة إلى full commit SHAs وفق اختبارات workflow hygiene.

## 3. أتمتة الجرد الموجودة بالفعل

الملف `.github/workflows/dependency-inventory.yml` يشغّل `tools/dependency_inventory.sh` عند الطلب وكل يوم اثنين وفق cron `07 4 * * 1`، ويحمّل artifact لمدة 30 يوماً.

الأداة تقرأ:
- .NET SDK والمشاريع والحزم المباشرة والمتعدية والمتقادمة إذا كان dotnet متاحاً.
- Python manifests وpip packages.
- Node manifests وnpm/pnpm packages.
- GitHub Actions SHA pins وآخر release tags عندما يتوفر gh/token.
- أدوات git/dotnet/python/ruff/node/zizmor.
- الفروع والوسوم.

**حدودها:** script read-only من حيث manifests؛ لكنه ينفذ `git fetch --all --tags --prune` افتراضياً في بيئة التشغيل. لا يغيّر إصدارات الحزم ولا ينشئ PR بنفسه. لا نستبدله أو نكرره قبل مراجعة ناتج الـartifact الحي. لم يُنفذ هذا script من هذه الجلسة، ولم يتم استرجاع artifact حديث له؛ لذلك لا نسجل آخر إصدارات الحزم أو Actions على أنها verified.

## 4. مراجعة تراخيص المشروع — P0

### 4.1 رخصة المستودع الحالي

ملف الجذر `LICENSE` هو MIT ويمنح أي شخص يحصل على نسخة من البرنامج حقوق الاستخدام والنسخ والتعديل والدمج والنشر والتوزيع والترخيص الفرعي والبيع، بشرط حفظ إشعار حقوق النشر والرخصة.

هذا يتعارض مع افتراض أن جعل المستودع Private مستقبلاً يجعل كل الكود السابق حصرياً. النسخ التي حصل عليها الآخرون حين كان المستودع عاماً وفق MIT قد تستمر حقوق استخدامها وفق شروط الرخصة. هذه ليست مسألة يستطيع CI حلها.

**إجراء لازم قبل وصف المنتج بأنه مغلق المصدر أو حصري:**
1. حفظ نسخة مؤرخة من LICENSE الحالي وسجل commits/PRs.
2. مراجعة محامٍ مختص بالبرمجيات وحقوق المؤلف في الولايات القضائية ذات الصلة.
3. حصر الملفات/المساهمات التي يملك المشروع حق إعادة ترخيصها؛ مساهمات الغير قد تمنع تغيير الترخيص دون موافقات.
4. تحديد ما إذا كان الحل الصحيح هو استمرار MIT للنسخ السابقة، أو إصدار مستقبلي مستقل بترخيص جديد للملفات التي يملكها المالك فقط، دون ادعاء إسقاط حقوق سابقة.
5. لا يغير هذا PR ملف LICENSE ولا يطلب تغييراً قانونياً.

### 4.2 FishNet — تصحيح نتيجة مراجعة الترخيص بتاريخ 2026-12-26

- التحقق من سجل مستودع FirstGearGames يثبت أن `LICENSE.md` تغيّر في commit `9de55ee581bffffa08ae91f378b9bc0b08d518d8` بتاريخ 2026-12-10 إلى Apache License 2.0.
- لذلك فإن وصف `LICENSE.md` الحالي بأنه ترخيص خاص يتضمن قيداً على منتجات الشبكات المنافسة، كما ورد في المسودة السابقة، غير صحيح وفق الملف الحالي الذي تمت مراجعته.
- `LICENSE.Pro.md` ملف منفصل خاص بترخيص Pro؛ لا يجوز استخدامه لوصف ترخيص النواة المجانية أو افتراض أن ميزات Pro جزء منها.
- النتيجة المصححة: **LICENSE REVIEW — Apache-2.0 ظاهر في LICENSE.md الحالي؛ لا يوجد LEGAL HOLD استناداً إلى نص القيد القديم**. هذا لا يمثل اعتماداً تقنياً لـFishNet ولا رأياً قانونياً شاملاً؛ ما زال يلزم فحص إصدار محدد، إشعارات الطرف الثالث، التبعيات، وشروط توزيع Pro إذا استُخدمت.

مصادر:
- <https://github.com/FirstGearGames/FishNet/commit/9de55ee581bffffa08ae91f378b9bc0b08d518d8>
- <https://github.com/FirstGearGames/FishNet/blob/main/LICENSE.md>
- <https://github.com/FirstGearGames/FishNet/blob/main/LICENSE.Pro.md>

### 4.3 Mirror

- ملف Mirror LICENSE المنشور هو MIT.
- الترخيص permissive ويطلب حفظ إشعار الحقوق والرخصة.
- هذا يجعل Mirror مرشحاً أقل تعقيداً من ناحية الترخيص مقارنة بنص FishNet الحالي، لكنه لا يثبت ملاءمته التقنية أو أن كل transport/third-party notice يحمل الترخيص نفسه.
- النتيجة: **TECHNICAL CANDIDATE — لا اعتماد قبل spike ومراجعة THIRD-PARTY notices للإصدار المحدد**.

مصادر:
- <https://github.com/MirrorNetworking/Mirror/blob/master/LICENSE>
- <https://github.com/MirrorNetworking/Mirror>
- <https://mirror-networking.gitbook.io/docs/>

### 4.4 Unity Netcode for GameObjects

- NGO package compatibility tied to Editor version.
- NGO 3.0.0 requires Unity 6.7 or later and introduces Netcode for Entities as a hard dependency; this is a material dependency-tree change.
- Unity's released package index lists NGO 3.3.1 for Editor 6000.7.
- For Unity 6.6 and below, the official Unity Discussions announcement says remain on NGO 2.x.
- Therefore لا نخلط NGO 2.x و3.x ولا نثبت version قبل تثبيت Editor.

مصادر:
- <https://docs.unity.com/en-us/engine/6000.7/manual/packages-list/packages-all/pack-safe/com-unity-netcode-gameobjects>
- <https://discussions.unity.com/t/netcode-for-gameobjects-3-0-0-is-now-available/1736792>
- <https://docs.unity.com/en-us/engine/6000.7/manual/upgrade-guides/upgrade-guide-unity67>

### 4.5 Unity Editor

- Unity 6.7 LTS أُعلن في 9 ديسمبر 2026، وهو أحدث LTS في تاريخ هذا التدقيق.
- Unity 6.3 LTS ما زال مدعوماً حتى ديسمبر 2027.
- سياسة Unity تصف LTS بأنه خيار مناسب للإنتاج الحي أو عند تثبيت نسخة الإنتاج.
- لا يوجد جهاز تطوير مكتبي للمستخدم حالياً، ولا Unity project كامل؛ لذا نؤجل تثبيت Editor/Packages حتى توفر بيئة بناء فعلية أو عامل بناء مناسب.
- Unity Personal مجانية ضمن أهلية أقل من 200,000 دولار إيرادات وتمويل خلال آخر 12 شهراً؛ يجب التحقق من أهلية المالك وقت التسجيل.

مصادر:
- <https://unity.com/releases/unity-6/support>
- <https://unity.com/blog/unity-6.7-lts-is-now-available>
- <https://unity.com/products/unity-personal>

## 5. Backend

Nakama مشروع Apache-2.0، ويقدم embedded runtime لشفرة server-side باستخدام JavaScript bundles وGo plugins وLua modules. لا يوجد runtime C#/.NET عام مباشر لتشغيل Domain الحالية كـplugin.

النتيجة:
- لا تنقل Domain إلى Nakama.
- لا تعتمد Nakama الآن؛ لا يوجد قرار بشأن auth/matchmaking/storage أو ميزانية تشغيل.
- إذا عاد الخيار لاحقاً، اختبره كخدمات هوية/مطابقة/Presence مع بقاء Domain authority داخل Host مستقل، واحتسب تكلفة الخادم وPostgreSQL والنسخ الاحتياطي والمراقبة.

مصادر:
- <https://heroiclabs.com/docs/nakama/server-framework/introduction/>
- <https://github.com/heroiclabs/nakama/blob/master/LICENSE>
- <https://github.com/heroiclabs/nakama>

## 6. تكلفة GitHub Actions عند تحويل المستودع إلى Private

GitHub توضح أن standard runners مجانية للمستودعات العامة، بينما المستودعات الخاصة تعتمد على الحصة الشهرية المضمنة بحسب الخطة والتخزين، وقد تُحتسب الزيادة. لا نضع أرقاماً ثابتة في هذا السجل لأن الحدود مرتبطة بالخطة والسياسات وتتغير.

المصدر الرسمي: <https://docs.github.com/en/actions/concepts/billing-and-usage>

قبل تحويل المستودع إلى Private:
- راجع خطة الحساب وحدود Actions المتاحة.
- راجع صلاحيات Dependabot وCodeQL/Code Scanning والـsecrets.
- افحص أي اعتماد على artifacts عامة أو external automation.
- لا تُعطل checks الإلزامية لتوفير الدقائق دون تقييم أثر الجودة.

## 7. سجل قرار المرشحين

| الخيار | الوظيفة | الرخصة/التكلفة المرصودة | المخاطر | القرار |
|---|---|---|---|---|
| Mirror | Unity networking | MIT؛ لا رسوم CCU من المكتبة | يلزم اختبار server authority وAndroid وtransport | SPIKE CANDIDATE |
| FishNet | Unity networking | LICENSE.md مخصص مع قيد منافسة؛ Pro منفصل | تفسير قانوني وشروط توزيع | LEGAL HOLD |
| NGO | Unity networking | حزمة Unity؛ تعتمد على Editor | 3.x يتطلب 6.7+ وEntities dependency | COMPATIBILITY SPIKE |
| LiteNetLib | UDP transport | MIT | يتطلب تنفيذ protocol/session/replication | SECONDARY |
| Nakama | Backend services | Apache-2.0؛ الاستضافة ليست مجانية تلقائياً | لا يشغّل Domain C# مباشرة | DEFER |
| Unity 6.7 LTS | Engine | Personal مجانية وفق أهلية | لا يوجد جهاز Editor/Build الآن | LEADING ENGINE CANDIDATE |
| Unity 6.3 LTS | Engine | Personal مجانية وفق أهلية | LTS أقدم لكنه مدعوم حتى Dec 2027 | FALLBACK IF COMPATIBILITY REQUIRES |

## 8. مراجعة مجتمعات المتخصصين

مصادر المجتمع مفيدة لاكتشاف المشاكل والأنماط، وليست بديلاً عن الكود والرخصة والتجارب:
- Unity Discussions — إعلانات NGO وتوافق الإصدارات: <https://discussions.unity.com/c/multiplayer-networking/80>
- FishNet Docs/Community: <https://fish-networking.gitbook.io/docs/>
- Mirror GitHub Issues/Discussions: <https://github.com/MirrorNetworking/Mirror>
- Reddit Unity3D — آراء وتجارب مطورين؛ تعامل معها كخبرة فردية غير مضمونة: <https://www.reddit.com/r/Unity3D/>
- Nakama Community/Docs: <https://heroiclabs.com/docs/>

في مراجعة مجتمع حديثة حول لعبة تعاونية صغيرة، ظهرت آراء تفضل FishNet، وأخرى ترى أن NGO+Relay أسرع للنموذج الأولي؛ هذه الآراء لا تقيس مشروع CostOfStaying ولا تحسم الاختيار. يلزم benchmark موحد.

## 9. ما تم وما لم يتم

**تم في هذا التدقيق:** قراءة ملفات manifest وcsproj المركزية ومشاريع الاختبار وملف LICENSE وworkflow الجرد؛ مراجعة صفحات الترخيص والتوافق الرسمية وصفحات نقاش المتخصصين.

**لم يتم:** تشغيل `dotnet restore/build/test` أو Ruff محلياً، تشغيل dependency inventory script، تنزيل artifacts، توليد SBOM، تشغيل Unity Editor، بناء Android، استشارة محامٍ، أو التعاقد مع مهندس خارجي.

## 10. مراجع المصدر

- ملفات المشروع: `Directory.Packages.props`, `global.json`, `pyproject.toml`, `src/**/**/*.csproj`, `tests/**/**/*.csproj`, `.github/workflows/dependency-inventory.yml`, `tools/dependency_inventory.sh`, `LICENSE`.
- Mirror MIT: <https://github.com/MirrorNetworking/Mirror/blob/master/LICENSE>
- FishNet license: <https://github.com/FirstGearGames/FishNet/blob/main/LICENSE.md>
- Unity NGO compatibility: <https://docs.unity.com/en-us/engine/6000.7/manual/packages-list/packages-all/pack-safe/com-unity-netcode-gameobjects>
- Unity LTS support: <https://unity.com/releases/unity-6/support>
- GitHub Actions billing: <https://docs.github.com/en/actions/concepts/billing-and-usage>
- Nakama runtime: <https://heroiclabs.com/docs/nakama/server-framework/introduction/>

## 11. سجل التغييرات

- 2026-12-22: جرد ملفات المشروع الفعلية؛ توثيق حزم الاختبار الأربع؛ إبراز MIT للمستودع وFishNet license custom restriction؛ لا تغييرات في manifests أو dependencies.
