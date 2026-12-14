---
name: dotnet-desktop-recommended
description: Use when building .NET 11 / C# 15 desktop apps — Avalonia (cross-platform, primary), also WPF and WinUI 3; MVVM with ReactiveUI or CommunityToolkit.Mvvm; UI-thread/Dispatcher marshalling, async in UI, Generic Host + DI in a desktop shell, compiled bindings, Avalonia 12.2+ performance (property generator, render-thread drawing, platform opt-ins), native interop (P/Invoke, LibraryImport), packaging/deployment (self-contained, single-file, NativeAOT, Velopack, MSIX); when seeing async-void misuse, UI-thread blocking, or event-handler memory leaks
---

# .NET 11 & C# 15 Desktop Best Practices

.NET 11 (STS, Nov 2026) with C# 15 (C# 14 features still apply) for **desktop** apps. **Avalonia-primary** — cross-platform (Windows/macOS/Linux/mobile/browser), the most modern and complete option today. Patterns also map to WPF and WinUI 3 (Windows-only); differences called out inline. Covers MVVM, UI-thread discipline, Generic Host in a desktop shell, native interop, and packaging — **not** ASP.NET/web (see `dotnet-recommended`).

**Official docs:** [.NET 11](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/overview) | [C# 15](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15) | [C# 14](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-14) | [Avalonia](https://docs.avaloniaui.net/) | [ReactiveUI](https://www.reactiveui.net/) | [CommunityToolkit.Mvvm](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/) | [WPF](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/)

## Detail Files

| File | Topics |
|------|--------|
| [csharp.md](csharp.md) | C# 15: union types, `closed` hierarchies, collection `with(...)` arguments, labeled `break`/`continue`, extension indexers; C# 14: extension blocks, `field`, null-conditional assignment |
| [mvvm.md](mvvm.md) | ReactiveUI + CommunityToolkit.Mvvm source-gen, compiled bindings, commands, messenger, validation |
| [performance.md](performance.md) | Avalonia 12.2+: property generator, typed bindings, render-thread drawing, FlexPanel/TableView, platform opt-ins to measure |
| [threading.md](threading.md) | `Dispatcher.UIThread` marshalling, async in UI, `IProgress<T>`, background work, cancellation |
| [infrastructure.md](infrastructure.md) | Generic Host in a desktop shell, DI, Options + `ValidateOnStart`, config, logging, channels, local SQLite, HTTP resilience |
| [interop.md](interop.md) | `LibraryImport` source-gen P/Invoke, `SafeHandle`, marshalling, `Span`, cross-platform native loading |
| [packaging.md](packaging.md) | Per-RID publish, self-contained, single-file, ReadyToRun/NativeAOT, trimming caveats, Velopack, MSIX, .app/AppImage |
| [testing.md](testing.md) | xUnit VM tests, ReactiveUI `TestScheduler`, mocking services, Avalonia.Headless |
| [anti-patterns.md](anti-patterns.md) | async void, UI-thread blocking, event-handler leaks, `HttpClient`, `DateTime.Now` |
| [libraries.md](libraries.md) | Avalonia, ReactiveUI, CommunityToolkit.Mvvm, ErrorOr, FluentValidation, Polly, Serilog, Velopack |

---

## Quick Start

### Project file (Avalonia, cross-platform)

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>            <!-- WinExe avoids a console window on Windows; fine on all OSes -->
    <TargetFramework>net11.0</TargetFramework>  <!-- cross-platform: NOT net11.0-windows; C# 15 by default -->
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <AvaloniaUseCompiledBindingsByDefault>true</AvaloniaUseCompiledBindingsByDefault>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Avalonia" />
    <PackageReference Include="Avalonia.Desktop" />
    <PackageReference Include="ReactiveUI.Avalonia" />       <!-- 12.x line for Avalonia 12 (14.7.1 on NuGet targets Avalonia 11); or CommunityToolkit.Mvvm -->
    <PackageReference Include="Avalonia.Themes.Fluent" />
  </ItemGroup>
</Project>
```

> **WPF/WinUI:** use `<TargetFramework>net11.0-windows10.0.19041.0</TargetFramework>` with `<UseWPF>true</UseWPF>` / `<UseWinUI>true</UseWinUI>`. Those are Windows-only; prefer Avalonia unless you specifically need a Windows-native stack.

### Bootstrap: Generic Host (DI + config + logging) wired into Avalonia

```csharp
// Program.cs — the composition root
internal static class Program
{
    public static IServiceProvider Services { get; private set; } = default!;

    [STAThread]
    public static void Main(string[] args)
    {
        var host = Host.CreateApplicationBuilder(args)
            .ConfigureDesktop()   // extension below
            .Build();
        Services = host.Services;

        host.Start();                                   // background services, config, logging up
        try
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        finally
        {
            host.StopAsync().GetAwaiter().GetResult();
            host.Dispose();
        }
    }

    // Referenced by the Avalonia previewer / designer.
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UsePlatformDetect()
        .UseReactiveUI(_ => { })   // omit if using CommunityToolkit.Mvvm
        .LogToTrace();
}

public static class HostSetup
{
    public static HostApplicationBuilder ConfigureDesktop(this HostApplicationBuilder b)
    {
        b.Services.AddOptions<AppOptions>()
            .BindConfiguration(AppOptions.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();                 // fail fast — see infrastructure.md

        b.Services.AddSingleton<MainViewModel>();
        b.Services.AddTransient<EditorViewModel>();
        b.Services.AddSingleton<IDialogService, DialogService>();
        b.Services.AddHttpClient<IApiClient, ApiClient>().AddStandardResilienceHandler();
        return b;
    }
}
```

```csharp
// App.axaml.cs — resolve the root VM from the host's provider
public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = Program.Services.GetRequiredService<MainViewModel>()
            };
        }
        base.OnFrameworkInitializationCompleted();
    }
}
```

> `Host.CreateApplicationBuilder` reads `appsettings.json` + env vars. Add per-user config: `AddJsonFile(Path.Combine(Environment.GetFolderPath(SpecialFolder.ApplicationData), "MyApp", "settings.json"), optional: true, reloadOnChange: true)`.

---

## Decision Flowcharts

### MVVM toolkit choice

```dot
digraph {
    "Complex async / reactive streams?" [shape=diamond];
    "ReactiveUI" [shape=box,style=filled,fillcolor=lightgreen];
    "CommunityToolkit.Mvvm" [shape=box];
    "Complex async / reactive streams?" -> "ReactiveUI" [label="yes (WhenAnyValue, throttle, Rx) — first-class in Avalonia"];
    "Complex async / reactive streams?" -> "CommunityToolkit.Mvvm" [label="no (least ceremony, source-gen)"];
}
```

### Where does this code run?

```dot
digraph {
    "Touches UI-bound state?" [shape=diamond];
    "Long / blocking work?" [shape=diamond];
    "UI thread (Dispatcher.UIThread)" [shape=box];
    "Task.Run / background" [shape=box];
    "Marshal result back to UI" [shape=box];
    "Touches UI-bound state?" -> "UI thread (Dispatcher.UIThread)" [label="yes, fast"];
    "Touches UI-bound state?" -> "Long / blocking work?" [label="no"];
    "Long / blocking work?" -> "Task.Run / background" [label="yes"];
    "Task.Run / background" -> "Marshal result back to UI";
}
```

### Result vs Exception

```dot
digraph {
    "Expected domain error?" [shape=diamond];
    "ErrorOr<T> / nullable" [shape=box];
    "Exception" [shape=box];
    "Expected domain error?" -> "ErrorOr<T> / nullable" [label="yes"];
    "Expected domain error?" -> "Exception" [label="no (infra/bug)"];
}
```

---

## MANDATORY Patterns (Always Use These)

| Task | ✅ ALWAYS Use | ❌ NEVER Use |
|------|--------------|--------------|
| Observable property | ReactiveUI `[Reactive]` **or** CommunityToolkit `[ObservableProperty]` (source-gen) | Hand-written `INotifyPropertyChanged` boilerplate |
| Command | `ReactiveCommand` / `[RelayCommand]` | `ICommand` class per command by hand |
| Async command | Async `ReactiveCommand.CreateFromTask` / async `[RelayCommand]` | `async void` command body |
| Event handler async | `async void` **only** here, wrapped in try/catch | `async void` anywhere else |
| Bindings | Compiled bindings (`x:DataType` + `CompiledBinding`) | Reflection bindings (silent failures, slow) |
| Avalonia property | `[GeneratedStyledProperty]` / `[GeneratedDirectProperty]` / `[GeneratedAttachedProperty]` (12.2+) | Hand-written `AvaloniaProperty.Register*` |
| Hot binding (updates often) | Single-property path, VM exposes the target type (typed, no boxing) | Converter / `StringFormat` / `A.B` path on a live value |
| Continuous drawing | `CompositionCustomVisualHandler` on the render thread | Timer + `InvalidateVisual()` + `Render` on the UI thread |
| Platform perf options | Defaults; opt-ins only after measuring ([performance.md](performance.md)) | Copying flags from a blog post |
| Cross-thread UI update | `Dispatcher.UIThread` / `RxApp.MainThreadScheduler` at the VM boundary | Touch UI-bound state from a bg thread |
| Long work | `await Task.Run(...)` off the UI thread | Blocking the UI thread |
| Extension members | C# 14 `extension<T>()` blocks | Traditional `this` extension methods |
| Property validation | C# 14 `field` keyword | Manual backing fields |
| "One of these" values | C# 15 `union` / `closed` base + exhaustive `switch` | `Kind` enum + casts, `object` type-tests |
| P/Invoke | `[LibraryImport]` source-gen | `[DllImport]` for new code |
| Options validation | `.ValidateOnStart()` | Missing validation |
| HTTP resilience | `AddStandardResilienceHandler()` | Manual Polly config |
| Timestamps | `DateTime.UtcNow` | `DateTime.Now` |

---

## Quick Reference Card

```
┌──────────────────────────────────────────────────────────────────┐
│         .NET 11 / C# 15 DESKTOP PATTERNS (Avalonia)              │
├──────────────────────────────────────────────────────────────────┤
│ OBSERVABLE PROP (ReactiveUI):                                    │
│   [Reactive] public partial string Name { get; set; }           │
│ OBSERVABLE PROP (CommunityToolkit):                             │
│   [ObservableProperty] public partial string Name { get; set; } │
├──────────────────────────────────────────────────────────────────┤
│ ASYNC COMMAND (ReactiveUI):                                      │
│   Save = ReactiveCommand.CreateFromTask(SaveAsync);             │
│ ASYNC COMMAND (CommunityToolkit):                              │
│   [RelayCommand] async Task SaveAsync(CancellationToken ct)     │
├──────────────────────────────────────────────────────────────────┤
│ UI MARSHAL (Avalonia): Dispatcher.UIThread.Post/InvokeAsync(..) │
│ UI MARSHAL (Rx):       RxApp.MainThreadScheduler.Schedule(..)   │
│ WPF/WinUI:             Dispatcher.Invoke / InvokeAsync(..)       │
├──────────────────────────────────────────────────────────────────┤
│ BG WORK:  var r = await Task.Run(() => Heavy(ct), ct);          │
│ PROGRESS: Progress<T> (captures UI ctx → callback on UI thread) │
├──────────────────────────────────────────────────────────────────┤
│ P/INVOKE: [LibraryImport("native")] static partial int Foo(..); │
│ OPTIONS:  .BindConfiguration(S).ValidateOnStart();              │
└──────────────────────────────────────────────────────────────────┘
```

---

## Formatting & Style Conventions

Code MUST match the project's `.editorconfig` and pass `dotnet format` clean.

```bash
dotnet format                       # apply whitespace + style + analyzer fixes
dotnet format --verify-no-changes   # CI gate: non-zero exit if anything is unformatted
dotnet format style analyzers       # run only the code-style / analyzer passes
```

- Commit a repo-root `.editorconfig` (brace style, `var` usage, `using` sort/`ImplicitUsings`, file-scoped namespaces, naming). It is the single source of truth — `dotnet format`, the IDE, and the build all read it.
- Enforce in-build: `<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>` and `<AnalysisMode>All</AnalysisMode>` so IDE-only style rules (IDExxxx) surface as build warnings. Consider `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` to gate them.
- Run `dotnet format --verify-no-changes` in CI so unformatted code fails the pipeline, not review.
- After generating or editing code, run `dotnet format` before considering the change done — generated code and hand edits both must land formatted.

---

## Anti-Patterns Quick Reference

| Anti-Pattern | Fix |
|--------------|-----|
| `async void` (not an event handler) | `async Task` + `ReactiveCommand`/`[RelayCommand]` |
| `.Result` / `.Wait()` on UI thread | `await` (deadlocks the Dispatcher) |
| Heavy work on the UI thread | `await Task.Run(...)` |
| Updating bound props from bg thread | Marshal to UI thread first |
| Reflection bindings | Compiled bindings (`x:DataType`) |
| Timer invalidating visuals every frame | Render-thread custom visual; let the idle render loop sleep |
| `+=` event without `-=` | Unsubscribe on dispose / weak events → leaks |
| `new HttpClient()` per call | Inject typed `HttpClient` |
| `net11.0-windows` for a cross-platform app | `net11.0` |
| `DateTime.Now` | `DateTime.UtcNow` |
| `[DllImport]` in new code | `[LibraryImport]` source-gen |

See [anti-patterns.md](anti-patterns.md) for the full list.
