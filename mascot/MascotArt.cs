using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;

namespace ClaudeMascot
{
    // Draws the Claude mascot out of blocks, as it looks in the terminal.
    // The origin is on the ground under its middle, y grows downward, and one
    // unit is Zoom pixels at 100% scale.
    internal static class MascotArt
    {
        public const int Width = 124;
        public const int Height = 180;
        public const float Zoom = 0.5f;
        private const int MostAgentsDrawn = 4;
        private const int AgentLooks = 6;
        private const float AgentScale = 0.62f;
        private const float AgentWidth = 68;
        private const float Ground = Height - 2;
        private const float Block = 6;
        private const float BodyWidth = 12 * Block;
        private const float BodyHeight = 8 * Block;
        private const float LegHeight = 2 * Block;
        private static readonly Color Skin = Color.FromArgb(217, 119, 87);
        private static readonly Color SkinDark = Color.FromArgb(184, 92, 62);
        private static readonly Color Ink = Color.FromArgb(38, 30, 28);

        // One colour for each thing to wear: 6 for agents, then 5 for sessions
        private static readonly Color[] OutfitColors =
        {
            Color.FromArgb(255, 205, 40),
            Color.FromArgb(128, 82, 200),
            Color.FromArgb(40, 110, 220),
            Color.FromArgb(0, 176, 170),
            Color.FromArgb(240, 80, 150),
            Color.FromArgb(70, 175, 70),
            Color.FromArgb(255, 200, 30),
            Color.FromArgb(58, 54, 66),
            Color.FromArgb(214, 40, 57),
            Color.White,
            Color.FromArgb(40, 130, 150),
        };

        private enum Eyes
        {
            Open,
            Closed,
            Happy,
            Crossed,
        }

        // How the figure stands in one frame
        private class Stance
        {
            public float X;
            public float Lift;
            public float Squash = 1;
            public float LeftArm;
            public float RightArm;
            public float Step;
            public bool HasArms = true;
            public bool HasLegs = true;
            public int Look = -1;
            public Eyes Eyes;
            public PointF Gaze;
        }

        // Draws the mascot in a cleared area of Width x Height
        // Input: graphics, pose, time in seconds, gaze (-1 to 1 each way), look or -1 for none
        // Output: none
        public static void Draw(Graphics graphics, Pose pose, double time, PointF gaze, int look)
        {
            GraphicsState state = Begin(graphics, Width / 2f);
            Stance stance = new Stance { Gaze = gaze, Eyes = time % 4.3 < 0.14 ? Eyes.Closed : Eyes.Open, Look = look < 0 ? -1 : AgentLooks + look % Sessions.SessionLooks };

            switch (pose)
            {
                case Pose.Sleep:
                    stance.Eyes = Eyes.Closed;
                    stance.HasLegs = false;
                    stance.Squash = 0.86f + Wave(time, 4) * 0.025f;
                    stance.LeftArm = stance.RightArm = 12;
                    DrawFigure(graphics, stance);
                    DrawSnore(graphics, time);
                    break;
                case Pose.Type:
                    stance.Gaze = new PointF(Wave(time, 2.6) * 0.6f, 1);
                    stance.HasArms = false;
                    stance.Lift = Math.Abs(Wave(time, 0.64)) * 1.2f;
                    DrawFigure(graphics, stance);
                    DrawKeyboard(graphics, time);
                    break;
                case Pose.Wave:
                    stance.LeftArm = -48 + Wave(time, 0.6) * 24;
                    stance.Lift = Math.Abs(Wave(time, 1.2)) * 2;
                    DrawFigure(graphics, stance);
                    DrawAlert(graphics, time);
                    break;
                case Pose.Jump:
                    stance.Eyes = Eyes.Happy;
                    stance.Lift = Math.Abs(Wave(time, 1.1)) * 30;
                    stance.LeftArm = stance.RightArm = -45;
                    DrawShadow(graphics, stance.Lift);
                    DrawSparkles(graphics, time);
                    DrawFigure(graphics, stance);
                    break;
                case Pose.Shake:
                    stance.Eyes = Eyes.Crossed;
                    stance.X = Wave(time, 0.12) * 1.8f;
                    stance.LeftArm = stance.RightArm = 35;
                    DrawFigure(graphics, stance);
                    break;
                case Pose.Scuttle:
                    stance.X = Wave(time, 3) * 11;
                    stance.Step = Wave(time, 0.3);
                    stance.Gaze = new PointF(Math.Sign(Wave(time + 0.75, 3)), 0);
                    stance.LeftArm = Wave(time, 0.3) * 14;
                    stance.RightArm = -stance.LeftArm;
                    DrawFigure(graphics, stance);
                    break;
                case Pose.Stretch:
                    stance.Eyes = Eyes.Closed;
                    stance.Squash = 1.1f + Wave(time, 3) * 0.07f;
                    stance.LeftArm = stance.RightArm = -62;
                    DrawFigure(graphics, stance);
                    break;
                default:
                    stance.Squash = 1 + Wave(time, 3.5) * 0.015f;
                    DrawFigure(graphics, stance);
                    break;
            }
            graphics.Restore(state);
        }

