using System;
using System.Drawing;
using System.Windows.Forms;

public class GlowingHorizontalSlider : Control
{
    private int _value = 0;
    private bool _isDragging = false;
    private Color _filledColor = Color.FromArgb(0, 176, 255);
    
    public int Value
    {
        get { return _value; }
        set
        {
            int newVal = Math.Max(0, Math.Min(100, value));
            if (_value != newVal)
            {
                _value = newVal;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }
    }
    
    public Color FilledColor
    {
        get { return _filledColor; }
        set { _filledColor = value; Invalidate(); }
    }
    
    public event EventHandler ValueChanged;
    public event EventHandler Scroll;
    
    public GlowingHorizontalSlider()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer | ControlStyles.OptimizedDoubleBuffer, true);
        Width = 110;
        Height = 20;
    }
    
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        
        int padding = 8;
        int trackHeight = 3;
        int thumbW = 8;
        int thumbH = 14;
        
        int trackY = (Height - trackHeight) / 2;
        int trackWidth = Width - (padding * 2);
        
        using (Brush bgTrack = new SolidBrush(Color.FromArgb(28, 32, 40)))
        {
            g.FillRectangle(bgTrack, padding, trackY, trackWidth, trackHeight);
        }
        
        float percent = _value / 100f;
        int thumbX = padding + (int)(percent * trackWidth);
        
        int fillWidth = thumbX - padding;
        if (fillWidth > 0)
        {
            using (Brush filledTrack = new SolidBrush(_filledColor))
            {
                g.FillRectangle(filledTrack, padding, trackY, fillWidth, trackHeight);
            }
        }
        
        int tx = thumbX - (thumbW / 2);
        int ty = (Height - thumbH) / 2;
        using (Brush thumbBrush = new SolidBrush(Color.White))
        {
            g.FillRectangle(thumbBrush, tx, ty, thumbW, thumbH);
        }
        using (Pen borderPen = new Pen(Color.FromArgb(100, 100, 100), 1))
        {
            g.DrawRectangle(borderPen, tx, ty, thumbW, thumbH);
        }
        using (Pen linePen = new Pen(_filledColor, 2))
        {
            g.DrawLine(linePen, thumbX, ty + 2, thumbX, ty + thumbH - 2);
        }
    }
    
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _isDragging = true;
            UpdateValueFromMouse(e.X);
        }
    }
    
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_isDragging)
        {
            UpdateValueFromMouse(e.X);
        }
    }
    
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (_isDragging)
        {
            _isDragging = false;
            if (Scroll != null) Scroll(this, EventArgs.Empty);
        }
    }
    
    private void UpdateValueFromMouse(int mouseX)
    {
        int padding = 8;
        int trackWidth = Width - (padding * 2);
        int relativeX = mouseX - padding;
        float percent = (float)relativeX / trackWidth;
        percent = Math.Max(0f, Math.Min(1f, percent));
        Value = (int)(percent * 100f);
    }
}
