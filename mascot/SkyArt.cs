using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ClaudeMascot
{
    // Draws the sky above and in front of the mascots, in the same units as they
    // are: y grows downward and the ground is at the bottom.
    internal static class SkyArt
    {
        // Room above the mascots
        public const int Height = 66;
        private const float WireTop = 58;
        // Where the sun rises and sets: any lower, it would cover the bubbles
        private const float Horizon = 84;
        // A leaf or a blossom takes twice as long as a snowflake
        private const double SeasonSeconds = 16;
        private const double BirdFlightSeconds = 20;
        private const double BirdSeconds = 35;
        private static readonly Color DarkCloud = Color.FromArgb(150, 160, 178);
        private static readonly Color Ink = Color.FromArgb(38, 30, 28);
        private static readonly Color Gold = Color.FromArgb(255, 200, 40);
        private static readonly Color Red = Color.FromArgb(214, 40, 57);
        private static readonly Color[] Lights = { Color.FromArgb(255, 80, 80), Color.FromArgb(90, 210, 110), Color.FromArgb(255, 205, 60), Color.FromArgb(90, 160, 255) };

        // Draws the whole sky
        // Input: graphics, size of the area, sky, time in seconds
        // Output: none
        public static void Draw(Graphics graphics, float width, float height, Sky sky, double time)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            DrawSeason(graphics, width, height, sky, time);
            if (!sky.IsDay)
            {
                DrawStars(graphics, width, time);
            }
            // Dark clouds pass behind the sun, so that they never hide all of it.
            if (sky.IsRainy)
            {
                DrawWeather(graphics, width, height, sky, time);
            }
            DrawSunOrMoon(graphics, width, sky, time);
            if (!sky.IsRainy)
            {
                DrawWeather(graphics, width, height, sky, time);
            }
            DrawHoliday(graphics, width, height, sky.Holiday, time);
        }

        // Draws the sun by day and the moon by night on an arc from left to right,
        // with a cloud that covers three quarters of them when it rains
        // Input: graphics, width, sky, time
        // Output: none
        private static void DrawSunOrMoon(Graphics graphics, float width, Sky sky, double time)
        {
            float x = 28 + sky.Place.X * (width - 76);
            float y = Horizon - sky.Place.Y * (Horizon - 26);
            Color light = sky.Light;
            GraphicsState state = graphics.Save();

            graphics.TranslateTransform(x, y);
            if (sky.Dusk > 0)
            {
                DrawGlow(graphics, 70, Color.FromArgb((int)(170 * sky.Dusk), 255, 110, 60));
            }
            using (Pen line = new Pen(Ink, 2.5f))
            using (Brush skin = new SolidBrush(light))
            using (Pen ray = new Pen(Color.FromArgb(light.R, light.G * 6 / 7, light.B * 3 / 4), 4) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                if (sky.IsDay)
                {
                    graphics.RotateTransform((float)(time * 8 % 360));
                    for (int i = 0; i < 8; i++)
                    {
                        graphics.DrawLine(ray, 19, 0, 24, 0);
                        graphics.RotateTransform(45);
                    }
                    graphics.FillEllipse(skin, -14, -14, 28, 28);
                    graphics.DrawEllipse(line, -14, -14, 28, 28);
                }
                else if (sky.Holiday == Holiday.MidAutumn)
                {
                    graphics.FillEllipse(skin, -20, -20, 40, 40);
                    graphics.DrawEllipse(line, -20, -20, 40, 40);
                }
                else
                {
                    using (GraphicsPath crescent = new GraphicsPath())
                    {
                        crescent.AddArc(-15, -15, 30, 30, 56, 248);
                        crescent.AddArc(-5.5f, -12.5f, 25, 25, 276.5f, -193);
                        crescent.CloseFigure();
                        graphics.FillPath(skin, crescent);
                        graphics.DrawPath(line, crescent);
                    }
                }
            }
            graphics.Restore(state);
            if (sky.IsRainy)
            {
                DrawCloud(graphics, x + 14, y + 16, 1, DarkCloud);
            }
        }

        // Draws light that fades to all sides
        // Input: graphics, radius, color of the middle
        // Output: none
        private static void DrawGlow(Graphics graphics, float radius, Color color)
        {
            using (GraphicsPath circle = new GraphicsPath())
            {
                circle.AddEllipse(-radius, -radius, radius * 2, radius * 2);
                using (PathGradientBrush light = new PathGradientBrush(circle) { CenterColor = color, SurroundColors = new[] { Color.FromArgb(0, color) } })
                {
                    graphics.FillPath(light, circle);
                }
            }
        }

        // Draws fireflies that wander and glow in turn
        // Input: graphics, size of the area, time
        // Output: none
        private static void DrawFireflies(Graphics graphics, float width, float height, double time)
        {
            for (int i = 0; i < 7; i++)
            {
                float light = Math.Max(0, MascotArt.Wave(time + i * 1.7, 5));
                GraphicsState state = graphics.Save();

                graphics.TranslateTransform(Spread(i) * width + MascotArt.Wave(time + i * 3, 11) * 22, height * (0.4f + 0.5f * Spread(i * 5 + 2)) + MascotArt.Wave(time + i, 7) * 12);
                DrawGlow(graphics, 13, Color.FromArgb((int)(230 * light), 215, 255, 90));
                using (Brush body = new SolidBrush(Color.FromArgb((int)(255 * light), 245, 255, 170)))
                {
                    graphics.FillEllipse(body, -2.5f, -2.5f, 5, 5);
                }
                graphics.Restore(state);
            }
        }

        // Draws twinkling stars
        // Input: graphics, width, time
        // Output: none
        private static void DrawStars(Graphics graphics, float width, double time)
        {
            for (int i = 0; i < 7; i++)
            {
                float size = 2.5f + 2 * Math.Abs(MascotArt.Wave(time + i * 0.7, 3));

                DrawStar(graphics, Spread(i) * width, 10 + i * 17 % 44, size, Gold);
            }
        }

        // Draws clouds, fog, rain, snow or lightning
        // Input: graphics, size of the area, sky, time
        // Output: none
        private static void DrawWeather(Graphics graphics, float width, float height, Sky sky, double time)
        {
            int clouds = sky.IsRainy ? 6 : 3;

            if (sky.Weather == Weather.Clear)
            {
                return;
            }
            if (sky.Weather == Weather.Fog)
            {
                DrawFog(graphics, width, height, time);
                return;
            }
            if (sky.IsRainy)
            {
                DrawRain(graphics, width, height, time);
            }
            if (sky.Weather == Weather.Snow)
            {
                DrawFalling(graphics, width, height, 14, 7, time, DrawFlake);
            }
            if (sky.Weather == Weather.Storm && time % 4 < 0.35)
            {
                DrawLightning(graphics, width * Spread((int)(time / 4)));
            }
            for (int i = 0; i < clouds; i++)
            {
                int row = (i + i / 3) % 3;
                float x = (float)((Spread(i) * width + time * (4 + i)) % (width + 90)) - 45;

                DrawCloud(graphics, x, 32 + row * 9, 0.8f + row * 0.12f, sky.IsRainy ? DarkCloud : Color.White);
            }
        }

        // Draws one cloud
        // Input: graphics, middle, size, color
        // Output: none
        public static void DrawCloud(Graphics graphics, float x, float y, float size, Color color)
        {
            GraphicsState state = graphics.Save();

            graphics.TranslateTransform(x, y);
            graphics.ScaleTransform(size, size);
            using (GraphicsPath cloud = new GraphicsPath { FillMode = FillMode.Winding })
            using (Pen edge = new Pen(Ink, 5) { LineJoin = LineJoin.Round })
            using (Brush fill = new SolidBrush(color))
            {
                cloud.AddEllipse(-36, -8, 30, 22);
                cloud.AddEllipse(-22, -22, 34, 34);
                cloud.AddEllipse(2, -14, 32, 28);
                cloud.AddRectangle(new RectangleF(-22, 0, 42, 14));
                // The fill covers the inner half of the line and its crossings.
                graphics.DrawPath(edge, cloud);
                graphics.FillPath(fill, cloud);
            }
            graphics.Restore(state);
        }

        // Draws slanted rain
        // Input: graphics, size of the area, time
        // Output: none
        private static void DrawRain(Graphics graphics, float width, float height, double time)
        {
            using (Pen drop = new Pen(Color.FromArgb(225, 50, 125, 225), 3) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                for (int i = 0; i < 26; i++)
                {
                    float phase = Phase(time / 0.9, i);
                    float x = Spread(i) * width - phase * 24;
                    float y = 46 + phase * (height - 60);

                    graphics.DrawLine(drop, x, y, x - 3, y + 11);
                }
            }
        }

        // Draws a flash
        // Input: graphics, place
        // Output: none
        private static void DrawLightning(Graphics graphics, float x)
        {
            PointF[] bolt = { new PointF(x + 4, 44), new PointF(x - 12, 76), new PointF(x - 1, 76), new PointF(x - 9, 104), new PointF(x + 15, 66), new PointF(x + 3, 66), new PointF(x + 14, 44) };

            using (Brush fill = new SolidBrush(Gold))
            using (Pen line = new Pen(Ink, 2.5f) { LineJoin = LineJoin.Round })
            {
                graphics.FillPolygon(fill, bolt);
                graphics.DrawPolygon(line, bolt);
            }
        }

        // Draws slow bands of fog
        // Input: graphics, size of the area, time
        // Output: none
        private static void DrawFog(Graphics graphics, float width, float height, double time)
        {
            for (int i = 0; i < 6; i++)
            {
                float x = MascotArt.Wave(time + i * 3, 16) * 20;
                float y = 30 + i * (height - 60) / 6;

                using (Pen band = new Pen(Color.FromArgb(120, 185, 192, 204), 12) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    graphics.DrawLine(band, 30 + x + i % 2 * 30, y, width - 60 + x + i % 2 * 30, y);
                }
            }
        }

        // Draws what belongs to the season, fewer and slower than the weather:
        // blossoms, birds, fireflies, leaves or a cold wind
        // Input: graphics, size of the area, sky, time
        // Output: none
        private static void DrawSeason(Graphics graphics, float width, float height, Sky sky, double time)
        {
            if (sky.Season == Season.Spring)
            {
                DrawFalling(graphics, width, height, 5, SeasonSeconds, time, (target, i) => DrawBlossom(target, i));
            }
            if (sky.Season == Season.Autumn)
            {
                DrawFalling(graphics, width, height, 5, SeasonSeconds, time, (target, i) => DrawLeaf(target, i % 2 == 0 ? Color.FromArgb(225, 120, 40) : Color.FromArgb(200, 70, 40)));
            }
            if (sky.Season == Season.Winter)
            {
                DrawWind(graphics, width, height, time);
            }
            if (sky.IsIcy)
            {
                DrawFalling(graphics, width, height, 4, SeasonSeconds, time, (target, i) => DrawCrystal(target, 7 + i % 2 * 2));
            }
            if (sky.HasBirds)
            {
                DrawBirds(graphics, width, time);
            }
            if (sky.HasFireflies)
            {
                DrawFireflies(graphics, width, height, time);
            }
        }

        // Draws one thing of the season for the cat: a blossom, a butterfly, a leaf or ice
        // Input: graphics, season, time
        // Output: none
        public static void DrawToy(Graphics graphics, Season season, double time)
        {
            float wing = 0.35f + 0.65f * Math.Abs(MascotArt.Wave(time, 0.5));

            if (season != Season.Summer)
            {
                graphics.RotateTransform(MascotArt.Wave(time, 2) * 40);
            }
            switch (season)
            {
                case Season.Spring:
                    DrawBlossom(graphics, 0);
                    break;
                case Season.Autumn:
                    DrawLeaf(graphics, Color.FromArgb(225, 120, 40));
                    break;
                case Season.Winter:
                    DrawCrystal(graphics, 9);
                    break;
                default:
                    using (Brush color = new SolidBrush(Color.FromArgb(255, 170, 50)))
                    using (Pen line = new Pen(Ink, 1.5f))
                    {
                        foreach (int side in new[] { -1, 1 })
                        {
                            graphics.FillEllipse(color, side < 0 ? -11 * wing : 0, -8, 11 * wing, 13);
                            graphics.DrawEllipse(line, side < 0 ? -11 * wing : 0, -8, 11 * wing, 13);
                        }
                        graphics.DrawLine(line, 0, -7, 0, 6);
                    }
                    break;
            }
        }

        // Draws a whole blossom or a single petal
        // Input: graphics, number of the thing
        // Output: none
        private static void DrawBlossom(Graphics graphics, int number)
        {
            Color pink = Color.FromArgb(255, 170, 200);

            if (number % 2 != 0)
            {
                DrawPetal(graphics, pink);
                return;
            }
            using (Brush petal = new SolidBrush(pink))
            using (Brush heart = new SolidBrush(Gold))
            using (Pen line = new Pen(Ink, 1.5f))
            {
                for (int i = 0; i < 5; i++)
                {
                    graphics.RotateTransform(72);
                    graphics.FillEllipse(petal, 1, -4, 9, 8);
                    graphics.DrawEllipse(line, 1, -4, 9, 8);
                }
                graphics.FillEllipse(heart, -3, -3, 6, 6);
            }
        }

        // Draws a crystal of ice with six arms
        // Input: graphics, length of an arm
        // Output: none
        private static void DrawCrystal(Graphics graphics, float size)
        {
            // The dark line below shows the crystal on white.
            using (Pen edge = new Pen(Color.FromArgb(90, 140, 200), 4) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (Pen ice = new Pen(Color.FromArgb(225, 242, 255), 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                foreach (Pen pen in new[] { edge, ice })
                {
                    for (int i = 0; i < 6; i++)
                    {
                        graphics.RotateTransform(60);
                        graphics.DrawLine(pen, 0, 0, size, 0);
                        graphics.DrawLine(pen, size * 0.55f, 0, size * 0.85f, -size * 0.3f);
                        graphics.DrawLine(pen, size * 0.55f, 0, size * 0.85f, size * 0.3f);
                    }
                }
            }
        }

        // Draws slow gusts of wind that end in a curl
        // Input: graphics, size of the area, time
        // Output: none
        private static void DrawWind(Graphics graphics, float width, float height, double time)
        {
            for (int i = 0; i < 2; i++)
            {
                float phase = Phase(time / SeasonSeconds, i);
                float x = phase * (width + 120) - 100;
                float y = height * (0.42f + i * 0.2f) + MascotArt.Wave(time + i, 7) * 5;
                int alpha = (int)(190 * Math.Sin(phase * Math.PI));

                using (Pen gust = new Pen(Color.FromArgb(alpha, 150, 185, 220), 3) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    graphics.DrawBezier(gust, x, y, x + 25, y - 7, x + 45, y + 7, x + 72, y);
                    graphics.DrawArc(gust, x + 62, y - 16, 16, 16, 90, -240);
                    graphics.DrawBezier(gust, x + 18, y + 10, x + 32, y + 5, x + 46, y + 14, x + 60, y + 9);
                }
            }
        }

        // Draws a small flock that crosses the sky now and then
        // Input: graphics, width, time
        // Output: none
        private static void DrawBirds(Graphics graphics, float width, double time)
        {
            float x = (float)(time % BirdSeconds / BirdFlightSeconds) * (width + 120) - 20;

            for (int i = 0; i < 3; i++)
            {
                GraphicsState state = graphics.Save();

                // One leads, the others follow on both sides.
                graphics.TranslateTransform(x - (i + 1) / 2 * 30, 62 + (i == 1 ? -15 : i * 7) + MascotArt.Wave(time + i, 5) * 4);
                DrawBird(graphics, MascotArt.Wave(time + i * 0.2, 0.9));
                graphics.Restore(state);
            }
        }

        // Draws one bird that flies to the right
        // Input: graphics, wing (-1 down, 1 up)
        // Output: none
        private static void DrawBird(Graphics graphics, float wing)
        {
            PointF[] tail = { new PointF(-7, -1), new PointF(-16, -5), new PointF(-14, 3) };
            PointF[] beak = { new PointF(9, -3), new PointF(15, 0), new PointF(8, 2) };
            PointF[] feathers = { new PointF(-5, -1), new PointF(-4, -1 - wing * 14), new PointF(5, -1) };

            using (Brush body = new SolidBrush(Color.FromArgb(120, 190, 240)))
            using (Brush dark = new SolidBrush(Color.FromArgb(60, 130, 200)))
            using (Brush orange = new SolidBrush(Color.FromArgb(255, 160, 40)))
            using (Brush eye = new SolidBrush(Ink))
            using (Pen line = new Pen(Ink, 1.8f) { LineJoin = LineJoin.Round })
            {
                graphics.FillPolygon(dark, tail);
                graphics.DrawPolygon(line, tail);
                graphics.FillPolygon(orange, beak);
                graphics.DrawPolygon(line, beak);
                graphics.FillEllipse(body, -10, -6, 21, 12);
                graphics.DrawEllipse(line, -10, -6, 21, 12);
                graphics.FillEllipse(eye, 5, -3, 3, 3);
                graphics.FillPolygon(dark, feathers);
                graphics.DrawPolygon(line, feathers);
            }
        }

        // Lets small things float down, swinging and turning
        // Input: graphics, size of the area, how many, seconds for the way down, time,
        // function that draws one of them
        // Output: none
        private static void DrawFalling(Graphics graphics, float width, float height, int count, double seconds, double time, Action<Graphics, int> draw)
        {
            for (int i = 0; i < count; i++)
            {
                GraphicsState state = graphics.Save();
                float phase = Phase(time / seconds, i);

                graphics.TranslateTransform(Spread(i) * width + MascotArt.Wave(time + i, seconds / 2) * 9, 48 + phase * (height - 54));
                graphics.RotateTransform((float)(time * 280 / seconds + i * 70) % 360);
                draw(graphics, i);
                graphics.Restore(state);
            }
        }

        // Draws a snowflake that can be seen on white, too
        // Input: graphics, number of the flake
        // Output: none
        private static void DrawFlake(Graphics graphics, int number)
        {
            float size = 3 + number % 3;

            using (Pen edge = new Pen(Color.FromArgb(120, 165, 215), 2))
            {
                graphics.FillEllipse(Brushes.White, -size, -size, size * 2, size * 2);
                graphics.DrawEllipse(edge, -size, -size, size * 2, size * 2);
            }
        }

        // Draws a petal
        // Input: graphics, color
        // Output: none
        private static void DrawPetal(Graphics graphics, Color color)
        {
            using (Brush fill = new SolidBrush(color))
            using (Pen line = new Pen(Ink, 1.5f))
            {
                graphics.FillEllipse(fill, -6, -4, 12, 8);
                graphics.DrawEllipse(line, -6, -4, 12, 8);
            }
        }

        // Draws a pointed leaf
        // Input: graphics, color
        // Output: none
        private static void DrawLeaf(Graphics graphics, Color color)
        {
            PointF[] leaf = { new PointF(-9, 0), new PointF(0, -6), new PointF(9, 0), new PointF(0, 6) };

            using (Brush fill = new SolidBrush(color))
            using (Pen line = new Pen(Ink, 1.5f) { LineJoin = LineJoin.Round })
            {
                graphics.FillClosedCurve(fill, leaf);
                graphics.DrawClosedCurve(line, leaf);
                graphics.DrawLine(line, -13, 0, 5, 0);
            }
        }

        // Draws what belongs to a holiday
        // Input: graphics, size of the area, holiday, time
        // Output: none
        private static void DrawHoliday(Graphics graphics, float width, float height, Holiday holiday, double time)
        {
            switch (holiday)
            {
                case Holiday.NewYear:
                    DrawFireworks(graphics, width, time);
                    break;
                case Holiday.Tet:
                    DrawFalling(graphics, width, height, 6, 9, time, (target, i) => DrawPetal(target, Gold));
                    DrawGarland(graphics, width, 3, time, (target, i) => DrawLantern(target));
                    break;
                case Holiday.Valentine:
                    DrawHearts(graphics, width, height, time);
                    break;
                case Holiday.National:
                    DrawGarland(graphics, width, 5, time, (target, i) => DrawFlag(target));
                    break;
                case Holiday.MidAutumn:
                    DrawGarland(graphics, width, 4, time, (target, i) => DrawStar(target, 0, 17, 13, i % 2 == 0 ? Red : Gold));
                    break;
                case Holiday.Halloween:
                    DrawGarland(graphics, width, 4, time, (target, i) => DrawPumpkin(target));
                    break;
                case Holiday.Christmas:
                    DrawGarland(graphics, width, 9, time, (target, i) => DrawLight(target, i, time));
                    break;
            }
        }

        // Hangs things on a wire above the heads
        // Input: graphics, width, how many, time, function that draws one of them
        // below the point where it hangs
        // Output: none
        private static void DrawGarland(Graphics graphics, float width, int count, double time, Action<Graphics, int> draw)
        {
            PointF[] wire = new PointF[count + 2];

            for (int i = 0; i < wire.Length; i++)
            {
                float x = (float)i / (count + 1);

                wire[i] = new PointF(x * width, WireTop + (float)Math.Sin(x * Math.PI) * 12);
            }
            using (Pen line = new Pen(Ink, 2))
            {
                graphics.DrawCurve(line, wire);
            }
            for (int i = 0; i < count; i++)
            {
                GraphicsState state = graphics.Save();

                graphics.TranslateTransform(wire[i + 1].X, wire[i + 1].Y);
                graphics.RotateTransform(MascotArt.Wave(time + i * 0.6, 3) * 9);
                draw(graphics, i);
                graphics.Restore(state);
            }
        }

        // Draws a small lamp that goes on and off
        // Input: graphics, number of the lamp, time
        // Output: none
        private static void DrawLight(Graphics graphics, int number, double time)
        {
            Color color = Lights[number % Lights.Length];
            bool isOn = ((int)(time / 0.7) + number) % 3 != 0;

            using (Brush glow = new SolidBrush(Color.FromArgb(90, color)))
            using (Brush fill = new SolidBrush(isOn ? color : Darken(color)))
            using (Pen line = new Pen(Ink, 1.8f))
            {
                if (isOn)
                {
                    graphics.FillEllipse(glow, -11, -3, 22, 24);
                }
                graphics.FillEllipse(fill, -5.5f, 2, 11, 14);
                graphics.DrawEllipse(line, -5.5f, 2, 11, 14);
            }
        }

        // Darkens a color
        // Input: color
        // Output: color
        private static Color Darken(Color color)
        {
            return Color.FromArgb(color.R / 2, color.G / 2, color.B / 2);
        }

        // Draws a red lantern with a tassel
        // Input: graphics
        // Output: none
        private static void DrawLantern(Graphics graphics)
        {
            using (Brush paper = new SolidBrush(Red))
            using (Brush gold = new SolidBrush(Gold))
            using (Pen line = new Pen(Ink, 2.5f))
            using (Pen rib = new Pen(Gold, 1.8f))
            using (Pen tassel = new Pen(Gold, 4))
            {
                graphics.DrawLine(line, 0, 0, 0, 7);
                graphics.DrawLine(tassel, 0, 32, 0, 45);
                graphics.FillEllipse(paper, -15, 8, 30, 24);
                graphics.DrawEllipse(rib, -6, 8, 12, 24);
                graphics.DrawEllipse(line, -15, 8, 30, 24);
                graphics.FillRectangle(gold, -7, 5, 14, 5);
                graphics.FillRectangle(gold, -7, 30, 14, 5);
            }
        }

        // Draws the flag of Vietnam
        // Input: graphics
        // Output: none
        private static void DrawFlag(Graphics graphics)
        {
            using (Brush cloth = new SolidBrush(Color.FromArgb(218, 37, 29)))
            using (Pen line = new Pen(Ink, 2))
            {
                graphics.FillRectangle(cloth, -17, 1, 34, 23);
                graphics.DrawRectangle(line, -17, 1, 34, 23);
            }
            DrawStar(graphics, 0, 13, 8, Color.FromArgb(255, 255, 0));
        }

        // Draws a pumpkin with a face
        // Input: graphics
        // Output: none
        private static void DrawPumpkin(Graphics graphics)
        {
            using (Brush skin = new SolidBrush(Color.FromArgb(240, 130, 30)))
            using (Brush light = new SolidBrush(Color.FromArgb(255, 225, 90)))
            using (Pen line = new Pen(Ink, 2.5f))
            using (Pen stem = new Pen(Color.FromArgb(70, 130, 60), 5))
            {
                graphics.DrawLine(stem, 0, 0, 0, 9);
                graphics.FillEllipse(skin, -17, 6, 34, 26);
                graphics.DrawEllipse(line, -17, 6, 34, 26);
                graphics.FillPolygon(light, new[] { new PointF(-10, 18), new PointF(-6, 11), new PointF(-2, 18) });
                graphics.FillPolygon(light, new[] { new PointF(2, 18), new PointF(6, 11), new PointF(10, 18) });
                graphics.FillPolygon(light, new[] { new PointF(-10, 21), new PointF(-4, 24), new PointF(0, 21), new PointF(4, 24), new PointF(10, 21), new PointF(0, 29) });
            }
        }

        // Draws a star with five points
        // Input: graphics, middle, size, color
        // Output: none
        private static void DrawStar(Graphics graphics, float x, float y, float size, Color color)
        {
            PointF[] points = new PointF[10];

            for (int i = 0; i < points.Length; i++)
            {
                double angle = Math.PI * (i / 5.0 - 0.5);
                float reach = i % 2 == 0 ? size : size * 0.42f;

                points[i] = new PointF(x + (float)Math.Cos(angle) * reach, y + (float)Math.Sin(angle) * reach);
            }
            using (Brush fill = new SolidBrush(color))
            using (Pen line = new Pen(Ink, Math.Min(2, size / 3)) { LineJoin = LineJoin.Round })
            {
                graphics.DrawPolygon(line, points);
                graphics.FillPolygon(fill, points);
            }
        }

        // Draws hearts that float up
        // Input: graphics, size of the area, time
        // Output: none
        private static void DrawHearts(Graphics graphics, float width, float height, double time)
        {
            for (int i = 0; i < 8; i++)
            {
                float phase = Phase(time / 6, i);
                GraphicsState state = graphics.Save();

                graphics.TranslateTransform(Spread(i) * width + MascotArt.Wave(time + i, 3) * 6, height * 0.75f - phase * (height * 0.75f - 20));
                using (GraphicsPath heart = new GraphicsPath())
                using (Brush fill = new SolidBrush(Color.FromArgb((int)(255 * Math.Min(1, 3 - 3 * phase)), 240, 70, 110)))
                {
                    heart.AddBezier(0, 9, -18, -4, -8, -14, 0, -5);
                    heart.AddBezier(0, -5, 8, -14, 18, -4, 0, 9);
                    graphics.FillPath(fill, heart);
                }
                graphics.Restore(state);
            }
        }

        // Draws fireworks that burst one after the other
        // Input: graphics, width, time
        // Output: none
        private static void DrawFireworks(Graphics graphics, float width, double time)
        {
            for (int i = 0; i < 3; i++)
            {
                float phase = Phase(time / 2.4, i);
                float x = width * Spread(i * 3 + (int)(time / 2.4 + i * 0.7549) % 5);
                float reach = 10 + 34 * (float)Math.Sqrt(phase);

                using (Pen spark = new Pen(Color.FromArgb((int)(255 * (1 - phase)), Lights[i]), 4) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    for (int k = 0; k < 10; k++)
                    {
                        float dx = (float)Math.Cos(k * Math.PI / 5);
                        float dy = (float)Math.Sin(k * Math.PI / 5);

                        graphics.DrawLine(spark, x + dx * reach * 0.6f, 48 + dy * reach * 0.6f, x + dx * reach, 48 + dy * reach);
                    }
                }
            }
        }

        // Spreads numbers evenly but not regularly
        // Input: number
        // Output: 0 to 1
        private static float Spread(int number)
        {
            return (float)((number + 1) * 0.618034 % 1);
        }

        // Lets many things repeat the same way at different moments
        // Input: turns so far, number of the thing
        // Output: 0 to 1
        public static float Phase(double turns, int number)
        {
            // An uneven start keeps the drops from falling in rows.
            return (float)((turns + Math.Abs(Math.Sin(number * 12.9898) * 43758.5453)) % 1);
        }
    }
}
