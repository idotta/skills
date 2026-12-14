# Testing Desktop Apps

Test **ViewModels and services** as plain objects (no UI needed) — this is the payoff of keeping VMs UI-free. Use `Avalonia.Headless` only for view/interaction tests. ALWAYS use xUnit.

## Test project

```bash
dotnet new install xunit.v3.templates   # if missing
dotnet new xunit3
```

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="xunit.v3" />
    <PackageReference Include="NSubstitute" />          <!-- or Moq -->
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" /> <!-- in-memory/local db tests -->
    <PackageReference Include="Microsoft.Reactive.Testing" />           <!-- TestScheduler -->
    <PackageReference Include="ReactiveUI.Testing" />                   <!-- .With(...) / AdvanceByMs -->
    <PackageReference Include="Avalonia.Headless.XUnit" />              <!-- only for view tests -->
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\src\MyApp\MyApp.csproj" />
  </ItemGroup>
</Project>
```

---

## ViewModel tests (the bulk — no UI)

```csharp
public class EditorViewModelTests
{
    [Fact]
    public async Task SaveCommand_persists_and_clears_busy()
    {
        var docs = Substitute.For<IDocumentService>();
        var vm = new EditorViewModel(docs) { Title = "Report" };

        await vm.SaveCommand.ExecuteAsync(null);      // CommunityToolkit IAsyncRelayCommand
        // ReactiveUI: await vm.Save.Execute().FirstAsync();

        await docs.Received(1).SaveAsync("Report", Arg.Any<CancellationToken>());
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public void SaveCommand_disabled_when_title_empty()
    {
        var vm = new EditorViewModel(Substitute.For<IDocumentService>()) { Title = "" };
        Assert.False(((ICommand)vm.SaveCommand).CanExecute(null));
    }
}
```

`INotifyPropertyChanged` assertions: subscribe to `PropertyChanged` and assert the property name fired.

---

## ReactiveUI: deterministic time with TestScheduler

Throttled/timed streams need a virtual clock so tests don't sleep.

```csharp
using ReactiveUI.Testing;      // .With(...) extension
using Microsoft.Reactive.Testing;  // TestScheduler, AdvanceByMs

[Fact]
public void Search_throttles_input() => new TestScheduler().With(scheduler =>
{
    // .With already swaps RxApp.MainThreadScheduler/TaskpoolScheduler for this block.
    var vm = new SearchViewModel(_service);
    vm.Query = "a";
    vm.Query = "ab";
    vm.Query = "abc";

    scheduler.AdvanceByMs(300);          // fire the throttle window
    _service.Received(1).Search("abc");  // only the final value queried
});
```

---

## Service / DB tests

```csharp
[Fact]
public async Task Repo_roundtrips()
{
    var opts = new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlite("Data Source=:memory:").Options;
    await using var db = new AppDbContext(opts);
    await db.Database.OpenConnectionAsync();
    await db.Database.EnsureCreatedAsync();

    var repo = new DocumentRepository(db);
    var id = await repo.AddAsync(new Document("x"));
    Assert.NotNull(await repo.GetAsync(id));
}
```

Prefer SQLite in-memory over the EF InMemory provider — it enforces relational constraints the real DB has.

---

## Headless view tests (only when needed)

For code-behind, converters, or interaction handlers that genuinely need the framework:

```csharp
[AvaloniaFact]
public void Control_renders_bound_text()
{
    var window = new MainWindow { DataContext = new MainViewModel(...) };
    window.Show();
    var tb = window.FindControl<TextBlock>("Title");
    Assert.Equal("Ready", tb!.Text);
}
```

`[AvaloniaFact]`/`[AvaloniaTheory]` run on a headless Avalonia app (no display). Keep these few — most logic belongs in VM tests.

---

## What to test where

| Layer | How |
|-------|-----|
| ViewModel logic, commands, validation | Plain xUnit, mock services |
| Reactive/timed streams | `TestScheduler` |
| Services, repositories | xUnit + SQLite in-memory / fakes |
| Native interop wrappers | Fake/stub the native boundary behind an interface (mirror `FakeBaseStationApi`) |
| Views / converters / interactions | `Avalonia.Headless` (sparingly) |
