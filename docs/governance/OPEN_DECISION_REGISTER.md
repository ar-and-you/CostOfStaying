# ملحق حالة D3 — 2026-11-30

> تحديث حي فوق لقطة السجل المؤرخة 2026-11-27 أدناه؛ لا يغير التاريخ أو القرارات السابقة.

| البند | الحالة الحالية | الدليل والمتبقي |
|---|---|---|
| Repository ruleset | NOT VERIFIED — CONFLICTING SNAPSHOTS | سجل سابق في هذه الوثيقة ذكر ruleset `main` ID `28387274` بحالة `active`. لكن فحص GitHub API بتاريخ 2026-12-06، مع `includes_parents=true`، أعاد قائمة rulesets فارغة. لا يمكن اعتبار اللقطة السابقة وصفاً للحالة الحالية؛ يلزم تحقق إداري مباشر لحسم التعارض. |
| Required status checks | NOT VERIFIED — NO CURRENT ENFORCEMENT EVIDENCE | بيانات فرع `main` أعادت `protected=false`، واستعلام rulesets أعاد `[]`. تعذر قراءة endpoint التفصيلي لحماية الفرع بسبب `403`. لا يوجد دليل متاح يثبت أن required checks مفروضة حالياً؛ يلزم مسؤول المستودع للتحقق/التفعيل. |
| Legacy branch protection | UNKNOWN | endpoint التفصيلي أعاد 403 للتكامل المتاح؛ لا يجوز استنتاج الحالة من هذا الرد. |
| Organization inherited rulesets | NOT VERIFIED | استعلام rulesets مع `includes_parents=true` أعاد قائمة فارغة؛ لا تتوفر قراءة إدارية مستقلة تؤكد الإعدادات الفعالة. |
| Human approval | OPEN | تبقى المراجعة البشرية مطلوبة وفق سياسة المشروع؛ لا يوجد دليل متاح يثبت أن GitHub يفرضها حالياً عبر ruleset. |

**حالة D3 الإجمالية: BLOCKED — SETTINGS UNVERIFIED.** لا دمج حتى يتحقق مسؤول المستودع من القواعد الفعالة ويفرض الفحوص المطلوبة والمراجعة المناسبة. لم تتغير إعدادات GitHub من خلال هذه المراجعة.

---

# سجل القرارات المفتوحة وبوابات الاعتماد

**تاريخ اللقطة:** 2026-12-01  
**المرجع:** main  
**الحالة:** سجل تجميعي للتتبع فقط؛ ليس ADR ولا موافقة على أي قرار.

يمنع هذا السجل تحويل المقترحات أو التنفيذ التاريخي أو نتائج المحاكاة إلى سياسة نافذة. الإغلاق يتطلب قرار مالك مكتوباً، مع تحديث المصدر الحاكم والفهرس والأدلة.

## ملحق حالة D3 والأدلة التشغيلية — 2026-12-19

هذا الملحق يحدّث حالة إعدادات GitHub فقط ولا يعيد كتابة اللقطات التاريخية أو يحسم قرارات المنتج. أصبح D3 **POLICY ACTIVE / PROTECTION VERIFIED** بعد قراءة حماية `main` مباشرةً: PR إلزامي، `strict=true`، والإنفاذ على المسؤولين مفعّل، والدفع القسري والحذف ممنوعان. توجد ثمانية فحوص إلزامية، وعدد الموافقات المطلوبة صفر؛ الأسماء الدقيقة موثقة في [سجل الحالة التشغيلية](../operations/REPOSITORY_STATE_2026-12-19.md). إعداد حذف الفروع بعد الدمج مفعّل.

أعاد `vulnerability-alerts` الرمز 204 وأعاد `automated-security-fixes` القيمة `true`. لكن قوائم Dependabot وCode Scanning وSecret Scanning أعادت 403؛ محتواها وعدد التنبيهات غير معلومين، فلا تسجل على أنها خالية.

