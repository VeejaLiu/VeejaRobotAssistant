#Requires -Version 7.0
[CmdletBinding()]
param([switch]$Packages, [string]$Targets = $env:TMLTargets)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
function Test-PngSize([string]$Path, [int]$Size) {
    $data = [IO.File]::ReadAllBytes($Path)
    if ($data.Length -lt 24 -or [Convert]::ToHexString($data[0..7]) -ne '89504E470D0A1A0A' -or
        [Net.IPAddress]::NetworkToHostOrder([BitConverter]::ToInt32($data,16)) -ne $Size -or
        [Net.IPAddress]::NetworkToHostOrder([BitConverter]::ToInt32($data,20)) -ne $Size) {
        throw "Expected a square $Size px PNG at $Path"
    }
}
function Get-PackageFiles([string]$Path, [string]$Id, [string]$Title) {
    # Read the tML package index only. No mod assembly is executed.
    $reader = [IO.BinaryReader]::new([IO.File]::OpenRead($Path))
    try {
        if ([Text.Encoding]::ASCII.GetString($reader.ReadBytes(4)) -ne 'TMOD') { throw "Invalid package $Path" }
        $null = $reader.ReadString()
        $null = $reader.ReadBytes(20 + 256 + 4)
        if ($reader.ReadString() -cne $Id) { throw "Wrong mod ID in $Path" }
        $null = $reader.ReadString()
        $count = $reader.ReadInt32()
        if ($count -lt 1 -or $count -gt 100000) { throw "Invalid index in $Path" }
        $offset = 0L
        $info = $null
        for ($i = 0; $i -lt $count; $i++) {
            $name = $reader.ReadString().Replace('\','/')
            $length = $reader.ReadInt32()
            $stored = $reader.ReadInt32()
            if ($name -eq 'Info') { $info = @{ Offset=$offset; Length=$length; Stored=$stored } }
            $offset += $stored
            $name
        }
        if (!$info -or $reader.BaseStream.Position + $offset -ne $reader.BaseStream.Length) {
            throw "Missing metadata or incomplete package for $Id"
        }
        $reader.BaseStream.Position += $info.Offset
        $bytes = $reader.ReadBytes($info.Stored)
        if ($info.Length -ne $info.Stored) {
            $memory = [IO.MemoryStream]::new()
            $stream = [IO.Compression.DeflateStream]::new([IO.MemoryStream]::new($bytes), [IO.Compression.CompressionMode]::Decompress)
            try { $stream.CopyTo($memory); $bytes = $memory.ToArray() }
            finally { $stream.Dispose(); $memory.Dispose() }
        }
        # tML writes key and value as BinaryWriter strings, including their length prefixes.
        $buffer = [IO.MemoryStream]::new()
        $writer = [IO.BinaryWriter]::new($buffer)
        try {
            $writer.Write('displayName')
            $writer.Write($Title)
            $marker = [Convert]::ToHexString($buffer.ToArray())
            if (![Convert]::ToHexString($bytes).Contains($marker)) { throw "Stale display name in $Id.tmod" }
        } finally { $writer.Dispose() }
    } finally { $reader.Dispose() }
}
if ($Packages) { & "$PSScriptRoot/check-localization.ps1" -Targets $Targets }
Test-PngSize "$root/branding/gold-frame.png" 512
Test-PngSize "$root/branding/mini-frame.png" 30
$projects = @(Get-ChildItem -LiteralPath "$root/ModSources" -Directory)
if (!$projects.Count) { throw 'No mod projects found' }
foreach ($project in $projects) {
    $id = $project.Name
    $dir = $project.FullName
    $required = @('build.txt','README.md','description.txt',"$id.csproj",
        "Localization/en-US_Mods.$id.hjson","Localization/zh-Hans_Mods.$id.hjson")
    foreach ($file in $required) {
        if (!(Test-Path -LiteralPath "$dir/$file" -PathType Leaf)) { throw "Missing $id/$file" }
    }
    $metadata = Get-Content -LiteralPath "$dir/build.txt"
    if (!($metadata -cmatch '^displayName\s*=\s*.+ by Veeja\s*$') -or
        !($metadata -cmatch '^author\s*=\s*Veeja\s*$')) { throw "Check title and author for $id" }
    Test-PngSize "$dir/icon.png" 80
    Test-PngSize "$dir/icon_small.png" 30
    Test-PngSize "$dir/icon_workshop.png" 512
    if ($Packages) {
        $title = ($metadata -cmatch '^displayName\s*=')[0] -replace '^displayName\s*=\s*',''
        $entries = @(Get-PackageFiles "$root/.artifacts/Mods/$id.tmod" $id $title)
        $unexpected = @($entries -match '(^|/)(docs|tools|branding|bin|obj|Properties|\.git|node_modules)/|\.(md|log|wld|plr|gif|ps1|mjs|py)$|^(description_workshop|changelog)\.txt$')
        if ($unexpected) { throw "Unexpected files in $id.tmod — $unexpected" }
        $translations = Get-ChildItem -LiteralPath "$dir/Localization" -Filter '*.hjson' -File
        foreach ($file in @("$id.dll",'Info','icon.png','icon_small.png','description.txt') + @($translations | ForEach-Object { "Localization/$($_.Name)" })) {
            if ($file -cnotin $entries) { throw "Missing $file in $id.tmod" }
        }
    }
    Write-Output "PASS $id"
}
