# Server Runtime integration boundary

**Status:** `PROPOSED HOST INTEGRATION`. The runtime now defines a transport-neutral `ITransportAdapter` contract, alongside reusable mailbox/ingress primitives. No concrete socket/WebSocket/UDP implementation, runnable Dedicated Server, authentication provider, or production deployment exists.

## Implemented primitives on the current branch

| Primitive | Implemented responsibility | Host responsibility still required |
|---|---|---|
| `MatchMailbox<T>` | Bounded FIFO, one async consumer, explicit post outcomes, graceful drain, cleanup on cancellation/fault | Start exactly one consumer; execute all mutable match/Core operations through it; define handler fault policy |
| `MatchMailboxRegistry<TKey,TMessage>` | Unique process-local key ownership, active-match cap, retirement and match-lease release after consumer stop | Allocate trusted MatchId; create/retire at actual match lifecycle boundaries |
| `ServerResourceBudget` | Process-local caps for connections, sessions, matches, pending commands | Choose limits from measured capacity; acquire/release at real lifecycle transitions |
| `ResourceLeaseRegistry<TKey>` | Idempotent keyed lease ownership | Acquire before Core registration/binding; release only after detach/cleanup succeeds |
| `IngressPayloadLimits` | Frame and decoded payload size predicates | Enforce frame size before buffering and decoded size while streaming decompression |
| `SessionCommandRateLimiter<TKey>` | Bounded token buckets and fail-closed tracking-capacity behavior | Supply trusted session keys, choose burst/refill limits, remove entries on permanent session close |
| `MatchCommandIngress<...>` | Match lookup, payload guard, rate limit, bounded mailbox post and explicit result mapping | Call only after transport has enforced framing/decompression limits and host has resolved/authenticated the session |
| `MonotonicConnectionIdSource` | Thread-safe, non-zero, monotonically increasing process-local numeric IDs | Register one singleton per process and wrap IDs as Core `TransportConnectionId` values |
| `ITransportAdapter` | Provider-neutral lifecycle, connection/frame events, bounded-send result contract, and callback/thread ownership rules | Implement a selected provider; enforce framing/decompression/serializer limits before events; route callbacks to host queues; provide bounded outbound delivery |
| `ServerRuntimeTelemetry` | Low-cardinality ingress outcome counter and pending-depth histogram | Export/collect metrics, set alert thresholds, dispose on host shutdown |

## Required ingress order

1. Read the transport frame with a hard byte limit before allocating an unbounded buffer.
2. If compressed, enforce decoded-size and decompression-ratio limits while streaming; checking only after full decompression is too late.
3. Parse/deserialize with bounded serializer depth, collection counts and allocation limits.
4. Resolve the server-issued connection binding and validate credentials/session state in the host. Never trust a client-supplied SessionId, ActorId, MatchId or connection ID.
5. Resolve the trusted session and match context. Call `MatchCommandIngress.TryPost` with the trusted session key and measured frame/decoded byte counts.
6. Inside the match mailbox consumer, revalidate Core session state, roster membership, authorization, sequence and payload policy immediately before mutation.
7. Treat `Full`, `ResourceLimit`, `RateLimited`, `RateLimitCapacityExceeded`, and `MailboxCompleted` as explicit outcomes. The transport/application layer must map them to bounded rejection behavior; do not silently queue elsewhere.

The runtime ingress helper does not parse bytes, authenticate users, authorize gameplay commands, or make Core thread-safe. A caller passing an untrusted key would violate its contract.

## Session and connection lifecycle obligations

- Use one process-wide `MonotonicConnectionIdSource` instance; multiple instances can issue overlapping values. The source does not coordinate across processes or persist across restarts.
- Acquire the connection lease before binding a connection in Core. If binding fails, release the lease immediately.
- On disconnect, detach the connection in Core first. Release the connection lease only after successful detach (or an explicitly reconciled terminal state).
- Acquire a session lease before registering the Core session. If registration fails, release it. Release after the session is closed, detached, and Core cleanup has succeeded.
- Remove the rate-limiter entry only when the session is permanently closed/retired. A temporary disconnect/reconnect policy is not implemented here.
- A mailbox key remains reserved while accepted work drains. Prefer non-blocking `TryRetire` from inside its own handler. `TryRemoveAsync` may be awaited by an external coordinator; if that caller cancels its wait, background cleanup still completes independently.
- Release match resources only after the consumer has stopped. Handler cancellation/fault must be surfaced to host supervision and must not leave a registered key or lease behind.

## Limits of the current implementation

The primitives and `ITransportAdapter` API contract are process-local design/runtime boundaries, not a concrete network implementation or distributed ownership mechanism. They do not implement:

- sockets, WebSocket/UDP/TCP protocol, encryption, authentication, account identity, or matchmaking;
- a concrete implementation of `ITransportAdapter`, wire DTO/schema, serializer, protocol version negotiation, or outbound delivery guarantee;
- reconnect tokens, grace periods, pending-session TTL, account multi-session policy, or player roster restoration;
- game tick scheduling, deterministic simulation, snapshots, persistence, event retention, replay storage, or crash recovery;
- cross-process match routing, distributed locks, autoscaling, orchestration, health probes, or deployment;
- production-calibrated capacity values, SLOs, dashboards, alerting, load tests, or abuse-response policy.

## Acceptance gates before a runnable host

1. Choose transport and authentication integration through a documented decision; do not infer a provider from this library.
2. Implement a host composition root that owns the registries, budgets, telemetry and one connection-ID source.
3. Integrate Core session create/authenticate/bind/detach/cleanup with leases and explicit rollback on every failure path.
4. Integrate one mailbox per live match and execute all Core admission/dequeue/gameplay state mutation through its single consumer.
5. Add transport-level framing/decompression/serializer limits and map ingress outcomes to protocol responses.
6. Add lifecycle, reconnect and failure-recovery tests once the product semantics are approved.
7. Run load/soak/fault-injection tests and establish measured budgets before Alpha claims.

No gameplay, reconnect, retention, multi-session or hosting-provider policy is approved by this document.
