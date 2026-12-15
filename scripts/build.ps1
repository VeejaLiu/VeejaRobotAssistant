#Requires -Version 7.0
param([string]$Mod, [string]$Targets = $env:TMLTargets)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root 'ModSources'
if (!$Targets) {
    $Targets = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'My Games/Terraria/tModLoader/ModSources/tModLoader.targets'
}
if (!(Test-Path -LiteralPath $Targets -PathType Leaf)) {
    throw 'Use -Targets with the full path of the tModLoader-generated tModLoader.targets.'
}
$Targets = (Resolve-Path -LiteralPath $Targets).Path
if ($Targets -eq (Join-Path $source 'tModLoader.targets')) { throw 'Select the game-generated targets outside this repository.' }
$projects = @(Get-ChildItem -LiteralPath $source -Directory | Where-Object {
    (Test-Path -LiteralPath (Join-Path $_.FullName 'build.txt')) -and (!$Mod -or $_.Name -eq $Mod)
})
if (!$projects.Count) { throw "No project found for '$Mod'." }
$save = Join-Path $root '.artifacts'
New-Item -Path (Join-Path $save 'Mods') -ItemType Directory -Force | Out-Null
foreach ($project in $projects) {
    $name = $project.Name
    $projectFile = Join-Path $project.FullName "$name.csproj"
    Write-Host "Building $name"
    dotnet build $projectFile "-p:TMLTargets=$Targets" "-p:ExtraBuildModFlags=-tmlsavedirectory %22$save%22" -v:q
    if ($LASTEXITCODE) { throw "Build failed for $name." }
    $package = Get-Item -LiteralPath (Join-Path $save "Mods/$name.tmod")
    if (!$package.Length) { throw "Empty package for $name." }
    Write-Output $package.FullName
}
