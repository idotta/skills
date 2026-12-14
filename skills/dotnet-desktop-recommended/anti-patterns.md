# Anti-Patterns to Avoid (Desktop)

## Quick Reference

| ❌ Anti-Pattern | ✅ Use Instead |
|----------------|----------------|
| `async void` (non-event-handler) | `async Task` + `ReactiveCommand`/`[RelayCommand]` |
| `.Result` / `.Wait()` / `.GetAwaiter().GetResult()` on UI thread | `await` (blocking deadlocks the dispatcher) |
| Heavy/CPU work on UI thread | `await Task.Run(...)` |
| Touching bound state from a bg thread | Marshal via `Dispatcher.UIThread` / `RxApp.MainThreadScheduler` |
| `event +=` without `-=` | Unsubscribe on dispose, or weak events → leaks |
| Reflection bindings | Compiled bindings (`x:DataType`) |
| Hand-written `AvaloniaProperty.Register*` | Property generator attributes (Avalonia 12.2+, [performance.md](performance.md)) |
| Timer + `InvalidateVisual()` for continuous drawing | Composition custom visual on the render thread ([performance.md](performance.md)) |
| `Window`/control types in a VM | Inject a service; marshal at the boundary |
| `new HttpClient()` per call | Inject a typed `HttpClient` |
| `[DllImport]` (new code) | `[LibraryImport]` source-gen |
| Raw `nint` handle | `SafeHandle` |
| `net11.0-windows` for cross-platform app | `net11.0` |
| `DateTime.Now` | `DateTime.UtcNow` |
| Manual `INotifyPropertyChanged` | `[Reactive]` / `[ObservableProperty]` |

---

## Blocking the UI thread

```csharp
// WRONG — freezes the window; sync-over-async can deadlock the dispatcher
var data = _repo.LoadAsync().Result;
_repo.SaveAsync().Wait();

// CORRECT
var data = await _repo.LoadAsync(ct);
```

The UI thread runs the message pump. Block it and the window stops painting/responding. `.Result` on a Task that resumes on the UI context deadlocks (the continuation waits for a thread that's blocked on it).

---

## Updating bound state off-thread

```csharp
// WRONG — mutating a bound collection/property from a background thread
Task.Run(() => Items.Add(x));   // throws or corrupts; UI objects are single-threaded

// CORRECT — marshal to the UI thread
await Dispatcher.UIThread.InvokeAsync(() => Items.Add(x));
// or, at the VM boundary in ReactiveUI:
RxApp.MainThreadScheduler.Schedule(() => Items.Add(x));
```

Marshal at the **VM boundary** (wrap engine/native callbacks before handing them off), not deep inside services.

---

## `async void` misuse

```csharp
// WRONG — exceptions can't be caught; crashes the process
private async void DoWork() => await ProcessAsync();

// CORRECT — return Task, route through a command
[RelayCommand] private async Task ProcessAsync(CancellationToken ct) { ... }

// The ONE exception: a UI event handler (framework requires void) — wrap the body
private async void OnDrop(object? s, DragEventArgs e)
{
    try { await ImportAsync(e); }
    catch (Exception ex) { _logger.LogError(ex, "Drop failed"); }
}
```

---

## Event-handler memory leaks (the #1 desktop leak)

```csharp
// WRONG — VM subscribes to a longer-lived source, never unsubscribes → VM (and its view) never collected
_deviceService.DataReceived += OnData;

// CORRECT — unsubscribe deterministically
public void Dispose() => _deviceService.DataReceived -= OnData;

// CORRECT (ReactiveUI) — tie lifetime to activation
this.WhenActivated(d =>
{
    Observable.FromEventPattern<DataEventArgs>(_deviceService, nameof(_deviceService.DataReceived))
        .Subscribe(OnData)
        .DisposeWith(d);
});
```

A short-lived VM (`+=`) to a long-lived singleton keeps the VM — and its whole view tree — alive forever. Use weak events (`WeakEventManager`), `WhenActivated`, or explicit `-=`.

---

## Not disposing

```csharp
// WRONG
var stream = File.OpenRead(path);

// CORRECT
using var stream = File.OpenRead(path);
```

VMs holding subscriptions/handles/timers should implement `IDisposable` and be disposed when their window/navigation ends. Engines/native wrappers: `await StopAsync(); await DisposeAsync();`.

---

## HttpClient misuse

```csharp
// WRONG — socket exhaustion / stale DNS
using var client = new HttpClient();

// CORRECT — typed client from DI (see infrastructure.md)
public sealed class UpdateClient(HttpClient http) : IUpdateClient { }
```

---

## Exceptions as flow control

```csharp
// WRONG
try { var doc = await _svc.OpenAsync(id); }
catch (NotFoundException) { ShowNotFound(); }

// CORRECT — ErrorOr / nullable for expected outcomes
var result = await _svc.OpenAsync(id);
result.Switch(doc => Show(doc), errors => ShowNotFound());
```

Reserve exceptions for bugs/infrastructure; model expected domain outcomes as `ErrorOr<T>` or nullable.

---

## Mutable shared state without synchronization

```csharp
// WRONG — acquisition thread + UI thread racing a field
private int _count;
public void Tick() => _count++;

// CORRECT
private int _count;
public void Tick() => Interlocked.Increment(ref _count);
// collections shared across threads: ConcurrentQueue / Channel
```

---

## Swallowing exceptions

```csharp
// WRONG
try { await ProcessAsync(); } catch { }

// CORRECT — log, and rethrow or surface to the user
try { await ProcessAsync(); }
catch (Exception ex) when (ex is not OperationCanceledException)
{
    _logger.LogError(ex, "Processing failed for {ItemId}", item.Id);
    throw;   // or set an error state the UI shows
}
```

Also handle `AppDomain.CurrentUnhandledException` / `TaskScheduler.UnobservedTaskException` / the framework's unhandled-exception hook to log-and-report instead of a silent crash.

---

## DateTime.Now

```csharp
var t = DateTime.Now;        // WRONG — local time, DST/timezone bugs
var t = DateTime.UtcNow;     // CORRECT for storage/comparison
var t = DateTimeOffset.UtcNow;  // when offset matters
```
