using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Net;
using System.Threading;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Globalization;

public class ControllerForm : Form
{
    private TrayApplicationContext context;
    private SonarApiClient api;
    private bool forceClose = false;
    private System.Windows.Forms.Timer pollTimer;
    private bool isPolling = false;
    private int pollTickCount = 0;
    
    // UI Elements
    private Panel headerPanel;
    private Label lblTitle;
    private Panel pnlStatusIndicator;
    private Label lblStatusText;
    
    private List<MixerCard> mixerCards = new List<MixerCard>();
    
    // ChatMix elements
    private ChatMixPanel pnlChatMix;
    private ChatMixSlider sliderChatMix;
    private bool isDraggingChatMix = false;
    
    private Dictionary<string, List<FallbackDevice>> fallbackDevices = new Dictionary<string, List<FallbackDevice>>();

    private static readonly Font OutputsInputFont = new Font("Segoe UI", 7F, FontStyle.Bold);
    
    public ControllerForm(string sonarPort, string ggAddress, TrayApplicationContext context)
    {
        this.context = context;
        this.api = context.ApiClient;
        
        InitializeComponent();
    }
    
    protected override void OnLoad(EventArgs e)
    {
        Program.Log("ControllerForm OnLoad starting...");
        base.OnLoad(e);
        Program.Log("ControllerForm OnLoad base called, triggering LoadDevices...");
        LoadDevices();
        Program.Log("ControllerForm OnLoad finished.");
        
        pollTimer = new System.Windows.Forms.Timer();
        pollTimer.Interval = 1500;
        pollTimer.Tick += PollTimer_Tick;
        pollTimer.Start();
    }
    
    private void InitializeComponent()
    {
        this.Text = "SonarScope";
        this.ClientSize = new Size(712, 475); 
        this.BackColor = Color.FromArgb(17, 19, 26);
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        
        try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        
        // Header
        headerPanel = new Panel();
        headerPanel.Size = new Size(672, 40);
        headerPanel.Location = new Point(20, 12);
        headerPanel.BackColor = Color.Transparent;
        this.Controls.Add(headerPanel);
        
        lblTitle = new Label();
        lblTitle.Text = "SONAR CONTROLLER";
        lblTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblTitle.ForeColor = Color.FromArgb(245, 246, 248);
        lblTitle.AutoSize = true;
        lblTitle.Location = new Point(0, 8);
        headerPanel.Controls.Add(lblTitle);
        
        pnlStatusIndicator = new Panel();
        pnlStatusIndicator.Size = new Size(8, 8);
        pnlStatusIndicator.Location = new Point(480, 16);
        pnlStatusIndicator.BackColor = Color.FromArgb(16, 185, 129);
        headerPanel.Controls.Add(pnlStatusIndicator);
        
        lblStatusText = new Label();
        lblStatusText.Text = "Connected to SteelSeries Sonar";
        lblStatusText.Font = new Font("Segoe UI", 8.5F);
        lblStatusText.ForeColor = Color.FromArgb(143, 156, 174);
        lblStatusText.Location = new Point(492, 13);
        lblStatusText.AutoSize = true;
        headerPanel.Controls.Add(lblStatusText);
        
        // Channel Grid Cards
        CreateMixerCard("master", "Master", Color.FromArgb(127, 0, 255), "master", 10, 60);
        CreateMixerCard("game", "Game", Color.FromArgb(0, 200, 83), "game", 150, 60);
        CreateMixerCard("chatRender", "Chat", Color.FromArgb(0, 176, 255), "chat", 290, 60);
        CreateMixerCard("media", "Media", Color.FromArgb(255, 64, 129), "media", 430, 60);
        CreateMixerCard("chatCapture", "Mic", Color.FromArgb(255, 171, 0), "mic", 570, 60);
        
        // ChatMix Slider at bottom center
        sliderChatMix = new ChatMixSlider();
        sliderChatMix.Scroll += (s, ev) => {
            api.SendChatMixUpdate(sliderChatMix.Value);
            isDraggingChatMix = false;
        };
        sliderChatMix.MouseDown += (s, ev) => {
            isDraggingChatMix = true;
        };
        
        pnlChatMix = new ChatMixPanel(sliderChatMix);
        pnlChatMix.Location = new Point(186, 385);
        this.Controls.Add(pnlChatMix);
        
        this.Paint += (s, e) => {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            
            // Glow border at top of form
            using (var brush = new System.Drawing.Drawing2D.LinearGradientBrush(
                new Point(0, 0), new Point(this.Width, 0),
                Color.FromArgb(127, 0, 255), Color.FromArgb(0, 210, 255)))
            {
                using (Pen glowPen = new Pen(brush, 2))
                {
                    g.DrawLine(glowPen, 0, 0, this.Width, 0);
                }
            }
            
            // Line 1: Separator between Master and Game (Center of gap at X=145)
            using (Pen sepPen = new Pen(Color.FromArgb(42, 46, 57), 2))
            {
                g.DrawLine(sepPen, 145, 48, 145, 372);
            }
            
            // Line 2: Separator between Media and Mic (Center of gap at X=565)
            using (Pen sepPen = new Pen(Color.FromArgb(42, 46, 57), 2))
            {
                g.DrawLine(sepPen, 565, 48, 565, 372);
            }
            
            // Group Labels
            using (Brush textBrush = new SolidBrush(Color.FromArgb(85, 95, 105)))
            {
                g.DrawString("OUTPUTS", OutputsInputFont, textBrush, 150, 46);
                g.DrawString("INPUT", OutputsInputFont, textBrush, 570, 46);
            }
        };
    }
    
