$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    dotnet build PresenceLedger.csproj -c Release
    if ($LASTEXITCODE) { throw 'Release build failed' }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $manifest = Get-Content bin/Release/PresenceLedger.json -Raw | ConvertFrom-Json
    $version = $manifest.AssemblyVersion
    $null = New-Item -ItemType Directory -Force artifacts
    $path = Join-Path (Resolve-Path artifacts) "PresenceLedger-$version.zip"
    $stream = [IO.File]::Create($path)
    try {
        $zip = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach ($name in 'PresenceLedger.dll','PresenceLedger.json','PresenceLedger.deps.json','LICENSE','images/icon.png') {
                $source = if ($name.StartsWith('PresenceLedger.')) { "bin/Release/$name" } else { $name }
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Resolve-Path $source), $name)
            }
        } finally { $zip.Dispose() }
    } finally { $stream.Dispose() }
    Get-FileHash $path
} finally { Pop-Location }
