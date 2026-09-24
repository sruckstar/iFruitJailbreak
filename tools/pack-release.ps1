# Builds the solution in Release and packs the release archive:
#
#   scripts/iFruit Jailbreak.dll (+ .pdb)
#   scripts/iFruitAddon2.dll     (+ .pdb)  <- the iFruitAddon2 compatibility layer
#   scripts/iFruitAddon2/LICENSE-iFruitAddon2.txt
#
# The layer deliberately ships under the ORIGINAL file name: unpacking the
# archive into the game folder "with replace" swaps out an installed
# iFruitAddon2.dll without the player renaming or deleting anything.
#
# Usage:  powershell -ExecutionPolicy Bypass -File tools\pack-release.ps1 [-SkipBuild]

param([switch]$SkipBuild)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

if (-not $SkipBuild) {
    # VS 2022 on the dev machine lacks Roslyn; VS 18 (or any MSBuild found via vswhere) works.
    $msbuild = 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe'
    if (-not (Test-Path $msbuild)) {
        $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
        $msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
    }
    & $msbuild (Join-Path $root 'iFruit Jailbreak.sln') -restore -p:Configuration=Release -v:minimal -nologo
    if ($LASTEXITCODE -ne 0) { throw "build failed ($LASTEXITCODE)" }
}

$jbDir   = Join-Path $root 'iFruit Jailbreak\bin\Release'
$shimDir = Join-Path $root 'iFruitAddon2.Compat\bin\Release'

$files = [ordered]@{
    'scripts/iFruit Jailbreak.dll'                 = Join-Path $jbDir 'iFruit Jailbreak.dll'
    'scripts/iFruit Jailbreak.pdb'                 = Join-Path $jbDir 'iFruit Jailbreak.pdb'
    'scripts/iFruitAddon2.dll'                     = Join-Path $shimDir 'iFruitAddon2.dll'
    'scripts/iFruitAddon2.pdb'                     = Join-Path $shimDir 'iFruitAddon2.pdb'
    'scripts/iFruitAddon2/LICENSE-iFruitAddon2.txt' = Join-Path $root 'iFruitAddon2.Compat\LICENSE-iFruitAddon2.txt'
}

foreach ($source in $files.Values) {
    if (-not (Test-Path $source)) { throw "missing $source" }
}

$version = (Get-Item $files['scripts/iFruit Jailbreak.dll']).VersionInfo.FileVersion
$zipPath = Join-Path $root "iFruitJailbreak-$version.zip"
if (Test-Path $zipPath) { Remove-Item $zipPath }

# ZipArchive directly: PowerShell 5.1's Compress-Archive writes '\' into entry
# names, which some unpackers turn into literal file names.
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::Open($zipPath, 'Create')
try {
    foreach ($entry in $files.Keys) {
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $files[$entry], $entry)
    }
}
finally {
    $zip.Dispose()
}

Write-Host "packed $zipPath"
