#requires -Version 5.1
[CmdletBinding()]
param (
    [Parameter(Mandatory)][string]$InstalledExe,
    [Parameter(Mandatory)][string]$ActionId,
    [Parameter(Mandatory)][string]$ResultId,
    [ValidateRange(1, 120)][int]$TimeoutSeconds = 20
)

$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSEdition -ne 'Desktop') { throw 'Use Windows PowerShell 5.1 in an interactive test desktop.' }
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
$exe = Get-Item -LiteralPath $InstalledExe -ErrorAction Stop
$start = New-Object Diagnostics.ProcessStartInfo
$start.FileName = $exe.FullName
$start.WorkingDirectory = $exe.DirectoryName
$start.UseShellExecute = $false
$process = [Diagnostics.Process]::Start($start)

function Find-VisibleElement([string]$AutomationId) {
    if ($process.HasExited) { throw "App exited with code $($process.ExitCode)." }
    $processCondition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ProcessIdProperty, $process.Id)
    $idCondition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::AutomationIdProperty, $AutomationId)
    $desktop = [System.Windows.Automation.AutomationElement]::RootElement
    $windows = $desktop.FindAll([System.Windows.Automation.TreeScope]::Children, $processCondition)
    $matches = foreach ($window in $windows) {
        foreach ($element in $window.FindAll([System.Windows.Automation.TreeScope]::Descendants, $idCondition)) {
            if (!$element.Current.IsOffscreen) { $element }
        }
    }
    if (@($matches | Where-Object { $_ }).Count -gt 1) { throw "Ambiguous automation ID $AutomationId." }
    return $matches
}

function Wait-VisibleElement([string]$AutomationId) {
    $clock = [Diagnostics.Stopwatch]::StartNew()
    do {
        $element = Find-VisibleElement $AutomationId
        if ($null -ne $element) { return $element }
        Start-Sleep -Milliseconds 150
    } while ($clock.Elapsed.TotalSeconds -lt $TimeoutSeconds)
    throw "Timed out waiting for $AutomationId."
}

try {
    $button = Wait-VisibleElement $ActionId
    if (Find-VisibleElement $ResultId) { throw "The expected result is already visible before the action." }
    if (!$button.Current.IsEnabled) { throw 'The selected action is disabled.' }
    $pattern = $button.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
    $pattern.Invoke()
    [void](Wait-VisibleElement $ResultId)
    Write-Output "Observed $ResultId after invoking $ActionId in $($exe.FullName)."
} finally {
    try {
        if (!$process.HasExited) {
            [void]$process.CloseMainWindow()
            if (!$process.WaitForExit($TimeoutSeconds * 1000)) { throw 'Application did not close cleanly.' }
        }
    } finally {
        $process.Dispose()
    }
}
