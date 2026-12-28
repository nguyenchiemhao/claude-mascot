using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ClaudeMascot
{
    internal enum CatAct
    {
        Away,
        Come,
        Sit,
        Play,
        Sleep,
        Leave,
    }

    // A cat that visits the idle mascot now and then.
    internal static class CatArt
    {
        // Seconds from the start of one visit to the next, and when each act begins
        private const double Round = 240;
        private const double ComeAt = 60;
        private const double SitAt = 68;
        private const double PlayAt = 78;
        private const double SleepAt = 96;
        private const double LeaveAt = 122;
        private const double GoneAt = 130;
        private const float Outside = -45;
        private const float Place = 105;
        private const float Ground = MascotArt.Height - 2;
        private static readonly Color Ink = Color.FromArgb(38, 30, 28);
        private static readonly Color Fur = Color.FromArgb(150, 156, 172);
        private static readonly Color FurDark = Color.FromArgb(108, 113, 130);
        private static readonly Color Pink = Color.FromArgb(245, 160, 175);

        // Tells what the cat does
        // Input: seconds since the mascot has nothing to do
        // Output: act
        public static CatAct ActAt(double time)
        {
            double second = time % Round;

            if (second < ComeAt || second >= GoneAt)
            {
                return CatAct.Away;
            }
            return second < SitAt ? CatAct.Come : second < PlayAt ? CatAct.Sit : second < SleepAt ? CatAct.Play : second < LeaveAt ? CatAct.Sleep : CatAct.Leave;
        }

        // Tells whether a point touches the cat
        // Input: point in the area, seconds since the mascot has nothing to do, room to
        // cross on the left of the area
        // Output: boolean
        public static bool IsAt(float x, float y, double time, float room)
        {
            return ActAt(time) != CatAct.Away && Math.Abs(x - MiddleAt(time, room)) < 45 && y > MascotArt.Height - 75 && y <= MascotArt.Height;
        }

        // Finds the middle of the cat
        // Input: seconds since the mascot has nothing to do, room to cross on the left
        // Output: x in the area
        private static float MiddleAt(double time, float room)
        {
            double second = time % Round;
            CatAct act = ActAt(time);
            // How much of the way is left to its place
            double way = act == CatAct.Come ? (SitAt - second) / (SitAt - ComeAt) : act == CatAct.Leave ? (second - LeaveAt) / (GoneAt - LeaveAt) : 0;

            return Place + (float)way * (Outside - Place - room);
        }

        // Draws the cat on the left of the area, with its toy from the season
        // Input: graphics with the area of all mascots, seconds since the mascot has
        // nothing to do, season, room to cross on the left of the area, whether it is stroked
        // Output: none
        public static void Draw(Graphics graphics, double time, Season season, float room = 0, bool isStroked = false)
        {
            CatAct act = ActAt(time);
            double second = time % Round;
            GraphicsState state = graphics.Save();
            float hop;

            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TranslateTransform(MiddleAt(time, room), Ground);
            switch (act)
            {
                case CatAct.Come:
                    DrawWalking(graphics, time, 0);
                    break;
                case CatAct.Leave:
                    graphics.ScaleTransform(-1, 1);
                    DrawWalking(graphics, time, 0);
                    break;
                case CatAct.Sit:
                    DrawSitting(graphics, time);
                    break;
                case CatAct.Play:
                    // It jumps at the toy, which always slips away in time.
                    hop = Math.Max(0, MascotArt.Wave(second - PlayAt, 3)) * 26;
                    DrawToy(graphics, season, second - PlayAt, hop);
                    graphics.TranslateTransform(MascotArt.Wave(second - PlayAt, 6) * 14, -hop);
                    graphics.ScaleTransform(MascotArt.Wave(second - PlayAt + 1.5, 6) < 0 ? -1 : 1, 1);
                    DrawWalking(graphics, time, hop);
                    break;
                case CatAct.Sleep:
                    DrawSleeping(graphics, time);
                    break;
            }
            graphics.Restore(state);
            if (isStroked && act != CatAct.Away)
            {
                state = graphics.Save();
                graphics.TranslateTransform(MiddleAt(time, room), Ground);
                DrawLetters(graphics, "\u2665", time * 2, Color.FromArgb(255, 90, 120));
                graphics.Restore(state);
            }
        }

        // Draws rising letters above the cat, readable even when the cat is mirrored
        // Input: graphics, text, time, colour
        // Output: none
        private static void DrawLetters(Graphics graphics, string text, double time, Color color)
        {
            GraphicsState state = graphics.Save();

            graphics.TranslateTransform(4, 38);
            using (Matrix matrix = graphics.Transform)
            {
                if (matrix.Elements[0] < 0)
                {
                    graphics.ScaleTransform(-1, 1);
                    graphics.TranslateTransform(-66, 0);
                }
            }
            MascotArt.DrawRising(graphics, text, time, color);
            graphics.Restore(state);
        }

        // Draws the cat on its four legs, looking to the right
        // Input: graphics, time, height of a jump
        // Output: none
        private static void DrawWalking(Graphics graphics, double time, float hop)
        {
            float step = hop > 0 ? 0 : MascotArt.Wave(time, 0.5) * 4;

            using (Brush fur = new SolidBrush(Fur))
            using (Brush dark = new SolidBrush(FurDark))
            {
                DrawTail(graphics, -22, -28, -36, -50 + MascotArt.Wave(time, 1.4) * 5);
                for (int i = 0; i < 4; i++)
                {
                    graphics.FillRectangle(dark, new[] { -20, -11, 6, 15 }[i] + (i % 2 == 0 ? step : -step), -12, 6, 12);
                }
                graphics.FillRectangle(fur, -24, -30, 48, 20);
                graphics.FillRectangle(dark, -12, -30, 6, 9);
                graphics.FillRectangle(dark, 0, -30, 6, 9);
                DrawHead(graphics, 24, -34, false);
            }
        }

        // Draws the cat sitting with a swinging tail
        // Input: graphics, time
        // Output: none
        private static void DrawSitting(Graphics graphics, double time)
        {
            using (Brush fur = new SolidBrush(Fur))
            using (Brush dark = new SolidBrush(FurDark))
            {
                DrawTail(graphics, -14, -5, -38, -12 + MascotArt.Wave(time, 2.4) * 8);
                graphics.FillRectangle(fur, -16, -32, 32, 32);
                graphics.FillRectangle(dark, -16, -24, 9, 5);
                graphics.FillRectangle(dark, -16, -14, 9, 5);
                graphics.FillRectangle(dark, 2, -7, 6, 7);
                graphics.FillRectangle(dark, 11, -7, 6, 7);
                DrawHead(graphics, 6, -42, time % 4 < 0.15);
            }
        }

        // Draws the sleeping cat, curled up
        // Input: graphics, time
        // Output: none
        private static void DrawSleeping(Graphics graphics, double time)
        {
            float breath = MascotArt.Wave(time, 3.6);

            using (Brush fur = new SolidBrush(Fur))
            using (Brush dark = new SolidBrush(FurDark))
            {
                graphics.FillRectangle(fur, -28, -20 - breath, 46, 20 + breath);
                graphics.FillRectangle(dark, -16, -20 - breath, 6, 8);
                graphics.FillRectangle(dark, -4, -20 - breath, 6, 8);
                DrawHead(graphics, 16, -13, true);
                DrawTail(graphics, -26, -5, 0, -3);
            }
            DrawLetters(graphics, "z", time, Color.White);
        }

        // Draws the head, looking to the right
        // Input: graphics, middle of the head, whether the eyes are closed
        // Output: none
        private static void DrawHead(Graphics graphics, float x, float y, bool isAsleep)
        {
            PointF[] leftEar = { new PointF(x - 15, y - 8), new PointF(x - 13, y - 24), new PointF(x - 3, y - 11) };
            PointF[] rightEar = { new PointF(x + 3, y - 11), new PointF(x + 13, y - 24), new PointF(x + 15, y - 8) };

            using (Brush fur = new SolidBrush(Fur))
            using (Brush dark = new SolidBrush(FurDark))
            using (Brush pink = new SolidBrush(Pink))
            using (Brush ink = new SolidBrush(Ink))
            {
                graphics.FillPolygon(dark, leftEar);
                graphics.FillPolygon(dark, rightEar);
                graphics.FillRectangle(fur, x - 16, y - 12, 32, 24);
                graphics.FillRectangle(ink, x - 6, isAsleep ? y : y - 4, 5, isAsleep ? 2.5f : 8);
                graphics.FillRectangle(ink, x + 7, isAsleep ? y : y - 4, 5, isAsleep ? 2.5f : 8);
                graphics.FillRectangle(pink, x + 1, y + 4, 5, 4);
            }
        }

        // Draws a bent tail
        // Input: graphics, where it begins, where it ends
        // Output: none
        private static void DrawTail(Graphics graphics, float x, float y, float endX, float endY)
        {
            using (Pen tail = new Pen(FurDark, 7) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                graphics.DrawBezier(tail, x, y, x - 12, y + 2, endX - 4, (y + endY) / 2, endX, endY);
            }
        }

        // Draws what the cat hunts; it rises when the cat jumps
        // Input: graphics, season, time, height of the jump
        // Output: none
        private static void DrawToy(Graphics graphics, Season season, double time, float hop)
        {
            GraphicsState state = graphics.Save();

            graphics.TranslateTransform(MascotArt.Wave(time + 0.6, 6) * 34, -62 - hop * 1.1f + MascotArt.Wave(time, 1.7) * 5);
            graphics.ScaleTransform(1.3f, 1.3f);
            SkyArt.DrawToy(graphics, season, time);
            graphics.Restore(state);
        }
    }
}
