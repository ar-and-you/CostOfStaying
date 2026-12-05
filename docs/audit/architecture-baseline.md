# Architecture Baseline

**Baseline SHA:** `0deea09e0a0dabe6fd70cdd6189a6d1140978042`

## Observed project boundaries

- `CostOfStaying.Domain` and `CostOfStaying.Core` are separate projects.
- Both production projects target `netstandard2.1`.
- Domain has no Unity/FishNet reference in its project file; Core is a separate library.
- No Unity project, production transport adapter, dedicated server, or production persistence project was found in the inspected tree.
- The repository contains a Python balance simulator. Its own test module explicitly states that it does not execute or compare the C# Domain implementation.

## Match aggregate review — initial evidence

`src/CostOfStaying.Domain/Match.cs` is 600 lines and contains lifecycle, ticking, vitality/debuff advancement, collapse, death-to-Spirit transitions, suffering transfer, voting, Spirit actions, end-condition evaluation, and event emission. It exposes mutable public collections `Players`, `Events`, and `Votes`. The public `ProcessedRequestIds` property is an `IReadOnlyCollection<string>` snapshot backed by a private HashSet; it is not a publicly mutable collection.

### Classification

- Public mutable aggregate collections: **Verified Design Gap / Encapsulation Risk**. External callers can mutate the five exposed collections (`Match.Players`, `Match.Events`, `Match.Votes`, `Player.Debuffs`, and `Player.CollectedEchoIds`) without going through aggregate methods; impact and intended compatibility boundary need a focused API audit.
- `Match.ProcessedRequestIds`: read-only snapshot, not part of the public mutable-collection list. Its per-read array/wrapper allocation may warrant measurement, but is not by itself evidence of a performance defect.
- Match God Object: **Unverified Risk**. Line count and method inventory alone do not establish low cohesion or excessive coupling. A dependency/call graph, responsibility map, and invariant ownership analysis are still required.
- Domain/Core boundary violation: **Not observed in the project references inspected**; broader runtime integration is not present in this repository.

## Prohibited conclusion

Do not split Match.cs or change domain behavior based on this baseline alone. First preserve behavior with targeted tests, map public consumers, and assess API compatibility. The existing proposed D-03 encapsulation decision is relevant but is not an accepted ADR.