تظل Issues #30 و#66 مفتوحة لأعمال Host/transport والقرارات المعلقة (typed gameplay handlers محجوبة ببوابة F-001-B، واختيار مزود الإنتاج محجوب بـADR-107 PROPOSED وD5a/D5b، وسياسة reconnect محجوبة بـD-R3). أُغلقت #33 (harness النقل الحتمي + اختبارات no-half-applied-state عبر PR #175) و#34 (benchmark حتمي مع evidence artifact في CI وسجل قرار عبر PR #176) و#144 (إعادة ترقيم ADR-105 المكرر إلى ADR-107 عبر PR #141) و#146 (تدقيق مكتمل استُبدل بتحقق أحدث على `efbe314`). تبقى D-R1..D-R7 وD-04/F-003 وF-001-B وD5a/D5b وD6 وD9 وغيرها مفتوحة كما يحدد السجل؛ لا يجيز هذا الملحق تنفيذ قرار لعب أو مزود إنتاجي.

## أحدث إعادة تحقق D3 — 2026-12-27

هذا التحديث ينسخ الحالة الإدارية الحية من GitHub API، وهو أحدث من ملحق 2026-12-19 الذي سجل حماية فعالة. لا يحذف اللقطة التاريخية؛ بل يوضح أنها لم تعد تصف الإعداد الحالي.

