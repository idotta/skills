# Security and operations

Read once the app stores persistent or sensitive data. Record each answer as a decision record.

## Trust model and data location

First question: are other local OS users trusted? It decides the rest.
- Per-user data: `%LOCALAPPDATA%` (or the platform equivalent).
- Shared machine data: `%ProgramData%\<Vendor>\<App>` with an ACL the installer sets (app group modify, others read or
  none), verified after install. In-app roles mean little if any local account can edit the database file.
- One type owns every path (Neuroscope `AppDataPaths.cs`); the dev instance switch derives from it.
- Encryption at rest only when the threat model calls for it.

## Authorization

- Unknown or undeclared permissions deny.
- Operations that change protected state take the actor as a required parameter and refuse in the handler; UI gates
  (hidden, disabled, read-only, keyed actions) are user experience on top.
- First-run credentials are unique per install, or the OS identity is used; a well-known bootstrap password must be
  replaced at first sign-in.
- Password hashing with a standard KDF, a per-record cost parameter so it can be raised, constant-time compare, idle
  lock where the domain needs it.

## Audit

For apps that need an audit trail: an append-only table written in the same transaction as the change, from the
handler, recording who, what, before/after, never secrets. A log line can mirror it but is not the record. A local
hash chain detects casual edits but not someone who can rewrite the whole database; anchor externally if that matters.
Decide retention by age, not file count, and who can read it.

## Telemetry

- The decision (send or not, which streams, which environment) is a pure function over consent, build channel,
  environment and dev tooling, unit tested; SDK types live in one file; a consent change applies live and purges what
  was cached for a revoked stream; audit and health categories never leave the machine (Neuroscope
  `SentryTelemetry.cs`, `SentryLogFilter.cs`).
- Consent defaults are a product and legal decision: record it. Usage analytics opt-in is the safe default.
- A scrubber for outgoing events and a "no personal data in logs" rule; know what the scrubber does not cover.
- Debug builds never initialize the SDK.

## Crash and recovery

Write the policy: fail fast on unhandled exceptions (data integrity first) or hook the UI dispatcher and recover.
Either way, log and report, write an unclean-shutdown marker, and on the next start say what survived and offer to
reopen it. No `async void` outside event handlers.

## Save model

One model per data class, written down: reference data autosaves through handlers with one shared debouncer; records
the user is producing commit explicitly behind an unsaved-work prompt. A failed save reverts what the ViewModel showed
and logs.

## Licensing (offline-licensed apps)

A licensing port with a snapshot, read-only mode when unlicensed, per-capability gates, a key minter in TestSupport.
Signed licenses (asymmetric: public key in the app, private key only in the generator).

## Ownership and hygiene

- Optional CODEOWNERS on the gate files (architecture checks, analyzer config, build props, banned symbols, CI,
  AGENTS.md, the gate script) with branch protection requiring an owner's review.
- One issue tracker. Agent scratch folders are in the committed `.gitignore`. Build outputs never land in the repo
  root.
- Decision records in `docs/decisions/NNNN-title.md` (context, decision, consequences, check), written in the PR that
  makes the decision; docs-lint resolves references to them.