    private void CreateMixerCard(string channelName, string friendlyName, Color accentColor, string iconType, int x, int y)
    {
        Panel pnl = CreateCardPanel(130, 310, x, y);
        
        // 1. Header with custom icon and colored title
        ChannelHeader header = new ChannelHeader();
        header.Title = friendlyName;
        header.AccentColor = accentColor;
        header.IconType = iconType;
        header.Location = new Point(5, 10);
        pnl.Controls.Add(header);
        
        // Mixer Card Reference Object
        var mCard = new MixerCard
        {
            ChannelName = channelName,
            Panel = pnl,
            IsDragging = false
        };
        
        // Master does not support presets or physical device routing
        if (channelName != "master")
        {
            // 2. Clickable Device swapper box
            Panel pnlDevice = new Panel();
            pnlDevice.Size = new Size(120, 22);
            pnlDevice.Location = new Point(5, 44);
            pnlDevice.BackColor = Color.FromArgb(11, 12, 16);
            pnlDevice.Cursor = Cursors.Hand;
            
            Label lblDevice = new Label();
            lblDevice.Text = "None / Default";
            lblDevice.Font = new Font("Segoe UI", 7F, FontStyle.Bold);
            lblDevice.ForeColor = Color.FromArgb(143, 156, 174);
            lblDevice.Location = new Point(12, 3);
            lblDevice.Size = new Size(72, 16);
            lblDevice.AutoEllipsis = true;
            lblDevice.Cursor = Cursors.Hand;
            
            Label lblDeviceVol = new Label();
            lblDeviceVol.Text = "";
            lblDeviceVol.Font = new Font("Segoe UI", 6.5F, FontStyle.Bold);
            lblDeviceVol.ForeColor = Color.FromArgb(110, 120, 130);
            lblDeviceVol.Location = new Point(86, 4);
            lblDeviceVol.Size = new Size(32, 14);
            lblDeviceVol.TextAlign = ContentAlignment.MiddleRight;
            lblDeviceVol.Cursor = Cursors.Hand;
            lblDeviceVol.Visible = false;
            
            pnlDevice.Controls.Add(lblDevice);
            pnlDevice.Controls.Add(lblDeviceVol);
            pnl.Controls.Add(pnlDevice);
            
            mCard.LblDevice = lblDevice;
            mCard.LblDeviceVol = lblDeviceVol;
            mCard.PnlDevice = pnlDevice;
            
            // Custom Paint for the Swapper Box to draw the thin border and green/grey dot
            pnlDevice.Paint += (s, e) => {
                using (Pen p = new Pen(Color.FromArgb(42, 46, 57), 1))
                {
                    e.Graphics.DrawRectangle(p, 0, 0, pnlDevice.Width - 1, pnlDevice.Height - 1);
                }
                
                Color dotColor = (mCard.ActiveDeviceId == "none" || string.IsNullOrEmpty(mCard.ActiveDeviceId)) 
                    ? Color.FromArgb(60, 64, 75) 
                    : Color.FromArgb(0, 200, 83); // Green if routed
                
                using (Brush b = new SolidBrush(dotColor))
                {
                    e.Graphics.FillEllipse(b, 4, 8, 4, 4);
                }
            };
            
            // Direct click handlers for the whole box
            pnlDevice.Click += (s, e) => ShowDeviceMenu(channelName, pnlDevice);
            lblDevice.Click += (s, e) => ShowDeviceMenu(channelName, pnlDevice);
            lblDeviceVol.Click += (s, e) => ShowDeviceMenu(channelName, pnlDevice);
            
            // Hover Mouse Scroll to change the physical device volume directly!
            MouseEventHandler deviceScrollHandler = (s, ev) => {
                if (string.IsNullOrEmpty(mCard.ActiveDeviceId) || mCard.ActiveDeviceId == "none") return;
                string activeId = mCard.ActiveDeviceId;
                int delta = ev.Delta;
                ThreadPool.QueueUserWorkItem((state) => {
                    float currentVol = AudioDeviceVolume.GetDeviceVolume(activeId);
                    if (currentVol < 0) return;
                    float step = (delta > 0) ? 0.02f : -0.02f;
                    float newVol = Math.Max(0f, Math.Min(1f, currentVol + step));
                    AudioDeviceVolume.SetDeviceVolume(activeId, newVol);
                    try
                    {
                        this.BeginInvoke((Action)delegate {
                            if (this.IsDisposed) return;
                            lblDeviceVol.Text = (int)(newVol * 100) + "%";
                            if (mCard.DeviceSlider != null)
                            {
                                mCard.DeviceSlider.Value = (int)(newVol * 100);
                            }
                        });
                    }
                    catch {}
                });
            };
            
            pnlDevice.MouseWheel += deviceScrollHandler;
            lblDevice.MouseWheel += deviceScrollHandler;
            lblDeviceVol.MouseWheel += deviceScrollHandler;
            
            // 2.5. Dedicated Horizontal Slider for Physical Device Volume (just below the swapper)
            GlowingHorizontalSlider devSlider = new GlowingHorizontalSlider();
            devSlider.FilledColor = Color.FromArgb(100, 116, 139); // Slate grey to denote hardware level
            devSlider.Location = new Point(5, 70);
            devSlider.Size = new Size(120, 20);
            pnl.Controls.Add(devSlider);
            mCard.DeviceSlider = devSlider;
            
            devSlider.Scroll += (s, ev) => {
                if (!string.IsNullOrEmpty(mCard.ActiveDeviceId) && mCard.ActiveDeviceId != "none")
                {
                    string activeId = mCard.ActiveDeviceId;
                    float volVal = devSlider.Value / 100f;
                    ThreadPool.QueueUserWorkItem((state) => {
                        AudioDeviceVolume.SetDeviceVolume(activeId, volVal);
                    });
                    lblDeviceVol.Text = devSlider.Value + "%";
                }
            };
            devSlider.MouseWheel += deviceScrollHandler; // scroll over slider also adjusts it
            
            // 3. EQ / Profile Indicator label (shifted down to Y = 94)
            Label lblPreset = new Label();
            lblPreset.Text = "EQ: Custom";
            lblPreset.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
            lblPreset.ForeColor = Color.FromArgb(85, 95, 105);
            lblPreset.Location = new Point(5, 94);
            lblPreset.Size = new Size(120, 20);
            lblPreset.TextAlign = ContentAlignment.TopCenter;
            pnl.Controls.Add(lblPreset);
            mCard.LblPreset = lblPreset;
        }
        
        // 4. Custom vertical slider
        GlowingVerticalSlider slider = new GlowingVerticalSlider();
        slider.FilledColor = accentColor;
        if (channelName == "master")
        {
            slider.Location = new Point(45, 110);
            slider.Size = new Size(40, 150);
        }
        else
        {
            // Shrunk to 135px to leave room for device volume slider
            slider.Location = new Point(45, 120);
            slider.Size = new Size(40, 135);
        }
        pnl.Controls.Add(slider);
        mCard.Slider = slider;
        
        // 5. Mute Button & Volume Badge
        MuteButton btnMute = new MuteButton();
        btnMute.AccentColor = accentColor;
        btnMute.Location = new Point(27, 270);
        btnMute.Size = new Size(26, 26);
        btnMute.Click += (s, e) => ToggleMute(channelName, btnMute);
        pnl.Controls.Add(btnMute);
        mCard.BtnMute = btnMute;
        
        Label valBadge = new Label();
        valBadge.Text = "0%";
        valBadge.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        valBadge.ForeColor = Color.FromArgb(143, 156, 174);
        valBadge.Location = new Point(59, 273);
        valBadge.Size = new Size(40, 20);
        valBadge.TextAlign = ContentAlignment.MiddleLeft;
        pnl.Controls.Add(valBadge);
        mCard.LblValue = valBadge;
        
        slider.ValueChanged += (s, e) => {
            valBadge.Text = slider.Value + "%";
        };
        slider.Scroll += (s, e) => {
            api.SendVolumeUpdate(channelName, slider.Value);
            mCard.IsDragging = false;
        };
        slider.MouseDown += (s, e) => {
            mCard.IsDragging = true;
        };
        
        // HOVER SCROLL SUPPORT (Adjusts virtual mixer channel volume)
        MouseEventHandler scrollHandler = (s, ev) => {
            int step = (ev.Delta > 0) ? 2 : -2;
            slider.Value = Math.Max(0, Math.Min(100, slider.Value + step));
            api.SendVolumeUpdate(channelName, slider.Value);
        };
        
        EventHandler enterHandler = (s, ev) => {
            pnl.Focus();
        };
        
        pnl.MouseEnter += enterHandler;
        header.MouseEnter += enterHandler; header.MouseWheel += scrollHandler;
        slider.MouseEnter += enterHandler; slider.MouseWheel += scrollHandler;
        btnMute.MouseEnter += enterHandler; btnMute.MouseWheel += scrollHandler;
        valBadge.MouseEnter += enterHandler; valBadge.MouseWheel += scrollHandler;
        
        if (channelName != "master")
        {
            var pnlDevice = mCard.PnlDevice;
            var lblDevice = mCard.LblDevice;
            if (pnlDevice != null) { pnlDevice.MouseEnter += enterHandler; }
            if (lblDevice != null) { lblDevice.MouseEnter += enterHandler; }
        }
        
        mixerCards.Add(mCard);
    }
    
