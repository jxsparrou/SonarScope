@echo off
echo Compiling SonarScope...
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:SonarScope.exe /win32icon:app.ico /r:System.Windows.Forms.dll,System.Drawing.dll,System.dll,System.Core.dll *.cs Controls\*.cs
if %errorlevel% neq 0 (
    echo Compilation FAILED!
    pause
    exit /b %errorlevel%
)
echo Compilation SUCCESSFUL! Created SonarScope.exe.
echo Double-click SonarScope.exe to start it in the system tray.
pause
