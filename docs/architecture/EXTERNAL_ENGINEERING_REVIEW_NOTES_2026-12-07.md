# External Engineering Review Notes — 2026-12-07

**Status:** advisory research synthesis; not an approved ADR, external human review, or product decision.

## Scope

This note records specialist primary-source guidance relevant to the remaining Host, mailbox, Domain consistency, retry, and quality-gate work. It does not approve gameplay rules, persistence, reconnect semantics, or a production transport provider.

## Findings from authoritative sources

### 1. Keep one serialized execution owner per match

Microsoft Orleans documents a non-reentrant, turn-based default in which a grain processes one request at a time. Its scheduler executes one work item at a time, while reentrancy permits interleaving and therefore requires stronger invariant reasoning. The relevant lesson is the execution invariant, not a requirement to adopt Orleans.

**Project recommendation:** retain the existing `MatchMailbox<TMessage>` as the lightweight in-process primitive for now. Wire one mailbox consumer to one Host-owned Domain.Match; route every mutation, including Tick, through that consumer. Do not expose the mutable aggregate to transport or other application services. Do not add Orleans merely to obtain a single-writer abstraction; first benchmark the existing implementation and define a distribution requirement.

Sources:

- <https://learn.microsoft.com/en-us/dotnet/orleans/grains/request-scheduling>
- <https://learn.microsoft.com/en-us/dotnet/orleans/implementation/scheduler>
- <https://dotnet.github.io/orleans/docs/resources/best-practices/>

### 2. Preserve explicit backpressure; do not silently drop gameplay commands

.NET Channels supports bounded queues and explicit full modes. Wait applies backpressure; TryWrite returns false when full. The drop modes intentionally discard queued or incoming items.

**Project recommendation:** the current mailbox's bounded capacity plus non-blocking TryPost outcomes (Accepted, Full, ResourceLimit, Completed) is an appropriate fail-explicit contract for gameplay commands. Do not use DropNewest, DropOldest, or DropWrite for authoritative gameplay commands: a dropped command can desynchronize command sequence, acknowledgement, and client expectations. Define caller-visible retry/rejection semantics and telemetry before changing queue policy.

Source:

- <https://learn.microsoft.com/en-us/dotnet/core/extensions/channels>

### 3. Keep consistency inside the Domain aggregate boundary

Microsoft's tactical DDD guidance describes an aggregate as a transactional consistency boundary: invariants that must remain consistent belong within one aggregate operation. Cross-aggregate or cross-store work cannot be assumed to share one transaction.

**Project recommendation:** final gameplay eligibility validation and mutation must happen in one Domain operation while the match mailbox owns the turn. Core session/membership checks are technical gates only. Do not translate PlayerState, MatchState, or Domain Vitality into parallel Core eligibility state. Do not claim rollback merely because execution is serialized.

Source:

- <https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd>

### 4. Retries require application-level idempotency

Orleans' best-practice and FAQ material explicitly warns that at-most-once delivery is not exactly-once processing; network failures can leave callers uncertain whether an operation ran. Retryable operations therefore need idempotency or an application-level deduplication identity, with bounded retry behavior.

**Project recommendation:** preserve the existing per-session command sequence checks, but do not treat them as durable command idempotency. Before enabling retry across reconnect or process restart, decide request identity scope, result retention, persistence, and unknown-outcome reconciliation (D-04 / F-003). A timeout must not trigger an unsafe blind retry.

Sources:

- <https://dotnet.github.io/orleans/docs/resources/best-practices/>
- <https://dotnet.github.io/orleans/docs/resources/frequently-asked-questions/>

### 5. Quality findings must be tied to the exact PR head

Codacy's PR documentation describes analysis against PR commits and notes that inactive PRs may stop being automatically analyzed after 15 days. Its UI distinguishes the latest commit's analysis logs and issue list.

**Project recommendation:** record the exact head SHA for every Codacy/CodeFactor/CodeQL disposition. A historical 0 new issues comment is not evidence for a later head unless the report explicitly identifies that head. Triage critical/high findings individually; do not suppress or mass-fix without review.

Source:

- <https://docs.codacy.com/repositories/pull-requests/>

## Architecture decisions recommended for implementation (not new product decisions)

1. Use the current bounded MatchMailbox as the per-match single-consumer boundary.
2. Make Domain.Match the sole owner of gameplay state and eligibility; keep Core membership identity-only.
3. Use the Host identity mapping registry to resolve authenticated Core actor identity to the Domain player Guid, scoped by match.
4. Execute final Domain validation and mutation inside the mailbox consumer; avoid pre-check/execute TOCTOU.
5. Fail closed on unhandled mutation exceptions. Until a tested transactional/staged-mutation strategy exists, stop the affected match runtime rather than accepting further commands against potentially partial state.
6. Make accepted work completion, abandonment, and unknown outcomes explicit; do not silently discard accepted command completions when a consumer faults.
7. Keep queue limits, active-match limits, and resource leases explicit. Do not invent production capacities without load measurements.
8. Defer Orleans, Redis, EF Core, and any production networking dependency until requirements and benchmark evidence justify them.

