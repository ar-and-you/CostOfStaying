# D8 — بروتوكول اختبار اللعب البشري

**Status:** `PROPOSED — EXECUTABLE ONLY AFTER OWNER APPROVAL & TECHNICAL VERIFICATION OF CONSENT/DELETION MECHANISMS`  
**Decision gate:** `READY_FOR_DRAFTING` — this document is a proposal, not authorization to recruit participants, run sessions, or collect participant data.  
**Governing policy:** `docs/decisions/D7_PRIVACY_POLICY.md`  
**Supporting materials:** `docs/quality/PLAYTEST_PLAN.md` and `docs/quality/PLAYTEST_EVIDENCE_TEMPLATE.md`

> **Mandatory prohibition:** No actual human playtest session may begin, and no participant data may be collected, until the project owner explicitly approves this D8 document and the consent, withdrawal, deletion, and deletion-verification mechanisms have been implemented and technically tested. Required privacy/legal reviews and operational prerequisites in D7 must also be completed. Reaching the sample target or passing CI does not waive this gate.

## 1. Purpose, scope, and decision boundaries

This protocol defines how to prepare, conduct, review, and report controlled human playtest sessions for the proposed game rules and balance. Its purpose is to produce traceable experimental evidence—not to approve gameplay rules automatically.

The existing playtest plan sets a target of at least **10 valid human sessions**, involving **four participants**, or a documented justification for a different participant count. Automated simulations, smoke tests, developer-generated sessions, and synthetic records are not human sessions and must never be counted toward this target.

The protocol is subordinate to D7. For D8 sessions:

- Use random pseudonymous session IDs only in the playtest evidence set.
- Do not collect participant real names, email addresses, phone numbers, account handles, or other direct identifiers.
- Obtain voluntary, informed, documented consent before a session begins.
- Explain the purpose, data collected, intended use, withdrawal right, and deletion request route before consent.
- A participant may withdraw at any time without penalty.
- Execute and verify a participant deletion request within **14 calendar days at most**, consistent with D7.
- Retain research/play records after identity has been removed completely and irreversibly, only for the approved analysis/research purpose. Do not describe pseudonymous records as anonymous.
- Do not use data for a secondary purpose without an appropriate basis and consent/review as required by D7.

This document does not settle the remaining D7 questions, establish legal compliance, authorize a data processor or storage location, or establish retention periods for other data categories.

## 2. Human-session protocol

### 2.1 Preparation (before recruitment or collection)

The session owner must complete and record a readiness review:

1. Obtain explicit owner approval of this D8 protocol.
2. Implement and test the consent/notice flow, consent-state recording, withdrawal path, deletion-request intake, deletion execution, and deletion verification. Test with synthetic data only before approval to conduct human sessions.
3. Define the data inventory, purpose, access roles, storage location, security controls, backup handling, deletion scope, and retention schedule for each data category. Resolve the applicable open D7 reviews, including legal/privacy review for the target market and participant age group.
4. Confirm that raw session records are stored outside Git in a private, access-controlled location. Raw records, consent evidence, participant communications, and potentially identifying free text must not be committed to the repository, public issues, CI logs, or public artifacts.
5. Freeze the rules/specification revision, build version, configuration, instrumentation, and session script for the planned cohort. Record the relevant revision and commit SHA.
6. Prepare the same neutral facilitator briefing, task sequence, metrics definitions, questionnaire, and stop conditions for every comparable session.
7. Assign a random, non-semantic session ID. Do not encode names, contact details, dates of birth, or other identifying information in the ID.
8. Confirm that the facilitator knows how to pause or stop a session and how to honor withdrawal immediately.

If any prerequisite is missing, the session must not proceed.

### 2.2 Participant notice and consent

Before any gameplay or collection:

1. Give the participant a clear, neutral explanation of the test purpose, activities, expected duration, data fields, analysis purpose, storage/access approach, and deletion route.
2. State that participation is voluntary, refusal has no penalty, and withdrawal is available at any time.
3. Explain that deletion requests will be executed and verified within no more than 14 calendar days.
4. Explain which play records may be retained only after complete and irreversible anonymization for research/analysis, and distinguish those records from pseudonymous or otherwise linkable data.
5. Obtain and record affirmative, voluntary, informed consent before starting. A missing, ambiguous, or withdrawn consent state means no session data may be collected or retained as valid evidence.
6. Record only a consent-confirmed state and the minimum non-identifying process reference required for audit. Do not place a participant name, email, signature image, or contact detail in the playtest evidence record or Git.

The consent implementation and its proof of operation must be reviewed before human sessions. This protocol does not claim that such an implementation currently exists.

### 2.3 Session execution

1. Verify the approved build, rules revision, configuration, and session ID before starting.
2. Deliver the standardized briefing without teaching or suggesting a winning strategy.
3. Keep the rules and configuration fixed throughout the cohort and, in particular, within each session. Do not silently change a build or parameter mid-session.
4. Record only the approved, necessary metrics, using consistent definitions:
   - starting and ending Vitality;
   - time to first Spirit transition;
   - successful and rejected Suffering Transfers;
   - Collapse events;
   - Spirit activity and votes;
   - Betrayal totals/changes;
   - disconnects/reconnects;
   - voluntary quits and non-identifying session-end reason;
   - comprehension questionnaire scores (1–5) and sanitized qualitative observations.
