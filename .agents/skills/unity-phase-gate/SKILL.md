---
name: unity-phase-gate
description: Gate all Unity and Android work behind a verified existing Unity project and keep Unity APIs out of Domain and Core.
---

# Unity Phase Gate

## Purpose

Prevent premature Unity, Android, or mobile claims while ROADMAP Phase 6 is unexecuted, and protect the Domain/Core boundary from engine dependencies. `prototypes/CostOfStaying.UnityPrototype/` contains local scripts only and is not a complete Unity project.

## Mandatory first check

Before any Unity work, verify that `ProjectSettings/`, `Assets/`, and `ProjectSettings/ProjectVersion.txt` exist on the current branch. Their absence means no Unity project exists. In that case:

1. State that Phase 6 (6.1 through 6.6 in `ROADMAP.md`) is not executed.
2. Offer exactly two options: (a) create the project with explicit owner approval, or (b) restrict work to the local `prototypes/` scripts without claiming integration.

## Boundary rules

- Domain and Core (`netstandard2.1`) stay free of `using UnityEngine` and of Unity, FishNet, Netcode, and Mirror packages; `tools/repo_boundary_tests` enforces this.
- Unity integration proceeds as a managed plugin per ADR-101 and section 4 of `docs/architecture/DOMAIN_CORE.md`, with a Unity-side `IMatchClock` adapter.
- Unity `.meta` files remain versioned.

## Phase tools (only after a real project exists)

- The official Unity agent plugin (unity-cli, UI, build skills) once a Unity project and editor version exist.
- playcal for an edit, settle, verify loop in the live editor and for performance screenshots.
- Mobile CI (6.6) only after editor validation (6.5) passes.

## Prohibited

Do not claim Android or iOS builds or a working networked server without reproducible build outputs in CI on the current branch.
