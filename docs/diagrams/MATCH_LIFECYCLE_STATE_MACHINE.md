# آلة حالات دورة حياة المباراة — 2026-12-10

الحالة: مستمد مباشرةً من `src/CostOfStaying.Core/Domain/MatchLifecycle.cs` على `main`. الانتقالات المرسومة هي الانتقالات الوحيدة التي يقبلها `MatchLifecycle.CanTransition`؛ أي انتقال آخر يعيد `Result.Failure(CoreErrorCode.InvalidState)`.

## مخطط الحالات

```mermaid
stateDiagram-v2
    [*] --> Created : إنشاء المباراة (MatchId صالح)
    Created --> Waiting : TryTransition(Waiting)
    Waiting --> Starting : TryTransition(Starting)
    Starting --> Running : TryTransition(Running)
    Running --> VoteOpen : TryTransition(VoteOpen)
    VoteOpen --> Running : TryTransition(Running)
    Running --> Ending : TryTransition(Ending)
    VoteOpen --> Ending : TryTransition(Ending)
    Ending --> Completed : TryTransition(Completed)
    Completed --> [*] : حالة نهائية — لا انتقالات
```

## ملاحظات مستمدة من الكود

1. القيم المرقّمة للأطوار: `Created=0`، `Waiting=1`، `Starting=2`، `Running=3`، `VoteOpen=4`، `Ending=5`، `Completed=6`.
2. `TryTransition` يرفض أولاً أي قيمة غير معرّفة في `MatchPhase` (`CoreErrorCode.InvalidArgument`) ثم أي انتقال غير مرسوم أعلاه (`CoreErrorCode.InvalidState`).
3. `Running ↔ VoteOpen` هي الحلقة الوحيدة ذات العودة في الآلة: فتح التصويت قد يعيد المباراة إلى الجري.
4. `Completed` قبضة `default` في `CanTransition` تُرجع `false` دائماً — الطور النهائي غير قابل للعكس.
5. شروط عدد اللاعبين والمؤقتات والتصويت ونتيجة المباراة ليست في هذه الآلة؛ تُفرض في خدمات التطبيق (Core) فوق `TryTransition`.
