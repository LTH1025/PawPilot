[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [string]$OutputRoot = 'artifacts'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'src/PawPilot/PawPilot.csproj'
$outputRoot = Join-Path $repoRoot $OutputRoot
$liteDir = Join-Path $outputRoot 'lite'
$portableDir = Join-Path $outputRoot 'portable'

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'dotnet SDK not found. Install .NET 8 SDK: https://dotnet.microsoft.com/download/dotnet/8.0'
}

Write-Host "==> Restore" -ForegroundColor Cyan
dotnet restore $project

Write-Host "==> Build" -ForegroundColor Cyan
dotnet build $project -c $Configuration --no-restore

New-Item -ItemType Directory -Force -Path $liteDir, $portableDir | Out-Null

Write-Host "==> Publish lite (framework-dependent, single file)" -ForegroundColor Cyan
dotnet publish $project -c $Configuration -r $Runtime --self-contained false `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -o $liteDir

Write-Host "==> Publish portable (self-contained, single file)" -ForegroundColor Cyan
dotnet publish $project -c $Configuration -r $Runtime --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -p:PublishReadyToRun=false `
    -o $portableDir

Write-Host ''
Write-Host 'Build complete:' -ForegroundColor Green
Get-ChildItem $liteDir, $portableDir -Filter 'PawPilot.exe' |
    Select-Object FullName, @{ Name = 'SizeMB'; Expression = { [math]::Round($_.Length / 1MB, 2) } } |
    Format-Table -AutoSize
