# Avalonia Performance (Avalonia 12.2+)

Rules for Avalonia **12.2 or later**; each names the version that brought it. Names were checked against the 12.2.1
packages and source; the release blog paraphrases, so trust the API docs over it. Three kinds:
**Rules** (always), **opt-ins** (only after a measurement says so), **automatic** (nothing to do, so don't fight it).

## Rules

### Declare properties with the property generator (12.2)

On by default (`AvaloniaPropertyGeneratorIsEnabled`), namespace `Avalonia`. Needs C# 13 or later (else error
AVP2007); on C# 14 a direct property is backed by `field`, on C# 13 by a generated `_camelCase` field. It emits the
same registration you would write, so the gain is fewer hand-written mistakes (wrong owner, name typo, accessor
mismatch), not speed. Treat a hand-written `AvaloniaProperty.Register*` or `AddOwner` as a review finding.

```csharp
public partial class Gauge : Control
{
    [GeneratedStyledProperty(DefaultValue = 1.0, CoerceMethodName = nameof(CoerceScale))]
    public partial double Scale { get; set; }                  // emits ScaleProperty + accessor bodies

    [GeneratedDirectProperty]
    public partial int SampleCount { get; private set; }       // DirectProperty, SetAndRaise on `field`

    private static double CoerceScale(AvaloniaObject sender, double value) => Math.Max(value, 0.01);
}

public static partial class Caption
{
    [GeneratedAttachedProperty]
    public static partial string? GetText(Control host);       // emits TextProperty + SetText
}
```

- Arguments differ per attribute:

  | Argument | Styled | Attached | Direct |
  |---|---|---|---|
  | `AddOwnerFrom = typeof(Base)` (re-own instead of `AddOwner`) | ✓ | ✓ | ✓ |
  | `DefaultBindingMode` | ✓ | ✓ | ✓ |
  | `DefaultValue` (compile-time constant; else `XProperty.OverrideDefaultValue(...)` in a static ctor) | ✓ | ✓ | |
  | `Inherits` (not with `AddOwnerFrom`) | ✓ | ✓ | |
  | `ValidateMethodName` (`static bool M(T)`, not with `AddOwnerFrom`) | ✓ | ✓ | |
  | `CoerceMethodName` (`static T M(AvaloniaObject, T)`) | ✓ | ✓ | |
  | `EnableDataValidation` | ✓ | | ✓ |
  | `UnsetValue` (value after `ClearValue`; the initial value comes from the initializer) | | | ✓ |
- There is **no changed-callback argument**: override `OnPropertyChanged` or use `XProperty.Changed.AddClassHandler`.
- The generator registers through `AvaloniaProperty.Register*` in generated code, and Roslyn's banned-API analyzer
  (RS0030) checks generated code too, while `.editorconfig` sections don't reach generated files. To enforce the
  rule, scan the source (an architecture test or repo scan), not a `BannedSymbols.txt` entry.

### Keep hot bindings simple so they stay typed (12.2)

Compiled bindings are the default since 12.0 (`AvaloniaUseCompiledBindingsByDefault`): give every view and
`DataTemplate` an `x:DataType` and never turn it off. In 12.2 a compiled binding also skips boxing
(`TypedBindingExpression`, automatic, no switch) when **all** hold:

- DataContext source (no `ElementName`, `RelativeSource` or `Source`)
- single-property path: `{Binding Value}`, not `{Binding Sample.Value}`
- no `Converter`, `StringFormat`, `FallbackValue`, `TargetNullValue` or `Delay`
- the source type is assignable to the target property type, which is not `DataContext` and has no data validation

The PR measured about 38% faster TwoWay updates with about 45% fewer allocations. For values that update often
(live readouts, meters), expose a view-model property already in the target type instead of converting or formatting
in XAML. Cold, static bindings can keep their converters.
In code: `CompiledBinding.Create<TIn, TOut>(vm => vm.Value)`, not `new Binding("Value")` (reflection). Create it
once, not per item.

### Continuous drawing goes on the render thread

Signals, traces, meters, anything redrawn every frame: draw in a **custom composition visual**, not in
`Render(DrawingContext)` driven by `InvalidateVisual()` from a timer. The custom visual's handler runs on the render
thread, so a busy UI thread (layout, bindings, GC of view models) does not drop frames, and the UI thread doesn't pay
for drawing.

```csharp
sealed class TraceHandler : CompositionCustomVisualHandler           // render thread
{
    private TraceFrame? _frame;
    public override void OnMessage(object message)                   // data from the UI side
    {
        _frame = (TraceFrame)message;
        RegisterForNextAnimationFrameUpdate();
    }
    public override void OnAnimationFrameUpdate() => Invalidate();   // re-arm only while there is work
    public override void OnRender(ImmediateDrawingContext context) { /* draw _frame; CompositionNow for time */ }
}

// In the control (UI thread):
protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
{
    base.OnAttachedToVisualTree(e);
    Compositor compositor = ElementComposition.GetElementVisual(this)!.Compositor;
    _visual = compositor.CreateCustomVisual(new TraceHandler());
    ElementComposition.SetElementChildVisual(this, _visual);
    _visual.Size = new Vector(Bounds.Width, Bounds.Height);          // keep in sync on resize
}
// New data: _visual.SendHandlerMessage(frame);  (immutable or handed-off buffers, no shared mutable state)
```

- Send immutable snapshots or ownership-transferred buffers; never share a mutable array with the handler.
- Call `RegisterForNextAnimationFrameUpdate()` only while something moves: the idle render loop stops by itself
  (12.0), and a handler that re-registers forever keeps it awake.
- Static or rarely changing content (axes, grids, labels) stays in normal controls or `Render`; 12.1 records render
  data compactly, so an occasional `Render` is cheap.

