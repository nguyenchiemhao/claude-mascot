using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ClaudeMascot
{
    // Draws eyes, brows and mouth of a mascot.
    internal static class FaceArt
    {
        private const float EyeDistance = 20;
        private static readonly Color Ink = Color.FromArgb(38, 30, 28);
        private static readonly Color Tongue = Color.FromArgb(235, 90, 100);
        private static readonly Color Water = Color.FromArgb(120, 205, 255);

        // Draws a face on a body whose middle is at x = 0
        // Input: graphics, face, gaze (-1 to 1 each way), whether the eyes are closed just
        // now, whether it wears sunglasses, top and height of the body, time
        // Output: none
        public static void Draw(Graphics graphics, Face face, PointF gaze, bool isBlinking, bool hasShades, float top, float height, double time)
        {
            float eyes = top + height * 0.375f;

            using (Brush ink = new SolidBrush(Ink))
            using (Pen line = new Pen(Ink, 4) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                if (face == Face.Glad || face == Face.Thrilled || face == Face.Loving || face == Face.Cheeky)
                {
                    DrawBlush(graphics, eyes + 11);
                }
                DrawMouth(graphics, face, ink, line, top + height * 0.68f, time);
                foreach (int side in new[] { -1, 1 })
                {
                    if (hasShades)
                    {
                        DrawShade(graphics, ink, side, eyes, gaze);
                        continue;
                    }
                    DrawEye(graphics, face, ink, line, side, eyes, gaze, isBlinking);
                    DrawBrow(graphics, face, line, side, eyes - 11);
                }
                if (face == Face.Crying)
                {
                    DrawTears(graphics, eyes + 8, time);
                }
            }
        }

        // Draws one eye
        // Input: graphics, face, brush, pen, side (-1 or 1), height, gaze, whether it is
        // closed just now
        // Output: none
        private static void DrawEye(Graphics graphics, Face face, Brush ink, Pen line, int side, float y, PointF gaze, bool isBlinking)
        {
            float x = side * EyeDistance;
            float lookX = x + gaze.X * 3;
            float lookY = y + gaze.Y * 3;

            if (face == Face.Glad || (face == Face.Cheeky && side > 0))
            {
                graphics.DrawLines(line, new[] { new PointF(x - 7, y + 4), new PointF(x, y - 5), new PointF(x + 7, y + 4) });
                return;
            }
            if (face == Face.Thrilled)
            {
                DrawStar(graphics, x, y);
                return;
            }
            if (face == Face.Loving)
            {
                DrawHeart(graphics, x, y);
                return;
            }
            if (isBlinking || face == Face.Crying || face == Face.Sleepy)
            {
                graphics.FillRectangle(ink, x - 7, y + 1, 14, 4);
                return;
            }
            switch (face)
            {
                case Face.Asking:
                    graphics.FillRectangle(ink, lookX - 7, lookY - 8, 14, 18);
                    graphics.FillRectangle(Brushes.White, lookX - 4, lookY - 5, 5, 6);
                    graphics.FillRectangle(Brushes.White, lookX + 2, lookY + 4, 3, 3);
                    break;
                case Face.Tired:
                    graphics.FillRectangle(ink, x - 7, y - 3, 14, 4);
                    graphics.FillRectangle(ink, lookX - 4, y, 8, 8);
                    break;
                case Face.Focused:
                case Face.Curious:
                case Face.Worried:
                    // Shorter, so that the brow has room under a hat.
                    graphics.FillRectangle(ink, lookX - 3.5f, lookY - 4, 7, 12);
                    break;
                default:
                    graphics.FillRectangle(ink, lookX - 3, lookY - 6, 6, 12);
                    break;
            }
        }

        // Draws one brow, for the faces that need it
        // Input: graphics, face, pen, side (-1 or 1), height
        // Output: none
        private static void DrawBrow(Graphics graphics, Face face, Pen line, int side, float y)
        {
            float x = side * EyeDistance;

            switch (face)
            {
                case Face.Focused:
                    graphics.DrawLine(line, x - side * 8, y + 3, x + side * 8, y - 2);
                    break;
                case Face.Worried:
                case Face.Crying:
                case Face.Tired:
                    graphics.DrawLine(line, x - side * 8, y - 2, x + side * 8, y + 3);
                    break;
                case Face.Curious:
                    if (side > 0)
                    {
                        graphics.DrawLine(line, x - 7, y - 1, x + 8, y - 1);
                    }
                    break;
            }
        }

        // Draws one half of the sunglasses
        // Input: graphics, brush, side (-1 or 1), height, gaze
        // Output: none
        private static void DrawShade(Graphics graphics, Brush ink, int side, float y, PointF gaze)
        {
            float x = side * EyeDistance;

            graphics.FillRectangle(ink, x - 13, y - 7, 26, 15);
            graphics.FillRectangle(ink, side < 0 ? x : x - 22, y - 7, 22, 4);
            graphics.FillRectangle(Brushes.White, x - 6 + gaze.X * 5, y - 2 + gaze.Y * 3, 6, 3);
        }

        // Draws the mouth
        // Input: graphics, face, brush, pen, height, time
        // Output: none
        private static void DrawMouth(Graphics graphics, Face face, Brush ink, Pen line, float y, double time)
        {
            float yawn;

            using (Brush tongue = new SolidBrush(Tongue))
            {
                switch (face)
                {
                    case Face.Focused:
                        graphics.DrawLine(line, -5, y, 5, y);
                        break;
                    case Face.Curious:
                        graphics.DrawLine(line, 0, y, 9, y - 3);
                        break;
                    case Face.Asking:
                        graphics.FillEllipse(ink, -5, y - 6, 10, 12);
                        break;
                    case Face.Glad:
                    case Face.Thrilled:
                        graphics.FillPie(ink, -11, y - 13, 22, 24, 0, 180);
                        graphics.FillEllipse(tongue, -6, y + 3, 12, 6);
                        break;
                    case Face.Worried:
                    case Face.Tired:
                        graphics.DrawCurve(line, new[] { new PointF(-11, y + 2), new PointF(-5, y - 3), new PointF(0, y + 2), new PointF(5, y - 3), new PointF(11, y + 2) });
                        break;
                    case Face.Crying:
                        graphics.DrawArc(line, -8, y - 2, 16, 12, 195, 150);
                        break;
                    case Face.Sleepy:
                        yawn = 1 + Math.Max(0, MascotArt.Wave(time, 4));
                        graphics.FillEllipse(ink, -5 * yawn, y - 5 * yawn, 10 * yawn, 10 * yawn);
                        graphics.FillEllipse(tongue, -3 * yawn, y, 6 * yawn, 4 * yawn);
                        break;
                    case Face.Loving:
                        graphics.DrawArc(line, -11, y - 8, 11, 10, 10, 160);
                        graphics.DrawArc(line, 0, y - 8, 11, 10, 10, 160);
                        break;
                    default:
                        graphics.DrawArc(line, -8, y - 9, 16, 12, 15, 150);
                        break;
                }
            }
        }

        // Draws red cheeks
        // Input: graphics, height
        // Output: none
        private static void DrawBlush(Graphics graphics, float y)
        {
            using (Brush red = new SolidBrush(Color.FromArgb(150, 255, 120, 130)))
            {
                graphics.FillRectangle(red, -34, y, 12, 6);
                graphics.FillRectangle(red, 22, y, 12, 6);
            }
        }

        // Draws tears that run down
        // Input: graphics, where they start, time
        // Output: none
        private static void DrawTears(Graphics graphics, float y, double time)
        {
            float fall = (float)(time * 0.8 % 1);

            using (Brush water = new SolidBrush(Water))
            {
                graphics.FillRectangle(water, -EyeDistance - 3, y, 6, 5 + fall * 14);
                graphics.FillRectangle(water, EyeDistance - 3, y, 6, 5 + (fall + 0.5f) % 1 * 14);
            }
        }

        // Draws an eye like a star
        // Input: graphics, middle
        // Output: none
        private static void DrawStar(Graphics graphics, float x, float y)
        {
            PointF[] corners = new PointF[10];

            for (int i = 0; i < corners.Length; i++)
            {
                double angle = -Math.PI / 2 + i * Math.PI / 5;
                float size = i % 2 == 0 ? 12 : 5;

                corners[i] = new PointF(x + (float)Math.Cos(angle) * size, y + 1 + (float)Math.Sin(angle) * size);
            }
            using (Brush gold = new SolidBrush(Color.FromArgb(255, 215, 60)))
            using (Pen edge = new Pen(Ink, 2.4f) { LineJoin = LineJoin.Round })
            {
                graphics.FillPolygon(gold, corners);
                graphics.DrawPolygon(edge, corners);
            }
        }

        // Draws an eye like a heart
        // Input: graphics, middle
        // Output: none
        private static void DrawHeart(Graphics graphics, float x, float y)
        {
            using (GraphicsPath heart = new GraphicsPath())
            using (Brush red = new SolidBrush(Color.FromArgb(225, 35, 60)))
            {
                heart.AddBezier(x, y + 11, x - 20, y - 3, x - 8, y - 14, x, y - 4);
                heart.AddBezier(x, y - 4, x + 8, y - 14, x + 20, y - 3, x, y + 11);
                graphics.FillPath(red, heart);
            }
        }
    }
}
