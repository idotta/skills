# Threading & Async on the UI

The golden rule: **UI-bound state is touched only on the UI thread; long/blocking work runs off it.** A desktop app has one UI (dispatcher) thread. Block it → the window freezes.

---

## Marshalling to the UI thread

| Framework | Post (fire-and-forget) | Await result | Check thread |
|-----------|------------------------|--------------|--------------|
| **Avalonia** | `Dispatcher.UIThread.Post(() => ...)` | `await Dispatcher.UIThread.InvokeAsync(() => ...)` | `Dispatcher.UIThread.CheckAccess()` |
| ReactiveUI (any) | `RxApp.MainThreadScheduler.Schedule(...)` | — | — |
| WPF/WinUI | `Dispatcher.BeginInvoke(...)` | `await Dispatcher.InvokeAsync(...)` | `Dispatcher.CheckAccess()` |

```csharp
using Avalonia.Threading;

// From a background thread, update a bound property:
await Dispatcher.UIThread.InvokeAsync(() => Status = "Done");

// Fire-and-forget with a priority:
Dispatcher.UIThread.Post(() => Items.Add(item), DispatcherPriority.Background);
```

---

## Async does NOT need manual marshalling (usually)

`await` resumes on the captured `SynchronizationContext`. In a UI app, code that starts on the UI thread resumes there automatically after `await`:

```csharp
[RelayCommand]                                   // or ReactiveCommand.CreateFromTask
private async Task LoadAsync(CancellationToken ct)
{
    IsBusy = true;                               // UI thread
    var data = await _repo.LoadAsync(ct);        // off-thread I/O, awaited
    Items = new(data);                           // back on UI thread — no marshalling needed
    IsBusy = false;
}
```

You only marshal manually when a callback fires on a **non-awaited** background thread — a native/engine callback, a `Timer`, a `Task.Run` continuation that used `ConfigureAwait(false)`, or events from another thread.

---

## CPU-bound work: `Task.Run`, marshal results

```csharp
private async Task ProcessAsync(CancellationToken ct)
{
    IsBusy = true;
    // Heavy compute OFF the UI thread:
    var result = await Task.Run(() => Crunch(_input, ct), ct);
    // await resumed on UI thread → safe to assign bound state:
    Result = result;
    IsBusy = false;
}
```

Do **not** `Task.Run` for I/O — use the async I/O API directly. `Task.Run` is for CPU-bound work only.

---

## Progress reporting

`Progress<T>` captures the UI `SynchronizationContext` at construction, so its callback runs on the UI thread — safe to update bound state:

```csharp
private async Task ExportAsync(CancellationToken ct)
{
    var progress = new Progress<int>(pct => ProgressPercent = pct);  // callback on UI thread
    await Task.Run(() => _exporter.Run((IProgress<int>)progress, ct), ct);
}
```

For high-frequency updates (signal streams, per-sample), don't report every tick — throttle (ReactiveUI `.Sample(TimeSpan)`) or batch, or you flood the dispatcher.

---

## Cancellation

Wire a `CancellationTokenSource` per operation; async `ReactiveCommand`/`[RelayCommand]` accept a `CancellationToken` parameter automatically.

```csharp
private CancellationTokenSource? _cts;

[RelayCommand]
private async Task StartAsync()
{
    _cts = new CancellationTokenSource();
    try { await RunAsync(_cts.Token); }
    catch (OperationCanceledException) { /* expected */ }
}

[RelayCommand]
private void Cancel() => _cts?.Cancel();
```

Always tie into shutdown: cancel/await outstanding work in the VM's `Dispose`/deactivation so a closing window doesn't touch a disposed VM.

---

## `ConfigureAwait`

- **VM / UI-facing code:** do **not** use `ConfigureAwait(false)` — you *want* to resume on the UI thread to update bound state.
- **Library / service code with no UI dependency:** use `ConfigureAwait(false)` to avoid capturing the context and to stay off the UI thread.

---

## Never block the UI thread

```csharp
// WRONG — freezes the window, can deadlock the dispatcher:
var data = _repo.LoadAsync().Result;
_repo.SaveAsync().Wait();

// CORRECT:
var data = await _repo.LoadAsync(ct);
```

If a synchronous entry point (a legacy event) must call async code and you truly cannot make it async, offload with `Task.Run(() => ...).GetAwaiter().GetResult()` from a **background** thread — never inline on the UI thread.

---

## `async void` — exactly one legal use

Only UI **event handlers** may be `async void` (the framework signature requires `void`). Everything else returns `Task`. Wrap the body so an exception can't crash the process:

```csharp
private async void OnDrop(object? sender, DragEventArgs e)
{
    try { await ImportAsync(e); }
    catch (Exception ex) { _logger.LogError(ex, "Drop import failed"); }
}
```

Prefer routing to a command (`ReactiveCommand`/`[RelayCommand]`) so the logic stays testable and the handler is a one-liner.
