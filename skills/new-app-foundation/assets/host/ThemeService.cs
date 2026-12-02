using Avalonia;
using Avalonia.Styling;
using Avalonia.Threading;

namespace App.Host.Services;

internal enum AppTheme
{
    System = 0,
    Light = 1,
    Dark = 2,
}

internal interface IThemeService
{
    Task ApplyAsync(AppTheme theme);
}

internal sealed class ThemeService : IThemeService
{
    // Call after framework initialization. Completion means RequestedThemeVariant was set on the UI thread.
    public async Task ApplyAsync(AppTheme theme)
    {
        ThemeVariant target = theme switch
        {
            AppTheme.System => ThemeVariant.Default,
            AppTheme.Light => ThemeVariant.Light,
            AppTheme.Dark => ThemeVariant.Dark,
            _ => throw new ArgumentOutOfRangeException(nameof(theme)),
        };

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            Application app = Application.Current ?? throw new InvalidOperationException("The application must be initialized before applying a theme.");
            if (app.RequestedThemeVariant != target)
            {
                app.RequestedThemeVariant = target;
            }
        });
    }
}
