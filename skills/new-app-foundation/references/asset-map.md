# Starter asset map

Copy the selected overlay into a target repository. Begin with a working SDK-style solution, its first feature, a refused operation and at least one real view. The reference names are `App.slnx`, `src/App.Core`, `src/App.Host` and `tests/App.Host.ViewTests`. Replace the names, assembly URIs, namespaces, version, release owner and product identity together. Use PowerShell 7.2+ and Node 22+ for the gate. The installed-package UI smoke uses Windows PowerShell 5.1.

## Repository overlay

Copy [assets/repo](../assets/repo/) at the repository root. Each row describes what must be adapted and what can be omitted.

| Asset within `repo/` | Purpose, adaptation and removal |
|---|---|
| `AGENTS.md` | Canonical rules and task routing. Replace example paths and commands. Remove skill rows and routing links together with their optional modules. |
| `CLAUDE.md` | Imports the canonical guide. Keep agent-specific notes short. Omit for teams without this reader. |
| `.agents/skills/app-ui-driver/SKILL.md` | Running-app procedure with generated CLI help. Regenerate the marked block with `node scripts/ui/cdp.mjs --help` after a CLI change. Remove with the desktop driver. |
| `scripts/setup-agent-skills.ps1` | Creates the local junction on Windows or symlink on other systems, then runs the doctor. Run once for agents that require the alias. Existing unrelated directories require the operator to choose how to reconcile their contents. |
| `scripts/doctor-agent-skills.ps1` | Confirms the adapter resolves to the canonical skill directory. Remove with the setup helper. Workstation link setup is outside the product gate. |
| `scripts/docs-lint.ps1` | Checks the Skills table, local links and concrete backticked file paths in the router and skill entry points, tracked decision IDs, and the CLI-help block when installed. Keep route links relative to their document. Fenced examples are excluded from route checks. Remove a conditional check when retiring its contract. |
| `gitignore-additions.txt` | Append the applicable lines to the target’s .gitignore. Ignore the locally created agent link, scratch state and build outputs. Discard the fragment after applying it. |
| `.editorconfig` | LF, final newline, C# naming/style and documented policy exceptions. Batch and command files use CRLF. Keep rules appropriate to the target. |
| `.gitattributes` | VCS normalization and binary asset handling. Change it with editor rules if requirements differ. |
| `global.json` | SDK feature band with latestPatch and the MTP runner. Replace the SDK with one supported by all selected packages. Use disable for exact-patch reproducibility. |
| `Directory.Build.props` | Central TFM, artifacts output, scoped bans, test discovery and reviewed three-part Version. AnalysisMode is All with a numeric pinned AnalysisLevel. Budget for analyzer churn on upgrades. A team with an established smaller rule set can choose recommended analysis plus promoted diagnostics. Review .Tests/.ViewTests/.TestSupport conventions and narrow project-name filters. |
| `Directory.Build.targets` | Promote MSBuild-task warnings and derive exceptions from compiler warning policy. Adds test dump/report extensions. Remove exceptions or extensions that no longer serve the build. |
| `Directory.Packages.props` | Central package pins for the optional modules and MTP. Keep the transitive SQLite native library pin with the CDP package until its dependency graph clears the advisory. Drop entries for removed modules after checking the restored graphs. |
| `BannedSymbols.txt` | Time/IO/blocking restrictions for the explicitly selected domain/protocol projects. Adapt symbol scope, project names and exemptions. Drop the associated analyzer registration if unused. |
| `nuget.config` | Explicit public source with source mapping and example private feed. Configure matching source patterns and job-scoped credentials only for feeds the product uses. |
| `scripts/gate.ps1` | Local/CI entry point with per-profile restore/build, test and format outputs, standalone catalogs and docs lint. Set solution, host, catalog, shipped locales and optional pseudo-locale. Retire unused profiles and their CI/audit equivalents. A skipped local step produces PARTIAL. Commands outside the gate bypass its file lock. |
| `.github/workflows/ci.yml` | Calls the same gate and collects diagnostics on failure. Adapt runner, branches and private-feed setup. Use the target CI provider’s equivalent when needed. |
| `.github/workflows/nightly.yml` | Checks each restored graph for advisories and outdated direct dependencies. Reads structured problem entries and routes failure to the assignable username in the AUDIT_OWNER repository variable. Adapt that owner and the profile matrix. If dropping this job, explicitly decide how low advisories are handled. |
| `.github/dependabot.yml` | Groups dependency and Action updates. Adjust schedules, grouping and private registries or replace with the team’s updater. |
| `.github/pull_request_template.md` | Rationale, risk and an operator-facing “What to test” contract. Adapt examples and keep the heading synchronized with downstream readers. |
| `.github/workflows/pr-contract.yml` | Checks that the scenario section is populated, using the PR body as data. Remove when nothing consumes this contract. |
| `CODEOWNERS` | Optional owners of gate and workflow changes. Replace the example team with one that has access and configure required owner review if desired. |
| `docs/decisions/0000-template.md` | Short context, decision, consequences and verification record. Copy for durable choices and assign a unique number. No record needed for routine implementation details. |
| `docs/qa-handoff.md` | Replace scenarios with actual starting fixture, operator actions and expected observations. Record artifact identity, signature, outcome and skipped steps. Use an equivalent tracker form if already supported. |
| `scripts/check-catalogs.mjs` | Portable duplicate-aware checker for nested JSON string catalogs, declared locales, empty values and numeric composite argument parity. Accepts escaped braces, alignment and simple format specifiers. For ICU or another schema, swap in that engine’s parser. |
| `scripts/ui/cdp.mjs` | Node client for inspected windows, selectors, input, stability, screenshots and opt-in numeric drawing summaries. Always select the correct instance and window. Omit with driver support and remove its routed skill. |
| `scripts/artifact-manifest.mjs` | Optional immutable payload manifest. Set build commit, channel, version and runtime. Stamp a newly built payload once, then verify its original inventory on retries and after upload. Equivalent signed provenance supplied by the release system can replace this tool. |
| `scripts/smoke-installed-ui.ps1` | Optional Windows UIA smoke for the exact installed app. Supply the installed executable, unique action ID and newly visible result ID. Use a synthetic fixture and interactive clean machine. Replace with OS-appropriate automation for other targets. |

