using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace ClaudeCat
{
    // Draws the cat. The origin is on the ground under the middle of the cat,
    // y grows downward, and one unit is one pixel at 100% scale.
    internal static class CatArt
    {
        public const int Width = 180;
        public const int Height = 150;
        private const float Ground = Height - 2;
        private const float LineWidth = 2.2f;
        private const float LimbWidth = 11;
        private static readonly Color Line = Color.FromArgb(84, 52, 38);
        private static readonly Color Fur = Color.FromArgb(245, 168, 92);
        private static readonly Color Stripe = Color.FromArgb(218, 128, 58);
        private static readonly Color Cream = Color.FromArgb(255, 243, 224);
        private static readonly Color Pink = Color.FromArgb(247, 156, 156);

        private enum Eyes
        {
            Open,
            Closed,
            Happy,
            Shocked,
        }

        // Draws the cat in a cleared area of Width x Height
        // Input: graphics, pose, time in seconds, gaze (-1 to 1 each way), bubble text or empty
        // Output: none
        public static void Draw(Graphics graphics, Pose pose, double time, PointF gaze, string bubble)
        {
            GraphicsState state;

            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
            state = graphics.Save();
            graphics.TranslateTransform(Width / 2f, Ground);
            switch (pose)
            {
                case Pose.Sleep:
                    DrawSleeping(graphics, time);
                    break;
                case Pose.Type:
                    DrawTyping(graphics, time);
                    break;
                case Pose.Wave:
                    DrawWaving(graphics, time, gaze);
                    break;
                case Pose.Jump:
                    DrawJumping(graphics, time);
                    break;
                case Pose.Bristle:
                    DrawBristling(graphics, time);
                    break;
                case Pose.Lick:
                    DrawLicking(graphics, time);
                    break;
                case Pose.Stretch:
                    DrawStretching(graphics, time);
                    break;
                default:
                    DrawSitting(graphics, time, gaze);
                    break;
            }
            graphics.Restore(state);
            if (bubble != "")
            {
                DrawBubble(graphics, bubble);
            }
        }

        // Draws the cat sitting and looking around
        // Input: graphics, time, gaze
        // Output: none
        private static void DrawSitting(Graphics graphics, double time, PointF gaze)
        {
            DrawTail(graphics, Wave(time, 3.5) * 7, LimbWidth);
            DrawBody(graphics);
            DrawFeet(graphics);
            DrawHead(graphics, 0, 0, Wave(time, 7) * 2, IsBlinking(time) ? Eyes.Closed : Eyes.Open, gaze, false);
        }

        // Draws the cat typing on a small keyboard
        // Input: graphics, time
        // Output: none
        private static void DrawTyping(Graphics graphics, double time)
        {
            float left = Math.Max(0, Wave(time, 0.32)) * 7;
            float right = Math.Max(0, -Wave(time, 0.32)) * 7;

            DrawTail(graphics, Wave(time, 2) * 6, LimbWidth);
            DrawBody(graphics);
            DrawHead(graphics, 0, Wave(time, 0.32) * 0.6f, Wave(time, 4) * 3, IsBlinking(time) ? Eyes.Closed : Eyes.Open, new PointF(Wave(time, 2.6) * 0.5f, 1), false);
            using (GraphicsPath keyboard = RoundedBox(new RectangleF(-32, -11, 64, 11), 4))
            using (Brush fill = new SolidBrush(Color.FromArgb(228, 230, 238)))
            using (Brush keys = new SolidBrush(Color.FromArgb(150, 155, 172)))
            using (Pen line = CreatePen(Line, LineWidth))
            {
                graphics.FillPath(fill, keyboard);
                for (int i = 0; i < 9; i++)
                {
                    graphics.FillRectangle(keys, -27 + i * 6.2f, -8, 4, 2.4f);
                    graphics.FillRectangle(keys, -27 + i * 6.2f, -4.4f, 4, 2.4f);
                }
                graphics.DrawPath(line, keyboard);
            }
            DrawLimb(graphics, new PointF(-19, -30), new PointF(-15, -12 - left));
            DrawLimb(graphics, new PointF(19, -30), new PointF(15, -12 - right));
        }

        // Draws the cat standing up and waving, with an exclamation mark
        // Input: graphics, time, gaze
        // Output: none
        private static void DrawWaving(Graphics graphics, double time, PointF gaze)
        {
            float swing = Wave(time, 0.7) * 8;
            float pulse = 1 + Math.Abs(Wave(time, 1.4)) * 0.18f;
            GraphicsState state;

            DrawTail(graphics, Wave(time, 1.2) * 8, LimbWidth);
            DrawBody(graphics);
            DrawFeet(graphics);
            DrawHead(graphics, 0, -3, Wave(time, 1.4) * 4, IsBlinking(time) ? Eyes.Closed : Eyes.Open, gaze, true);
            DrawLimb(graphics, new PointF(-21, -34), new PointF(-43 + swing, -66 - Math.Abs(swing) * 0.2f));
            state = graphics.Save();
            graphics.TranslateTransform(47, -92);
            graphics.ScaleTransform(pulse, pulse);
            using (Brush fill = new SolidBrush(Color.FromArgb(226, 62, 62)))
            using (Pen edge = new Pen(Color.White, 2.5f))
            {
                graphics.FillEllipse(fill, -12, -12, 24, 24);
                graphics.DrawEllipse(edge, -12, -12, 24, 24);
                graphics.FillRectangle(Brushes.White, -1.8f, -7, 3.6f, 8);
                graphics.FillEllipse(Brushes.White, -2, 3, 4, 4);
            }
            graphics.Restore(state);
        }

        // Draws the cat jumping for joy
        // Input: graphics, time
        // Output: none
        private static void DrawJumping(Graphics graphics, double time)
        {
            float height = Math.Abs(Wave(time, 1.1)) * 26;
            GraphicsState state = graphics.Save();

            using (Brush shadow = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
            {
                graphics.FillEllipse(shadow, -22 + height * 0.3f, -4, 44 - height * 0.6f, 5);
            }
            DrawSparkles(graphics, time);
            graphics.TranslateTransform(0, -height);
            DrawTail(graphics, Wave(time, 0.6) * 9, LimbWidth);
            DrawBody(graphics);
            DrawFeet(graphics);
            DrawHead(graphics, 0, 0, Wave(time, 1.1) * 5, Eyes.Happy, PointF.Empty, true);
            DrawLimb(graphics, new PointF(-21, -34), new PointF(-39, -54));
            DrawLimb(graphics, new PointF(21, -34), new PointF(39, -54));
            graphics.Restore(state);
        }

        // Draws the startled cat with its fur on end
        // Input: graphics, time
        // Output: none
        private static void DrawBristling(Graphics graphics, double time)
        {
            GraphicsState state = graphics.Save();

            graphics.TranslateTransform(Wave(time, 0.09) * 0.9f, 0);
            DrawTail(graphics, 0, 20);
            DrawSpikes(graphics, new RectangleF(-27, -50, 54, 50), 17);
            DrawSpikes(graphics, new RectangleF(-31, -87, 62, 50), 19);
            DrawBody(graphics);
            DrawFeet(graphics);
            DrawHead(graphics, 0, 0, 0, Eyes.Shocked, PointF.Empty, true);
            graphics.Restore(state);
        }

        // Draws the cat licking its paw
        // Input: graphics, time
        // Output: none
        private static void DrawLicking(Graphics graphics, double time)
        {
            float lick = Wave(time, 0.6);

            DrawTail(graphics, Wave(time, 3.5) * 7, LimbWidth);
            DrawBody(graphics);
            DrawFeet(graphics);
            DrawHead(graphics, 0, lick * 1.5f, -9, Eyes.Closed, PointF.Empty, false);
            using (Brush tongue = new SolidBrush(Pink))
            using (Pen line = CreatePen(Line, 1.4f))
            {
                graphics.FillEllipse(tongue, -9.5f, -48 + lick * 1.5f, 7, 9);
                graphics.DrawEllipse(line, -9.5f, -48 + lick * 1.5f, 7, 9);
            }
            DrawLimb(graphics, new PointF(-21, -28), new PointF(-9, -36 - lick * 2));
        }

        // Draws the cat stretching with a yawn
        // Input: graphics, time
        // Output: none
        private static void DrawStretching(Graphics graphics, double time)
        {
            float reach = 0.75f + 0.25f * Wave(time, 3);
            GraphicsState state = graphics.Save();

            graphics.ScaleTransform(1 - 0.05f * reach, 1 + 0.08f * reach);
            DrawTail(graphics, 10 * reach, LimbWidth);
            DrawBody(graphics);
            DrawFeet(graphics);
            DrawLimb(graphics, new PointF(-22, -36), new PointF(-39, -62 - 24 * reach));
            DrawLimb(graphics, new PointF(22, -36), new PointF(39, -62 - 24 * reach));
            DrawHead(graphics, 0, 0, 5 * reach, Eyes.Closed, PointF.Empty, true);
            graphics.Restore(state);
        }

        // Draws the cat asleep like a loaf of bread
        // Input: graphics, time
        // Output: none
        private static void DrawSleeping(Graphics graphics, double time)
        {
            float breath = Wave(time, 4) * 1.3f;
            RectangleF body = new RectangleF(-36, -38 - breath, 78, 38 + breath);
            float phase;

            using (Brush fur = new SolidBrush(Fur))
            using (Pen line = CreatePen(Line, LineWidth))
            using (Pen stripe = CreatePen(Stripe, 3.5f))
            {
                graphics.FillEllipse(fur, body);
                graphics.DrawEllipse(line, body);
                graphics.DrawLine(stripe, 19, -32 - breath, 22, -25 - breath);
                graphics.DrawLine(stripe, 28, -27 - breath, 30, -20 - breath);
                DrawTube(graphics, LimbWidth, new PointF(38, -14), new PointF(44, -2), new PointF(20, -6), new PointF(4, -6.5f));
            }
            DrawHead(graphics, -14, 36 - breath * 0.5f, -4, Eyes.Closed, PointF.Empty, false);
            using (Font font = new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                for (int i = 0; i < 3; i++)
                {
                    phase = (float)((time / 3 + i / 3.0) % 1);
                    using (GraphicsPath letter = new GraphicsPath())
                    using (Pen edge = CreatePen(Color.FromArgb((int)(200 * (1 - phase)), 60, 70, 110), 3))
                    using (Brush fill = new SolidBrush(Color.FromArgb((int)(255 * (1 - phase)), Color.White)))
                    {
                        letter.AddString("z", font.FontFamily, (int)FontStyle.Bold, 11 + phase * 9, new PointF(12 + phase * 22, -66 - phase * 42), StringFormat.GenericDefault);
                        graphics.DrawPath(edge, letter);
                        graphics.FillPath(fill, letter);
                    }
                }
            }
        }

        // Draws the sitting body
        // Input: graphics
        // Output: none
        private static void DrawBody(Graphics graphics)
        {
            using (Brush fur = new SolidBrush(Fur))
            using (Brush cream = new SolidBrush(Cream))
            using (Pen line = CreatePen(Line, LineWidth))
            using (Pen stripe = CreatePen(Stripe, 3.5f))
            {
                graphics.FillEllipse(fur, -27, -50, 54, 50);
                graphics.FillEllipse(cream, -14, -41, 28, 34);
                graphics.DrawLine(stripe, -23, -23, -17, -22);
                graphics.DrawLine(stripe, -23, -15, -17, -15);
                graphics.DrawLine(stripe, 23, -23, 17, -22);
                graphics.DrawLine(stripe, 23, -15, 17, -15);
                graphics.DrawEllipse(line, -27, -50, 54, 50);
            }
        }

        // Draws the two front feet of the sitting cat
        // Input: graphics
        // Output: none
        private static void DrawFeet(Graphics graphics)
        {
            using (Brush cream = new SolidBrush(Cream))
            using (Pen line = CreatePen(Line, LineWidth))
            {
                foreach (float x in new[] { -18f, 1f })
                {
                    graphics.FillEllipse(cream, x, -11, 17, 11);
                    graphics.DrawEllipse(line, x, -11, 17, 11);
                }
            }
        }

        // Draws the tail beside the body
        // Input: graphics, sway, thickness
        // Output: none
        private static void DrawTail(Graphics graphics, float sway, float width)
        {
            DrawTube(graphics, width, new PointF(18, -9), new PointF(46, -4), new PointF(44 + sway * 0.4f, -26), new PointF(41 + sway, -44));
        }

        // Draws a leg that ends in a paw
        // Input: graphics, shoulder, paw
        // Output: none
        private static void DrawLimb(Graphics graphics, PointF from, PointF to)
        {
            using (Brush cream = new SolidBrush(Cream))
            using (Pen line = CreatePen(Line, LineWidth))
            {
                DrawTube(graphics, LimbWidth, from, from, to, to);
                graphics.FillEllipse(cream, to.X - 7, to.Y - 6.5f, 14, 13);
                graphics.DrawEllipse(line, to.X - 7, to.Y - 6.5f, 14, 13);
            }
        }

        // Draws a furry curve with an outline
        // Input: graphics, thickness, four curve points
        // Output: none
        private static void DrawTube(Graphics graphics, float width, PointF a, PointF b, PointF c, PointF d)
        {
            using (Pen line = CreatePen(Line, width + LineWidth * 2))
            using (Pen fur = CreatePen(Fur, width))
            {
                graphics.DrawBezier(line, a, b, c, d);
                graphics.DrawBezier(fur, a, b, c, d);
            }
        }

        // Draws the head
        // Input: graphics, offset from its place on the sitting body, tilt in degrees, eyes, gaze, open mouth
        // Output: none
        private static void DrawHead(Graphics graphics, float x, float y, float tilt, Eyes eyes, PointF gaze, bool isMouthOpen)
        {
            GraphicsState state = graphics.Save();

            graphics.TranslateTransform(x, y - 62);
            graphics.RotateTransform(tilt);
            using (Brush fur = new SolidBrush(Fur))
            using (Brush cream = new SolidBrush(Cream))
            using (Brush pink = new SolidBrush(Pink))
            using (Brush blush = new SolidBrush(Color.FromArgb(110, Pink)))
            using (Pen line = CreatePen(Line, LineWidth))
            using (Pen stripe = CreatePen(Stripe, 3.5f))
            using (Pen whisker = CreatePen(Line, 1.2f))
            {
                foreach (int side in new[] { -1, 1 })
                {
                    PointF[] ear = { new PointF(side * 29, -8), new PointF(side * 26, -38), new PointF(side * 7, -21) };
                    PointF[] inner = { new PointF(side * 25, -14), new PointF(side * 23.5f, -30), new PointF(side * 13, -20) };

                    graphics.FillPolygon(fur, ear);
                    graphics.DrawPolygon(line, ear);
                    graphics.FillPolygon(pink, inner);
                }
                graphics.FillEllipse(fur, -31, -25, 62, 50);
                graphics.DrawLine(stripe, 0, -22, 0, -14);
                graphics.DrawLine(stripe, -8, -21, -7, -15);
                graphics.DrawLine(stripe, 8, -21, 7, -15);
                graphics.DrawEllipse(line, -31, -25, 62, 50);
                graphics.FillEllipse(cream, -13, 5, 26, 16);
                foreach (int side in new[] { -1, 1 })
                {
                    graphics.FillEllipse(blush, side * 21 - 5, 7, 10, 6);
                    graphics.DrawLine(whisker, side * 24, 7, side * 38, 4);
                    graphics.DrawLine(whisker, side * 24, 11, side * 38, 13);
                    DrawEye(graphics, side * 13, 0, eyes, gaze);
                }
                if (isMouthOpen)
                {
                    graphics.FillPie(pink, -5.5f, 5, 11, 15, 0, 180);
                    graphics.DrawPie(whisker, -5.5f, 5, 11, 15, 0, 180);
                }
                else
                {
                    graphics.DrawArc(whisker, -7, 8, 7, 6, 0, 170);
                    graphics.DrawArc(whisker, 0, 8, 7, 6, 10, 170);
                }
                graphics.FillPolygon(pink, new[] { new PointF(-3.5f, 6), new PointF(3.5f, 6), new PointF(0, 10.5f) });
                graphics.DrawPolygon(whisker, new[] { new PointF(-3.5f, 6), new PointF(3.5f, 6), new PointF(0, 10.5f) });
            }
            graphics.Restore(state);
        }

        // Draws one eye
        // Input: graphics, centre, kind, gaze
        // Output: none
        private static void DrawEye(Graphics graphics, float x, float y, Eyes eyes, PointF gaze)
        {
            using (Brush dark = new SolidBrush(Color.FromArgb(45, 28, 24)))
            using (Pen line = CreatePen(Line, LineWidth))
            {
                switch (eyes)
                {
                    case Eyes.Closed:
                        graphics.DrawArc(line, x - 6, y - 6, 12, 9, 15, 150);
                        break;
                    case Eyes.Happy:
                        graphics.DrawArc(line, x - 6, y - 4, 12, 11, 195, 150);
                        break;
                    case Eyes.Shocked:
                        graphics.FillEllipse(Brushes.White, x - 8.5f, y - 9.5f, 17, 17);
                        graphics.DrawEllipse(line, x - 8.5f, y - 9.5f, 17, 17);
                        graphics.FillEllipse(dark, x - 1.8f, y - 3.5f, 3.6f, 5);
                        break;
                    default:
                        graphics.FillEllipse(Brushes.White, x - 7.5f, y - 8.5f, 15, 15.5f);
                        graphics.DrawEllipse(line, x - 7.5f, y - 8.5f, 15, 15.5f);
                        graphics.FillEllipse(dark, x - 5 + gaze.X * 2, y - 6.3f + gaze.Y * 2, 10, 11);
                        graphics.FillEllipse(Brushes.White, x - 3 + gaze.X * 2, y - 4.5f + gaze.Y * 2, 3.8f, 3.8f);
                        break;
                }
            }
        }

        // Draws fur on end around an ellipse
        // Input: graphics, ellipse, number of spikes
        // Output: none
        private static void DrawSpikes(Graphics graphics, RectangleF ellipse, int count)
        {
            List<PointF> points = new List<PointF>();
            float centreX = ellipse.X + ellipse.Width / 2;
            float centreY = ellipse.Y + ellipse.Height / 2;
            double angle;
            float reach;

            for (int i = 0; i < count * 2; i++)
            {
                angle = Math.PI * i / count;
                reach = i % 2 == 0 ? 8 : -1;
                points.Add(new PointF(
                    centreX + (float)Math.Cos(angle) * (ellipse.Width / 2 + reach),
                    Math.Min(-1, centreY + (float)Math.Sin(angle) * (ellipse.Height / 2 + reach))));
            }
            using (Brush fur = new SolidBrush(Fur))
            using (Pen line = CreatePen(Line, LineWidth))
            {
                graphics.FillPolygon(fur, points.ToArray());
                graphics.DrawPolygon(line, points.ToArray());
            }
        }

        // Draws small stars around the happy cat
        // Input: graphics, time
        // Output: none
        private static void DrawSparkles(Graphics graphics, double time)
        {
            float size;
            PointF[] places = { new PointF(-60, -58), new PointF(58, -78), new PointF(-52, -104), new PointF(64, -34), new PointF(-66, -22) };

            using (Brush gold = new SolidBrush(Color.FromArgb(255, 206, 72)))
            using (Pen line = CreatePen(Line, 1.2f))
            {
                for (int i = 0; i < places.Length; i++)
                {
                    PointF[] star = new PointF[8];

                    size = 4 + 4 * Math.Abs(Wave(time + i * 0.23, 1.3));
                    for (int j = 0; j < star.Length; j++)
                    {
                        float radius = j % 2 == 0 ? size : size * 0.35f;

                        star[j] = new PointF(places[i].X + (float)Math.Cos(j * Math.PI / 4) * radius, places[i].Y + (float)Math.Sin(j * Math.PI / 4) * radius);
                    }
                    graphics.FillPolygon(gold, star);
                    graphics.DrawPolygon(line, star);
                }
            }
        }

        // Draws a speech bubble at the top of the area
        // Input: graphics, text
        // Output: none
        private static void DrawBubble(Graphics graphics, string text)
        {
            using (Font font = new Font("Segoe UI", 12, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (Brush ink = new SolidBrush(Line))
            using (Pen line = CreatePen(Line, 1.5f))
            {
                float width = Math.Min(Width - 6, graphics.MeasureString(text, font).Width + 14);
                RectangleF box = new RectangleF((Width - width) / 2, 2, width, 22);

                using (GraphicsPath path = RoundedBox(box, 9))
                {
                    graphics.FillPath(Brushes.White, path);
                    graphics.DrawPath(line, path);
                }
                graphics.DrawString(text, font, ink, box, format);
            }
        }

        // Creates a box with round corners
        // Input: box, corner radius
        // Output: path that the caller disposes
        private static GraphicsPath RoundedBox(RectangleF box, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float size = radius * 2;

            path.AddArc(box.X, box.Y, size, size, 180, 90);
            path.AddArc(box.Right - size, box.Y, size, size, 270, 90);
            path.AddArc(box.Right - size, box.Bottom - size, size, size, 0, 90);
            path.AddArc(box.X, box.Bottom - size, size, size, 90, 90);
            path.CloseFigure();
            return path;
        }

        // Creates a pen with round ends and corners
        // Input: colour, width
        // Output: pen that the caller disposes
        private static Pen CreatePen(Color color, float width)
        {
            return new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        }

        // Swings between -1 and 1
        // Input: time, seconds per swing
        // Output: position
        private static float Wave(double time, double period)
        {
            return (float)Math.Sin(time * 2 * Math.PI / period);
        }

        // Tells whether the eyes are shut for a blink
        // Input: time
        // Output: boolean
        private static bool IsBlinking(double time)
        {
            return time % 4.3 < 0.14;
        }
    }
}
