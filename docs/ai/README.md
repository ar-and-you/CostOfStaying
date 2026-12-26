# AI Engineering Operations — CostOfStaying

**Status:** ACTIVE operational guidance where consistent with the repository's existing governance; provider selection and external data sharing remain owner-controlled.  
**Scope:** AI-assisted research, documentation, review, implementation support, and verification.  
**Authority:** AGENTS.md, docs/governance/AI_AND_AUTOMATION_POLICY.md, docs/governance/GIT_AND_MERGE_POLICY.md, accepted ADRs, and explicit owner instructions take precedence.

## Operating documents

- [Agent operating model](AI_AGENT_OPERATING_MODEL.md) — roles, handoffs, permissions, and evidence.
- [Agent governance and safety policy](AI_AGENT_GOVERNANCE_POLICY.md) — mandatory controls and prohibited actions.
- [Model and agent evaluation protocol](AI_MODEL_EVALUATION_PROTOCOL.md) — repeatable, evidence-based selection.
- [Toolchain recommendations](AI_TOOLCHAIN_RECOMMENDATIONS.md) — current tools, candidates, and adoption gates.
- [AI collaboration](AI_COLLABORATION.md) — handoffs, independence, and evidence flow.
- [Skill adoption policy](SKILL_ADOPTION_POLICY.md) — acceptance criteria for repository and external skills.
- [AI usage log](AI_USAGE_LOG.md) — actual sources, permissions, and verification record.
- [Skills registry](../../.agents/registry/SKILLS_REGISTRY.md) and [agent registry](../../.agents/registry/AGENT_REGISTRY.md) — thin indexes without duplicate role definitions.
- [Role catalog](AGENT_ROLE_CATALOG.md) — core and specialist role contracts, activation triggers, and deliverables.
- [Capability and skill mapping](AGENT_CAPABILITY_MATRIX.md) — role routing, existing skills, proposed skill backlog, and activation profiles.

## Portable Agent Skills

The repository's provider-neutral skills live under .agents/skills/. Each skill defines its purpose, inputs, process, outputs, and safety constraints. A skill is an instruction package, not an executable permission or a guarantee that a particular agent product discovers it.

- [Repository baseline audit](../../.agents/skills/repo-baseline-audit/SKILL.md)
- [Archive reconciliation](../../.agents/skills/archive-reconciliation/SKILL.md)
- [Documentation governance](../../.agents/skills/documentation-governance/SKILL.md)
- [Domain/Core architecture review](../../.agents/skills/domain-core-architecture-review/SKILL.md)
- [Domain invariants audit](../../.agents/skills/domain-invariants-audit/SKILL.md)
- [State transition analysis](../../.agents/skills/state-transition-analysis/SKILL.md)
- [Concurrency and race analysis](../../.agents/skills/concurrency-race-analysis/SKILL.md)
- [Gameplay rules traceability](../../.agents/skills/gameplay-rules-traceability/SKILL.md)
- [Property-based testing](../../.agents/skills/property-based-testing/SKILL.md)
- [Performance profiling](../../.agents/skills/performance-profiling/SKILL.md)
- [Independent adversarial review](../../.agents/skills/independent-adversarial-review/SKILL.md)
- [Security and supply-chain review](../../.agents/skills/security-supply-chain-review/SKILL.md)
- [Verification evidence](../../.agents/skills/verification-evidence/SKILL.md)
- [State hashing and replay](../../.agents/skills/state-hashing-replay/SKILL.md) — PROPOSED; first divergent tick evidence.
- [Authoritative server review](../../.agents/skills/authoritative-server-review/SKILL.md) — PROPOSED; server authority and trust boundaries.
- [WebSocket protocol audit](../../.agents/skills/websocket-protocol-audit/SKILL.md) — PROPOSED; future message and sequence contract.
- [Network chaos testing](../../.agents/skills/network-chaos-testing/SKILL.md) — PROPOSED; deterministic fault scenarios.
- [Server capacity testing](../../.agents/skills/server-capacity-testing/SKILL.md) — PROPOSED; load, soak, and resource measurement.

## Current limitations

- No external model provider is designated as the project's permanent agent.
- No external provider connection, subscription, API key, or agent execution is implied by these files.
- No agent has permission to push, merge, alter repository settings, access secrets, or approve gameplay/architecture decisions by default.
- Domain/Core architecture, gameplay rules, balance values, Unity, Android, networking, and hosting remain subject to their existing decision gates.
- Specialist roles are operating contracts, not evidence that independent agent processes are configured or running.
- Candidate and `PROPOSED` skills are instruction packages only; they are not external agent processes or proof of execution.

## Integration and verification record

- [Documentation and AI governance push — 2026-11-25](../operations/AI_DOCUMENTATION_PUSH_2026-11-25.md) — exact commit, CI evidence, and remaining gates.