    private Panel CreateCardPanel(int w, int h, int x, int y)
    {
        Panel p = new Panel();
        p.Size = new Size(w, h);
        p.Location = new Point(x, y);
        p.BackColor = Color.FromArgb(24, 27, 36);
        this.Controls.Add(p);
        
        p.Paint += (s, e) => {
            using (Pen borderPen = new Pen(Color.FromArgb(42, 46, 57), 1))
            {
                e.Graphics.DrawRectangle(borderPen, 0, 0, p.Width - 1, p.Height - 1);
            }
        };
        
        return p;
    }
    
    public MixerCard GetMixerCard(string channelName)
    {
        return mixerCards.Find(c => c.ChannelName == channelName);
    }
    
    public void TriggerDeviceRedirect(string channelName, string deviceId, string deviceName)
    {
        RedirectDevice(channelName, deviceId, deviceName);
    }
    
    private void ShowDeviceMenu(string channelName, Panel pnlDevice)
    {
        ContextMenu menu = new ContextMenu();
        
        MenuItem defItem = new MenuItem("None / Default", (s, ev) => {
            RedirectDevice(channelName, "none", "None / Default");
        });
        menu.MenuItems.Add(defItem);
        
        var mCard = mixerCards.Find(c => c.ChannelName == channelName);
        string activeId = mCard != null ? mCard.ActiveDeviceId : null;
        
        if (activeId == "none" || string.IsNullOrEmpty(activeId))
        {
            defItem.Checked = true;
        }
        
        string apiKey = channelName;
        if (channelName == "master") apiKey = "game";
        
        if (fallbackDevices.ContainsKey(apiKey))
        {
            foreach (var dev in fallbackDevices[apiKey])
            {
                if (dev.IsExcluded) continue;
                
                MenuItem item = new MenuItem(dev.Label, (s, ev) => {
                    RedirectDevice(channelName, dev.Id, dev.Label);
                });
                if (dev.Id == activeId)
                {
                    item.Checked = true;
                }
                menu.MenuItems.Add(item);
            }
        }
        
        menu.Show(pnlDevice, new Point(0, pnlDevice.Height));
    }
    
