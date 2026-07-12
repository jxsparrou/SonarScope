using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using System;
using System.Diagnostics;
using System.IO;

namespace PowerToys.SonarExtension;

public class LaunchControllerCommand : InvokableCommand
{
    private readonly string _args;

    public LaunchControllerCommand(string args)
    {
        _args = args;
    }

    private string GetExecutablePath()
    {
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        
        // 1. Check same directory
        string localPath = Path.Combine(baseDir, "SonarController.exe");
        if (File.Exists(localPath)) return localPath;

        // 2. Search upwards (useful when running from bin/Release/...)
        DirectoryInfo? dir = new DirectoryInfo(baseDir);
        while (dir != null)
        {
            string searchPath = Path.Combine(dir.FullName, "SonarController.exe");
            if (File.Exists(searchPath)) return searchPath;
            dir = dir.Parent;
        }

        // 3. Fallback to relying on system PATH
        return "SonarController.exe";
    }

    public override ICommandResult Invoke()
    {
        try
        {
            // Use ShellExecute = true to run the controller process completely outside the AppX sandbox.
            // This ensures it runs interactively, has full loopback network privileges, and CoreAudio COM access.
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = GetExecutablePath(),
                Arguments = _args,
                UseShellExecute = true
            };
            Process.Start(startInfo);
            return CommandResult.Hide();
        }
        catch
        {
            return CommandResult.KeepOpen();
        }
    }
}
