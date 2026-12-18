#Requires -Version 7.0
param([string]$Targets = $env:TMLTargets, [string]$HjsonDll = $env:HJSON_DLL)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$runtime = 'en-US','zh-Hans','de-DE','es-ES','fr-FR','it-IT','pl-PL','pt-BR','ru-RU'
$pending = 'ja-JP','ko-KR','zh-Hant'

# Use the game's parser. Commented translations do not count as active keys.
if (!$HjsonDll) {
    if (!$Targets) {
        $Targets = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'My Games/Terraria/tModLoader/ModSources/tModLoader.targets'
    }
    if (!(Test-Path -LiteralPath $Targets)) { throw 'Set TMLTargets or HJSON_DLL to run localization checks.' }
    $import = ([xml](Get-Content -LiteralPath $Targets -Raw)).Project.Import |
        Where-Object { $_.Project -like '*tMLMod.targets' } | Select-Object -First 1
    if (!$import) { throw 'Cannot locate the game libraries. Set HJSON_DLL to the tModLoader Hjson.dll path.' }
    $game = Split-Path -Parent $import.Project
    $HjsonDll = (Get-ChildItem -LiteralPath (Join-Path $game 'Libraries/hjson') -Filter Hjson.dll -Recurse -File |
        Sort-Object FullName -Descending | Select-Object -First 1).FullName
}
Add-Type -Path $HjsonDll
function Add-Strings($Object, $Table, [string]$Prefix) {
    foreach ($name in $Object.Keys) {
        $key = "$Prefix$name"
        $value = $Object[$name]
        if ($value -is [System.Collections.IDictionary]) {
            Add-Strings $value $Table "$key."
        } elseif ($value -is [string]) {
            if ($Table.ContainsKey($key)) { throw "Duplicate localization key $key" }
            $Table.Add($key, $value)
        } else {
            throw "Expected a string at $key"
        }
    }
}
function Read-Strings([string]$Path) {
    $document = [Hjson.HjsonValue]::Load($Path)
    $object = ConvertFrom-Json -InputObject $document.ToString() -AsHashtable
    $table = [System.Collections.Generic.Dictionary[string,string]]::new([System.StringComparer]::Ordinal)
    Add-Strings $object $table ''
    return $table
}
function Get-Markers([string]$Text) {
    $tokens = [regex]::Matches($Text, '\{[^{}]*\}|[{}]|\[(?:i(?:/[^:\]]+)?|a|g):[^\]]+\]|\[c/[0-9a-fA-F]{6}:')
    return ($tokens.Value | Sort-Object -CaseSensitive) -join '|'
}
# Shared spellings are reviewed per locale and key. Brand names and
# punctuation-only templates may also legitimately match English.
$shared = @(
    'NPCHappinessDisplay fr-FR HappinessDetails.Potential',
    'VeejaRobotAssistant de-DE UI.TabStatus',
    'VeejaRobotAssistant es-ES Combat.Chips',
    'VeejaRobotAssistant pt-BR Combat.Chips',
    'VeejaRobotAssistant fr-FR Mining.SupplyTorches',
    'VeejaRobotAssistant fr-FR Mining.RouteSection',
    'VeejaRobotAssistant fr-FR Combat.ModeLabel',
    'VeejaRobotAssistant fr-FR Combat.Mode',
    'AutoFishingByVeeja fr-FR Configs.AnglingConfig.Headers.Messages'
)
$issues = [System.Collections.Generic.List[string]]::new()
foreach ($project in Get-ChildItem -LiteralPath "$root/ModSources" -Directory) {
    $id = $project.Name
    $dir = $project.FullName
    $english = Read-Strings "$dir/Localization/en-US_Mods.$id.hjson"
    if (!$english.Count) { throw "No English strings for $id" }
    $before = $issues.Count
    foreach ($culture in ($runtime + $pending)) {
        $folder = if ($culture -in $runtime) { 'Localization' } else { 'docs/localization' }
        $path = "$dir/$folder/${culture}_Mods.$id.hjson"
        if (!(Test-Path -LiteralPath $path -PathType Leaf)) {
            $issues.Add("Missing $id $culture")
            continue
        }
        $strings = Read-Strings $path
        foreach ($key in $english.Keys) {
            $label = "$id $culture $key"
            if (!$strings.ContainsKey($key)) {
                $issues.Add("Missing $label")
            } elseif ($english[$key].Trim() -and !$strings[$key].Trim()) {
                $issues.Add("Empty $label")
            } elseif ((Get-Markers $english[$key]) -cne (Get-Markers $strings[$key])) {
                $issues.Add("Marker mismatch $label")
            } elseif ($culture -ne 'en-US' -and $english[$key] -ceq $strings[$key] -and
                      $english[$key] -cmatch '[a-zA-Z]{3}' -and $label -cnotin $shared -and
                      !($key -like 'Configs.*.DisplayName' -and $english[$key] -clike '* by Veeja')) {
                $issues.Add("Review unchanged English $label")
            }
        }
        foreach ($key in $strings.Keys) {
            if (!$english.ContainsKey($key)) { $issues.Add("Extra $id $culture $key") }
        }
    }
    if ($issues.Count -eq $before) { Write-Output "PASS $id · $($english.Count) keys · $($runtime.Count) runtime + $($pending.Count) pending" }
}
if ($issues.Count) {
    $issues | Select-Object -First 25 | Write-Output
    throw "Localization check failed with $($issues.Count) issues."
}
