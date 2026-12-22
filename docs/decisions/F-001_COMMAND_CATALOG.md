# F-001 — كتالوج أوامر Gameplay المقترح

> **الحالة: PROPOSED — PENDING PRODUCT OWNER APPROVAL**  
> **التاريخ:** 2026-11-28 · **المرحلة:** F-001-B  
> **المرجع:** جرد F-001 ونموذج التهديد على SHA `658a1a2996f75184850648e92f9c89f13941b473`  
> **السلطة:** مسودة للمراجعة؛ ليست عقداً تنفيذياً أو اعتماداً لقواعد اللعب.

## 1. الغرض والحدود

تحدد هذه الوثيقة أوامر Gameplay والعمليات الخادمية المرشحة، وحقول payload، والجهة الطالبة، وضوابط التفويض المقترحة، وروابط BC/Threats.

المراجع: `docs/evidence/F-001_INVENTORY.md`، `docs/evidence/F-001_THREAT_MODEL.md`، `docs/02_GAME_RULES_SPECIFICATION.md`، `docs/architecture/NETWORK_ARCHITECTURE.md`.

لا توجد حالياً Gameplay Commands ملموسة أو Gameplay Policies أو Trusted Handlers مكتملة. أسماء الأوامر أدناه مقترحة. لا تختار هذه الوثيقة Transport أو Network Stack أو مزود استضافة؛ تظل D1 وD5a وD5b وD6 مفتوحة.

## 2. قواعد الثقة المشتركة

- **Actor identity لا يُرسل في Payload مطلقاً.** لا يتضمن أي payload أدناه `ActorId` أو `PlayerId`. يستخرج Host الهوية من اتصال/جلسة موثّقة، ثم يمرر Core `AuthenticatedCommand<TCommand>` بهوية `ActorId` المحلولة. حُسمت خريطة `ActorId` إلى Domain `Player.Id` عبر ADR-101 (Option A) وسجل `IdentityMappingRegistry` process-local؛ لكن session→actor credential binding لم يُنفذ بعد.
- لا يثق Host في `SessionId` أو `MatchId` أو الهوية أو المسافة أو الوقت أو نتائج Gameplay التي يرسلها Client.
- Host هو مصدر الحقيقة للوقت والقياسات والموقع وحالة المباراة. الوقت يجب أن يكون server-derived وmonotonic؛ Client Claimed Time ليس مصدراً للحالة.
- كل Policy مقترحة fail-closed، وتتحقق من الجلسة والعضوية والحالة والأهلية ذات الصلة. Session admission أو Match membership وحدهما لا يمنحان صلاحية Gameplay.
- Payload Validator محدود ومتزامن وخالٍ من I/O. تفرض حدود frame/serialization في Host قبل إنشاء typed command.
- لا يصل Client مباشرة إلى Domain/Core objects؛ mutation لا يحدث إلا بعد authorization وhandoff إلى Trusted Handler.
- قواعد `docs/02_GAME_RULES_SPECIFICATION.md` ما زالت `PROPOSED FOR PLAYTEST`؛ شروط السياسات التالية مقترحات وليست قواعد نهائية.

## 3. أوامر اللاعب المقترحة

### CMD-01 — Transfer Suffering

| الحقل | المقترح |
|---|---|
| الاسم | `TransferSufferingCommand` — Proposed |
| المستدعي | Client → Host |
| Domain API | `Match.TryTransfer(Guid sourceId, Guid targetId, double distanceMeters, string requestId)` |
| BC | BC-03, BC-04, BC-06, BC-07, BC-08 |
| Threats | T-01, T-02, T-04, T-05, T-06, T-07, T-10 |

**Payload:** `TargetId`, `RequestId` فقط. **الهوية:** لا يُرسل `ActorId` أو `PlayerId`؛ يستخرج المصدر من `AuthenticatedCommand`/السياق الخادمي. لا يتضمن payload مسافة authoritative أو موقعاً موثوقاً؛ `ClaimedDistanceMeters` إن وصل فهو تشخيصي ويُهمل.

**Policy مرشحة:** Actor مصادق عليه وعضو في Match؛ ربطه بلاعب Domain وفق D2؛ المصدر والهدف عضوان ومختلفان وحالتهما تسمح بالفعل؛ Match في مرحلة تسمح بالنقل؛ شروط النطاق وcooldown والسعة والتكرار وفق قواعد المنتج المعتمدة؛ Host يحسب المسافة من مواقع authoritative. Betrayal أثر داخلي لعملية Transfer ناجحة، وليس أمراً مستقلاً.

**Validator مرشح:** تحقق bounded من TargetId وRequestId وصيغتهما وحدودهما. دلالات idempotency ونطاق RequestId/الاحتفاظ بها مرتبطة بـF-003/D-04 وD2.

**قرار تسمية مطلوب:** تثبيت المصطلح بين `TransferSuffering` و`TransferDebuff` أو غيرهما؛ الاسم الحالي لا يحسم إن كان المقصود نقل Debuff أم Vitality.

### CMD-02 — Cast Vote

