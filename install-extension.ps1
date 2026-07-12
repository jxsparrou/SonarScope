# PowerShell script to build and install the SonarScope PowerToys Command Palette Extension

$ProjDir = $PSScriptRoot
$BuildOutDir = Join-Path $ProjDir "PowerToysCommandPalette\bin\Release\net9.0-windows10.0.26100.0"

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "         SonarScope PowerToys Command Palette             " -ForegroundColor Cyan
Write-Host "                  BUILD & INSTALL SYSTEM                  " -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host ""

# 1. Stop PowerToys and related processes to release locks
Write-Host "Closing PowerToys, active Command Palette hosts, and extensions..." -ForegroundColor Yellow
Stop-Process -Name PowerToys, Microsoft.CmdPal.Ext.PowerToys, Microsoft.CmdPal.UI, PowerToys.SonarExtension, SonarScope -Force -ErrorAction SilentlyContinue

# 2. Build the extension in Release mode
Write-Host "Building project via .NET SDK..." -ForegroundColor Yellow
dotnet build (Join-Path $ProjDir "PowerToysCommandPalette\SonarExtension.csproj") -c Release
if ($LASTEXITCODE -ne 0) {
    Write-Host ""
    Write-Host "❌ Build failed! Please ensure the .NET 9 SDK is installed and correct." -ForegroundColor Red
    Write-Host "Press any key to exit..."
    [void][System.Console]::ReadKey()
    exit $LASTEXITCODE
}

# 3. Copy Package.appxmanifest to output dir as AppxManifest.xml
Write-Host "Preparing AppxManifest for registration..." -ForegroundColor Yellow
$SrcManifest = Join-Path $ProjDir "PowerToysCommandPalette\Package.appxmanifest"
$DestManifest = Join-Path $BuildOutDir "AppxManifest.xml"
Copy-Item -Path $SrcManifest -Destination $DestManifest -Force

# 4. Register the AppX package from the build directory
Write-Host "Registering extension package..." -ForegroundColor Yellow
try {
    Add-AppxPackage -Register $DestManifest -ErrorAction Stop
    Write-Host ""
    Write-Host "🎉 SUCCESS! SonarScope extension has been successfully registered!" -ForegroundColor Green
    Write-Host ""
    Write-Host "⚠️  IMPORTANT RESTART REQUIRED:" -ForegroundColor Cyan
    Write-Host "  PowerToys was closed during this installation." -ForegroundColor Cyan
    Write-Host "  Please launch 'PowerToys' from your Windows Start Menu to load the extension!" -ForegroundColor White
} catch {
    Write-Host ""
    Write-Host "❌ Registration failed: $_" -ForegroundColor Red
    Write-Host "Make sure Developer Mode is enabled in Windows Settings." -ForegroundColor Yellow
}

Write-Host ""
Write-Host "Press any key to exit..."
[void][System.Console]::ReadKey()
