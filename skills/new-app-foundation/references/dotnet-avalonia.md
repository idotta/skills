# .NET and Avalonia: where this skill differs from the generic skills

`dotnet-recommended` and `dotnet-desktop-recommended` cover general language, MVVM, interop and packaging practice
(on a .NET 10 baseline). This skill's worked example runs .NET 11, Avalonia 12, xunit v3 on Microsoft.Testing.Platform;
align SDK, Avalonia packages and the test runner for your target before adopting the assets.

| Topic | Generic skill | This skill | Why |
|---|---|---|---|
| Use cases | handlers registered in DI per slice | static `{Aggregate}Handlers` with explicit parameters; instances when they own state | no container lookups, dependencies visible at the call site, trim-safe |
| Startup | Generic Host examples | explicit async bootstrap before the dispatcher, plain `ServiceCollection`; Generic Host when hosted services justify it | a desktop app needs a startup-failure window before DI and UI exist |
| User settings | `IOptions` + appsettings | versioned settings document with one writer | user-editable, persisted, migrated; `IOptions` stays for install-time configuration |
| MVVM | ReactiveUI or CommunityToolkit | CommunityToolkit.Mvvm, Rx only for streams and debounces | source-generated, trim-safe |
| Mocks and time | mocking library, scheduler from the MVVM framework | hand fakes with contract tests, `FakeTimeProvider` with an armed clock | fakes are reused and verified |
| Formatting | `dotnet format` | `dotnet format whitespace` + `style` verifiers | under `AnalysisMode=All` the analyzers subcommand fails a clean tree |
| Extension members | C# 14 extension blocks | classic `this` extension methods while CA1034 misfires on blocks (dotnet/roslyn-analyzers#7765) | analyzer bug; re-test on each SDK bump |
| Analysis | defaults | `AnalysisMode=All`, pinned `AnalysisLevel`, warnings as errors at compiler and MSBuild task layers | refuse instead of review; a pinned level keeps upgrades deliberate |
| Runtime | ReadyToRun or Native AOT options | simplest supported runtime first; AOT only after measuring, then CI publish + smoke + QA on AOT | AOT forces trim-safe locators and serializers and makes the dev driver a different binary |
| Data location | `%APPDATA%` | per-user `%LOCALAPPDATA%`, or `%ProgramData%` with an installer ACL for shared data | never a drive-root folder |
| Signing | sign after publish | sign inside the pack step through OIDC, verify afterwards | payload and installer both signed, no stored secret |

## Avalonia specifics

- Compiled bindings with `x:DataType` in every view; view location by an explicit map with a completeness test.
- `TestApp` includes the production `AppStyles.axaml`; `[AvaloniaFact]` for dispatcher-bound tests;
  `Dispatcher.UIThread.RunJobs()` to drain.
- Theme roles in `ThemeDictionaries`, consumed with `DynamicResource`; `RequestedThemeVariant` from
  `AppTheme { System, Light, Dark }`.
- Re-tint the base theme by overriding its leaf keys (`SystemAccentColor*`, per-control brush keys) in one overrides
  file, with render tests.
- Icons as `StreamGeometry` resources rendered by `PathIcon`; fonts embedded (`Avalonia.Fonts.Inter` and
  `WithInterFont()` for Inter) and referenced through resources.
- UI driver: a CDP server package (`Chrome.DevTools.Avalonia` in the worked example) plus HotAvalonia for markup hot
  reload, each behind its own MSBuild switch, refused for production publishes. Neither works under Native AOT.
- Headless UI tests: `Avalonia.Headless.XUnit`, which ties the xunit version to its adapter.

## Startup and platform options (Avalonia 12.2+)

- `AppBuilder.Configure<App>().UsePlatformDetect()` with no rendering, composition or Skia options set. The defaults
  carry the fallbacks (Win32: ANGLE then software; X11: GLX then software) that keep the app running on odd GPUs,
  VMs and remote sessions; a forced mode loses them.
- Every performance option added in 12.1 and 12.2 is opt-in: `Win32PlatformOptions.UseCompositionSwapChain`,
  `X11PlatformOptions.UseXShmFramebuffer`, `UsePartialPresentation`, the Wayland backend
  (`UseWaylandWithFallback()`), `SkiaOptions.UseStencilBuffers`, `CompositionOptions.UseRegionDirtyRectClipping`.
  Turn one on only after measuring on the target machines, record the measurement in the PR, and keep it in the
  builder behind a named reason. What each costs, and the measurements to take, are in
  `dotnet-desktop-recommended/performance.md`.
- The property generator is on by default; keep it on (`AvaloniaPropertyGeneratorIsEnabled`) and add a source scan
  to the gate that refuses hand-written `AvaloniaProperty.Register*` (a banned-symbols entry also trips on the
  generator's own output).
- Opaque windows by default: set `TransparencyLevelHint` only on a window that is translucent.