        // Tells how much room the small agents take
        // Input: number of agents
        // Output: width
        public static int AgentsWidth(int count)
        {
            return (int)(Math.Min(count, MostAgentsDrawn) * AgentWidth);
        }

        // Draws a small copy for each agent: what it wears tells who it is, and
        // what it holds tells what it does. A number stands for those that do not fit.
        // Input: graphics, agents, time
        // Output: none
        public static void DrawAgents(Graphics graphics, List<AgentStatus> agents, double time)
        {
            GraphicsState state;
            List<AgentStatus> shown = agents.OrderBy(agent => agent.IsDone).Take(MostAgentsDrawn).OrderBy(agent => agent.Look).ToList();
            int hidden = agents.Except(shown).Count(agent => !agent.IsDone);

            for (int i = 0; i < shown.Count; i++)
            {
                state = Begin(graphics, (i + 0.5f) * AgentWidth);
                graphics.ScaleTransform(AgentScale * shown[i].Size, AgentScale * shown[i].Size);
                DrawAgent(graphics, shown[i], time + i * 0.45);
                graphics.Restore(state);
            }
            if (hidden > 0)
            {
                DrawLabel(graphics, "+" + hidden, new RectangleF(shown.Count * AgentWidth - 44, Ground - 112, 44, 36));
            }
        }

        // Draws one agent at work
        // Input: graphics, agent, time
        // Output: none
        private static void DrawAgent(Graphics graphics, AgentStatus agent, double time)
        {
            float sweep = Wave(time, 1.8);
            Stance stance = new Stance { Eyes = time % 3.7 < 0.14 ? Eyes.Closed : Eyes.Open, Lift = Math.Abs(Wave(time, 1)) * 2, Look = agent.Look % AgentLooks };

            switch (agent.Work)
            {
                case Work.Type:
                    stance.HasArms = false;
                    stance.Gaze = new PointF(0, 1);
                    break;
                case Work.Search:
                    stance.Gaze = new PointF(1, sweep);
                    stance.RightArm = sweep * 18;
                    break;
                case Work.Write:
                    stance.Gaze = new PointF(1, 1);
                    stance.RightArm = 20 + Wave(time, 0.4) * 6;
                    break;
                case Work.Rest:
                    stance.Eyes = Eyes.Closed;
                    stance.HasLegs = false;
                    stance.Lift = 0;
                    stance.Squash = 0.95f + Wave(time, 3) * 0.03f;
                    break;
                case Work.Bye:
                    stance.Eyes = Eyes.Happy;
                    stance.RightArm = -45 + Wave(time, 0.6) * 25;
                    break;
                default:
                    stance.Gaze = new PointF(0.5f, -1);
                    break;
            }
            DrawFigure(graphics, stance);
            switch (agent.Work)
            {
                case Work.Type:
                    DrawKeyboard(graphics, time);
                    break;
                case Work.Search:
                    DrawMagnifier(graphics, 40, -30 + sweep * 9);
                    break;
                case Work.Write:
                    DrawNote(graphics, time);
                    break;
                case Work.Rest:
                    DrawTea(graphics, time);
                    break;
                case Work.Bye:
                    break;
                default:
                    DrawThoughts(graphics, time);
                    break;
            }
        }

