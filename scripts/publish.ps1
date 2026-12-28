[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$Version = "0.2.0",
    [switch]$SelfContained
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "src\CrashDigest\CrashDigest.csproj"
$publishRoot = Join-Path $root "release\publish"
$output = Join-Path $publishRoot ("CrashDigest-{0}-{1}" -f $Version, $Runtime)
$zip = Join-Path $root ("release\CrashDigest-{0}-{1}-portable.zip" -f $Version, $Runtime)

if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Recurse -Force }
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
New-Item -ItemType Directory -Force -Path $publishRoot | Out-Null

$selfContainedValue = $SelfContained.IsPresent.ToString().ToLowerInvariant()
& dotnet publish $project --configuration $Configuration --runtime $Runtime --self-contained $selfContainedValue -p:Version=$Version -p:InformationalVersion=$Version -p:PublishSingleFile=false --output $output
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

Compress-Archive -Path (Join-Path $output "*") -DestinationPath $zip -CompressionLevel Optimal
Write-Host ("Published: {0}" -f $output)
Write-Host ("Portable ZIP: {0}" -f $zip)

