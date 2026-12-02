# Infrastructure Patterns (Desktop)

Desktop apps benefit from the same `Microsoft.Extensions.*` stack as web: Generic Host, DI, Options, logging, channels. The host runs *inside* the desktop shell (see SKILL.md bootstrap). Differences from web: no Kestrel/health-checks/output-cache/distributed Redis; config includes a per-user layer; logging goes to file/console/debug, not request logging.

---

## Generic Host as the composition root

```csharp
var host = Host.CreateApplicationBuilder(args)
    .ConfigureDesktop()
    .Build();
Program.Services = host.Services;
host.Start();                 // starts IHostedService background workers
// ... run the UI ...
await host.StopAsync();       // graceful shutdown of background workers
host.Dispose();
```

`CreateApplicationBuilder` gives you `appsettings.json`, environment variables, DI, logging, and Options out of the box. Register windows/VMs/services in the `ConfigureDesktop` extension.

### Service lifetimes for desktop

| Lifetime | Use for |
|----------|---------|
| Singleton | App-wide services (settings, dialog service, main VM, hardware/session managers) |
| Transient | Short-lived VMs created per navigation/dialog |
| Scoped | Rare in desktop (no request scope) — create manual scopes for a "unit of work" (e.g. a document session) via `IServiceScopeFactory` |

---

## Configuration layering (app + per-user)

```csharp
var b = Host.CreateApplicationBuilder(args);
var userDir = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MyApp");
Directory.CreateDirectory(userDir);

b.Configuration
    .AddJsonFile("appsettings.json", optional: false)                          // shipped defaults
    .AddJsonFile(Path.Combine(userDir, "settings.json"),                        // per-user overrides
                 optional: true, reloadOnChange: true)
    .AddEnvironmentVariables("MYAPP_");
```

Writable user settings: bind to an options class for reads; write changes back to `settings.json` yourself (serialize the section) — the config system is read-only. With `reloadOnChange` + `IOptionsMonitor<T>`, edits apply live.

---

## Options Pattern & Validation (fail fast)

**MANDATORY: every config class uses `ValidateOnStart()` — the app should refuse to launch on bad config, not crash mid-session.**

```csharp
public sealed class AppOptions
{
    public const string Section = "App";

    [Required] public required string DataDirectory { get; init; }

    [Range(1, 240)] public int AutosaveMinutes { get; init; } = 5;

    [Required, Url] public required string UpdateFeedUrl { get; init; }
}

builder.Services.AddOptions<AppOptions>()
    .BindConfiguration(AppOptions.Section)
    .ValidateDataAnnotations()
    .ValidateOnStart();
```

### IOptions interface selection

| Interface | Reload | Use when |
|-----------|--------|----------|
| `IOptions<T>` | No | Config fixed for the session (most common) |
| `IOptionsMonitor<T>` | Real-time | Live user-settings changes + `OnChange()` (theme, autosave interval) |
| `IOptionsSnapshot<T>` | Scoped | Rare in desktop (no request scope) |

`IOptionsMonitor<T>` is the desktop pick when a settings dialog should take effect immediately. Marshal `OnChange` callbacks to the UI thread before touching bound state.

### Complex validation

```csharp
public sealed class AppOptionsValidator : IValidateOptions<AppOptions>
{
    public ValidateOptionsResult Validate(string? name, AppOptions o)
    {
        var errors = new List<string>();
        if (!Directory.Exists(o.DataDirectory))
            errors.Add($"DataDirectory '{o.DataDirectory}' does not exist");
        return errors.Count > 0 ? ValidateOptionsResult.Fail(errors) : ValidateOptionsResult.Success;
    }
}
builder.Services.AddSingleton<IValidateOptions<AppOptions>, AppOptionsValidator>();
```

---

## Logging (file / debug / console)

Use `Serilog` with file + debug sinks; there's no request-logging middleware on desktop.

```csharp
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .WriteTo.Debug()
    .WriteTo.File(
        Path.Combine(userDir, "logs", "app-.log"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 14,
        formatter: new CompactJsonFormatter())
    .CreateLogger();

builder.Logging.ClearProviders();
builder.Services.AddSerilog();
```

### High-performance logging (hot paths)

For frequently-called log sites (signal loops, render callbacks), use the compile-time source generator — no boxing, template parsed at build:

```csharp
internal static partial class Log
{
    [LoggerMessage(Level = LogLevel.Debug, Message = "Frame {FrameId} rendered in {Ms} ms")]
    public static partial void FrameRendered(ILogger logger, long frameId, double ms);
}
Log.FrameRendered(logger, id, ms);
```

---

## Channels (producer/consumer — data acquisition, work queues)

Bounded channels give backpressure — ideal for hardware/sensor streams feeding a UI at a controlled rate.

```csharp
var channel = Channel.CreateBounded<Sample>(new BoundedChannelOptions(1024)
{
    FullMode = BoundedChannelFullMode.Wait,   // backpressure; DropOldest if UI can lag
    SingleWriter = true,                       // one acquisition source
    SingleReader = true
});

// Producer: acquisition thread
await channel.Writer.WriteAsync(sample, ct);

// Consumer: IHostedService that batches to the UI
public sealed class PlotPump(ChannelReader<Sample> reader, MainViewModel vm) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await foreach (var sample in reader.ReadAllAsync(ct))
        {
            await Dispatcher.UIThread.InvokeAsync(() => vm.Append(sample));  // marshal to UI
        }
    }
}
```

For UI throughput, batch reads (drain what's available, update once per frame) rather than marshalling per sample.

| FullMode | Behavior |
|----------|----------|
| `Wait` | Producer waits (backpressure) — default |
| `DropOldest` | Drop oldest queued (live view where latest matters) |
| `DropNewest` / `DropWrite` | Drop incoming |

---

## Local persistence (SQLite)

Desktop stores data locally — SQLite via EF Core or `Microsoft.Data.Sqlite`.

```csharp
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite($"Data Source={Path.Combine(userDir, "app.db")}"));
```

- Run migrations on startup: `await db.Database.MigrateAsync(ct);` (before showing the main window).
- Reads: `AsNoTracking()` + project to a DTO. Avoid N+1 (`Include` related data).
- Long queries: run off the UI thread (they're async already) and marshal results back.
- For a document-style app, a per-document `DbContext`/scope is a clean "unit of work".

---

## HTTP resilience (updates, telemetry, cloud sync)

Desktop still makes outbound HTTP (update checks, sync, licensing). Use a typed client with the built-in handler — never `new HttpClient()`.

```csharp
builder.Services.AddHttpClient<IUpdateClient, UpdateClient>(c =>
    c.BaseAddress = new Uri(builder.Configuration["App:UpdateFeedUrl"]!))
    .AddStandardResilienceHandler();   // retry + circuit breaker + timeouts
```

---

## Keyed services (multiple implementations)

```csharp
builder.Services.AddKeyedSingleton<IExporter, PdfExporter>("pdf");
builder.Services.AddKeyedSingleton<IExporter, CsvExporter>("csv");

public sealed class ExportViewModel([FromKeyedServices("pdf")] IExporter pdf) { }
```
