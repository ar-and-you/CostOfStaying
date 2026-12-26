# Tool and Host Compatibility

**Status:** REVIEWED 2026-12-22. Compatibility is a discovery claim, not proof of installation or authorization.

## Repository canonical format

Keep provider-neutral instructions in `.agents/skills/<skill-name>/SKILL.md`. Do not maintain duplicate copies unless a selected host requires a different native path and drift checks are defined.

| Host or source | Documented compatibility | Adoption posture |
|---|---|---|
| OpenAI Codex | `.agents/skills/` and `AGENTS.md` | Canonical project path |
| Gemini CLI | `.agents/skills/` alias or native skills path | Verify the selected CLI version |
| GitHub Copilot | Supported project-skill surfaces vary by product and harness | Verify exact surface before activation |
| Claude Code | Native `.claude/skills/` path | Optional compatibility mirror only |
| Unity official plugin | Claude Code, Codex, Grok, Google Antigravity, and GitHub Copilot CLI | Reference only while D5a and Unity project gates remain open |
| Unity official skills repository | Claude Code, GitHub Copilot, Cursor, Cline, and other agents | Reference only; review Unity Companion License and pin source |

## External candidates — not installed

| Candidate | Source and license evidence | Decision |
|---|---|---|
| playcal | `RizgarOzan/playcal`, Apache-2.0, pre-alpha v0.1.0, Python 3.10+ | Isolated pilot only after a real Unity project exists; pin commit and review forks/provenance |
| devkit-opencode | Multiple similarly named repositories and packages require publisher verification | Do not adopt until exact source, MIT terms, and compatibility are verified |
| mattpocock/skills | `mattpocock/skills`, MIT | Reference for TDD, debugging, and review after compatibility review; pin commit |
| Apple Game Porting Toolkit 4 | Official Apple developer documentation and GitHub repository | Reference only for Apple porting; not a current project requirement |
| StableStack | Official site found, but canonical repository, license, and activity were not verified | DO NOT ADOPT pending source and license verification |
| gdep | `pirua-game/gdep`, Apache-2.0; similarly named forks require provenance review | Do not install until source, license, security, and Unity compatibility are verified |
| Ruff | Existing repository tool pinned to 0.17.6 | Python `tools/` only; not a C# or Unity linter |

Official references: [Unity CLI 1.0](https://unity.com/the-unity-cli-1.0-is-here), [Unity plugin](https://docs.unity.com/en-us/ai/unity-plugin/about-unity-plugin), [Unity agent plugin repository](https://github.com/Unity-Technologies/unity-agent-plugin), and [Unity skills repository](https://github.com/Unity-Technologies/skills).
