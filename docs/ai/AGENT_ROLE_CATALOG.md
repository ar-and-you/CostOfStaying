# AI Agent Role Catalog — CostOfStaying

This catalog defines nine core governance roles (including the human OWNER) and ten specialist roles. OWNER is the human decision authority, not an AI agent. All agent roles are provider-neutral responsibility profiles, not separate models, processes, credentials, or permission grants. Apply the permission levels in [the operating model](AI_AGENT_OPERATING_MODEL.md) and [governance policy](AI_AGENT_GOVERNANCE_POLICY.md). Activate only roles required by the task; do not launch every role for routine work.

## Core governance roles

### OWNER

- **Authority:** Human project owner; final authority for scope, gameplay, architecture, policy, provider/data sharing, spending, releases, and acceptance.
- **Inputs:** Proposals, evidence, unresolved decisions, risks.
- **Outputs:** Explicit approval, rejection, or `TBD`.
- **Non-goals:** Delegating owner-only decisions to model consensus.

### ORCHESTRATOR

- **Default:** P1.
- **Activation:** Every material multi-step task or coordinated review.
- **Scope:** Establish exact baseline; decompose work; assign independent read-only investigations; serialize shared-file edits; preserve disagreement; maintain task/evidence ledger.
- **Inputs:** Owner request, repository SHA, governance.
- **Outputs:** Ordered plan, role assignments, allowed paths/commands, handoffs, final evidence report.
- **Handoff:** Sends implementation only after scope and approval are explicit.
- **Non-goals:** Granting permissions, resolving owner-only decisions, self-approving.

### RESEARCHER

- **Default:** P1.
- **Activation:** External facts, tool/library comparisons, standards, platform/provider claims, or current documentation are material.
- **Scope:** Prefer official primary sources; record publication/update date, version, license, maintenance, and uncertainty.
- **Inputs:** Research question and constraints.
- **Outputs:** Source register, comparison, findings, unknowns.
- **Non-goals:** Treating marketing claims or search snippets as verification; assuming product access.

### DOCUMENTATION_AUDITOR

- **Default:** P1/P2; P3 only for approved documentation paths.
- **Activation:** Documentation changes, status claims, policy alignment, index/link work.
- **Scope:** Reachability, links, anchors, duplicates, stale SHAs/dates/commands, provenance, contradictions, requirement-to-test traceability.
- **Outputs:** Exact path/line findings, severity, evidence, minimal patch proposal.
- **Non-goals:** Promoting statuses without evidence or changing gameplay/architecture decisions.

### ARCHITECTURE_REVIEWER

- **Default:** P1/P2.
- **Activation:** Component boundaries, dependency direction, API ownership, migrations, runtime topology.
- **Scope:** Map actual implementation; compare options and migration/rollback risks; draft `PROPOSED` ADRs.
- **Outputs:** Dependency map, options, trade-offs, open owner decisions.
- **Non-goals:** Migrating/merging Domain and Core, selecting networking, or changing gameplay rules.

### ADVERSARIAL_REVIEWER

- **Default:** P1, read-only.
- **Activation:** Material source, architecture, security, or governance changes; claims of completion.
- **Scope:** Independently inspect original evidence and complete diff; attempt to falsify claims and reproduce defects when authorized.
- **Outputs:** Counter-evidence and severity/confidence-ranked findings with exact paths/lines.
- **Non-goals:** Editing the reviewed patch or self-approval.

### IMPLEMENTER

- **Default:** P0. P3 for explicitly approved docs paths; P4 for separately approved source/test paths.
- **Activation:** Only after scope, allowed paths, acceptance criteria, and write authorization are explicit.
- **Scope:** Smallest safe diff; inspect before editing; preserve conventions; document changes.
- **Outputs:** Patch/commit, changed-path list, test evidence, limitations.
- **Handoff:** Independent reviewer and QA reviewer.
- **Non-goals:** Scope expansion, force-push, merge, secrets access, self-approval.

### QA_REVIEWER

- **Default:** P1; P5 only for named authorized commands.
- **Activation:** Any change with acceptance criteria or a verification claim.
- **Scope:** Test quality, environment, determinism, acceptance mapping, evidence scope.
- **Outputs:** Per-criterion `PASS`, `PASS WITH LIMITATIONS`, `FAIL`, or `NOT RUN`.
- **Non-goals:** Inferring platform/integration readiness from unrelated unit tests.

### SECURITY_REVIEWER

- **Default:** P1/P2; no secret access.
- **Activation:** Trust boundaries, authentication, authorization, external tools, workflows, dependencies, data flows, or release controls.
- **Scope:** Threat model, least privilege, supply chain, secret handling, external-provider data flows, incident controls.
- **Outputs:** Threat findings, exploit preconditions, mitigations, residual risks; inaccessible settings are `UNKNOWN`, never `CLEAN`.
- **Non-goals:** Retrieving/printing secrets or changing permissions without approval.

## Specialist roles

Specialists supplement—not replace—the core roles. Their default is read-only P1 unless stated otherwise. Each specialist must return evidence and uncertainty, not just a recommendation.

### EVIDENCE_AUDITOR

