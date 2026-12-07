# C# ↔ Python Parity — Draft Scaffolding

**Status: DRAFT / NOT YET PROVEN GENERALLY.** The authoritative gameplay implementation is the C# Domain. The Python simulator is exploratory and is not an alternate rules authority.

## Included tooling

- `prototypes/CostOfStaying.ParityRunner/`: deterministic .NET 10 runner over `Match` and `ManualClock`.
- `tools/balance_simulator/export_parity_snapshot.py`: Python snapshot exporter using the `default` preset.
- `compare_parity.py`: strict contract validation, configuration parity, actual executed-step/time parity, duplicate-key/player-ID rejection, and state/outcome/vitality comparison.
- `contracts/output.schema.json`: draft JSON Schema for the exported snapshot.

## CI fixture

```bash
dotnet run --project prototypes/CostOfStaying.ParityRunner/CostOfStaying.ParityRunner.csproj --configuration Release -- --steps 250 --step-seconds 0.1 > /tmp/csharp-parity.json
python3 tools/balance_simulator/export_parity_snapshot.py --steps 250 --step-seconds 0.1 > /tmp/python-parity.json
python3 tests/parity/compare_parity.py --python-json /tmp/python-parity.json --csharp-json /tmp/csharp-parity.json
```

`--steps` is a maximum, not a guaranteed number of ticks. The output therefore records both `executedSteps` and `elapsedSeconds`; the comparator checks them instead of assuming the requested maximum was reached. Both simulations attempt the same single transfer at the first simulation boundary at or after 21 seconds.

## Limitations

- CI is the execution authority for the C# runner; do not claim parity unless the exact-head workflow succeeds.
- The current fixture does not cover all Tick sizes, event ordering, reconnect, or every Domain transition.
- The scenario is still hard-coded; no shared action-input schema exists yet.
- A single matching final snapshot is not proof of general behavioral equivalence, balance correctness, Unity readiness, or human playtest completion.
- Never update golden data automatically on mismatch.
