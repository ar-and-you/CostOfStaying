# C# ↔ Python Parity — Draft Scaffolding

**Status: DRAFT / NOT YET PROVEN.** The current fixture compares the authoritative C# Domain implementation with the exploratory Python simulator. It does not approve gameplay rules or balance values.

## Included tooling

- `prototypes/CostOfStaying.ParityRunner/`: deterministic .NET 10 console runner over `Match` and `ManualClock`.
- `tools/balance_simulator/export_parity_snapshot.py`: Python snapshot exporter using the `default` preset.
- `compare_parity.py`: validates required fields, finite numeric values, duplicate player IDs, shared configuration, outcome, state, betrayal, and vitality.
- `contracts/output.schema.json`: draft output shape; the comparator additionally rejects non-finite values and duplicate JSON keys.

## CI fixture

The Domain/Python workflow runs the C# runner and Python exporter with the same explicit inputs, then compares their output on the exact PR or push commit:

```bash
dotnet run --project prototypes/CostOfStaying.ParityRunner/CostOfStaying.ParityRunner.csproj --configuration Release -- --steps 250 --step-seconds 0.1 > /tmp/csharp-parity.json
python3 tools/balance_simulator/export_parity_snapshot.py --steps 250 --step-seconds 0.1 > /tmp/python-parity.json
python3 tests/parity/compare_parity.py --python-json /tmp/python-parity.json --csharp-json /tmp/csharp-parity.json
```

The requested step count is an upper bound; either simulation may stop early if the match completes. The transfer attempt occurs at the first simulation boundary at or after 21 seconds. The snapshots include shared gameplay configuration fields, step size, and the requested upper bound.

## Limitations

- One exact-head CI fixture executed successfully on commit `367f6210dc651bc6c56cd2e6096cf23bedcd6c54`: the C# runner, Python exporter, and comparator all passed. This is one fixture only, not proof of general parity; re-run after changes to Domain, runner, exporter, or contract.
- The fixture does not yet cover variable action logs, event ordering, all tick sizes, reconnect behavior, or every Domain transition.
- `input.schema.json` remains a placeholder because the runner does not yet consume a shared scenario file.
- Python-only regression tests are not cross-language parity evidence.
- Never update golden data automatically on mismatch.
