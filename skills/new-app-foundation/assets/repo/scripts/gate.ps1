#requires -Version 7.2
param(
    [string]$Solution = 'App.slnx',
    [string]$HostProject = 'src/App.Host/App.Host.csproj',
    [string]$Catalog = 'src/App.Host/Localization/Strings.json',
    [string[]]$Locales = @('es', 'qps-ploc'),
    [string]$OutputRoot = 'artifacts/gate',
    [ValidateSet('catalog', 'build-dev', 'build-qa', 'test', 'format', 'docs-lint')]
    [string[]]$Skip = @()
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
if ($env:CI -eq 'true' -and $Skip.Count -gt 0) {
    throw 'CI requires a full gate.'
}

function Invoke-Checked([string]$Tool, [string[]]$Arguments) {
    & $Tool @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Tool $($Arguments -join ' ') failed with exit $LASTEXITCODE."
    }
}

# dotnet format reads MSBuild properties from the environment. Keep restore, build and
# consumers on exactly the same property set, including configuration and output location.
function Select-Profile([string]$Name, [string]$Config, [string]$Driver, [string]$Reload,
                        [string]$Sim, [string]$Channel) {
    $env:ArtifactsPath = Join-Path $gateRoot $Name
    $env:Configuration = $Config
    $env:UiDriver = $Driver
    $env:UiHotReload = $Reload
    $env:Simulator = $Sim
    $env:PublishChannel = $Channel
}

function Build-Profile([string]$Project) {
    Write-Host "Building $Project ($env:Configuration) in $env:ArtifactsPath"
    Invoke-Checked dotnet @('restore', $Project)
    Invoke-Checked dotnet @('build', $Project, '-c', $env:Configuration, '--no-restore')
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$gateRoot = [IO.Path]::GetFullPath($OutputRoot, $repoRoot)
$previous = @{}
foreach ($key in @('Configuration', 'ArtifactsPath', 'UiDriver', 'UiHotReload', 'Simulator', 'PublishChannel', 'APP_SOURCE_ROOT')) {
    $previous[$key] = [Environment]::GetEnvironmentVariable($key)
}
$gateLock = $null
Push-Location $repoRoot
try {
    $env:APP_SOURCE_ROOT = $repoRoot
    [void][IO.Directory]::CreateDirectory($gateRoot)
    # File sharing covers all participating processes that open this output root.
    $gateLock = [IO.File]::Open((Join-Path $gateRoot '.gate.lock'), 'OpenOrCreate', 'ReadWrite', 'None')
    Invoke-Checked dotnet @('--version')
    if ('catalog' -notin $Skip) {
        Invoke-Checked node (@('scripts/check-catalogs.mjs', $Catalog) + $Locales)
    }
    if ('build-dev' -notin $Skip) {
        Select-Profile dev Debug true true true QA
        Build-Profile $HostProject
    }
    if ('build-qa' -notin $Skip) {
        Select-Profile qa Release true false true QA
        Build-Profile $HostProject
    }
    Select-Profile ship Release false false false Production
    Build-Profile $Solution
    if ('test' -notin $Skip) {
        $testArgs = @('test', '--solution', $Solution, '-c', 'Release', '--no-build',
            '--hangdump', '--hangdump-timeout', '15m', '--crashdump',
            '--results-directory', (Join-Path $gateRoot 'TestResults'))
        if ($env:GITHUB_ACTIONS -eq 'true') {
            $testArgs += '--report-gh'
        }
        Invoke-Checked dotnet $testArgs
    }
    if ('format' -notin $Skip) {
        Select-Profile format Debug false false false Production
        Invoke-Checked dotnet @('restore', $Solution)
        foreach ($kind in @('whitespace', 'style')) {
            Invoke-Checked dotnet @('format', $kind, $Solution, '--no-restore', '--verify-no-changes')
        }
    }
    if ('docs-lint' -notin $Skip) {
        # Run as a child so an explicit exit in the lint script cannot close this shell.
        Invoke-Checked pwsh @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'docs-lint.ps1'))
    }
    if ($Skip.Count -gt 0) {
        Write-Host "PARTIAL. Skipped $($Skip -join ', ')."
    } else {
        Write-Host 'GATE PASSED.'
    }
}
finally {
    if ($null -ne $gateLock) {
        $gateLock.Dispose()
    }
    foreach ($key in $previous.Keys) {
        if ($null -eq $previous[$key]) {
            Remove-Item -LiteralPath "Env:$key" -ErrorAction SilentlyContinue
        } else {
            [Environment]::SetEnvironmentVariable($key, $previous[$key])
        }
    }
    Pop-Location
}
