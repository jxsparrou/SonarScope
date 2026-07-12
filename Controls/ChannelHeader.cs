using System;
using System.Drawing;
using System.Windows.Forms;

public class ChannelHeader : Control
{
    private static readonly Font TitleFont = new Font("Segoe UI", 9.5F, FontStyle.Bold);

    public string Title { get; set; }
    public Color AccentColor { get; set; }
    public string IconType { get; set; }
    
    public ChannelHeader()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer | ControlStyles.OptimizedDoubleBuffer, true);
        Size = new Size(120, 30);
    }
    
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        
        int iconSize = 16;
        int iconX = 2;
        int iconY = (Height - iconSize) / 2;
        
        using (Pen pen = new Pen(AccentColor, 2))
        using (Brush brush = new SolidBrush(AccentColor))
        {
            if (IconType == "master")
            {
                g.DrawLine(pen, iconX + 3, iconY + 1, iconX + 3, iconY + 15);
                g.DrawLine(pen, iconX + 8, iconY + 1, iconX + 8, iconY + 15);
                g.DrawLine(pen, iconX + 13, iconY + 1, iconX + 13, iconY + 15);
                
                g.FillRectangle(brush, iconX + 1, iconY + 4, 4, 3);
                g.FillRectangle(brush, iconX + 6, iconY + 9, 4, 3);
                g.FillRectangle(brush, iconX + 11, iconY + 6, 4, 3);
            }
            else if (IconType == "game")
            {
                g.DrawRectangle(pen, iconX, iconY + 2, iconSize, 12);
                g.DrawLine(pen, iconX + 4, iconY + 8, iconX + 8, iconY + 8);
                g.DrawLine(pen, iconX + 6, iconY + 6, iconX + 6, iconY + 10);
                g.FillEllipse(brush, iconX + 11, iconY + 5, 2, 2);
                g.FillEllipse(brush, iconX + 13, iconY + 7, 2, 2);
            }
            else if (IconType == "chat")
            {
                g.DrawRectangle(pen, iconX, iconY + 1, iconSize - 2, 10);
                Point[] tail = {
                    new Point(iconX + 3, iconY + 11),
                    new Point(iconX + 3, iconY + 14),
                    new Point(iconX + 7, iconY + 11)
                };
                g.FillPolygon(brush, tail);
                g.DrawLine(pen, iconX + 3, iconY + 11, iconX + 3, iconY + 14);
                g.DrawLine(pen, iconX + 3, iconY + 14, iconX + 7, iconY + 11);
            }
            else if (IconType == "media")
            {
                g.DrawRectangle(pen, iconX, iconY + 2, 10, 10);
                Point[] camTri = {
                    new Point(iconX + 10, iconY + 5),
                    new Point(iconX + 14, iconY + 2),
                    new Point(iconX + 14, iconY + 12),
                    new Point(iconX + 10, iconY + 9)
                };
                g.FillPolygon(brush, camTri);
            }
            else if (IconType == "mic")
            {
                g.DrawLine(pen, iconX + 8, iconY + 12, iconX + 8, iconY + 15);
                g.DrawLine(pen, iconX + 5, iconY + 15, iconX + 11, iconY + 15);
                g.DrawArc(pen, iconX + 3, iconY + 4, 10, 8, 0, 180);
                g.DrawRectangle(pen, iconX + 5, iconY + 1, 6, 9);
            }
        }
        
        using (Brush textBrush = new SolidBrush(AccentColor))
        {
            g.DrawString(Title.ToUpper(), TitleFont, textBrush, iconX + iconSize + 6, iconY - 1);
        }
    }
}