## Human specialist review still required

The following items cannot be decided by framework documentation or automated tests:

- **Product/gameplay:** command catalog and eligibility rules (F-001-B), vote/disconnect effects (D-R3/D-R4), Spirit/Echo rules, balance and playtest criteria (D-R5..D-R7).
- **Domain API/consistency:** D-03 collection encapsulation is accepted and implemented (ADR-105); remaining work is immutable Host projections, safe operation contracts, and mutation atomicity across state/events/idempotency.
- **Operations/security:** persistence, recovery, retention, privacy and replay window (D-04/F-003); credential provider, reconnect policy and deployment threat model.
- **Time/simulation:** ADR-101/D-07 defines Host monotonic clock ownership and `ServerTick = floor(elapsed / tickInterval)`; ADR-106/D-06 accepts skip semantics. Final `tickInterval`, overflow/epoch/restart handling and product timing values remain open.
- **Quality:** finding-level Codacy triage, security review of dependency publisher permissions, and branch/ruleset administration.

No external human specialist was contacted through this workflow. These are primary-source engineering references and a review checklist, not a claim of independent human sign-off.

## Current implementation boundary

At `main` SHA `f76f27c5d31434e0d83a9f6b99b3d1e8c390e71b` (2026-12-07), the identity-only technical ingress path and `MatchRosterSnapshotBuilder` using `IMatchGameplayProjection` are merged. Core authorization context contains only SessionId, ActorId, MatchId, ReceivedAt, and command; it does not expose gameplay phase/lifecycle/vitality. The legacy `IMatchPlayerRegistry`/`IVitalityAccount` compatibility API and `CoreComposition.CreateVitalityAccount` remain, so Core's account abstraction has not been fully retired.

`TrustedMatchRuntime` is also merged: it privately owns one Domain.Match and a bounded single-consumer mailbox; AddPlayer, Start, Tick, and actor-scoped delegate operations are serialized, and actor membership/mapping is rechecked after dequeue. This is not a multi-match manager or complete production host. It still lacks typed gameplay handlers, credential-verified session→actor binding, reconnect, durable persistence/idempotency, immutable projection/revision contract, and atomic mutation/rollback. An unhandled operation fault stops that runtime and abandons queued work; no rollback is claimed.

The roster snapshot path consumes identity-only membership plus an `IMatchGameplayProjection` derived from Domain, so Core does not own a parallel gameplay-state mirror for snapshots. This note does not claim external human sign-off or production readiness.

## Community and specialist-forum cross-check

These discussions were reviewed as field experience, not as normative design authority:

- GameDev Stack Exchange, “How do ticks work on game servers?” discusses processing queued messages as part of a tick and distinguishes command-queue cost from simulation cost. Treat this as a hypothesis to validate with this project's own tick/queue measurements, not a universal rule.
- GameDev Stack Exchange, “How to properly predict movement on a server authoritative game” discusses ordered command application, sequence/timestamp validation, and server-side state validation. Its prediction/latency advice is not directly adopted because this project has no production transport or movement model yet.
- Stack Overflow DDD discussions on aggregate transaction boundaries emphasize consistency boundaries, partial failure, and eventual consistency tradeoffs. These are community discussions; the project's actual gameplay invariants and persistence model must decide whether a single Match aggregate or multiple aggregates are appropriate.
- The .NET/actor-model Reddit discussion contains mixed opinions about Channels versus custom actor queues. It reinforces that the important contract is single-consumer ordering, backpressure, and clear ownership—not the Channel type itself.

References:

- <https://gamedev.stackexchange.com/questions/194288/how-do-ticks-work-on-game-servers/194292>
- <https://gamedev.stackexchange.com/questions/212252/how-to-properly-predict-movement-on-a-server-authoritative-game>
- <https://stackoverflow.com/questions/17758596/why-modifies-only-one-aggregate-instance-per-transaction/57340396>
- <https://www.reddit.com/r/softwarearchitecture/comments/1ucog98/implementing_an_inprocess_actor_model_in_net_via/>

## Codacy issue-level triage limitation

Codacy's official PR documentation says the Diff view exposes issue type/count on changed lines, while the Files tab exposes new issues, duplication, complexity, and coverage. The GitHub check integration available in this session returns only the aggregate check summary and annotation count; it does not expose the annotation records or Codacy issue payload. Codacy's docs also describe its Cloud CLI/Skills/API for retrieving issue-level records, but no Codacy connector or API credential is available in this session. Therefore the 15 current findings are reported, not guessed at, suppressed, or marked resolved.

References:

- <https://docs.codacy.com/repositories/pull-requests/>
- <https://docs.codacy.com/repositories/issues/>
- <https://docs.codacy.com/codacy-skills/>

No external human specialist was contacted. These sources improve the review basis but do not constitute a human architecture, gameplay, security, or release approval.