| الحقل | المقترح |
|---|---|
| الاسم | `CastVoteCommand` — Proposed |
| المستدعي | Client → Host |
| Domain API | `Match.CastVote(Guid playerId, VoteChoice choice)` |
| BC | BC-03, BC-04, BC-07, BC-08 |
| Threats | T-01, T-02, T-04, T-05, T-07, T-10 |

**Payload:** `Choice` فقط. **الهوية:** لا يُرسل `ActorId` أو `PlayerId`؛ يستخرج اللاعب من الهوية المصادق عليها وسياق Match.

**Policy مرشحة:** Actor عضو في Match وله لاعب Domain مطابق وفق D2؛ اللاعب ضمن electorate؛ التصويت مفتوح والطلب ضمن المهلة؛ لا تصويت نيابة عن لاعب آخر. سياسة إعادة التصويت وAbstain والانقطاع أثناء التصويت تتطلب قرار مالك المنتج.

**Validator:** قبول قيم `VoteChoice` المعرفة فقط.

### CMD-03 — Collect Echo

| الحقل | المقترح |
|---|---|
| الاسم | `CollectEchoCommand` — Proposed |
| المستدعي | Client → Host |
| Domain API | `Match.CollectEcho(Guid playerId, string echoId)` |
| BC | BC-03, BC-04, BC-07, BC-08 |
| Threats | T-01, T-02, T-04, T-05, T-10 |

**Payload:** `EchoId` فقط. **الهوية:** لا يُرسل `ActorId` أو `PlayerId`؛ يستخرج اللاعب من السياق المصادق عليه.

**Policy مرشحة:** Actor عضو في Match وحالة اللاعب تسمح بدور Spirit؛ Match نشطة؛ Echo موجود ومتاح وفق مصدر خادمي موثوق؛ منع الجمع المكرر. Validator يتحقق من EchoId غير الفارغ والمحدود. مواقع Echo وعددها واقتصادها غير معتمدة (D-R6).

### CMD-04 — Send Spirit Hint

| الحقل | المقترح |
|---|---|
| الاسم | `SendSpiritHintCommand` — Proposed |
| المستدعي | Client → Host |
| Domain API | `Match.TrySendHint(Guid spiritId, string hintText)` |
| BC | BC-03, BC-04, BC-07, BC-08 |
| Threats | T-01, T-02, T-04, T-05, T-10 |

**Payload:** `HintText` فقط. **الهوية:** لا يُرسل `ActorId` أو `PlayerId`؛ يستخرج اللاعب من السياق المصادق عليه.

**Policy مرشحة:** Actor عضو في Match وحالة اللاعب تسمح بدور Spirit؛ Match نشطة؛ تطبيق حدود الاستخدام وcooldown المعتمدة. Validator يفرض نصاً غير فارغ ومحدود الحجم والترميز. قواعد المحتوى والإشراف وحدود التلميح لم تعتمد بعد.

## 4. عمليات Host/Server الداخلية — مرشحات وليست Client Commands

لا يجوز استقبال هذه العمليات من Client. لم يُحسم هل تصبح Commands داخلية أم تبقى عمليات ضمن Match Runtime.

| المعرف | الاسم المرشح | الجهة المخولة | النطاق | BC / Threats |
|---|---|---|---|---|
| CMD-05 | `AddMatchPlayerCommand` | Host orchestration | تنظيم `Match.AddPlayer(Guid)` بعد roster admission | BC-03, BC-04 / T-08, T-10 |
| CMD-06 | `StartMatchCommand` | Host/Match Runtime | تنظيم `Match.Start()` بعد شروط بدء المباراة | BC-03 / T-08 |
| CMD-07 | `AdvanceMatchTick` — scheduler operation، وليس بالضرورة Command | Server scheduler | استدعاء `Match.Tick(deltaSeconds)` بوقت monotonic مشتق من Host | BC-03, BC-06 / T-06, T-08 |
| CMD-08 | `EndMatch` — lifecycle candidate؛ لا توجد حالياً public `Match.EndMatch` مطابقة | Server Match Runtime | لا تُنشأ API قبل تحديد الحالات والصلاحيات؛ Domain يقيّم النهايات حالياً ضمن Tick/عمليات التصويت | BC-03 / T-08 |

**قاعدة الوقت لـCMD-07:** `ServerTick` أو delta المكافئ يُستمد حصراً من Host monotonic clock. يُرفض أي Client Claimed Time أو delta يرسله العميل كمصدر لتقدم المحاكاة. حسم ADR-101 ملكية Host للساعة وصيغة `ServerTick = floor(elapsed / tickInterval)`؛ تبقى قيمة `tickInterval` وسياسة epoch/overflow/restart ومحاذاة scheduler مسائل تشغيلية مفتوحة.

## 5. Betrayal — ليس أمراً مستقلاً من Client

لا يقترح الكتالوج `RecordBetrayalCommand` قابلاً للإرسال من Client. تسجيل Betrayal أثر داخلي موثوق لعملية Transfer الناجحة بعد التحقق من المصدر والهدف والعضوية والسلطة.