        // Draws what a mascot wears: first the looks of agents, then those of sessions
        // Input: graphics, look, top of the head
        // Output: none
        private static void DrawOutfit(Graphics graphics, int look, float top)
        {
            GraphicsState state = graphics.Save();

            graphics.TranslateTransform(0, top);
            using (Brush fill = new SolidBrush(OutfitColors[look]))
            using (Pen line = new Pen(Ink, 3) { LineJoin = LineJoin.Round })
            {
                switch (look)
                {
                    case 0:
                        // Hard hat
                        graphics.FillPie(fill, -27, -24, 54, 48, 180, 180);
                        graphics.DrawPie(line, -27, -24, 54, 48, 180, 180);
                        graphics.FillRectangle(fill, -36, -5, 72, 8);
                        graphics.DrawRectangle(line, -36, -5, 72, 8);
                        break;
                    case 1:
                        // Wizard hat
                        FillShape(graphics, fill, line, new PointF(-24, 2), new PointF(24, 2), new PointF(8, -44));
                        graphics.FillRectangle(Brushes.Gold, -4, -18, 8, 8);
                        break;
                    case 2:
                        // Cap
                        FillShape(graphics, fill, line, new PointF(-24, 2), new PointF(-20, -18), new PointF(20, -18), new PointF(26, 2));
                        graphics.FillRectangle(fill, -50, -5, 30, 7);
                        graphics.DrawRectangle(line, -50, -5, 30, 7);
                        break;
                    case 3:
                        // Headphones
                        using (Pen band = new Pen(Ink, 6))
                        {
                            graphics.DrawArc(band, -39, -13, 78, 60, 180, 180);
                        }
                        graphics.FillRectangle(fill, -46, 8, 13, 24);
                        graphics.DrawRectangle(line, -46, 8, 13, 24);
                        graphics.FillRectangle(fill, 33, 8, 13, 24);
                        graphics.DrawRectangle(line, 33, 8, 13, 24);
                        break;
                    case 4:
                        // Bow
                        FillShape(graphics, fill, line, new PointF(0, -7), new PointF(-25, -22), new PointF(-25, 6));
                        FillShape(graphics, fill, line, new PointF(0, -7), new PointF(25, -22), new PointF(25, 6));
                        graphics.FillRectangle(fill, -6, -13, 12, 12);
                        graphics.DrawRectangle(line, -6, -13, 12, 12);
                        break;
                    case 5:
                        // Sprout
                        graphics.DrawLine(line, 0, 0, 0, -18);
                        FillShape(graphics, fill, line, new PointF(0, -15), new PointF(-14, -34), new PointF(-28, -22));
                        FillShape(graphics, fill, line, new PointF(0, -15), new PointF(14, -34), new PointF(28, -22));
                        break;
                    case 6:
                        // Crown
                        FillShape(graphics, fill, line, new PointF(-26, 2), new PointF(-30, -28), new PointF(-14, -14), new PointF(0, -34), new PointF(14, -14), new PointF(30, -28), new PointF(26, 2));
                        graphics.FillRectangle(Brushes.Crimson, -4, -11, 8, 8);
                        break;
                    case 7:
                        // Top hat
                        graphics.FillRectangle(fill, -20, -40, 40, 38);
                        graphics.DrawRectangle(line, -20, -40, 40, 38);
                        graphics.FillRectangle(Brushes.Crimson, -19, -13, 38, 8);
                        graphics.FillRectangle(fill, -34, -5, 68, 8);
                        graphics.DrawRectangle(line, -34, -5, 68, 8);
                        break;
                    case 8:
                        // Santa hat
                        FillShape(graphics, fill, line, new PointF(-28, 0), new PointF(28, 0), new PointF(14, -30), new PointF(38, -20), new PointF(4, -42));
                        graphics.FillRectangle(Brushes.White, -33, -7, 66, 11);
                        graphics.DrawRectangle(line, -33, -7, 66, 11);
                        graphics.FillEllipse(Brushes.White, 31, -26, 14, 14);
                        graphics.DrawEllipse(line, 31, -26, 14, 14);
                        break;
                    case 9:
                        // Chef hat
                        graphics.FillEllipse(fill, -34, -42, 30, 28);
                        graphics.DrawEllipse(line, -34, -42, 30, 28);
                        graphics.FillEllipse(fill, 4, -42, 30, 28);
                        graphics.DrawEllipse(line, 4, -42, 30, 28);
                        graphics.FillEllipse(fill, -17, -48, 34, 32);
                        graphics.DrawArc(line, -17, -48, 34, 32, 200, 140);
                        graphics.FillRectangle(fill, -24, -22, 48, 24);
                        graphics.DrawRectangle(line, -24, -16, 48, 18);
                        break;
                    default:
                        // Woolly hat
                        graphics.FillPie(fill, -30, -32, 60, 60, 180, 180);
                        graphics.DrawArc(line, -30, -32, 60, 60, 180, 180);
                        graphics.FillRectangle(Brushes.White, -33, -7, 66, 10);
                        graphics.DrawRectangle(line, -33, -7, 66, 10);
                        graphics.FillEllipse(Brushes.White, -8, -44, 16, 16);
                        graphics.DrawEllipse(line, -8, -44, 16, 16);
                        break;
                }
            }
            graphics.Restore(state);
        }