## Desktop, design and localization overlay

Copy [assets/host](../assets/host/) according to these destinations. Relative URIs and include order are part of the resource contract.

| Asset within `host/` | Destination, purpose and removal |
|---|---|
| `DevTools.targets` | Import from the desktop csproj. Owns driver, hot reload and simulator build flags, channel/telemetry validation and production output checks. Add a simulator project reference under its flag only if the app has one, and include its assembly in the production inventory. Remove instrumentation dependencies and flags together when retiring the driver. |
| `DevInstance.cs` | Host services. Selects the production root or a synthetic profile scoped to the executable, production data root and instance. Replace the app-specific profile folder name. Use the returned root for every store, log and fixture. |
| `SingleInstanceGuard.cs` | Host services. Holds an exclusive file lease on the actual data root across login sessions. Acquire before opening stores and hold through teardown. Replace only with an equivalent lifecycle for the same resource. |
| `DevToolsSwitch.cs` | Host services. Explicitly opted-in diagnostic server using the adapter’s CDP sessions, an IPv4 loopback listener and a port file inside the leased profile. Driver builds need the ASP.NET Core shared framework or a self-contained publish. Remove with the client if agent-driven UI is outside scope. |
| `AgentDrivenSwitch.cs` | Host services. Apply the visible agent-session label after assigning the normal title or bind it for dynamic titles. Set the label from the app’s resources. Remove with its tests if agent indication is provided elsewhere. |
| `ThemeService.cs` | Host services. Call and await ApplyAsync after Avalonia initializes. System = 0 suits a new persisted preference. Map existing persisted enum values during migration. Use the applied variant for verification. |
| `Styles/AppStyles.axaml` | Copy all Styles files to the host’s Styles folder. Include this single bundle from both real App and headless TestApp. Replace App.Host assembly URIs throughout. |
| `Styles/Palette.axaml` | Raw color ramps. Replace with the product palette and rerun contrast tests. |
| `Styles/Theme.axaml` | Matching Light/Dark semantic brushes over the palette. Change both variants and tests together. |
| `Styles/Spacing.axaml` | Named spacing and radius resources. Remove unused sizes and consumers together. |
| `Styles/Typography.axaml` | Type ramp, packaged Inter and platform mono fallback. Preserve separate TextBlock and TextBox mono selectors. Embed a licensed mono face if measurements require identical metrics. |
| `Styles/ThirdPartyOverrides.axaml` | Optional theme key overrides. Remove unused overrides and their bundle include together. |
| `Styles/Controls.axaml` | Small reusable control classes on stock controls. Add owned templates only for demonstrated layout, input or accessibility requirements. |
| `Styles/Icons.axaml` | Shared geometry output. Instantiate a PathIcon per use and inherit foreground. Keep the original fill rule on regeneration. |
| `tools/icons/generate-icons.mjs` | Copy to repository tools/icons. Run `node tools/icons/generate-icons.mjs --host src/App.Host --check` to compare the generated AXAML. Omit generation for a small curated hand-maintained set if provenance is retained. |
| `tools/icons/sources/starter/confirm.svg` | Copy to host Assets/icons/starter. Generic example source for the generated geometry. Replace with licensed product art. |
| `tools/icons/sources/starter/LICENSE.txt` | Copy beside the SVG. Carry the corresponding notice into distributed artifacts. Replace this notice only when replacing the source set. |
| `Localization/Strings.json` | Host Localization folder. Base English catalog with a small parameterized error example. Replace sample content with the feature’s real labels. |
| `Localization/Strings.es.json` | Matching example shipped locale. Replace/add supported locales and update the explicit checker arguments. |
| `Localization/Strings.qps-ploc.json` | Expanded QA strings for clipping, focus and layout checks. Keep in development/QA resources only unless explicitly supported as a product locale. Check in the gate. |
| `Localization/TranslatorContext.json` | Per-key usage and argument context for translators. Keep outside the runtime catalog glob. Remove entries with deleted keys. |
| `Localization/do-not-translate.tsv` | Scoped exemptions with view path, attribute, literal and reason, tab-separated. Keep empty for a fully bound view. |
| `Localization/ItemErrorCodes.cs` | Copy to **src/App.Core/Items**. Replace the sample domain’s stable error codes. |
| `Localization/ItemErrorMessages.cs` | Copy to host Localization. Map domain error codes to UI keys. Preserve parameter types/order with the application’s runtime provider. Remove the sample when the first actual error mapping replaces it. |
| `tests/HostSources.cs` | Copy all tests into the desktop test project. Locates the checked-out host sources for file-based assertions. The gate exports APP_SOURCE_ROOT for external artifact directories. Set it to the absolute checkout root for direct test runs with external outputs. Adapt the relative csproj path for a different layout. |
| `tests/AgentDrivenSwitchTests.cs` | Exercises banner selection. Use an actual window assertion for the rendered label as part of live verification. Remove with the banner. |
| `tests/ItemErrorMessagesTests.cs` | Maps every sample UI-facing code and checks the interpolated limit. Replace the sample code inventory and assertion when adopting the real operation. |
| `tests/ThemeTokenTests.cs` | Theme key/type parity, role/state contrast targets and palette use. Update targeted pairs and thresholds with real foreground/background roles. |
| `tests/XamlLiteralGuardTests.cs` | Checks actual caption/accessibility attributes in host views, requires the scan to see captions, and honors the scoped glossary. Extend deliberately for new caption-bearing controls. |

