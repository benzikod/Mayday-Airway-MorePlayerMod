[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$OutputZip,
    [Parameter(Mandatory = $true)][string[]]$PluginDll,
    [string]$LoaderDll = "$PSScriptRoot\bin\Release\net48\MaydayModLoader.dll",
    [string]$DoorstopDir = "$PSScriptRoot\..\dist\.stage\MorePlayer",
    [string[]]$ExtraReadme = @()
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$files = [ordered]@{
    'winhttp.dll' = Join-Path $DoorstopDir 'winhttp.dll'
    '.doorstop_version' = Join-Path $DoorstopDir '.doorstop_version'
    'doorstop_config.ini' = Join-Path $PSScriptRoot 'doorstop_config.ini'
    'MaydayModLoader.dll' = $LoaderDll
    'README-MaydayMods.md' = Join-Path $PSScriptRoot 'README-MaydayMods.md'
    'LICENSE-UnityDoorstop.txt' = Join-Path $PSScriptRoot 'LICENSE-UnityDoorstop.txt'
}

foreach ($dll in $PluginDll) {
    $filename = [IO.Path]::GetFileName($dll)
    if ([IO.Path]::GetExtension($filename) -ine '.dll' -or $filename -ieq 'MaydayModLoader.dll') {
        throw "Invalid plugin path: $dll"
    }
    $entry = "MaydayMods/$filename"
    if ($files.Contains($entry)) { throw "Duplicate plugin: $filename" }
    $files.Add($entry, $dll)
}
foreach ($doc in $ExtraReadme) {
    $filename = [IO.Path]::GetFileName($doc)
    if ($filename -notmatch '^README-[A-Za-z0-9_-]+\.md$' -or $files.Contains($filename)) {
        throw "Invalid or duplicate README: $doc"
    }
    $files.Add($filename, $doc)
}

$sources = @{}
foreach ($entry in $files.Keys) {
    $source = Get-Item -LiteralPath $files[$entry]
    if ($source.PSIsContainer) { throw "Expected a file: $source" }
    $sources[$entry] = $source.FullName
}

$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputZip)
if (Test-Path -LiteralPath $output) { throw "Output already exists: $output" }
$temp = Join-Path ([IO.Path]::GetDirectoryName($output)) ([IO.Path]::GetRandomFileName())
try {
    $archive = [IO.Compression.ZipFile]::Open($temp, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($entry in $files.Keys) {
            $null = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $archive, $sources[$entry], $entry, [IO.Compression.CompressionLevel]::Optimal)
        }
    } finally { $archive.Dispose() }
    [IO.File]::Move($temp, $output)
    Get-Item -LiteralPath $output
} finally {
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp }
}
