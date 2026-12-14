---
name: worker-herd
description: >-
  Coordinate several Claude worker sessions running in parallel on one machine: each in its own git worktree and
  herdr tab, sharing CPU through heavy-work slots, reviewed PR by PR, never merging. Use when starting, briefing,
  monitoring or reviewing parallel workers, when builds/tests/stress runs from several sessions collide, when a
  shared lock seems stuck, or when writing a worker brief.
---

# Worker herd

You are the coordinator: workers write the code, you brief, unblock, review and report. The user merges.

## Heavy work takes a slot

The machine is shared, so heavy commands go through `scripts/heavy.sh` (next to this file). It keeps at most
`HEAVY_SLOTS` (default: the number in `~/.herdr/worktrees/<repo>/slots`, else 2) running at once across every worktree of the repo, using locks in
`~/.herdr/worktrees/<repo>/`.

On Windows (Git Bash has no `flock`, `setsid` or `fuser`) use `scripts/heavy.ps1` from PowerShell instead:
`& "$HOME\.claude\skills\worker-herd\scripts\heavy.ps1" [-All] [-Deadline 30m] -- <command...>`. Its slots are named
mutexes (released when the holder dies, never inherited by MSBuild nodes); `heavy.<i>.owner` in the lock folder names
the holder, in place of `fuser`.

```bash
H=~/.claude/skills/worker-herd/scripts/heavy.sh
$H --deadline 30m -- dotnet build                                     # build, full suite, lint, e2e: one slot
$H --all --deadline 30m -- taskset -c 0,1 eng/stress-tests.sh         # stress: every slot, so it runs on a quiet machine
```

- Heavy means a full build, a full test suite, lint or typecheck over the repo, e2e, or a stress run. A single test,
  a file's lint or `git` is not.
- A long-running process a check starts (a simulator stack, a service under test) is heavy too. It runs under
  `heavy.sh` with a deadline and is stopped when the check ends. When watching the herd, look for such processes
  outside any slot: one forgotten pair can hold cores for hours and push the CPU to its thermal limit.
- A stress run is for chasing a suspected race: a red or hung run that may depend on timing. It is never a readiness
  gate, never routine before a merge, and never run "to be sure". Follow the repo's own rule on when stress runs, if it
  has one; otherwise, start one only to reproduce a failure or to prove the fix for one.
- Stress and any timing-sensitive measurement take `--all`. A run that was red while other heavy work ran settles
  nothing; rerun it under `--all` before calling a failure "load".
- `--deadline` should be about 3× the command's normal time. On expiry it writes the stacks of every .NET process in
  the command to `<lock dir>/stacks-<time>.txt` (with `dotnet-stack`, if installed) and kills the whole process group,
  so a hang frees the slot and leaves evidence instead of blocking everyone.
- A red run that reproduces under `--all` is a bug: root-cause it, or file an issue if it predates the change.

## Watching the herd

- Check about every 30 min, and whenever a report is overdue: `herdr-app ls`, `hc read <terminal> --lines 20`, the
  load (`uptime`), and who holds the slots (`fuser -v ~/.herdr/worktrees/<repo>/heavy.*`).
- A command holding a slot with little CPU time gained (`ps -o etimes,time -p <pid>`) is hung, not slow. Tell its
  worker to take stacks and kill it; don't wait for its deadline.
- Don't judge by load average: a stress run pinned to two cores pushes it near 100 by itself. Look for heavy processes
  (`dotnet build`, test hosts, `eslint`, `vitest`, `playwright`) whose worker holds no slot (`fuser -v` above); that
  worker is skipping `heavy.sh`.
- A slot held only by build servers (`MSBuild.dll /nodemode`, `VBCSCompiler`) with no `heavy.sh` alive is leaked: a
  copy of `heavy.sh` older than its fd-closing fix let them inherit the lock. While no build is running, run
  `dotnet build-server shutdown` and kill the `MSBuild.dll /nodemode` processes on the lock (shutdown leaves them).
- When changing the locking scheme, wait for every run on the old lock to end first: two schemes don't exclude each
  other.

- Before any `git pull` or checkout in the main checkout, check its branch (`git status -sb`): another session may be
  working there. Merge with `gh pr merge`, which needs no local checkout.

## Briefs

- Write one shared brief for what every worker has in common, plus one brief per worker. Name the coordinator session
  exactly as `ListAgents` shows it. If the coordinator's name changes (after compaction it can fall back to a generic
  one), messages to the old name are held undelivered: ask the user to `/rename` it, then tell every worker the new name.
