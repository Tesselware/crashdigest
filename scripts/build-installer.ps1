[CmdletBinding()]
param(
    [string]$Version = "0.1.0",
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
    Write-Warning "Inno Setup compiler was not found. The source installer script is ready at $iss."
    exit 0
}

New-Item -ItemType Directory -Force -Path $output | Out-Null
& $iscc.Source "/DAppVersion=$Version" "/DSourceDir=$source" "/O$output" $iss
if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed with exit code $LASTEXITCODE" }
Write-Host ("Installer output: {0}" -f $output)
