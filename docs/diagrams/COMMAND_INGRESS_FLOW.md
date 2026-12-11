# تدفق دخول الأوامر من النقل إلى التنفيذ — 2026-12-10

الحالة: مستمد من `src/CostOfStaying.Server.Runtime/MatchCommandIngress.cs` و`MatchMailbox*` و`src/CostOfStaying.Host/TrustedMatchRuntime.cs` على `main`. النتيجات المرسومة هي قيم `CommandIngressResult` الفعلية.

## مخطط التسلسل

```mermaid
sequenceDiagram
    participant C as عميل (غير موثوق)
    participant T as ITransportAdapter
    participant H as المضيف (Auth/Authz)
    participant I as MatchCommandIngress
    participant M as MatchMailbox
    participant R as TrustedMatchRuntime
    participant D as DomainMatch

    C->>T: إطار مُأطَّر
    T->>T: حدود التأطير فقط (لا مصادقة/لا Core)
    T->>H: FrameReceived (نسخة غير قابلة للتغيير)
    H->>H: مصادقة الجلسة + مفتاح جلسة موثوق
    H->>I: TryPost(matchKey, sessionKey, frameBytes, decodedBytes, msg, tokenCost)
    alt إطار أطول من الحد
        I-->>H: FrameTooLarge
    else حمولة مفكوكة أطول من الحد
        I-->>H: DecodedPayloadTooLarge
    else لا صندوق بريد للمفتاح
        I-->>H: MatchUnavailable
    else استهلاك RateLimiter
        I-->>H: RateLimited أو RateLimitCapacityExceeded
    else صندوق بريد
        I->>M: TryPost(message)
        M-->>I: Accepted / Full / ResourceLimit / Completed
        I-->>H: Accepted / MailboxFull / PendingCommandBudgetExceeded / MailboxCompleted
    end
    I->>I: ServerRuntimeTelemetry.RecordCommandIngress(result, pending)
    Note over M,R: الصندوق يحفظ الأعمال فقط — لا تنفيذ هنا
    R->>R: سحب الأعمال بالترتيب داخل حلقة اللاعب الوحيدة
    R->>D: Execute(operation) — عملية واحدة في كل مرة
    D-->>R: Result / أحداث Domain
```

## بوابات الرفض بالترتيب الفعلي

الترتيب في `MatchCommandIngress.TryPost` حصري ومتسلسل:

1. `AllowsFrameLength` → `FrameTooLarge`
2. `AllowsDecodedPayloadLength` → `DecodedPayloadTooLarge`
3. `MatchMailboxRegistry.TryGet` → `MatchUnavailable`
4. `SessionCommandRateLimiter.TryConsume` → `RateLimited` ثم `RateLimitCapacityExceeded`
5. `MatchMailbox.TryPost` → `MailboxFull` / `PendingCommandBudgetExceeded` (حد الموارد) / `MailboxCompleted`
6. التسليم إلى `TrustedMatchRuntime` يخضع لـ `ServerResourceBudget` عبر `ResourceLeaseRegistry`.

## قواعد سلامة مسار التنفيذ

- كل النتائج صريحة: لا يوجد مسار صمت؛ كل رفض يسجَّل عبر `ServerRuntimeTelemetry`.
- المؤشرات (Callbacks) على خيوط I/O يجب أن تنسخ الإطار إلى قائمة مضيف مملوكة — يمنع العقد الاتصال بـ Core أو Domain من النقل.
- تنفيذ الأمر يحدث فقط داخل حلقة `TrustedMatchRuntime`؛ الفشل غير المعالج يُهجر عبر `MatchOperationAbandonedException` ولا يُفسد الحالة نصفياً.
- المصادقة والتصريح يسبقان `TryPost`؛ الحارس لا يفكّك الحمولة ولا يعرف معناها (مصالَح مع [كاتالوغ سياسات الأوامر الحساسة](../security/SENSITIVE_COMMAND_POLICY_CATALOG.md)).
