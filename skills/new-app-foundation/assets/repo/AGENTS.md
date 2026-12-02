# App engineering guide

Start each feature with one real use case and one refused path. Keep domain rules in the operation reached by every editor. Back uniqueness and referential integrity with storage constraints or transactions. Pass dependencies explicitly. Sensitive operations receive their actor and audit writer at the boundary.

## Commands

- Run the [engineering gate](scripts/gate.ps1) with PowerShell 7. It prints the SDK, runs each profile in its own output tree and reports skipped steps. Raw build commands bypass its lock.
- Use `cslq ready` before semantic C# queries. If the workspace fails to load, inspect the relevant files and report the limits of that inspection.
- For live UI work, use a fresh synthetic profile. Inspect the visible result after input and verify on a fresh launch after markup reload.

## Read before the task

| Change | Read |
|---|---|
| Build profiles or CI | [Gate](scripts/gate.ps1) |
| Live desktop behavior | [UI driver](.agents/skills/app-ui-driver/SKILL.md) |
| Delivery and acceptance | [QA handoff](docs/qa-handoff.md) |

## Skills

| Skill | When |
|---|---|
| `app-ui-driver` | Observe and exercise the running desktop app with its local CDP endpoint. |

Maintain shared skills in the canonical directory above. Run the local [setup](scripts/setup-agent-skills.ps1) and [doctor](scripts/doctor-agent-skills.ps1) if an agent expects its own skill folder. Review a recurring failure for a test or a narrow gate. Retire prose and checkboxes once the check covers them.
