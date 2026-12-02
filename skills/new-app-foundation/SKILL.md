---
name: new-app-foundation
description: Set up an application's engineering foundation - agent docs and skills, one gate shared by CI and humans, a strict build, testable architecture with time and I/O as ports, an agent-driven UI test loop (CDP driver, hot reload, simulator), catalog-first localization, token-first themes/icons/fonts, and a traceable signed delivery with a QA hand-off. Use when bootstrapping a new app or repo, or deliberately adding these practices to a young one (CI, AGENTS.md, theming, translations, installer, QA flow). The core is stack-independent; references map it to .NET and Avalonia.
---

# New app foundation

Distilled from a production .NET/Avalonia desktop app and cross-reviewed by two agents. Every principle below gives a
**default** and the **check** that keeps it true. Rules without a check drift; where a rule cannot be checked, say
"review-only" so nobody mistakes it for enforced.

In an existing repo, its conventions win: adopt the pieces that fit and record why. General .NET and desktop advice
lives in `dotnet-recommended` and `dotnet-desktop-recommended`; `references/dotnet-avalonia.md` says where this skill
differs and why.

## Start with one real feature

Before scaffolding everything, take one real feature through the architecture: its normal path, one refused
operation (a value rule), and one failed one (store or device error). Then add only the projects, processes and build
profiles that feature needs. Each step below should leave the repo green.

1. **Agent contract.** `AGENTS.md` (commands, rules for every change, a "read before the task" routing table, skills
   table), a thin `CLAUDE.md` import, `.agents/skills/`. Template: `assets/` (see `references/asset-map.md`).
2. **Repo policy.** Editor config and VCS attributes that agree (LF, final newline), pinned toolchain, central package
   versions, source-mapped feeds, ignores for agent-local folders and build output.
3. **One gate.** A script that restores, builds every build profile people rely on (each in its own output root),
   tests, verifies formatting and lints docs; CI calls the same script. Skipped steps report PARTIAL.
4. **Architecture.** Domain and use cases inward, adapters outward, the host composes. See `references/architecture.md`.
5. **Tests.** Fakes over mocks, virtual time, signal-driven waits, real in-memory store, headless UI tests sharing the
   production style bundle. See `references/testing.md`.
6. **Agent UI loop.** Instrumented dev build, driver CLI, hot reload, fresh-launch confirmation, isolated instances.
   See `references/agent-loop.md`.
7. **Strings and resources.** Typed catalogs with a standalone parity check; semantic theme roles with parity and
   contrast checks. See `references/localization.md`, `references/design-system.md`.
8. **Decisions.** Record hard-to-reverse choices in `docs/decisions/` in the PR that makes them (template in assets).

Add modules when the app needs them: installer and release (`references/delivery.md`), security and operations once
persistent or sensitive data is in scope (`references/security-ops.md`), an external-system simulator, a design-tool
mirror, performance budgets.

## Principles

**Docs route, they don't repeat.** `AGENTS.md` stays short and points to one doc per task type and to skills. One
canonical copy of each rule; agent-specific files import it. Check: docs-lint on routing references and the skills
table; generated command tables where a contract is duplicated.

**A recurring important failure becomes a check.** Analyzer, banned symbol, architecture test, catalog or token test,
in that order of preference. If it cannot be expressed, it becomes review evidence (a PR safeguard ticked only when
the diff proves it). Prune prose once a check or the code shape makes it moot.

**One gate, honest verdicts.** Local and CI run the same script. Restore and build each property set together. A shared
output root takes a lock; independent worktrees may build concurrently. Parse exit codes, never localized text.

**The build refuses.** Warnings as errors at the compiler and the build-task layer, a pinned analysis level, code style
in build, central versions with a reason for every pin, dependency audit with a stated severity policy and an owner.

**Rules about values live at the operation.** Required, unique, range, still-referenced and permission rules live in
the use-case handler so every editor gets the same refusal; store constraints back them under concurrency. Expected
failures are typed results with stable codes, mapped to catalog text at the UI edge by test.

**Time and I/O are ports.** Effects that define behavior are required constructor parameters at the owning boundary.
Tests fake time with an armed clock, wait on signals with one failure bound, and never sleep. No production member
exists only for a test; test-only machinery lives on fakes.

**Agents verify the running app.** Dev tooling is compiled in by its own switches and fails closed for production;
the endpoint is opt-in and loopback. Agents target stable automation IDs, act and re-read on one connection, iterate
with hot reload, and confirm on a fresh launch. The shipped package gets its own OS-automation smoke.

**Strings come from catalogs.** Typed keys, one culture apply site, invariant persistence, locale-aware plurals,
per-key context. A standalone checker enforces parity, duplicates, empties and placeholders outside compiler caches.

**Resources are tokens.** Palette -> semantic light/dark roles -> control styles -> views. Views use semantic roles
only. Checks: key parity, role-based contrast, no raw colors outside token files, provenance for icons and fonts.

**Artifacts are traceable.** One version source with an explicit installer mapping, a build-time manifest (SHA,
flavour, hashes), verified signatures, a smoke of the exact package, the same bytes promoted. QA builds come from a
pushed SHA and carry the QA agent's contract inside.

## References

| Read | When |
|---|---|
| `references/architecture.md` | project layout, handlers and errors, engines and sessions, bootstrap, persistence, runtime model |
| `references/quality-gates.md` | build strictness, analyzers, format, packages, the gate script, CI |
| `references/testing.md` | fakes, time, UI tests, simulator, flaky tests |
| `references/agent-loop.md` | AGENTS.md and skills, dev tooling switches, driver CLI, hot reload, instances, QA agents |
| `references/localization.md` | catalogs, keys, culture, checks, translator flow |
| `references/design-system.md` | tokens, themes, control templates, icons, fonts, design-tool mirror |
| `references/delivery.md` | versioning, publish, installer, signing, QA builds, PRs |
| `references/security-ops.md` | data location and trust, authorization, audit, telemetry, crash and save policy |
| `references/dotnet-avalonia.md` | where this differs from the generic .NET skills |
| `references/asset-map.md` | each starter asset, its placeholders and what to remove |

When applying assets, replace every `TODO(app):`, run the gate, and report what was verified and what is pending.
