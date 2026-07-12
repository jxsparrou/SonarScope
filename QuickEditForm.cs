using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Net;
using System.Threading;
using System.Collections.Generic;
using System.Globalization;

public class QuickEditForm : Form
{
    private TrayApplicationContext context;
    private SonarApiClient api;
    private List<QuickEditRow> rows = new List<QuickEditRow>();
    private string activeOutputDeviceId = "";
    
    public QuickEditForm(string sonarPort, TrayApplicationContext context)
    {
        this.context = context;
        this.api = context.ApiClient;
        this.FormBorderStyle = FormBorderStyle.None;
        this.ShowInTaskbar = false;
        this.BackColor = Color.FromArgb(20, 22, 30);
        this.ClientSize = new Size(250, 223); // Expanded height to 223 for device slider
        this.StartPosition = FormStartPosition.Manual;
        
        Point mousePos = Cursor.Position;
        Screen screen = Screen.FromPoint(mousePos);
        int x = mousePos.X - Width / 2;
        int y = mousePos.Y - Height - 12;
        
        x = Math.Max(screen.WorkingArea.Left, Math.Min(screen.WorkingArea.Right - Width, x));
        y = Math.Max(screen.WorkingArea.Top, Math.Min(screen.WorkingArea.Bottom - Height, y));
        this.Location = new Point(x, y);
        
        InitializeControls();
        
        this.Deactivate += (s, e) => this.Close();
    }
    
    private void InitializeControls()
    {
        Label lblTitle = new Label();
        lblTitle.Text = "QUICK MIXER";
        lblTitle.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        lblTitle.ForeColor = Color.FromArgb(100, 110, 120);
        lblTitle.Location = new Point(10, 6);
        lblTitle.AutoSize = true;
        this.Controls.Add(lblTitle);
        
        Panel pnlSep = new Panel();
        pnlSep.Size = new Size(230, 1);
        pnlSep.Location = new Point(10, 22);
        pnlSep.BackColor = Color.FromArgb(42, 46, 57);
        this.Controls.Add(pnlSep);
        
        AddRow("master", "Master", Color.FromArgb(127, 0, 255), 28);
        AddRow("game", "Game", Color.FromArgb(0, 200, 83), 66);
        AddRow("chatRender", "Chat", Color.FromArgb(0, 176, 255), 104);
        AddRow("media", "Media", Color.FromArgb(255, 64, 129), 142);
        
        // Second separator separating the virtual audio channels from the physical audio output device
        Panel pnlSep2 = new Panel();
        pnlSep2.Size = new Size(230, 1);
        pnlSep2.Location = new Point(10, 171);
        pnlSep2.BackColor = Color.FromArgb(42, 46, 57);
        this.Controls.Add(pnlSep2);
        
        // Output device volume slider row at the bottom (slate-grey hardware accent)
        AddRow("device", "Device", Color.FromArgb(100, 116, 139), 180);
        
        LoadInitialStates();
        
        this.Paint += (s, e) => {
            using (Pen borderPen = new Pen(Color.FromArgb(42, 46, 57), 1))
            {
                e.Graphics.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
            }
            
            using (var brush = new System.Drawing.Drawing2D.LinearGradientBrush(
                new Point(0, 0), new Point(this.Width, 0),
                Color.FromArgb(127, 0, 255), Color.FromArgb(0, 210, 255)))
            {
                using (Pen glowPen = new Pen(brush, 2))
                {
                    e.Graphics.DrawLine(glowPen, 0, 0, this.Width, 0);
                }
            }
        };
    }
    