    private void RedirectDevice(string channel, string deviceId, string deviceName)
    {
        var mCard = mixerCards.Find(c => c.ChannelName == channel);
        if (mCard != null)
        {
            mCard.ActiveDeviceId = deviceId;
            mCard.LblDevice.Text = deviceName;
            mCard.LblDevice.ForeColor = (deviceId == "none") ? Color.FromArgb(143, 156, 174) : Color.White;
            
            if (deviceId != "none" && !string.IsNullOrEmpty(deviceId))
            {
                float devVol = AudioDeviceVolume.GetDeviceVolume(deviceId);
                if (devVol >= 0)
                {
                    mCard.LblDeviceVol.Text = (int)(devVol * 100) + "%";
                    mCard.LblDeviceVol.Visible = true;
                    if (mCard.DeviceSlider != null)
                    {
                        mCard.DeviceSlider.Value = (int)(devVol * 100);
                        mCard.DeviceSlider.Visible = true;
                    }
                }
                else
                {
                    mCard.LblDeviceVol.Visible = false;
                    if (mCard.DeviceSlider != null) mCard.DeviceSlider.Visible = false;
                }
            }
            else
            {
                mCard.LblDeviceVol.Visible = false;
                if (mCard.DeviceSlider != null) mCard.DeviceSlider.Visible = false;
            }
            
            mCard.PnlDevice.Invalidate(); 
        }
        
        api.RedirectDevice(channel, deviceId);
    }
    
