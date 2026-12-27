# المعمارية التقنية — الحالة الفعلية والاتجاه المستقبلي

**الحالة:** تنفيذ جزئي مثبت على `main@62ddf142ba6369ae35d4e44138979ffd6ff6f9de`. هذه الوثيقة تصف ما هو موجود وما لم يكتمل؛ لا تعلن منتجاً إنتاجياً أو تكدساً نهائياً للعميل والشبكة والاستضافة.

## 1. المبدأ المعماري

يظل منطق اللعب الحساس مستقلاً عن واجهة المستخدم والنقل. Domain هو المصدر الوحيد لحالة Gameplay. Core يدير جلسات وهوية وقبول أوامر تقنياً، ولا يقرر أهلية اللعب اعتماداً على نسخة Vitality موازية. Host هو الحد الذي يربط الهوية الموثوقة بالمباراة ويجب أن يفرض single-writer وtyped command handling. لا يثق الخادم في أي حالة حساسة يدّعيها العميل.

## 2. المكونات الموجودة فعلياً

| المكوّن | الإطار/الموقع | الموجود | الحدود التي لا يثبتها |
|---|---|---|---|
| Domain | `src/CostOfStaying.Domain`, `netstandard2.1` | Match/Player وقواعد Vitality/Collapse/Transfer/Voting/Spirit/Endgame وDomain Events | لا transport أو authentication أو persistence أو restore |
| Core | `src/CostOfStaying.Core`, `netstandard2.1` | session/connection registries، match membership، command envelope/sequence/admission/authorization primitives، Betrayal ledger | لا gameplay-specific policies معتمدة لجميع الأوامر ولا durable storage |
| Host | `src/CostOfStaying.Host`, `net10.0` | `TrustedMatchRuntime`، mapping process-local للهوية، ملكية Domain.Match، mailbox bounded/single-consumer لمسارات AddPlayer/Start/Tick/Actor | على main: لا typed gameplay handler catalogue أو credential-verified session→actor binding متكامل؛ ActorId يأتي من trusted caller. على فرع PR #205 فقط: H2 يضيف ربط verifier بSession Pending عبر TransportConnectionId داخل mailbox، و`TryAddAuthenticatedPlayer` لإدخال لاعب Domain بمعرّف يولّده Host، و`TryExecuteForAuthenticatedConnection<T>` لتنفيذ trusted Host delegate بعد إعادة التحقق من session/membership/Domain mapping، و`TryDetachConnection` لفصل تقني متسلسل. كما يثبت اختبار ترتيب أن detach المدرج قبل authenticated operation يجعل العملية اللاحقة مرفوضة دون استدعاء delegate. الرأس `6dd65cf5b146d62b2464593d3805bb52e815aec2` اجتاز CI مع Host 62/62؛ هذه الوظائف ليست provider/ingress إنتاجياً أو durable Session→Domain Player mapping. لا multi-match manager أو complete snapshot/revision/commit contract أو rollback |
| Server Runtime | `src/CostOfStaying.Server.Runtime`, `net10.0` | mailbox وregistry، ingress payload limits، rate limiter، resource budgets/leases، low-cardinality telemetry، `ITransportAdapter` contract | العقد ليس network adapter منفذاً؛ لا socket listener أو provider أو production Dedicated Server |
| الاختبارات | `tests/CostOfStaying.*.Tests` | NUnit لمشاريع Domain/Core/Host/Server Runtime على .NET 10 | نجاح CI مقيد بالـSHA وworkflow؛ لا يثبت Unity أو أجهزة Android أو حمل شبكة فعلي |
| الأدوات | `tools/` و`tests/parity/` | محاكي Python، parameter sweeps، playtest simulator، parity runner/comparator | لا توازن معتمد، ولا جلسات بشرية، ولا تكافؤ شامل C#↔Python |
| العميل | `prototypes/CostOfStaying.UnityPrototype` | سكربتات Unity محلية أولية | لا `ProjectSettings/ProjectVersion.txt` أو `Packages/manifest.json`؛ ليس Unity project قابلاً للبناء ولا Android build |

## 3. حدود الملكية والثقة

- **Domain:** يملك Match/Player/Vitality/Lifecycle وقواعد اللعب والأحداث المرجعية.
- **Core:** يملك جلسات الاتصال والهوية التقنية وsequence/admission primitives. تبقى العقود منفصلة عن Domain وفق ADR-101.
- **Host:** على main يملك process-local identity mapping وTrustedMatchRuntime؛ mailbox يضمن تسلسل العمليات التي تمر عبره فقط. لا تستنتج أن كل mutation في Domain تمر بالـmailbox. PR #205 (Draft / unmerged، exact-head CI PASSED على `6dd65cf5b146d62b2464593d3805bb52e815aec2`) يضيف H2 عبر فرع مستقل: يربط قرار verifier بجلسة Pending من server-issued TransportConnectionId، ثم يسمح بإدخال Domain Player، وتنفيذ trusted Host operation من اتصال مصادق عليه، وفصل الاتصال—all through the same mailbox. هذا لا يضيف credential provider أو listener أو account/session persistence؛ يربط Session بـDomain Player عبر ActorId داخل process فقط، ولا يوفر recovery للمابّينغ بعد restart.
- **Transport:** `ITransportAdapter` عقد فقط. لا يوجد provider أو ingress شبكة إنتاجي. H2 في PR #205 يستخدم verifier injected واختبارات فقط؛ لا يضيف provider حقيقياً. بعد نجاح التحقق، `TryAddAuthenticatedPlayer` يربط ActorId المصادق عليه بـDomain Player داخل runtime process-local، و`TryExecuteForAuthenticatedConnection<T>` يعيد تحقق الهوية قبل تنفيذ trusted Host delegate، و`TryDetachConnection` يمرر فصل الاتصال عبر mailbox. لا يوجد account store أو durable identity mapping.
- **Client:** لم يُنشأ عميل Unity قابل للبناء. عند إنشائه يرسل نيات وأوامر ولا يكتب Vitality أو نتيجة المباراة أو حالة تصويت مرجعية.

