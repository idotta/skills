# Delivery

Worked example: Neuroscope `installer/INSTALLER.md`, `scripts/New-Installer.ps1`,
`.github/workflows/{neuroscope_deploy,bump_version}.yml`, `src/publish-qa.bat`, `scripts/Publish-QaArtifact.ps1`,
`.agents/skills/{ns-pr,publish-qa,qa-verify}/`, `.github/pull_request_template.md`.

## Pipeline

```
PR -> gate -> (label qa) CI builds the QA channel from the pushed SHA + manifest -> verified upload -> tracker hand-off
   -> QA agent verifies with the contract inside the artifact -> (if gating) SHA-bound QA status
release -> gate on the SHA -> publish -> payload inventory check -> pack -> sign -> verify signature
        -> install/launch/uninstall smoke on the exact package -> draft release -> a human publishes the same bytes
```

## Versioning

One canonical version with an explicit mapping to installer versions (Windows Installer compares three numeric
fields, so a prerelease and its final release can collide). Either derive it from tags (MinVer or
Nerdbank.GitVersioning; CI fetches full history) or keep it in reviewed props; a second source is what drifts.
Neuroscope moved props -> tags -> props in a week because tag-based deploys never wrote back to props. A committed
version bumped by a workflow needs a PR author that triggers checks (a GitHub App token; `GITHUB_TOKEN`-created PRs do
not start workflows).

## Publish

- One publish definition with channels (`production` default, `qa`), outputs under `artifacts/`.
- One payload inventory (required native libraries, runtime layout) checked by an MSBuild target after publish, so
  every path gets it.
- A build-time manifest (SHA, channel, dirty flag, file hashes) written next to the output and carried with the
  artifact; reuse an artifact only with its original manifest.

## Installer

Velopack MSI is the worked example (`vpk pack --msi`, wizard text, EULA, banner and logo in `installer/` with their
pixel constraints). Choose per-user or per-machine from deployment needs. The package identity (id, title, authors)
derives the upgrade code, registry keys and install folder: write down that it is permanent. Pin the packer tool
version and check it matches the runtime package. Wire an update feed when someone owns the update policy. Test
install, upgrade and uninstall on a clean machine. MSIX when Store or managed-device sandboxing is required. Native
dependencies built with a static C runtime avoid shipping a redistributable.

## Signing

Short-lived credentials through OIDC (Azure Artifact Signing in the worked example), signing inside the pack step so
payload and installer are both signed, in a CI environment whose protection rules the target project configures
(required reviewers or allowed branches). When signing is requested and configuration is missing, fail; never fall
back to an unsigned artifact silently. Verify the final signatures in a separate step.

## Deploy workflow

Inputs passed through `env`, never spliced into script text; version validated before the expensive build; refuse
when the tag or a draft with it already exists; draft release, published by a human; `timeout-minutes`; a concurrency
group per version; the gate run on the deployed SHA; the exact-package smoke before the draft.

## QA builds

- Channel `qa`: driver compiled in, hot reload out, telemetry `qa`; refused as production by the tooling fence.
- Built by CI from the pushed SHA by default. A local QA build is allowed when CI cannot provide it, with the dirty
  state recorded in its manifest.
- The archive carries a start script, the driver CLI and the QA verifier skill.
- The tracker transition happens only after the upload is verified (hash and reachable link).
- The agent's hand-off note is in the operator's words: what changed and how to test it, no code names.
- A release candidate is QA'd on the production package too.

## Pull requests

- Short template: Why (issue link), Risk (Low/Medium/High with written criteria), `## What to test` (operator
  language, exact heading, machine-read by QA agents), and a Safeguards list of the app's own invariants that grows
  from incidents and is ticked only when the diff proves an item.
- A CI check fails when `## What to test` is missing or empty; it proves presence, not quality.
- A user-invoked PR skill writes the body from git and the session: clean and pushed tree first, full diff read,
  questions only for real information gaps, optional screenshots that are synthetic and inspected.
- Teams that gate merges on QA use a required status set by tracker automation on the verified SHA, so a new push
  invalidates it.

## Notices and EULA

Generate the package part of third-party notices in CI and fail on diff; hand-write the runtime, native libraries,
icon and font sets. Version and date the EULA.