        // Draws a filled shape with an outline
        // Input: graphics, colour, outline, corners
        // Output: none
        private static void FillShape(Graphics graphics, Brush fill, Pen line, params PointF[] corners)
        {
            graphics.FillPolygon(fill, corners);
            graphics.DrawPolygon(line, corners);
        }

        // Draws a magnifying glass
        // Input: graphics, middle of the glass
        // Output: none
        private static void DrawMagnifier(Graphics graphics, float x, float y)
        {
            using (Brush glass = new SolidBrush(Color.FromArgb(225, 205, 235, 250)))
            using (Pen rim = new Pen(Ink, 5))
            using (Pen handle = new Pen(Ink, 8))
            {
                graphics.DrawLine(handle, x - 9, y + 10, x - 20, y + 23);
                graphics.FillEllipse(glass, x - 14, y - 14, 28, 28);
                graphics.DrawEllipse(rim, x - 14, y - 14, 28, 28);
            }
        }

        // Draws a sheet of paper with a moving pencil
        // Input: graphics, time
        // Output: none
        private static void DrawNote(Graphics graphics, double time)
        {
            float tip = 22 + Wave(time, 0.8) * 9;

            using (Pen line = new Pen(Ink, 3))
            using (Pen text = new Pen(Color.FromArgb(150, 146, 138), 3))
            using (Pen pencil = new Pen(Color.FromArgb(255, 196, 0), 8))
            {
                graphics.FillRectangle(Brushes.White, 4, -34, 36, 33);
                graphics.DrawRectangle(line, 4, -34, 36, 33);
                graphics.DrawLine(text, 10, -26, 34, -26);
                graphics.DrawLine(text, 10, -18, 34, -18);
                graphics.DrawLine(text, 10, -10, tip, -10);
                graphics.DrawLine(line, tip, -10, tip + 7, -19);
                graphics.DrawLine(pencil, tip + 6, -18, tip + 22, -40);
            }
        }

        // Draws a steaming cup of tea
        // Input: graphics, time
        // Output: none
        private static void DrawTea(Graphics graphics, double time)
        {
            float drift = Wave(time, 1.6) * 3;

            using (Pen line = new Pen(Ink, 3))
            using (Pen steam = new Pen(Color.White, 3.5f))
            {
                graphics.DrawEllipse(line, 34, -21, 16, 13);
                graphics.FillRectangle(Brushes.White, 14, -25, 25, 23);
                graphics.DrawRectangle(line, 14, -25, 25, 23);
                graphics.DrawBezier(steam, 22, -30, 22 + drift, -36, 22 - drift, -40, 22, -46);
                graphics.DrawBezier(steam, 31, -30, 31 - drift, -36, 31 + drift, -40, 31, -46);
            }
        }

        // Draws three dots that light up in turn
        // Input: graphics, time
        // Output: none
        private static void DrawThoughts(Graphics graphics, double time)
        {
            int lit = (int)(time / 0.4) % 4;

            using (Pen line = new Pen(Ink, 2.5f))
            {
                for (int i = 0; i < 3; i++)
                {
                    graphics.FillEllipse(i < lit ? Brushes.White : Brushes.Gray, 28 + i * 12, -84 - i * 6, 10, 10);
                    graphics.DrawEllipse(line, 28 + i * 12, -84 - i * 6, 10, 10);
                }
            }
        }

        // Draws a speech bubble at the top of the area
        // Input: graphics, text, wanted middle, width of the whole area
        // Output: none
        public static void DrawBubble(Graphics graphics, string text, float middle, float areaWidth)
        {
            float width;

            using (Font font = CreateFont())
            {
                width = Math.Min(areaWidth - 4, graphics.MeasureString(text, font).Width + 28);
            }
            DrawLabel(graphics, text, new RectangleF(Math.Max(2, Math.Min(middle - width / 2, areaWidth - 2 - width)), 30, width, 44));
        }

