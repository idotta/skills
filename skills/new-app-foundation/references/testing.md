# Testing

Worked example: Neuroscope `docs/build-and-test.md`, `src/shared/tests/Neuroscope.TestSupport/`,
`src/tests/Neuroscope.Avalonia.ViewTests/`, `src/tools/Neuroscope.DeviceSim/`.

## Choose the lowest sufficient test

Pure rules and ViewModels: unit tests with fakes. Adapter contracts and composition: tests against the real store in
memory. Resource loading, input routing, layout state: headless UI tests. Real keyboard, focus, rendering, custom
drawing: the running app (`agent-loop.md`). The shipped artifact: an OS-automation smoke. Each test must distinguish a
plausible broken behavior.

## Runner (.NET)

xunit v3 on Microsoft.Testing.Platform. Wire test projects once in `Directory.Build.props` (by name suffix or an
explicit marker property) with `OutputType=Exe`, the runner package, and crash/hang dump extensions; set
`"test": { "runner": "Microsoft.Testing.Platform" }` in `global.json`. If wiring is by suffix, a discovery check that
fails on an unwired project under `tests/` prevents silently dropped tests. Thread
`TestContext.Current.CancellationToken` instead of suppressing xUnit1051.

## Fakes, not mocks

- Hand-written fakes in `App.TestSupport` (internal, shared via `InternalsVisibleTo`); scripted failures, counters and
  scheduling gates live on fakes, never on production types.
- Fakes have contract tests; run the same contract cases against the real adapter where practical. A defect in a fake
  makes something else pass.
- Recording sinks with `WhenCountReaches(kind, n)` (TaskCompletionSource-based) and fault injection.
- Failure decorators over the real in-memory store (failing, gated, overtaken) for save-failure paths.
- One TestSupport per layer ring if lower layers must not drag higher-layer fakes in.

## Time

- Effects that define the behavior under test (time, scheduler, UI dispatch, dialogs, I/O, devices) are required
  constructor parameters at the owning boundary, not `= null` defaults that make production code inert in tests.
- `FakeTimeProvider` for time. When code arms timers, an **armed clock** (`CreateTimer` override that announces each
  deadline) lets the test advance only after the timer exists, closing the race that "fake the clock" alone leaves
  (Neuroscope `TestSupport/ArmedClock.cs`). A synchronous rule test does not need it.
- Waits are signal-driven with one failure bound (`TestWaits`). The bound is a failure deadline, not a sleep.
- One effective clock per code path: an `IScheduler` adapter over `TimeProvider` only where Rx time operators are used.
- Production code that intentionally waits (a bounded shutdown pump) is a named exception, not a precedent.

## Persistence and composition

- The real document store in memory, not mocked repositories.
- One shared test host built from the production registration with in-memory persistence (Neuroscope
  `WorkspaceTestHost.cs`), instead of per-file setup.
- A composition test that activates real pages and dialogs; DI validation supplements it.
- Feature test beds construct graphs with required clocks and stub services; one object mother per aggregate with
  `with` overrides for data.

## Headless UI tests

- `Avalonia.Headless.XUnit` with a `TestApp` that includes the **same style bundle** as the production `App`
  (`AppStyles.axaml`): a hand-mirrored include list is a second UI that can pass while the real one breaks.
- `[AvaloniaFact]`/`[AvaloniaTheory]` for dispatcher-bound tests, `[Fact]` for ViewModels; drain with
  `Dispatcher.UIThread.RunJobs()`.
- Serialize only suites that mutate process-wide culture or theme; move dispatcher-free tests out when measurement says
  the serialization costs.
- Render tests where state is visual: open each custom popup theme and assert it is painted; assert re-tinted
  third-party controls use the semantic role.

## Simulator at the external boundary

Start with a scripted fake injected at the adapter. Move to a separate process when the app must prove framing,
timeouts, reconnects or real startup. Substitute where data enters the app's normal adapter (Neuroscope tunnels its
lowest USB port over a named pipe) so everything above it is real code.

Contract (copy this, not the device lore):
- `start/stop/status --instance <name>`, instance-owned data and endpoints, deterministic seed;
- verbs with exit codes (`set`, `preset`, `input`, `fault`, `plug`, `reset`);
- append-only event log with a cursor (`wait --since <seq>`) and bounded retention;
- a ground-truth ledger: what the simulator injected, so an agent compares the screen to it; a constant offset is a
  finding;
- simulated mode fails startup on a missing or invalid instance and never touches the real adapter.

Keep an independent oracle (known wire vectors, a test-side encoder written from the spec) and a small real-system
contract pass. Add a CI smoke (start, one session, compare the ledger) once the simulator exists.

## Flaky tests

Green alone and red in company is a shared-state finding. A fix brings a minimal failing regression that distinguishes
it. Affinity caps (a committed script running a filter K times under N cores), before/after rates and a mutation
("removing this line reddens the test") when they expose the scheduling failure. Investigate a test-host thread-pool
floor before keeping or deleting it.

## Other

- Golden vectors when porting a legacy implementation; property tests with a shrinking library (CsCheck).
- Prerequisite-gated tests skip locally with a reason naming the script and fail in CI via `APP_REQUIRE_<THING>=1`.
- Performance budgets (allocation per operation, latency) and a benchmark project when the workload has a hot path
  with a requirement; choose the budget from the requirement.
