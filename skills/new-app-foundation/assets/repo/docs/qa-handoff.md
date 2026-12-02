# QA handoff

## Artifact

- Version, full commit, clean/dirty state, profile and runtime:
- Artifact link, verified signer and final container SHA-256:
- Build-time manifest SHA-256 from the build record:
- Fixture, launch instructions and initial state:
- Restore or cleanup instructions:

## What to test

| Scenario | Operator action | Expected result | Required fixture or environment |
|---|---|---|---|
| Existing record remains valid | Open the fixture and make a valid change | The updated value remains after reopening | Synthetic profile |
| Invalid change is rejected | Enter a value outside the allowed range and save | The message explains the rejection and reopening shows the previous value | Synthetic profile |

## Verification record

| Scenario | Observed result | Pass / Fail / Skipped / Blocked | Evidence |
|---|---|---|---|

Record the verified artifact identity and environment. Use the overall Pass verdict only when every required scenario passed. Attach synthetic, reviewed evidence. Record shipping-package install and launch separately when this handoff uses an instrumented build.
