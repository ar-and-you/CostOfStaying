# C# ↔ Python Parity — Draft Scaffolding

**Status: DRAFT / NOT YET PROVEN GENERALLY.** The authoritative gameplay implementation is the C# Domain. The Python simulator is exploratory and is not an alternate rules authority.

## Included tooling

- `prototypes/CostOfStaying.ParityRunner/`: deterministic .NET 10 runner over `Match` and `ManualClock`; scenario JSON is supplied on stdin, not through a file-path argument.
- `tools/balance_simulator/export_parity_snapshot.py`: Python snapshot exporter, also driven by the same scenario files.
- `compare_parity.py`: strict contract validation, configuration parity, actual executed-step/time parity, duplicate-key/player-ID rejection, state/outcome/vitality comparison, and order-sensitive event comparison. Its CLI reads a JSON object with exactly `python` and `csharp` snapshots from stdin; it does not accept arbitrary file paths.
- `run_scenarios.py`: runs every scenario end to end (live C# vs live Python vs committed golden) and exits non-zero on ANY mismatch.
- `contracts/output.schema.json`: draft JSON Schema for the exported snapshot (including the optional `events` array).
- `contracts/scenarios/*.json`: shared scenario vectors. Each file declares an explicit fixed `seed`, a `preset`, `steps`, `stepSeconds`, optional `configOverrides`, and an ordered `actions` list (`transfer`, `vote`, `voteAll`, `echo`, `send_hint`).
- `golden/*.json`: committed C# snapshots used as drift baselines.

## Scenarios

All scenario values are `PROPOSED TEST VECTOR` inputs for verification only — they are not balance proposals and do not change `MatchConfig` defaults or `presets.json`.

| Scenario | Covers |
| --- | --- |
| `single-transfer` | Legacy baseline vector: one transfer at 21 s (backward compatible with the pre-scenario fixture). |
| `multi-transfer-chain` | A chain of three transfers spaced beyond `transferCooldownSeconds`. |
| `transfer-rejected` | `TransferRejected` on an out-of-range transfer. |
| `debuff-stacking` | Transfers onto one target up to `maxActiveDebuffs`; the last is rejected (target full). |
| `collapse-and-death` | Collapse, death, Spirit transition, and `MutualCollapse` end. |
| `vote-outcome` | Death opens the unanimous-surrender vote; `voteAll` ends the match in `CollectiveSurrender`. |
| `end-conditions` | Shortened time limit producing a `TimeLimit` winner (not a draw). |
| `echo-collection` | A suffering transfer staggers deaths; as Spirit, P1 collects two echoes (`EchoCollected`) while pre-death, duplicate, alive-player, and post-match attempts are silently rejected (ADR-110). |
| `hint-cooldown` | The same stagger with a shortened `hintCooldownSeconds`; as Spirit, P1 sends hints at the exact cooldown boundary (`HintSent`) while sub-cooldown, alive-player, and post-match attempts are silently rejected. |

Event comparison is strictly order-sensitive over `kind`, `atSeconds` (tolerance `1e-6`), `actor`, and `target`. The `detail` field is informational: C# and Python format details differently (for example debuff IDs), so it is validated for type only, never compared.

The Python simulator segments each Tick at exact chronological boundaries (debuff expiries, zero-vitality crossings, vote deadline, match deadline), mirroring the C# Domain `Tick`, so sub-tick death and end times are reported identically by both implementations.

## Running the suite

```bash
python3 tests/parity/run_scenarios.py
# optional overrides and subsets:
python3 tests/parity/run_scenarios.py --steps 250 --step-seconds 0.1
python3 tests/parity/run_scenarios.py --scenario single-transfer
```

The suite exits non-zero on any live-parity or golden mismatch.

## Regenerating golden snapshots (manual only)

Golden files are never regenerated automatically, and never updated on mismatch. To regenerate them by hand after an intentional Domain change:

```bash
for s in tests/parity/contracts/scenarios/*.json; do
  name=$(basename "$s" .json)
  cat "$s" | dotnet run --project prototypes/CostOfStaying.ParityRunner/CostOfStaying.ParityRunner.csproj --configuration Release -- --scenario-stdin > "tests/parity/golden/${name}.json"
done
```

Review the diff of every regenerated golden file before committing it.

## Limitations

- CI is the execution authority for the C# runner; do not claim parity unless the exact-head workflow succeeds.
- The suite does not cover reconnect, hint content delivery, or every Domain transition (echo collection is covered by `echo-collection`, hint emission by `hint-cooldown`).
- A matching snapshot set is not proof of general behavioral equivalence, balance correctness, Unity readiness, or human playtest completion.
- Never update golden data automatically on mismatch.
