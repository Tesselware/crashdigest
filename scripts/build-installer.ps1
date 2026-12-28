[CmdletBinding()]
param(
    [string]$Version = "0.2.0",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$iss = Join-Path $root "installer\CrashDigest.iss"
$source = Join-Path $root ("release\publish\CrashDigest-{0}-{1}" -f $Version, $Runtime)
$output = Join-Path $root "release\installer"

if (-not (Test-Path -LiteralPath $source)) {
    & (Join-Path $PSScriptRoot "package.ps1") -Version $Version -Runtime $Runtime
    if ($LASTEXITCODE -ne 0) { throw "package.ps1 failed with exit code $LASTEXITCODE" }
}

$iscc = Get-Command ISCC.exe -ErrorAction SilentlyContinue
if (-not $iscc) {
    $knownPaths = @(
        "$env:ProgramFiles(x86)\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
    )
    $candidate = $knownPaths | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if ($candidate) { $iscc = Get-Item -LiteralPath $candidate }
}

if (-not $iscc) {
    $fallbackProject = Join-Path $root "installer\CrashDigestInstaller\CrashDigestInstaller.csproj"
    if (-not (Test-Path -LiteralPath $fallbackProject)) {
        Write-Warning "Inno Setup compiler was not found. The source installer script is ready at $iss."
        exit 0
    }

    New-Item -ItemType Directory -Force -Path $output | Out-Null
    & dotnet publish $fallbackProject --configuration Release --runtime $Runtime --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true --output $output
    if ($LASTEXITCODE -ne 0) { throw "Fallback installer publish failed with exit code $LASTEXITCODE" }
    $fallbackExe = Join-Path $output "Tesselware.CrashDigestInstaller.exe"
    $namedExe = Join-Path $output ("CrashDigest-{0}-setup.exe" -f $Version)
    if (Test-Path -LiteralPath $fallbackExe) {
        Copy-Item -LiteralPath $fallbackExe -Destination $namedExe -Force
        Write-Host ("Fallback installer output: {0}" -f $namedExe)
    }
    exit 0
}

New-Item -ItemType Directory -Force -Path $output | Out-Null
& $iscc.Source "/DAppVersion=$Version" "/DSourceDir=$source" "/O$output" $iss
if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed with exit code $LASTEXITCODE" }
Write-Host ("Installer output: {0}" -f $output)

