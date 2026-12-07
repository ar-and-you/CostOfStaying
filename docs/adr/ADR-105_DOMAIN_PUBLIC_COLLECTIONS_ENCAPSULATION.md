# ADR-105 — تغليف مجموعات Domain العامة: المجمّع هو الوحيد المعدِّل (تسجيل قرار D-03 النافذ)

> **تنبيه حوكمي:** هذا السجل **ACCEPTED** وقّعه المالك بصيغة ADR في 2026-12-07 وفق تفويضه المكتوب (سجل الاعتماد: [PR الاعتماد](https://github.com/ar-and-you/CostOfStaying/pull/107)؛ دمج 44eeb1c7f). القرار الذي يسجله نافذ ومنفذ: موثق كقرار مصدر في [D-03](../decisions/D-03_DOMAIN_ENCAPSULATION.md) (القسم 0)، والتنفيذ مدمج على `main` عبر [PR #106](https://github.com/ar-and-you/CostOfStaying/pull/106). الرقم `105` وفق مخطط الترقيم `101+` المعتمد في [ADR-102](ADR-102_ADR_NUMBERING_AND_ARCHIVE_CONFLICTS.md)؛ ولا يعيد استخدام أي رقم أرشيفي (`001–028` محجوز).

**الحالة:** ACCEPTED (اعتماد المالك: 2026-12-07؛ سجل الاعتماد: [PR #107](https://github.com/ar-and-you/CostOfStaying/pull/107)) | **التاريخ:** 2026-12-07 (قرار المصدر: 2026-12-07) | **المالك:** مالك المشروع | **النطاق:** مجموعات Domain العامة الخمس؛ لا يغيّر قواعد اللعب ولا قيم التوازن ولا D-04 ولا حد Domain/Core.

**المرجع المرجعي:** لا مرشح أرشيفي؛ القرار مصدره سجل D-03 الحي بعد تفويض المالك في 2026-12-07، وبوابة `D-03` في [سجل القرارات المفتوحة](../governance/OPEN_DECISION_REGISTER.md) أصبحت `DECIDED_IMPLEMENTED`.

## السياق والمشكلة

1. كانت خمس مجموعات عامة في Domain قابلة للتعديل المباشر من مستهلك خارجي: `Match.Players` و`Match.Events` و`Match.Votes` و`Player.Debuffs` و`Player.CollectedEchoIds`، بما يتيح تجاوز invariants التي يفترض أن يحفظها المجمّع. `Match.ProcessedRequestIds` ليست من ضمنها؛ نوعها `IReadOnlyCollection<string>` وتعيد snapshot.
2. هذا خطر سلامة/اتساق API داخلي، وليس بحد ذاته حدود مصادقة أو أمان بين Client وخادم.
3. كانت البوابة `D-03` مفتوحة (`OPEN_OWNER_DECISION`) في سجل القرارات المفتوحة.
4. في 2026-12-07 فوّض المالك التنفيذ واعتمد القسم 0 من D-03 بعد الرجوع إلى مصادر تصميم .NET (إرشادات المجموعات، CA2227) وقاعدة اتساق المجمّع عند Vernon، ودُمج التنفيذ عبر PR #106 (`refactor(domain): satisfy S1944 and CA1510 on encapsulation guards`).
5. ما زال ناقصاً: سجل ADR قابل للإحالة يوثق القرار المعماري، بمعزل عن وثيقة القرار التفصيلية.

## القرار (نافذ بموجب قرار المالك 2026-12-07؛ PROPOSED بصيغة ADR حتى التوقيع)

1. **المالك الوحيد للتعديل هو المجمّع:** `Match` و`Player` يحتفظان بالمخازن `private`، ولا تُعرض `Dictionary` أو `List` أو `HashSet` قابلة للتعديل على السطح العام.
2. **أنواع القراءة:** `Match.Players` و`Match.Votes` من نوع `ReadOnlyDictionary` معروضة كـ`IReadOnlyDictionary`؛ `Match.Events` و`Player.Debuffs` من نوع `ReadOnlyCollection` معروضة كـ`IReadOnlyList`؛ أغلفة حية فوق المخزن الخاص لا يمكن cast منها إلى النوع القابل للتعديل.
3. **إزالة `Player.CollectedEchoIds` من السطح العام** مع بقاء الاستعلام عبر `HasCollectedEcho` و`CollectedEchoCount`؛ و`Match.ProcessedRequestIds` تبقى snapshot للقراءة.
4. **التوافق:** مستهلكو المستودع (اختبارات Domain ونموذج `CostOfStaying.Playtest` فقط) انتقلت كتاباتهم إلى mutators داخلية مرئية لهذين التجميعين عبر `InternalsVisibleTo` فقط؛ قراءات `Count` والفهرسة و`ContainsKey` والتعداد بقيت.
5. **ما لم يُحسم هنا:** D-04 (سقوف الاحتفاظ)، وقابلية تعديل حقول `Debuff` الداخلية من تجميعات صديقة، ودمج Domain/Core. نجاح الاختبارات لا يعني جاهزية شبكة أو Unity.

## البدائل المدروسة

| البديل | المزايا | المخاطر/العيوب | سبب القبول/الرفض |
|---|---|---|---|
| أ) أغلفة قراءة فقط حية فوق مخازن private (المعتمد/المنفذ) | يحفظ invariants؛ سطح API قابل للتدقيق؛ لا كلفة نسخ لكل قراءة | كتابات الاختبارات والنموذج عبر مسارات داخلية | معتمد بقرار المالك 2026-12-07 ومنفذ في PR #106 |
| ب) snapshots لكل قراءة | عزل كامل عن التغيير اللاحق | كلفة تخصيص لكل قراءة؛ غموض في دلالة الـsnapshot | مرفوض حالياً |
| ج) إبقاء المجموعات القابلة للتعديل | صفر تغيير | يبقي الثغرة مفتوحة ضد invariants | مرفوض |
| د) واجهات انتقالية موازية مع دورة إهمال | توافق مع مستهلكين خارجيين | المشروع ما قبل الإصدار العام ولا يوجد مستهلكون خارجيون؛ الإهمال بلا قيمة | مرفوض حالياً |

