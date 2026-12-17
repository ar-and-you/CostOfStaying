# مصالحة ملفات الأرشيف المرفوعة — 2026-12-07

**النطاق:** جميع حزم CostOfStaying المرفوعة إلى مكتبة المشروع في 2026-12-07.  
**قاعدة السلطة:** `main` هو المرجع الحي؛ الأرشيفات مصادر مرشحة وليست بدائل للمستودع.

## 1. جرد الحزم والبصمات

| الحزمة | SHA-256 | الجرد | القرار |
|---|---|---:|---|
| `CostOfStaying-prepared.zip` | `48df182a6daee6cdcf83612849585d6e3690d540db6d8d368f003c5f982de0db` | 473 ZIP entries | Snapshot قديم؛ لا bulk restore |
| `CostOfStaying-prepared (1).zip` | `4e47f8441c85d74d173976eddd7973c0afb5b93963cbf0f626237b26524dbda0` | 485 ZIP entries | نسخة أحدث جزئياً؛ لا bulk restore |
| `CostOfStaying-prepared (2).zip` | `72049658f7411df72f6179c733746326678ee4572b917388442fae80da6ab33c` | 490 ZIP entries | أحدث snapshot؛ لا bulk restore |
| `CostOfStaying-delta .zip` | `2334c3fefedb4e2a19160686e5ea8b36e57c679124b5ee54d13158708cd35e15` | 17 files | مطابق با نسختي delta أدناه |
| `CostOfStaying-delta (1).zip` | `2334c3fefedb4e2a19160686e5ea8b36e57c679124b5ee54d13158708cd35e15` | 17 files | نسخة مكررة byte-for-byte |
| `CostOfStaying-delta (2).zip` | `2334c3fefedb4e2a19160686e5ea8b36e57c679124b5ee54d13158708cd35e15` | 17 files | نسخة مكررة byte-for-byte |
| `CostOfStaying-parity-and-rip-delta.zip` | `4023027bc3fbc4df6e095ce913f7171d8ca0481ec02fed3f82c9a23381706f2b` | 11 files | مصدر للـparity/RIP بعد التصحيح |
| `CostOfStaying_NextPhases_Pack.zip` | `067a84f72a1dd368b7978d4af2ee18588536102fce054016290f961e34f93745` | 5 files | انتقاء محدود؛ استبعاد أدوات الدمج والنقل غير الآمن |

جميع ZIPs اجتازت فحص سلامة الأرشيف (CRC / `testzip`). احتوت حزم prepared على Git metadata وrefs تاريخية؛ لم تُرفع مجلدات `.git` أو استُخدمت كمرجع لتغيير تاريخ المستودع.

## 2. الملفات التي أُعيدت صياغتها/إعدادها للرفع

- parity runner لـ.NET 10 مع GUIDs ثابتة ومدخلات تشغيل صريحة.
- Python snapshot exporter مع خطوة افتراضية مشتقة من `tickHz` ومحاولة نقل عند أول حد زمني بعد 21 ثانية.
- Comparator صارم مع مقارنة إعدادات الطرفين، وفحص الحقول والأنواع والقيم finite، ورفض player IDs المكررة ومفاتيح JSON المكررة.
- عشرة اختبارات comparator، ومخطط output schema أكثر تحديداً؛ ويقارن الآن عدد الخطوات المنفذة والزمن الفعليين.
- تشغيل C# وPython والمقارن ضمن Domain/Python CI على commit واحد.
- Unity local prototype فقط، مع تحذير صريح بأنه ليس Unity project كاملاً ولا networking authority.
- ADR-107 مسودة تؤجل اختيار مزود الشبكة حتى تثبيت إصدار Unity وقياس الخيارات؛ ADR-105 مخصص لتغليف مجموعات Domain العامة.
- ملاحظات RIP وقوائم threat/supply-chain/privacy/staging بعد تصحيح حالة التنفيذ والبوابات.

## 3. ملفات لم تُرفع بسبب عيوب أو تعارضات

### Trusted Match Host / Multi-Match

**قرار الأرشيف وقت الفحص:** نسخة `TrustedMatchRuntime.cs` المؤرشفة اعتمدت `IMatchMembershipRegistry` غير المتاح حينها، واستدعت `MatchConfig.CreateValidatedSnapshot` الداخلي من Domain؛ لذلك لم تُرفع تلك النسخة ولا `MultiMatchRuntimeManager.cs` أو اختبارات المدير. كان رفض النسخة الأرشيفية صحيحاً، ولا يعني رفض تنفيذ Host لاحق.

