# Skill Adoption Policy

**Status:** PROPOSED repository governance guidance, pending owner approval and merge. Its criteria are review guidance; they do not independently authorize installation, execution, external data sharing, gameplay changes, or remote writes.

## Acceptance criteria for every new or external skill

1. Clear problem and intended user.
2. Explicit specialty and responsibility boundaries.
3. Exact files and commands the skill may read or modify.
4. Dependencies and overlap check against existing skills.
5. Official technical references and source provenance.
6. Repeatable implementation or analysis steps.
7. Tests or deterministic evidence that prove the claimed behavior.
8. License, security, privacy, and supply-chain review.
9. Compatibility with the selected tools and agent hosts.
10. Version, source commit/package, and last verification date.
11. Isolated pilot result and rollback/removal plan before adoption.

## States

- `EXISTING`: present and reviewed in the repository.
- `PROPOSED`: instruction package only; not executed or adopted externally.
- `PILOT`: isolated, bounded evaluation with evidence.
- `ADOPTED`: owner-approved after all acceptance criteria pass.
- `REJECTED`: rejected with rationale.
- `UNKNOWN`: evidence is missing or inaccessible.

## External tools

Do not install third-party skills, scripts, hooks, plugins, MCP servers, or agents without source, license, security, and compatibility review. Use a disposable checkout or isolated environment for the first run. Pin versions or commits and never place credentials in prompts or repository files.

## Evidence and audit

Record the task, source SHA, agent/product when actually used, permissions, changed paths, external sources, commands, test results, reviewer, owner decision, and remaining risks in [the usage log](AI_USAGE_LOG.md) and [evidence matrix](../../.agents/registry/EVIDENCE_MATRIX.md).
