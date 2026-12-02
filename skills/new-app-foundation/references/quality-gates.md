# Quality gates

Worked example: Neuroscope `src/Directory.Build.props`, `src/Directory.Build.targets`, `src/Directory.Packages.props`,
`.editorconfig`, `scripts/Verify-Gate.ps1`, `.github/workflows/neuroscope_build.yml`. Templates: `asset-map.md`.

## Build strictness (.NET)

| Setting | Why |
|---|---|
| `TreatWarningsAsErrors`, `CodeAnalysisTreatWarningsAsErrors` | compiler layer |
| `MSBuildTreatWarningsAsErrors`, with `MSBuildWarningsNotAsErrors` derived from `$(WarningsNotAsErrors)` plus environmental task codes, in `Directory.Build.targets` | XAML compiler, NuGet and MSBuild task warnings otherwise pass; deriving the list means one edit locks a code at both layers |
| `AnalysisMode=All` with `AnalysisLevel` pinned to a number | all rules while the repo is empty is cheap; a pinned level keeps SDK bumps from reddening builds unannounced (bump it in the SDK-bump PR). Alternative for teams not funding the exceptions: recommended rules plus explicitly promoted ones |
| `EnforceCodeStyleInBuild`; `GenerateDocumentationFile` with `CS1591` off | IDE rules fail the build; doc generation is what makes unused-using detection run on the command line |
| `Nullable`, `Features=strict`, `IsPackable=false`, `ContinuousIntegrationBuild` on CI | cheap strictness |
| `UseArtifactsOutput` | one predictable output tree |
| Central Package Management with transitive pinning | one version per package; every non-obvious pin carries a comment: why, and when it can go |
| `BannedSymbols.txt` per project where the restriction is unambiguous | wall clocks, sleeps, blocking waits, raw timers become compile errors in domain and protocol libraries; composition, tools and shutdown code have different needs |

Opt-outs come in two visible kinds:
- **policy** (permanent): `severity = none` in `.editorconfig` with a reason on the line above;
- **debt** (to burn down): `WarningsNotAsErrors`, which still prints and can be counted.
Keep exceptions local to the project or path they concern. Treat assembly-version conflicts as evidence to triage,
not as environmental noise.

## Line endings

New repos: LF, final newline, `.gitattributes` with `* text=auto eol=lf` and CRLF only for `.bat`/`.cmd`, and an
`.editorconfig` that says the same per extension. The whitespace verifier checks it. An established repo's convention
is a separate obligation: keep it and warn agents that shell rewrites (`sed -i`, `awk`) change line endings.

## Format

`dotnet format whitespace --verify-no-changes` and `dotnet format style --verify-no-changes`. Under
`AnalysisMode=All`, bare `dotnet format` runs the analyzers subcommand, which reports diagnostics without code fixes
and fails a clean tree. Check whether `style` is redundant with `EnforceCodeStyleInBuild` in your repo.

## Architecture checks

1. Banned APIs: `BannedSymbols.txt`, scoped per project.
2. Reference boundaries and folder confinement: metadata checks (`System.Reflection.Metadata` over AssemblyRef,
   TypeRef, MemberRef) from one shared scanner in TestSupport; each project's test is a table.
3. Everything else in the architecture doc is marked review-only.
Literal source scans are cheap but miss aliases and syntax changes; use them only for simple, stable patterns.

## Packages and supply chain

- `nuget.config`: `<clear/>`, nuget.org, any private feed, `packageSourceMapping`. CI supplies credentials through
  `NuGetPackageSourceCredentials_<key>` environment variables scoped to the job; never a generated config containing
  a token.
- Audit (`NuGetAuditMode=all`) severity is a stated policy. Default: moderate and above fail PRs; a nightly job runs
  at low, lists vulnerable and outdated packages, and reports to a named owner. Stricter where required.
- Renovate or Dependabot, grouped weekly, for packages and CI actions.
- Deploy workflows pin actions by SHA and update them mechanically.
- Lock files (`RestorePackagesWithLockFile`, `RestoreLockedMode` in CI) when bit-for-bit restore matters.
- Third-party notices: generate the package table in CI and fail on diff; hand-write only non-package components.

## Toolchain

`global.json` pins the SDK feature band with `rollForward: latestPatch`, and the gate prints the SDK it used. Regulated
products pin the exact patch (`rollForward: disable`) and upgrade deliberately. Every CI job installs from
`global.json` so jobs cannot compile with different SDKs.

## The gate script

`scripts/gate.ps1` defines "green"; CI calls it and so do humans and agents before pushing.

- Steps: for each build profile people rely on (plain Release, Release with dev tooling, any simulator profile),
  restore and build together into its own output root; tests with hang and crash dumps; both format verifiers;
  catalog check; docs-lint; optional AOT publish smoke.
- Stop at the first failure. `-Skip <step>` exists for local iteration and makes the verdict `PARTIAL`.
- Parse exit codes. Setting `DOTNET_CLI_UI_LANGUAGE=en` helps humans reading logs; it is not what the gate relies on.

## Concurrency

Two `dotnet` processes in one checkout share `obj/` and `bin/` and can reuse stale test assemblies, so their green
proves nothing. The gate takes a lock on its output root; independent worktrees with their own output roots build
concurrently. Commands run outside the gate bypass the lock, so document that agents run the gate, not raw builds, for
verdicts.

## CI

Start with one job that calls the gate on the target OS. Split jobs only for a measured benefit, keeping the same
checks. Useful defaults: per-PR concurrency group with cancel-in-progress; top-level `permissions: contents: read`;
package cache and temp on the fast disk; hang and crash dumps uploaded on failure; full history fetched when versions
come from tags.
