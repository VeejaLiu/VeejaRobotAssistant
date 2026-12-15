#Requires -Version 7.0
[CmdletBinding(SupportsShouldProcess)]
param(
    [string]$ModSources = (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'My Games/Terraria/tModLoader/ModSources'),
    [string]$Mod,
    [string]$PreviousRoot
)
$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'Use directory symlinks on macOS and Linux.' }
if (!(Test-Path -LiteralPath "$ModSources/tModLoader.targets" -PathType Leaf)) { throw 'Open Develop Mods in tModLoader first.' }
$root = Split-Path -Parent $PSScriptRoot
$rootItem = Get-Item -LiteralPath $root
if ($rootItem.LinkType -eq 'Junction') { $root = $rootItem.Target }
$projects = @(Get-ChildItem -LiteralPath "$root/ModSources" -Directory | Where-Object {
    (!$Mod -or $_.Name -eq $Mod) -and (Test-Path -LiteralPath "$($_.FullName)/build.txt")
})
if (!$projects.Count) { throw "Unknown mod '$Mod'." }
$changes = foreach ($project in $projects) {
    $path = Join-Path $ModSources $project.Name
    $old = Get-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
    if ($old -and $old.LinkType -eq 'Junction' -and $old.Target -eq $project.FullName) {
        Write-Host "Already linked $path"
        continue
    }
    if ($old -and (!$PreviousRoot -or $old.LinkType -ne 'Junction' -or
        $old.Target -ne (Join-Path $PreviousRoot $project.Name))) {
        throw "Refusing to replace $path. Only an explicitly identified previous junction can be switched."
    }
    [pscustomobject]@{ Path=$path; Old=$old.Target; New=$project.FullName }
}
foreach ($change in $changes) {
    if (!$PSCmdlet.ShouldProcess($change.Path, "Link to $($change.New)")) { continue }
    if ($change.Old) {
        $current = Get-Item -LiteralPath $change.Path -Force
        if ($current.LinkType -ne 'Junction' -or $current.Target -ne $change.Old) { throw "Link changed at $($change.Path)" }
        [IO.Directory]::Delete($change.Path, $false)
    }
    try {
        New-Item -ItemType Junction -Path $change.Path -Target $change.New | Out-Null
    } catch {
        if ($change.Old -and !(Test-Path -LiteralPath $change.Path)) {
            New-Item -ItemType Junction -Path $change.Path -Target $change.Old | Out-Null
        }
        throw
    }
    Write-Output "$($change.Path) -> $($change.New)"
}