## التبعات

- **إيجابية:** حماية invariants على مستوى النوع؛ مسار تعديل واحد موثق داخل المجمّع؛ قابلية اختبار سطح API.
- **سلبية:** كتابات الاختبارات والنموذج تمر عبر mutators داخلية؛ أي مستهلك مستقبلي مقيّد بالواجهات.
- **أمن/خصوصية:** لا أثر مباشر؛ ليست حدود مصادقة بين Client وخادم.
- **صيانة:** أي إضافة مجموعة جديدة تتبع النمط نفسه منذ البداية.

## التنفيذ والتحقق

- **الملفات المتأثرة:** هذا السجل، [فهرس ADR](README.md)، [فهرس الوثائق](../README.md)، [سجل القرارات المفتوحة](../governance/OPEN_DECISION_REGISTER.md). التنفيذ الفعلي في `src/CostOfStaying.Domain/` دُمج عبر PR #106 (merge `caeb1241c`).
- **حدود الوسم:** لا وسم `VERIFIED` هنا: لم تُسجل في هذا السجل نتائج CI بعدد اختبارات على SHA الدمج وفق قاعدة الأدلة 6 في [ADR-103](ADR-103_BRANCH_AND_PR_POLICY.md). الاعتماد الحوكمي منفصل عن أدلة CI.
- **معايير القبول:** توقيع المالك على السجل بصيغة ADR مع تحديث فهرس ADR. **تحقق:** وقّع المالك السجل في 2026-12-07 وفق تفويضه المكتوب، ويحمل هذا PR التحديث على رأس `main` بعد دمج [PR #107](https://github.com/ar-and-you/CostOfStaying/pull/107).

## الترحيل والتراجع

لا ترحيل إضافي. التراجع يتطلب قرار مالك جديداً يعدّل [D-03](../decisions/D-03_DOMAIN_ENCAPSULATION.md) وهذا السجل معاً؛ إعادة فتح السطح العام القابل للتعديل دون قرار موثق غير مسموحة.

## المراجع

- [docs/decisions/D-03_DOMAIN_ENCAPSULATION.md](../decisions/D-03_DOMAIN_ENCAPSULATION.md) — القرار المصدر (القسم 0) والمصادر التصميمية.
- [docs/governance/OPEN_DECISION_REGISTER.md](../governance/OPEN_DECISION_REGISTER.md) — بوابة `D-03` بحالة `DECIDED_IMPLEMENTED`.
- [PR #106](https://github.com/ar-and-you/CostOfStaying/pull/106) — دمج التنفيذ.
- [docs/adr/ADR-103_BRANCH_AND_PR_POLICY.md](ADR-103_BRANCH_AND_PR_POLICY.md) — قاعدة أدلة `VERIFIED`.
- [docs/adr/ADR-102_ADR_NUMBERING_AND_ARCHIVE_CONFLICTS.md](ADR-102_ADR_NUMBERING_AND_ARCHIVE_CONFLICTS.md) — مخطط الترقيم `101+`.