- `GET /branches/main`: `protected=false` و`protection.enabled=false`.
- `protection.required_status_checks.enforcement_level=off` مع `contexts=[]` و`checks=[]`.
- `GET /rulesets?includes_parents=true`: قائمة فارغة `[]`.
- الحالة: **POLICY_DECIDED / SETTINGS_UNVERIFIED**؛ سياسة الفروع وPull Requests نافذة، لكن GitHub لا يظهر حماية فرع أو required checks مفروضة حالياً.
- Issue [#201](https://github.com/ar-and-you/CostOfStaying/issues/201) يتتبع إجراء المسؤول لإعادة الحماية. تنص المهمة على عدم دمج طلبات السحب قبل إعادة تفعيل القاعدة والتحقق منها.
- لم يتم تغيير إعدادات الحماية أو rulesets من هذه المراجعة. نجاح CI على PR لا يعوّض غياب الحماية الإدارية ولا يجيز الدفع المباشر.

## 1. بوابات التنفيذ D0–D9

| البوابة | الحالة | الدليل/المتبقي |
|---|---|---|
| D0 — توثيق مسارات الشبكة والخادم كتوجهات مقترحة | COMPLETE | ROADMAP يصف Unity/network/server كمسارات مستقبلية لا كتنفيذ قائم |
| D1 — مصالحة واعتماد ADR catalogue | CLOSED_RECONCILED | اعتمد المالك قواعد المصالحة في `docs/adr/README.md`: إبقاء ADR-005 الأولى كأرشيف مستبدل، وإعادة ترقيم نسخة Core executable boundary فقط عند استيراد مستقبلي، وحجز ADR-024 كفجوة، وعدم استيراد أي ADR حالياً؛ الأرشيف محفوظ دون حذف. لا يعني الإغلاق قبول ADR أو مرشح. اعتماد ADR-102/103/104 في 2026-12-07 قرار مالك مستقل عن هذا الإغلاق. |
| D2 — عقد Domain/Core وVitality/lifecycle | CLOSED_DECIDED (2026-12-07) | Option A للهوية معتمد (Issue #66؛ PR #76)، واعتُمدت توصيات ملحق حسم البنود الستة في ADR-101 (ACCEPTED 2026-12-07): rebuild-on-join للهوية، Domain double مصدر وحيد للـVitality، خريطة lifecycle يقودها Domain، Host يملك الساعة، فصل RequestId عن CommandSequenceId، وترتيب canonical في Domain مع تأجيل persistence/replay إلى بوابة D-04/F-003. لا يجيز الاعتماد ترحيلاً أو دمجاً؛ ذلك قرار منفصل وفق §4 من DOMAIN_CORE.md. |
| D3 — branch protection وسياسة الفروع | POLICY_DECIDED / SETTINGS_UNVERIFIED | GOV-02 وADR-103 يفرضان مسار branch + PR كسياسة مشروع. إعادة التحقق المباشر بتاريخ 2026-12-27 أعادت `protected=false` و`protection.enabled=false` و`enforcement_level=off` و`contexts=[]` و`checks=[]`؛ `rulesets?includes_parents=true` أعاد `[]`. لا توجد حماية إدارية فعالة ظاهرة؛ Issue #201 مفتوح لإعادة تفعيلها والتحقق منها. |
| D4 — قرارات المنتج D-R1..D-R7 | OPEN_OWNER_DECISION | جميع القرارات أدناه مفتوحة |
| D5a — Unity editor/version | OPEN_TECHNICAL_SPIKE | لا Unity project أو prototype؛ لا اعتماد إصدار نهائي |
| D5b — transport/network/authentication boundary | OPEN_TECHNICAL_SPIKE | لا adapter أو credential provider؛ host يجب أن يصادق credentials ويربط account→ActorId، ويضع Pending TTL/rate limits ويغلق الجلسات stale |

تنبيه المرحلة 68: payload validator ينفذ قبل auth admission، لذا يجب أن يبقى bounded/synchronous/no-I/O؛ raw frame/serializer quotas وموثوقية ReceivedAt/ServerTick مسؤولية host قبل استدعاء Core.
| D6 — hosting/operations | OPEN_OWNER_DECISION | لا اختيار مزود أو نموذج نشر أو server runtime |
| D7 — consent/privacy/retention protocol | APPROVED (LIMITED SCOPE) | اعتمد المالك: معرفات جلسات عشوائية دون اسم حقيقي أو بريد؛ حذف طلبات المشاركين والتحقق منها خلال 14 يوماً كحد أقصى؛ السماح بالاحتفاظ بسجلات لعب مجهولة الهوية بصورة غير قابلة للعكس للتحليل والبحث. بقية مسائل الخصوصية/القانون/التشغيل تظل مفتوحة كما هو موضح في D7. |
| D8 — 10 جلسات بشرية وقرار القواعد/التوازن | READY_FOR_DRAFTING | رُفع حجب إعداد مسودة D8 بعد اعتماد نطاق D7. لا يعني ذلك السماح ببدء جلسات بشرية أو جمع بيانات قبل تجهيز آليات الموافقة/الانسحاب/الحذف والتحقق منها واستكمال مراجعات الخصوصية والقانون ذات الصلة. سجلات المحاكاة لا تحتسب جلسات بشرية. |
| D9 — pre-production exit criteria | OPEN | لا توجد حزمة قبول نهائية تثبت جاهزية الإنتاج |

## 2. قرارات المنتج D-R1–D-R7

كلها OPEN حتى اعتماد مالك مكتوب:

| الرمز | القرار المطلوب |
|---|---|
| D-R1 | شرط الفوز والنهاية: LastSurvivor أو TimeLimit أو مزيج محدد |
| D-R2 | حالات اللاعب ودلالات الموت/الإقصاء/Spirit ودورة الحياة |
| D-R3 | الانقطاع وإعادة الاتصال وأثرهما على التصويت والمباراة؛ Core يتطلب SessionId جديداً بعد Disconnected لكنه لا يقرر استعادة Match/roster أو multi-session policy |
| D-R4 | قواعد التصويت والإجماع والمهلة والنتائج الحدية |
| D-R5 | قيم التوازن والاقتصاد ومعدلات/مدد الأنظمة |
| D-R6 | اقتصاد Spirit وتفاعلاته وحدود تأثيره |
| D-R7 | منظور اللاعب/الكاميرا والعرض وتجربة المعلومات |

لا تعتمد هذه القرارات من ADR أرشيفي أو قيمة محاكاة أو سلوك تنفيذ غير موثق كقرار منتج.

## 3. عيوب Domain الهندسية

| الرمز | الحالة | الملخص |
|---|---|---|
| D-01 | FIXED_IN_LIVE | احتساب Debuff حسب مدة نشاطه داخل Tick طويل |
| D-02 | FIXED_IN_LIVE | رفض Debuff/config للقيم غير الصالحة |
| D-03 | DECIDED_IMPLEMENTED | 2026-12-07: المجموعات العامة الخمس أصبحت واجهات قراءة فقط (`ReadOnlyDictionary` / `ReadOnlyCollection`) أو استعلاماً (`HasCollectedEcho`). التعديل بقي داخل المجمّع. D-04 وسقوف الاحتفاظ ما زالت مفتوحة. التفاصيل في `docs/decisions/D-03_DOMAIN_ENCAPSULATION.md`. التسجيل المعماري: ADR-105 (ACCEPTED 2026-12-07). |
| D-04 | OPEN_OWNER_DECISION | Domain Events/RequestIds/EchoIds وCore BetrayalLedger._events/_scores ومدخلات النص/payload بلا سياسة retention/size أو global match cap |
| D-05 | OPEN_OWNER_DECISION | أثر موت/انقطاع اللاعب بعد فتح التصويت |
| D-06 | CLOSED_DECIDED (2026-12-07) | اعتُمدت دلالات skip الحالية (Collapse واحد كحد أقصى لكل لاعب Alive في Tick، وإعادة جدولة دون تعويض الفترات الفائتة) في ADR-106 (ACCEPTED 2026-12-07) للمرحلة السابقة على اللعب البشري؛ القيم الزمنية تبقى PROPOSED FOR PLAYTEST عبر مسار D-R5/D8، وإعادة فتح القرار مشروطة بدليل من 7.2–7.4. |
| D-07 | CLOSED_DECIDED (2026-12-07) | حُسم عبر اعتماد ADR-101 (ACCEPTED 2026-12-07) بملحق حسم البنود الستة؛ خرائط الأنواع والهويات والوقت كما في التوصيات المعتمدة. |
| D-08 | VERIFIED_AT_SHA | RequestId null/empty/whitespace مرفوض؛ Domain CI نجح 62/62 على SHA 94b341a681930e875fdbeee6ff3ccecb77476a14 (run 45919285815). لا يعني ذلك persistence أو concurrent replay guarantees |

D-08 موثق على SHA 94b341a681930e875fdbeee6ff3ccecb77476a14؛ تشغيل Domain CI على هذا الرأس أعاد نجاح 62/62، لذلك جُدد الدليل دون توسيع نطاق الضمان إلى persistence أو concurrency. D-01/D-02 مثبتان باختبارات الانحدار وضمن تشغيل Domain CI نفسه.

## 4. تغطية عقود Core في ADR الأرشيفية 008–020

المرحلة 60 قارنت نصوص الأرشيف مع Core الحي. هذا تقاطع تنفيذ/اختبارات فقط، ولا يحول ADR الأرشيفية إلى قرارات مقبولة على main:

| ADR | وضع Core الحالي | الفجوة المتبقية |
|---|---|---|
| 008 Command envelope/sequence | Implemented + NUnit | التسلسل per-session وفي الذاكرة؛ admission policy ليست اعتماداً منتجياً |
| 009 Match player registry | Implemented + NUnit | membership فقط؛ لا يقرر قواعد lifecycle أو multi-session |
| 010 Session lifecycle | Implemented + NUnit | reconnect policy تحتاج قراراً؛ Disconnected لا يعاد تفعيله |
| 011 Bounded session registry | Implemented + NUnit | سعة التشغيل وسياسة تعدد الجلسات لكل Actor مفتوحة |
| 012 Authenticated command admission | Implemented + NUnit | يعتمد على actor resolved من session؛ لا credential provider |
| 013 Safe session cleanup | Implemented + NUnit | queue/replay cleanup؛ لا persistence |
| 014 Victim scope | VictimId type only | أنواع الضحايا المسموحة ما زالت TBD |
| 015 Command identity/idempotency | Partial | لا CommandId مستقل ولا result store دائم أو idempotency عبر reconnect/restart |
| 016 Connection/session binding | Implemented + NUnit | transport adapter غير موجود؛ mapping in-memory فقط |
| 017 Credential validation/actor binding | Boundary only | لا identity provider أو credential validator أو account-to-ActorId mapping |
| 018 Match roster admission | Implemented + NUnit | لا policy تعدد الجلسات ولا transport routing |
| 019 Match authorization boundary | Generic fail-closed service implemented | لا command-specific gameplay policies معتمدة |
| 020 Typed payload validation | Generic validator gate implemented | لا concrete gameplay DTOs ولا raw frame/serializer quotas داخل Core |

**حالة D1:** CLOSED_RECONCILED. اعتباراً من 2026-12-07 توجد سجلات ADR معتمدة في `docs/adr` على `main` (ADR-101 وADR-102 وADR-103 وADR-104 وADR-105 وADR-106)؛ إغلاق D1 نفسه يثبت قواعد المصالحة والفهرسة فقط ولا يعني قبول أي ADR أرشيفي. بعض نسخ ADR-008..014 تصف APPROVED بموجب ADR-027 داخل الأرشيف، لكن لا تُعامل هذه الحالة الأرشيفية كاعتماد نافذ.

## 5. عقد Queue admission وتنظيف Session

### ملحق سعة Core (المرحلة 64)

- SessionRegistry وMatchPlayerRegistry وConnectionSessionRegistry وCommandAdmissionQueue وCommandSequenceTracker محدودة بسعات صريحة من host.
- BetrayalLedger._events غير محدود، و_scores لا يملك سقفاً مستقلاً؛ exact replay behavior يعتمد على سجل الأحداث.
- لا global active-match cap في CoreComposition، ولا payload size limit داخل TCommand. عولجت فجوة عزل النطاق F-004 في PR #16: `Create(MatchId)` إلزامي، والـcomposition وBetrayalLedger وSessionRegistry وCommandAdmissionQueue تحمل MatchId ثابتاً؛ مصانع connection/admission/authorization/cleanup ترفض session registries أو queues ذات النطاق المختلف. يظل host مسؤولاً عن حد عدد compositions النشطة.
- يلزم host roster/authority validation قبل BetrayalLedger.TryRecord، مع سياسة event retention وmatch concurrency قبل الإنتاج.



مراجعة المرحلة 61 أكدت سلوك التنفيذ والاختبارات التالية:

- CommandAdmissionQueue يفحص صلاحية envelope ثم queue capacity قبل استهلاك sequence؛ FullQueue_RejectsWithoutConsumingSequence يثبت أن نفس sequence يمكن إعادة محاولته بعد زوال backpressure.
- بعد نجاح admission، يستهلك sequence حتى لو رفضت طبقة gameplay الأمر لاحقاً؛ هذا يحمي replay ولا يعني نجاح gameplay command.
- ResetSession يرفض إزالة replay state طالما يوجد command من الجلسة في queue.
- SessionCleanupService يشترط SessionState.Closed، ويستدعي ResetSession، ثم يزيل الجلسة؛ التعليق يلزم host بانتظار اكتمال أي handler سبق dequeue.
- ConnectionAwareSessionCleanupService يمنع التنظيف ما دام session مربوطاً باتصال، ويجب حقنه بنفس ConnectionSessionRegistry الذي تستخدمه ingress.
- الاختبارات تغطي queue full/duplicate/jump، reset مع pending، cleanup قبل/بعد drain، connection binding/detach، وإعادة استخدام سعة tracked sessions.
- هذه الخدمات single-writer/server-serialized؛ لا تدعي thread safety أو persistence أو distributed cleanup.
- MatchCommandPayloadValidationService يعيد التحقق قبل handler handoff لكنه لا ينسخ أو يجمد TCommand؛ يجب أن تكون DTOs immutable أو تنتقل ملكيتها حصرياً إلى host ولا تتغير بعد handoff. حدود frame/serializer تُفرض قبل deserialization.

لا يحتاج هذا الجزء تغييراً حالياً. يبقى transport ingress/egress وin-flight command coordinator وdurable replay store مسؤوليات host مستقبلي.

## 6. فجوات الأدلة الخارجية

- Branch protection: رفض GitHub الدفع المباشر في 2026-12-01 برسالة تاريخية ذكرت 3/3 required status checks؛ لا تثبت هذه الواقعة الإعداد الحالي. فحص 2026-12-06 أعاد `protected=false` وrulesets `[]` حتى مع `includes_parents=true`، بينما أعاد endpoint التفصيلي 403. لذلك لا يوجد دليل متاح على فرض الحماية أو required checks حالياً؛ يلزم تحقق إداري مباشر.
- Dependabot alerts وCode Scanning alerts: لم تتوفر قراءة موثوقة بسبب 403؛ لا تسجلها على أنها خالية.
- Secret scanning/Push protection: آخر حالة موثقة تعود إلى 2026-11-24؛ تحتاج قراءة حديثة.
- CodeQL: سجل التشغيلات يثبت بعض التحليلات على SHAs محددة؛ لا يثبت خلو التنبيهات.
- Unity/Android/server/network: لا runtime أو build فعلي في الشجرة.
- Human playtest: لم تُسجل جلسات بشرية معتمدة؛ بيانات المحاكاة ليست بديلاً.

## 7. قاعدة الإغلاق

1. لا إغلاق بوابة بعبارة أو تعليق داخل كود فقط؛ يلزم مصدر حاكم وقرار موثق عند الحاجة.
2. اعتمد GOV-02 سياسة الفروع وPRs. لا تغيّر إعدادات branch protection أو rulesets أو required checks دون قرار مالك منفصل وصلاحية مناسبة.
3. تغليف مجموعات Domain العامة اعتُمد في D-03 بتاريخ 2026-12-07. لا تغيير retention/caps دون قرار D-04.
4. لا تغيير قواعد التصويت دون قرارات المنتج ذات الصلة D-R3/D-R4. دلالات تأخر Tick الحالية (skip) محسومة في ADR-106/D-06؛ إعادة فتحها تتطلب دليلاً جديداً وقرار مالك جديداً.
5. لا تدمج مشروعي Domain/Core؛ فصل الملكية معتمد في ADR-101. أي ترحيل API أو contract يجب أن يمر بخطة قابلة للتراجع ومراجعة توافق وdeprecation واختبارات انحدار وCI على SHA الدقيق وفق §4 من DOMAIN_CORE.md.
6. لا جمع playtest بشري دون D7، ولا اعتماد التوازن دون D8.

**مصادر التفاصيل:** ADVISORY_PLAN_2026-11-26.md، DOMAIN_DEFECT_REVIEW_2026-11-25.md، STATUS_AND_EVIDENCE.md، DOMAIN_CORE.md، PLAYTEST_PLAN.md، وتقارير المراحل 22 و24 و54–58.


## 8. متابعة حزمة التوثيق والأمن — 2026-11-28

هذه البنود إضافات تتبعية ولا تستبدل القرارات أو البوابات التاريخية أعلاه. يتقاطع F-003 مع D-04 القائم؛ يبقى D-04 مصدر القرار الأصلي للاحتفاظ، بينما يربط F-003 الجرد التشغيلي وخطة المتابعة.

| ID | الموضوع | المالك | تاريخ الاستحقاق | الحالة | مرجع |
|---|---|---|---|---|---|
| F-001 | استكمال Gameplay Authorization: concrete Commands وPolicies وHandlers واختبارات الرفض لكل أمر معتمد | مالك المنتج/المعمارية | TBD | OPEN | تقرير المرحلة 78؛ `docs/security/TRUST_BOUNDARIES.md` |
| F-001-A | مراجعة واكتمال جرد الأوامر والسياسات ومصانع admission ونقاط mutation وbypass candidates | مالك المعمارية؛ المراجع التقني TBD | 2026-11-28 | RESOLVED | اعتماد المراجع البشري على SHA `658a1a2996f75184850648e92f9c89f13941b473`؛ `docs/evidence/F-001_INVENTORY.md` و`docs/evidence/F-001_THREAT_MODEL.md` |
| F-001-B | مراجعة واعتماد كتالوج أوامر Gameplay المقترح قبل أي Policy/Handler | مالك المنتج | TBD | PENDING_OWNER_APPROVAL | [كتالوج Proposed](../decisions/F-001_COMMAND_CATALOG.md)؛ [Commit `bf84a80`](https://github.com/ar-and-you/CostOfStaying/commit/bf84a800e5f530ac1b39ccd2901e17b906cdaa15). تحقق ثلاثي على SHA `bf84a800e5f530ac1b39ccd2901e17b906cdaa15`: Docs `46183054597` SUCCESS؛ Core `46183054573` SUCCESS؛ Domain/Python `46183054552` SUCCESS |
| F-001-C | تعريف Policies وHandlers واختبارات الرفض وإثبات مسارات ingress بعد اعتماد الكتالوج | مالك المعمارية/التنفيذ؛ المالك النهائي TBD | TBD | BLOCKED_PENDING_F-001-B | لا يبدأ قبل موافقة مالك المنتج الموثقة على `docs/decisions/F-001_COMMAND_CATALOG.md` |
| F-002 | Trusted Gameplay Handler لتسجيل Betrayal، مع عقد معتمد لـActorId↔Player.Id وهوية Match | مالك المنتج/المعمارية | TBD | OPEN | تقرير المرحلة 78؛ `docs/security/TRUST_BOUNDARIES.md` |

**ملاحظة تقاطع F-001/F-002:** `IBetrayalLedger.TryRecord` و`CoreComposition.BetrayalLedger` مسجلان كـBC-05 في `docs/evidence/F-001_INVENTORY.md` ويجب أن يشملهما إثبات bypass في F-001. إصلاح صلاحية الكتابة (internal/read-only public contract) وتنفيذ Trusted Handler مسؤولية F-002 بعد اعتماد D2 وكتالوج F-001؛ لا يُعد BC-05 مغلقاً بمجرد نقله إلى F-002.
| F-003 | قرار retention لكل مخزن وربطه بدورة حياة المباراة وإعادة التشغيل وإعادة التشغيل الحرفي؛ مكمل لـD-04 وليس بديلاً عنه | مالك المنتج/التشغيل | TBD | OPEN | D-04؛ `docs/security/GIT_HISTORY_SCAN_PLAN.md` (للفحص التاريخي فقط) |
| F-004 | فرض عزل Match scope داخل CoreComposition وBetrayalLedger وSessionRegistry وCommandAdmissionQueue ومنع cross-match resource reuse | مالك المعمارية/التنفيذ | 2026-12-01 | VERIFIED_ON_SOURCE_SHA | PR #16 head `115408b916b9b22eff862def19fb2958c49c9fef`: Core run `46622079301` SUCCESS؛ Domain/Python `46622079367` SUCCESS؛ Docs `46622079333` SUCCESS؛ Security/Gitleaks/actionlint/zizmor `46622079431` SUCCESS؛ Codacy check `142554723142` SUCCESS. يشمل اختبارات رفض SessionRegistry المشتركة أو غير المطابقة لـMatchId في connection/admission/authorization/cleanup factories، واختبارات queue scope السابقة. Full-history scan skipped على PR عمداً؛ لا يُعد F-004 دليلاً على اكتمال مسح الأسرار. |
| DOC-01 | تسجيل وثيقة المرحلة 78 في فهرس docs وإزالة orphan الذي تسبب في فشل Docs Governance | مالك الحوكمة | 2026-11-28 | RESOLVED | Docs Governance run 46146903123: success على SHA cfa54fcdb415fdd2e4b2298d8ae56265d926bc26 |
| DOC-02 | إنشاء بيان متابعة جديد ببصمات فعلية، دون تعديل MANIFEST.json أو SHA256SUMS.txt التاريخيين | مالك الحوكمة | 2026-11-28 | RESOLVED | `docs/operations/FOLLOWUP_MANIFEST_2026-11-28.md`؛ بصمات SHA-256 مسجلة، والملف التاريخي لم يُمسّ |
| GOV-01 | اعتماد سياسة Direct-to-main وحسم PR #2 | مالك المشروع | 2026-11-29 | CLOSED / SUPERSEDED | قرار تاريخي استمر حتى 2026-12-01؛ أُغلق PR #2 دون دمج، وما زال إغلاقه نافذاً. استُبدلت سياسة الدفع المباشر بقرار GOV-02. |
| GOV-02 | اعتماد فروع العمل وPull Requests إلى main (إعدادات الحماية غير متحققة) | مالك المشروع | 2026-12-01 | APPROVED / ACTIVE | وافق المالك صراحة على PR workflow. رفض GitHub الدفع المباشر وذكر 3/3 checks واقعة تاريخية فقط؛ لقطة 2026-12-06 أظهرت `protected=false` وrulesets فارغة، ولا دليل على required checks مفروضة حالياً. راجع `GIT_POLICY_RESOLUTION.md` و`GIT_AND_MERGE_POLICY.md`. موثق الآن في ADR-103 (ACCEPTED 2026-12-07). |

**حجز المعرفات:** D-09 محجوز لبوابة معايير الخروج من مرحلة ما قبل الإنتاج (Pre-production exit criteria) كما هو مسجل في قسم بوابات التنفيذ D0–D9 أعلاه؛ لا يُعاد استخدامه. D-10 مخصص لتحذيرات XML documentation في Domain.

### D-10 — تحذيرات XML documentation في Domain

| الرمز | الحالة | المالك | الاستحقاق | الوصف والدليل |
|---|---|---|---|---|
| D-10 | OPEN | مالك المعمارية | TBD | خمسة وتسعون تحذيراً من النوع `CS1591` (Missing XML comment) ظهرت في Domain CI على SHA `41c722333597d6dd28d0ddf062be3e564a48bd47`، موزعة على سبعة ملفات: `Clock.cs` (6)، `Debuff.cs` (2)، `DomainEvent.cs` (18)، `Enums.cs` (22)، `Intent.cs` (8)، `Match.cs` (31)، `Player.cs` (8). التشغيل `46150214725` انتهى `SUCCESS`؛ التحذيرات غير حاجزة وليست دليلاً على فشل الاختبارات. يُحدد المالك لاحقاً ما إذا كانت ستُعالج ومتى، دون تحويلها إلى شرط CI أو إصلاح مفترض قبل قرار. |

### قاعدة التحديث

لا تُغلق البنود عند إنشاء الوثائق. يتطلب الإغلاق أدلة مرتبطة بـSHA، ونتائج تشغيل فعلية عند انطباقها، وقرار مالك لأي مسألة منتج/سياسة.

## ملحق اعتماد معماري محدود — 2026-12-06 (Core / Domain Gameplay Authority)

**الحالة التاريخية:** OWNER-APPROVED ضمن نطاق محدود في 2026-12-06. كان هذا الملحق عند اعتماده لا يشكل اعتماداً عاماً لـADR-101 أو D2/D-07؛ وقد استُكمل ذلك لاحقاً باعتماد ADR-101 وتوصيات البنود الستة وإغلاق D2/D-07 في 2026-12-07. تبقى قيوده التنفيذية نافذة بالقدر الذي لا يتعارض مع ADR-101.

اعتمد مالك المشروع صراحةً ما يلي:

1. `Domain.Match` هو المصدر الوحيد والحصري لحالة اللعب وأهلية Gameplay.
2. `Core` مسؤول عن التحقق التقني من الجلسات والاتصالات والمصادقة والهوية وعضوية المباراة وتسلسل/منع إعادة إرسال الأوامر. لا يجوز له استنتاج أهلية Gameplay من `IVitalityAccount` أو من نسخة/إسقاط محلي لحالة اللاعب.
3. لا يُحظر وجود `IVitalityAccount` في Core لأغراض تقنية مبررة، لكن أي استعمال له لا يجوز أن يتحول إلى قرار سماح/رفض Gameplay.
4. يظل `Host` حد الربط بين هوية Core وكيان Domain، ويجب أن يوجه أوامر اللعب إلى Domain ضمن تنفيذ متسلسل لكل مباراة. لا يخلق هذا الاعتماد واجهة استعلام أهلية منفصلة في Core.
5. يجب أن يتحقق Domain من أهلية الأمر وحالته الحالية عند تنفيذ الأمر داخل حد التنفيذ المتسلسل؛ لا يجوز الاعتماد على فحص أهلية سابق قابل للتقادم.
6. يجب أن تأتي إسقاطات حالة اللاعب/المباراة من Domain، لا من حساب Vitality موازٍ في Core.

**قيود الاعتماد وقت صدوره (2026-12-06):** لم يكن يحسم هذا القرار قواعد المنتج D-R1..D-R7، أو سياسة reconnect/retention/tick، أو بقية D2/D-07، ولم يكن يعتمد ADR-101 كاملاً. أُغلقت فجوة D2/D-07 لاحقاً عبر ADR-101؛ أما D-R1..D-R7 وسياسات المنتج/التشغيل المتبقية فتظل خاضعة لسجلاتها الحالية. كما لا يجيز دمج PR #87 أو PR #62. يتطلب التنفيذ اختبارات تثبت عدم وجود قرارات أهلية Gameplay في Core، وبقاء التحقق التقني من العضوية والجلسات سليماً، وعزل المباريات، وعدم استخدام أهلية قديمة بين الفحص والتنفيذ.

**خطة الترحيل:** (أ) فصل سجل عضوية Core عن كائن Vitality؛ (ب) إزالة MatchPhase/PlayerLifecycle من سياق تفويض Core متى كانت تُستخدم لاتخاذ قرار Gameplay؛ (ج) جعل Core يمرر الأمر والهوية الموثوقة فقط؛ (د) ربط Host بـDomain.Match وتنفيذ التحقق والتغيير داخل single-writer boundary؛ (هـ) نقل snapshot/projection إلى مصدر Domain؛ (و) إضافة اختبارات انحدار وتكامل قبل أي ادعاء باكتمال الفصل.
