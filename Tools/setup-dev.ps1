# First-time development environment setup for WorldBoxMods

$ErrorActionPreference = "Stop"

Write-Host "=== WorldBoxMods Dev Setup ===" -ForegroundColor Cyan

# Check .NET SDK
Write-Host "Checking .NET SDK..." -ForegroundColor Yellow
$dotnetVersion = dotnet --version 2>$null
if ($dotnetVersion) {
    Write-Host "  .NET SDK: $dotnetVersion" -ForegroundColor Green
} else {
    Write-Host "  .NET SDK not found! Install from https://dotnet.microsoft.com/download" -ForegroundColor Red
    exit 1
}

# Check WorldBox
$wbPath = "C:\Program Files (x86)\Steam\steamapps\common\WorldBox"
if (Test-Path "$wbPath\WorldBox_Data\Managed\Assembly-CSharp.dll") {
    Write-Host "  WorldBox found at: $wbPath" -ForegroundColor Green
} else {
    Write-Host "  WorldBox not found at default path. Install from Steam." -ForegroundColor Red
}

# Check Git
$gitVersion = git --version 2>$null
if ($gitVersion) {
    Write-Host "  Git: $gitVersion" -ForegroundColor Green
} else {
    Write-Host "  Git not found! Install from https://git-scm.com/" -ForegroundColor Red
}

# Build
Write-Host "`nBuilding projects..." -ForegroundColor Yellow
dotnet build
if ($LASTEXITCODE -eq 0) {
    Write-Host "Build successful!" -ForegroundColor Green
} else {
    Write-Host "Build failed." -ForegroundColor Red
}

Write-Host "`n=== Setup Complete ===" -ForegroundColor Cyan
Write-Host "Next steps:"
Write-Host "  1. Install dnSpy to decompile Assembly-CSharp.dll"
Write-Host "  2. Subscribe to NeoModLoader on Steam Workshop"
Write-Host "  3. Enable 'Experimental Mode' in WorldBox settings"
Write-Host "  4. Run .\Tools\build.ps1 to compile and install mods"
