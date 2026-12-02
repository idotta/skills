# Native Interop (P/Invoke)

Desktop apps frequently wrap native SDKs (hardware, DSP, codecs). Use the **source-generated** `[LibraryImport]` — it produces marshalling code at compile time (faster, trimmer/AOT-safe, no runtime IL emit). `[DllImport]` is legacy for new code.

---

## `[LibraryImport]` (ALWAYS for new code)

```csharp
internal static partial class Native
{
    [LibraryImport("mylib", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int mylib_open(string path, out nint handle);

    [LibraryImport("mylib")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool mylib_read(nint handle, Span<float> buffer, int count);

    [LibraryImport("mylib")]
    internal static partial void mylib_close(nint handle);
}
```

- The containing class **and** method must be `partial` (generator fills the body).
- `StringMarshalling` is explicit — no ANSI/UTF-16 guessing.
- Blittable types (`int`, `float`, `nint`, structs of blittables, `Span<T>` of blittables) marshal without copies.
- `bool` needs `[MarshalAs(UnmanagedType.Bool)]` (native `int`) or `[MarshalAs(UnmanagedType.I1)]` (native `bool`) — be explicit, sizes differ.

---

## Wrap handles in `SafeHandle` (no raw `nint` lifetimes)

A raw `nint` leaks on exceptions and races the GC. `SafeHandle` guarantees release and is thread-safe against double-free.

```csharp
internal sealed class DeviceHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    public DeviceHandle() : base(ownsHandle: true) { }
    protected override bool ReleaseHandle()
    {
        Native.mylib_close(handle);
        return true;
    }
}

// Signature returns the SafeHandle directly:
[LibraryImport("mylib", StringMarshalling = StringMarshalling.Utf8)]
internal static partial int mylib_open(string path, out DeviceHandle handle);

// Usage:
using var device = OpenDevice(path);   // ReleaseHandle() runs on Dispose / finalize
```

Expose the wrapper through an `IDisposable`/`IAsyncDisposable` managed class; never surface `nint` to VMs.

---

## Buffers: `Span` / `stackalloc` / pinning

```csharp
// Small, short-lived: stackalloc (no heap, no GC)
Span<float> scratch = stackalloc float[256];
Native.mylib_read(handle, scratch, scratch.Length);

// Large / reused: pool to avoid GC churn in acquisition loops
var buffer = ArrayPool<float>.Shared.Rent(frameSize);
try
{
    Native.mylib_read(handle, buffer.AsSpan(0, frameSize), frameSize);
    // process...
}
finally { ArrayPool<float>.Shared.Return(buffer); }
```

If native code keeps a pointer **beyond** the call, pin: `fixed (float* p = buffer)` or `GCHandle.Alloc(buffer, GCHandleType.Pinned)` (free it deterministically). Passing a `Span` to a `[LibraryImport]` method pins only for the call's duration.

---

## Structs & callbacks

```csharp
// Prefer BLITTABLE structs (all-blittable fields) — the source-gen marshaller handles them with zero copies.
[StructLayout(LayoutKind.Sequential)]
internal struct DeviceInfo
{
    public int Channels;
    public double SampleRate;
    // Fixed-size inline buffer stays blittable (C# `fixed`):
    public unsafe fixed byte Name[64];   // decode with Encoding.UTF8 after the call
}
// NOTE: a non-blittable field like [MarshalAs(UnmanagedType.ByValTStr)] string is NOT supported by the
// [LibraryImport] source-gen marshaller — it needs a custom marshaller or the legacy [DllImport] runtime marshaller.

// Callback from native → managed. Keep the delegate alive (field) so it isn't GC'd.
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void DataCallback(nint ctx, nint samples, int count);

private DataCallback? _callback;   // store to prevent collection
```

**Native callbacks fire on native/background threads.** Never touch UI-bound state in them — copy the data out and marshal to the UI thread (`Dispatcher.UIThread.Post`) or push into a `Channel` (see infrastructure.md). This mirrors the engine-callback pattern: marshal at the managed/VM boundary, not inside the engine.

For AOT/trimming, prefer `[UnmanagedCallersOnly]` static methods over delegates where the API allows.

---

## Cross-platform native loading (Avalonia)

Avalonia runs on Windows/macOS/Linux, so a native dep may be `.dll` / `.dylib` / `.so`. Options:

1. **Name without extension** — `[LibraryImport("mylib")]` and the runtime resolves `mylib.dll` / `libmylib.so` / `libmylib.dylib` per OS.
2. **Ship per-RID natives** — place them under `runtimes/<rid>/native/` (win-x64, linux-x64, osx-arm64…); `dotnet publish -r <rid>` copies the right one.
3. **Custom resolver** for non-standard names/paths:

```csharp
NativeLibrary.SetDllImportResolver(typeof(Native).Assembly, (name, asm, path) =>
    name == "mylib"
        ? NativeLibrary.Load(ResolvePlatformPath(name), asm, path)
        : IntPtr.Zero);
```

Guard OS-specific code with `OperatingSystem.IsWindows()/IsMacOS()/IsLinux()`. If a native SDK is Windows-only, isolate it behind an interface with a no-op/alternate impl for other platforms so the cross-platform build still runs.

---

## Interop checklist

- [ ] `[LibraryImport]` (partial class + method), not `[DllImport]`
- [ ] `StringMarshalling` explicit
- [ ] `bool` marshalling explicit (`UnmanagedType.Bool`/`I1`)
- [ ] Handles wrapped in `SafeHandle`, exposed via `IDisposable`
- [ ] Large buffers pooled (`ArrayPool<T>`); small ones `stackalloc`
- [ ] Callback delegates kept alive in a field
- [ ] Native callbacks marshal to UI thread / push to a channel — never touch UI directly
- [ ] Natives shipped per-RID under `runtimes/<rid>/native/`; platform-guarded