- The shared brief covers the worktree and branch, the repo's rules, `heavy.sh`, the shared files and who resolves
  conflicts (whoever lands second), and "PR with Closes/Part of, never merge".
- Each worker's brief covers its issue, the decisions already made (marked "don't re-litigate"), and what to report.
- Changes to the shared brief also go to the running workers by message: they won't re-read the file.

## Force-push on a worker's own branch

When the user allows `git push --force-with-lease` on a worker's own branch (never main), write
`<worktree>/.claude/settings.local.json` before starting its session:
- allow `Bash(git push --force-with-lease origin <branch>)` and the `-u` forms;
- deny `Bash(git push --force *)`, `Bash(git push -f *)` and `Bash(git push *main*)`.

Put the exact allowed command in the worker's brief. Any other form, such as `--force-with-lease=<ref>:<sha>` or a
chained command, isn't matched, so it falls to the classifier and gets blocked.

## When a worker can't open its PR

If a worker's session is refused `gh pr create`, don't open the PR for it unless the user says so: that would get
around the refusal. Tell the user. If they allow it, open the PR from the worker's pushed branch and body file, and
strip any attribution lines the user's rules forbid.

## When a worker is done

Workers aren't recycled. Once a worker's last PR merges:
- end its session (`hc kill`, then `hc rm`);
- remove its worktree and any scratch worktrees;
- delete its branches, local and remote;
- delete its brief.

New work gets a new worker with a fresh brief.

No recycling, before or after the last merge, unless you have a real case and state it to the user:
- A worker keeps only its own issue's PRs: their review fixes, CI, PR-Agent, rebases and conflicts. Anything else (a
  flaky test it didn't cause, a defect it found elsewhere, the next issue) goes to a new worker, even while it sits idle.
  "It's idle" or "it knows the code" is not a case.
- A real case is rare: the new work can't be done without the worker's unpushed state, or splitting it off would make
  two PRs fight over the same lines. Say which, in one line, when you hand it over.
- A worker resumed after a pause (the user asked, or it waited on a dependency) is not recycled: it's its original work.

## Reviews

- Give each PR a review subagent with the code, the issue and the rules, and the worker's claims to check rather than
  your conclusion. The rules include the repo's architecture decisions (ADRs, module boundaries), not just its coding
  and test rules: a diff can be correct and still put a module's type where the platform must not know it. On a loaded machine, tell it to read only, with no builds or tests.
- Every review, re-reviews of a later head included, gets a fresh subagent. Don't resume an earlier reviewer: it is
  anchored on its own findings and checks its fixes rather than reading the code. Give the new one the code, the rules,
  the worker's claims and the earlier findings as claims to verify, never your conclusions.
- Send the findings back to the worker in one message: what blocks, what to fix in this PR, and what to file as an
  issue. A design call that is clearly an engineering one, you make and state. One that is the user's, you ask.
- A PR that changes what users see isn't ready until it has been run on its final head and looked at at the target
  display size, including its failure states. The worker's screenshots and e2e runs don't count, because they may come
  from an earlier head.
  - Delegate the run to a verification subagent so the coordinator's context stays small. Give it:
    - the head SHA, the repo's verify skill and the mockup;
    - the pages and the failure states to drive;
    - the display size;
    - the rule to run the stack through `heavy.sh` and stop it afterwards.
  - Ask it for defects with evidence (screenshot path, API response) and a list of what it checked and found fine.
  - Have it run from its own detached worktree of the head (`git worktree add --detach <dir> <sha>`, plus copies of any gitignored
    directories the build needs, copied whole), never from the worker's worktree: the worker moves on to its next branch while
    the check runs.
  - Before reporting the PR as ready, look yourself at a screenshot of every state the PR changes. The subagent's
    measurements and its own reading of the screenshots back that up; they don't replace it.
- A PR is ready when CI is green on its head, its review is answered, and every
  review thread on it is resolved: each PR-Agent or human inline thread has a reply in the thread (fixed in <sha>, or
  "unreachable: <what rules it out>") and is marked resolved. One summary comment doesn't count. Check with
  `gh api graphql` (`reviewThreads { isResolved }`) before telling the user. Then tell the user, with the merge order
  when PRs conflict or stack.

## Reporting to the user

Lead with what needs them: PRs ready to merge, in order, and decisions only they can make. Then one line per worker.
Report time lost and why (a hang, load, a rerun) without being asked.
