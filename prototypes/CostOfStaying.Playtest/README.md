# CostOfStaying Playtest Prototype

An isolated, engine-independent C# console prototype for quick balance experiments. It does not replace `CostOfStaying.Domain`, does not connect to Unity or networking, and is not authoritative production gameplay.

## Requirements

.NET 10 SDK (10.0.x). The prototype is intentionally standalone and is not currently part of the main solution.

## Run

From the repository root:

```bash
dotnet run --project prototypes/CostOfStaying.Playtest -- --preset default --seed 42
dotnet run --project prototypes/CostOfStaying.Playtest -- --preset fast-decay --seed 42
dotnet run --project prototypes/CostOfStaying.Playtest -- --preset slow-decay --seed 42
dotnet run --project prototypes/CostOfStaying.Playtest -- --self-test
```

The output is CSV-like and includes outcome, duration, transfers, collapses, player state, Betrayal, active Debuffs and Witness Score.

## Explicit limitations

- Presets mirror the current simulator's proposed values; they are not approved balance.
- The simplified Collapse implementation is a prototype approximation, not a C# parity port of Domain.
- The transfer policy is synthetic and deterministic by seed; it is not player AI or human playtest evidence.
- Spirit collection is represented in the result schema but no map interaction or Echo spawning is implemented yet.
- No Unity scene, rendering, input, transport, authentication, server authority, lag compensation or anti-cheat is included.
- Run the existing Domain/Core test suites separately; this prototype has built-in regression checks for transfer ownership, eligibility, cooldown, capacity, betrayal accounting and deterministic replay. These checks are not a substitute for the Domain NUnit suite.
