# C# 14 Language Features

## MANDATORY: Use C# 14 Syntax for New Code

**When writing new code, ALWAYS use C# 14 syntax. Do not fall back to older patterns.** These are language features — identical whether the app is desktop or web.

---

## Extension Members (ALWAYS Use Extension Blocks)

C# 14 supports extension properties, operators, and static members via extension blocks:

❌ **WRONG** (Traditional):
```csharp
public static class EnumerableExtensions
{
    public static bool IsEmpty<T>(this IEnumerable<T> source) => !source.Any();
}
```

✅ **CORRECT** (C# 14 Extension Block):
```csharp
public static class EnumerableExtensions
{
    extension<T>(IEnumerable<T> source)
    {
        public bool IsEmpty => !source.Any();                       // property
        public T this[int index] => source.Skip(index).First();    // indexer
        public IEnumerable<T> Filter(Func<T, bool> p) => source.Where(p);
    }

    extension<T>(IEnumerable<T>)   // static members: no parameter name
    {
        public static IEnumerable<T> Empty => Enumerable.Empty<T>();
    }
}
```

**Why:** enables extension **properties**, **indexers**, and **static** members. Requires `<LangVersion>14</LangVersion>`.

Desktop use: extension properties are handy for value converters, `Dispatcher` helpers, and control extensions kept out of code-behind.

---

## The `field` Keyword (ALWAYS Use for Property Validation)

❌ **WRONG** (manual backing field):
```csharp
private string _name = "";
public string Name
{
    get => _name;
    set => _name = value?.Trim() ?? throw new ArgumentNullException();
}
```

✅ **CORRECT** (C# 14 `field`):
```csharp
public string Name
{
    get => field;
    set => field = value?.Trim() ?? throw new ArgumentNullException();
}
```

> Note: in an MVVM VM, change-notification is usually generated (`[ObservableProperty]` / `[Reactive]`). Use `field` for hand-written properties that need validation/transformation without notification, or in plain models/entities.

---

## Null-Conditional Assignment (ALWAYS Use)

❌ **WRONG**:
```csharp
if (customer != null) { customer.LastVisit = DateTime.UtcNow; }
```

✅ **CORRECT** (C# 14):
```csharp
customer?.LastVisit = DateTime.UtcNow;   // always UtcNow, not Now
list?[0] = newValue;
customer?.Points += 100;
```

---

## Other C# 14 Features

| Feature | Example | Desktop use case |
|---------|---------|------------------|
| `nameof` unbound generics | `nameof(List<>)` → `"List"` | Logging, DependencyProperty names |
| Lambda parameter modifiers | `(ref int x) => x++` | High-perf signal/buffer processing |
| Partial constructors/events | Split across files | Works with source-generated VMs |
| First-class Span support | Implicit `Span`↔`T[]` | Native interop, sample buffers |

### Span support (relevant to interop & signal buffers)

```csharp
Span<int> span = stackalloc int[10];
span.Sort((a, b) => a.CompareTo(b));            // Comparison<int> takes by value
ReadOnlySpan<float> samples = buffer.AsSpan();  // no copy; feed to DSP/plot
```

### Lambda parameter modifiers (C# 14)

Modifiers (`ref`/`in`/`out`/`scoped`) on lambda params — no explicit types needed — when the target delegate declares them:

```csharp
delegate void SampleTransform(ref float x);
SampleTransform gain = (ref float x) => x *= 2f;   // binds because the delegate has `ref`
```
Note: `Comparison<T>` is by-value, so a `ref` lambda cannot bind to it (above).

## Project Configuration (Desktop)

```xml
<!-- Avalonia (cross-platform) -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0</TargetFramework>     <!-- cross-platform -->
    <LangVersion>14</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <AvaloniaUseCompiledBindingsByDefault>true</AvaloniaUseCompiledBindingsByDefault>
  </PropertyGroup>
</Project>

<!-- WPF / WinUI (Windows-only): TargetFramework net10.0-windows10.0.19041.0 + <UseWPF>true</UseWPF> -->
```
