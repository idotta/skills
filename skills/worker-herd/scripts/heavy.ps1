# Windows port of heavy.sh: runs a heavy command (build, full test suite, stress) in one of a few shared slots, so
# parallel workers on one machine take turns instead of all running at once.
#
#   heavy.ps1 [-All] [-Deadline 30m] -- <command...>
#
#   (default)   take any one free slot: builds, full test suites, lint, e2e
#   -All        take every slot, so nothing else heavy runs: stress runs, timing-sensitive measurements
#   -Deadline   bound a hang: on expiry, dump the stacks of every .NET process under the command, then kill the tree
#
#   HEAVY_SLOTS  slots on this machine (default 2)
#   HEAVY_DIR    folder for owner files and stack dumps (default ~/.herdr/worktrees/<repo>)
#
# Slots are named mutexes, not file locks: Windows releases a mutex when its owner dies (abandoned), and the handle is
# not inheritable, so MSBuild nodes or VBCSCompiler left behind by the command never keep a slot held.
# heavy.<i>.owner names the current holder (pid, worktree, command) for whoever watches the herd.
# Exit code is the command's; 124 means the deadline killed it.
#
# Call it with & from PowerShell and always put -- before the command, so the command's own switches (-c, --project)
# are never read as this script's parameters.
$ErrorActionPreference = 'Stop'
$All = $false
$Deadline = ''
$i = 0
while ($i -lt $args.Count) {
    if ($args[$i] -eq '-All') { $All = $true; $i++ }
    elseif ($args[$i] -eq '-Deadline') { $Deadline = [string]$args[$i + 1]; $i += 2 }
    elseif ($args[$i] -eq '--') { $i++; break }
    else { break }
}
$Command = @($args | Select-Object -Skip $i)
if (-not $Command -or $Command.Count -eq 0) {
    Write-Error 'usage: heavy.ps1 [-All] [-Deadline 30m] -- <command...>'
    exit 2
}

$common = (git rev-parse --path-format=absolute --git-common-dir 2>$null)
if (-not $common) { Write-Error 'heavy.ps1: not in a git repo'; exit 2 }
$repo = Split-Path (Split-Path $common -Parent) -Leaf
$dir = if ($env:HEAVY_DIR) { $env:HEAVY_DIR } else { Join-Path $HOME ".herdr/worktrees/$repo" }
New-Item -ItemType Directory -Force $dir | Out-Null
# The coordinator can change the slot count for running workers by writing <lock dir>/slots; change it only while no
# slot is held, because callers on two different counts don't exclude each other.
$slotsFile = Join-Path $dir 'slots'
$slots = if ($env:HEAVY_SLOTS) { [int]$env:HEAVY_SLOTS }
         elseif (Test-Path $slotsFile) { [int](Get-Content $slotsFile -TotalCount 1) }
         else { 2 }

function Get-Slot([int]$i, [int]$timeoutMs) {
    $m = [System.Threading.Mutex]::new($false, "Local\heavy-$repo-$i")
    try {
        if ($m.WaitOne($timeoutMs)) { return $m }
    } catch [System.Threading.AbandonedMutexException] {
        return $m
    }
    $m.Dispose()
    return $null
}

# Slots are taken in a fixed order, so two -All callers can't deadlock; a single-slot caller never waits on a second.
$held = [System.Collections.Generic.List[object]]::new()
if ($All) {
    for ($i = 1; $i -le $slots; $i++) { $held.Add(@($i, (Get-Slot $i -1))) }
} else {
    while ($held.Count -eq 0) {
        for ($i = 1; $i -le $slots; $i++) {
            $m = Get-Slot $i 0
            if ($m) { $held.Add(@($i, $m)); break }
        }
        if ($held.Count -eq 0) { Start-Sleep -Seconds 5 }
    }
}

$exe = $Command[0]
$rest = @($Command | Select-Object -Skip 1)
$owner = "pid $PID  $(Get-Date -Format s)  $((Get-Location).Path)  $($Command -join ' ')"
foreach ($h in $held) { Set-Content -Path (Join-Path $dir "heavy.$($h[0]).owner") -Value $owner }