    private void AddRow(string channel, string displayName, Color accent, int y)
    {
        Label lblName = new Label();
        lblName.Text = displayName;
        lblName.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        lblName.ForeColor = accent;
        lblName.Location = new Point(10, y + 3);
        lblName.Size = new Size(50, 18);
        lblName.AutoEllipsis = true;
        this.Controls.Add(lblName);
        
        GlowingHorizontalSlider slider = new GlowingHorizontalSlider();
        slider.FilledColor = accent;
        slider.Location = new Point(65, y);
        slider.Size = new Size(110, 20);
        this.Controls.Add(slider);
        
        MuteButton btnMute = new MuteButton();
        btnMute.AccentColor = accent;
        btnMute.Location = new Point(185, y - 2);
        btnMute.Size = new Size(24, 24);
        this.Controls.Add(btnMute);
        
        Label lblVal = new Label();
        lblVal.Text = "0%";
        lblVal.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        lblVal.ForeColor = Color.FromArgb(143, 156, 174);
        lblVal.Location = new Point(214, y + 3);
        lblVal.Size = new Size(32, 18);
        lblVal.TextAlign = ContentAlignment.MiddleLeft;
        this.Controls.Add(lblVal);
        
        var row = new QuickEditRow {
            Channel = channel,
            LabelControl = lblName,
            Slider = slider,
            BtnMute = btnMute,
            LblValue = lblVal
        };
        
        slider.ValueChanged += (s, e) => {
            lblVal.Text = slider.Value + "%";
        };
        
        slider.Scroll += (s, e) => {
            if (channel == "device")
            {
                if (!string.IsNullOrEmpty(activeOutputDeviceId) && activeOutputDeviceId != "none")
                {
                    string activeId = activeOutputDeviceId;
                    float volVal = slider.Value / 100f;
                    ThreadPool.QueueUserWorkItem((state) => {
                        AudioDeviceVolume.SetDeviceVolume(activeId, volVal);
                    });
                }
            }
            else
            {
                api.SendVolumeUpdate(channel, slider.Value);
            }
        };
        
        btnMute.Click += (s, e) => {
            bool targetMute = !btnMute.Muted;
            btnMute.Muted = targetMute;
            if (channel == "device")
            {
                if (!string.IsNullOrEmpty(activeOutputDeviceId) && activeOutputDeviceId != "none")
                {
                    string activeId = activeOutputDeviceId;
                    ThreadPool.QueueUserWorkItem((state) => {
                        AudioDeviceVolume.SetDeviceMute(activeId, targetMute);
                    });
                }
            }
            else
            {
                api.SendMuteUpdate(channel, targetMute);
            }
        };
        
        // HOVER SCROLL SUPPORT
        MouseEventHandler rowScroll = (s, ev) => {
            int step = (ev.Delta > 0) ? 2 : -2;
            slider.Value = Math.Max(0, Math.Min(100, slider.Value + step));
            if (channel == "device")
            {
                if (!string.IsNullOrEmpty(activeOutputDeviceId) && activeOutputDeviceId != "none")
                {
                    string activeId = activeOutputDeviceId;
                    float volVal = slider.Value / 100f;
                    ThreadPool.QueueUserWorkItem((state) => {
                        AudioDeviceVolume.SetDeviceVolume(activeId, volVal);
                    });
                }
            }
            else
            {
                api.SendVolumeUpdate(channel, slider.Value);
            }
        };
        
        EventHandler rowEnter = (s, ev) => {
            slider.Focus();
        };
        
        lblName.MouseEnter += rowEnter; lblName.MouseWheel += rowScroll;
        slider.MouseEnter += rowEnter; slider.MouseWheel += rowScroll;
        btnMute.MouseEnter += rowEnter; btnMute.MouseWheel += rowScroll;
        lblVal.MouseEnter += rowEnter; lblVal.MouseWheel += rowScroll;
        
        rows.Add(row);
    }
    
    private void LoadInitialStates()
    {
        ThreadPool.QueueUserWorkItem((state) => {
            try
            {
                // If port discovery is not finished at startup, trigger it now in the background!
                if (string.IsNullOrEmpty(context.sonarPort))
                {
                    context.DiscoverSonarPort();
                }

                if (string.IsNullOrEmpty(context.sonarPort))
                {
                    // Still offline, disable controls cleanly
                    if (this.IsDisposed || !this.IsHandleCreated) return;
                    try
                    {
                        this.BeginInvoke((Action)delegate {
                            if (this.IsDisposed) return;
                            foreach (var row in rows)
                            {
                                row.Slider.Enabled = false;
                                row.BtnMute.Enabled = false;
                            }
                        });
                    }
                    catch {}
                    return;
                }

                string redirJson = api.MakeSonarRequest("GET", "/ClassicRedirections");
                string listJson = api.MakeSonarRequest("GET", "/FallbackSettings/lists");
                
                string activeDevId = api.ParseRedirection(redirJson, "game");
                string friendlyName = "Device";
                if (activeDevId != null && activeDevId != "none")
                {
                    friendlyName = api.ParseFriendlyNameFromList(listJson, "game", activeDevId);
                }
                
                string volJson = api.MakeSonarRequest("GET", "/volumeSettings/classic");
                
                // Fetch COM values on the background thread!
                float deviceVol = -1f;
                bool deviceMuted = false;
                if (activeDevId != null && activeDevId != "none")
                {
                    deviceVol = AudioDeviceVolume.GetDeviceVolume(activeDevId);
                    deviceMuted = AudioDeviceVolume.GetDeviceMute(activeDevId);
                }
                
                if (this.IsDisposed || !this.IsHandleCreated) return;
                
                try
                {
                    this.BeginInvoke((Action)delegate {
                        if (this.IsDisposed) return;
                        activeOutputDeviceId = activeDevId;
                        
                        foreach (var row in rows)
                        {
                            if (row.Channel == "device")
                            {
                                row.LabelControl.Text = friendlyName;
                                if (activeDevId != null && activeDevId != "none")
                                {
                                    if (deviceVol >= 0)
                                    {
                                        row.Slider.Value = (int)(deviceVol * 100);
                                        row.LblValue.Text = row.Slider.Value + "%";
                                        row.BtnMute.Muted = deviceMuted;
                                        row.Slider.Enabled = true;
                                        row.BtnMute.Enabled = true;
                                    }
                                    else
                                    {
                                        row.Slider.Enabled = false;
                                        row.BtnMute.Enabled = false;
                                    }
                                }
                                else
                                {
                                    row.Slider.Value = 0;
                                    row.LblValue.Text = "0%";
                                    row.Slider.Enabled = false;
                                    row.BtnMute.Enabled = false;
                                }
                            }
                            else
                            {
                                float vol = api.ParseVolume(volJson, row.Channel);
                                bool muted = api.ParseMute(volJson, row.Channel);
                                
                                row.Slider.Value = (int)(vol * 100);
                                row.LblValue.Text = row.Slider.Value + "%";
                                row.BtnMute.Muted = muted;
                            }
                        }
                    });
                }
                catch {}
            }
            catch (Exception ex)
            {
                Program.Log("QuickEdit init error: " + ex.Message);
            }
        });
    }
}
