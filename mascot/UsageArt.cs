using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace ClaudeMascot
{
    // Draws what is left of the limits of an account as a small cloud with a number.
    internal static class UsageArt
    {
        // Half the size of a cloud
        public const float HalfWidth = 30;
        public const float HalfHeight = 24;
        private const int Half = 50;
        private const int Little = 20;
        private const float DriftWidth = 9;
        private static readonly Color Ink = Color.FromArgb(38, 30, 28);
        private static readonly Color[] Edges = { Color.FromArgb(45, 115, 215), Color.FromArgb(35, 150, 90), Color.FromArgb(150, 80, 200), Color.FromArgb(235, 130, 30) };

        // Place of a cloud over the head of a mascot, in the area of that mascot
        public static PointF OverHead
        {
            get { return new PointF(91, 55); }
        }

        // Finds the place of a cloud in the sky, where it drifts slowly to and fro
        // Input: number of the cloud, number of all clouds, width of the sky, time
        // Output: place in the area of the sky
        public static PointF InSky(int number, int count, float width, double time)
        {
            return new PointF(width * (number + 0.5f) / count + MascotArt.Wave(time + number * 5, 17) * DriftWidth, 44 + number % 2 * 14);
        }

        // Draws one cloud, which floats a little
        // Input: graphics, place of its middle, percent left, number of the account, time
        // Output: none
        public static void Draw(Graphics graphics, PointF place, int left, int account, double time)
        {
            GraphicsState state = graphics.Save();
            double own = time + account * 1.7;
            float size = 1.12f + MascotArt.Wave(own, 5) * 0.03f;
            Color fill = left == 0 ? Color.FromArgb(74, 80, 96) : left < Little ? Color.FromArgb(150, 158, 175) : left < Half ? Color.FromArgb(205, 211, 222) : Color.White;

            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TranslateTransform(place.X, place.Y + MascotArt.Wave(own, 4) * 3);
            graphics.ScaleTransform(size, size);
            if (left > 0 && left < Little)
            {
                DrawDrops(graphics, own);
            }
            using (GraphicsPath cloud = new GraphicsPath { FillMode = FillMode.Winding })
            using (Pen edge = new Pen(Edges[account % Edges.Length], 6) { LineJoin = LineJoin.Round })
            using (Brush body = new SolidBrush(fill))
            {
                cloud.AddEllipse(-23, -10, 20, 20);
                cloud.AddEllipse(-15, -18, 22, 22);
                cloud.AddEllipse(-3, -15, 20, 20);
                cloud.AddEllipse(5, -9, 18, 19);
                cloud.AddRectangle(new RectangleF(-13, -6, 27, 16));
                graphics.DrawPath(edge, cloud);
                graphics.FillPath(body, cloud);
            }
            if (left == 0)
            {
                DrawClock(graphics, own);
            }
            else
            {
                DrawNumber(graphics, left);
            }
            graphics.Restore(state);
        }

        // Writes the percent into the cloud
        // Input: graphics, percent
        // Output: none
        private static void DrawNumber(Graphics graphics, int left)
        {
            using (Font font = new Font("Segoe UI", 19, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Brush brush = new SolidBrush(left < Little ? Color.FromArgb(170, 15, 25) : Ink))
            using (StringFormat format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
                graphics.DrawString(left.ToString(), font, brush, 0, -2.5f, format);
            }
        }

        // Draws the clock of an account that waits for its limit
        // Input: graphics, time
        // Output: none
        private static void DrawClock(Graphics graphics, double time)
        {
            double angle = time * Math.PI / 4;

            using (Pen line = new Pen(Ink, 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                graphics.FillEllipse(Brushes.White, -11, -14, 22, 22);
                graphics.DrawEllipse(line, -11, -14, 22, 22);
                graphics.DrawLine(line, 0, -3, (float)Math.Sin(angle) * 7, -3 - (float)Math.Cos(angle) * 7);
                graphics.DrawLine(line, 0, -3, (float)Math.Sin(angle / 12) * 4, -3 - (float)Math.Cos(angle / 12) * 4);
            }
        }

        // Draws rain below the cloud
        // Input: graphics, time
        // Output: none
        private static void DrawDrops(Graphics graphics, double time)
        {
            float fall;

            for (int i = 0; i < 3; i++)
            {
                fall = (float)((time * 0.9 + i * 0.37) % 1);
                using (Pen drop = new Pen(Color.FromArgb((int)(255 * (1 - fall * fall)), 47, 111, 208), 3) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    graphics.DrawLine(drop, -9 + i * 10, 11 + fall * 9, -11 + i * 10, 16 + fall * 9);
                }
            }
        }
    }
}
