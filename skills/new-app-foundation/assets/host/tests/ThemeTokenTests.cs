using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using System.Text.RegularExpressions;
using Xunit;

namespace App.Host.ViewTests; // TODO(app): namespace

/// <summary>
/// The token rules as tests: Light and Dark define the same semantic keys with the same types, the listed
/// text/background pairs meet WCAG AA in both themes, and no view writes a hex color outside Styles/.
/// </summary>
public sealed class ThemeTokenTests
{
    private const string ThemeUri = "avares://App.Host/Styles/Theme.axaml"; // TODO(app): assembly name

    private const double BodyTextContrast = 4.5;

    // Each pair describes an actual use. Opaque focus boundaries and body text have different needs.
    private static readonly (string Foreground, string Background, double Minimum)[] ContrastPairs =
    [
        ("TextPrimaryBrush", "BackgroundBrush", BodyTextContrast),
        ("TextPrimaryBrush", "SurfaceCardBrush", BodyTextContrast),
        ("TextPrimaryBrush", "SurfaceSunkenBrush", BodyTextContrast),
        ("TextPrimaryBrush", "SurfaceActiveBrush", BodyTextContrast),
        ("TextSecondaryBrush", "BackgroundBrush", BodyTextContrast),
        ("TextSecondaryBrush", "SurfaceCardBrush", BodyTextContrast),
        ("TextMutedBrush", "SurfaceCardBrush", BodyTextContrast),
        ("OnPrimaryBrush", "PrimaryBrush", BodyTextContrast),
        ("OnAccentBrush", "AccentBrush", BodyTextContrast),
        ("SuccessBrush", "SuccessBgBrush", BodyTextContrast),
        ("WarningBrush", "WarningBgBrush", BodyTextContrast),
        ("ErrorBrush", "ErrorBgBrush", BodyTextContrast),
        ("InfoBrush", "InfoBgBrush", BodyTextContrast),
        ("TextPrimaryBrush", "SurfaceHoverBrush", BodyTextContrast),
        ("FocusRingBrush", "SurfaceCardBrush", 3.0),
    ];

    // Paths relative to the host project, with the reason they may hold a literal color.
    private static readonly string[] HexAllowedFiles =
    [
        // TODO(app): e.g. "Features/About/BrandMark.axaml" (the logo's fixed brand colors).
    ];

    private static readonly Regex HexColor = new(@"[""'\s=>]#(?:[0-9A-Fa-f]{3,4}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})\b", RegexOptions.Compiled);

    private static readonly ThemeVariant[] Variants = [ThemeVariant.Light, ThemeVariant.Dark];

    [AvaloniaFact]
    public void LightAndDark_DefineTheSameKeys_WithTheSameTypes()
    {
        ResourceDictionary theme = LoadTheme();
        HashSet<string> light = Keys(theme, ThemeVariant.Light);
        HashSet<string> dark = Keys(theme, ThemeVariant.Dark);

        // An empty dictionary would make the parity below vacuous.
        Assert.NotEmpty(light);
        Assert.True(light.SetEquals(dark),
            $"Only in Light: {string.Join(", ", light.Except(dark))}. Only in Dark: {string.Join(", ", dark.Except(light))}.");

        List<string> mismatches = [];
        foreach (string key in light)
        {
            Type? lightType = Resolve(theme, key, ThemeVariant.Light)?.GetType();
            Type? darkType = Resolve(theme, key, ThemeVariant.Dark)?.GetType();
            if (lightType is null || lightType != darkType)
            {
                mismatches.Add($"{key}: Light {lightType?.Name ?? "null"}, Dark {darkType?.Name ?? "null"}");
            }
        }
        Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
    }

    [AvaloniaFact]
    public void DeclaredRoles_MeetTheirContrastThreshold_InBothThemes()
    {
        ResourceDictionary theme = LoadTheme();
        List<string> failures = [];
        foreach (ThemeVariant variant in Variants)
        {
            foreach ((string foreground, string background, double minimum) in ContrastPairs)
            {
                Color fore = SolidColor(theme, foreground, variant);
                Color back = SolidColor(theme, background, variant);
                double ratio = ContrastRatio(fore, back);
                if (ratio < minimum)
                {
                    failures.Add($"{variant}: {foreground} on {background} is {ratio:F2}:1, needs {minimum}:1");
                }
            }
        }
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Fact]
    public void NoHexColor_InXamlOutsideStyles()
    {
        string host = HostSources.ProjectDirectory();
        string styles = Path.Combine(host, "Styles") + Path.DirectorySeparatorChar;
        string[] files = Directory.GetFiles(host, "*.axaml", SearchOption.AllDirectories);

        // A locator that found the wrong folder would make the scan vacuous.
        Assert.NotEmpty(files);

        List<string> offenders = [];
        foreach (string file in files)
        {
            string relative = Path.GetRelativePath(host, file).Replace('\\', '/');
            if (file.StartsWith(styles, StringComparison.OrdinalIgnoreCase) || HexAllowedFiles.Contains(relative))
            {
                continue;
            }

            string[] lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                if (HexColor.IsMatch(lines[i]))
                {
                    offenders.Add($"{relative}:{i + 1} {lines[i].Trim()}");
                }
            }
        }

        Assert.True(offenders.Count == 0,
            $"Hex colors outside Styles/ - use a semantic key from Theme.axaml:{Environment.NewLine}{string.Join(Environment.NewLine, offenders)}");
    }

    private static ResourceDictionary LoadTheme()
    {
        return (ResourceDictionary)AvaloniaXamlLoader.Load(new Uri(ThemeUri));
    }

    private static HashSet<string> Keys(ResourceDictionary theme, ThemeVariant variant)
    {
        ResourceDictionary variantDictionary = (ResourceDictionary)theme.ThemeDictionaries[variant];
        HashSet<string> keys = [];
        foreach (object key in variantDictionary.Keys)
        {
            keys.Add((string)key);
        }
        return keys;
    }

    private static object? Resolve(ResourceDictionary theme, string key, ThemeVariant variant)
    {
        return theme.TryGetResource(key, variant, out object? value) ? value : null;
    }

    private static Color SolidColor(ResourceDictionary theme, string key, ThemeVariant variant)
    {
        object? value = Resolve(theme, key, variant);
        Assert.True(value is ISolidColorBrush, $"{key} in {variant} is {value?.GetType().Name ?? "missing"}, not a solid brush.");
        Color color = ((ISolidColorBrush)value!).Color;
        Assert.Equal(byte.MaxValue, color.A);
        return color;
    }

    // WCAG 2.x relative luminance and contrast ratio; alpha is ignored, so pairs must be opaque.
    private static double ContrastRatio(Color a, Color b)
    {
        double la = RelativeLuminance(a);
        double lb = RelativeLuminance(b);
        double lighter = Math.Max(la, lb);
        double darker = Math.Min(la, lb);
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double RelativeLuminance(Color color)
    {
        return (0.2126 * Linear(color.R)) + (0.7152 * Linear(color.G)) + (0.0722 * Linear(color.B));
    }

    private static double Linear(byte channel)
    {
        double c = channel / 255.0;
        return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }
}