5. If a metric cannot be captured, mark it `NOT_CAPTURED`; never infer or fabricate a value.
6. If the participant withdraws, stop the session and collection immediately, mark the session `WITHDRAWN`, and initiate the approved deletion workflow. Do not pressure the participant to continue or ask for a reason.
7. Record technical interruptions, protocol deviations, build changes, and missing measures without adding identifying details.

### 2.4 Session closure

1. Stop collection and confirm that the session has ended.
2. Review the record for completeness, protocol deviations, accidental identifiers, secrets, and unsafe free text.
3. Store raw records only in the approved private location with access limited to authorized roles.
4. Create the integrity manifest described in Section 4 for the approved evidence artifact. Do not publish hashes of identity-bearing raw files.
5. Assign `PENDING_REVIEW`, `VALID`, `EXCLUDED`, or `WITHDRAWN` status with a concise non-identifying reason.
6. Provide the participant with the approved withdrawal/deletion route and any required receipt that does not expose another participant's information.
7. Do not copy raw participant data into Git. Only reviewed, aggregated, irreversibly anonymized outputs may be considered for repository publication, subject to D7 and owner approval.

## 3. Participant and session validity

### 3.1 Participant eligibility

A participant may be included only when all of the following are true:

- The participant belongs to the population approved for the study after the required age-group and legal/privacy review.
- The participant receives the required notice and gives voluntary, informed consent before collection.
- The participant can freely stop or withdraw.
- The session can be conducted under the approved protocol and fixed test configuration.

Do not collect additional demographic or identity attributes merely to describe the sample. Any proposed eligibility or demographic field must first be justified, minimized, and approved under D7. This protocol does not independently establish an age threshold or legal capacity rule.

### 3.2 Conditions for a valid analytical session

A session may be marked `VALID` only after review confirms:

- Consent was confirmed before the session and was not withdrawn during the retained observation period.
- A unique random pseudonymous session ID is present and contains no identifying semantics.
- The rules/specification revision, build version, commit SHA (if applicable), environment, session duration, and participant count are recorded.
- The standardized briefing and materially consistent procedure were followed.
- The rules/build/configuration remained stable, or any deviation is fully recorded and the reviewer explicitly determines that the affected measures remain usable.
- Required metrics are recorded or explicitly marked `NOT_CAPTURED`.
- The evidence record contains no direct identifiers, secrets, or identifying free text.
- A reviewer has recorded a reasoned validity decision and limitations.

A session can be valid for some measures and unusable for others. Where partial use is allowed, the report must identify the excluded measures and explain the limitation; do not silently treat incomplete data as complete.

### 3.3 Exclusion and withdrawal

Mark a session `EXCLUDED` from the relevant analysis when, for example:

- Consent was absent, invalid, or not confirmed before collection.
- The participant withdrew; mark it `WITHDRAWN` and apply the deletion workflow rather than retaining it as valid evidence.
- The session is materially incomplete or its required provenance cannot be established.
- The build, rules, or configuration changed without sufficient evidence to interpret the affected measures.
- Instrumentation failed or records are corrupted in a way that prevents reliable interpretation.
- The session violated the approved procedure or contains unresolved privacy/security concerns.

Never count an excluded, withdrawn, synthetic, automated, or unreviewed session toward the minimum of 10 valid human sessions. Do not preserve withdrawn identifiable or pseudonymously linkable records merely to maintain the sample size. Any irreversibly anonymized aggregate retention must follow the D7-approved boundary and must not defeat a participant's rights.

## 4. Evidence model and integrity

### 4.1 Session evidence record

Use `docs/quality/PLAYTEST_EVIDENCE_TEMPLATE.md` as the starting structure. The following is the minimum repository-safe schema for a reviewed record; fields must not contain PII:

| Field | Requirement |
|---|---|
| `session_id` | Random pseudonymous session ID; unique, non-semantic |
| `session_status` | `PENDING_REVIEW`, `VALID`, `EXCLUDED`, or `WITHDRAWN` |
| `session_date_utc` | UTC timestamp or appropriately coarsened UTC time where exact timing could identify a person |
| `rules_revision` | Exact rules/specification revision |
| `build_version` | Tested build identifier |
| `git_commit_sha` | Full SHA when a repository build is used |
| `environment` | Non-identifying platform/environment description |
| `duration_minutes` | Session duration |
| `participant_count` | Count only; no participant names or persistent participant IDs |
| `facilitator_code` | Non-identifying facilitator code |
| `consent_confirmed` | Boolean/process state only; no signature or identity evidence |
| `metrics` | Approved gameplay measures, with unavailable values marked `NOT_CAPTURED` |
| `questionnaire` | 1–5 comprehension scores and sanitized summaries |
| `deviations` | Non-identifying protocol/build deviations |
| `review` | Reviewer code, review date, validity decision, rationale, limitations |
| `artifact_hashes` | SHA-256 hashes for the approved evidence artifacts |
| `integrity_timestamp_utc` | Timestamp when the manifest was generated |

