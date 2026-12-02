---
name: app-ui-driver
description: Inspect and exercise the running desktop app in a synthetic development or QA profile through its local CDP driver. Use for input, accessibility, focus, layout and markup reload verification.
---

# Desktop UI verification

Launch the instrumented host with `--instance ui-check --ui-driver --agent-driven` and a synthetic fixture. Obtain the resolved data root from this launch. The client reads the port from its readiness file, or accepts an explicitly verified port. Different worktrees need distinct writable profiles.

From the repository root, run `node scripts/ui/cdp.mjs --help`. Use `pages` and select the intended page. Act on a fresh unique AutomationId or a unique accessible name. Coordinates are DIPs. Open dialogs have their own targets. Re-read the state after input, navigation, locale changes and reload. Inspect the actual screenshot when testing rendering. Confirm on a fresh launch before recording a pass.

<!-- driver-help -->
```text
node scripts/ui/cdp.mjs (--port <port> | --data-root <directory>) [--target <pageId>] [--dialog] <command>
pages                        List selectable windows
ui                           Show controls and bounds in DIPs
bounds --id <id>             Resolve a selector and report its current bounds
click --id <id>              Resolve, hit-test and click on one connection
type <text> --id <id>        Click the selected input and insert text
key <key>                    Send a letter, digit, F1-F24, Enter, Escape, Tab or Space
scroll <deltaY> --id <id>    Dispatch a signed CDP wheel delta at the control
wait-stable --id <id>        Wait for two matching visible observations of the selected control
shot <new.png>                Capture a fresh PNG and report pixels per DIP when measurable
dump <name>                  Read an opted-in numeric drawing summary
Selectors accept --name <localized-name> when a stable AutomationId is unavailable.
Use --target for ambiguous pages. Use --dialog with an explicit modal page.
```
<!-- /driver-help -->

For `dump sparkline`, the app may expose a readonly, visible **diagnostic-build-only** accessibility value with AutomationId `drawing-state-sparkline`. Its JSON may contain only nonnegative integer `seriesCount` and `pointCount`, and two-number `xRange` and `yRange` arrays. Expose these fields only for explicitly approved synthetic geometry. A diagnostic field is optional. Keep private text, identifiers and raw sample arrays out of it.

Record the artifact or commit, initial state, input, expected result and actual observation. Review synthetic pixels before external use. Saving the file alone does not verify it.