### Let the render loop sleep (12.0)

The compositor stops ticking when nothing changes. Don't run `DispatcherTimer`s that touch visuals "to keep it
smooth", and don't set `Animation.PlaybackBehavior="Always"` without a reason: the default (`Auto`) pauses style
animations on invisible visuals, so a spinner on a hidden page costs nothing.

### Don't ask for transparency you don't use (12.1)

Opaque windows present without alpha on Windows (the PR measured DWM GPU going from 45% to 15% on an integrated GPU at 4K). Set
`TransparencyLevelHint` only on windows that really are translucent (acrylic, mica, shaped).

### Use the core controls that fit

- **`FlexPanel`** (12.2, `Avalonia.Controls`, core package; child properties on the static class `Flex`: `Grow`,
  `Shrink`, `Basis`, `Order`, `AlignSelf`): wrapping toolbars and chip rows instead of nested `WrapPanel`/`Grid`
  workarounds. Use 12.2.1+ (layout fixes).
- **`TableView`** (12.1, core, read-only, derives from `ListBox`, so it virtualizes and recycles rows and cells):
  read-only tabular lists. Reach for `DataGrid` or `TreeDataGrid` only for editing, grouping or hierarchy.
- **Geometry hit testing** (12.2): lasso and rubber-band selection via
  `visual.GetVisualsAt(geometry, filter)` / `element.InputHitTest(geometry)` (results are `GeometryHitTestResult`
  with an `IntersectionResult`); implement `ICustomHitTest.HitTest(Geometry)` on a control with a custom hit area.
  Don't walk children intersecting bounds yourself: the built-in path uses the compositor's AABB tree (12.1).

### Smaller rules

- `BringIntoView()` before layout is queued until after the next layout pass (12.2): call it directly; delete
  `Dispatcher.Post(() => x.BringIntoView())` workarounds.
- Mutating a `Geometry` or `Drawing` re-renders its users (12.1): no manual `InvalidateVisual` for that.
- `Bitmap` from pixel data no longer copies (12.1): no hand-rolled `WriteableBitmap` copy loops for static images.

## Opt-ins: measure first

Each one has a cost. Turn it on only when a measurement on the target machines shows a gain: frame time, input
latency, memory per window and CPU, compared against the default on the same build.

| Option | Since | What it does / costs | Where |
|---|---|---|---|
| `Win32PlatformOptions.UseCompositionSwapChain = true` | 12.2 | Only when `CompositionMode` resolves to `WinUIComposition` or `DirectComposition` (the defaults; no effect on `RedirectionSurface`). DXGI flip-model swapchain: lower latency, independent flip when fullscreen. Costs two full-size buffers per window and looser sync during interactive resize (WinUI path). `null` = framework decides (off today) | Windows |
| `X11PlatformOptions.UseXShmFramebuffer = true` | 12.2 | MIT-SHM framebuffer transfer for **software rendering only** (32-bit visual). 12.2.1 creates the segments with `shmget(..., IPC_CREAT | 0777)` (`src/Avalonia.X11/XShm/X11ShmImage.cs:37`: any local account can attach and read the window's pixels) and only probes that the extension exists (`X11Info`), so a remote X server is not handled | Linux X11 |
| `UsePartialPresentation = true` on `X11PlatformOptions` (EGL mode only), `WaylandPlatformOptions`, `DrmOutputOptions` | 12.2 | Presents only damaged regions; needs EGL buffer-age / partial-update extensions | Linux |
| `.UsePlatformDetect().UseWaylandWithFallback()` (package `Avalonia.Wayland`) | 12.1 | Native Wayland (scaling, frame callbacks). Experimental, no accessibility yet; `UsePlatformDetect()` alone stays on X11 | Linux |
| `SkiaOptions.UseStencilBuffers = true` | 12.1.2 | Faster clipping on GPU, worse vector anti-aliasing. On by default in 12.1.0, opt-in again since 12.1.2; the 12.1 blog is stale | GPU |
| `CompositionOptions.UseRegionDirtyRectClipping = true` (+ `MaxDirtyRects`) | 12.1 | Clip to many dirty rects. Off by default since 12.1 because on real GPUs it costs more than overdraw; for software rendering / weak GPUs | all |
| `Visual.CacheMode = new BitmapCache()` | older (fixed 12.2.1) | Caches an expensive, static subtree as a bitmap; memory per cached visual | all |
| `X11PlatformOptions.UseRetainedFramebuffer = true` | older | Saves a blit per frame in software rendering; one offscreen bitmap per window | Linux X11 |

Leave `RenderingMode`, `CompositionMode` and `ShouldRenderOnUIThread` at their defaults: the fallbacks are what
keeps the app running on unusual GPUs and remote sessions.

## Automatic (12.0 to 12.2.1): nothing to do

Compositor rework and idle render loop (12.0); render data as an opcode stream, AABB hit-test tree for containers of
32+ children, monitor-rate rendering on Win32 WGL/Vulkan and X11 (12.1); opacity masks without a full-size layer,
Fluent2 resource lookups about 1.8x faster, smaller compiled XAML in Release (12.2); text layout caches and
allocation fixes across 12.0.4 to 12.2.1. Stale workarounds for these (forced redraw timers, manual hit-test caches,
custom text measurement caches) can go.

Sources: [12.2 blog](https://avaloniaui.net/blog/release-12-2), [12.1 blog](https://avaloniaui.net/blog/release-12-1),
[releases](https://github.com/AvaloniaUI/Avalonia/releases), PRs #21797 (generator), #21552 (typed bindings),
#22115 (swapchain), #21625 (XShm), #22501 (partial presentation), #21899 (stencil opt-in), #21553 (dirty rects),
#21768 (geometry hit test), #20873 (idle loop), #20757 (opaque windows).
