using System.Windows.Forms;
using System.Drawing;

public class QuickEditRow
{
    public string Channel { get; set; }
    public Label LabelControl { get; set; }
    public GlowingHorizontalSlider Slider { get; set; }
    public MuteButton BtnMute { get; set; }
    public Label LblValue { get; set; }
}

public class MixerCard
{
    public string ChannelName { get; set; }
    public Panel Panel { get; set; }
    public MuteButton BtnMute { get; set; }
    public Label LblDevice { get; set; }
    public Label LblDeviceVol { get; set; }
    public Panel PnlDevice { get; set; }
    public Label LblPreset { get; set; }
    public GlowingVerticalSlider Slider { get; set; }
    public GlowingHorizontalSlider DeviceSlider { get; set; }
    public Label LblValue { get; set; }
    public bool IsDragging { get; set; }
    public string ActiveDeviceId { get; set; }
}

public class FallbackDevice
{
    public string Label { get; set; }
    public string Id { get; set; }
    public bool IsExcluded { get; set; }
}