## Wire the first feature

1. Reference App.Core from App.Host. Add Avalonia.Desktop, Avalonia.Themes.Fluent and Avalonia.Fonts.Inter in the host without inline versions. Use the target’s existing runtime localization provider or select one before binding the catalogs. Ship only declared locales. Keep translator context, glossary and QA-only resources out of normal provider discovery.
2. Add `<Import Project="DevTools.targets" />` to the host csproj. The switches are `UiDriver`, `UiHotReload`, `Simulator` and `PublishChannel`. Production is the default publish channel. QA publish uses Release, explicit QA, driver on, markup reload off, and an untrimmed JIT runtime.
3. At startup resolve `DevInstance.Resolve(productionRoot, args)`, acquire `SingleInstanceGuard.Acquire(instance)` and open storage under `instance.DataRoot`. Initialize Avalonia, then await `ThemeService.ApplyAsync` on an instance of the service. Set the main window’s agent-session title. Under `#if UIDRIVER`, await `DevToolsSwitch.StartIfEnabledAsync(instance, args)` when a window/lifetime exists. Retain the returned handle and await disposal before releasing the data-root lease. Route startup errors to the host’s normal failure screen. Expose the resolved synthetic data root to the local runner.
4. In App.axaml **and** TestApp.axaml, place `<StyleInclude Source="avares://App.Host/Styles/AppStyles.axaml" />` inside Application.Styles. Replace a preexisting standalone Fluent include when the bundle installs Fluent. Add `.WithInterFont()` to both AppBuilders.
5. Register an Avalonia headless TestApp using Avalonia.Headless.XUnit. Reference App.Core and App.Host from the view tests. Grant that test assembly access to the host’s internal members using its actual assembly name. Include a real view with one localized caption and an accessible interactive control. Verify one user edit and one refusal. Exercise the pseudo-locale at the smallest supported viewport and relevant display scale, including focus and unsaved edits.
6. Run `pwsh -File scripts/gate.ps1`. For a live session launch the instrumented binary with `--ui-driver --instance smoke --agent-driven`. From the same machine, run `node scripts/ui/cdp.mjs --data-root <resolved-directory> pages`. Use the chosen window’s ID and a unique AutomationId. Verify the result on a new snapshot. For a popup, select its own target. After changing AXAML repeat the final scenario on a cold launch.
7. For delivery, capture the full commit at build start. In the same checkout stamp the final staged payload after payload signing. Run `node scripts/artifact-manifest.mjs create <payload> <full-sha> QA <version> <RID>`. Create requires a local volume supporting hard links. Record the emitted manifestSha256 in the build record. Verify with `node scripts/artifact-manifest.mjs verify <payload> <full-sha> <manifest-sha256>` against that independent build record after unpacking. Sign the final installer if requested, fail if the configured signing identity is unavailable, verify the final signer, and hash the signed container independently. Put SHA, signature and digest in the handoff. Never restamp a reused payload. Use an authenticated manifest or artifact digest when the channel needs provenance against tampering.
8. In a clean test desktop install the exact release package, run the installed UI smoke against a real operation, and check upgrade/data preservation and uninstall where applicable. Promote those same bytes. Use a deploy concurrency group, protected promotion environment and reviewed full Action SHAs for release jobs. The included CI workflows cover checks and dependency maintenance. Product-specific deployment credentials, installer identity and release automation are supplied at adoption.
