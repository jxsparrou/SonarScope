using System;
using System.Drawing;
using System.Windows.Forms;

public class MuteButton : Control
{
    private bool _muted = false;
    private Color _accentColor = Color.FromArgb(0, 176, 255);
    
    public bool Muted
    {
        get { return _muted; }
        set { _muted = value; Invalidate(); }
    }
    
    public Color AccentColor
    {
        get { return _accentColor; }
        set { _accentColor = value; Invalidate(); }
    }
    
    public MuteButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer | ControlStyles.OptimizedDoubleBuffer, true);
        Size = new Size(26, 26);
        Cursor = Cursors.Hand;
    }
    
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        
        g.Clear(Color.Transparent);
        
        Color iconColor = _muted ? Color.FromArgb(239, 68, 68) : Color.FromArgb(143, 156, 174);
        if (IsMouseOver())
        {
            iconColor = _muted ? Color.FromArgb(255, 100, 100) : Color.White;
        }
        
        int centerX = Width / 2;
        int centerY = Height / 2;
        
        Point[] points = {
            new Point(centerX - 5, centerY - 3),
            new Point(centerX - 2, centerY - 3),
            new Point(centerX + 2, centerY - 7),
            new Point(centerX + 2, centerY + 7),
            new Point(centerX - 2, centerY + 3),
            new Point(centerX - 5, centerY + 3)
        };
        
        using (Brush brush = new SolidBrush(iconColor))
        {
            g.FillPolygon(brush, points);
        }
        
        using (Pen pen = new Pen(iconColor, 2))
        {
            if (_muted)
            {
                g.DrawLine(pen, centerX - 7, centerY - 7, centerX + 7, centerY + 7);
            }
            else
            {
                g.DrawArc(pen, centerX - 1, centerY - 5, 8, 10, -45, 90);
            }
        }
    }
    
    private bool IsMouseOver()
    {
        return ClientRectangle.Contains(PointToClient(Cursor.Position));
    }
    
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Invalidate(); }
}
