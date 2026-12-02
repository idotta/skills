# Architecture

Worked example: Neuroscope `docs/architecture.md`. Defaults below; deviate when the named condition holds.

## Projects

```
src/
  App.Core/             domain policy, use-case handlers, ports (store, clock, devices)
  App.Infrastructure/   store adapter, OS adapters, transports
  App.Host/             UI, ViewModels, composition root, dev tooling
  tools/App.Simulator/  only when an external device or service must be simulated
tests/
  App.TestSupport/      fakes, armed clock, waits, recording sinks (not a test project)
  App.Core.Tests/       handlers, engines, architecture checks
  App.Host.ViewTests/   headless UI tests
```

- A small app can keep domain and adapters as folders in fewer assemblies until a compile-time boundary pays.
- Domain policy carries no UI or platform packages. Portable computation (signal math, plot data models) may live in
  an engine layer if that layer is named as such.
- A wire protocol earns the full split: sans-IO protocol core (no threads, no clock: time enters as input, leaves as
  timer effects) / async shell owning concurrency and an injected `TimeProvider` / OS transport / app-facing API
  (Neuroscope `Comm`, `Comm.Shell`, `Comm.Usb`, `Devices`). Without one, skip it.
- Check: project or metadata reference checks on the high-value edges (Core never references Host or Infrastructure;
  the protocol core never references threading or clocks).

## Feature slices

`Core/Features/{Feature}/` mirrors `Host/Features/{Feature}/`; one name finds the vertical. `Shared/` needs a coherent
responsibility (ports, or a named utility), not leftovers.

## Use cases: `{Aggregate}Handlers`

```csharp
public static class ColorPaletteHandlers
{
    public static async Task<ErrorOr<ColorPalette>> SaveAsync(
        IAppStore store, Actor actor, IAuditSink audit, ColorPalette palette, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(palette.Name)) { return ColorPaletteErrors.NameRequired; }
        if (!actor.Can(Permission.EditSettings)) { return CommonErrors.Forbidden; }
        ...
    }
}
```

- Static, operation-named, dependencies as parameters, no mediator. An instance handler is fine when it owns state or
  repeated orchestration.
- Value rules (required, unique, range, still-referenced, built-in read-only, **permission**) live here so every
  editor (cell, dialog, dial, autosave) gets the same refusal.
- Operations that need authorization or an audit record take the actor and audit sink as **required** parameters.
  Neuroscope does this for account and role handlers; elsewhere permissions are enforced at views and keyed actions,
  which is where gaps appear. Do not bundle unrelated dependencies into a universal context object.
- Uniqueness and referential integrity are also backed by a store constraint or transaction: check-then-write in a
  handler is not safe under concurrency.
- Errors: stable definitions per slice (`static class {Slice}Errors`), one code grammar, a test that every user-facing
  code maps to catalog text (including parameterized messages). Descriptions are for logs.
- Writes go through handlers. Reads by composition, hydration and sign-in paths are named exceptions; a type-suffix
  check alone only rewards renaming, so review the list.
- Class size is a review signal, not a rule.

## Engines and sessions

```csharp
public sealed class AcquisitionEngine : IAsyncDisposable
{
    public static ErrorOr<AcquisitionEngine> Create(
        Options options, Action<ReadOnlySpan<float>> onData, Action<Notice> onNotice, TimeProvider time) { ... }
    public ErrorOr<Success> Start() { ... }
    public ValueTask DisposeAsync() { ... }
}
```

- Required, non-null callbacks in the constructor (an engine never exists half-wired), fired on a background thread
  with that contract documented; the ViewModel marshals.
- Serialized work through a bounded single-reader queue with explicit drop/wait/drain behavior (Neuroscope
  `SerialWorkQueue.cs`).
- `static Create` returning a result for types with real validation; a non-public constructor.
- A session owns reconnect intent and replay state, rebuilds its per-connection engine, and names the epoch or
  cancellation token that rejects stale completions. Write down which state survives a reconnect and which callbacks
  can arrive late. Await disposal at the owner; avoid sync-over-async disposal on the UI thread.
- Extract shared primitives (queues, timers, debouncers) when their contracts match. Extract a lifecycle only with a
  concrete repeated fix and shared behavioral tests across the copies.

## Composition and startup

- Explicit bootstrap: `Program.Main` runs an async bootstrap before the UI dispatcher exists (open store, ensure
  schema, migrate, seed, load settings, init telemetry, build the container) and turns any failure into a startup
  notice shown without DI. Pass bootstrap results into registration as required parameters, not placeholders replaced
  by registration order.
- Plain `ServiceCollection` with factory lambdas, shared by production and headless tests. Choose the Generic Host when
  hosted services and configuration lifetimes justify it.
- Tests: startup failure paths, and a test that builds the real graph against in-memory adapters and activates the
  pages and dialogs; `ValidateOnBuild` supplements this (it cannot execute factory bodies or prove order).
- Shutdown: a declared order with cancellation; any forced exit accounts for durable writes in flight.
- Single instance via a named mutex owned by the data root; dev instances in `agent-loop.md`.
- View location by an explicit map (trim-safe) with a test that every page ViewModel maps.
- Compiled bindings (`x:DataType`) in every view.

## Persistence

- One store by default; scope-specific ports with no common base when there is more than one scope (Neuroscope split
  machine-wide data from per-record files after a write reached the wrong file).
- Document store (JSON in SQLite) when data is document-shaped; relational tables where cross-record queries and
  consistency dominate.
- Once data can outlive the binary: versioned formats, schema version distinct from row revision (optimistic
  concurrency), refusal to read a newer schema or write a stale one, serialization-context coverage for every stored
  type, upgrade fixtures (old JSON in, current record out), an ordered migration registry with an ordering check, and
  freeze tests that compare against reviewed goldens.
- Seeds idempotent with deterministic ids; a seed ledger once defaults evolve across installs.
- Settings: a versioned document with one writer (`SaveAsync(Func<Settings, Settings> mutate)` under a lock, one retry
  on a concurrency conflict, a documented `Changed` thread). Install-time configuration is separate.
- File plus store operations: undo the file move when the write fails; where a crash in between matters, stage ->
  commit -> finalize with a recoverable journal. A failed save rolls back what the ViewModel showed and logs.

## Logging

Libraries take `ILogger`; one logging pipeline in the host; the crash logger shares its sink. Source-generated
logging (`[LoggerMessage]`) where it pays, which under `AnalysisMode=All` means everywhere CA1848 is on. Personal data
is never logged.

## Runtime model

Start on the simplest supported runtime (self-contained JIT). Measure ReadyToRun and Native AOT against a startup or
size requirement. If AOT ships: `IsAotCompatible` on every library, serializer contexts and explicit view/DI
construction, a CI AOT publish with first-party trim warnings as errors, an install-and-launch smoke, and QA on the AOT
artifact. Neuroscope's deploy publishes AOT, but PR CI does not, and QA tests a JIT build with the driver in, so
AOT-only defects reach release review untested.
