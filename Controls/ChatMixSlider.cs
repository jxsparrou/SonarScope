using System;
using System.Drawing;
using System.Windows.Forms;

public class ChatMixSlider : Control
{
    private int _value = 0;
    private bool _isDragging = false;
    
    public int Value
    {
        get { return _value; }
        set
        {
            int newVal = Math.Max(-100, Math.Min(100, value));
            if (_value != newVal)
            {
                _value = newVal;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }
    }
    
    public event EventHandler ValueChanged;
    public event EventHandler Scroll;
    
    public ChatMixSlider()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer | ControlStyles.OptimizedDoubleBuffer, true);
        Height = 35;
    }
    
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        
        int padding = 12;
        int trackHeight = 6;
        int thumbW = 10;
        int thumbH = 16;
        
        int trackY = (Height - trackHeight) / 2;
        int trackWidth = Width - (padding * 2);
        
        using (Brush bgTrack = new SolidBrush(Color.FromArgb(28, 32, 40)))
        {
            g.FillRectangle(bgTrack, padding, trackY, trackWidth, trackHeight);
        }
        
        using (Brush purpleBrush = new SolidBrush(Color.FromArgb(139, 92, 246)))
        {
            g.FillRectangle(purpleBrush, padding + (trackWidth / 2) - 1, trackY - 2, 2, trackHeight + 4);
        }
        
        float percent = (_value + 100) / 200f;
        int thumbX = padding + (int)(percent * trackWidth);
        int thumbY = Height / 2;
        
        int tx = thumbX - (thumbW / 2);
        int ty = thumbY - (thumbH / 2);
        using (Brush thumbBrush = new SolidBrush(Color.White))
        {
            g.FillRectangle(thumbBrush, tx, ty, thumbW, thumbH);
        }
        using (Pen borderPen = new Pen(Color.FromArgb(100, 100, 100), 1))
        {
            g.DrawRectangle(borderPen, tx, ty, thumbW, thumbH);
        }
        using (Pen linePen = new Pen(Color.FromArgb(139, 92, 246), 2))
        {
            g.DrawLine(linePen, thumbX, ty + 3, thumbX, ty + thumbH - 3);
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
        int padding = 12;
        int trackWidth = Width - (padding * 2);
        int relativeX = mouseX - padding;
        float percent = (float)relativeX / trackWidth;
        percent = Math.Max(0f, Math.Min(1f, percent));
        Value = (int)(percent * 200f) - 100;
    }
}
