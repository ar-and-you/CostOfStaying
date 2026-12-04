# OpenCode Review Integration Record

**Status:** LIMITED — manual execution only; explicit public-source sharing confirmation required for every run.  
**Recorded:** 2026-12-03  
**Scope:** Static, read-only engineering review of the public CostOfStaying repository.

## Provider and model

- CLI product: OpenCode CLI, pinned to `@opencode/cli@2.4.4`.
- Model route: `opencode/deepseek-v4.1-flash-free`.
- Provider route: OpenCode Free Models. The exact upstream inference operator and serving region were not independently established during the initial test.
- Cost: the selected route was listed as free at setup time. Availability, rate limits, and future pricing may change; no paid API key or billing secret is configured by this workflow.

## Data sent and initial test

- Repository: `ar-and-you/CostOfStaying`, public visibility.
- Initial test source SHA: `a9e8c9dbf909bb0a661212b7ee4646f6c5d5b66c`.
- Initial Actions run: [47013628624](https://github.com/ar-and-you/CostOfStaying/actions/runs/47013628624).
- Data sent: the checked-out public source tree and repository documentation/configuration used by the reviewer. The model generated a report containing nine findings.
- No repository secret, private key, password, or user-private dataset was intentionally supplied. The workflow token had `contents: read` only and no repository write permission.
- The initial test happened before the review identified that PR-triggered execution and repository-sourced agent policy were insufficiently isolated. It ran on a GitHub-hosted ephemeral runner; the reviewer had shell access during that first run but did not modify tracked files or perform Git write operations.

## Retention, training, and region

Retention, provider-side logging, model-training use, and serving region were **not verified** for the initial run. Do not infer that prompts or source excerpts are not retained or are excluded from training. This uncertainty is why future runs are manual and require an explicit per-run confirmation.

## Owner authorization and execution gate

The workflow does not run from `main`. Removing its dedicated review branch makes it unavailable; branch consolidation does not change this gate or authorize sending source to the provider.

The owner approved integrating OpenCode and using a free model in the conversation on 2026-12-03. That approval is bounded to reviewing this public repository; it is not evidence of provider retention/training terms or approval to send private repositories, secrets, or personal data.

Every future workflow invocation requires the operator to select the dedicated review branch and set `approve_public_source_sharing=true`. The confirmation explicitly acknowledges that public source and documentation will be sent to the configured external model route and that provider retention/training details have not been verified. No automatic pull-request trigger is enabled.

## Current safeguards

- Workflow trigger: manual `workflow_dispatch` only; no `push` or `pull_request` trigger.
- Branch gate: only `automation/opencode-readonly-review` can run the job.
- GitHub token: `contents: read`; checkout does not persist credentials.
- Action and CLI versions are pinned.
- OpenCode reviewer uses a default-deny permission policy. Only repository-scoped `read`, `glob`, `grep`, and `list` actions are allowed; shell execution, edits/writes/patches, subagents, web access, plugins/MCP actions, and all other actions remain denied.
- Reads of `.env`, `.env.*`, and matching nested paths are denied. Access outside the checked-out workspace is denied via `external_directory`.
- No automatic commits, pushes, merges, PR edits, branch deletion, or repository settings changes.
- Results are written to the Actions job summary and logs.

## Required review before widening scope

Before enabling any automatic trigger, private repository, additional provider/model, write capability, or longer-term retention, separately review and record provider terms, retention/training settings, region, permissions, cost, and explicit owner approval. Keep this integration read-only unless a separately approved change defines a narrowly scoped repair workflow.
