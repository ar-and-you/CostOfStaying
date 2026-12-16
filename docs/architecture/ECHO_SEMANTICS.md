# دلالات Echo في Domain — جرد مرجعي حي (مدخل قرار ADR-110)

> **الغرض والنطاق:** هذا المستند **جرد وقائع من الكود الحي** على `main` (SHA `f76f27c`) ليكون مدخل قرار المالك على [مسودة ADR-110 (PR #154)](https://github.com/ar-and-you/CostOfStaying/pull/154) (PROPOSED — تكافؤ Echo بين Domain وMatchSim). لا يقرر شيئاً ولا يعدّل أي سلوك. كل بند موثق بإسناد ملف/سطر.

## 1. نقطة الدخول الوحيدة: `Match.CollectEcho`

المصدر: `src/CostOfStaying.Domain/Match.cs:663–679`

```csharp
public bool CollectEcho(Guid playerId, string echoId)
```

| الشرط (بترتيب الفحص) | النتيجة |
|---|---|
| `!IsGameplayActive` أو `IsSimulationCatchUpPending` أو `echoId` فارغ/أبيض | رفض صامت — `false` بلا حدث |
| اللاعب غير موجود في `Players` | رفض صامت |
| `player.State != PlayerState.Spirit` | رفض صامت — **الأرواح فقط تجمع** |
| `player.HasCollectedEcho(echoId)` — التكرار | رفض صامت — **كل echo يُجمع مرة واحدة لكل روح** |

عند القبول (بالترتيب الحرفي):
1. `player.RememberCollectedEcho(echoId)` — إضافة إلى `HashSet<string>` بمقارن `Ordinal` (`Player.cs:15,121–123`).
2. `player.EchoFragments += 1` (`Player.cs:48`).
3. `player.WitnessScore += 1` (`Player.cs:49`) — مع تعليق الكود: «1:1 for MVP; balance may change after playtest». **هذه قيمة توازن-ملاصق: تُنسخ كما هي في أي نمذجة ولا تُعدَّل هنا.**
4. بث حدث `DomainEventKind.EchoCollected` (`DomainEvent.cs:17`) بحمولة: `playerId` + `detail = echoId` (بلا `targetId`).
5. إرجاع `true`.

## 2. خصائص بنيوية مهمة للتكافؤ

- **معرّفات Echo قادمة من الخارج**: لا يوجد في Domain أي مولّد أو جدولة لظهور echoes — `echoId` سلسلة يوردها المستدعي (Host). أي نمذجة في المحاكي يجب أن تعامل echoIds كمدخلات سيناريو صريحة (actions)، لا كأحداث ذاتية.
- **العدادات غير مربوطة بشروط النهاية**: `EvaluateEndConditions` (`Match.cs:703–764`) يقرر `MutualCollapse`/`LastSurvivor`/`Draw`/`TimeLimit` من `AliveCount` والوقت فقط — `EchoFragments`/`WitnessScore`/`CollectedEchoCount` عدادات مكشوفة لقواعد مستقبلية/عرض، **ليست** شرط فوز/خسارة اليوم.
- **التغليف**: `CollectedEchoCount` إسقاط قراءة فقط (`Player.cs:53`) وفق [ADR-105](../adr/ADR-105_DOMAIN_PUBLIC_COLLECTIONS_ENCAPSULATION.md)؛ المجموعة الداخلية `_collectedEchoIds` خاصة.
- **أثر الزمن**: لا يوجد cooldown ولا طابع زمني على جمع Echo (بعكس `TrySendHint` — انظر §4). الجمع لحظي داخل الـ tick المستدعى.

## 3. دلالات المقارنة المطلوبة من أي نمذجة MatchSim مستقبلاً

1. نفس شروط الرفض الخمسة بالترتيب نفسه (رفض صامت بلا حدث).
2. نفس تتابع الآثار: remember → `EchoFragments+1` → `WitnessScore+1` → حدث `EchoCollected`.
3. الحدث بلا `targetId` و`detail = echoId` حرفياً.
4. منع التكرار لكل (playerId, echoId) وليس عالمياً — نفس echoId يمكن لروحين مختلفتين جمعه (المجموعة لكل لاعب).
5. echoIds تأتي من actions السيناريو فقط.

## 4. مرجع مقارن: `Match.TrySendHint` (للفرق بين الآليتين)

المصدر: `src/CostOfStaying.Domain/Match.cs:681–701` — الأرواح فقط؛ cooldown من `MatchConfig.HintCooldownSeconds` (فحص `now - LastHintAtSeconds < cooldown - 1e-9`)؛ يحدّث `LastHintAtSeconds` ويبث `DomainEventKind.HintSent` (`DomainEvent.cs:18`) بـ `detail = hintText`. MatchSim يملك أصلاً `hintCooldownSeconds` في presets (`tools/balance_simulator/simulate.py:36,71`) — أي Hint أقرب للتكافؤ من Echo.

## 5. التغطية الاختبارية الحالية في Domain

- `tests/CostOfStaying.Domain.Tests/SpiritTests.cs:43–47` — العدادات بعد الجمع.
- `tests/CostOfStaying.Domain.Tests/SecurityTests.cs:176` — رفض الجمع خارج حالة Spirit/التكرار.
- `tests/CostOfStaying.Domain.Tests/AggregateCollectionEncapsulationTests.cs:96–100` — تغليف المجموعات وفق ADR-105.

## 6. ما لا يغطيه هذا الجرد (حدود صريحة)

- لا يوثق آلية ظهور/توزيع echoes (غير موجودة في Domain إطلاقاً — قرار Host مستقبلي).
- لا يغير أي قيمة أو سلوك؛ إنه مدخل قرار فقط. اعتماد نمذجة MatchSim يبقى معلقاً على موافقة المالك على [مسودة ADR-110 (PR #154)](https://github.com/ar-and-you/CostOfStaying/pull/154) وعلى دمج جناح parity (PR #150) ليكون صافي الأمان قائماً.