## 4. الضمانات الحالية وحدودها

- توجد اختبارات Domain/Core/Host/Server Runtime وتحقق CI على SHA محدد؛ النطاقات موضحة في `docs/quality/CI_MATRIX.md`.
- `TrustedMatchRuntime` يمرر AddPlayer/Start/Tick وبعض عمليات Actor عبر bounded single-consumer mailbox، ويعيد التحقق من العضوية وربط الهوية ووجود Domain player داخل الدور المتسلسل.
- **فصل main عن PR #205:** H2 على PR #205 يمرر credential verification/session binding عبر mailbox نفسه، بعد فحص composition/runtime ownership وpayload cap ونسخ البيانات، ثم يعيد التحقق من binding/session قبل المصادقة. `TryAddAuthenticatedPlayer` يضيف Domain Player ويربط Core membership وActorId mapping داخل mailbox؛ `TryExecuteForAuthenticatedConnection<T>` يعيد التحقق من connection/session/membership/Domain player قبل trusted Host delegate؛ و`TryDetachConnection` ينفذ Core lifecycle detach عبر mailbox، ويثبت اختبار سباق أن العملية المدرجة بعد detach تُرفض. الرأس `6dd65cf5b146d62b2464593d3805bb52e815aec2` اجتاز 12 workflow runs؛ NUnit: Core 277، Domain 96، Server Runtime 65، Host 61 (جميعها بلا failures/skips). الربط process-local وغير durable، ولا توجد typed gameplay handlers أو credential provider إنتاجي. ما زال Draft وغير مدمج، لذا لا يجوز وصف هذه الوظيفة بأنها موجودة على main.
- المسار الحالي `TryExecuteForActor<T>` يقبل delegate موثوقاً عاماً، وليس typed gameplay command catalogue. لا يجوز بناؤه من client payload.
- فشل غير متوقع بعد بدء Domain mutation يؤدي إلى fail-stop/faulted runtime وإهمال الأعمال اللاحقة؛ هذا ليس rollback ولا ضمان atomicity عاماً. قد تبقى آثار mutation داخل aggregate المعطوب.
- PR #197 يضيف `AggregateChangeVersion` في فرع منفصل فقط؛ لم يُدمج في `main` عند SHA هذا المستند. وحتى بعد دمجه، فهو change marker لا transaction ولا rollback ولا Host StateRevision.
- لا يوجد snapshot/restore أو persistence أو reconnect recovery أو idempotency دائم أو multi-match capacity manager.

## 5. اتجاه التكامل المستقبلي

```text
Unity Client (not built)
        |
Network Adapter / Credential-verified ingress (not selected or implemented)
        |
.NET Host + bounded single-writer mailbox (partial)
        |
Core technical identity/session/admission contracts
        |
Domain.Match (canonical gameplay state)
        |
Immutable authorized projection + versioned replication (not complete)
```

يظل Domain/Core مستقلاً عن Unity وأي مزود نقل. يستهلك Host عقود Core الحالية؛ ولا تُنشأ DTOs أو builders موازية إذا كان عقد موجود يؤدي الغرض. إسقاط Domain إلى Core snapshot يحتاج حسم Vitality conversion وlifecycle mapping وStateRevision/commit semantics قبل التنفيذ.

## 6. القرارات والاختيارات المفتوحة

- ADR-101 إلى ADR-106 حسمت حدود Domain/Core، سياسة الفروع، وسياسات مجال/محاكاة محددة؛ لا تعني اكتمال التكامل.
- ADR-107 ما زال `PROPOSED`: لم يُعتمد Unity networking provider. Mirror وFishNet وNGO وLiteNetLib مرشحون لا قرارات.
- ADR-108 إلى ADR-113 قرارات مقبولة ضمن نطاقاتها؛ راجع `docs/adr/README.md` ولا توسّع نطاق أي قرار.
- Unity 6.7 LTS مرشح إصدار حديث للمقارنة، وليس Editor مختاراً أو مشروعاً مبنياً. لا اعتماد provider قبل spike متكافئ وAndroid/IL2CPP build.
- .NET 10 هو خط Host/test الحالي. لا تغيّر SDK/TFM أو ترفع major version دون مبرر وCI على SHA جديد.
- لا backend أو database أو persistence provider مختار؛ لا تنشئ قاعدة بيانات قبل اعتماد retention/recovery/privacy requirements.

## 7. بوابات القبول الهندسية التالية

1. إعادة تفعيل حماية `main` والتحقق من required checks وفق Issue #201 قبل الدمج.
2. استكمال typed Host command boundary بعد اعتماد F-001-B؛ لا تفعيل سياسة لعبة غير معتمدة.
3. تعريف commit/StateRevision policy وفصل queries عن mutations، مع فشل واضح عند overflow.
4. تنفيذ Domain projection adapter باستخدام Core contracts الحالية، بعد حسم Vitality/lifecycle mapping.
5. اختبار rejected commands على snapshot/revision/events غير متغيرة، وsuccessful commands مرة واحدة، وfailure injection؛ لا ادعاء rollback دون تصميم/اختبار صريح.
6. تنفيذ transport spike واقعي بعد توفر Unity project/Editor وAndroid build environment، ثم تحديث ADR-107.
7. اعتماد reconnect/persistence/retention/privacy decisions قبل بناء خدمات production.
