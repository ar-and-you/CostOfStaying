# Project boundary regression tests

Regression guards for the current Domain/Core project separation. The tests use pinned `defusedxml` with DTD, entity, and external resolution disabled. They run in the
Domain and Python CI workflow (`python3 -m unittest discover -s tools/repo_boundary_tests -v`).

- No `ProjectReference` may be declared by `src/CostOfStaying.Domain` or
  `src/CostOfStaying.Core` while ROADMAP 2.5 holds ("do not migrate or merge
  projects until the decision and implementation plan are approved").
- No Unity/FishNet/Netcode/Mirror `PackageReference` may be declared by either
  project while the engineering baseline keeps Unity APIs out of Domain/Core.

These tests protect the live state; they are not architecture decisions. When
the owner approves the boundary (ADR-101) and a migration plan, update these
tests in the same change. See
`docs/operations/ADR_CATALOGUE_AND_BOUNDARY_VALIDATION_2026-12-07.md`.
