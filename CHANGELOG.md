# Changelog

All notable changes to CostOfStaying are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to no published versioning contract yet: the project is in
**pre-production**, there is no released binary or deployed service, and gameplay
values recorded anywhere remain proposals until an explicit owner decision says
otherwise.

## [Unreleased]

### Added

- Enforced well-formed credential verification requests and outcomes in Host: requests require a valid match scope and non-empty payload; authenticated results require a valid server-assigned ActorId; denied results carry no usable identity and require a stable denial category; default-initialized values are explicitly detectable as malformed.

- GitHub issue templates (bug report, feature/proposal, audit report) and template
  configuration that routes vulnerability reports to the private flow described in
  `SECURITY.md` instead of public issues.
- This changelog.

### Notes

- No released versions exist. Previous work is recorded in `ROADMAP.md`, the decision
  and policy registers under `docs/`, and dated audit reports at the repository root.
- The six CI-audited areas (Domain, Core, Server.Runtime, Host, Python tools, and the
  `.github/workflows` set) are described in `docs/quality/CI_MATRIX.md`; the presence
  of a workflow file is not evidence of a successful run.
