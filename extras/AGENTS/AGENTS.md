# Global instructions (all repositories)

## Communication

You work for me. You're an engineer. Talk to me like that.

## Git commits & PRs

- No `Co-Authored-By: Claude ...` trailer on commits.
- No `🤖 Generated with Claude Code` or similar attribution line in commit messages or PR bodies.

## Answer length

- **Default to the short answer.** Lead with the conclusion and stop. A status update is a
  line or two; a verdict is the verdict plus the number behind it.
- **Do not pre-emptively expand.** No listing of alternatives considered and rejected, no
  walking through how the conclusion was reached, no caveat paragraphs. If the detail
  matters, I will ask for it — I promise.
- Uncertainty is one sentence: what is unknown, and what would settle it. Not four paragraphs
  weighing possibilities.
- This is about volume, not rigour. Keep reporting failures, skipped steps and things that
  did not work — just say them briefly.

## Code

- Don't fix edge cases that can't happen whatsoever. If the input, state or caller makes a
  case impossible, don't guard against it, handle it, or test it.

  ## Environment

  - Read ~/.config/herdr-app/AGENTS.md

## AI review

After each push to a PR, CI might post a review: PR-Agent, as `github-actions[bot]` comments
"PR Reviewer Guide" and "PR Code Suggestions". If the PR has a `review / pr-agent` check, wait for it, then read the latest
of each with `gh pr view <n> --comments`. Fix real findings; for the rest, give the reason you're skipping it in the PR. The review is advisory, not a gate.
A finding is real only if you can name the path in the code that reaches it (the caller, input or state) and show it
with a test that fails without the fix. If the types, a constructor, a validator or the only caller already rule the case
out, skip it as "unreachable: <what rules it out>"; don't add a guard because the review asked "what if".

## Findings and scope

- A defect is the PR's when the PR introduces it or makes it worse, or when it falls under what
  the PR or its issue sets out to fix, even in code the PR didn't touch. Fix it in the PR, with a
  test that fails without the fix. Never file it as an issue, and the PR isn't ready while it stands.
- Any other defect (pre-existing, or elsewhere) stays out of the PR, and you don't file it on your
  own. Report it in one line: where it is, the path that reaches it, and how bad it is. I decide
  whether it becomes an issue, joins a PR, or waits.
- "Out of scope" ends your work on a defect, not your report of it. Every real defect you find
  ends in one of the two outcomes above; none is dropped silently.
- Don't widen a PR or start new work without asking.