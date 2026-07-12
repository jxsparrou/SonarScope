using System;
using System.Drawing;
using System.Windows.Forms;

public class ChatMixPanel : Panel
{
    private static readonly Font ChatMixFont = new Font("Segoe UI", 7.5F, FontStyle.Bold);
    private ChatMixSlider slider;
    
    public ChatMixSlider Slider { get { return slider; } }
    
    public ChatMixPanel(ChatMixSlider slider)
    {
        this.slider = slider;
        this.Size = new Size(340, 60);
        this.BackColor = Color.FromArgb(24, 27, 36);
        
        slider.Location = new Point(50, 22);
        slider.Size = new Size(240, 30);
        this.Controls.Add(slider);
        
        this.Paint += (s, e) => {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            
            using (Pen borderPen = new Pen(Color.FromArgb(42, 46, 57), 1))
            {
                g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
            }
            
            using (Brush textBrush = new SolidBrush(Color.FromArgb(143, 156, 174)))
            {
                g.DrawString("CHATMIX", ChatMixFont, textBrush, (Width - 50) / 2, 4);
            }
            
            // Left Icon (Game controller) in Game Color (Green)
            int iconX = 15;
            int iconY = 22;
            using (Pen pen = new Pen(Color.FromArgb(0, 200, 83), 2))
            {
                g.DrawRectangle(pen, iconX, iconY + 5, 20, 14);
                g.DrawLine(pen, iconX + 4, iconY + 12, iconX + 8, iconY + 12);
                g.DrawLine(pen, iconX + 6, iconY + 10, iconX + 6, iconY + 14);
                
                using (Brush brush = new SolidBrush(Color.FromArgb(0, 200, 83)))
                {
                    g.FillEllipse(brush, iconX + 12, iconY + 9, 3, 3);
                    g.FillEllipse(brush, iconX + 15, iconY + 12, 3, 3);
                }
            }
            
            // Right Icon (Chat bubble) in Chat Color (Cyan)
            iconX = 305;
            using (Pen pen = new Pen(Color.FromArgb(0, 176, 255), 2))
            {
                g.DrawRectangle(pen, iconX, iconY + 3, 20, 14);
                using (Brush brush = new SolidBrush(Color.FromArgb(0, 176, 255)))
                {
                    Point[] tail = {
                        new Point(iconX + 4, iconY + 17),
                        new Point(iconX + 4, iconY + 21),
                        new Point(iconX + 9, iconY + 17)
                    };
                    g.FillPolygon(brush, tail);
                    g.DrawLine(pen, iconX + 4, iconY + 17, iconX + 4, iconY + 21);
                    g.DrawLine(pen, iconX + 4, iconY + 21, iconX + 9, iconY + 17);
                }
            }
        };
    }
}
