# C# ↔ Python Parity (Draft Scaffolding)

## Status

**Draft only — not an approved behavioral contract and not a parity test suite.**

This directory is reserved for a future, language-neutral comparison boundary
between the C# Domain/Core implementation and the Python reference implementation.

## Intended scope

- Define shared, versioned input and output representations.
- Make serialization rules explicit before comparing results.
- Compare equivalent scenarios across implementations.
- Preserve deterministic test vectors and record the exact source revision used.
- Report mismatches without silently changing expected (golden) data.

## Non-goals

- This scaffolding does not define or change gameplay rules, formulas, balance,
  or authoritative outcomes.
- It does not declare either implementation to be the source of truth.
- It does not add a runner, comparator, CI workflow, or dependencies.
- It does not authorize automatic golden-file updates.

## Contract status

- `contracts/input.schema.json`: permissive placeholder; pending interface audit.
- `contracts/output.schema.json`: permissive placeholder; pending interface audit.

The schemas intentionally remain permissive. Tightening them requires an
evidence-based mapping of the existing C# and Python interfaces and an explicit
review of any semantic differences.

## Acceptance work still required

1. Inventory the existing C# and Python entry points and their data models.
2. Propose canonical field names, types, nullability, defaults, and numeric
   precision/serialization rules.
3. Identify randomness, time, ordering, and state-isolation assumptions.
4. Add reviewed fixtures covering equivalent scenarios and edge cases.
5. Implement independent runners and a comparator.
6. Verify mismatch reporting and ensure golden data is never rewritten on failure.
7. Add parity CI only after the contract and local execution path are validated.

Until those steps are complete, this directory is preparation only and must not
be treated as evidence of cross-language parity.
