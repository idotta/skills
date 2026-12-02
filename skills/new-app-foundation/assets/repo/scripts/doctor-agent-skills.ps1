#requires -Version 7.2
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$canonical = Join-Path $root '.agents/skills'
$adapter = Join-Path $root '.claude/skills'
$item = Get-Item -LiteralPath $adapter -Force -ErrorAction Stop
if (!$item.LinkType) { throw "$adapter must link to the canonical skills directory." }
$actual = $item.ResolveLinkTarget($true)
$comparison = if ($IsWindows) { [StringComparison]::OrdinalIgnoreCase } else { [StringComparison]::Ordinal }
if (!$actual.Exists -or ![string]::Equals($actual.FullName, [IO.Path]::GetFullPath($canonical), $comparison)) {
    throw "$adapter points to a different directory."
}
Write-Output 'Agent skill link OK.'
