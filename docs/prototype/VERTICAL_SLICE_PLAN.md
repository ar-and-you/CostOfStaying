# Vertical Slice Execution Plan

**Status:** Domain-backed experiment harness and partial trusted Host runtime are implemented on `main`; the end-to-end trusted host, network adapter and Unity client remain pending.

## Scope

Four participants, one compact map, and one complete loop:

1. Vitality drains on server time.
2. Collapse increases pressure and applies a bounded Debuff.
3. A successful Suffering Transfer moves one eligible Debuff; it never duplicates it.
4. The source receives one Betrayal point only after a successful transfer.
5. Vitality reaching zero transitions Alive to Spirit once.
6. Spirit has separate, neutral Echo/Witness actions and cannot modify living players; direct Domain self-tests cover Echo and hint behavior.
7. Match outcome is resolved by explicit, tested precedence; direct Domain self-tests cover vote outcomes, timeout, LastSurvivor precedence and ties.

The seeded batch simulation currently schedules only synthetic transfer attempts. It does not schedule votes, Echo collection or Spirit hints; its report states this limitation explicitly.

## Implementation sequence

- [x] Add an isolated deterministic C# playtest executable.
- [x] Add three experiment presets and seeded output.
- [x] Add built-in regression checks for vitality decay, Collapse/debuff application, transfer ownership, eligibility, cooldown, capacity, Betrayal accounting, Echo/hint actions, vote outcomes, endgame precedence and deterministic replay.
- [x] Drive the prototype through the production Domain aggregate rather than maintaining a parallel rules implementation.
- [ ] Move prototype-specific scenario checks into a dedicated NUnit test project.
- [x] Document trusted-host authority, serialization, time, transfer, retention and verification contract.
- [ ] Complete trusted Host boundary (partial slice merged in PR #91): `TrustedMatchRuntime` owns `Domain.Match` and routes AddPlayer/Start/Tick/Actor operations through a bounded single-consumer mailbox; Host identity mapping and membership revalidation are in place. Remaining work: credential-verified session→actor binding, typed gameplay handlers after F-001 approval, immutable projections/revision, atomic mutation/failure injection, reconnect, retention and transport integration.
- [ ] Add Unity client shell and four-player local test scene.
- [ ] Add authoritative host/server adapter; clients submit intents only.
- [ ] Implement the single MVP map and navigation/blockout.
- [ ] Add Spirit Echo placement, visibility and interaction rules.
- [ ] Confirm prototype, Domain, Core and documentation CI checks pass on the latest commit.
- [ ] Conduct at least ten valid human four-player playtest sessions before approving balance.

## Trusted host gate

See [Trusted Match Host Contract](TRUSTED_MATCH_HOST_CONTRACT.md) and [Host runtime boundary](../architecture/HOST_RUNTIME_BOUNDARY.md). The merged `TrustedMatchRuntime` owns a Domain.Match and serializes selected operations through a bounded single-consumer mailbox; this is a partial execution boundary, not a production server. Domain aggregate collections are read-only after D-03/ADR-105, but the Host still lacks an immutable authorized snapshot/revision contract, verified session→actor binding, typed gameplay handlers, atomic mutation guarantees, reconnect and persistence/recovery. The current Domain API still accepts caller-supplied tick delta and distance. PR #122 (merged 2026-12-16) adds `maximumFrameDeltaSignalSeconds`, which bounds the caller-supplied frame-delta signal but does not clamp elapsed monotonic time. PR #125 (merged the same day) reconciles long-tick Collapse behavior with ADR-106 skip semantics. The transport harness #33 and bounded benchmark #34 are also complete through PRs #175/#176; network playtests remain blocked by production provider, authentication, privacy and owner-decision gates.

## Design constraints

- Do not add unapproved Betrayal thresholds.
- Do not let Spirit change Vitality, move world objects, transfer Debuffs or vote.
- Do not trust client-provided elapsed time, distance, damage or outcome.
- Keep simulation outputs separate from human playtest evidence.
- Preserve the accepted Domain/Core boundary in ADR-101. Any API migration must follow the reversible compatibility and exact-head test gates in `docs/architecture/DOMAIN_CORE.md`.

## Map blockout: The Last Sanctuary

Five connected spaces: Sanctuary (spawn/social hub), Medical Wing (burden interaction), Observation Hall (sightline and information), Echo Chamber (Spirit-only interaction layer), and The Core (endgame landmark). Keep routes short, add at least two loops, avoid a permanently safe room, and prevent Spirit traversal from blocking living-player navigation.

The blockout is a design specification only; no Unity scene or asset is included in this commit.
