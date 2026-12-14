$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$csprojPath = Join-Path $repoRoot "src\AutoClick.App\AutoClick.App.csproj"
$releaseDir = Join-Path $repoRoot "release"

if (-not (Test-Path $csprojPath)) {
    throw "Project file not found: $csprojPath"
}

[xml]$csproj = Get-Content -Path $csprojPath -Encoding UTF8
$version = ($csproj.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
if ([string]::IsNullOrWhiteSpace($version)) {
    throw "Missing <Version> element in $csprojPath"
}
$version = $version.Trim()

$stagingDir = Join-Path ([System.IO.Path]::GetTempPath()) ("MonkeClicker-publish-" + [System.Guid]::NewGuid().ToString("N"))

try {
    New-Item -ItemType Directory -Path $stagingDir -Force | Out-Null

    Write-Host "Publishing MonkeClicker v$version (win-x64, self-contained single-file)..."
    & dotnet publish $csprojPath `
        -c Release `
        -r win-x64 `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=None `
        -p:DebugSymbols=false `
        -o $stagingDir

    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed with exit code $LASTEXITCODE"
    }

    $publishedExe = Join-Path $stagingDir "MonkeClicker.exe"
    if (-not (Test-Path $publishedExe)) {
        throw "Expected published executable not found: $publishedExe"
    }

    if (Test-Path $releaseDir) {
        Get-ChildItem -Path $releaseDir -Force | Remove-Item -Recurse -Force
    }
    else {
        New-Item -ItemType Directory -Path $releaseDir -Force | Out-Null
    }

    $baseName = "MonkeClicker-v$version-win-x64"
    $destExe = Join-Path $releaseDir "$baseName.exe"
    $destZip = Join-Path $releaseDir "$baseName.zip"

    Copy-Item -Path $publishedExe -Destination $destExe -Force
    Compress-Archive -Path $publishedExe -DestinationPath $destZip -CompressionLevel Optimal -Force

    Write-Host "Release artifacts created in ${releaseDir}:"
    Get-ChildItem -Path $releaseDir | ForEach-Object {
        $sizeMb = [Math]::Round($_.Length / 1MB, 2)
        Write-Host (" - {0} ({1} MB)" -f $_.Name, $sizeMb)
    }
}
finally {
    if (Test-Path $stagingDir) {
        Remove-Item -Path $stagingDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

