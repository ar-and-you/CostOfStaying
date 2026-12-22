# Agent Registry

**Status:** ACTIVE index. Roles are provider-neutral responsibility profiles, not separate models, processes, credentials, or permissions.

## Requested profile mapping

| Requested profile | Canonical role contract | State |
|---|---|---|
| `architect.md` | `ARCHITECTURE_REVIEWER` in `docs/ai/AGENT_ROLE_CATALOG.md` | EXISTING role; no duplicate file |
| `core-engineer.md` | `IMPLEMENTER` with architecture review and scoped P4 approval | EXISTING role; no duplicate file |
| `network-engineer.md` | `CONCURRENCY_ANALYST` + `SECURITY_REVIEWER` + `BUILD_CI_SPECIALIST` | GATED by transport and security decisions |
| `security-engineer.md` | `SECURITY_REVIEWER` | EXISTING role; no duplicate file |
| `unity-engineer.md` | `BUILD_CI_SPECIALIST` + `QA_REVIEWER` | GATED by D5a and a real Unity project |
| `qa-engineer.md` | `QA_REVIEWER` + `ACCEPTANCE_REVIEWER` | EXISTING role; no duplicate file |

The canonical role definitions, activation triggers, handoffs, and non-goals remain in [the role catalog](../../docs/ai/AGENT_ROLE_CATALOG.md). If a selected host requires native agent files, generate them from this registry only after owner approval and a drift check.

## Independence

Material changes require an independent reviewer. The implementer cannot self-approve, and model agreement is not independent verification.
