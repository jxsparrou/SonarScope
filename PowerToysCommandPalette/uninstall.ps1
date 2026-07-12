# PowerShell script to uninstall the SonarScope PowerToys Command Palette Extension

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "         SonarScope PowerToys Command Palette             " -ForegroundColor Cyan
Write-Host "                 UNINSTALLATION SYSTEM                    " -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host ""

# 1. Stop PowerToys and related processes to release locks
Write-Host "Closing PowerToys, active Command Palette hosts, and extensions..." -ForegroundColor Yellow
Stop-Process -Name PowerToys, Microsoft.CmdPal.Ext.PowerToys, Microsoft.CmdPal.UI, PowerToys.SonarExtension, SonarScope -Force -ErrorAction SilentlyContinue

# 2. Unregister the AppX package
Write-Host "Unregistering extension package..." -ForegroundColor Yellow
try {
    Get-AppxPackage -Name PowerToys.SonarExtension -ErrorAction Stop | Remove-AppxPackage -ErrorAction Stop
    Write-Host ""
    Write-Host "🎉 SUCCESS! The extension has been successfully uninstalled!" -ForegroundColor Green
    Write-Host ""
    Write-Host "⚠️  IMPORTANT RESTART REQUIRED:" -ForegroundColor Cyan
    Write-Host "  Please launch 'PowerToys' from your Windows Start Menu to reload the changes." -ForegroundColor White
} catch {
    Write-Host ""
    Write-Host "❌ Uninstallation failed or package not found: $_" -ForegroundColor Red
}

Write-Host ""
Write-Host "Press any key to exit..."
[void][System.Console]::ReadKey()