        // Prepares smooth drawing from a point on the ground
        // Input: graphics, x of the new origin
        // Output: state to restore
        private static GraphicsState Begin(Graphics graphics, float x)
        {
            GraphicsState state = graphics.Save();

            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
            graphics.TranslateTransform(x, Ground);
            return state;
        }

        // Draws body, eyes, arms and legs
        // Input: graphics, stance
        // Output: none
        private static void DrawFigure(Graphics graphics, Stance stance)
        {
            GraphicsState state = graphics.Save();
            float legs = stance.HasLegs ? LegHeight : 0;
            float height = BodyHeight * stance.Squash;
            float top = -legs - height;

            graphics.TranslateTransform(stance.X, -stance.Lift);
            using (Brush skin = new SolidBrush(Skin))
            {
                if (stance.HasLegs)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float x = new[] { -5, -3, 2, 4 }[i] * Block;
                        float raised = Math.Max(0, i % 2 == 0 ? stance.Step : -stance.Step) * 5;

                        graphics.FillRectangle(skin, x, -LegHeight - 1, Block, LegHeight + 1 - raised);
                    }
                }
                if (stance.HasArms)
                {
                    DrawArm(graphics, skin, -1, top + height * 0.62f, stance.LeftArm);
                    DrawArm(graphics, skin, 1, top + height * 0.62f, stance.RightArm);
                }
                graphics.FillRectangle(skin, -BodyWidth / 2, top, BodyWidth, height);
            }
            if (stance.Look >= 0)
            {
                DrawOutfit(graphics, stance.Look, top);
            }
            DrawEye(graphics, -3.5f * Block, top + height * 0.375f, stance);
            DrawEye(graphics, 3.5f * Block, top + height * 0.375f, stance);
            graphics.Restore(state);
        }

        // Draws one arm
        // Input: graphics, colour, side (-1 left, 1 right), height of the shoulder, angle (negative is up)
        // Output: none
        private static void DrawArm(Graphics graphics, Brush skin, int side, float y, float angle)
        {
            GraphicsState state = graphics.Save();

            graphics.TranslateTransform(side * (BodyWidth / 2 - 5), y);
            graphics.ScaleTransform(side, 1);
            graphics.RotateTransform(angle);
            // A raised arm is longer, or the body would hide most of it.
            graphics.FillRectangle(skin, -4, -Block, 2 * Block + 9 + Math.Max(0, -angle) * 0.22f, 2 * Block);
            graphics.Restore(state);
        }

        // Draws one eye
        // Input: graphics, middle of the eye, stance
        // Output: none
        private static void DrawEye(Graphics graphics, float x, float y, Stance stance)
        {
            using (Brush ink = new SolidBrush(Ink))
            using (Pen line = new Pen(Ink, 3.2f))
            {
                switch (stance.Eyes)
                {
                    case Eyes.Closed:
                        graphics.FillRectangle(ink, x - 5, y + 1, 10, 3);
                        break;
                    case Eyes.Happy:
                        graphics.DrawLines(line, new[] { new PointF(x - 6, y + 4), new PointF(x, y - 4), new PointF(x + 6, y + 4) });
                        break;
                    case Eyes.Crossed:
                        graphics.DrawLine(line, x - 5, y - 5, x + 5, y + 5);
                        graphics.DrawLine(line, x - 5, y + 5, x + 5, y - 5);
                        break;
                    default:
                        graphics.FillRectangle(ink, x - Block / 2 + stance.Gaze.X * 3, y - Block + stance.Gaze.Y * 3, Block, 2 * Block);
                        break;
                }
            }
        }

        // Draws a keyboard with two busy hands
        // Input: graphics, time
        // Output: none
        private static void DrawKeyboard(Graphics graphics, double time)
        {
            float press = Wave(time, 0.32) * 6;

            using (Brush board = new SolidBrush(Color.FromArgb(232, 230, 224)))
            using (Brush keys = new SolidBrush(Color.FromArgb(150, 146, 138)))
            using (Brush hand = new SolidBrush(SkinDark))
            using (Pen edge = new Pen(Ink, 1.5f))
            {
                graphics.FillRectangle(board, -38, -13, 76, 13);
                for (int i = 0; i < 20; i++)
                {
                    graphics.FillRectangle(keys, -34 + i % 10 * 7, i < 10 ? -10 : -5.5f, 5, 3);
                }
                graphics.DrawRectangle(edge, -38, -13, 76, 13);
                graphics.FillRectangle(hand, -28, -22 - Math.Max(0, press), 13, 12);
                graphics.FillRectangle(hand, 15, -22 - Math.Max(0, -press), 13, 12);
            }
        }

        // Draws a pulsing exclamation mark
        // Input: graphics, time
        // Output: none
        private static void DrawAlert(Graphics graphics, double time)
        {
            float pulse = 1 + Math.Abs(Wave(time, 1.4)) * 0.18f;
            GraphicsState state = graphics.Save();

            graphics.TranslateTransform(40, -74);
            graphics.ScaleTransform(pulse, pulse);
            using (Brush fill = new SolidBrush(Color.FromArgb(214, 40, 57)))
            using (Pen edge = new Pen(Color.White, 2.5f))
            {
                graphics.FillEllipse(fill, -12, -12, 24, 24);
                graphics.DrawEllipse(edge, -12, -12, 24, 24);
                graphics.FillRectangle(Brushes.White, -1.8f, -7, 3.6f, 8);
                graphics.FillRectangle(Brushes.White, -1.8f, 3, 3.6f, 3.6f);
            }
            graphics.Restore(state);
        }

        // Draws the shadow under a jump
        // Input: graphics, height of the jump
        // Output: none
        private static void DrawShadow(Graphics graphics, float lift)
        {
            using (Brush shadow = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
            {
                graphics.FillEllipse(shadow, -32 + lift * 0.4f, -4, 64 - lift * 0.8f, 5);
            }
        }

        // Draws small stars around the happy mascot
        // Input: graphics, time
        // Output: none
        private static void DrawSparkles(Graphics graphics, double time)
        {
            PointF[] places = { new PointF(-54, -70), new PointF(52, -88), new PointF(-40, -112), new PointF(55, -20), new PointF(-55, -16) };
            float size;

            using (Brush gold = new SolidBrush(Color.FromArgb(255, 200, 70)))
            {
                for (int i = 0; i < places.Length; i++)
                {
                    size = 3 + 4 * Math.Abs(Wave(time + i * 0.23, 1.3));
                    graphics.FillRectangle(gold, places[i].X - size, places[i].Y - 1.5f, size * 2, 3);
                    graphics.FillRectangle(gold, places[i].X - 1.5f, places[i].Y - size, 3, size * 2);
                }
            }
        }

        // Draws letters that rise from the sleeping mascot
        // Input: graphics, time
        // Output: none
        private static void DrawSnore(Graphics graphics, double time)
        {
            float phase;

            for (int i = 0; i < 3; i++)
            {
                phase = (float)((time / 3 + i / 3.0) % 1);
                using (Font font = CreateFont())
                using (GraphicsPath letter = new GraphicsPath())
                using (Pen edge = new Pen(Color.FromArgb((int)(200 * (1 - phase)), 60, 50, 60), 3) { LineJoin = LineJoin.Round })
                using (Brush fill = new SolidBrush(Color.FromArgb((int)(255 * (1 - phase)), Color.White)))
                {
                    letter.AddString("z", font.FontFamily, (int)FontStyle.Bold, 12 + phase * 9, new PointF(18 + phase * 20, -62 - phase * 40), StringFormat.GenericDefault);
                    graphics.DrawPath(edge, letter);
                    graphics.FillPath(fill, letter);
                }
            }
        }

        // Draws dark text in a white box
        // Input: graphics, text, box
        // Output: none
        private static void DrawLabel(Graphics graphics, string text, RectangleF box)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
            using (Font font = CreateFont())
            using (StringFormat format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (Brush ink = new SolidBrush(Ink))
            using (Pen line = new Pen(Ink, 1.5f / Zoom))
            {
                graphics.FillRectangle(Brushes.White, box);
                graphics.DrawRectangle(line, box.X, box.Y, box.Width, box.Height);
                graphics.DrawString(text, font, ink, box, format);
            }
        }

        // Creates the font of all labels, readable at any zoom
        // Input: none
        // Output: font that the caller disposes
        private static Font CreateFont()
        {
            return new Font("Segoe UI", 12 / Zoom, FontStyle.Bold, GraphicsUnit.Pixel);
        }

        // Swings between -1 and 1
        // Input: time, seconds per swing
        // Output: position
        private static float Wave(double time, double period)
        {
            return (float)Math.Sin(time * 2 * Math.PI / period);
        }
    }
}
