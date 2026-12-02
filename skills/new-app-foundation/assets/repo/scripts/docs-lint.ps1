#requires -Version 7.2
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$problems = [Collections.Generic.List[string]]::new()
$agents = Join-Path $root 'AGENTS.md'
$skills = Join-Path $root '.agents/skills'
$dirs = if (Test-Path $skills) { @(Get-ChildItem $skills -Directory | ForEach-Object Name) }
$listed = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
$inSkills = $false
foreach ($line in [IO.File]::ReadLines($agents)) {
    if ($line -match '^##\s') { $inSkills = $line.Trim() -eq '## Skills' }
    if ($inSkills -and $line -match '^\|\s*`([^`]+)`\s*\|') {
        if (!$listed.Add($Matches[1])) { $problems.Add("Duplicate skill $($Matches[1])") }
    }
}
foreach ($name in $dirs) {
    if (!$listed.Contains($name)) { $problems.Add("Missing Skills row for $name") }
}
foreach ($name in $listed) {
    if ($name -cnotin $dirs -or !(Test-Path -LiteralPath (Join-Path $skills "$name/SKILL.md") -PathType Leaf)) {
        $problems.Add("Missing skill $name")
    }
}

# Router links resolve relative to the document. Backticked file paths can also be rooted at the repo.
$routes = @($agents)
if (Test-Path $skills) { $routes += @(Get-ChildItem $skills -Recurse -Filter SKILL.md -File | ForEach-Object FullName) }
foreach ($route in $routes) {
    $fence = ''
    foreach ($line in [IO.File]::ReadLines($route)) {
        if ($line -match '^\s*(`{3,}|~{3,})') {
            if (!$fence) { $fence = $Matches[1] }
            elseif ($Matches[1].StartsWith($fence)) { $fence = '' }
            continue
        }
        if ($fence) { continue }
        foreach ($link in [regex]::Matches($line, '\]\((?:<([^>]+)>|([^)\s]+))\)')) {
            $target = ($link.Groups[1].Value + $link.Groups[2].Value).Split('#')[0]
            if (!$target -or $target -match '^[a-z][a-z0-9+.-]*:') { continue }
            if (!(Test-Path -LiteralPath (Join-Path (Split-Path $route) $target))) { $problems.Add("$route points to missing $target") }
        }
        foreach ($code in [regex]::Matches($line, '`([\w.-]+(?:[\\/][\w.-]+)+\.[\w]+)`')) {
            $path = $code.Groups[1].Value
            if (!(Test-Path -LiteralPath (Join-Path $root $path)) -and !(Test-Path -LiteralPath (Join-Path (Split-Path $route) $path))) {
                $problems.Add("$route names missing $path")
            }
        }
    }
}

$records = @{}
$decisionRoot = Join-Path $root 'docs/decisions'
if (Test-Path $decisionRoot) {
    foreach ($file in Get-ChildItem $decisionRoot -File -Filter '*.md') {
        if ($file.Name -match '^(\d{4})-') { $records[$Matches[1]] = $true }
    }
}
$tracked = git -C $root ls-files
if ($LASTEXITCODE -ne 0) { throw 'Cannot enumerate tracked files for decision references.' }
foreach ($path in $tracked) {
    if ([IO.Path]::GetExtension($path) -notin @('.md','.cs','.axaml','.ps1','.yml','.yaml','.props','.targets','.csproj','.txt','.json','.mjs')) { continue }
    $full = Join-Path $root $path
    if (!(Test-Path -LiteralPath $full -PathType Leaf)) { continue }
    foreach ($match in [regex]::Matches([IO.File]::ReadAllText($full), '(?:ADR-|docs/decisions/)(\d{4})')) {
        $id = $match.Groups[1].Value
        if ($id -ne '0000' -and !$records.ContainsKey($id)) { $problems.Add("$path references missing decision $id") }
    }
}

# If the optional driver skill is installed, its help block comes directly from the driver.
$uiSkill = Join-Path $skills 'app-ui-driver/SKILL.md'
if (Test-Path -LiteralPath $uiSkill) {
    $help = & node (Join-Path $root 'scripts/ui/cdp.mjs') --help
    if ($LASTEXITCODE -ne 0) { throw 'Driver help failed.' }
    $text = [IO.File]::ReadAllText($uiSkill).Replace("`r`n", "`n")
    $block = [regex]::Match($text, '(?s)<!-- driver-help -->\s*`{3}text\n(.*?)\n`{3}\s*<!-- /driver-help -->')
    if (!$block.Success -or $block.Groups[1].Value -cne ($help -join "`n")) { $problems.Add('Regenerate driver-help from cdp.mjs --help.') }
}
if ($problems.Count) { throw ($problems -join [Environment]::NewLine) }
Write-Host 'Documentation routing verified.'
