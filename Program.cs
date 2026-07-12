using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.IO.Pipes;

public class Program
{
    private const string PipeName = "SonarController_IPC_Pipe";

    public static void Log(string message)
    {
        try
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "debug.log");

            // Rotate at 1 MB as per Phase 5.4
            try
            {
                var info = new FileInfo(path);
                if (info.Exists && info.Length > 1024 * 1024)
                {
                    string backupPath = path + ".old";
                    if (File.Exists(backupPath)) File.Delete(backupPath);
                    File.Move(path, backupPath);
                }
            }
            catch { }

            File.AppendAllText(path, string.Format("[{0:HH:mm:ss.fff}] [Thread {1}] {2}\r\n", DateTime.Now, Thread.CurrentThread.ManagedThreadId, message));
        }
        catch {}
    }

    [STAThread]
    public static void Main(string[] args)
    {
        Log("=========================================");
        string action = "--none";
        if (args.Length > 0)
        {
            action = args[0].ToLower().Trim();
        }
        Log("Main started with action: " + action);

        // Check if another instance is already running by attempting to connect to the named pipe
        bool isClient = false;
        try
        {
            Log("Connecting named pipe client...");
            using (var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out))
            {
                client.Connect(200); // 200ms timeout
                Log("Connected. Writing message...");
                using (var writer = new StreamWriter(client))
                {
                    string msg = (action == "--none") ? "--quick-edit" : action;
                    writer.WriteLine(msg);
                    writer.Flush();
                }
                Log("Message written. Client exiting.");
                isClient = true;
            }
        }
        catch (Exception ex)
        {
            Log("Client connection failed (expected if first instance): " + ex.Message);
        }

        if (isClient)
        {
            // Successfully forwarded command to main instance, exit now
            return;
        }

        Log("Enabling Visual Styles...");
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        
        Log("Creating TrayApplicationContext...");
        var context = new TrayApplicationContext();
        Log("Calling InitSonar...");
        if (context.InitSonar())
        {
            Log("Starting IPC Server...");
            StartIpcServer(context);
            
            // Capture context and execute startup actions if requested, queued to run as soon as the message loop starts
            string actionToRun = action;
            EventHandler idleHandler = null;
            idleHandler = new EventHandler(delegate (object s, EventArgs ev) {
                Application.Idle -= idleHandler; // run once
                context.CaptureUIContext();
                if (actionToRun != "--none")
                {
                    Log("Application.Idle: Running startup command: " + actionToRun);
                    context.HandleCommand(actionToRun);
                }
            });
            Application.Idle += idleHandler;
            
            Log("Running Application.Run...");
            Application.Run(context);
            Log("Application.Run exited.");
        }
        else
        {
            Log("InitSonar returned false!");
            MessageBox.Show("Failed to discover SteelSeries Sonar service. Please make sure SteelSeries GG is running and Sonar is enabled.", "Sonar Controller Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void StartIpcServer(TrayApplicationContext context)
    {
        Thread serverThread = new Thread(() => {
            while (true)
            {
                try
                {
                    using (var server = new NamedPipeServerStream(PipeName, PipeDirection.In))
                    {
                        server.WaitForConnection();
                        using (var reader = new StreamReader(server))
                        {
                            string command = reader.ReadLine();
                            if (command != null)
                            {
                                context.HandleCommand(command.Trim().ToLower());
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Program.Log("IPC Server error: " + ex.Message);
                    Thread.Sleep(1000); // Prevent tight loop on error
                }
            }
        });
        serverThread.IsBackground = true;
        serverThread.Start();
    }
}
