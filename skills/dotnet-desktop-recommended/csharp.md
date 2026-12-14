# C# 14+ Language Features (C# 15 on .NET 11)

## MANDATORY: Use C# 14 and C# 15 Syntax for New Code

**When writing new code, ALWAYS use C# 14 and C# 15 syntax. Do not fall back to older patterns.** C# 15 is the default language version for `net11.0` (SDK 11.0.100); each feature below names the version it arrived in. These are language features — identical whether the app is desktop or web.

---

## Extension Members (ALWAYS Use Extension Blocks)

Extension blocks (C# 14) hold extension properties, operators and static members; C# 15 adds extension indexers:

❌ **WRONG** (Traditional):
```csharp
public static class EnumerableExtensions
{
    public static bool IsEmpty<T>(this IEnumerable<T> source) => !source.Any();
}
```

✅ **CORRECT** (extension block):
```csharp
public static class EnumerableExtensions
{
    extension<T>(IEnumerable<T> source)
    {
        public bool IsEmpty => !source.Any();                       // property
        public T this[int index] => source.Skip(index).First();    // indexer (C# 15)
        public IEnumerable<T> Filter(Func<T, bool> p) => source.Where(p);
    }

    extension<T>(IEnumerable<T>)   // static members: no parameter name
    {
        public static IEnumerable<T> Empty => Enumerable.Empty<T>();
    }
}
```

**Why:** enables extension **properties**, **static** members (C# 14) and **indexers** (C# 15; the block needs a named receiver). C# 14 or later; indexers need C# 15.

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

✅ **CORRECT** (`field`, C# 14):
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

✅ **CORRECT** (null-conditional assignment, C# 14):
```csharp
customer?.LastVisit = DateTime.UtcNow;   // always UtcNow, not Now
list?[0] = newValue;
customer?.Points += 100;
```

---

## C# 15 Features

Released in C# 15 (default for `net11.0`, no `LangVersion` needed). Source: [What's new in C# 15](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15).

### Union types: closed sets of alternatives (ALWAYS for "one of these" values)

```csharp
public record class Idle;
public record class Recording(DateTimeOffset Since);
public record class Faulted(string Code);
public union DeviceState(Idle, Recording, Faulted);   // implicit conversion from each case

string label = state switch                           // exhaustive: no default arm
{
    Idle => "Idle",
    Recording r => $"Recording since {r.Since:t}",
    Faulted f => f.Code,
};
```

Use instead of a base class with a `Kind` enum or an `object` that callers type-test. Adding a case breaks every
non-exhaustive `switch` at compile time.

### Closed hierarchies: `closed` base class

```csharp
public closed record class Command;          // derivable only inside this assembly; implicitly abstract
public record class Start : Command;
public record class Stop(string Reason) : Command;
```

Same exhaustiveness as unions when the cases share a base and behaviour. Not transitive: mark intermediate classes
`closed` too.

### Collection expression arguments: `with(...)`

```csharp
List<Sample> buffer = [with(capacity: expected), .. first];
HashSet<string> keys = [with(StringComparer.OrdinalIgnoreCase), .. names];
```

Use instead of `new List<T>(capacity)` followed by `AddRange`, or a separate comparer constructor call.

### Labeled `break` / `continue`

```csharp
rows: for (int row = 0; row < grid.Height; row++)
{
    for (int col = 0; col < grid.Width; col++)
    {
        if (grid[row, col].IsBlocked) { continue rows; }
        if (grid[row, col].IsGoal) { break rows; }
    }
}
```

Use instead of a flag checked at every level or a `goto` (IDE0410 flags both).

### Also in C# 15

- Extension indexers (above).
- Non-virtual static interface members compile on runtimes without default-interface support: only matters for
  libraries that multi-target older runtimes.
- **Memory safety rules are preview** (`<LangVersion>preview</LangVersion>`): don't use them in shipping code.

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
    <TargetFramework>net11.0</TargetFramework>     <!-- cross-platform; C# 15 is its default language version -->
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <AvaloniaUseCompiledBindingsByDefault>true</AvaloniaUseCompiledBindingsByDefault>
  </PropertyGroup>
</Project>

<!-- WPF / WinUI (Windows-only): TargetFramework net11.0-windows10.0.19041.0 + <UseWPF>true</UseWPF> -->
```
