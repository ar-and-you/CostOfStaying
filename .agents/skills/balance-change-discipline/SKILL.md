---
name: balance-change-discipline
description: Enforce PROPOSED status discipline on balance value changes (Vitality, Betrayal, timings, voting) and require explicit owner approval.
---

# Balance Change Discipline

## Purpose

Protect the distinction between proposed and approved gameplay balance. Any change to Vitality, Betrayal, collapse/transfer/vote timings, or bot voting policy stays explicitly labeled until the owner approves it. Code presence never makes a value approved.

## Required baseline

1. Read the governing document for the value (for example `docs/02_GAME_RULES_SPECIFICATION.md`) and record its current status.
2. If the change touches bot voting policy, read `docs/quality/BOT_VOTING_ASSUMPTIONS_2026-12-07.md`. Approving or changing that policy is an owner decision.
3. Treat simulator outcome distributions as exploratory hypotheses only. They are never balance evidence.

## Procedure

1. Label every changed value `PROPOSED` or `PROPOSED FOR PLAYTEST` unless an explicit recorded owner decision covers it.
2. After editing, run:

   ```
   python3 tools/balance_simulator/simulate.py --preset default --seed 42
   python3 tools/balance_simulator/sweep.py --runs 20
   ```

3. Document the before/after values in the governing document itself, keeping proposed values separated from approved ones. Do not edit an approved preset as if approval had occurred.
4. In the completion report, state the values before and after, the new status label, the simulation results, and that distributions do not prove approved balance.

## Boundaries

- Do not raise any status to `APPROVED`, `IMPLEMENTED`, or `VERIFIED` without matching evidence per the project's status vocabulary.
- Rule and balance approval requires explicit human owner review; agents never self-approve.
- Preserve the previous status and create a clearly labeled proposal rather than overwriting the active specification.
