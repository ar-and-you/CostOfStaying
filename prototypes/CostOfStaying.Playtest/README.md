# CostOfStaying Playtest Prototype

An engine-independent C# console harness that drives the repository's production `CostOfStaying.Domain` aggregate through `ManualClock`. Vitality decay, Collapse, transfer validation, Alive-to-Spirit transitions, Echo collection, hint cooldown, voting and endgame resolution are executed by Domain rather than reimplemented in the prototype.

## Requirements

.NET 10 SDK (10.0.x) and the repository's Domain project targeting .NET Standard 2.1.

## Run

From the repository root:

```bash
dotnet run --project prototypes/CostOfStaying.Playtest -- --preset default --seed 42
dotnet run --project prototypes/CostOfStaying.Playtest -- --preset fast-decay --seed 42
dotnet run --project prototypes/CostOfStaying.Playtest -- --preset slow-decay --seed 42
dotnet run --project prototypes/CostOfStaying.Playtest -- --self-test
```

The report includes outcome, duration, transfer attempts, Collapse events, player state, Betrayal, Debuffs, Echo Fragments and Witness Score.

## Trusted-host follow-up\n\nThe required authority and execution boundary is documented in [`docs/prototype/TRUSTED_MATCH_HOST_CONTRACT.md`](../../docs/prototype/TRUSTED_MATCH_HOST_CONTRACT.md). This harness intentionally bypasses that boundary and must not be exposed as a network command handler.\n\n## Explicit limitations

- Preset values mirror proposed Domain test values; they are not approved balance.
- The transfer schedule and target selection are synthetic experiment policy, not player AI or human behavior.
- The harness calls the Domain aggregate directly; it does not provide a trusted host, server adapter, authentication, authoritative position measurement, networking, lag compensation or anti-cheat.
- Domain's current caller-supplied delta and distance remain inputs; the harness does not establish a production trust boundary.
- Echo placement, world interaction, Unity scene, rendering, input and multiplayer transport are not implemented.
- Built-in regression checks exercise Domain behavior through its public API: vitality decay, Collapse and debuff application, transfer rules, one-time Spirit transition, Echo/hint rules, vote opening/unanimity/timeout, endgame precedence and ties, plus deterministic replay. They complement but do not replace the repository's NUnit Domain suite.
- The seeded batch simulation does not schedule votes, Echo collection or Spirit hints. Direct self-tests exercise Echo/hint behavior, vote opening/unanimity/timeout, and endgame precedence against the Domain API.
