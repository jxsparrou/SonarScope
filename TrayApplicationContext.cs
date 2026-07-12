using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Net;
using System.Threading;

public class TrayApplicationContext : ApplicationContext
{
    private NotifyIcon trayIcon;
    private ControllerForm mainForm;
    private QuickEditForm activeQuickEditForm;
    private DateTime lastCloseTime = DateTime.MinValue;
    public string sonarPort = "";
    public string ggAddress = "";
    private SynchronizationContext uiContext;

    public SonarApiClient ApiClient { get; private set; }
    
    public TrayApplicationContext()
    {
        MenuItem openItem = new MenuItem("Open Controller", OpenController);
        MenuItem exitItem = new MenuItem("Exit", Exit);
        
        trayIcon = new NotifyIcon();
        trayIcon.Text = "SonarScope";
        
        try
        {
            trayIcon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch 
        {
            trayIcon.Icon = SystemIcons.Application;
        }
        trayIcon.ContextMenu = new ContextMenu(new MenuItem[] { openItem, new MenuItem("-"), exitItem });
        trayIcon.Visible = true;
        trayIcon.DoubleClick += OpenController;
        
        // Single left-click opens the Quick Edit flyout
        trayIcon.MouseClick += (s, e) => {
            if (e.Button == MouseButtons.Left)
            {
                ShowQuickEdit();
            }
        };
    }
    
    public bool InitSonar()
    {
        Program.Log("InitSonar starting...");
        
        ApiClient = new SonarApiClient(this);

        // Always create mainForm immediately without blocking the UI thread for port discovery
        Program.Log("Creating ControllerForm...");
        mainForm = new ControllerForm(sonarPort, ggAddress, this);
        Program.Log("ControllerForm created.");
        return true;
    }
    
    public void CaptureUIContext()
    {
        uiContext = SynchronizationContext.Current;
        Program.Log("UI Context captured. Null? " + (uiContext == null));
    }

    public void HandleCommand(string cmd)
    {
        var currentContext = SynchronizationContext.Current ?? uiContext;
        currentContext.Post((state) => {
            Program.Log("HandleCommand delegate running for command: " + cmd);
            if (cmd == "--open")
            {
                OpenController(null, null);
            }
            else if (cmd == "--quick-edit")
            {
                ShowQuickEdit();
            }
        }, null);
    }
    
    public bool DiscoverSonarPort()
    {
        Program.Log("DiscoverSonarPort starting...");
        try
        {
            string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string corePropsPath = Path.Combine(programData, "SteelSeries", "GG", "coreProps.json");
            if (!File.Exists(corePropsPath))
            {
                corePropsPath = Path.Combine(programData, "SteelSeries", "SteelSeries Engine 3", "coreProps.json");
            }
            
            if (!File.Exists(corePropsPath))
            {
                Program.Log("DiscoverSonarPort: coreProps.json not found!");
                return false;
            }
            
            Program.Log("DiscoverSonarPort: Reading coreProps.json...");
            string content = File.ReadAllText(corePropsPath);
            string ggKey = "\"ggEncryptedAddress\":\"";
            int index = content.IndexOf(ggKey);
            if (index == -1) {
                Program.Log("DiscoverSonarPort: ggEncryptedAddress key not found!");
                return false;
            }
            int start = index + ggKey.Length;
            int end = content.IndexOf("\"", start);
            ggAddress = content.Substring(start, end - start);
            Program.Log("DiscoverSonarPort: ggAddress found: " + ggAddress);
            
            // SteelSeries GG uses a self-signed HTTPS certificate on localhost.
            // This disables SSL validation for the entire process — acceptable since
            // all other requests go to http://127.0.0.1 (no TLS).
            ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };
            
            string subAppsUrl = "https://" + ggAddress + "/subApps";
            Program.Log("DiscoverSonarPort: Requesting subApps from " + subAppsUrl);
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(subAppsUrl);
            request.Method = "GET";
            request.Timeout = 2000;
            
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (StreamReader reader = new StreamReader(response.GetResponseStream()))
            {
                string json = reader.ReadToEnd();
                int sonarIdx = json.IndexOf("\"sonar\"");
                if (sonarIdx == -1) {
                    Program.Log("DiscoverSonarPort: 'sonar' subApp not found in JSON!");
                    return false;
                }
                
                string webServerAddressKey = "\"webServerAddress\":\"";
                int wsIdx = json.IndexOf(webServerAddressKey, sonarIdx);
                if (wsIdx == -1) {
                    Program.Log("DiscoverSonarPort: webServerAddress key not found in JSON!");
                    return false;
                }
                
                int wsStart = wsIdx + webServerAddressKey.Length;
                int wsEnd = json.IndexOf("\"", wsStart);
                string wsAddress = json.Substring(wsStart, wsEnd - wsStart);
                
                int colonIdx = wsAddress.LastIndexOf(":");
                if (colonIdx == -1) {
                    Program.Log("DiscoverSonarPort: colon not found in webServerAddress!");
                    return false;
                }
                sonarPort = wsAddress.Substring(colonIdx + 1);
                Program.Log("DiscoverSonarPort: sonarPort found: " + sonarPort);
                return true;
            }
        }
        catch (Exception ex)
        {
            Program.Log("DiscoverSonarPort exception: " + ex.Message);
            return false;
        }
    }
    
    private void ShowQuickEdit()
    {
        var now = DateTime.UtcNow;
        if ((now - lastCloseTime).TotalMilliseconds < 300)
        {
            Program.Log("ShowQuickEdit: Triggered too soon after close (<300ms), ignoring to keep toggle behavior.");
            return;
        }

        if (activeQuickEditForm != null && !activeQuickEditForm.IsDisposed)
        {
            Program.Log("ShowQuickEdit: Active flyout exists, closing it to toggle...");
            activeQuickEditForm.Close();
            activeQuickEditForm = null;
            return;
        }

        Program.Log("ShowQuickEdit: Creating and showing new flyout...");
        activeQuickEditForm = new QuickEditForm(sonarPort, this);
        activeQuickEditForm.FormClosed += (s, ev) => {
            if (activeQuickEditForm == s)
            {
                activeQuickEditForm = null;
            }
            lastCloseTime = DateTime.UtcNow;
            Program.Log("ShowQuickEdit: Flyout closed, recording lastCloseTime.");
        };
        activeQuickEditForm.Show();
        activeQuickEditForm.Activate();
    }
    
    public void OpenController(object sender, EventArgs e)
    {
        Program.Log("OpenController starting...");
        if (mainForm == null || mainForm.IsDisposed)
        {
            Program.Log("OpenController: mainForm is null or disposed, creating new ControllerForm...");
            mainForm = new ControllerForm(sonarPort, ggAddress, this);
        }
        Program.Log("OpenController: Calling mainForm.Show()...");
        mainForm.Show();
        Program.Log("OpenController: Setting mainForm.WindowState...");
        mainForm.WindowState = FormWindowState.Normal;
        Program.Log("OpenController: Calling mainForm.Activate()...");
        mainForm.Activate();
        Program.Log("OpenController finished.");
    }
    
    private void Exit(object sender, EventArgs e)
    {
        trayIcon.Visible = false;
        if (mainForm != null && !mainForm.IsDisposed)
        {
            mainForm.ForceClose();
        }
        Application.Exit();
    }
}
