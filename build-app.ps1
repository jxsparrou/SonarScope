# PowerShell script to compile SonarScope using the built-in C# compiler (csc.exe)

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "                SonarScope C# Compilation                 " -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host ""

$TargetExe = "SonarScope.exe"

# 1. Gracefully stop SonarScope if it's currently running to release file lock
if (Get-Process "SonarScope" -ErrorAction SilentlyContinue) {
    Write-Host "SonarScope is running. Stopping process to release file lock..." -ForegroundColor Yellow
    Stop-Process -Name "SonarScope" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 1
}

# 2. Dynamically locate csc.exe
Write-Host "Locating C# compiler (csc.exe)..." -ForegroundColor Yellow
$cscPaths = @(
    "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:SystemRoot\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)

$csc = $null
foreach ($path in $cscPaths) {
    if (Test-Path $path) {
        $csc = $path
        break
    }
}

if ($null -eq $csc) {
    Write-Host "❌ Could not find csc.exe! Please make sure .NET Framework 4.5+ is installed." -ForegroundColor Red
    Write-Host "Press any key to exit..."
    [void][System.Console]::ReadKey()
    exit 1
}

Write-Host "Found compiler: $csc" -ForegroundColor Gray

# 3. Perform compilation
Write-Host "Compiling SonarScope..." -ForegroundColor Yellow
$args = @(
    "/target:winexe",
    "/out:$TargetExe",
    "/win32icon:app.ico",
    "/r:System.Windows.Forms.dll,System.Drawing.dll,System.dll,System.Core.dll",
    "*.cs",
    "Controls\*.cs"
)

& $csc $args

if ($LASTEXITCODE -ne 0) {
    Write-Host ""
    Write-Host "❌ Compilation FAILED!" -ForegroundColor Red
    Write-Host "Press any key to exit..."
    [void][System.Console]::ReadKey()
    exit $LASTEXITCODE
}

Write-Host ""
Write-Host "🎉 Compilation SUCCESSFUL! Created $TargetExe." -ForegroundColor Green
Write-Host "Starting SonarScope in the system tray..." -ForegroundColor Yellow

# 4. Relaunch compiled application
Start-Process -FilePath ".\$TargetExe" -WorkingDirectory $PSScriptRoot

Write-Host ""
Write-Host "Press any key to exit..."
[void][System.Console]::ReadKey()
