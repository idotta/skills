#if UIDRIVER || SIMULATOR || UIHOTRELOAD
using System.Security.Cryptography;
using System.Text;
#endif

namespace App.Host.Services;

internal sealed record DevInstance(string DataRoot, bool IsSynthetic)
{
    public string DriverPortFile => Path.Combine(DataRoot, ".ui-driver-port");

    public static DevInstance Resolve(string productionRoot, IReadOnlyList<string> args)
    {
        string root = Path.GetFullPath(productionRoot);
#if UIDRIVER || SIMULATOR || UIHOTRELOAD
        string? name = null;
        for (int i = 0; i < args.Count; i++)
        {
            string arg = args[i];
            if (arg.Equals("--instance", StringComparison.OrdinalIgnoreCase))
            {
                if (++i >= args.Count || name is not null)
                {
                    throw new ArgumentException("Provide exactly one --instance name.", nameof(args));
                }
                name = args[i];
            }
            else if (arg.StartsWith("--instance=", StringComparison.OrdinalIgnoreCase))
            {
                if (name is not null)
                {
                    throw new ArgumentException("Duplicate --instance.", nameof(args));
                }
                name = arg["--instance=".Length..];
            }
        }
        name ??= Environment.GetEnvironmentVariable("APP_INSTANCE") ?? "default";
        if (name.Length is 0 or > 32 || !char.IsAsciiLetterOrDigit(name[0]) ||
            !name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
        {
            throw new ArgumentException("Invalid instance name. Use an alphanumeric initial followed by ASCII letters, digits, underscores or hyphens.", nameof(args));
        }

        // Scope synthetic data to this executable location, including when two checkouts use the same instance name.
        string identity = Path.TrimEndingDirectorySeparator(Path.GetFullPath(AppContext.BaseDirectory)) + "|" + root;
        if (OperatingSystem.IsWindows())
        {
            identity = identity.ToUpperInvariant();
        }
        string build = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
        string userRoot = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return new DevInstance(Path.Combine(userRoot, "App.DevProfiles", build, "instance-" + name), true);
#else
        // Refuse a development launch against the production store if the wrong executable was selected.
        foreach (string arg in args)
        {
            if (arg.Equals("--instance", StringComparison.OrdinalIgnoreCase) || arg.StartsWith("--instance=", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("--ui-driver", StringComparison.OrdinalIgnoreCase) || arg.StartsWith("--ui-driver=", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("--agent-driven", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("This build does not support development launch options.", nameof(args));
            }
        }
        return new DevInstance(root, false);
#endif
    }
}
