#Requires -Version 5.1
# SessionStart hook: TASKS.md'nin Active bolumundeki acik task'lari gruplariyla listeler.
#
# - Gun atamasi, due tarihi ve gunluk task siniri yok; yalnizca hangi task'larin acik oldugu gosterilir.
# - TASKS.md yoksa hata vermeden cikar.
#
# Not: string literalleri bilerek ASCII; PowerShell 5.1 BOM'suz .ps1 dosyalarini
# ANSI varsayar, Turkce karakterler bozulur. Task basliklari TASKS.md'den UTF-8
# okundugu icin onlarda bu sorun yok.

$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch { }

$root = if ($env:CLAUDE_PROJECT_DIR) { $env:CLAUDE_PROJECT_DIR } else { Split-Path (Split-Path $PSScriptRoot) }
$tasksPath = Join-Path $root 'TASKS.md'
if (-not (Test-Path -LiteralPath $tasksPath)) { exit 0 }

# --- TASKS.md > "## Active" bolumu, "###" gruplariyla ---
$inActive = $false
$current = $null
$groups = [ordered]@{}
foreach ($line in (Get-Content -LiteralPath $tasksPath -Encoding UTF8)) {
    if ($line -match '^##\s+') {
        $inActive = ($line -match '^##\s+Active\s*$')
        $current = $null
        continue
    }
    if (-not $inActive) { continue }

    if ($line -match '^###\s+(.+)$') {
        $current = ($Matches[1] -split ' \(')[0].Trim()
        $groups[$current] = New-Object System.Collections.Generic.List[string]
        continue
    }
    if ($null -eq $current) { continue }
    if ($line -notmatch '^\s*-\s*\[\s*\]\s*(\S.*)$') { continue }

    $body = $Matches[1]
    $title = if ($body -match '\*\*(.+?)\*\*') { $Matches[1] } else { ($body -split ' - ')[0].Trim() }
    $cat = if ($body -match '(#(?:art|test|level|code))\b') { " $($Matches[1])" } else { '' }
    $groups[$current].Add("  - $title$cat")
}

# --- Cikti ---
$total = 0
foreach ($g in $groups.Values) { $total += $g.Count }

$out = New-Object System.Collections.Generic.List[string]
$out.Add("== RockTheGame Active tasklar ($total acik) ==")
foreach ($name in $groups.Keys) {
    $items = $groups[$name]
    if ($items.Count -eq 0) { continue }
    $out.Add("$name ($($items.Count)):")
    foreach ($item in $items) { $out.Add($item) }
}

$out -join "`n"
exit 0
