---
name: gameplay-rules-traceability
description: Trace each gameplay rule and design decision from its approved status through implementation, tests, simulation, and human playtest evidence.
---

# Gameplay Rules Traceability

## Purpose

Maintain an auditable chain from rule statement and owner decision to implementation and verification. This skill protects the distinction between proposed design, implemented behavior, automated simulation, and human-validated gameplay.

## Required baseline

1. Confirm exact SHA and read `AGENTS.md`, `docs/02_GAME_RULES_SPECIFICATION.md`, active governance, relevant ADRs, architecture docs, source, tests, and playtest reports.
2. Verify which ADRs are accepted on the current branch. Archived or proposed ADRs are not authority.
3. Preserve the repository's status vocabulary exactly: `PROPOSED`, `PROPOSED FOR PLAYTEST`, `APPROVED`, `IMPLEMENTED`, `VERIFIED`, and `TBD`.

## Traceability procedure

1. Split each rule into atomic statements: actors, preconditions, action, state mutation, timing, cost/reward, rejection behavior, outcome, and exceptions.
2. Assign a stable rule ID and trace it through:
   - specification paragraph;
   - owner decision/accepted ADR;
   - Domain/Core source symbol;
   - unit/contract/integration test;
   - automated simulation (if applicable);
   - dated human playtest evidence (if applicable).
3. Mark each link as present, partial, absent, or conflicting. Include exact path, symbol, test name, SHA, and evidence date.
4. Distinguish rule values from implementation defaults and test fixtures. Never promote a default or fixture to an approved balance value.
5. Record ambiguities and contradictions as owner decisions. Do not resolve them by majority vote, external game conventions, or inferred intent.
6. Treat automated balance sweeps and simulated sessions as exploratory evidence only. They are not human playtests and cannot satisfy a human-playtest gate.
7. Check that rejected/failed actions do not apply unintended costs or partial state changes when the rule requires atomicity.
8. Include rule-to-test coverage gaps and identify tests that assert implementation details but not the intended player-facing behavior.
9. When proposing a rule change, preserve the previous status and create a clearly labeled proposal; do not edit the active specification as if approval had occurred.
10. Report the evidence required to move an item to the next status. Only the owner can approve rules, balance, or unresolved design decisions.

## CostOfStaying-specific cautions

- `docs/02_GAME_RULES_SPECIFICATION.md` currently labels its baseline `PROPOSED FOR PLAYTEST`; do not call it approved.
- RULE-01 through RULE-05 cover Vitality/Collapse, Suffering Transfer, Collective Surrender, Spirit, and match outcomes. Trace each separately.
- Values such as starting Vitality, decay rates, collapse intervals, transfer range/cooldown/capacity, and vote duration must be checked against current config, tests, and explicit approval. Defaults and fixtures are not final balance.
- Domain `PlayerState` and Core `PlayerLifecycleState` differ. Do not merge their semantics in the traceability table.
- The current rules document requires at least ten valid, dated human playtest sessions for its approval gate. Simulations do not count toward that sample.
- Open questions such as disconnect behavior, time-limit versus last-survivor priority, Spirit economy, and server-authoritative distance must remain `TBD` unless a current owner decision resolves them.

## Output format

Provide:

1. baseline SHA and rules reviewed;
2. rule-to-decision-to-code-to-test evidence matrix;
3. contradictions, missing links, and status mismatches;
4. open owner decisions and the evidence needed to resolve them;
5. explicit separation of automated and human-playtest evidence;
6. prioritized traceability gaps.

Do not change rules, balance values, source behavior, or acceptance status. Any implementation or approval requires separate owner authorization.