    private void LoadDevices()
    {
        Program.Log("LoadDevices starting...");
        ThreadPool.QueueUserWorkItem((state) => {
            try
            {
                Program.Log("LoadDevices thread: Checking context.sonarPort...");
                if (string.IsNullOrEmpty(context.sonarPort))
                {
                    Program.Log("LoadDevices thread: Port is empty, invoking DiscoverSonarPort...");
                    context.DiscoverSonarPort();
                }
                
                if (string.IsNullOrEmpty(context.sonarPort))
                {
                    Program.Log("LoadDevices thread: Port is still empty after discovery. Aborting LoadDevices.");
                    if (this.IsDisposed || !this.IsHandleCreated) return;
                    try
                    {
                        this.BeginInvoke((Action)delegate {
                            if (this.IsDisposed) return;
                            UpdateConnectionState(false);
                        });
                    }
                    catch {}
                    return;
                }
                
                Program.Log("LoadDevices thread: Fetching fallback lists...");
                string json = api.MakeSonarRequest("GET", "/FallbackSettings/lists");
                Program.Log("LoadDevices thread: Fallback lists received, parsing...");
                var dict = api.ParseFallbackLists(json);
                
                if (this.IsDisposed || !this.IsHandleCreated) return;
                
                Program.Log("LoadDevices thread: Invoking UI update with fallback devices...");
                this.BeginInvoke((Action)delegate {
                    Program.Log("LoadDevices UI delegate starting...");
                    if (this.IsDisposed) return;
                    this.fallbackDevices = dict;
                    Program.Log("LoadDevices UI delegate: Triggering PollTimer_Tick...");
                    PollTimer_Tick(null, null);
                    Program.Log("LoadDevices UI delegate finished.");
                });
            }
            catch (Exception ex)
            {
                Program.Log("LoadDevices thread exception: " + ex.Message);
            }
        });
    }
    