function Get-Tree([int]$root) {
    $all = Get-CimInstance Win32_Process | Select-Object ProcessId, ParentProcessId, Name, CommandLine
    $ids = [System.Collections.Generic.List[int]]::new()
    $ids.Add($root)
    for ($k = 0; $k -lt $ids.Count; $k++) {
        foreach ($p in $all) { if ($p.ParentProcessId -eq $ids[$k] -and -not $ids.Contains([int]$p.ProcessId)) { $ids.Add([int]$p.ProcessId) } }
    }
    return $all | Where-Object { $ids.Contains([int]$_.ProcessId) }
}

$code = 0
try {
    $cpu = (Get-CimInstance Win32_Processor | Measure-Object -Property LoadPercentage -Average).Average
    [Console]::Error.WriteLine("heavy.ps1: running (cpu $cpu%, slot $(($held | ForEach-Object { $_[0] }) -join ',')): $($Command -join ' ')")
    # ProcessStartInfo.ArgumentList quotes each argument; Start-Process would join them with bare spaces.
    $resolved = Get-Command $exe -ErrorAction Stop | Select-Object -First 1
    $psi = [System.Diagnostics.ProcessStartInfo]::new()
    $psi.UseShellExecute = $false
    $psi.WorkingDirectory = (Get-Location).Path
    if ($resolved.CommandType -eq 'ExternalScript') {
        $psi.FileName = (Get-Process -Id $PID).Path
        foreach ($a in @('-NoProfile', '-File', $resolved.Source)) { $psi.ArgumentList.Add($a) }
    } else {
        $psi.FileName = $resolved.Source
    }
    foreach ($a in $rest) { $psi.ArgumentList.Add([string]$a) }
    # Reused MSBuild nodes outlive the command at ~100 MB each; across several worktrees they add up to gigabytes.
    $psi.Environment['MSBUILDDISABLENODEREUSE'] = '1'
    $p = [System.Diagnostics.Process]::Start($psi)
    if (-not $Deadline) {
        $p.WaitForExit()
        $code = $p.ExitCode
    } else {
        $n = [int]($Deadline -replace '[^0-9]', '')
        $ms = switch -Regex ($Deadline) { 'h$' { $n * 3600000 } 's$' { $n * 1000 } default { $n * 60000 } }
        if ($p.WaitForExit($ms)) {
            $code = $p.ExitCode
        } else {
            $out = Join-Path $dir "stacks-$(Get-Date -Format yyyyMMddTHHmmss).txt"
            $lines = [System.Collections.Generic.List[string]]::new()
            $lines.Add("deadline $Deadline passed: $($Command -join ' ')")
            $stack = Get-Command dotnet-stack -ErrorAction SilentlyContinue
            foreach ($t in (Get-Tree $p.Id)) {
                $line = "=== pid $($t.ProcessId) $($t.Name): $("$($t.CommandLine)".Substring(0, [Math]::Min(200, "$($t.CommandLine)".Length)))"
                $lines.Add($line)
                if ($stack -and $t.Name -match '^(dotnet|testhost|Neuroscope)') { $lines.Add((& dotnet-stack report -p $t.ProcessId 2>&1 | Out-String)) }
            }
            Set-Content -Path $out -Value $lines
            & taskkill /T /F /PID $p.Id 2>&1 | Out-Null
            [Console]::Error.WriteLine("heavy.ps1: deadline $Deadline passed; stacks in $out")
            $code = 124
        }
    }
} finally {
    # Holding every slot means no herd build is running, so the compiler servers (VBCSCompiler grows to GBs per SDK)
    # can go before anyone else starts.
    if ($All -and (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        & dotnet build-server shutdown *> $null
    }
    foreach ($h in $held) {
        Remove-Item -Path (Join-Path $dir "heavy.$($h[0]).owner") -ErrorAction SilentlyContinue
        $h[1].ReleaseMutex()
        $h[1].Dispose()
    }
}
exit $code