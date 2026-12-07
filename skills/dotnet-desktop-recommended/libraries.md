# Key Libraries Reference (Desktop)

| Library | Purpose | NuGet |
|---------|---------|-------|
| Avalonia | Cross-platform UI framework | `Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent` |
| ReactiveUI.Avalonia | ReactiveUI integration. Pin the 12.x line for Avalonia 12: NuGet's highest, 14.7.1, is an old build targeting Avalonia 11. `Avalonia.ReactiveUI` stopped at 11.x | `ReactiveUI.Avalonia` |
| ReactiveUI | Reactive MVVM | `ReactiveUI`, `ReactiveUI.SourceGenerators` |
| CommunityToolkit.Mvvm | Source-gen MVVM | `CommunityToolkit.Mvvm` |
| ErrorOr | Result pattern | `ErrorOr` |
| FluentValidation | Validation rules | `FluentValidation` |
| Polly / resilience | HTTP resilience | `Microsoft.Extensions.Http.Resilience` |
| Serilog | Structured logging | `Serilog.Extensions.Hosting`, `Serilog.Sinks.File` |
| Velopack | Installer + auto-update | `Velopack` |

> Centralize versions with Central Package Management (`Directory.Packages.props`) — declare `<PackageVersion>` there, reference without `Version=` in csproj.

---

## ReactiveUI

Reactive MVVM: `WhenAnyValue`, `ReactiveCommand`, `ObservableAsPropertyHelper`, `Interaction`, activation. First-class in Avalonia via `UseReactiveUI(_ => { })` on the `AppBuilder`. See mvvm.md and threading.md.

```csharp
Search = ReactiveCommand.CreateFromTask<string, IReadOnlyList<Hit>>(
    (q, ct) => _svc.SearchAsync(q, ct));
this.WhenAnyValue(x => x.Query)
    .Throttle(TimeSpan.FromMilliseconds(300), RxApp.TaskpoolScheduler)
    .InvokeCommand(Search);
```

**Docs:** https://www.reactiveui.net/

---

## CommunityToolkit.Mvvm

Least-ceremony source-gen MVVM: `[ObservableProperty]`, `[RelayCommand]`, `ObservableValidator`, `WeakReferenceMessenger`. AOT-friendly. See mvvm.md.

```csharp
// Decoupled cross-VM messaging
WeakReferenceMessenger.Default.Send(new DocumentOpened(doc));
WeakReferenceMessenger.Default.Register<DocumentOpened>(this, (r, m) => { /* ... */ });
```

**Docs:** https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/

---

## ErrorOr — Result pattern

```csharp
public static class DocErrors
{
    public static Error NotFound(Guid id) => Error.NotFound("Doc.NotFound", $"Document {id} not found");
}

public async Task<ErrorOr<Document>> OpenAsync(Guid id, CancellationToken ct)
    => await _repo.GetAsync(id, ct) is { } doc ? doc : DocErrors.NotFound(id);

// In the VM
var result = await _svc.OpenAsync(id, ct);
result.Switch(doc => Current = doc, errs => Status = errs[0].Description);
```

**Docs:** https://github.com/amantinband/error-or

---

## FluentValidation

```csharp
public sealed class DocumentValidator : AbstractValidator<Document>
{
    public DocumentValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Channels).GreaterThan(0);
    }
}
```

Use for rich rules/services; `ObservableValidator` + DataAnnotations covers simple inline VM validation. **Docs:** https://docs.fluentvalidation.net/

---

## Polly / HTTP resilience

Outbound HTTP (updates, sync) — prefer the built-in handler:

```csharp
builder.Services.AddHttpClient<IUpdateClient, UpdateClient>()
    .AddStandardResilienceHandler();
```

Standalone pipelines for non-HTTP retries (flaky hardware/IO):

```csharp
builder.Services.AddResiliencePipeline("device", b => b
    .AddRetry(new() { MaxRetryAttempts = 3, BackoffType = DelayBackoffType.Exponential })
    .AddTimeout(TimeSpan.FromSeconds(5)));
```

**Docs:** https://www.pollydocs.org/

---

## Serilog

Desktop config = file + debug sinks (no request logging). See infrastructure.md.

```csharp
Log.Logger = new LoggerConfiguration()
    .WriteTo.Debug()
    .WriteTo.File(logPath, rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14)
    .CreateLogger();
builder.Services.AddSerilog();
```

**Docs:** https://github.com/serilog/serilog/wiki

---

## Velopack — install & auto-update

Cross-platform installer + delta updates. See packaging.md.

```csharp
VelopackApp.Build().Run();   // first line of Main
// later: await new UpdateManager(feedUrl).CheckForUpdatesAsync();
```

**Docs:** https://github.com/velopack/velopack
