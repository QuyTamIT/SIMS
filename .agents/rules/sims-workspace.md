---
trigger: always_on
description: Shared SIMS repository contract and one editing agent at a time.
---

# SIMS workspace

- Read `AGENTS.md` at the SIMS root before editing; it defines the current paths, dependency direction, verification commands and database boundaries for both agents.
- Shared skills live only in `.agents/skills/<name>/SKILL.md`. Do not create Codex/Antigravity mirrors or reinstate the removed `abc` skill.
- Only one agent may edit this workspace at a time. If `.artifacts/repository-maintenance.lock` belongs to another task, remain read-only and hand off instead of editing. Never remove another task's lock or stop its processes.
- Preserve existing work. Do not initialize Git, reset files, delete artifacts, or run database writes as part of repository maintenance.

Paths above are relative to the SIMS root, not this rule file.