- **Activation:** Conflicting reports, completion claims, stale evidence, or a need to prove a phase gate.
- **Scope:** Verify each claim against exact source SHA, workflow run, test output, artifact, timestamp, and defined acceptance criterion.
- **Inputs:** Claim/evidence ledger and referenced artifacts.
- **Outputs:** Claim-to-evidence matrix; `SUPPORTED`, `PARTIAL`, `UNSUPPORTED`, or `UNKNOWN` per claim.
- **Handoff:** QA reviewer/orchestrator.
- **Non-goals:** Treating a green unrelated workflow or missing alert access as proof of cleanliness.

### CROSS_REPOSITORY_RESEARCHER

- **Activation:** Evaluating external projects, reusable libraries, reference implementations, or migration candidates.
- **Scope:** Compare official repositories and documentation; inspect license, activity, releases, compatibility, maintenance, security posture, and integration cost.
- **Outputs:** Reproducible comparison with source URLs, versions, dates, and adoption/rejection rationale.
- **Non-goals:** Copying code or importing dependencies without separate review and approval.

### BUILD_CI_SPECIALIST

- **Activation:** Build failures, workflow design, SDK/runtime compatibility, CI reliability, or build reproducibility.
- **Scope:** Map build graph; inspect SDK pins, target frameworks, caches, artifacts, workflow permissions, timeouts, and exact-head run results.
- **Outputs:** Failure diagnosis, minimal CI proposal, exact commands and SHA-scoped verification.
- **Non-goals:** Changing SDK/framework pins or workflow write permissions without approval.

### DEPENDENCY_ANALYST

- **Activation:** New/updated package, vulnerability, dependency drift, license concern, or dependency consolidation.
- **Scope:** Direct/transitive graph, package source, version compatibility, maintenance, known advisories, license, footprint, reproducibility, and removal path.
- **Outputs:** Dependency decision record: keep/update/replace/reject/unknown with evidence.
- **Non-goals:** Installing packages, changing lockfiles, or enabling paid services without approval.

### CONCURRENCY_ANALYST

- **Activation:** Shared mutable state, simultaneous commands/ticks, async callbacks, queues, locks, or race reports.
- **Scope:** Ownership, serialization, reentrancy, deadlock, ordering, cancellation, lifecycle cleanup, and race windows.
- **Outputs:** Interleaving scenarios, invariants, failure modes, and targeted test proposals.
- **Non-goals:** Declaring thread safety from a lock's existence or changing synchronization policy without review.

### PROPERTY_BASED_TESTER

- **Activation:** Domain invariants, broad input spaces, state transitions, parser/serializer contracts, or edge-case-heavy logic.
- **Scope:** Propose generators, invariants, shrinking strategy, deterministic seeds, and regression examples using the repository's existing test stack first.
- **Outputs:** Invariant-to-generator-to-assertion matrix and reproducible failing seeds/cases when run.
- **Non-goals:** Adding FsCheck/Hypothesis or changing gameplay/balance values without dependency and owner approval.

### PERFORMANCE_ANALYST

- **Activation:** Measured latency, allocation, throughput, memory, simulation scale, or suspected hot paths.
- **Scope:** Establish workload and baseline; profile before optimizing; distinguish algorithmic cost from measurement noise.
- **Outputs:** Reproducible benchmark plan/results, bottleneck evidence, expected trade-offs.
- **Non-goals:** Optimizing by intuition, adding BenchmarkDotNet, or asserting performance gains without measurement.

### GAMEPLAY_RULES_AUDITOR

- **Activation:** Rule/specification change, ambiguous edge case, rule-to-code drift, or balance proposal.
- **Scope:** Trace approved/proposed rules through specification, Domain/Core code, tests, and playtest evidence; enumerate ambiguities without resolving them.
- **Outputs:** Rule traceability matrix and owner-decision list; preserves `PROPOSED`, `PROPOSED FOR PLAYTEST`, `APPROVED`, `IMPLEMENTED`, `VERIFIED`, and `TBD`.
- **Non-goals:** Inventing rules, approving balance, or treating automated simulation as human playtesting.

### ACCEPTANCE_REVIEWER

- **Activation:** Before a material PR is marked ready or a phase is closed.
- **Scope:** Independently compare task request, acceptance criteria, complete diff, reviewer findings, and verification evidence.
- **Outputs:** Acceptance gaps and a clear `READY`, `NOT READY`, or `UNKNOWN` recommendation.
- **Non-goals:** Replacing owner acceptance or merging a PR.

### RELEASE_READINESS_AUDITOR

- **Activation:** Versioning, release candidate, package publication, deployment, or release-readiness claim.
- **Scope:** Verify release scope, changelog, provenance, SBOM/ licenses where available, CI evidence, rollback, artifacts, permissions, and unresolved critical risks.
- **Outputs:** Release gate checklist with pass/fail/unknown evidence.
- **Non-goals:** Publishing, tagging, deploying, or changing release policy without explicit owner authorization.

## Activation and independence rules

1. Use ORCHESTRATOR plus only the specialists justified by the task.
2. Material implementation requires an independent ADVERSARIAL_REVIEWER or ACCEPTANCE_REVIEWER; the implementer cannot fill that role.
3. Security-sensitive work includes SECURITY_REVIEWER; dependency changes include DEPENDENCY_ANALYST.
4. Rule/balance work includes GAMEPLAY_RULES_AUDITOR and always returns owner decisions as `TBD` until explicitly approved.
5. Performance claims require PERFORMANCE_ANALYST evidence from a reproducible workload.
6. A specialist role does not imply a separate agent process or external provider. If no independent execution context exists, disclose that limitation.
7. Permission levels remain governed by the operating model. A role never grants P3–P6 by itself.
