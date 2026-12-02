using App.Host.Services; // TODO(app): namespace; the host needs <InternalsVisibleTo Include="App.Host.ViewTests" />
using Xunit;

namespace App.Host.ViewTests; // TODO(app): namespace

public sealed class AgentDrivenSwitchTests
{
    private const string Exe = "App.exe";

    [Theory]
    [InlineData("--agent-driven")]
    [InlineData("--AGENT-DRIVEN")]
    public void Decide_FlagWithDevToolsCompiledIn_IsOn(string flag)
    {
        Assert.True(AgentDrivenSwitch.Decide([Exe, flag], environmentSetting: null, devToolsCompiledIn: true));
    }

    [Fact]
    public void Decide_EnvironmentWithDevToolsCompiledIn_IsOn()
    {
        Assert.True(AgentDrivenSwitch.Decide([Exe], environmentSetting: "1", devToolsCompiledIn: true));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    [InlineData("true")]
    public void Decide_NeitherFlagNorEnvironment_IsOff(string? environmentSetting)
    {
        Assert.False(AgentDrivenSwitch.Decide([Exe, "--dev-tools"], environmentSetting, devToolsCompiledIn: true));
    }

    // A shipped build has no dev tools, so asking for the banner on its command line or environment shows nothing.
    [Fact]
    public void Decide_WithoutDevToolsCompiledIn_IsOffWhateverItIsLaunchedWith()
    {
        Assert.False(AgentDrivenSwitch.Decide([Exe, "--agent-driven"], environmentSetting: "1", devToolsCompiledIn: false));
    }
}
