# خطة التكامل والتنفيذ الموحد — 2026-12-07

**الحالة:** `PROPOSED` — وثيقة تشغيلية، وليست ADR ولا اعتماداً لقواعد اللعب أو قراراً بدمج PR.
**الفرع الدائم الوحيد:** `main`.
**فرع التنفيذ الحالي:** `integration/canonical-main-workflow-2026-12-07`، مؤقت ويُغلق بعد دمج/إغلاق طلبه.
**لقطة الأساس:** `caeb1241ce98577237af882f6cf6c1ce24f98de4` (رأس `main` الذي يتضمن دمج PR #106).

## 1. الهدف وقواعد التشغيل

الهدف هو الوصول إلى مستودع بسيط يمكن صيانته: `main` هو الفرع الدائم الوحيد، ولا تبقى فروع ميزات طويلة العمر أو نسخ متوازية من نفس العمل. أثناء التنفيذ يسمح بفرع تكامل مؤقت واحد فقط، ثم Pull Request واحد إلى `main`. لا يعني ذلك حذف فروع مرتبطة بطلبات مفتوحة قبل نقل محتواها أو حسمها.

قواعد غير قابلة للتجاوز:

1. لا دفع مباشر إلى `main` ولا `force-push`.
2. لا دمج قبل مراجعة diff كامل، نجاح CI على رأس حديث مبني على أحدث `main`، وحسم الملاحظات.
3. لا تُحذف فروع PR مفتوح. تُحذف الفروع المؤقتة بعد الدمج/الإغلاق والتحقق من وجود SHA استرداد.
4. لا تُدمج ملفات فرع قديم فوق `main` بالجملة؛ تُنقل التغييرات انتقائياً مع مقارنة كل ملف بقاعدة الفرع وبالنسخة الحية.
5. تظل قرارات المنتج، والخصوصية/القانون، وقواعد التوازن، واختيار مزود الشبكة والاستضافة ضمن بوابات المراجعة البشرية.
6. `PASS` في CI يثبت الفحوص التي شُغلت على SHA محدد فقط؛ لا يثبت Unity أو Android أو شبكة أو اختباراً بشرياً ما لم توجد هذه البيئات والأدلة.

## 2. لقطة المستودع الحية عند إعداد الخطة

### 2.1 الفروع البعيدة

أعاد جرد GitHub ثمانية فروع:

| الفرع | التصنيف |
|---|---|
| `main` | الفرع الدائم |
| `dependabot/github_actions/actions/setup-go-7.1.0` | تحديث آلي مفتوح |
| `dependabot/github_actions/astral-sh/setup-uv-10.4.2` | تحديث آلي مفتوح |
| `docs/accept-adr-102-104-and-sync-readme` | PR #107 |
| `docs/execution-workflow-2026-12-07` | PR #104 |
| `docs/roadmap-tooling-blockers-2026-12-07` | PR #108 |
| `integration/ci-dependency-publisher-2026-12-07` | PR #100 |
| `refactor/domain-owned-gameplay-authority-2026-12-06` | PR #91 |

هذه اللقطة لا تعني أن كل فرع صالح للدمج. توجد طلبات مبنية على قواعد أقدم من `main` الحالي.

### 2.2 طلبات السحب المفتوحة

| PR | النطاق | الرأس المسجل | CI على الرأس المسجل | القرار التنفيذي |
|---|---|---|---|---|
| #110 | تحديث `actions/setup-go` إلى 7.1.0 | Dependabot | لم يُراجع هنا | فحص changelog وCI ثم ضمه إلى دفعة التبعيات |
| #109 | تحديث `astral-sh/setup-uv` إلى 10.4.2 | Dependabot | لم يُراجع هنا | فحص التغيير وCI ثم ضمه إلى دفعة التبعيات |
| #108 | تسجيل مانعي 4.3 و5.6 في ROADMAP | `fbb7c039` | سبعة workflows ناجحة | توثيق فقط؛ قاعدة الفرع تطابق لقطة main عند الإنشاء |
| #107 | اعتماد ADR-102/103/104 ومزامنة الفهارس | `31f432a9` | سبعة workflows ناجحة | مراجعة تاريخ القرارات وتعارض الملفات مع main قبل النقل |
| #104 | مخططات وسير عمل قديم | `bd1aebdd` | سبعة workflows ناجحة | لا يُدمج كما هو؛ لقطته تشير إلى SHA أقدم وPRs قديمة |
| #100 | حواجز الحدود وناشر تبعيات معزول | `ddcc8497` | ثمانية workflows ناجحة | تكامل أمني يحتاج إعادة تأسيس على main ومراجعة أمنية مستقلة |
| #91 | سلطة Domain وTrustedMatchRuntime | `d5cbc9cf` | عشرة تشغيلات ناجحة | خط الكود الأساسي؛ لا يُدمج بالجملة قبل معالجة الفجوات المبينة أدناه |

النجاح السابق في CI لا يغني عن إعادة التشغيل بعد إعادة التأسيس على `main` الحالي. حالات الدمج القابلة للدمج أو غير القابلة للدمج تتغير مع تحديث القاعدة؛ يجب إعادة قراءتها قبل أي قرار.

## 3. مخطط التكامل إلى فرع دائم واحد

```mermaid
flowchart TD
    M["main — caeb1241 (الحقيقة الحالية)"]
    I["فرع تكامل مؤقت واحد"]
    D["دفعة الوثائق: #107 و#108 + تحديث خطة #104"]
    S["دفعة الأمن/CI: انتقاء تغييرات #100"]
    H["دفعة Host/Domain: انتقاء تغييرات #91"]
    V["CI كامل + مراجعة مستقلة + فحص فرق main"]
    P["Pull Request موحد إلى main"]
    G{"جميع البوابات ناجحة؟"}
    X["إصلاح على فرع التكامل نفسه"]
    Z["دمج بعد استيفاء المراجعة والسياسات"]
    C["تنظيف الفروع المؤقتة وتسجيل SHAs"]
    M --> I --> D --> S --> H --> V --> G
    G -- لا --> X --> V
    G -- نعم --> P --> Z --> C --> M
```

**قاعدة النقل:** كل دفعة تُنقل على حدة مع مقارنة ثلاثية: قاعدة PR الأصلية، رأس PR، ورأس `main`. لا تُنسخ وثائق أو ملفات إعدادات قديمة فوق تغييرات أحدث. إذا تعذر إثبات أصل الملف أو سلامة النقل، يبقى خارج الدمج ويُسجل كمانع.

## 4. مخطط بوابات PR والتحقق

```mermaid
flowchart LR
    A["تغيير محدد + اختبار انحدار"] --> B["فرع مؤقت واحد"]
    B --> C["Pull Request إلى main"]
    C --> D1["Domain / Python CI"]
    C --> D2["Core CI (.NET 10)"]
    C --> D3["Server Runtime CI (.NET 10)"]
    C --> D4["Documentation Governance"]
    C --> D5["Security / Workflow / Ruff"]
    D1 --> E{"كل الفحوص على SHA الحالي ناجحة؟"}
    D2 --> E
    D3 --> E
    D4 --> E
    D5 --> E
    E -- لا --> F["إصلاح + إعادة تشغيل"]
    F --> C
    E -- نعم --> G["مراجعة بشرية/مستقلة"]
    G --> H{"لا قرارات منتج أو أمن غير محسومة؟"}
    H -- لا --> I["إيقاف الجزء المتأثر وتوثيق المانع"]
    H -- نعم --> J["دمج وفق إعدادات GitHub الفعلية"]
    J --> K["التحقق من main بعد الدمج"]
```

التحقق لا يُختزل في أسماء workflows. يجب تسجيل SHA، أسماء التشغيلات، النتيجة، وروابطها. الفحوص غير المتاحة بصلاحيات التكامل تظل `UNKNOWN` ولا توصف بأنها خالية من التنبيهات.

## 5. تسلسل التنفيذ حسب المخاطر والاعتماديات

### المرحلة 0 — تثبيت خط الأساس (منجزة لهذه الدفعة)

- قراءة `AGENTS.md` و`ROADMAP.md` وREADME الحي.
- تثبيت SHA الأساس `caeb1241`.
- جرد الفروع وطلبات السحب المفتوحة.
- عدم تعديل `main` مباشرة.

### المرحلة 1 — المصالحة الوثائقية

**المدخلات:** PR #107 و#108 و#104.

- تدقيق ADR-102/103/104 مقابل سجل القرارات وقرارات المالك المؤرخة.
- الاحتفاظ بحالة D3 `POLICY_DECIDED / SETTINGS_UNVERIFIED` ما لم تُقرأ إعدادات الحماية من حساب إداري.
- الاحتفاظ بمانعي ROADMAP 4.3 و5.6؛ لا استيراد أدوات أرشيفية بلا مصادر ZIP قابلة للفحص ولا ادعاء قراءة Dependabot alerts عند وجود 403.
- تحديث مخططات PR #104 لتطابق قائمة PRs والفروع وSHA الحالي؛ لا تستخدم أسماء #101/#103 أو لقطة `a59460b` كحالة حية.
- فهرسة الوثيقة مرة واحدة في `docs/README.md`.

**بوابة الخروج:** تدقيق الوثائق ناجح، وروابط داخلية سليمة، ولا يوجد تناقض بين README وROADMAP وADR.

### المرحلة 2 — تكامل الأمن وCI

**المدخل:** PR #100.

- نقل تغييرات Workflow وناشر التبعيات المعزول فقط بعد إعادة تأسيسها على `main` ومراجعة كل صلاحية `permissions` وكل Action SHA وكل artifact boundary.
- فحص `defusedxml` وتثبيت الإصدار ومراجعة استخدامه ومصدره.
- التأكد أن وظيفة التحضير لا تنفذ artifact غير موثوق، وأن وظيفة النشر تعيد التحقق من السياق والـhash والمسارات والملفات المسموحة.
- لا إضافة auto-merge أو صلاحيات كتابة أوسع أو أسرار جديدة.
- إعادة تشغيل جميع فحوص الأمن والوثائق على رأس الفرع الجديد.

**بوابة الخروج:** diff محدود، اختبار workflow hygiene، فحوص الأمن ناجحة، ومراجع أمني مستقل يراجع مسار artifact/token. لا يُعتبر نجاح CI التاريخي على رأس PR القديم كافياً.

### المرحلة 3 — سلطة Domain وTrustedMatchRuntime

**المدخل:** PR #91.

- الاستفادة من `TrustedMatchRuntime` كمرشح تنفيذ يملك Domain.Match وMailbox واحداً، ويُسلسل التسجيل وبدء المباراة وTick والعمليات عبر المستهلك الواحد.
- إعادة التحقق داخل حد التنفيذ من عضوية Actor وربط ActorId بـDomain PlayerId ووجود اللاعب.
- الحفاظ على معالجة العمل المقبول عند توقف المستهلك: abandonment صريح، تحرير leases، وfail-stop عند استثناء غير متوقع؛ لا ادعاء rollback.
- مراجعة كل ملف في PR #91 مقارنة بـmain بعد دمج D-03 في PR #106. لا تستورد نسخ OPEN_DECISION_REGISTER أو HOST_RUNTIME_BOUNDARY القديمة دون تسوية.
- استبدال أي إسقاط roster يستمد vitality/lifecycle من Core بإسقاط immutable يملكه Domain، وفق عقد موثق واختبارات.
- تثبيت حدود ملكية Domain وعدم إعادة إدخال الكتابة العامة التي أغلقها D-03.

**المتبقي الذي يمنع ادعاء اكتمال Host:**

1. Multi-match registry/lifecycle manager يملك runtimes ويحد عدد المباريات.
2. Transport adapter وcredential/session validator؛ لا يوجد حالياً ربط اتصال موثق → جلسة موثوقة → Actor → Match.
3. إكمال final Domain authorization داخل كل handler بعد اعتماد كتالوج F-001-B؛ لا تُنشأ قواعد لعب من عند المنفذ.
4. حسم D-04 (الاحتفاظ والسقوف)، D-06 (التأخر وcatch-up)، D-07 (حد Domain/Core)، D-R3 (الانقطاع وإعادة الاتصال).
5. تعريف دلالات atomicity/compensation عند الاستثناء؛ fail-stop لا يعني rollback.
6. اختبارات تكامل من ingress إلى Domain result ورفض stale session/replay/cross-match، ثم إثبات bounded resource cleanup.

**نتيجة مراجعة مستقلة لمرشح PR #91:** `TrustedMatchRuntime` يفحص أن `IMatchMembershipRegistry` فارغ عند الإنشاء ثم يحتفظ بمرجع mutable يقدمه المستدعي؛ والواجهة العامة تسمح بـ`Register` و`Remove`. لذلك حصرية المالك الواحد ليست مفروضة تقنياً ويمكن للمستدعي الاحتفاظ بمرجع وتعديل العضوية خارج Mailbox. سُجلت الملاحظة في PR #91 (تعليق review #7481101213). يجب نقل إنشاء/امتلاك سجل العضوية إلى Host runtime أو حصر mutation capability، مع اختبار alias، قبل اعتبار invariant single-writer مثبتاً.

**بوابة الخروج:** كل أمر معتمد يمر عبر مسار واحد، والرفض لا يغير Domain state، وTick/Disconnect/cleanup مسلسلة، وكل اختبار مرتبط بـSHA حديث.

### المرحلة 4 — النقل والشبكة

- لا تختار NGO أو Unity Transport أو Relay أو WebSocket أو مزوداً آخر قبل spike مقارن وقرار D5b.
- حدود الخادم: هوية الجلسة تأتي من قناة اتصال موثقة لا من payload؛ تحقق لكل رسالة؛ حدود حجم/معدل/اتصالات؛ replay protection؛ backpressure؛ تسجيل أحداث أمنية دون أسرار.
- لا تعتمد أي قيمة يرسلها العميل لقياس مسافة أو صحة أو مورد لعب؛ الخادم هو مصدر الحقيقة.
- benchmark على عقد النقل الحالي قبل اختيار مكتبة أو dependency.

**بوابة الخروج:** نموذج تهديد، بروتوكول مصادق عليه، قياسات حمل/تأخر/فقد، واختبارات إساءة الاستخدام؛ لا مجرد محاكي transport.

### المرحلة 5 — Unity وAndroid

- لا يوجد في `main` مشروع Unity مكتمل أو ملفات ProjectSettings/Packages manifest حسب README الحالي.
- لا تُستورد ملفات bootstrap أو `link.xml` أو MonoBehaviour bridge من الأرشيف قبل تحديد إصدار Unity وحزمها وassembly definitions.
- أنشئ spike منفصل قابل للبناء، مع اختبار Editor/PlayMode وبناء Android، بعد اعتماد D5a.
- أبقِ Unity APIs خارج Domain/Core.

### المرحلة 6 — التشغيل والخصوصية والاختبار البشري

- لا نشر أو اختيار cloud host قبل D6.
- نفّذ الموافقة والانسحاب والحذف والتحقق من الحذف قبل أي جلسة بشرية؛ اعتماد D7 محدود النطاق لا يعني أن هذه الآليات جاهزة.
- لا تُحتسب سجلات المحاكاة جلسات بشرية.
- لا تعتمد توازن Vitality/Betrayal/Spirit من نتائج محاكاة أو قيم افتراضية؛ يلزم D8 وبروتوكول اختبار بشري معتمد.
- بوابة ما قبل الإنتاج D9 تظل مفتوحة حتى استيفاء التشغيل والأمن والخصوصية والاختبارات.

## 6. سير العمل الآلي للوكلاء والمهارات

```mermaid
flowchart TD
    O["Orchestrator: يقرأ AGENTS/ROADMAP/ADRs والحالة الحية"]
    R["Repository analyst: جرد الملفات والـdiff والاعتماديات"]
    A["Architecture agent: يفحص الحدود والعقود دون تغيير قواعد اللعب"]
    S["Security agent: threat model + permissions + dependency/artifact review"]
    T["Test agent: يضيف اختبارات فشل/انحدار ويشغل الأدوات المتاحة"]
    D["Docs agent: يحدث الوثائق والفهارس دون تكرار"]
    Q["Independent reviewer: يبحث عن bypass/regression/claims unsupported"]
    H["Human gate: قرارات المنتج والأمن والخصوصية/القانون"]
    O --> R --> A --> S --> T --> D --> Q --> H
    H -- موافقة/لا قرارات مفتوحة --> PR["PR واحد إلى main"]
    H -- مانع --> STOP["توثيق المانع وعدم تجاوز القرار"]
```

تقسيم أدوار الوكلاء لا يعني أن عدة وكلاء مستقلين أو مراجعين بشريين قد تم استدعاؤهم فعلياً. الأتمتة المتاحة داخل المستودع تُستخدم فقط بعد قراءة إعداداتها (`.agents/` و`opencode.json` وWorkflows). لا تُمنح أدوات الوكيل صلاحيات كتابة عامة أو أسراراً. المراجع الآلي مساعد وليس بديلاً عن موافقة مراجع بشري مخول.

## 7. معايير الفرع الواحد والتنظيف

1. أثناء هذه الدفعة: فرع تكامل مؤقت واحد فقط؛ لا إنشاء فروع موازية للدفعات.
2. تُنقل التغييرات من PRs القديمة انتقائياً؛ بعد التحقق من التكافؤ، تُغلق PRs المستبدلة دون دمج مع توثيق PR البديل.
3. لا حذف أي branch ref ما دام PR مفتوحاً أو SHA غير محفوظ أو لم تُراجع كل التغييرات غير المدمجة.
4. بعد الدمج: حذف الفرع المؤقت وفروع PRs المستبدلة فقط بعد التأكد من أن محتواها موجود في `main` أو محفوظ كمرجع استرداد.
5. إبقاء Dependabot PRs منفصلة مؤقتاً إذا تطلبت تحديثات مستقلة؛ لا تُدمج dependency updates في كود gameplay.
6. الحالة النهائية المستهدفة: `main` فقط كفرع دائم، ولا فروع ميزات طويلة العمر. قد تظهر فروع Dependabot مؤقتاً عند تحديث التبعيات.

## 8. مصادر هندسية خارجية تمت مراجعتها

هذه مصادر معيارية/أولية للمبادئ التقنية، وليست موافقة بشرية خاصة بالمشروع:

- Microsoft: [Hosted services and graceful shutdown](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services) — دورة حياة BackgroundService والإيقاف المنظم.
- Microsoft: [Scoped services in BackgroundService](https://learn.microsoft.com/en-us/dotnet/core/extensions/scoped-service) — حدود عمر الخدمات والـDI داخل العامل.
- Unity: [Netcode packages](https://docs.unity.com/multiplayer/netcode/netcode) — الفرق بين Netcode for Entities وNetcode for GameObjects؛ لا يختار أحدهما تلقائياً للمشروع.
- Unity: [Server authority and client RPC validation](https://github.com/Unity-Technologies/com.unity.multiplayer.docs/blob/main/docs/learn/dealing-with-latency.md) — مدخلات العميل غير موثوقة ويجب التحقق منها على الخادم.
- OWASP: [WebSocket Security Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/WebSocket_Security_Cheat_Sheet.html) — المصادقة، التفويض لكل رسالة، حدود الأحجام والمعدل، backpressure، replay، والسجلات الآمنة.
- GitHub: [Protected branches](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches) — اشتراط المراجعات والفحوص والتحديث مع قاعدة الفرع.
- Microsoft: [System.Threading.Channels](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels) — يوضح نموذج producer/consumer وFIFO والـbounded capacity وسلوك backpressure. هذا مرجع مقارنة فقط؛ لا يبرر استبدال `MatchMailbox` الموجود بحزمة جديدة قبل قياس وفحص عقده.
- Microsoft Orleans: [Scheduling overview](https://learn.microsoft.com/en-us/dotnet/orleans/implementation/scheduler) — يشرح single-threaded task scheduling لكل activation، مع إمكانية اختلاف thread الفعلي. هذا يؤيد مبدأ التسلسل لكل كيان، لكنه لا يبرر إدخال Orleans كاعتماد للمشروع.
- Microsoft: [Collection design guidelines](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/guidelines-for-collections) — يدعم إرجاع `ReadOnlyCollection<T>` لواجهات القراءة، مع التمييز بين live views وsnapshots؛ الواجهات المقروءة فقط لا تعني thread safety.

**حدود الاستشارة:** تمت مراجعة مصادر أولية منشورة. لم يتم التعاقد مع مهندس خارجي أو إجراء تدقيق اختراق مستقل أو مراجعة قانونية. منتديات ومجتمعات المطورين تصلح لاستكشاف الخبرة العملية، لا لتجاوز المصادر الرسمية أو قرار مالك المشروع.

### مراجع الشبكات والأمن ومجتمعات المطورين

- Unity NGO: [Server authority and client RPC validation](https://github.com/Unity-Technologies/com.unity.multiplayer.docs/blob/main/docs/learn/dealing-with-latency.md) — يقرر أن server authority لا يلغي ضرورة التحقق من كل RPC قادم من العميل.
- Unity NGO: [Ownership](https://docs.unity.cn/Packages/com.unity.netcode.gameobjects%402.13/manual/terms-concepts/ownership.html) — يميز بين server authority وclient ownership، ويوضح أن منح ملكية NetworkObject للعميل يمنحه سلطات محدودة فقط وفق إعدادات المكوّن.
- OWASP: [WebSocket Security Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/WebSocket_Security_Cheat_Sheet.html) — مراجعة handshake/origin، الجلسات طويلة العمر، authorization لكل رسالة، حدود الرسائل والمعدل، replay، backpressure، وسجلات لا تحتوي أسراراً.
- GameDev Stack Exchange: [Server-authoritative movement prediction](https://gamedev.stackexchange.com/questions/212252/how-to-properly-predict-movement-on-a-server-authoritative-game/212255) — نقاش عملي حول التحقق من الحركة على الخادم وموازنة rate limiting مع تأخر الشبكة؛ رأي مجتمع لا معيار أمني.
- Reddit r/gamedev: [Architecting an Authoritative Multiplayer Game](https://www.reddit.com/r/gamedev/comments/1kimzcl) — تجربة تصميم تفصل input غير الموثوق عن أحداث gameplay الموثوقة، مع التحقق على الخادم قبل تعديل الحالة.
- Reddit r/gamedev: [How does a server authoritative ARPG handle game state/validation?](https://www.reddit.com/r/gamedev/comments/s70if2) — خبرة مجتمعية تؤكد أن الخادم يحسم حالة اللعب، مع الإشارة إلى مفاضلات prediction والـlatency.

تُستخدم هذه النقاشات لتحديد أسئلة الاختبار وحالات الحافة فقط؛ لا تُعامل كإثبات لصحة تصميم بعينه أو كبديل عن وثائق البروتوكول والمعايير الرسمية.

## 9. سجل الأدلة لهذه الدفعة

| البند | الدليل | الحالة |
|---|---|---|
| رأس main | `caeb1241ce98577237af882f6cf6c1ce24f98de4` | مُثبت من GitHub |
| جرد الفروع | ثمانية فروع في لقطة 2026-12-07 | مُثبت من GitHub |
| PR #91 CI | عشرة تشغيلات ناجحة على `d5cbc9cf` | نجاح تاريخي للرأس، لا يثبت توافقه مع main الحالي |
| PR #100 CI | ثمانية تشغيلات ناجحة على `ddcc8497` | نجاح تاريخي للرأس، لا يثبت توافقه مع main الحالي |
| PR #104 CI | سبعة تشغيلات ناجحة على `bd1aebdd` | نجاح تاريخي؛ محتوى الخطة قديم |
| PR #107 CI | سبعة تشغيلات ناجحة على `31f432a9` | نجاح تاريخي للرأس |
| PR #108 CI | سبعة تشغيلات ناجحة على `fbb7c039` | نجاح تاريخي للرأس |
| بناء محلي .NET | لم يُنفذ في هذه الدفعة | `NOT RUN` |
| Unity/Android/network | لا يوجد دليل بناء حي في main | `NOT VERIFIED` |
| مراجعة بشرية مستقلة | لم تُجرَ بعد | `PENDING` |

## 10. قرار البدء

بدأت هذه الدفعة بإنشاء فرع تكامل واحد من رأس `main` المحدد وإضافة هذه الخطة. لا يُسمح لهذه الوثيقة بأن تتحول إلى تفويض لدمج PRs قديمة أو تغيير قواعد لعب أو تجاوز مراجعة الأمن. المرحلة التالية هي تنفيذ المصالحة الوثائقية على هذا الفرع، ثم نقل الدفعات التالية واحدة تلو الأخرى وإعادة تشغيل CI على الرأس الجديد.

## 11. تحديث التنفيذ — 2026-12-07

نُقلت إلى فرع التكامل الحالي تغييرات PR #108 في ROADMAP بعد التحقق من أن نسخة الفرع تختلف عن main بسطرَي 4.3 و5.6 فقط، ثم نُقلت تحديثات PR #107 الخاصة باعتماد ADR-102/103/104 انتقائياً إلى السجلات الحية.

**حماية من تعارض D-03:** نسخة PR #107 كانت مبنية على قاعدة أقدم، وتعيد حالة D-03 إلى OPEN في سجل القرارات وتعيد وصفه بأنه Proposed في فهرس الوثائق. لم يُنقل هذا التراجع. احتُفظ بحالة D-03 الحالية التي دخلت main عبر PR #106، ونُقلت فقط ملاحظات اعتماد ADR-102/103/104 وتحديثات الفهارس المتوافقة. تم الحفاظ على محتوى خطة التنفيذ الحالية داخل docs/README.md.

**الحالة بعد النقل:**

- PR #111 يحتوي الآن خطة التكامل، تحديثات ROADMAP #108، وتسجيلات ADR #107 بعد المصالحة الانتقائية.
- PRs #104 و#107 و#108 أُغلقت unmerged بعد نقل محتواها إلى PR #111؛ لا يعني الإغلاق حذف فروعها البعيدة. لا يوجد حالياً إجراء delete-ref ضمن موصل GitHub المتاح.
- رأس فرع التكامل الحالي بعد تحديث سجل التسوية: `622182e2e6cb4441152054d85b1255e05b268c53`. آخر مجموعة CI مكتملة/قيد التنفيذ تخص الرأس السابق `427558ee`؛ يجب إعادة التحقق على الرأس الحالي قبل أي طلب مراجعة نهائي.
- آخر فحص CI على هذا الرأس: Documentation Governance وBranch lifecycle وCore CI وServer Runtime CI وSecurity & Workflow Hardening = PASS؛ Domain/Python = IN_PROGRESS؛ Security and maintenance research = PENDING. هذه حالة مؤقتة وليست بوابة خروج نهائية.
- يجب مراجعة كامل diff على رأس PR #111 وإعادة فحوص الوثائق وCI قبل طلب المراجعة/الدمج.
- لا يُعتبر وجود ADR بحالة ACCEPTED دليلاً على فرض branch protection؛ D3 يبقى SETTINGS_UNVERIFIED.
