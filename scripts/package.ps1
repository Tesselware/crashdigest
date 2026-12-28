[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$Version = "0.2.0",
    [switch]$SelfContained
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot "publish.ps1") -Configuration $Configuration -Runtime $Runtime -Version $Version -SelfContained:$SelfContained.IsPresent
if ($LASTEXITCODE -ne 0) { throw "publish.ps1 failed with exit code $LASTEXITCODE" }

$staging = Join-Path $root ("release\publish\CrashDigest-{0}-{1}" -f $Version, $Runtime)
foreach ($file in @("README.md", "LICENSE", "PRIVACY.md")) {
    Copy-Item -LiteralPath (Join-Path $root $file) -Destination (Join-Path $staging $file) -Force
}

$zip = Join-Path $root ("release\CrashDigest-{0}-{1}-portable.zip" -f $Version, $Runtime)
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
Compress-Archive -Path (Join-Path $staging "*") -DestinationPath $zip -CompressionLevel Optimal
Write-Host ("Packaged: {0}" -f $zip)