`IBetrayalLedger.TryRecord` و`CoreComposition.BetrayalLedger` يبقيان BC-05. تغيير سطح الوصول وإنشاء Trusted Handler مسؤولية F-002 بعد عقد D2. هذه المسودة لا تغلق BC-05 ولا تعتبر نقله إغلاقاً.

## 6. Payload Validation وAuthorization

| الطبقة | المسؤولية |
|---|---|
| Transport Host | raw frame/serializer quotas، decompression limits، rate limits، credential/session binding، server clock/position |
| Payload Validator | سلامة typed payload وحدوده؛ bounded/synchronous/no-I/O |
| Authorization Policy | أهلية Actor للفعل الآن: membership، phase، player state، role |
| Trusted Handler | تنفيذ mutation بعد handoff موثوق وباستخدام هوية/قياسات خادمية |

في Core، Validator مطلوب كوسيط عند إنشاء payload-validation wrapper، لكن إنشاء wrapper اختياري؛ إنشاء Authorization Service لا يفرض Validator تلقائياً. يبقى قرار إلزام Validator لكل Gameplay Command مفتوحاً. لا تقترح هذه الوثيقة تغيير توقيع API أو كسر التوافق.

## 7. ربط BC وThreats

| BC | النطاق المقترح | الإثبات المطلوب لاحقاً |
|---|---|---|
| BC-01 | كل Gameplay ingress | إثبات عدم استخدام admission دون Policy |
| BC-02 | كل Match Gameplay ingress | إثبات فرض Authorization Policy على كل أمر |
| BC-03 | CMD-01..CMD-08 | إثبات حماية Domain mutators وفصل Host-only operations |
| BC-04 | CMD-01..CMD-05 | إثبات عدم قدرة المستهلك الخارجي على تعديل collections؛ يتطلب D-03 |
| BC-05 | أثر CMD-01 | إثبات مسار Betrayal الموثوق ضمن F-002؛ لا يُغلق بالنقل |
| BC-06 | CMD-01 وCMD-07 | إثبات تجاهل claimed distance/time واستخدام Host؛ مواءمة الوقت/التسلسل ضمن D2 |
| BC-07 | CMD-01..CMD-04 | إثبات immutable payload أو exclusive ownership وإعادة التحقق |
| BC-08 | CMD-01..CMD-04 | إثبات تركيب Validator لكل أمر معتمد ورفض payload غير صالح |

كل BC مرتبط بتهديداته في جرد F-001 ونموذج التهديد. نجاح الاختبارات وحده لا يغلق BC؛ يلزم إثبات حدود الوصول الفعلية ومسار ingress.

## 8. توضيحات مؤجلة

- **BC-03:** الجهات غير الموثوقة تشمل مستهلك Domain Assembly الخارجي القادر على امتلاك مرجع Match/Player واستدعاء public mutators. لا يعني ذلك وجود وصول Client شبكي حالياً؛ Transport Runtime غير موجود. عند بنائه يصبح Client عبر Transport جهة غير موثوقة إضافية.
- **BC-08:** Validator مطلوب في توقيع إنشاء wrapper، لكن wrapper نفسه اختياري في composition. تحديد إلزامه لكل أمر قرار تكوين مفتوح؛ لا تغيير API هنا.
- **D2 / ADR-101:** حُسمت Option A لربط Core ActorId بهوية Domain Guid، وملكية Host للساعة، وفصل RequestId عن CommandSequenceId، وترتيب Domain events canonical. ما زال التنفيذ يحتاج credential-verified session→actor binding، كما تبقى قيمة `tickInterval` وepoch/overflow/restart وتكامل النقل مسائل مستقلة مفتوحة.
- **D-03 وF-003/D-04:** لا تغيير في public Domain API أو retention/eviction أو ضمان replay دائم هنا.

## 9. موافقات مالك المنتج المطلوبة

يلزم قرار موثق على:
1. قائمة أوامر اللاعب CMD-01..CMD-04.
2. CMD-05..CMD-08: أوامر داخلية أم عمليات Runtime فقط.
3. Policy والجهة المخولة باستدعاء كل أمر (Client/Host/Server).
4. تسمية CMD-01 (TransferSuffering/TransferDebuff/غيرهما) وتحديد أن الأثر Debuff أم Vitality.
5. قواعد التصويت وSpirit وEcho والتلميحات غير المحسومة.
6. إلزام Payload Validator لكل Gameplay Command.
7. الأسماء النهائية، أو إبقاء Proposed مع تاريخ مراجعة.

## 10. بوابة المرحلة 2

**الحالة: PENDING_OWNER_APPROVAL.** الوثيقة جاهزة للعرض على مالك المنتج ولا تمثل موافقته.

لا تبدأ F-001-C ولا تنشئ Policies/Handlers ولا تعدل `MatchCommandAuthorizationService` قبل موافقة المالك الموثقة على القائمة والسياسات والجهات المخولة والأسماء النهائية أو استمرار Proposed مع تاريخ مراجعة. لا تُرقّى هذه الوثيقة إلى ACCEPTED بمجرد مراجعة الموجّه أو نجاح CI.
