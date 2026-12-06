# GitHub workflow and agent-skill hygiene tests

Run from the repository root:

```bash
python3 -m unittest discover -s tools/github_workflow_tests -v
```

The tests use only the Python standard library. They cover:

- The 14 tracked GitHub Actions workflows listed in
  `test_workflow_hygiene.py`: explicit top-level `contents: read` permissions,
  full 40-character Action SHA pins, positive job timeouts, checkout credential
  persistence disabled, and guarded workflow triggers.
- The Gitleaks pull-request job's minimal read permissions and the separate
  incremental/full-history scan configuration.
- The security research report's advisory severity normalization and safe
  handling of missing/null OSV metadata.
- Portable Agent Skills under `.agents/skills/`: required frontmatter fields,
  directory/name matching, kebab-case names, description length, H1 presence,
  and the 500-line specification limit.

The skill check intentionally validates the repository's simple, single-line
frontmatter convention with the standard library. It is not a full YAML parser
or a replacement for the upstream `skills-ref` validator.

The Domain/Python CI workflow also runs `actionlint` for workflow syntax,
schema, and expression checks, plus `zizmor` for static GitHub Actions
security analysis. These checks do not replace review of GitHub settings,
secret scanning, runtime CI evidence, or host/network security testing.

Update the expected workflow set and this document when the workflow inventory
changes.
