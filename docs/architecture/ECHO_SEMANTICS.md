# دلالات Echo في Domain — جرد مرجعي حي (مدخل قرار ADR-110)

> **الغرض والنطاق:** هذا المستند **جرد وقائع من الكود الحي** على `main` عند SHA `c286fcf340a4b268f22061e2cf7300eb93546ead` (2026-12-18)، ليكون مدخلاً لمراجعة [مسودة ADR-110](../adr/ADR-110_ECHO_PARITY_DESIGN.md) (PROPOSED — تكافؤ Echo بين Domain وMatchSim). لا يقرر شيئاً ولا يعدّل أي سلوك. يجب تحديث SHA ومراجع الأسطر عند إعادة استخدام الجرد على رأس لاحق.

## 1. نقطة الدخول الوحيدة: `Match.CollectEcho`

المصدر: `src/CostOfStaying.Domain/Match.cs:670–686` عند SHA المذكور أعلاه.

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
- **العدادات غير مربوطة بشروط النهاية**: `EvaluateEndConditions` (`Match.cs:710–767`) يقرر `MutualCollapse`/`LastSurvivor`/`Draw`/`TimeLimit` اعتماداً على عدد الأحياء والوفاة والوقت وVitality — لا يستخدم عدادات Echo شرطاً للفوز أو الخسارة.
- **التغليف**: `CollectedEchoCount` إسقاط قراءة فقط (`Player.cs:53`) وفق [ADR-105](../adr/ADR-105_DOMAIN_PUBLIC_COLLECTIONS_ENCAPSULATION.md)؛ المجموعة الداخلية `_collectedEchoIds` خاصة.
- **أثر الزمن**: لا يوجد cooldown ولا طابع زمني على جمع Echo (بعكس `TrySendHint` — انظر §4). الجمع لحظي داخل الـ tick المستدعى.

## 3. دلالات المقارنة المطلوبة من أي نمذجة MatchSim مستقبلاً

1. نفس مجموعات الرفض الأربع بالترتيب نفسه (رفض صامت بلا حدث). المجموعة الأولى تضم ثلاثة شروط مستقلة: اللعب نشط، ولا يوجد catch-up pending، و`echoId` غير فارغ/أبيض؛ تليها مطابقة اللاعب، ثم كونه Spirit، ثم منع التكرار.
2. نفس تتابع الآثار: remember → `EchoFragments+1` → `WitnessScore+1` → حدث `EchoCollected`.
3. الحدث بلا `targetId` و`detail = echoId` حرفياً.
4. منع التكرار لكل (playerId, echoId) وليس عالمياً — نفس echoId يمكن لروحين مختلفتين جمعه (المجموعة لكل لاعب).
5. echoIds تأتي من actions السيناريو فقط.

## 4. مرجع مقارن: `Match.TrySendHint` (للفرق بين الآليتين)

المصدر: `src/CostOfStaying.Domain/Match.cs:688–704` — الأرواح فقط؛ cooldown من `MatchConfig.HintCooldownSeconds` (فحص `now - LastHintAtSeconds < cooldown - 1e-9`)؛ يحدّث `LastHintAtSeconds` ويبث `DomainEventKind.HintSent` (`DomainEvent.cs:18`) بـ `detail = hintText`. يقرأ المحاكي `hintCooldownSeconds` من preset ويضع قيمة افتراضية (`tools/balance_simulator/simulate.py:30,81`)؛ لا يعني ذلك أن كل دلالات Hint متطابقة.

## 5. التغطية الاختبارية الحالية في Domain

- `tests/CostOfStaying.Domain.Tests/SpiritTests.cs:39–55` — Spirit يجمع مرة واحدة، واللاعب Alive يُرفض.
- `tests/CostOfStaying.Domain.Tests/SecurityTests.cs:164–177` — رفض Echo بعد اكتمال المباراة فقط؛ لا يختبر رفض غير Spirit أو التكرار.
- `tests/CostOfStaying.Domain.Tests/AggregateCollectionEncapsulationTests.cs:96–100` — تغليف المجموعات وفق ADR-105.

## 6. ما لا يغطيه هذا الجرد (حدود صريحة)

- لا يوثق آلية ظهور/توزيع echoes (غير موجودة في Domain إطلاقاً — قرار Host مستقبلي).
- لا يغير أي قيمة أو سلوك؛ إنه مدخل قرار فقط. اعتماد نمذجة MatchSim يبقى معلقاً على موافقة المالك على ADR-110 وعلى معالجة ودمج جناح parity في PR #150.
