@echo off
echo Compiling SteelSeries Sonar Controller...
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:SonarController.exe /win32icon:app.ico /r:System.Windows.Forms.dll,System.Drawing.dll,System.dll,System.Core.dll /recurse:*.cs
if %errorlevel% neq 0 (
    echo Compilation FAILED!
    pause
    exit /b %errorlevel%
)
echo Compilation SUCCESSFUL! Created SonarController.exe.
echo Double-click SonarController.exe to start it in the system tray.
pause
