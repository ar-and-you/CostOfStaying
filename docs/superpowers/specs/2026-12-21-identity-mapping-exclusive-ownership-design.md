# Identity Mapping Exclusive Ownership — Design

## Intent

Prevent callers holding an alias to the process-local `IdentityMappingRegistry` from changing Actor↔Domain Player mappings while a `TrustedMatchRuntime` owns the corresponding match.

This is a continuation of the single-writer boundary, not an authentication provider or a gameplay policy.

## Current behavior

`IdentityMappingRegistry` protects its dictionaries with a lock, so individual dictionary operations are internally synchronized. However, its public `RegisterMatch`, `RegisterPlayer`, `RemovePlayer`, and `RemoveMatch` methods remain callable by any holder of the object reference. The registry may serve multiple match scopes, so a registry-wide exclusive lock would unnecessarily serialize unrelated matches.

`TrustedMatchRuntime` currently receives an externally created registry, writes the match and player bindings through the public methods, and later removes them during cleanup. During the runtime lifetime, a caller retaining the same registry reference can remove or replace an Actor mapping. The mailbox does not serialize those external calls.

## Approaches considered

1. **Per-match owner capability (recommended):** reserve the Core MatchId and Domain Match Guid together, issue a disposable mutation capability scoped to that match, and reject public aliased writes only for the owned scope. Other match scopes in the same registry remain independently mutable.
2. **Registry-wide exclusive ownership:** simpler state model, but it prevents unrelated matches sharing one process-local registry and conflicts with the intended multi-match registry shape.
3. **Remove public mutators / make them internal:** stronger surface reduction, but breaks existing direct registry tests and any trusted composition callers; it also provides no explicit lifetime/ownership signal for cleanup.

## Design

- Add an **internal** `IIdentityMappingOwner` capability owned by one `MatchId` and one `DomainMatchId`; it is not a public API because only Host orchestration should be able to reserve identities.
- `IdentityMappingRegistry.TryAcquireOwner(MatchId, Guid, out IIdentityMappingOwner?)` is internal and atomically reserves both identity keys only when neither key is mapped or reserved.
- The capability provides scoped methods: `RegisterMatch()`, `RegisterPlayer(ActorId, Guid)`, `RemovePlayer(ActorId)`, and `RemoveMatch()`. It does not accept a caller-supplied MatchId, avoiding accidental cross-scope writes.
- Existing public mutators remain available for unowned match scopes for compatibility. During ownership, public Register operations reject with `InvalidOperationException`; public Remove operations return `false` without changing state.
- Public read methods remain available and lock-protected.
- Disposing the capability releases the reserved keys. The Host must remove the mapping before disposing the capability; a disposed capability rejects all writes.
- `TrustedMatchRuntime` acquires the identity capability during construction, registers the match and players through it, performs compensation through it, removes the match during cleanup, and disposes it only after teardown.
- Ownership is per MatchId/DomainMatchId, not registry-wide. Concurrent runtime construction against the same identity pair must allow only one owner; different match scopes remain independent.

## Goals

- No public alias can mutate mapping state belonging to a live TrustedMatchRuntime.
- A caller cannot reserve a Domain Match Guid through a different Core MatchId while that Guid is owned.
- A caller can still configure an unrelated, unowned match scope in the same registry.
- Failed construction releases any acquired capability and does not leave a reservation behind.
- Normal shutdown and fault cleanup clear mappings and release ownership.
- Preserve Core/Domain assembly independence and avoid new package dependencies.

## Non-goals

- Do not change ActorId/PlayerId mapping semantics.
- Do not implement Session→Actor authentication or reconnect.
- Do not change F-001 Gameplay command catalog or any gameplay rules.
- Do not implement persistence, replay, or idempotency retention.
- Do not claim general Domain transaction/rollback.

## Constraints

- Target .NET 10 and existing nullable conventions.
- Keep the change in Host; Domain and Core must not reference Host.
- Continue using lock-protected dictionaries.
- All Runtime mapping mutation must occur on the serialized Host lifecycle path, with owner capability used as the only mutation authority during the runtime lifetime.

## Acceptance

- Host tests prove alias Register/Remove calls fail closed while a runtime owns a match mapping.
- Existing actor mapping remains unchanged after rejected alias writes, and the Actor can still execute a runtime operation.
- Different MatchId scopes can be owned concurrently in the same registry.
- Same MatchId or Domain MatchId cannot be concurrently acquired/reserved.
- A disposed capability cannot mutate, and after runtime stop the owner is released and mappings are removed.
- Constructor failure releases both membership and identity ownership.
- CI exact-head tests pass.

## Implementation choice

Use approach 1. It provides the narrowest boundary compatible with the shared, multi-match registry model and keeps existing unowned-scope setup APIs available while preventing alias mutation for live runtimes.

## Authority boundary ruling

The owner interface and acquisition method remain internal to `CostOfStaying.Host`. Exposing the acquisition method publicly would let arbitrary callers reserve match/domain identity keys and create an avoidable denial-of-service surface. Public mutation methods remain compatibility operations for unowned scopes only; runtime ownership blocks aliases.
