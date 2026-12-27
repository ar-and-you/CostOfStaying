# Trusted Match Host Contract

**Status: REQUIRED DESIGN CONTRACT / PARTIALLY IMPLEMENTED on main (2026-12-07).** `TrustedMatchRuntime` now owns one Domain.Match and routes AddPlayer/Start/Tick/Actor-scoped operations through a bounded single-consumer `MatchMailbox`. This is an initial Host execution boundary, not a complete production host. Typed gameplay handlers, session authentication/transport integration, atomic mutation, reconnect, persistence/recovery, and production deployment remain unimplemented.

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

**Ownership status on main (2026-12-21):** PR #188 is merged and gives `TrustedMatchRuntime` an exclusive `IMatchMembershipOwner` capability for the canonical Core membership registry; public alias writes fail closed while the runtime owns it. PR #189 is also merged and adds exclusive reservation of both Core `MatchId` and Domain match `Guid`, with public alias writes blocked to the owned `IdentityMappingRegistry` scope. Unrelated unowned scopes remain available; this does not prove session-to-actor binding or general atomic mutation.

The Core `MatchExecutionGate` remains a non-blocking exclusive-entry primitive within each `CoreComposition`; it is not itself the FIFO owner or a transaction. The Host `TrustedMatchRuntime` now creates and owns one Domain.Match, a bounded `MatchMailbox<WorkItem>` and one consumer. AddPlayer, Start, Tick, and actor-scoped delegates are routed through that mailbox. Actor operations revalidate Core membership, match-scoped identity mapping, and Domain player existence after dequeue.

The integrated runtime is deliberately limited:

- It is process-local and single-match; there is no multi-match lifecycle manager.
- `TryExecuteForActor<T>` still accepts a general trusted delegate, not a typed command catalog or registered handler set.
- The delegate must be trusted, synchronous, bounded, and free of I/O. Never construct it from client input.
- Expected gameplay rejection must return a failed Result before mutation. An unexpected exception faults the runtime and abandons queued work; this is fail-stop, not rollback or atomic mutation.
- The mailbox serializes the operations routed through it only. Any caller that mutates the aggregate outside the runtime would violate ownership.
- No session→actor binding from a credential-verified transport session is integrated; the API currently receives an ActorId from its trusted caller.

PR #69 still verifies the Core gate. Host/Server.Runtime tests verify the integrated mailbox and resource lifecycle, but neither establishes rollback or complete no-half-applied-state.

### Cross-assembly integration status (ADR-101 accepted; implementation partial)

ADR-101 is **ACCEPTED**. It confirms the Domain/Core separation, Host-owned process-local mapping between Core `MatchId`/`ActorId` and Domain match/player `Guid`, Domain as the sole gameplay state authority, Host ownership of monotonic time, separate Domain `RequestId` and Core `CommandSequenceId`, and canonical event ordering inside Domain. PR #70/#76 implemented identity mapping; the initial `TrustedMatchRuntime` subsequently integrated a live Domain.Match with a bounded mailbox and actor membership/mapping revalidation. Core and Domain remain independent; Domain must not reference Core.

The current runtime is not a complete host: it is single-match and process-local; it has no credential-verified session→actor binding, typed gameplay command catalog, atomic mutation/revision contract, durable idempotency, persistence/recovery, or production transport. The mailbox serializes only the operations routed through it. `MatchExecutionGate` remains a separate Core primitive and does not provide rollback.

D-03 collection encapsulation and D-06 skip semantics are accepted/implemented (ADR-105/106). D2/D-07 are closed through ADR-101. D-04/F-003 retention/idempotency, F-001 gameplay command catalog, and product decisions such as reconnect remain separate gates. No new gameplay policy is inferred from the Host integration.

## 3. Time contract

`Match.Tick(deltaSeconds)` uses both the caller-provided delta and `Clock.NowSeconds`. The host must advance the injected clock consistently before calling Tick, using a monotonic source rather than wall-clock time. Reject non-finite, negative, implausibly large, or stale time advances at the host boundary; record clock anomalies.

Tick cadence matters. The current Collapse implementation applies at most one overdue Collapse per alive player per Tick and schedules the next event relative to the current clock time. A host that pauses for a long interval and then submits one large Tick can therefore skip intermediate Collapse occurrences. D-06 accepts these skip semantics: at most one overdue Collapse per alive player per Tick; missed intervals are not replayed. PR #122 (merged 2026-12-16) adds a configurable `maximumFrameDeltaSignalSeconds` guard to `TrustedMatchRuntime`; this validates the caller-supplied frame signal, not the actual elapsed monotonic clock gap. PR #125 (merged the same day) corrects Domain long-Tick Collapse behavior to match ADR-106. Jitter/pause behavior and production scheduler cadence still require dedicated operational tests.

## 4. Transfer command contract

