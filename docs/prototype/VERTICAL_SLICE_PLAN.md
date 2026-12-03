# Vertical Slice Execution Plan

**Status:** Prototype foundation added; Unity integration remains pending.

## Scope

Four participants, one compact map, and one complete loop:
1. Vitality drains on server time.
2. Collapse increases pressure and applies a bounded Debuff.
3. A successful Suffering Transfer moves one eligible Debuff; it never duplicates it.
4. The source receives one Betrayal point only after a successful transfer.
5. Vitality reaching zero transitions Alive to Spirit once.
6. Spirit has a separate, neutral Echo/Witness activity and cannot modify living players.
7. Match outcome is resolved by explicit, tested precedence.

## Implementation sequence

- [x] Add an isolated deterministic C# playtest executable.
- [x] Add three experiment presets and seeded output.
- [x] Add smoke checks for initialization, preset validity and deterministic replay.
- [ ] Add automated NUnit coverage and compare selected scenarios against Domain behavior.
- [ ] Resolve authoritative time, distance and command ownership at the host boundary.
- [ ] Add Unity client shell and four-player local test scene.
- [ ] Add authoritative host/server adapter; clients submit intents only.
- [ ] Implement the single MVP map and navigation/blockout.
- [ ] Add Spirit Echo placement, visibility and interaction rules.
- [ ] Run the repository's existing CI and the new prototype checks.
- [ ] Conduct at least ten valid human four-player playtest sessions before approving balance.

## Design constraints

- Do not add unapproved Betrayal thresholds.
- Do not let Spirit change Vitality, move world objects, transfer Debuffs or vote.
- Do not trust client-provided elapsed time, distance, damage or outcome.
- Keep simulation outputs separate from human playtest evidence.
- Preserve the existing Domain/Core boundary until a reviewed architecture decision changes it.

## Map blockout: The Last Sanctuary

Five connected spaces: Sanctuary (spawn/social hub), Medical Wing (burden interaction), Observation Hall (sightline and information), Echo Chamber (Spirit-only interaction layer), and The Core (endgame landmark). Keep routes short, add at least two loops, avoid a permanently safe room, and prevent Spirit traversal from blocking living-player navigation.

The blockout is a design specification only; no Unity scene or asset is included in this commit.
