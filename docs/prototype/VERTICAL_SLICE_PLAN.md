# Vertical Slice Execution Plan

**Status:** Domain-backed experiment harness added; trusted-host integration contract documented; host implementation and Unity remain pending.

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
- [x] Document trusted-host authority, serialization, time, transfer, retention and verification contract.\n- [ ] Implement and test the trusted host boundary: authoritative time/distance, actor ownership, serialized aggregate access, ingress limits and retention.
- [ ] Add Unity client shell and four-player local test scene.
- [ ] Add authoritative host/server adapter; clients submit intents only.
- [ ] Implement the single MVP map and navigation/blockout.
- [ ] Add Spirit Echo placement, visibility and interaction rules.
- [ ] Confirm prototype, Domain, Core and documentation CI checks pass on the latest commit.
- [ ] Conduct at least ten valid human four-player playtest sessions before approving balance.

## Trusted host gate\n\nSee [Trusted Match Host Contract](TRUSTED_MATCH_HOST_CONTRACT.md). The contract is documentation, not an implementation: the current aggregate is not thread-safe, exposes mutable collections, accepts caller-supplied tick delta/distance, and applies at most one overdue Collapse per player per Tick. Network playtests remain blocked until the host boundary and delayed-tick behavior are implemented and tested.\n\n## Design constraints

- Do not add unapproved Betrayal thresholds.
- Do not let Spirit change Vitality, move world objects, transfer Debuffs or vote.
- Do not trust client-provided elapsed time, distance, damage or outcome.
- Keep simulation outputs separate from human playtest evidence.
- Preserve the existing Domain/Core boundary until a reviewed architecture decision changes it.

## Map blockout: The Last Sanctuary

Five connected spaces: Sanctuary (spawn/social hub), Medical Wing (burden interaction), Observation Hall (sightline and information), Echo Chamber (Spirit-only interaction layer), and The Core (endgame landmark). Keep routes short, add at least two loops, avoid a permanently safe room, and prevent Spirit traversal from blocking living-player navigation.

The blockout is a design specification only; no Unity scene or asset is included in this commit.
