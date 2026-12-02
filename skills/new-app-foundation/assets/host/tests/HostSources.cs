namespace App.Host.ViewTests;

internal static class HostSources
{
    private static readonly string HostProjectFromRoot = Path.Combine("src", "App.Host", "App.Host.csproj");

    public static string ProjectDirectory()
    {
        string? sourceRoot = Environment.GetEnvironmentVariable("APP_SOURCE_ROOT");
        if (!string.IsNullOrWhiteSpace(sourceRoot))
        {
            if (!Path.IsPathFullyQualified(sourceRoot))
            {
                throw new DirectoryNotFoundException("APP_SOURCE_ROOT must be an absolute repository path.");
            }

            string project = Path.Combine(sourceRoot, HostProjectFromRoot);
            if (!File.Exists(project))
            {
                throw new DirectoryNotFoundException($"APP_SOURCE_ROOT does not contain '{HostProjectFromRoot}'.");
            }

            return Path.GetDirectoryName(project)!;
        }

        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            string project = Path.Combine(directory.FullName, HostProjectFromRoot);
            if (File.Exists(project))
            {
                return Path.GetDirectoryName(project)!;
            }
        }
        throw new DirectoryNotFoundException(
            $"Set APP_SOURCE_ROOT or place test outputs below a checkout containing '{HostProjectFromRoot}'.");
    }
}