    private void PollTimer_Tick(object sender, EventArgs e)
    {
        if (isPolling) return;

        // Reduce background polling when form is hidden
        if (!this.Visible && pollTickCount % 4 != 0)
        {
            pollTickCount++;
            return;
        }

        isPolling = true;
        pollTickCount++;
        
        ThreadPool.QueueUserWorkItem((state) => {
            try
            {
                string volumeData = api.MakeSonarRequest("GET", "/volumeSettings/classic");
                string chatMixData = api.MakeSonarRequest("GET", "/chatMix");
                string redirectData = api.MakeSonarRequest("GET", "/ClassicRedirections");

                string configData = null;
                string fbListData = null;
                if (pollTickCount % 20 == 0)
                {
                    configData = api.MakeSonarRequest("GET", "/Configs/selected");
                    fbListData = api.MakeSonarRequest("GET", "/FallbackSettings/lists");
                }
                
                // Fetch physical volumes on background thread!
                var physicalVolumes = new Dictionary<string, float>();
                if (redirectData != null)
                {
                    foreach (var card in mixerCards)
                    {
                        if (card.PnlDevice == null) continue;
                        string redirId = card.ChannelName;
                        if (card.ChannelName == "chatRender") redirId = "chat";
                        else if (card.ChannelName == "chatCapture") redirId = "mic";
                        
                        string activeDevId = api.ParseRedirection(redirectData, redirId);
                        if (activeDevId != null && activeDevId != "none" && !string.IsNullOrEmpty(activeDevId))
                        {
                            float vol = AudioDeviceVolume.GetDeviceVolume(activeDevId);
                            physicalVolumes[card.ChannelName] = vol;
                        }
                    }
                }
                
                if (this.IsDisposed || !this.IsHandleCreated) return;
                
                try
                {
                    this.BeginInvoke((Action)delegate {
                        if (this.IsDisposed) return;
                        
                        if (fbListData != null)
                        {
                            var dict = api.ParseFallbackLists(fbListData);
                            if (dict != null && dict.Count > 0)
                            {
                                this.fallbackDevices = dict;
                            }
                        }
                        
                        UpdateUI(volumeData, chatMixData, redirectData, configData, physicalVolumes);
                        UpdateConnectionState(true);
                        isPolling = false;
                    });
                }
                catch
                {
                    isPolling = false;
                }
            }
            catch (Exception ex)
            {
                Program.Log("Polling error: " + ex.Message);
                if (this.IsDisposed || !this.IsHandleCreated) return;
                try
                {
                    this.BeginInvoke((Action)delegate {
                        if (this.IsDisposed) return;
                        UpdateConnectionState(false);
                        isPolling = false;
                    });
                }
                catch
                {
                    isPolling = false;
                }
            }
        });
    }
    
    private void UpdateConnectionState(bool connected)
    {
        if (connected)
        {
            pnlStatusIndicator.BackColor = Color.FromArgb(16, 185, 129);
            lblStatusText.Text = "Connected to SteelSeries Sonar";
            lblStatusText.ForeColor = Color.FromArgb(143, 156, 174);
        }
        else
        {
            pnlStatusIndicator.BackColor = Color.FromArgb(239, 68, 68);
            lblStatusText.Text = "SteelSeries GG disconnected / offline";
            lblStatusText.ForeColor = Color.FromArgb(239, 68, 68);
        }
    }
    
