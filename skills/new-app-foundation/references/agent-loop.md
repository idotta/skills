# The agent development loop

How an agent goes from an edit to verified behavior in the running app, and the docs that steer it. Worked example:
Neuroscope `AGENTS.md`, `CLAUDE.md`, `.agents/skills/{ns-ui-driver,ns-device-sim,qa-verify}/`,
`scripts/ns-ui-driver/cdp.mjs`, `src/Neuroscope.Avalonia/Services/{UiDriverSwitch,AgentDrivenSwitch}.cs`.

## Agent docs

```
AGENTS.md              commands, rules for every change, working style, git,
                       "read before the task" routing table, skills table      (tracked, short)
CLAUDE.md              @AGENTS.md + Claude-only notes                          (tracked)
AGENTS.local.md        machine notes: hosts, local tools                        (ignored)
CLAUDE.local.md        @AGENTS.local.md                                         (ignored)
.agents/skills/<name>/ skills shared by every agent
docs/                  architecture, build-and-test, decisions/, domain references
```

- The routing table (task type -> the one doc to read first) keeps AGENTS.md short and context focused.
- Each rule has one canonical home; other files link to it. When a rule changes, its doc changes in the same PR.
- Agent-specific skill folders link to `.agents/skills/` through a setup script (junction or symlink); a doctor
  script checks it. Workstation setup stays out of the product's CI verdict.
- Skills worth having per app: host conventions, UI driver, simulator (if any), PR writer and QA hand-off
  (user-invoked), and the QA verifier that ships inside QA builds. Vendored skills are refreshed by their tool, never
  edited in place.
- Guards (gate lock, line-ending safety, output paths) live in scripts. Hooks may call those scripts; they are not the
  only enforcement, since other agents and humans run without them.
- Semantic code tools for meaning (definitions, callers, rename impact): in .NET, `cslq` with a workspace readiness
  check that tells "no result" from "failed to load", and an explicit file-read fallback whose conclusions are labelled
  as bounded.
- Check: docs-lint on routing references, skill table entries and documented commands.

## Dev tooling switches

| Piece | Compile switch | Runtime | Notes |
|---|---|---|---|
| UI driver (CDP server) | `UiDriver` -> `UIDRIVER` | explicit opt-in: `--ui-driver[=port]` or `APP_UIDRIVER=1` | loopback only; verify the actual bind address |
| Markup hot reload | `UiHotReload` -> `UIHOTRELOAD` (separate, Debug default) | on when compiled in | refused in every publish, QA included |
| Simulator adapter | `Simulator` -> `SIMULATOR` | `--simulator=<instance>` only | fails startup on a bad instance |
| Agent ownership indicator | needs `UIDRIVER` | `--agent-driven` / `APP_AGENT_DRIVEN=1` | visible frame and title; wording configurable |
| Dev instance | needs `UIDRIVER` | `--instance <name>` | data root, mutex and endpoint derived from it; malformed values rejected |

**Production is the default publish channel and the tooling fails closed** (`PublishChannel=Production|QA`): the UI
driver or simulator in a publish is refused unless `PublishChannel=QA`, and never with AOT, trimming or `ShipBuild`;
a production telemetry environment with any dev switch is refused; a post-publish inventory check fails when a
production payload contains instrumentation. Templates: `assets/host/DevTools.targets`, see `asset-map.md`.

## The loop

1. Edit.
2. Build the dev profile.
3. Optional: start the simulator instance and set its ground truth.
4. Launch with `--ui-driver --instance <name> --agent-driven` (and `--simulator=<name>`), on a synthetic data
   profile; wait for the readiness probe, not a fixed delay.
5. Snapshot the accessibility tree; select the target by stable `AutomationId`, then by name; require a unique match;
   pick dialog targets explicitly.
6. Act through normal input on the same connection that resolved the target (node ids can be connection-local).
7. Re-read state; assert on an observable postcondition. Screenshot when the claim is about rendering, clipping,
   focus or theme; DIPs drive input, pixels scale with the display.
8. Markup change: save, wait for the reload to be observable, re-read. Code, catalog or package change: rebuild and
   relaunch.
9. Before reporting success, confirm on a **fresh launch**: post-reload state differs from a cold start.
10. Device data on screen: compare with the simulator's ledger.

## Driver CLI

One zero-dependency script (Node) with bounded calls and loopback-only connections, so it runs anywhere and over an
ssh tunnel to a test PC. Commands: target list, snapshot (flat list: role, name, automation id, bounds, value,
checked as boolean, enabled, offscreen), `click --id/--name`, `type`, `key`, `scroll`, `wait-stable`, `shot` (reports
the scale), `dump <name>` for sanitized drawing state. Its `--help` is the source for every command table in skills,
checked by docs-lint. Put the CDP server behind a thin adapter so it can be swapped (Neuroscope uses the
preview-grade `Chrome.DevTools.Avalonia`; Avalonia's DevTools MCP is the paid alternative).

## Accessibility and drawn content

- `AutomationProperties.AutomationId` on every interactive control (stable, untranslated) and
  `AutomationProperties.Name` (localized, for people). A test checks both on interactive controls.
- Owner-drawn controls expose a sanitized state dump through the driver (series, ranges, markers), and a test asserts
  every such control registers.

## Data that leaves the machine

Synthetic profiles by default. Inspect the exact pixels before a screenshot goes into a PR, tracker or external model:
accessibility text cannot show what a canvas, image or native popup contains. Do not add a bulk endpoint that returns
every personal identifier the app knows.

## Parallel agents

Each worktree runs its own instance: data root, single-instance mutex and endpoint derived from the instance, with the
endpoint confirmed by a successful probe before the agent declares readiness. Production stays single-instance.

## The shipped package

The dev driver never ships, so every agent verification is about a different binary. Smoke the exact package: install,
launch, one relevant operation through OS automation (FlaUI/UIA on Windows), uninstall. Run it on release candidates
in CI.

## QA agents

A QA build is a non-production channel: driver compiled in, hot reload out, telemetry `qa`. It ships with a start
script, the driver CLI and the QA verifier skill, so QA's agents have the driver and the contract inside the
artifact: one tracker issue per fix, verdict and findings on that issue, agents never merge or approve. The skill's
command table is generated from the driver's help. The build manifest (SHA, channel, hashes) travels with it.
