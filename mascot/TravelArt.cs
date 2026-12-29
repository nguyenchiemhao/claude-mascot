using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ClaudeMascot
{
    // Draws how mascots come and leave. All ways but the jump run backwards when a
    // mascot leaves. The origin is always at its feet.
    internal static class TravelArt
    {
        private const float SkyHeight = 120;
        private const float HopHeight = 55;
        private const float FarScale = 0.15f;
        // Part of the way in when it lands, and of the way out when it takes off
        private const float Landing = 0.6f;
        private const float TakeOff = 0.3f;
        private const float PortalHeight = 5;
        private const float FigureHeight = 100;
        private const float UfoHeight = 146;
        private static readonly Color Ink = Color.FromArgb(38, 30, 28);

        // Draws a mascot with everything that brings it or takes it away
        // Input: graphics, way, part of the way in and out, 0 to 1; distance to the
        // session of an agent, 0 for a session; function that draws the mascot
        // Output: none
        public static void Draw(Graphics graphics, Way way, float coming, float leaving, float home, Action draw)
        {
            GraphicsState state = graphics.Save();
            float here = leaving > 0 ? 1 - leaving : coming;
            bool isTravelling = here < 1 && way != Way.None;

            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (isTravelling)
            {
                DrawBehind(graphics, way, coming, leaving, here);
            }
            Move(graphics, way, coming, leaving, home);
            // It appears behind the smoke, and leaves the saucer after the beam is on.
            if (!isTravelling || here > (way == Way.Smoke ? 0.5f : way == Way.Ufo ? 0.2f : 0))
            {
                draw();
            }
            graphics.Restore(state);
            if (isTravelling)
            {
                state = graphics.Save();
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                DrawBefore(graphics, way, here);
                graphics.Restore(state);
            }
        }

        // Moves a mascot along its way
        // Input: graphics, which stays changed; way, part of the way in and out, 0 to 1;
        // distance to the session of an agent, 0 for a session
        // Output: none
        public static void Move(Graphics graphics, Way way, float coming, float leaving, float home)
        {
            float here = leaving > 0 ? 1 - leaving : coming;
            float away = 1 - here;
            float part;

            if (here >= 1)
            {
                return;
            }
            switch (way)
            {
                case Way.Spin:
                    // It turns around its middle.
                    graphics.TranslateTransform(0, -35);
                    graphics.RotateTransform(-720 * away * away);
                    graphics.ScaleTransform(Math.Max(0.02f, here), Math.Max(0.02f, here));
                    graphics.TranslateTransform(0, 35);
                    break;
                case Way.Portal:
                    part = Part(here, 0.2f, 0.8f);
                    graphics.SetClip(new RectangleF(-MascotArt.Width, -MascotArt.Height, 2 * MascotArt.Width, MascotArt.Height - PortalHeight * (1 - part)), CombineMode.Intersect);
                    graphics.TranslateTransform(0, FigureHeight * (1 - part));
                    break;
                case Way.Balloon:
                    MoveBalloon(graphics, here);
                    break;
                case Way.Ufo:
                    part = Part(here, 0.2f, 0.8f);
                    graphics.TranslateTransform(0, -SkyHeight * (1 - part));
                    graphics.ScaleTransform(Math.Max(0.02f, part), Math.Max(0.02f, part));
                    break;
                case Way.Jump:
                    Jump(graphics, coming, leaving, home);
                    break;
            }
        }

        // Moves a mascot from the sky, or in a hop from the session of an agent, to a
        // soft landing; and back again after a crouch
        // Input: graphics, which stays changed; part of the way in and out, 0 to 1;
        // distance to the session of an agent, 0 for a session
        // Output: none
        private static void Jump(Graphics graphics, float coming, float leaving, float home)
        {
            // 0 at its place, 1 far away
            float away = leaving > 0 ? Part(leaving, TakeOff, 1) : 1 - Part(coming, 0, Landing);
            float bend = leaving > 0 ? Part(leaving, 0, TakeOff) : Part(coming, Landing, 1);
            float squash = 1 - 0.28f * (float)Math.Sin(bend * Math.PI);
            float scale = 1 - (1 - FarScale) * away;
            // It falls faster and faster, and slows down on its way up.
            float height = home == 0 ? SkyHeight * away * (2 - away) : HopHeight * 4 * away * (1 - away);

            graphics.TranslateTransform(home * away, -height);
            graphics.ScaleTransform(scale * (2 - squash), scale * squash);
        }

        // Moves a mascot and its balloon, which sway in the wind
        // Input: graphics, which stays changed; how much it is here, 0 to 1
        // Output: none
        private static void MoveBalloon(Graphics graphics, float here)
        {
            float away = 1 - Part(here, 0, 0.85f);
            float scale = 1 - (1 - FarScale) * away;

            graphics.TranslateTransform((float)Math.Sin(here * 9) * 12 * away, -110 * away);
            graphics.ScaleTransform(scale, scale);
        }

        // Draws what is behind a travelling mascot
        // Input: graphics, way, part of the way in and out, how much it is here, 0 to 1
        // Output: none
        private static void DrawBehind(Graphics graphics, Way way, float coming, float leaving, float here)
        {
            float open;

            switch (way)
            {
                case Way.Jump:
                    DrawDust(graphics, leaving > 0 ? Part(leaving, TakeOff, 1) : Part(coming, Landing, 1));
                    break;
                case Way.Portal:
                    open = 44 * Math.Min(Part(here, 0, 0.2f), 1 - Part(here, 0.8f, 1));
                    using (Brush rim = new SolidBrush(Color.FromArgb(170, 110, 255)))
                    using (Brush hole = new SolidBrush(Color.FromArgb(48, 22, 92)))
                    {
                        graphics.FillEllipse(rim, -open - 6, -2 * PortalHeight - 1, 2 * open + 12, 2 * PortalHeight + 2);
                        graphics.FillEllipse(hole, -open, -2 * PortalHeight + 1, 2 * open, 2 * PortalHeight - 2);
                    }
                    break;
                case Way.Ufo:
                    open = Math.Min(Part(here, 0.1f, 0.25f), 1 - Part(here, 0.8f, 0.9f));
                    using (Brush beam = new SolidBrush(Color.FromArgb((int)(120 * open), 190, 255, 170)))
                    {
                        graphics.FillPolygon(beam, new[] { new PointF(-16, -UfoHeight), new PointF(16, -UfoHeight), new PointF(50, 0), new PointF(-50, 0) });
                    }
                    break;
            }
        }

        // Draws what is in front of a travelling mascot
        // Input: graphics, way, how much it is here, 0 to 1
        // Output: none
        private static void DrawBefore(Graphics graphics, Way way, float here)
        {
            float size;

            switch (way)
            {
                case Way.Spin:
                    DrawStars(graphics, here);
                    break;
                case Way.Smoke:
                    DrawSmoke(graphics, here);
                    break;
                case Way.Balloon:
                    MoveBalloon(graphics, here);
                    // It bursts at the end, or fills up before it leaves.
                    DrawBalloon(graphics, 1 - Part(here, 0.85f, 1));
                    break;
                case Way.Ufo:
                    size = Math.Min(Part(here, 0, 0.2f), 1 - Part(here, 0.85f, 1));
                    graphics.TranslateTransform(0, -UfoHeight);
                    graphics.ScaleTransform(Math.Max(0.02f, size), Math.Max(0.02f, size));
                    DrawUfo(graphics);
                    break;
            }
        }

        // Draws the dust where a mascot lands or takes off
        // Input: graphics, age of the dust, 0 to 1
        // Output: none
        private static void DrawDust(Graphics graphics, float age)
        {
            float size;

            if (age <= 0)
            {
                return;
            }
            using (Brush dust = new SolidBrush(Color.FromArgb((int)(210 * (1 - age)), 235, 228, 218)))
            {
                for (int i = 0; i < 6; i++)
                {
                    size = (16 - i / 2 * 3) * (0.6f + age * 0.6f);
                    graphics.FillEllipse(dust, (i % 2 == 0 ? -1 : 1) * (22 + age * (14 + i / 2 * 9)) - size / 2, -size * (0.7f + age * 0.5f), size, size);
                }
            }
        }

        // Draws stars that fly away from a spinning mascot
        // Input: graphics, how much it is here, 0 to 1
        // Output: none
        private static void DrawStars(Graphics graphics, float here)
        {
            float size = 9 * (float)Math.Sin(here * Math.PI);
            float x;
            float y;

            using (Brush gold = new SolidBrush(Color.FromArgb(255, 200, 70)))
            {
                for (int i = 0; i < 5; i++)
                {
                    x = (float)Math.Cos(i * 1.257 + here * 3) * (24 + 32 * here);
                    y = -45 + (float)Math.Sin(i * 1.257 + here * 3) * (24 + 32 * here);
                    graphics.FillPolygon(gold, new[] { new PointF(x, y - size), new PointF(x + size * 0.3f, y - size * 0.3f), new PointF(x + size, y), new PointF(x + size * 0.3f, y + size * 0.3f), new PointF(x, y + size), new PointF(x - size * 0.3f, y + size * 0.3f), new PointF(x - size, y), new PointF(x - size * 0.3f, y - size * 0.3f) });
                }
            }
        }

        // Draws the smoke of a magic trick, thickest in the middle of the way
        // Input: graphics, how much the mascot is here, 0 to 1
        // Output: none
        private static void DrawSmoke(Graphics graphics, float here)
        {
            PointF[] places = { new PointF(-34, -20), new PointF(34, -20), new PointF(0, -18), new PointF(-30, -52), new PointF(30, -52), new PointF(0, -50), new PointF(-16, -84), new PointF(17, -82) };
            float thick = (float)Math.Sin(here * Math.PI);
            float spread = 0.6f + 0.5f * here;
            float size;

            for (int i = 0; i < places.Length; i++)
            {
                size = (44 + i % 3 * 5) * (0.35f + 0.65f * thick);
                using (Brush smoke = new SolidBrush(Color.FromArgb((int)(255 * Math.Min(1, thick * 1.2f)), 232 - i % 3 * 12, 226 - i % 3 * 12, 240 - i % 3 * 8)))
                {
                    graphics.FillEllipse(smoke, places[i].X * spread - size / 2, places[i].Y - size / 2, size, size);
                }
            }
        }

        // Draws a balloon on a string in the right hand
        // Input: graphics, size, 1 for a full balloon
        // Output: none
        private static void DrawBalloon(Graphics graphics, float size)
        {
            if (size <= 0)
            {
                return;
            }
            using (Pen line = new Pen(Ink, 2.5f))
            using (Brush red = new SolidBrush(Color.FromArgb(232, 60, 80)))
            using (Brush shine = new SolidBrush(Color.FromArgb(170, 255, 255, 255)))
            {
                graphics.DrawLine(line, 44, -36, 38, -118);
                graphics.TranslateTransform(38, -118);
                graphics.ScaleTransform(size, size);
                graphics.FillEllipse(red, -20, -48, 40, 48);
                graphics.DrawEllipse(line, -20, -48, 40, 48);
                graphics.FillEllipse(shine, -12, -40, 9, 13);
            }
        }

        // Draws a flying saucer
        // Input: graphics with the origin in its middle
        // Output: none
        private static void DrawUfo(Graphics graphics)
        {
            using (Pen line = new Pen(Ink, 3))
            using (Brush glass = new SolidBrush(Color.FromArgb(150, 225, 255)))
            using (Brush metal = new SolidBrush(Color.FromArgb(170, 178, 196)))
            using (Brush lamp = new SolidBrush(Color.FromArgb(255, 215, 80)))
            {
                graphics.FillEllipse(glass, -20, -26, 40, 36);
                graphics.DrawEllipse(line, -20, -26, 40, 36);
                graphics.FillEllipse(metal, -46, -10, 92, 22);
                graphics.DrawEllipse(line, -46, -10, 92, 22);
                for (int i = -1; i <= 1; i++)
                {
                    graphics.FillEllipse(lamp, i * 24 - 4, -3, 8, 8);
                }
            }
        }

        // Works out how much of a part of the way is done
        // Input: place on the whole way, start and end of the part
        // Output: 0 before the start, 1 after the end
        private static float Part(float place, float start, float end)
        {
            return Math.Max(0, Math.Min(1, (place - start) / (end - start)));
        }
    }
}
