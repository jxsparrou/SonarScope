# SonarScope

A lightweight, standalone system tray controller for SteelSeries Sonar. It allows you to adjust volume, toggle mute, configure ChatMix, and swap active physical audio devices instantly without keeping the heavy SteelSeries GG window open.

## Features
- Clean, fast, native Windows UI designed around the Sonar architecture.
- **Quick Edit Mixer**: Click the system tray icon once to open a tiny flyout menu to quickly adjust levels.
- **Full Controller**: Double-click the tray icon to open the full routing matrix.
- **Extensible**: Includes a native Microsoft PowerToys Run plugin for keyboard-driven control.

## Prerequisites
- Windows OS
- .NET Framework 4.5 or higher
- [SteelSeries GG](https://steelseries.com/gg) installed and running, with the Sonar sub-app enabled.

## How to Build
Simply run the included build script:
```bat
compile.bat
```
This uses the built-in Windows C# compiler (`csc.exe`) to compile the `.exe`. No Visual Studio or heavy SDKs required!

## How to Use
1. Run `SonarScope.exe`. It will automatically discover your local SteelSeries GG port and connect to it.
2. It runs silently in the system tray. 
3. **Left-Click** the tray icon for the Quick Mixer.
4. **Double-Click** the tray icon for the full routing dashboard.

---

## PowerToys Command Palette Integration

This project includes a native extension for the new **PowerToys Command Palette**, allowing you to trigger the controller entirely via your keyboard!

### Installing the Extension
1. Open the `PowerToysCommandPalette` directory.
2. Build the extension using the `.NET 9` SDK:
   ```bat
   dotnet build SonarExtension.csproj -c Release
   ```
3. To install and register the extension with PowerToys, you will need to register it as a COM server. You can typically do this by running the compiled executable with the registration flag:
   ```bat
   bin\Release\net9.0-windows10.0.26100.0\win-x64\PowerToys.SonarExtension.exe -RegisterProcessAsComServer
   ```
4. Restart PowerToys and open the Command Palette.

### Using the Extension
1. Make sure `SonarScope.exe` is running in your system tray.
2. Open PowerToys Command Palette.
3. The Sonar commands will be available right from your keyboard! You can show the flyout, open the controller, or mute the mic instantly.

---

## Uninstallation

### Uninstalling the Controller
Since SonarScope is a portable application, uninstalling it is completely manual:
1. Right-click the SonarScope icon in your system tray and select **Exit**.
2. Delete the `SonarScope.exe` file and its folder from your computer.

### Uninstalling the PowerToys Extension
To remove the Command Palette extension from PowerToys:
1. Completely close PowerToys (right-click its icon in the system tray -> **Exit**).
2. Open Task Manager and ensure `PowerToys.SonarExtension.exe` is not running in the background. If it is, end the task.
3. Delete the `PowerToysCommandPalette` folder where you built the extension.
4. Restart PowerToys. The commands will no longer appear in the Command Palette.
