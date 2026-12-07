# Trusted Match Host Contract

**Status: REQUIRED DESIGN CONTRACT / PARTIALLY IMPLEMENTED.** Core now provides a match-scoped single-writer gate and an admission-to-handler handoff primitive (PR #69). A complete trusted match host, concrete transport, authentication provider, or production deployment does not yet exist.

## 1. Authority model

The client submits intents only. The trusted host owns the authenticated identity, match membership, player positions, monotonic time, command ordering, and all gameplay outcomes. Never accept client-supplied values as authoritative for:

- `ActorId`, `PlayerId`, `MatchId`, or session state;
- elapsed time, `deltaSeconds`, server tick, or event timestamps;
- player position, transfer distance, movement speed, or range checks;
- vitality, debuff ownership, Betrayal, Spirit state, vote result, or match outcome.

Resolve the authenticated session to a server-owned ActorId, then resolve that ActorId to exactly one PlayerId in the active match. Reject absent, stale, cross-match, or ambiguous bindings before calling Domain.

## 2. Domain call serialization

The current `Match` aggregate and its mutable collections are not thread-safe. The host must serialize all operations for a match through one actor, event loop, or equivalent exclusive execution context:

1. Advance the trusted monotonic clock.
2. Call `Match.Tick` using the elapsed interval measured by that same clock.
3. Process admitted player intents in a deterministic order.
4. Publish resulting Domain events only after the aggregate operation completes.

Do not concurrently call `Tick`, `TryTransfer`, `CastVote`, `CollectEcho`, or `TrySendHint` on the same Match instance. Do not expose the aggregate or its mutable collections to client-facing code.

### Current implementation boundary

The Core `MatchExecutionGate` is a non-blocking exclusive-entry primitive owned once by each `CoreComposition`. Its `TryTakeNextAndExecute` overloads accept either match-membership admission or the explicit gameplay-authorization pipeline. They perform dequeue/revalidation and invoke the handler while holding the same gate used by host-owned operations such as Tick. The handler's `Result` is propagated; a cross-match admission service is rejected before dequeue.

This is a building block, not a running host:

- The application must route every Tick and every aggregate mutation through the same gate instance. Calls that bypass it remain unprotected.
- There is no dedicated actor loop, background worker, scheduling policy, retry mechanism, or host lifecycle yet.
- The gate rejects overlapping entry; it does not wait in a FIFO of its own. FIFO ordering remains the responsibility of the existing bounded admission queue and the host's invocation discipline.
- The gate is not a transaction and cannot roll back Domain mutations if a handler throws or returns failure after mutating state. Handlers must validate before mutation and make their mutation section exception-safe.
- No concrete gameplay command handlers are supplied by this primitive, and no product policy is inferred.

PR #69 adds tests for shared gate identity, concurrent/reentrant rejection, queue-to-handler serialization, authorization revalidation, cross-match rejection, handler result propagation, and guard release after exceptions. These tests do not establish aggregate rollback or complete no-half-applied-state.

### Cross-assembly integration status (updated after D2 approval)

D2 is now **APPROVED — Option A**. PR #70 implements the first approved slice: a Host-owned, process-local, bidirectional registry mapping Core `MatchId`/`ActorId` values to Domain match/player `Guid` values. It enforces match-scoped uniqueness, rejects missing and duplicate bindings, and supports player unbind/rejoin and match teardown. Core and Domain remain independent; Domain must not reference Core.

This resolves the identity-mapping decision, but it does **not** yet bind a live Domain `Match` instance to the Core execution gate. `MatchExecutionGate` still protects only operations explicitly routed through its shared instance. No claim is made that it currently locks Domain `Match.Tick` or gameplay mutations. The generic Server.Runtime `MatchMailbox<TMessage>` remains a separate bounded single-consumer primitive and is not yet wired to the Domain aggregate.

The next host integration must create and own the Domain aggregate, resolve its approved identity mapping, and route host-owned Tick and every future mutation through one shared serialized execution path. Do not add typed gameplay handlers until the command catalog and authorization contracts are approved. Do not claim atomicity or no-half-applied-state: the Core gate cannot roll back mutations after an exception. As of the 2026-12-07 D-03 decision, `Players`, `Events`, `Votes`, and `Debuffs` are read-only wrappers and echo ids are query-only; that does not make the aggregate thread-safe or a durable snapshot.

The remaining implementation boundary for #66 is therefore the concrete Domain-owning host, trusted session-to-actor binding, serialized execution integration, atomic mutation/revision strategy, idempotency and retention policy, and deterministic integration tests. D2 approval does not approve gameplay policy changes or D-06 catch-up semantics.

## 3. Time contract

`Match.Tick(deltaSeconds)` uses both the caller-provided delta and `Clock.NowSeconds`. The host must advance the injected clock consistently before calling Tick, using a monotonic source rather than wall-clock time. Reject non-finite, negative, implausibly large, or stale time advances at the host boundary; record clock anomalies.

Tick cadence matters. The current Collapse implementation applies at most one overdue Collapse per alive player per Tick and schedules the next event relative to the current clock time. A host that pauses for a long interval and then submits one large Tick can therefore skip intermediate Collapse occurrences. Until catch-up semantics are explicitly designed and tested, the host must tick regularly and enforce a bounded maximum delta; do not assume one large Tick is equivalent to many smaller Ticks.

## 4. Transfer command contract

For each transfer intent, the host must:

- derive source PlayerId from the authenticated session, never from an untrusted source field;
- resolve the target PlayerId against the same active match roster;
- obtain authoritative server-side positions and calculate distance itself;
- enforce ingress payload size, command rate, per-session sequence, and request-id length/format before Domain;
- provide a unique idempotency key scoped to the authenticated session and match;
- call `TryTransfer` only on the serialized match executor;
- treat the returned `TransferResult` as authoritative and never trust a client claim of success.

Domain validates the supplied distance but does not measure positions or authenticate either participant. A client-provided distance is never acceptable.

## 5. Resource and retention controls

The current aggregate exposes collections whose growth is not bounded by an adapter policy:

- `Match.Events`;
- `Match.ProcessedRequestIds` (a public read-only snapshot over a private, unbounded idempotency store);
- `Match.Votes`;
- `Player.Debuffs` and `Player.CollectedEchoIds`.

The host must apply bounded ingress, request-id limits, active-match limits, match lifetime limits, and an explicit event/idempotency retention policy. Do not clear or evict idempotency/event state while a request can still be replayed. Define persistence/recovery semantics before enabling process restart or reconnect. D-03 (2026-12-07) closed public mutation of `Match.Players`, `Match.Events`, `Match.Votes`, `Player.Debuffs`, and the former `Player.CollectedEchoIds` set: the dictionary and list surfaces are `ReadOnlyDictionary`/`ReadOnlyCollection` wrappers, which cannot be cast back to the backing stores, and echo membership is `HasCollectedEcho`/`CollectedEchoCount`. `Match.ProcessedRequestIds` remains a snapshot. D-04 retention caps are still open. Wrappers are not a substitute for host serialization.

## 6. Command-specific authorization

| Intent | Required host checks before Domain |
|---|---|
| Transfer | Authenticated alive source; target in same match and alive; server-measured range; rate/sequence/idempotency |
| Vote | Authenticated actor is in the current electorate and still alive; vote window open; valid enum value |
| Collect Echo | Authenticated actor is Spirit; Echo exists, is visible/available, and belongs to the same match/world instance |
| Send hint | Authenticated actor is Spirit; hint payload is bounded and permitted; rate/cooldown enforced by Domain and host ingress |
| Tick | Host-only operation; no client route or client-controlled delta |

The host must not let a client call Domain APIs directly or choose arbitrary PlayerIds.

## 7. Required verification before network playtests

- Actor/session/player binding and cross-match rejection.
- Concurrent transfer/tick/vote attempts serialized without duplicate mutation.
- Forged source identity, target identity, distance, and timestamps rejected.
- Replay and duplicate request behavior under reconnect and retry.
- Oversized payloads, request IDs, event volume, and command floods bounded.
- Clock rollback, pause/resume, large delta, and tick jitter behavior tested.
- Collapse behavior verified under delayed ticks; decide and test catch-up policy.
- Event publication ordered and not emitted as a success before Domain confirms it.
- Match teardown clears or persists state according to an approved retention policy.

## 8. Explicit non-claims

This contract is not an implementation of transport, authentication, authorization provider, server-side movement, rate limiting, persistence, anti-cheat, or reconnect. The console playtest prototype bypasses these boundaries and is suitable only for deterministic local experiments against Domain.
