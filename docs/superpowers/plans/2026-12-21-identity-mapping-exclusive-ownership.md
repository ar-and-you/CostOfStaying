# Identity Mapping Exclusive Ownership Implementation Plan

> **For agentic workers:** Follow the task checkboxes in order. Use test-first changes and re-run exact-head CI before merge.

**Goal:** Prevent external aliases from mutating a live `IdentityMappingRegistry` match scope while keeping unrelated match scopes independent.

**Architecture:** Add a per-match disposable owner capability that reserves both Core `MatchId` and Domain `Guid`, then make `TrustedMatchRuntime` use only that capability for lifecycle mutations. Keep registry-wide reads lock-protected and preserve public mutation methods only for unowned scopes.

**Tech Stack:** C# .NET 10, NUnit, GitHub Actions.

**Spec:** `docs/superpowers/specs/2026-12-21-identity-mapping-exclusive-ownership-design.md`

## Global Constraints

- Domain and Core must not reference Host.
- No new runtime dependency.
- Preserve current bidirectional mapping and duplicate rejection behavior.
- Ownership is scoped to one Core MatchId and one Domain Match Guid.
- No gameplay policy, transport provider, reconnect, persistence, or rollback changes.

## Review Focus

- Concurrent attempts to reserve the same Core MatchId or the same Domain Match Guid.
- External writes to an owned scope while writes to unrelated scopes remain allowed.
- Constructor failure after capability acquisition must release reservations and membership ownership.
- Shutdown/fault cleanup must remove the mapping before releasing the identity capability.
- Disposed capabilities and stale owner handles must fail closed.

---

### Task 1: Pin alias mutation behavior with Host regression tests

**Files:**
- Modify: `tests/CostOfStaying.Host.Tests/TrustedMatchRuntimeAtomicityTests.cs`
- Modify: `tests/CostOfStaying.Host.Tests/TrustedMatchRuntimeTests.cs`

**Interfaces:**
- Consumes current public `IdentityMappingRegistry` and `TrustedMatchRuntime`.
- Establishes the required behavior before adding a new owner API.

- [x] **Step 1: Add a test that an external alias cannot remove a live actor mapping**
  - Start a Runtime and add an Actor.
  - Assert `IdentityMappingRegistry.RemovePlayer(matchId, actorId)` returns false while Runtime is active.
  - Assert the mapping is still resolvable and an actor-scoped Runtime operation still reaches the original Domain Player.

- [x] **Step 2: Add a test that an external alias cannot remove the live match mapping**
  - Assert `RemoveMatch(matchId)` returns false while Runtime is active.
  - Assert Core→Domain and Domain→Core match resolution remain intact.

- [x] **Step 3: Add a test that an external alias cannot add or remap a player in an owned scope**
  - Assert `RegisterPlayer(matchId, otherActorId, otherPlayerId)` throws `InvalidOperationException` while owned.
  - Assert registering the reserved Domain Match Guid under another Core MatchId also throws.

- [x] **Step 4: Verify RED on exact branch**
  - Run the Host test project through GitHub Actions.
  - Expected: these assertions fail because public mutation methods are currently unrestricted by Host ownership.

- [x] **Step 5: Commit failing tests before production implementation (the first test commit also carried the design/plan documents).**
  - Commit only test files.

### Task 2: Add per-match owner capability to IdentityMappingRegistry

**Files:**
- Create: `src/CostOfStaying.Host/IIdentityMappingOwner.cs` (internal interface)
- Modify: `src/CostOfStaying.Host/IdentityMappingRegistry.cs`
- Modify: `tests/CostOfStaying.Host.Tests/TrustedMatchRuntimeTests.cs` and `tests/CostOfStaying.Host.Tests/TrustedMatchRuntimeAtomicityTests.cs` (the owner API is internal, so coverage exercises it through the Host boundary rather than exposing it to the test assembly).

**Interfaces:**
- Produces internal `IIdentityMappingOwner : IDisposable` with `RegisterMatch()`, `RegisterPlayer(ActorId, Guid)`, `RemovePlayer(ActorId)`, and `RemoveMatch()`.
- Produces internal `IdentityMappingRegistry.TryAcquireOwner(MatchId, Guid, out IIdentityMappingOwner?)`.

- [x] **Step 1: Add tests for per-match reservation**
  - Reject two owners reserving the same MatchId.
  - Reject a different MatchId reserving the same Domain Match Guid.
  - Allow two different match scopes to be owned concurrently.
  - Assert direct public writes to owned scope are rejected, while unrelated-scope writes still work.
  - Assert a disposed/stale owner rejects further writes.

- [ ] **Step 2: Verify a separate compile-time RED for the internal owner API** — not run; the initial alias-mutation RED test already reproduced the externally visible defect.
  - Run Host NUnit tests.
  - Expected: compile/test failures because owner API does not exist yet.

- [x] **Step 3: Implement the minimal per-match capability**
  - Reserve Core and Domain identities atomically under the registry lock.
  - Keep direct mutation for unowned scopes only.
  - Guard both reservation keys so a different Core id cannot claim an owned Domain Guid.
  - Keep resolution methods readable under the same lock.