**تحديث الحالة الحية — 2026-12-07:** حسم ADR-101 ملكية Domain/Core، ثم أُعيد تنفيذ `TrustedMatchRuntime` بصورة مستقلة ودُمج في PR #91. على `main` يوجد Host أولي يملك Domain.Match ويمرر AddPlayer/Start/Tick/Actor operations عبر bounded single-consumer mailbox. ما زال غير مكتمل: multi-match manager، session→actor authentication binding، typed gameplay handlers، immutable projection/revision، atomic mutation، reconnect، persistence/recovery، وproduction transport. لا تُستورد النسخة المؤرشفة أو تُعامل كدليل build.

### Unity network bridge

- `DomainBridge.cs` يستقبل `distanceMeters` من العميل ويستدعي Domain مباشرة من `MonoBehaviour.Update` وRPC handlers، خارج Host mailbox.
- مسار Start RPC لا يثبت تفويضاً كاملاً؛ وحذف mapping عند disconnect ليس lifecycle متكاملاً.
- لذلك لم تُرفع bridge أو asmdef الذي يفرض NGO؛ يبقى قرار D5b مفتوحاً.

### Multi-Match benchmark

- `MultiMatchLoadBenchmarkTests.cs` يرسل Tick لكل Runtime ثم ينتظر اكتماله قبل الانتقال للذي يليه؛ هذا ليس حمل concurrent حقيقياً ولا يثبت سعة عشر مباريات متزامنة.
- يلزم إطلاق أعمال متعددة قبل انتظارها، وتسجيل queue wait/handler latency/throughput والذاكرة، مع warm-up وrepeated samples.

### Next Phases pack

- لم يُشغّل أو يُرفع `MERGE_AND_CLEANUP.sh`: يحاول جعل PRs قديمة Ready ثم دمج #107/#108/#104/#100/#91 وحذف فروعها دون تحقق حديث؛ بعضها متباعد أو مغلق/مستبدل.
- لم يُرفع `security-supplemental.yml`: يحتوي على Actions بإشارات tags غير مثبتة على SHA، وتثبيت zizmor عبر pip غير محكم، وصلاحيات أمنية واسعة على مستوى workflow. يلزم دمج الوظائف المطلوبة ضمن hardening الحالي بعد مراجعة منفصلة.
- لم يُرفع `DeterministicInMemoryTransport.cs`: history/in-flight غير محدودين، ولا يوجد ACK/retention أو سياسة واضحة لتكرار/replay أو حدود payload/sequence. هو harness أولي وليس transport إنتاجياً.

### وثائق متداخلة أو غير دقيقة

- بروتوكول الاختبار البشري المرفق يتداخل مع `docs/quality/PLAYTEST_PLAN.md` و`docs/decisions/D8_HUMAN_PLAYTEST_PROTOCOL.md`؛ المرجع الحالي يفرض 10 جلسات صالحة وبوابات موافقة/حذف أشد، لذلك لم يُستبدل.
- قائمة الخصوصية الأصلية اقترحت 5–10 جلسات ومدة احتفاظ 30 يوماً دون سند من D7؛ أُعيدت صياغتها لتتبع D7/D8.
- Unity README الأصلي افترض NGO 2.x دون معرفة Editor version؛ ADR-105 يؤجل الاختيار ويشرح اختلاف خط 2.x/3.x.
- `GAMEPLAY_COMMAND_CATALOG` لم يُرفع كوثيقة مستقلة لتجنب تكرار F-001 قبل مراجعة كل دلالة API.
- ملفات الجسر وHelloWorldManager وUnity assembly definition لم تُرفع لأن المشروع الكامل وإصدار Unity لم يُحددا.

## 4. نتائج التحقق المتاحة

- Python simulator regression suite: 14/14 passed.
- Comparator unit tests: 10/10 passed في GitHub Actions على الرأس `f0c5763147c0c83783e32dbc264b99650b6440b8`.
- Python compile checks: passed.
- C# runner وPython exporter: شُغّلا فعلياً في GitHub Actions وقورنت مخرجاتهما على SHA واحد؛ نجحت fixture واحدة فقط، ولا يثبت ذلك التكافؤ العام.
- C# runner: لم يُشغّل محلياً لعدم توفر .NET SDK، لكنه شُغّل في GitHub Actions. نجحت خطوات المقارنة والاختبارات على الرأس `f0c5763147c0c83783e32dbc264b99650b6440b8` ضمن run `47861686607`; انتهت جميع خطوات الاختبار ورفع الأدلة بنجاح، وكانت post-job cleanup قيد الإنهاء عند التوثيق. هذه fixture واحدة وليست إثبات parity عام.

## 5. ما بعد الرفع

1. توسيع fixture إلى سيناريوهات مشتركة متعددة وأحجام Tick مختلفة مع event timeline قبل قبول التكافؤ العام.
2. مراجعة بشرية مستقلة لمسودة ADR-107 قبل اعتماد مزود Unity.
3. إعادة تصميم Host ownership وفق عقد Domain/Core الحالي، لا نقل ملفات PR/ZIP بالجملة.
4. بناء benchmark concurrent حقيقي قبل اختيار transport أو إعلان أداء.
