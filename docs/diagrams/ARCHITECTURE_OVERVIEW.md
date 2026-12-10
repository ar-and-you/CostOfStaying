# المخطط العام للمعمارية — 2026-12-10

الحالة: مستمد من الكود الحي على `main` (SHA المرجعي: آخر commit مدمج). هذا المخطط وصفي وليس قراراً معمارياً جديداً؛ المصادر المعتمدة تبقى [المعمارية التقنية المقترحة](../architecture/TECHNICAL_ARCHITECTURE.md) و[حدود Domain وCore](../architecture/DOMAIN_CORE.md) و[عقد حد تشغيل الخادم](../architecture/HOST_RUNTIME_BOUNDARY.md).

## طبقات النظام وحدود الثقة

```mermaid
flowchart TB
    subgraph CLIENT["عميل Unity — غير منفذ (Phase 6)"]
        UI["واجهة اللعب والتنبؤ المحلي"]
    end

    subgraph TRANSPORT["طبقة النقل — ITransportAdapter (تنفيذ غير منفذ)"]
        TA["إطارات UDP/WS + تحديد حجم الإطار فقط.<br/>لا مصادقة، لا حالة لعب، لا استدعاء Core"]
    end

    subgraph SERVER_RUNTIME["src/CostOfStaying.Server.Runtime — حدود النقل المحايدة"]
        INGRESS["MatchCommandIngress: حدود الحمولة + RateLimiter + صندوق بريد"]
        MAILBOX["MatchMailbox + MatchMailboxRegistry"]
        BUDGET["ServerResourceBudget + ResourceLeaseRegistry"]
    end

    subgraph HOST["src/CostOfStaying.Host — المضيف الموثوق"]
        IMR["IdentityMappingRegistry: ربط هويات Core بـ Domain"]
        TMR["TrustedMatchRuntime: حلقة اللاعب الوحيدة + صندوق أعمال"]
    end

    subgraph CORE["src/CostOfStaying.Core — منطق التطبيق"]
        LIFECYCLE["MatchLifecycle + SessionLifecycle"]
        REGISTRIES["سجلات هوية فقط: MatchPlayerRegistry،<br/>ConnectionSessionRegistry، CommandSequenceTracker"]
        VITALITY["VitalityAccount + BetrayalLedger + PlayerGameplayState"]
        AUTHZ["MatchCommandAuthorizationContext"]
    end

    subgraph DOMAIN["src/CostOfStaying.Domain — محاكاة نقية حتمية"]
        MATCH["Match + Player + Intent + MatchConfig"]
        EVENTS["DomainEvent + Debuff + Clock"]
    end

    UI -->|إطار مُأطَّر| TA
    TA -->|ConnectionOpened / FrameReceived| INGRESS
    INGRESS -->|قبول/رفض صريح| MAILBOX
    MAILBOX -->|أعمال مُرتَّبة| TMR
    BUDGET -.حدود الموارد.-> MAILBOX
    TMR --> IMR
    TMR -->|تنفيذ عملية واحدة في كل مرة| MATCH
    TMR --> LIFECYCLE
    REGISTRIES --> TMR
    AUTHZ --> TMR
    VITALITY --> MATCH
    LIFECYCLE --> MATCH
```

## قواعد الحدود المستمدة من الكود

1. `ITransportAdapter` وثيقة العقد في `src/CostOfStaying.Server.Runtime/ITransportAdapter.cs` تمنع صراحةً المصادقة أو تعديل حالة Core/Domain داخل طبقة النقل، وتُلزم باستخدام `MonotonicConnectionIdSource` الخاص بالمضيف دون قبول معرّف رقمي من العميل.
2. `MatchCommandIngress` لا يفكّك أو يصادق أو يُصرّح؛ يطبّق حرّاس ما بعد المصادقة فقط (حدود الإطار، الحمولة المفكوكة، معدل الجلسة، سعة صندوق البريد) ويعيد `CommandIngressResult` صريحاً.
3. `TrustedMatchRuntime` يملك الحلقة الوحيدة للاعب المباراة: كل عمليات اللاعب تمرّ عبر `TryAddPlayer`/`TryStartMatch`/`TryTick`/`TryExecuteForActor`، والفشل غير المعالج يُهجر العملية عبر `MatchOperationAbandonedException`.
4. Core يفرض انتقالات الطور (`MatchLifecycle.CanTransition`) ويحفظ سجلات هوية فقط؛ حالة الحيوية والمديونية تعيش في كيانات Core المستقلة عن عضوية السجلات (PR #121).

## مسار قرار معمارٍ مفتوح

- اختيار نقل العميل (Unity NGO/FishNet مقابل LiteNetLib/WebSocket) مؤجَّل على قرار D2/D5b/D6 — راجع [مراجعة المتخصصين الخارجيين 2026-12-10](../research/EXTERNAL_SPECIALIST_REVIEW_2026-12-10.md) و[معمارية الشبكة المقترحة](../architecture/NETWORK_ARCHITECTURE.md).