- [x] **Step 4: Verify GREEN**
  - Re-run focused Host tests and the full Host test project.
  - Expected: reservation, alias rejection, disposal, and independent match tests pass.

- [x] **Step 5: Commit owner capability and registry implementation**

### Task 3: Bind TrustedMatchRuntime to the identity owner

**Files:**
- Modify: `src/CostOfStaying.Host/TrustedMatchRuntime.cs`
- Modify: `tests/CostOfStaying.Host.Tests/TrustedMatchRuntimeTests.cs`
- Modify: `tests/CostOfStaying.Host.Tests/TrustedMatchRuntimeAtomicityTests.cs`

**Interfaces:**
- Runtime stores both `IMatchMembershipOwner` and `IIdentityMappingOwner`.
- Constructor acquires both scoped capabilities and registers match identity through the identity owner.
- AddPlayer, compensation, and cleanup use the identity owner for all writes.

- [x] **Step 1: Add tests for constructor rollback and teardown**
  - If identity owner acquisition fails after membership owner acquisition, the membership capability is released.
  - On normal stop and consumer fault, match/player mappings are removed before ownership is released.
  - After stop, a new Runtime may acquire the same identity pair.

- [ ] **Step 2: Verify a separate constructor-rollback RED** — not run independently; constructor rollback is covered by passing regression tests.
  - Run Host NUnit tests.
  - Expected: existing implementation cannot prove constructor rollback or owner-controlled cleanup.

- [x] **Step 3: Integrate the owner capability**
  - Acquire identity ownership before accepting any Runtime work.
  - Dispose the capability on constructor failure.
  - Use owner-scoped methods for match/player register/remove.
  - Remove the match in cleanup, then dispose the identity owner in `finally`.

- [x] **Step 4: Verify GREEN**
  - Run all Host NUnit tests and affected Core/Server Runtime/Domain test workflows.
  - Expected: all targeted alias, lifecycle, compensation, and ownership tests pass.

- [x] **Step 5: Commit Host integration**

### Task 4: Final branch verification and review

**Files:**
- No runtime file changes unless a prior task's test identifies a defect.
- PR body and issue #66 comment may be updated with the final scoped status.

- [ ] **Step 1: Run all exact-head CI checks**
  - Expected: Domain/.NET/Python, Core, Server Runtime, Host tests, CodeQL, CodeFactor, Codacy, Gitleaks, workflow security/lint, Ruff, and document governance succeed.
- [x] **Step 2: Review full branch diff** (author self-review; no independent external reviewer has signed off).
  - Expected: only the spec/plan docs, one Host owner interface, IdentityMappingRegistry, TrustedMatchRuntime, and focused Host tests.
- [x] **Step 3: Verify compare against main**
  - Expected: branch is zero commits behind and contains only the scoped change.
- [x] **Step 4: Open a focused PR to main** (PR #189 remains Draft).
  - Do not merge until exact-head checks pass.
- [x] **Step 5: Update issue #66 with the exact PR and remaining work**

## Implementation notes

- Use the registry lock for all reservation and mapping dictionary operations.
- The owner token must be scoped by both MatchId and Domain Match Guid and checked on every owner write.
- Do not make the whole registry globally exclusive; unrelated matches must remain independent.
- No public read method should reveal a mutable dictionary or collection.
- A fail-stop Runtime is not a Domain rollback transaction.

## Rulings

- Task 2: Keep the capability interface and acquisition method internal to the Host assembly. Only `TrustedMatchRuntime` is the intended owner-acquisition authority; exposing a public acquisition method would allow arbitrary callers to reserve identifiers and deny legitimate runtime creation. Public mutators remain usable for unowned scopes for compatibility.


## Verified implementation outcome — 2026-12-21

- The pre-implementation RED run failed at the expected alias mutation: external `RemovePlayer` returned `true` for a live Runtime-owned mapping.
- The implemented owner capability is internal to the Host assembly and scoped to both Core MatchId and Domain match Guid.
- The current branch head `eab723e4311dd63f9580a7e94eba3e4c839e9b51` is 16 commits ahead and 0 behind main `9a69141058ea0da7fa0e180df413fbdbc4ea9ec4`; the comparison contains eight intended files.
- Latest exact-head CI passed: Domain 96/96, Server Runtime 65/65, Host 36/36, Core, CodeFactor, Gitleaks PR scan, zizmor, actionlint, Ruff, dependency review, maintenance report, and document governance.
- CodeQL's default setup returned `neutral` on one exact-head run because the C# configuration was not found for PR alert comparison; the separate C#/Python/Actions analysis workflows completed successfully.
- **Release gate remains open:** Codacy reported seven Minor CodeStyle findings and `action_required`. The connected GitHub integration exposes the aggregate count but not the individual rule/message/line details. No suppressions or thresholds were changed. PR #189 remains Draft and unmerged pending review/disposition of these findings.
- The Host implementation and tests were self-reviewed; an independent human reviewer has not signed off. This does not close Issue #66 and does not provide general Domain rollback.
