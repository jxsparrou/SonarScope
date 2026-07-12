using System;
using System.Drawing;
using System.Windows.Forms;

public class GlowingVerticalSlider : Control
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
    
    public GlowingVerticalSlider()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer | ControlStyles.OptimizedDoubleBuffer, true);
        Width = 40;
        Height = 150;
    }
    
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        
        int padding = 10;
        int trackWidth = 3;
        int thumbW = 16;
        int thumbH = 8;
        
        int trackX = (Width - trackWidth) / 2;
        int trackHeight = Height - (padding * 2);
        
        using (Brush bgTrack = new SolidBrush(Color.FromArgb(28, 32, 40)))
        {
            g.FillRectangle(bgTrack, trackX, padding, trackWidth, trackHeight);
        }
        
        float percent = _value / 100f;
        int thumbY = padding + trackHeight - (int)(percent * trackHeight);
        
        int fillY = thumbY;
        int fillHeight = padding + trackHeight - thumbY;
        if (fillHeight > 0)
        {
            Color activeFill = Color.FromArgb(16, 185, 129);
            using (Brush filledTrack = new SolidBrush(activeFill))
            {
                g.FillRectangle(filledTrack, trackX, fillY, trackWidth, fillHeight);
            }
        }
        
        int thumbX = (Width - thumbW) / 2;
        using (Brush thumbBrush = new SolidBrush(Color.White))
        {
            g.FillRectangle(thumbBrush, thumbX, thumbY - (thumbH / 2), thumbW, thumbH);
        }
        using (Pen borderPen = new Pen(Color.FromArgb(100, 100, 100), 1))
        {
            g.DrawRectangle(borderPen, thumbX, thumbY - (thumbH / 2), thumbW, thumbH);
        }
        using (Pen linePen = new Pen(_filledColor, 2))
        {
            g.DrawLine(linePen, thumbX + 3, thumbY, thumbX + thumbW - 3, thumbY);
        }
    }
    
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _isDragging = true;
            UpdateValueFromMouse(e.Y);
        }
    }
    
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_isDragging)
        {
            UpdateValueFromMouse(e.Y);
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
    
    private void UpdateValueFromMouse(int mouseY)
    {
        int padding = 10;
        int trackHeight = Height - (padding * 2);
        int relativeY = mouseY - padding;
        float percent = 1f - ((float)relativeY / trackHeight);
        percent = Math.Max(0f, Math.Min(1f, percent));
        Value = (int)(percent * 100f);
    }
}
