# MVVM Patterns

Two source-generator toolkits. **ReactiveUI** is first-class in Avalonia (`ReactiveUI.Avalonia`, `UseReactiveUI(_ => { })`) and wins when you have async/reactive streams (throttling, `WhenAnyValue`, combined validity). **CommunityToolkit.Mvvm** has the least ceremony for plain property/command VMs. Pick one per project; both use source generators, so **VM property/command members are `partial`**.

---

## ReactiveUI

```csharp
using ReactiveUI;
using ReactiveUI.SourceGenerators;

public partial class EditorViewModel : ReactiveObject
{
    [Reactive] public partial string Title { get; set; }

    // Derived (read-only) properties fed from observables — ObservableAsPropertyHelper
    [ObservableAsProperty] public partial bool IsBusy { get; }
    [ObservableAsProperty] public partial bool CanSave { get; }

    public ReactiveCommand<Unit, Unit> Save { get; }

    public EditorViewModel(IDocumentService docs)
    {
        // canExecute drives the button's enabled state
        var canSave = this.WhenAnyValue(x => x.Title, t => !string.IsNullOrWhiteSpace(t));

        Save = ReactiveCommand.CreateFromTask(
            async ct => await docs.SaveAsync(Title, ct),
            canSave);

        // IsBusy tracks command execution; _canSaveHelper feeds [ObservableAsProperty] CanSave
        Save.IsExecuting.ToPropertyEx(this, x => x.IsBusy);
        canSave.ToPropertyEx(this, x => x.CanSave);

        // ReactiveCommand surfaces exceptions on ThrownExceptions — ALWAYS subscribe or they escalate
        Save.ThrownExceptions.Subscribe(ex => this.Log().Error(ex, "Save failed"));
    }
}
```

- `ReactiveCommand.CreateFromTask` — async command; never `async void`.
- `.ThrownExceptions` — a command's async body exceptions land here. **Subscribe** (log/show), else ReactiveUI rethrows on the scheduler.
- `WhenAnyValue` — recompute derived state reactively; combine with `.Throttle(TimeSpan, RxApp.TaskpoolScheduler)` for search boxes.
- Activation: derive lifetime-scoped subscriptions with `WhenActivated(d => { ...; .DisposeWith(d); })` so they tear down when the view detaches.

---

## CommunityToolkit.Mvvm

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

public partial class EditorViewModel(IDocumentService docs) : ObservableObject
{
    // Re-raise SaveCommand.CanExecuteChanged whenever Title changes (CanSave reads Title)
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string Title { get; set; } = "";

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync(CancellationToken ct)   // generates SaveCommand (IAsyncRelayCommand)
        => await docs.SaveAsync(Title, ct);

    private bool CanSave => !string.IsNullOrWhiteSpace(Title);
}
```

- `[ObservableProperty]` on a **partial property** (C# 13+ style) generates change notification.
- `[RelayCommand]` on an async method generates an `IAsyncRelayCommand` that disables itself while running and supports cancellation.
- `[NotifyCanExecuteChangedFor]` / `[NotifyPropertyChangedFor]` keep dependent commands/props in sync.
- Async relay commands **swallow nothing** by default but exceptions in fire-and-forget can be lost — bind `IsRunning`, and prefer `await`ing where you invoke.

---

## Compiled Bindings (ALWAYS in Avalonia)

Reflection bindings fail silently and are slow. Compiled bindings are typed, validated at build, and fast.

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:vm="using:MyApp.ViewModels"
             x:DataType="vm:EditorViewModel"
             x:CompileBindings="True">
  <StackPanel>
    <TextBox Text="{Binding Title}" />
    <Button Content="Save" Command="{Binding SaveCommand}" />
    <!-- or {CompiledBinding Title} explicitly -->
  </StackPanel>
</UserControl>
```

`AvaloniaUseCompiledBindingsByDefault` is `true` by default since Avalonia 12 (keep it explicit; never set it false), so plain `{Binding}` compiles. `x:DataType` is required for the compiler to resolve members. Since 12.2 simple bindings also skip boxing; see [performance.md](performance.md) for the shape that qualifies.

> WPF/WinUI: compiled bindings use `{x:Bind}` (WinUI) or stay on `{Binding}` (WPF has no compiled binding). Same principle: strongly type the DataContext.

---

## View Location (ViewModel-first)

Avalonia's `ViewLocator` maps `FooViewModel` → `FooView` by convention:

```csharp
public class ViewLocator : IDataTemplate
{
    public Control Build(object? data)
    {
        var name = data!.GetType().FullName!.Replace("ViewModel", "View", StringComparison.Ordinal);
        var type = Type.GetType(name);
        return type is not null
            ? (Control)Activator.CreateInstance(type)!
            : new TextBlock { Text = $"Not Found: {name}" };
    }

    public bool Match(object? data) => data is ReactiveObject or ObservableObject;
}
```

Register in `App.axaml` `<Application.DataTemplates>`. For DI-resolved views, replace `Activator.CreateInstance` with a `IServiceProvider` lookup.

---

## Dialogs & Windows (keep VMs UI-free)

Don't `new Window()` in a VM. Inject an interaction service:

```csharp
public interface IDialogService
{
    Task<string?> OpenFileAsync(FilePickerOpenOptions options, CancellationToken ct);
    Task ShowMessageAsync(string title, string message);
}
```

ReactiveUI alternative: `Interaction<TInput, TOutput>` — the VM raises it, the View registers a handler in `WhenActivated`.

---

## Validation

```csharp
// CommunityToolkit: ObservableValidator + DataAnnotations
public partial class SignInViewModel : ObservableValidator
{
    [ObservableProperty]
    [Required, EmailAddress]
    public partial string Email { get; set; } = "";
}
```

- ReactiveUI: use `ReactiveUI.Validation` (`ValidationRule`, `BindValidation`).
- Both surface `INotifyDataErrorInfo`, which Avalonia renders on the control automatically.

---

## MVVM Checklist

- [ ] VM derives from `ReactiveObject` or `ObservableObject` — no manual `INotifyPropertyChanged`
- [ ] Observable members are `partial` (source-gen)
- [ ] Commands are `ReactiveCommand`/`[RelayCommand]`, async ones return `Task`
- [ ] ReactiveUI: `.ThrownExceptions` subscribed
- [ ] Bindings compiled (`x:DataType`)
- [ ] No `Window`/control/`Dispatcher` types referenced from the VM (use services / marshal at the boundary)
- [ ] Subscriptions disposed (`WhenActivated` / `CompositeDisposable`)
