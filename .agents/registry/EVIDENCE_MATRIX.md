# Skill Adoption Evidence Matrix

**Status:** ACTIVE evidence register. `NOT RUN` means no execution evidence exists; it never means passed.

## New repository skills

| Skill | Source | License | Tests | Last verified |
|---|---|---|---|---|
| `state-hashing-replay` | Repository instruction package | Repository policy | NOT RUN | 2026-12-22 |
| `authoritative-server-review` | Repository instruction package | Repository policy | NOT RUN | 2026-12-22 |
| `websocket-protocol-audit` | Repository instruction package | Repository policy | NOT RUN | 2026-12-22 |
| `network-chaos-testing` | Repository instruction package | Repository policy | NOT RUN | 2026-12-22 |
| `server-capacity-testing` | Repository instruction package | Repository policy | NOT RUN | 2026-12-22 |

## External tool evaluation

| Tool | Source | License evidence | Decision |
|---|---|---|---|
| playcal | `RizgarOzan/playcal` | Apache-2.0; pre-alpha | Isolated pilot only after Unity gate |
| devkit-opencode | Publisher unresolved | UNKNOWN | Do not adopt |
| mattpocock/skills | `mattpocock/skills` | MIT | Reference after compatibility review |
| StableStack | Canonical source unresolved | UNKNOWN | Do not adopt |
| gdep | `pirua-game/gdep` | Apache-2.0; provenance review required | Do not install yet |
| Ruff | Existing repository dependency | Existing project license | Python only |

## Required fields for every future adoption

- Problem, scope, allowed paths, dependencies, official references, repeatable steps, tests, license/security, host compatibility, version/source, and last verification date.
- Record the exact commit or package version and the isolated pilot result before marking `ADOPTED`.
