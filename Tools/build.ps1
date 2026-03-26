# WorldBoxMods Build Script
# Compiles all projects and copies output to WorldBox mods directory

param(
    [string]$WorldBoxPath = "C:\Program Files (x86)\Steam\steamapps\common\WorldBox",
    [string]$Configuration = "Release",
    [switch]$Clean
)

$ErrorActionPreference = "Stop"
$ModsDir = "$WorldBoxPath\worldbox_Data\StreamingAssets\mods"

Write-Host "=== WorldBoxMods Build ===" -ForegroundColor Cyan

if ($Clean) {
    Write-Host "Cleaning..." -ForegroundColor Yellow
    dotnet clean --configuration $Configuration --verbosity quiet
}

# Build all projects
Write-Host "Building Shared..." -ForegroundColor Yellow
dotnet build Shared/Shared.csproj --configuration $Configuration --verbosity quiet

Write-Host "Building WorldForge..." -ForegroundColor Yellow
dotnet build WorldForge/WorldForge.csproj --configuration $Configuration --verbosity quiet

Write-Host "Building OceanBox..." -ForegroundColor Yellow
dotnet build OceanBox/OceanBox.csproj --configuration $Configuration --verbosity quiet

Write-Host "Build complete!" -ForegroundColor Green

# Copy to WorldBox mods directory
if (Test-Path $WorldBoxPath) {
    # WorldForge
    $wfDest = "$ModsDir\WorldForge"
    New-Item -ItemType Directory -Path $wfDest -Force | Out-Null
    Copy-Item "WorldForge\bin\$Configuration\WorldForge.dll" $wfDest -Force
    Copy-Item "Shared\bin\$Configuration\WorldBoxMods.Shared.dll" $wfDest -Force
    Copy-Item "WorldForge\mod.json" $wfDest -Force
    if (Test-Path "WorldForge\icon.png") { Copy-Item "WorldForge\icon.png" $wfDest -Force }
    Write-Host "WorldForge installed to: $wfDest" -ForegroundColor Green

    # OceanBox
    $obDest = "$ModsDir\OceanBox"
    New-Item -ItemType Directory -Path $obDest -Force | Out-Null
    Copy-Item "OceanBox\bin\$Configuration\OceanBox.dll" $obDest -Force
    Copy-Item "Shared\bin\$Configuration\WorldBoxMods.Shared.dll" $obDest -Force
    Copy-Item "OceanBox\mod.json" $obDest -Force
    if (Test-Path "OceanBox\icon.png") { Copy-Item "OceanBox\icon.png" $obDest -Force }
    Write-Host "OceanBox installed to: $obDest" -ForegroundColor Green
} else {
    Write-Host "WorldBox not found at $WorldBoxPath — skipping install" -ForegroundColor Yellow
}

Write-Host "=== Done ===" -ForegroundColor Cyan