    private void UpdateUI(string volumeData, string chatMixJson, string redirectionsJson, string configsJson, Dictionary<string, float> physicalVolumes)
    {
        // 1. Volumes and Mutes
        foreach (var card in mixerCards)
        {
            if (card.IsDragging) continue;
            
            float vol = api.ParseVolume(volumeData, card.ChannelName);
            bool muted = api.ParseMute(volumeData, card.ChannelName);
            
            card.Slider.Value = (int)(vol * 100);
            card.LblValue.Text = card.Slider.Value + "%";
            card.BtnMute.Muted = muted;
        }
        
        // 2. ChatMix
        if (!isDraggingChatMix && chatMixJson != null)
        {
            float balance = api.ParseChatMix(chatMixJson);
            sliderChatMix.Value = (int)(balance * 100);
        }
        
        // 3. Redirections & Device Volumes
        if (redirectionsJson != null)
        {
            foreach (var card in mixerCards)
            {
                if (card.PnlDevice == null) continue; // Skip master
                
                string redirId = card.ChannelName;
                if (card.ChannelName == "chatRender") redirId = "chat";
                else if (card.ChannelName == "chatCapture") redirId = "mic";
                
                string activeDevId = api.ParseRedirection(redirectionsJson, redirId);
                
                if (activeDevId != null)
                {
                    card.ActiveDeviceId = activeDevId;
                    
                    string apiKey = card.ChannelName;
                    if (card.ChannelName == "master") apiKey = "game";
                    
                    string friendlyName = "None / Default";
                    if (fallbackDevices.ContainsKey(apiKey))
                    {
                        var dev = fallbackDevices[apiKey].Find(d => d.Id == activeDevId);
                        if (dev != null)
                        {
                            friendlyName = dev.Label;
                        }
                    }
                    
                    card.LblDevice.Text = friendlyName;
                    card.LblDevice.ForeColor = (activeDevId == "none") ? Color.FromArgb(143, 156, 174) : Color.White;
                    
                    // Update Physical Device Volume Badge & Slider
                    if (activeDevId != "none" && !string.IsNullOrEmpty(activeDevId))
                    {
                        float devVol = -1f;
                        float parsedVol;
                        if (physicalVolumes.TryGetValue(card.ChannelName, out parsedVol))
                        {
                            devVol = parsedVol;
                        }
                        
                        if (devVol >= 0)
                        {
                            card.LblDeviceVol.Text = (int)(devVol * 100) + "%";
                            card.LblDeviceVol.Visible = true;
                            if (card.DeviceSlider != null)
                            {
                                card.DeviceSlider.Value = (int)(devVol * 100);
                                card.DeviceSlider.Visible = true;
                            }
                        }
                        else
                        {
                            card.LblDeviceVol.Visible = false;
                            if (card.DeviceSlider != null) card.DeviceSlider.Visible = false;
                        }
                    }
                    else
                    {
                        card.LblDeviceVol.Visible = false;
                        if (card.DeviceSlider != null) card.DeviceSlider.Visible = false;
                    }
                }
                else
                {
                    card.ActiveDeviceId = "none";
                    card.LblDevice.Text = "None / Default";
                    card.LblDevice.ForeColor = Color.FromArgb(143, 156, 174);
                    card.LblDeviceVol.Visible = false;
                    if (card.DeviceSlider != null) card.DeviceSlider.Visible = false;
                }
                card.PnlDevice.Invalidate(); 
            }
        }
        
        // 4. EQ Profiles
        if (configsJson != null)
        {
            foreach (var card in mixerCards)
            {
                if (card.LblPreset == null) continue;
                string presetName = api.ParseConfigName(configsJson, card.ChannelName);
                card.LblPreset.Text = "EQ: " + presetName;
            }
        }
    }
    
    private void ToggleMute(string channel, MuteButton btn)
    {
        bool targetMute = !btn.Muted;
        btn.Muted = targetMute; // instant feedback
        api.SendMuteUpdate(channel, targetMute);
    }
    
    public void ForceClose()
    {
        forceClose = true;
        this.Close();
    }
    
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!forceClose && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            this.Hide();
        }
        else
        {
            if (pollTimer != null)
            {
                pollTimer.Stop();
                pollTimer.Dispose();
            }
            base.OnFormClosing(e);
        }
    }
}
