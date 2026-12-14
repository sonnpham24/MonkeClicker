$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$csprojPath = Join-Path $repoRoot "src\AutoClick.App\AutoClick.App.csproj"
$issPath = Join-Path $PSScriptRoot "MonkeClicker.iss"
$releaseDir = Join-Path $repoRoot "release"
$innoVersion = "6.7.3"

function Resolve-IsccPath {
    $localIscc = Join-Path $repoRoot ".tools\innosetup\$innoVersion\tools\ISCC.exe"
    $candidates = @(
        $localIscc,
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "${env:ProgramFiles}\Inno Setup 6\ISCC.exe",
        "${env:LOCALAPPDATA}\Programs\Inno Setup 6\ISCC.exe"
    )

    foreach ($candidate in $candidates) {
        if (-not [string]::IsNullOrWhiteSpace($candidate) -and (Test-Path $candidate)) {
            return $candidate
        }
    }

    $cmd = Get-Command "iscc" -ErrorAction SilentlyContinue
    if ($cmd) {
        return $cmd.Source
    }

    $toolsDir = Join-Path $repoRoot ".tools\innosetup\$innoVersion"
    New-Item -ItemType Directory -Path $toolsDir -Force | Out-Null
    $nupkgZip = Join-Path $toolsDir "tools.innosetup.$innoVersion.zip"
    $nupkgUrl = "https://api.nuget.org/v3-flatcontainer/tools.innosetup/$innoVersion/tools.innosetup.$innoVersion.nupkg"

    Write-Host "Downloading Tools.InnoSetup $innoVersion from NuGet..."
    Invoke-WebRequest -Uri $nupkgUrl -OutFile $nupkgZip
    Expand-Archive -Path $nupkgZip -DestinationPath $toolsDir -Force
    Remove-Item -Path $nupkgZip -Force

    if (-not (Test-Path $localIscc)) {
        throw "ISCC.exe not found after extracting Tools.InnoSetup $innoVersion"
    }

    return $localIscc
}

if (-not (Test-Path $csprojPath)) {
    throw "Project file not found: $csprojPath"
}
if (-not (Test-Path $issPath)) {
    throw "Inno Setup script not found: $issPath"
}

[xml]$csproj = Get-Content -Path $csprojPath -Encoding UTF8
$version = ($csproj.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
if ([string]::IsNullOrWhiteSpace($version)) {
    throw "Missing <Version> element in $csprojPath"
}
$version = $version.Trim()

$isccPath = Resolve-IsccPath
$stagingDir = Join-Path ([System.IO.Path]::GetTempPath()) ("MonkeClicker-publish-" + [System.Guid]::NewGuid().ToString("N"))

try {
    New-Item -ItemType Directory -Path $stagingDir -Force | Out-Null

    Write-Host "Publishing MonkeClicker v$version (win-x64, self-contained)..."
    & dotnet publish $csprojPath `
        -c Release `
        -r win-x64 `
        --self-contained true `
        -p:PublishSingleFile=false `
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

    $outputBaseName = "MonkeClicker-v$version-win-x64-Setup"
    Write-Host "Building installer $outputBaseName.exe with Inno Setup..."
    & $isccPath `
        "/DAppVersion=$version" `
        "/DPublishDir=$stagingDir" `
        "/DOutputDir=$releaseDir" `
        "/DOutputBaseFilename=$outputBaseName" `
        "/DRepoRoot=$repoRoot" `
        $issPath

    if ($LASTEXITCODE -ne 0) {
        throw "ISCC.exe failed with exit code $LASTEXITCODE"
    }

    $setupExe = Join-Path $releaseDir "$outputBaseName.exe"
    if (-not (Test-Path $setupExe)) {
        throw "Expected setup executable not found: $setupExe"
    }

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
