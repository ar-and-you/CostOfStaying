# Host Identity Mapping Registry

**Decision D2: APPROVED — Option A.** The Host/Application layer owns the mapping between Core's typed numeric identities and Domain's Guid identities. Core and Domain remain independent; Domain must not reference Core.

## Ownership and trust

Only trusted server-side match/player lifecycle code may register or retire mappings. Client payloads must never provide or override these bindings. The registry is process-local and is not a persistence or authentication system.

## Mapping invariants

- Each Core MatchId maps to exactly one Domain Match Guid, and each Domain Match Guid maps to exactly one Core MatchId.
- Within one match, each Core ActorId maps to exactly one Domain Player Guid, and each Domain Player Guid maps to exactly one Core ActorId.
- Player registration requires an existing match mapping.
- Duplicate registrations are rejected rather than silently replaced.
- The same numeric ActorId may be reused in a different match scope; mappings never resolve across match boundaries.
- Player removal must precede a rejoin with a new actor identity.
- Match teardown removes the match binding and all participant bindings.
- Missing mappings are explicit lookup failures; callers must fail closed.

## Implemented

The Host IdentityMappingRegistry implements the bidirectional, match-scoped registry with synchronized operations and explicit player/match teardown. Tests cover duplicate, missing, invalid, cross-match, rejoin, and teardown cases.

## Not yet implemented

This registry is a translation primitive, not a complete Trusted Match Host. It does not yet:

- bind authenticated sessions to Core ActorIds;
- own Domain Match instances or their lifecycle;
- serialize Domain Tick and gameplay mutations;
- provide command handlers, idempotency retention, snapshots/revisions, or rollback;
- define unresolved gameplay command semantics or D-06 catch-up behavior;
- persist mappings across process restarts.

Those capabilities require their own contracts and tests. No gameplay policy is changed by D2 approval.
