# Dependency Audit

**Baseline SHA:** `0deea09e0a0dabe6fd70cdd6189a6d1140978042`

## Declared package policy

- Root central package file enables `ManagePackageVersionsCentrally` and transitive pinning.
- Root pins: Microsoft.NET.Test.Sdk 17.11.1, NUnit 4.2.2, NUnit3TestAdapter 4.6.0, coverlet.collector 6.0.2.
- Core.Tests locally disables central package management and pins Microsoft.NET.Test.Sdk 17.12.0, NUnit 3.14.0, NUnit3TestAdapter 4.6.0.
- No dependency update or package addition was made.

## Verification status

| Check | Status |
|---|---|
| Project/package declarations inventoried | VERIFIED |
| `dotnet list package --include-transitive` | NOT RUN |
| `dotnet list package --vulnerable` | NOT RUN |
| `dotnet list package --deprecated` | NOT RUN |
| Dependabot alert list | UNKNOWN — API access not available |
| Code Scanning alert list | UNKNOWN — API access not available |
| Full Git-history secret scan | NOT RUN |
| Dependency lock/reproducibility audit | NOT RUN |

## Assessment

The split package-management policy is a verified configuration difference. Vulnerability status is **Evidence Missing**, not “zero vulnerabilities”. CodeQL run success does not establish that the alert inbox is empty. A dependency/security disposition requires an authorized alert review and a reproducible local or CI package audit.
