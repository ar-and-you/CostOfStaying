# AI Collaboration

**Status:** ACTIVE operational guidance, subordinate to owner decisions and repository governance.

## Workflow

1. Establish the exact SHA, scope, allowed paths, and evidence requirements.
2. Assign independent read-only research and review roles only when needed.
3. Serialize edits to shared files and keep implementation separate from review.
4. Record source, version, permissions, commands, results, and unresolved risks.
5. Obtain owner approval for gameplay, architecture, external providers, remote writes, and releases.

## Canonical documents

- [Operating model](AI_AGENT_OPERATING_MODEL.md)
- [Role catalog](AGENT_ROLE_CATALOG.md)
- [Capability matrix](AGENT_CAPABILITY_MATRIX.md)
- [Governance and safety policy](AI_AGENT_GOVERNANCE_POLICY.md)
- [Skill adoption policy](SKILL_ADOPTION_POLICY.md)
- [Skills registry](../../.agents/registry/SKILLS_REGISTRY.md)
- [Agent registry](../../.agents/registry/AGENT_REGISTRY.md)

## Evidence rule

A role or skill does not create a running agent or grant permission. Record actual tool use in [the usage log](AI_USAGE_LOG.md); if no external agent was used, state that plainly.
