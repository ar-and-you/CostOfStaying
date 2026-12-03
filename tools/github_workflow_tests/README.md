# GitHub workflow hygiene tests

Run from the repository root:

```bash
python3 -m unittest discover -s tools/github_workflow_tests -v
```

The tests use only the Python standard library. They cover the four tracked workflows and check:

- explicit top-level `contents: read` permissions;
- full 40-character commit SHA pins for referenced external Actions;
- positive `timeout-minutes` on each job;
- `persist-credentials: false` on every checkout step;
- no silent introduction of privileged `pull_request_target` or `workflow_run` triggers;\n- OpenCode review is manual-only, requires explicit public-source sharing approval, and is pinned to a specific CLI version.

These are deliberately narrow static guardrails, not a replacement for actionlint, zizmor, GitHub settings review, secret scanning, or runtime CI evidence. Update the expected workflow set and this document when the workflow inventory changes.
