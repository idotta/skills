using Avalonia.Controls;

namespace App.Host.Services;

internal static class AgentDrivenSwitch
{
#if UIDRIVER
    private const bool DevToolsCompiledIn = true;
#else
    private const bool DevToolsCompiledIn = false;
#endif

    private const string CommandLineFlag = "--agent-driven";

    private const string EnvironmentVariable = "APP_AGENT_DRIVEN";

    public static bool IsOn { get; } = Decide(
        Environment.GetCommandLineArgs(), Environment.GetEnvironmentVariable(EnvironmentVariable), DevToolsCompiledIn);

    // Apply after setting the normal window title. Hosts with dynamic titles should use IsOn in their title binding.
    public static void ApplyTo(Window window, string label)
    {
        if (IsOn)
        {
            window.Title = $"[{label}] {window.Title}";
        }
    }

    internal static bool Decide(IReadOnlyList<string> args, string? environmentSetting, bool devToolsCompiledIn)
    {
        if (!devToolsCompiledIn)
        {
            return false;
        }
        if (args.Contains(CommandLineFlag, StringComparer.OrdinalIgnoreCase))
        {
            return true;
        }
        return environmentSetting == "1";
    }
}
