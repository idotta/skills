#!/usr/bin/env python3
"""Claude Code PostToolUse(Bash): after a `git push` in a repo that calls the ps-solucoes/ai-review
workflow, remind the agent to wait for the PR-Agent review and read it."""
import json
import os
import re
import shlex
import subprocess
import sys

PUSH = re.compile(r"(?:^|[;&|(\s])git((?:\s+-C\s+(?:\"[^\"]+\"|'[^']+'|\S+))?)\s+push(?:\s|$)")


def run(args, cwd):
    r = subprocess.run(args, cwd=cwd, capture_output=True, text=True, timeout=15)
    return r.stdout.strip() if r.returncode == 0 else ""


event = json.load(sys.stdin)
m = PUSH.search(event.get("tool_input", {}).get("command", ""))
if not m:
    sys.exit(0)

cwd = event.get("cwd") or os.getcwd()
if m.group(1):
    cwd = os.path.join(cwd, os.path.expanduser(shlex.split(m.group(1))[1]))
top = run(["git", "rev-parse", "--show-toplevel"], cwd)
if not top:
    sys.exit(0)
# The PR runs the base branch's workflows too, so a branch cut before the workflow landed still counts.
refs = ["HEAD", run(["git", "rev-parse", "--abbrev-ref", "origin/HEAD"], top)]
if not any(
    ref and run(["git", "grep", "-l", "ai-review/.github/workflows/pr-review.yml", ref, "--", ".github/workflows"], top)
    for ref in refs
):
    sys.exit(0)

pr = run(["gh", "pr", "view", "--json", "number", "-q", ".number"], top)
read = (
    'then read the latest "PR Reviewer Guide" and "PR Code Suggestions" comments with '
    f"`gh pr view {pr or '<n>'} --comments`. Fix real findings; for the rest, give the reason "
    "you're skipping it in the PR. The review is advisory, not a gate. A finding is real only if you can "
    "name the path that reaches it and show it with a test that fails without the fix; skip a case the "
    'code already rules out as "unreachable: <what rules it out>" instead of adding a guard.'
)
if pr:
    sha = run(["git", "rev-parse", "HEAD"], top)
    msg = (
        f"This push to PR #{pr} triggers an AI review (PR-Agent on DeepSeek). Wait for the "
        f"`review / pr-agent` check on {sha[:7]} (`gh run list --workflow 'AI review' --commit {sha}` "
        f"gives the run id, then `gh run watch <id>`), {read}"
    )
else:
    msg = (
        "This repo runs an AI review (PR-Agent on DeepSeek) on every PR. Once this branch has an open "
        f"PR, wait for its `review / pr-agent` check, {read}"
    )
print(json.dumps({"hookSpecificOutput": {"hookEventName": "PostToolUse", "additionalContext": msg}}))
