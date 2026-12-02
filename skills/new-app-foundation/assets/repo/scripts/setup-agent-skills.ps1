#requires -Version 7.2
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$canonical = Join-Path $root '.agents/skills'
$adapter = Join-Path $root '.claude/skills'
if (!(Test-Path -LiteralPath $canonical -PathType Container)) { throw 'Install the canonical skills first.' }
if (!(Get-Item -LiteralPath $adapter -Force -ErrorAction SilentlyContinue)) {
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $adapter))
    $kind = if ($IsWindows) { 'Junction' } else { 'SymbolicLink' }
    [void](New-Item -ItemType $kind -Path $adapter -Target $canonical -ErrorAction Stop)
}
& (Join-Path $PSScriptRoot 'doctor-agent-skills.ps1')
