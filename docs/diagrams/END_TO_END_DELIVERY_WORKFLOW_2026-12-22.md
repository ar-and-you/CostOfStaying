# مخططات التنفيذ والتسليم — 2026-12-22

هذه المخططات تشرح العملية المقترحة وتستند إلى سياسات المستودع وملف التنفيذ المرحلي. ليست إعلاناً أن جميع الأنظمة موجودة أو أن مراحل Unity/Android/Production قد نُفذت.

## 1. مسار التغيير من الفكرة إلى main

```mermaid
flowchart LR
    A[Issue / Gap] --> B[Baseline + ADR review]
    B --> C[Research / Expert gate]
    C --> D[Spike or implementation]
    D --> E[Branch]
    E --> F[Pull Request to main]
    F --> G[CI checks]
    G --> H[Code / Security / License review]
    H --> I{Accepted?}
    I -- No --> J[Fix / Close / Record blocker]
    I -- Yes --> K[Merge]
    K --> L[Delete short-lived branch]
    L --> M[Record SHA + evidence]
```

## 2. الحدود المعمارية المستهدفة

```mermaid
flowchart TB
    subgraph Client["Unity Android / iOS / PC"]
      UI[UI + Input + 3D]
      NET[Network adapter]
      UI --> NET
    end
    subgraph Transport["Transport / Relay - not selected"]
      T[NGO / Mirror / approved adapter]
    end
    subgraph Server["Trusted .NET Host"]
      AUTH[Credential + session binding]
      IN[Typed command ingress]
      MB[Bounded single-writer mailbox]
      RT[TrustedMatchRuntime]
      AUTH --> IN --> MB --> RT
    end
    subgraph Rules["Game authority"]
      DOMAIN[CostOfStaying.Domain]
      CORE[CostOfStaying.Core contracts/projections]
      RT --> DOMAIN
      RT --> CORE
    end
    NET <--> T
    T <--> AUTH
    DOMAIN --> SNAP[Authoritative snapshot/events]
    SNAP --> T
```

**مهم:** الرسم يوضح التصميم المقصود، وليس كل ما تم تنفيذه. لا يوجد حالياً Unity network adapter أو transport ingress production-ready أو backend deployment.

## 3. مسار التنفيذ حسب البوابات

```mermaid
flowchart TD
    P0[Phase 0: ownership, visibility, branches] --> P1[Phase 1: Host / Domain invariants]
    P1 --> P2[Phase 2: transport spikes]
    P2 --> ADR{ADR-107 accepted?}
    ADR -- No --> HOLD[No provider integration]
    ADR -- Yes --> P3[Phase 3: Unity vertical slice]
    P3 --> ANDROID[Android IL2CPP + device QA]
    ANDROID --> P4[Phase 4: backend evaluation]
    P4 --> P5[Phase 5: 3D/audio assets]
    P5 --> P6[Phase 6: privacy + human playtests]
    P6 --> P7[Phase 7: release readiness]
```

## 4. بوابة اختيار الشبكة

```mermaid
flowchart TD
    A[Fix Editor version] --> B[Check license]
    B --> C{License acceptable?}
    C -- No --> X[Exclude / legal review]
    C -- Yes --> D[Build identical prototype]
    D --> E[4-player authoritative scenario]
    E --> F[Latency / loss / reconnect / CPU / GC]
    F --> G[Android IL2CPP build]
    G --> H[Security + expert review]
    H --> I{Evidence sufficient?}
    I -- No --> D
    I -- Yes --> J[ADR-107 recommendation]
    J --> K[Owner approval]
```

## 5. دليل تنفيذ الأدوار

| الدور | المدخل | المخرج |
|---|---|---|
| Auditor | SHA, tree, PRs, workflow runs | baseline evidence |
| Architect | ADRs, code contracts | architecture review / ADR proposal |
| Supply-chain reviewer | manifests, lockfiles, licenses | dependency and license report |
| Network engineer | same prototype on candidate transports | benchmark |
| Unity/Android engineer | Editor version, device matrix | build + profiler evidence |
| QA | acceptance criteria and build | test report |
| Legal/privacy reviewer | licenses, data map, consent flow | written review |
| Release owner | all approved evidence | release decision |

## 6. الحالات القياسية

- `PROPOSED`: فكرة أو تصميم غير معتمد.
- `CANDIDATE`: خيار مرشح للقياس.
- `LEGAL HOLD`: لا دمج قبل رأي قانوني.
- `IMPLEMENTED`: الكود موجود.
- `VERIFIED`: الاختبار نجح على SHA موثق.
- `APPROVED`: قرار صاحب الصلاحية موثق.
- `BLOCKED`: يوجد مانع محدد.
- `DEFERRED`: مؤجل لمرحلة لاحقة.

لا تستخدم `VERIFIED` أو `APPROVED` لمجرد وجود وثيقة أو نجاح CI جزئي.
