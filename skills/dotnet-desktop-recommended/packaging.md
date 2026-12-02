# Packaging & Deployment

Cross-platform desktop ships one build per **RID** (runtime identifier). Publish self-contained so users don't need a .NET install, then wrap with an installer/updater.

---

## Publish per RID

```bash
# Windows
dotnet publish -c Release -r win-x64   --self-contained -p:PublishSingleFile=true
# macOS (Apple Silicon)
dotnet publish -c Release -r osx-arm64 --self-contained -p:PublishSingleFile=true
# Linux
dotnet publish -c Release -r linux-x64 --self-contained -p:PublishSingleFile=true
```

| Property | Effect | Notes |
|----------|--------|-------|
| `--self-contained` | Bundles the runtime | No .NET install needed on target |
| `PublishSingleFile=true` | One executable | Native libs extract to a temp dir at first run |
| `PublishReadyToRun=true` | AOT-precompiled IL → faster startup | Larger binary; keep for desktop |
| `IncludeNativeLibrariesForSelfExtract=true` | Bundle natives into the single file | Needed when you ship per-RID natives |
| `EnableCompressionInSingleFile=true` | Smaller single file | Slight first-run decompress cost |

Framework-dependent (`--no-self-contained`) is smaller but requires the matching .NET runtime on the machine — only for controlled/enterprise environments.

---

## Trimming — careful with UI frameworks

Trimming removes unused IL to shrink the binary, but XAML/reflection-driven frameworks can break.

- **Avalonia:** trimming-compatible; use **compiled bindings** (reflection bindings get trimmed away). Test the trimmed build — third-party controls may need `TrimmerRootAssembly` entries.
- **WPF:** trimming is **not** supported. Don't enable it.
- Start with `PublishTrimmed=false`; enable deliberately and verify every view loads.

```xml
<PropertyGroup>
  <PublishTrimmed>true</PublishTrimmed>
  <TrimMode>partial</TrimMode>   <!-- 'full' only after thorough testing -->
</PropertyGroup>
```

---

## NativeAOT (Avalonia)

Avalonia supports NativeAOT — fastest startup, smallest memory, no JIT, no .NET runtime dependency.

```bash
dotnet publish -c Release -r win-x64 -p:PublishAot=true
```

Constraints: full trimming implied (compiled bindings mandatory), no runtime reflection/`Reflection.Emit`, source-gen only (which is what this skill already mandates — MVVM toolkits, `LibraryImport`, `LoggerMessage` all source-gen and AOT-safe). WPF/WinUI do **not** support NativeAOT.

---

## Installers & auto-update

| Tool | Platforms | Use for |
|------|-----------|---------|
| **Velopack** | Win/macOS/Linux | Recommended — simple, cross-platform installers + delta auto-update |
| MSIX | Windows | Store / enterprise deployment, clean install/uninstall, sandboxing |
| ClickOnce | Windows | Legacy simple auto-update (Windows-only) |
| `.app` + `.dmg` / notarization | macOS | Native bundle; must codesign + notarize |
| AppImage / `.deb` / Flatpak | Linux | Native distribution |

### Velopack (cross-platform, recommended)

```csharp
// Very early in Main — before Avalonia starts:
VelopackApp.Build().Run();
```

```bash
vpk pack --packId MyApp --packVersion 1.2.0 --packDir publish --mainExe MyApp.exe
```

Ships an installer + auto-update feed; call `UpdateManager.CheckForUpdatesAsync()` from your update service (behind the resilient `HttpClient` from infrastructure.md).

---

## Code signing (do it)

Unsigned desktop apps trigger SmartScreen (Windows) / Gatekeeper (macOS) warnings.

- **Windows:** Authenticode sign the exe + installer (`signtool`, EV or OV cert).
- **macOS:** `codesign` with a Developer ID + **notarize** (`notarytool`) or the app won't launch on other Macs.
- Sign in CI after publish, before packing the installer.

---

## Checklist

- [ ] Publish self-contained per target RID
- [ ] `PublishReadyToRun` (or NativeAOT on Avalonia) for startup
- [ ] Compiled bindings on before trimming/AOT
- [ ] Trimming: Avalonia only (never WPF), tested per view
- [ ] Installer via Velopack (or platform-native)
- [ ] Auto-update wired through the resilient HTTP client
- [ ] Binaries code-signed (Windows) / signed + notarized (macOS)