Do not add real names, email addresses, phone numbers, account IDs, IP addresses, device advertising IDs, signatures, contact details, or raw free-text that could identify a participant. Do not create a persistent cross-session participant identifier unless a separately approved D7 review explicitly establishes its necessity and safeguards.

Consent administration records and deletion-request handling must remain in the separately controlled process required by D7; do not embed identity or contact mappings in the session evidence schema. The deletion workflow must still be able to locate and delete the participant's in-scope data without adding direct identifiers to the analytical record.

### 4.2 Integrity and provenance

For each approved evidence package:

1. Canonicalize the repository-safe evidence artifact using a documented, stable serialization (for example, UTF-8 JSON with deterministic key ordering and line endings).
2. Compute a SHA-256 digest for each included artifact and record it in a manifest alongside the full rules revision, build version, commit SHA, and UTC manifest timestamp.
3. Recompute the digest when the artifact is reviewed or transferred and compare it with the recorded value. A mismatch invalidates the integrity check until investigated.
4. Keep the manifest and artifact together in the approved private evidence store. Publish only an approved aggregate/anonymized report or manifest where D7 and owner approval permit it.
5. Treat hashes as integrity checks, not proof of participant identity, consent, authorship, or legal compliance. A hash does not make PII safe to publish; never hash and publish an identity-bearing raw file as a substitute for removing PII.

Timestamps must not be more precise than necessary. If exact timing could reveal a participant, retain precise timestamps only in the restricted operational record and use a coarsened timestamp in the analytical artifact.

### 4.3 Analysis outputs

The cohort report should include:

- number of sessions conducted, valid, excluded, and withdrawn;
- number of participants as a count, without identifying details;
- exact rules/build revisions and test period;
- missingness, deviations, and exclusion reasons in non-identifying categories;
- median, range, and distributions for relevant measures, with sample size;
- questionnaire summaries and sanitized qualitative themes;
- limitations, possible confounders, and any evidence that contradicts the initial hypothesis.

Use median/range and distributions; do not infer balance from a single average or a single session. Change one variable per experimental round where practicable. Ten valid sessions is a minimum sample condition, not sufficient proof of balance or a rule-approval decision.

## 5. Feeding evidence into gameplay and balance decisions

Human playtest results are advisory and experimental evidence for review of `D-05`, the proposed gameplay rules, and balance decisions. They do not themselves amend a rule, approve a value, or authorize code changes.

For each proposed finding:

1. Identify the exact rule, mechanic, or balance hypothesis under review.
2. Link the finding to the relevant rules revision, build version, commit SHA, session cohort, and evidence-manifest hashes.
3. Summarize the observed pattern, sample size, distributions, exclusions, missing data, and contradictory observations.
4. Separate observed facts from participant opinions, facilitator interpretation, and proposed design changes.
5. State the proposed decision and its expected effect, risks, and testable acceptance criteria.
6. Submit the evidence and recommendation to the appropriate owner decision record. The owner must explicitly accept, reject, or request another experiment for each rule/value.

No playtest report, script, agent, or automated pipeline may directly modify Domain/Core source code, gameplay policies, handlers, constants, or production configuration. Any implementation requires a separately authorized change, reviewed diff, and the repository's required CI verification. Do not treat a test result as approval of an architectural decision or a gameplay rule.

## 6. Approval and execution gates

The following gates are cumulative:

| Gate | Required evidence | State before approval |
|---|---|---|
| D8 document approval | Explicit owner approval of this exact protocol revision | Pending |
| D7 operational readiness | Consent, notice, withdrawal, deletion, and deletion-verification mechanisms implemented and technically tested | Pending verification |
| Privacy/legal readiness | Applicable data inventory, age-group/market review, storage/access/retention/backup decisions, and required specialist review | Open where unresolved in D7 |
| Session readiness | Fixed rules/build/configuration, facilitator script, instrumentation, secure storage, and evidence template reviewed | Pending |
| Cohort completion | At least 10 valid human sessions and four participants, or documented justified variance | Not started |
| Rule decision | Owner's explicit per-rule decision based on reviewed evidence | Pending |

**Execution prohibition:** Until all applicable pre-session gates above are satisfied, no human session may be conducted and no participant data may be collected. `READY_FOR_DRAFTING` is permission to prepare this proposal only; it is not permission to execute it.

## 7. Related documents

- `docs/decisions/D7_PRIVACY_POLICY.md` — governing privacy, consent, withdrawal, and deletion decisions.
- `docs/quality/PLAYTEST_PLAN.md` — target sample, session measures, and analysis principles.
- `docs/quality/PLAYTEST_EVIDENCE_TEMPLATE.md` — per-session evidence template.
- `docs/02_GAME_RULES_SPECIFICATION.md` — proposed rules specification; not automatically approved by playtest completion.
- `docs/governance/OPEN_DECISION_REGISTER.md` — authoritative project decision-gate status.

**Current status remains `PROPOSED`.** This document must be explicitly approved by the owner and its technical/privacy prerequisites verified before any field execution.
