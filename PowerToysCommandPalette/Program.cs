using Microsoft.CommandPalette.Extensions;
using Shmuelie.WinRTServer;
using Shmuelie.WinRTServer.CsWinRT;
using System;
using System.Threading;

namespace PowerToys.SonarExtension;

public class Program
{
    [MTAThread]
    public static void Main(string[] args)
    {
        // Initialize WinRT CsWinRT ComWrappers support for .NET COM marshalling
        WinRT.ComWrappersSupport.InitializeComWrappers();

        if (args.Length > 0 && args[0] == "-RegisterProcessAsComServer")
        {
            // Use ComServer since the manifest registers it as a com:Class
            global::Shmuelie.WinRTServer.ComServer server = new();
            
            ManualResetEvent extensionDisposedEvent = new(false);
            
            SonarExtension extensionInstance = new(extensionDisposedEvent);
            
            // Register using the CsWinRT ComServerExtensions with implementation and interface
            server.RegisterClass<SonarExtension, IExtension>(() => extensionInstance);
            server.Start();
            
            // Keep process alive while Command Palette interacts with the extension
            extensionDisposedEvent.WaitOne();
            
            server.Stop();
        }
    }
}
