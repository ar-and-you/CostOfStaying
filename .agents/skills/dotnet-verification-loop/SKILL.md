---
name: dotnet-verification-loop
description: Run the mandatory deterministic .NET verification loop (build, tests, parity) before declaring any code change complete.
---

# .NET Verification Loop

## Purpose

Guarantee that every change to `src/`, `tests/`, or `tools/` is verified by the repository's deterministic build-and-test loop before the agent reports completion. This skill enforces the AGENTS.md completion-report rule: never record a result that was not actually executed.

## Required baseline

1. Identify what changed: Domain, Core, Host, Server Runtime, or Python tools.
2. Read `AGENTS.md` and `ROADMAP.md` if the change touches boundaries or CI.

## Verification procedure

1. From the repository root, run:

   ```
   dotnet restore CostOfStaying.sln
   dotnet build CostOfStaying.sln --configuration Release --no-restore
   dotnet test CostOfStaying.sln --configuration Release --no-build
   python3 tools/balance_simulator/test_parity.py
   ```

2. If Core was touched, run from `tests/CostOfStaying.Core.Tests/`:

   ```
   dotnet test CostOfStaying.Core.Tests.csproj
   ```

3. If parity tests, `ParityRunner`, or `MatchSim` were touched, rerun the nine deterministic scenarios in `tests/parity/` and confirm the golden lock still holds.
4. Record each command with its actual exit status in the completion report. If a command could not run, state the reason; do not claim success.

## Boundaries

- The root `global.json` pins SDK `10.0.100`; libraries target `netstandard2.1`. Do not conflate the SDK pin with the library target frameworks.
- A passing local Python simulator test does not prove C# and Python parity; the authoritative cross-language comparison lives in `tests/parity/`.
- Do not change target frameworks, SDK versions, or `global.json` without documented justification.

## Output format

Provide:

1. commands actually executed and each result;
2. test counts and any warnings observed;
3. what was not verified (Unity, Android, network, human playtests);
4. remaining risks and the proposed follow-up.