For betrayal/ledger writes, the Host must independently resolve both typed identities through the match-scoped identity registry and validate that actor and victim are actual roster members. Do not infer self-targeting by comparing the underlying numeric values of `ActorId` and `VictimId`; those are distinct identity domains. PR #124 corrects that false comparison in Core, while the authoritative self-target check belongs here after Domain identity resolution.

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

This contract and H2 do not provide a production transport, real credential provider, complete account authentication protocol, gameplay authorization, server-side movement, rate limiting, persistence, anti-cheat, or reconnect. H2 implements only the Host-side binding from a verifier decision to an existing server-bound Pending session. The console playtest prototype bypasses these boundaries and is suitable only for deterministic local experiments against Domain.


## 9. H2 implementation slice — credential-to-session binding (PR #205 branch)

The current implementation on the dedicated H2 branch adds a Host-only composition seam:

- `TrustedMatchRuntime.CreateCredentialAuthenticationService` is the only factory. The canonical `SessionRegistry` and Host membership registry must share the same opaque `CoreComposition` scope token; the exact `ConnectionSessionRegistry` must be backed by that session-registry instance. The returned service is bound to the exact runtime owner token and cannot be used by another runtime even when `MatchId` values match. A positive configured maximum credential-payload byte count is mandatory.
- The public operation is exposed through `TrustedMatchRuntime.TryAuthenticateConnection(...)`; it is posted to the same bounded single-consumer mailbox as AddPlayer/Start/Tick/actor work. The authentication service's state-changing routine is internal and can be called only by Host code in the same assembly.
- The runtime checks exact service ownership and the shared composition scope, validates the request and configured size bound, then copies the encrypted payload before mailbox admission. This prevents mutation of the caller's backing array after enqueue from changing the verifier input; the trusted ingress must still avoid concurrent writes while the initial snapshot copy is being made.
- Inside the owner turn, the Host resolves the Pending session from the server-issued `TransportConnectionId`; no `SessionId` or `ActorId` is accepted from the request. The verifier alone returns the ActorId.
- The owner rechecks the connection→session mapping and the exact pending session instance after verification, then calls `TryAuthenticate`. A verifier exception is converted to `Unavailable` without exposing exception text or faulting the match runtime.
- After authentication, `TrustedMatchRuntime.TryAddAuthenticatedPlayer(...)` resolves the ActorId from that authenticated connection inside the owner loop, generates a fresh Domain Player Guid on the server, and performs existing roster validation, Core membership registration, process-local identity mapping and `Domain.Match.AddPlayer` in one mailbox work item. The caller does not supply ActorId or Domain Player Guid.
- `TrustedMatchRuntime.TryDetachConnection(...)` routes connection detach through that same mailbox. It delegates only to Core's current technical lifecycle contract: Pending sessions become Closed; Authenticated sessions become Disconnected. It does not remove the Domain Player or decide vote, roster, reconnect, cleanup or multi-session effects; those remain outside H2 and D-R3.
- `TrustedMatchRuntime.TryExecuteForAuthenticatedConnection<T>(...)` is the authenticated Host-operation entry point for future ingress integrations: it resolves ActorId from the server-bound connection's currently Authenticated session inside the owner turn, then rechecks Core membership, process-local identity mapping and Domain Player existence before invoking trusted Host code. It accepts neither ActorId nor SessionId from the caller. The delegate is still trusted Host code, not a client-provided handler or typed gameplay policy; F-001-B remains the prerequisite for gameplay handlers.
- The current verifier contract is synchronous and executes inside the match owner turn. It must remain bounded and local. Do not call a remote OAuth/HTTP provider or perform blocking I/O in this path; any I/O-bound provider requires a separate async design that snapshots the request, performs verification outside the owner turn, then revalidates the exact binding/session inside the owner turn before mutation.
- Invalid/default request, wrong-match request and oversized payload are rejected before copying/enqueueing. Default or contradictory verifier decisions fail closed.

### Evidence and limits

The test slice covers allow/deny, unknown/invalid connection, already-authenticated session, wrong match, malformed/oversized request, default verifier outcome, verifier exception, revalidation after detach, two independently bound sessions, immutable payload snapshot while earlier work blocks the mailbox, authenticated session-to-roster join, pending-session join rejection, and duplicate actor admission rejection.

**This is not a production authentication system.** No real credential provider, transport listener or connection-ID allocator, account database, session persistence, rate limiter, retry/lockout policy or durable session→Domain Player mapping is included. The authenticated join creates only the existing process-local ActorId→Domain Player Guid mapping for the lifetime of the match runtime; it is not recoverable after restart. Provider choice and ASVS/AAL target remain separate decisions. The caller must provide the configured payload cap from the future transport contract; no numeric production cap is selected here.

The service is single-writer by construction through the public runtime entry point. Direct mutation of Core registries outside the Host owner would still violate the documented ownership rule. Reconnect, multi-session-per-account policy, player roster admission and gameplay authorization remain separate unresolved gates.
