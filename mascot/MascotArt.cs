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
        private const int Headphones = 3;
        private const int SantaLook = 2;
        private const int Beret = 11;
        private const int Nightcap = 12;
        private const int StrawHat = 13;
        private const int OtherColors = 14;
        private const int OtherStrawHat = 19;
        private const int Hats = 5;
        private const float AgentScale = 0.62f;
        private const float StepsWidth = 116;
        public const float StepsHeight = 13;
        private const int MostStepLines = 12;
        // A pile below this is not worth a look, and one above that is too much
        private const float LowPile = 0.25f;
        private const float HighPile = 0.85f;
        private const int MostSheets = 11;
        private const float SheetHeight = 6;
        public const float AgentWidth = 68;
        public const int AgentsOverlap = 12;
        public const int LetterWidth = 76;
        private const float LetterHat = 0.55f;
        // Size of a mascot on a cloud, and how high it stands there
        private const float CloudScale = 0.8f;
        private const float CloudHeight = 20;
        private const float Ground = Height - 2;
        private const float Block = 6;
        private const float BodyWidth = 12 * Block;
        private const float BodyHeight = 8 * Block;
        private const float LegHeight = 2 * Block;
        private static readonly Color Skin = Color.FromArgb(217, 119, 87);
        private static readonly Color SkinDark = Color.FromArgb(184, 92, 62);
        private static readonly Color Ink = Color.FromArgb(38, 30, 28);

        // One colour for each thing to wear: 6 for agents, 5 for
        // sessions, 3 for free time, then the hats of sessions in other colours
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
            Color.FromArgb(120, 78, 56),
            Color.FromArgb(70, 100, 190),
            Color.FromArgb(235, 200, 120),
            Color.FromArgb(110, 200, 255),
            Color.FromArgb(130, 60, 150),
            Color.FromArgb(30, 140, 80),
            Color.FromArgb(255, 170, 200),
            Color.FromArgb(235, 130, 40),
            Color.FromArgb(150, 200, 90),
        };

        private enum Eyes
        {
            Open,
            Closed,
            Happy,
            Crossed,
            Shades,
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
            public Gear Gear;
        }

        // Draws a cloud and lets the mascot stand on it, a little smaller, so that the
        // cloud stays behind everything the mascot does
        // Input: graphics, moved to the place of the mascot; it stays changed
        // Output: none
        public static void StandOnCloud(Graphics graphics)
        {
            SkyArt.DrawCloud(graphics, Width / 2f, Height - 21, 1.4f, Color.White);
            graphics.TranslateTransform(Width / 2f, Height - CloudHeight);
            graphics.ScaleTransform(CloudScale, CloudScale);
            graphics.TranslateTransform(-Width / 2f, -Height);
        }

        // Draws the mascot in a cleared area of Width x Height
        // Input: graphics, pose, time in seconds, gaze (-1 to 1 each way), hat from HatFor,
        // gear, how high the paper pile is (0 to 1)
        // Output: none
        public static void Draw(Graphics graphics, Pose pose, double time, PointF gaze, int look, Gear gear = Gear.None, float pile = 0)
        {
            GraphicsState state = Begin(graphics, Width / 2f);
            Stance stance = new Stance { Gaze = gaze, Eyes = time % 4.3 < 0.14 ? Eyes.Closed : Eyes.Open, Look = look < 0 ? -1 : AgentLooks + look };

            // These leave no room for an umbrella, or have a sunshade.
            stance.Gear = pose == Pose.Sleep || pose == Pose.Beach || pose == Pose.Jump || pose == Pose.Beg ? gear & ~Gear.Umbrella : gear;
            if ((gear & Gear.Shades) != 0)
            {
                stance.Eyes = Eyes.Shades;
            }
            switch (pose)
            {
                case Pose.Sleep:
                    stance.Eyes = Eyes.Closed;
                    stance.HasLegs = false;
                    stance.Squash = 0.86f + Wave(time, 4) * 0.025f;
                    stance.LeftArm = stance.RightArm = 12;
                    stance.Look = Nightcap;
                    DrawFigure(graphics, stance);
                    DrawBlanket(graphics, Wave(time, 4));
                    DrawRising(graphics, "z", time);
                    break;
                case Pose.Direct:
                    DrawDirecting(graphics, stance, time);
                    break;
                case Pose.Coffee:
                    DrawCoffeeBreak(graphics, stance, time);
                    break;
                case Pose.Beach:
                    DrawBeach(graphics, stance, time);
                    break;
                case Pose.Music:
                    stance.Look = Headphones;
                    stance.Eyes = Eyes.Happy;
                    stance.X = Wave(time, 1.6) * 5;
                    stance.Lift = Math.Abs(Wave(time, 1.6)) * 4;
                    stance.LeftArm = Wave(time, 0.8) * 22;
                    stance.RightArm = -stance.LeftArm;
                    DrawFigure(graphics, stance);
                    DrawRising(graphics, "\u266A", time);
                    break;
                case Pose.Fish:
                    DrawFishing(graphics, stance, time);
                    break;
                case Pose.Type:
                    stance.Gaze = new PointF(Wave(time, 2.6) * 0.6f, 1);
                    stance.HasArms = false;
                    stance.Lift = Math.Abs(Wave(time, 0.64)) * 1.2f;
                    DrawFigure(graphics, stance);
                    DrawKeyboard(graphics, time);
                    break;
                case Pose.Search:
                    DrawWork(graphics, stance, Work.Search, time);
                    break;
                case Pose.Write:
                    DrawWork(graphics, stance, Work.Write, time);
                    break;
                case Pose.Think:
                    DrawWork(graphics, stance, Work.Think, time);
                    break;
                case Pose.Test:
                    DrawWork(graphics, stance, Work.Test, time);
                    break;
                case Pose.Flag:
                    stance.Eyes = Eyes.Happy;
                    stance.RightArm = -40 + Wave(time, 0.9) * 6;
                    stance.LeftArm = -30;
                    DrawFigure(graphics, stance);
                    DrawFlag(graphics, time);
                    break;
                case Pose.Wave:
                    stance.LeftArm = -48 + Wave(time, 0.6) * 24;
                    stance.Lift = Math.Abs(Wave(time, 1.2)) * 2;
                    DrawFigure(graphics, stance);
                    DrawAlert(graphics, time);
                    break;
                case Pose.Hello:
                case Pose.Bye:
                    stance.Eyes = pose == Pose.Bye ? Eyes.Happy : stance.Eyes;
                    stance.LeftArm = -48 + Wave(time, 0.6) * 24;
                    DrawFigure(graphics, stance);
                    break;
                case Pose.Beg:
                    stance.Lift = LiftOf(pose, time);
                    stance.LeftArm = -50 + Wave(time, 0.35) * 28;
                    stance.RightArm = -50 - Wave(time, 0.35) * 28;
                    DrawShadow(graphics, stance.Lift);
                    DrawFigure(graphics, stance);
                    graphics.TranslateTransform(0, -stance.Lift);
                    DrawAlert(graphics, time);
                    break;
                case Pose.Scratch:
                    DrawScratching(graphics, stance, time);
                    break;
                case Pose.ClapLeft:
                    DrawClap(graphics, stance, -1, time, false);
                    break;
                case Pose.BumpLeft:
                    DrawClap(graphics, stance, -1, time, true);
                    break;
                case Pose.BumpRight:
                    DrawClap(graphics, stance, 1, time, true);
                    break;
                case Pose.ClapRight:
                    DrawClap(graphics, stance, 1, time, false);
                    break;
                case Pose.Jump:
                    stance.Eyes = Eyes.Happy;
                    stance.Lift = LiftOf(pose, time);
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
            if (pile >= LowPile)
            {
                state = Begin(graphics, Width / 2f);
                DrawPile(graphics, pile, time);
                graphics.Restore(state);
            }
            if (pile >= HighPile)
            {
                state = Begin(graphics, Width / 2f);
                DrawSweat(graphics, -LegHeight - BodyHeight, time);
                graphics.Restore(state);
            }
        }

        // Draws paper that flies up on both sides and rains down
        // Input: graphics with the area of a mascot, time
        // Output: none
        public static void DrawConfetti(Graphics graphics, double time)
        {
            Color[] colors = { Color.FromArgb(255, 80, 80), Color.FromArgb(90, 210, 110), Color.FromArgb(255, 205, 60), Color.FromArgb(90, 160, 255), Color.FromArgb(200, 110, 240) };

            for (int i = 0; i < 36; i++)
            {
                GraphicsState state = Begin(graphics, Width / 2f);
                int side = i % 2 == 0 ? 1 : -1;
                float phase = SkyArt.Phase(time / 2.6, i);
                float x = side * (50 + phase * (30 - SkyArt.Phase(0, i + 100) * 110));
                float y = -8 - phase * (1 - phase) * (300 + SkyArt.Phase(0, i + 200) * 370);

                graphics.TranslateTransform(x, y);
                graphics.RotateTransform((float)(time * 260 + i * 40) % 360);
                using (Brush paper = new SolidBrush(colors[i % colors.Length]))
                {
                    graphics.FillRectangle(paper, -4, -2.5f, 8, 5);
                }
                graphics.Restore(state);
            }
        }

        // Chooses the hat of a session; Santa only comes in December
        // Input: look or -1 for none, date
        // Output: hat for Draw
        public static int HatFor(int look, DateTime today)
        {
            bool isOther = look >= Hats;

            if (look < 0)
            {
                return -1;
            }
            if (look % Hats == SantaLook && today.Month != 12)
            {
                return (isOther ? OtherStrawHat : StrawHat) - AgentLooks;
            }
            return isOther ? look - Hats + OtherColors - AgentLooks : look;
        }

        // Writes a length of time in a few letters
        // Input: time
        // Output: text
        public static string Describe(TimeSpan time)
        {
            if (time.TotalHours >= 1)
            {
                return string.Format("{0}h {1:00}m", (int)time.TotalHours, time.Minutes);
            }
            return time.Minutes > 0 ? string.Format("{0}m {1:00}s", time.Minutes, time.Seconds) : time.Seconds + "s";
        }

        // Tells how much room a session takes with its agents
        // Input: status
        // Output: width
        public static int WidthOf(Status status)
        {
            return status.IsLetter ? LetterWidth : Width + AgentsWidth(status.Agents.Count);
        }

        // Draws the letter of a session whose work the user has not seen yet, with the
        // hat of its project
        // Input: graphics with the area of a letter, hat from HatFor, whether the work has
        // to wait for a usage limit, which puts a clock on the letter
        // Output: none
        public static void DrawLetter(Graphics graphics, int look, bool isLimit = false)
        {
            GraphicsState state = Begin(graphics, LetterWidth / 2f);

            using (Brush paper = new SolidBrush(Color.FromArgb(255, 248, 230)))
            using (Brush seal = new SolidBrush(Color.FromArgb(214, 40, 57)))
            using (Pen line = new Pen(Ink, 3) { LineJoin = LineJoin.Round })
            {
                graphics.FillRectangle(paper, -28, -40, 56, 38);
                graphics.DrawRectangle(line, -28, -40, 56, 38);
                graphics.DrawLines(line, new[] { new PointF(-28, -40), new PointF(0, -18), new PointF(28, -40) });
                if (isLimit)
                {
                    graphics.FillEllipse(Brushes.White, -13, -33, 26, 26);
                    graphics.DrawEllipse(line, -13, -33, 26, 26);
                    graphics.DrawLines(line, new[] { new PointF(0, -28), new PointF(0, -20), new PointF(6, -16) });
                }
                else
                {
                    graphics.FillEllipse(seal, -6, -24, 12, 12);
                }
            }
            graphics.ScaleTransform(LetterHat, LetterHat);
            DrawOutfit(graphics, AgentLooks + look, -40 / LetterHat);
            graphics.Restore(state);
        }

        // Tells how much room the small agents take
        // Input: number of agents
        // Output: width
        public static int AgentsWidth(int count)
        {
            return (int)(Math.Min(count, MostAgentsDrawn) * AgentWidth);
        }

        // Chooses the agents that fit, working ones first
        // Input: agents
        // Output: agents from left to right
        public static List<AgentStatus> ChooseAgents(List<AgentStatus> agents)
        {
            return agents.OrderBy(agent => agent.IsDone).Take(MostAgentsDrawn).OrderBy(agent => agent.Look).ToList();
        }

        // Draws a small copy for each agent: what it wears tells who it is, and
        // what it holds tells what it does. A number stands for those that do not fit.
        // Input: graphics, agents, time
        // Output: none
        public static void DrawAgents(Graphics graphics, List<AgentStatus> agents, double time)
        {
            GraphicsState state;
            float home;
            List<AgentStatus> shown = ChooseAgents(agents);
            int hidden = agents.Except(shown).Count(agent => !agent.IsDone);

            for (int i = 0; i < shown.Count; i++)
            {
                state = Begin(graphics, (i + 0.5f) * AgentWidth);
                graphics.ScaleTransform(AgentScale, AgentScale);
                home = (AgentsOverlap - Width / 2f - (i + 0.5f) * AgentWidth) / AgentScale;
                TravelArt.Draw(graphics, shown[i].Way, shown[i].Coming, shown[i].Leaving, home, () => DrawAgent(graphics, shown[i], time + i * 0.45));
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
            Stance stance = new Stance { Eyes = time % 3.7 < 0.14 ? Eyes.Closed : Eyes.Open, Lift = Math.Abs(Wave(time, 1)) * 2, Look = agent.Look % AgentLooks };

            DrawWork(graphics, stance, agent.Work, time);
        }

        // Draws a mascot with the tool of its work
        // Input: graphics, stance to change, work, time
        // Output: none
        private static void DrawWork(Graphics graphics, Stance stance, Work work, double time)
        {
            float sweep = Wave(time, 1.8);

            switch (work)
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
                case Work.Test:
                    stance.Gaze = new PointF(1, -0.2f);
                    stance.RightArm = -12 + Wave(time, 0.5) * 8;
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
            switch (work)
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
                case Work.Test:
                    DrawTestTube(graphics, time);
                    break;
                case Work.Rest:
                    DrawCup(graphics, time, Color.White);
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
                switch (look == OtherStrawHat ? StrawHat : look >= OtherColors ? look - OtherColors + AgentLooks : look)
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
                    case Beret:
                        graphics.FillEllipse(fill, -36, -18, 62, 22);
                        graphics.DrawEllipse(line, -36, -18, 62, 22);
                        graphics.DrawLine(line, -6, -18, -3, -25);
                        break;
                    case Nightcap:
                        FillShape(graphics, fill, line, new PointF(-28, 0), new PointF(28, 0), new PointF(12, -26), new PointF(-40, -14), new PointF(-14, -30));
                        graphics.FillRectangle(Brushes.White, -33, -6, 66, 10);
                        graphics.DrawRectangle(line, -33, -6, 66, 10);
                        graphics.FillEllipse(Brushes.White, -48, -20, 13, 13);
                        graphics.DrawEllipse(line, -48, -20, 13, 13);
                        break;
                    case StrawHat:
                        graphics.FillPie(fill, -22, -24, 44, 48, 180, 180);
                        graphics.DrawPie(line, -22, -24, 44, 48, 180, 180);
                        graphics.FillRectangle(Brushes.Crimson, -21, -9, 42, 6);
                        graphics.FillEllipse(fill, -48, -6, 96, 11);
                        graphics.DrawEllipse(line, -48, -6, 96, 11);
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

        // Draws a test tube that is shaken and bubbles
        // Input: graphics, time
        // Output: none
        private static void DrawTestTube(Graphics graphics, double time)
        {
            GraphicsState state = graphics.Save();
            float rise;

            graphics.TranslateTransform(47, -20);
            graphics.RotateTransform(12 + Wave(time, 0.5) * 10);
            using (GraphicsPath tube = new GraphicsPath())
            using (Pen line = new Pen(Ink, 3) { LineJoin = LineJoin.Round })
            using (Brush glass = new SolidBrush(Color.FromArgb(225, 225, 240, 250)))
            using (Brush liquid = new SolidBrush(Color.FromArgb(70, 200, 110)))
            {
                tube.AddLine(-8, -38, -8, 0);
                tube.AddArc(-8, -8, 16, 16, 180, -180);
                tube.AddLine(8, 0, 8, -38);
                graphics.FillPath(glass, tube);
                graphics.SetClip(new RectangleF(-10, -20, 20, 30), CombineMode.Intersect);
                graphics.FillPath(liquid, tube);
                graphics.Restore(state);
                state = graphics.Save();
                graphics.TranslateTransform(47, -20);
                graphics.RotateTransform(12 + Wave(time, 0.5) * 10);
                graphics.DrawPath(line, tube);
                graphics.DrawLine(line, -12, -38, 12, -38);
                for (int i = 0; i < 3; i++)
                {
                    rise = (float)((time * 0.9 + i / 3.0) % 1);
                    graphics.FillEllipse(liquid, i * 6 - 9, -42 - rise * 26, 8 - rise * 4, 8 - rise * 4);
                }
            }
            graphics.Restore(state);
        }

        // Draws a flag that flies in the right hand
        // Input: graphics, time
        // Output: none
        private static void DrawFlag(Graphics graphics, double time)
        {
            PointF[] cloth = new PointF[14];
            float x;

            for (int i = 0; i < 7; i++)
            {
                x = 48 - i * 7.5f;
                cloth[i] = new PointF(x, -128 + Wave(time * 1.5 - i * 0.16, 1) * i * 0.7f);
                cloth[13 - i] = new PointF(x, cloth[i].Y + 26);
            }
            using (Pen pole = new Pen(Ink, 5))
            using (Pen line = new Pen(Ink, 3) { LineJoin = LineJoin.Round })
            using (Brush green = new SolidBrush(Color.FromArgb(60, 185, 95)))
            {
                graphics.DrawLine(pole, 48, -36, 48, -132);
                graphics.FillPolygon(green, cloth);
                graphics.DrawPolygon(line, cloth);
                // An arrow up, because the work went up
                x = cloth[3].Y + 13;
                graphics.DrawLines(line, new[] { new PointF(18, x - 1), new PointF(25.5f, x - 8), new PointF(33, x - 1) });
                graphics.DrawLine(line, 25.5f, x - 8, 25.5f, x + 8);
            }
        }

        // Draws the steps of the work as a small bar on the ground
        // Input: graphics with the area of a mascot, number of finished and of all steps,
        // whether one is running
        // Output: none
        public static void DrawSteps(Graphics graphics, int done, int count, bool isRunning)
        {
            GraphicsState state = Begin(graphics, Width / 2f);
            float width = StepsWidth / count;

            using (Brush edge = new SolidBrush(Ink))
            using (Brush finished = new SolidBrush(Color.FromArgb(80, 200, 110)))
            using (Brush running = new SolidBrush(Color.FromArgb(255, 200, 70)))
            {
                graphics.FillRectangle(edge, -StepsWidth / 2 - 2, 2 - StepsHeight, StepsWidth + 4, StepsHeight);
                graphics.FillRectangle(Brushes.White, -StepsWidth / 2, 4 - StepsHeight, StepsWidth, StepsHeight - 4);
                graphics.FillRectangle(finished, -StepsWidth / 2, 4 - StepsHeight, width * done, StepsHeight - 4);
                if (isRunning && done < count)
                {
                    graphics.FillRectangle(running, -StepsWidth / 2 + width * done, 4 - StepsHeight, width, StepsHeight - 4);
                }
                // With more steps the lines would hide the colours.
                for (int i = 1; i < count && count <= MostStepLines; i++)
                {
                    graphics.FillRectangle(edge, -StepsWidth / 2 + width * i - 1, 4 - StepsHeight, 2, StepsHeight - 4);
                }
            }
            graphics.Restore(state);
        }

        // Draws the paper that piles up next to the mascot: the fuller the memory, the higher
        // Input: graphics, how full it is, 0 to 1, time
        // Output: none
        private static void DrawPile(Graphics graphics, float fill, double time)
        {
            int count = (int)Math.Round(fill * MostSheets);
            float sway = fill >= HighPile ? Wave(time, 1.4) * 0.5f : 0;
            float x;
            float y;

            using (Pen line = new Pen(Ink, 1.8f))
            using (Brush second = new SolidBrush(Color.FromArgb(222, 226, 232)))
            {
                for (int i = 0; i < count; i++)
                {
                    // Nobody has put them straight, and a high pile sways more at the top.
                    x = -60 + new[] { 1, 4, 0, 3, 2 }[i % 5] + sway * i;
                    y = -SheetHeight * (i + 1);
                    graphics.FillRectangle(i % 2 == 0 ? Brushes.White : second, x, y, 26, SheetHeight);
                    graphics.DrawRectangle(line, x, y, 26, SheetHeight);
                }
            }
        }

        // Draws the drops of a mascot whose paper pile is too high
        // Input: graphics, top of the body, time
        // Output: none
        private static void DrawSweat(Graphics graphics, float top, double time)
        {
            float fall;

            using (Brush water = new SolidBrush(Color.FromArgb(120, 200, 255)))
            using (Pen line = new Pen(Ink, 1.5f))
            {
                for (int i = 0; i < 2; i++)
                {
                    fall = (float)((time * 0.8 + i * 0.5) % 1);
                    graphics.FillEllipse(water, 42 + 6 * fall, top - 8 + fall * 26, 7, 10);
                    graphics.DrawEllipse(line, 42 + 6 * fall, top - 8 + fall * 26, 7, 10);
                }
            }
        }

        // Draws a steaming cup
        // Input: graphics, time, colour of the cup
        // Output: none
        private static void DrawCup(Graphics graphics, double time, Color color)
        {
            float drift = Wave(time, 1.6) * 3;

            using (Brush cup = new SolidBrush(color))
            using (Pen line = new Pen(Ink, 3))
            using (Pen steam = new Pen(Color.White, 3.5f))
            {
                graphics.DrawEllipse(line, 34, -21, 16, 13);
                graphics.FillRectangle(cup, 14, -25, 25, 23);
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

        // Tells how high a mascot jumps
        // Input: pose, time
        // Output: height, 0 on the ground
        public static float LiftOf(Pose pose, double time)
        {
            switch (pose)
            {
                case Pose.Jump:
                    return Math.Abs(Wave(time, 1.1)) * 30;
                case Pose.Beg:
                    return Math.Abs(Wave(time, 0.7)) * 24;
                case Pose.ClapLeft:
                case Pose.ClapRight:
                    return Math.Abs(Wave(time, 1.4)) * 10;
                default:
                    return 0;
            }
        }

        // Draws a speech bubble at the top of the area, in two lines when it must
        // Input: graphics, text, wanted middle, width of the whole area, height of the jump
        // Output: none
        public static void DrawBubble(Graphics graphics, string text, float middle, float areaWidth, float lift)
        {
            float wanted;
            float width;
            float height;

            using (Font font = CreateFont())
            {
                wanted = graphics.MeasureString(text, font).Width + 28;
            }
            width = Math.Min(areaWidth - 4, wanted);
            height = wanted > width ? 74 : 44;
            DrawLabel(graphics, text, new RectangleF(Math.Max(2, Math.Min(middle - width / 2, areaWidth - 2 - width)), Math.Max(1, 75 - height - lift), width, height));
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
            if ((stance.Gear & Gear.Umbrella) != 0)
            {
                DrawUmbrella(graphics);
            }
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
            if ((stance.Gear & Gear.Scarf) != 0)
            {
                DrawScarf(graphics, top + height * 0.6f);
            }
            if (stance.Look >= 0)
            {
                DrawOutfit(graphics, stance.Look, top);
            }
            DrawEye(graphics, -3.5f * Block, top + height * 0.375f, stance);
            DrawEye(graphics, 3.5f * Block, top + height * 0.375f, stance);
            graphics.Restore(state);
        }

        // Draws an umbrella that leans on the back
        // Input: graphics
        // Output: none
        private static void DrawUmbrella(Graphics graphics)
        {
            using (Pen pole = new Pen(Color.FromArgb(150, 110, 70), 5))
            {
                graphics.DrawLine(pole, 45, -22, 6, -148);
            }
            DrawCanopy(graphics, new RectangleF(-48, -154, 108, 84), 180, Color.FromArgb(45, 105, 215), Color.FromArgb(150, 200, 255));
        }

        // Draws the striped cloth of an umbrella or a sunshade
        // Input: graphics, box of the whole ellipse, first angle, two colors
        // Output: none
        private static void DrawCanopy(Graphics graphics, RectangleF box, float angle, Color first, Color second)
        {
            using (Pen line = new Pen(Ink, 3))
            {
                for (int i = 0; i < 5; i++)
                {
                    using (Brush stripe = new SolidBrush(i % 2 == 0 ? first : second))
                    {
                        graphics.FillPie(stripe, box.X, box.Y, box.Width, box.Height, angle + i * 36, 36);
                    }
                }
                graphics.DrawPie(line, box.X, box.Y, box.Width, box.Height, angle, 180);
            }
        }

        // Draws a scarf around the body
        // Input: graphics, its upper edge
        // Output: none
        private static void DrawScarf(Graphics graphics, float top)
        {
            using (Brush wool = new SolidBrush(Color.FromArgb(40, 150, 110)))
            using (Pen line = new Pen(Ink, 2.5f))
            {
                graphics.FillRectangle(wool, 14, top + 4, 13, 24);
                graphics.FillRectangle(Brushes.White, 14, top + 18, 13, 4);
                graphics.DrawRectangle(line, 14, top + 4, 13, 24);
                graphics.FillRectangle(wool, -39, top, 78, 10);
                graphics.DrawRectangle(line, -39, top, 78, 10);
            }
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
                    case Eyes.Shades:
                        graphics.FillRectangle(ink, x - 13, y - 7, 26, 15);
                        graphics.FillRectangle(ink, x < 0 ? x : x - 22, y - 7, 22, 4);
                        graphics.FillRectangle(Brushes.White, x - 6 + stance.Gaze.X * 5, y - 2 + stance.Gaze.Y * 3, 6, 3);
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

        // Draws a calm question mark beside the head
        // Input: graphics with the area of a mascot, time
        // Output: none
        public static void DrawQuestionMark(Graphics graphics, double time)
        {
            GraphicsState state = Begin(graphics, Width / 2f);

            graphics.TranslateTransform(42, -78 + Wave(time, 3) * 3);
            using (Brush fill = new SolidBrush(Color.FromArgb(45, 105, 215)))
            using (Pen edge = new Pen(Color.White, 2.5f))
            using (FontFamily family = new FontFamily("Segoe UI"))
            using (GraphicsPath mark = new GraphicsPath())
            using (StringFormat format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                graphics.FillEllipse(fill, -13, -13, 26, 26);
                graphics.DrawEllipse(edge, -13, -13, 26, 26);
                mark.AddString("?", family, (int)FontStyle.Bold, 21, new PointF(0, 1), format);
                graphics.FillPath(Brushes.White, mark);
            }
            graphics.Restore(state);
        }

        // Draws a speech balloon with three hopping dots beside the head
        // Input: graphics with the area of a mascot, time
        // Output: none
        public static void DrawChat(Graphics graphics, double time)
        {
            GraphicsState state = Begin(graphics, Width / 2f);
            PointF[] tail = { new PointF(2, 8), new PointF(14, 19), new PointF(12, 6) };

            graphics.TranslateTransform(-40, -84 + Wave(time, 3) * 2);
            using (Pen edge = new Pen(Ink, 2.5f))
            using (Brush ink = new SolidBrush(Ink))
            {
                graphics.DrawPolygon(edge, tail);
                graphics.FillEllipse(Brushes.White, -20, -13, 40, 25);
                graphics.DrawEllipse(edge, -20, -13, 40, 25);
                graphics.FillPolygon(Brushes.White, tail);
                for (int i = 0; i < 3; i++)
                {
                    graphics.FillEllipse(ink, -12.5f + i * 9.5f, -3 - Math.Max(0, Wave(time - i * 0.15, 1)) * 4, 6, 6);
                }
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

        // Draws letters or notes that rise from the mascot
        // Input: graphics, text, time, colour or null for white
        // Output: none
        public static void DrawRising(Graphics graphics, string text, double time, Color? color = null)
        {
            float phase;

            for (int i = 0; i < 3; i++)
            {
                phase = (float)((time / 3 + i / 3.0) % 1);
                using (FontFamily family = new FontFamily("Segoe UI Symbol"))
                using (GraphicsPath letter = new GraphicsPath())
                using (Pen edge = new Pen(Color.FromArgb((int)(200 * (1 - phase)), 60, 50, 60), 3) { LineJoin = LineJoin.Round })
                using (Brush fill = new SolidBrush(Color.FromArgb((int)(255 * (1 - phase)), color ?? Color.White)))
                {
                    letter.AddString(text, family, (int)FontStyle.Regular, 18 + phase * 12, new PointF(24 + phase * 14, -76 - phase * 48), StringFormat.GenericDefault);
                    graphics.DrawPath(edge, letter);
                    graphics.FillPath(fill, letter);
                }
            }
        }

        // Draws a blanket over the sleeping mascot
        // Input: graphics, breath (-1 to 1)
        // Output: none
        private static void DrawBlanket(Graphics graphics, float breath)
        {
            float top = -20 - breath;

            using (Brush cloth = new SolidBrush(Color.FromArgb(120, 150, 215)))
            using (Brush patch = new SolidBrush(Color.FromArgb(160, 185, 235)))
            using (Pen line = new Pen(Ink, 3))
            {
                graphics.FillRectangle(cloth, -46, top, 92, -top);
                for (int i = 0; i < 4; i++)
                {
                    graphics.FillRectangle(patch, -40 + i * 23, top + 9, 11, 7);
                }
                graphics.FillRectangle(Brushes.White, -46, top, 92, 6);
                graphics.DrawRectangle(line, -46, top, 92, -top - 1);
            }
        }

        // Draws the mascot directing the agents on its right: it conducts with a
        // baton, then calls through a megaphone
        // Input: graphics, stance to change, time
        // Output: none
        private static void DrawDirecting(Graphics graphics, Stance stance, double time)
        {
            bool isCalling = time % 5 > 3;
            float beat = Wave(time, 0.9);
            double angle = (-32 + beat * 26) * Math.PI / 180;
            PointF hand = new PointF(31 + (float)Math.Cos(angle) * 20, -30 + (float)Math.Sin(angle) * 20);

            stance.Gaze = new PointF(1, 0.3f);
            stance.Lift = isCalling ? Math.Abs(Wave(time, 0.5)) * 2 : 0;
            stance.RightArm = isCalling ? 0 : -32 + beat * 26;
            stance.LeftArm = isCalling ? -30 : -15 - beat * 15;
            DrawFigure(graphics, stance);
            using (Pen line = new Pen(Ink, 3) { LineJoin = LineJoin.Round })
            using (Pen edge = new Pen(Ink, 7))
            using (Pen baton = new Pen(Color.White, 3.5f))
            using (Brush horn = new SolidBrush(Color.FromArgb(245, 245, 240)))
            {
                if (isCalling)
                {
                    FillShape(graphics, horn, line, new PointF(16, -30), new PointF(16, -20), new PointF(44, -9), new PointF(44, -41));
                    graphics.FillRectangle(Brushes.Crimson, 40, -43, 7, 36);
                    graphics.DrawRectangle(line, 40, -43, 7, 36);
                    for (int i = 0; i < 1 + (int)(time / 0.25) % 3; i++)
                    {
                        graphics.DrawArc(line, 40 - i * 4, -38 - i * 5, 18 + i * 14, 26 + i * 10, -40, 80);
                    }
                    return;
                }
                graphics.DrawLine(edge, hand.X, hand.Y, hand.X + 13, hand.Y - 25);
                graphics.DrawLine(baton, hand.X, hand.Y, hand.X + 12, hand.Y - 23);
            }
        }

        // Draws the mascot scratching its head and wondering
        // Input: graphics, stance to change, time
        // Output: none
        private static void DrawScratching(Graphics graphics, Stance stance, double time)
        {
            float rub = Wave(time, 0.4) * 4;

            stance.Gaze = new PointF(0.6f, -1);
            stance.LeftArm = 15;
            stance.RightArm = -60;
            DrawFigure(graphics, stance);
            using (Brush skin = new SolidBrush(SkinDark))
            {
                // The hand comes from the raised arm and lies on the head.
                graphics.FillRectangle(skin, 14 + rub, -73, 36 - rub, 11);
            }
            DrawRising(graphics, "?", time);
        }

        // Draws one half of two mascots that jump and clap hands in the middle between
        // them, or bump fists on the ground
        // Input: graphics, stance to change, side of the other one (-1 or 1), time,
        // whether it is a fist bump
        // Output: none
        private static void DrawClap(Graphics graphics, Stance stance, int side, double time, bool isBump)
        {
            float reach = Math.Abs(Wave(time, 1.4));
            float height = isBump ? -28 : -52;

            stance.Eyes = Eyes.Happy;
            stance.Gaze = PointF.Empty;
            stance.X = side * (isBump ? 15 : 13) * reach;
            stance.Lift = isBump ? 0 : LiftOf(Pose.ClapLeft, time);
            stance.LeftArm = isBump ? 0 : side < 0 ? -20 : -45;
            stance.RightArm = isBump ? 0 : side > 0 ? -20 : -45;
            graphics.TranslateTransform(stance.X, 0);
            DrawShadow(graphics, stance.Lift);
            graphics.TranslateTransform(-stance.X, 0);
            DrawFigure(graphics, stance);
            if (reach > 0.9f && side > 0)
            {
                using (Pen spark = new Pen(Color.FromArgb(255, 200, 70), 4))
                {
                    for (int i = 0; i < 5; i++)
                    {
                        double angle = Math.PI * (1 + i / 4.0);
                        float x = (float)Math.Cos(angle);
                        float y = (float)Math.Sin(angle);

                        graphics.DrawLine(spark, Width / 2f + x * 10, height + y * 10, Width / 2f + x * 20, height + y * 20);
                    }
                }
            }
        }

        // Draws the mascot enjoying a cup of coffee
        // Input: graphics, stance to change, time
        // Output: none
        private static void DrawCoffeeBreak(Graphics graphics, Stance stance, double time)
        {
            float sip = Math.Max(0, Wave(time, 6) * 3 - 2);
            GraphicsState state;

            // A session keeps the hat that tells its project.
            stance.Look = stance.Look < 0 ? Beret : stance.Look;
            stance.RightArm = 22 - sip * 30;
            stance.Eyes = sip > 0.2f ? Eyes.Closed : stance.Eyes;
            DrawFigure(graphics, stance);
            state = graphics.Save();
            graphics.TranslateTransform(4 - sip * 12, -4 - sip * 9);
            DrawCup(graphics, time, Color.FromArgb(200, 60, 50));
            graphics.Restore(state);
        }

        // Draws the mascot on the beach under a sunshade
        // Input: graphics, stance to change, time
        // Output: none
        private static void DrawBeach(Graphics graphics, Stance stance, double time)
        {
            float wave = Wave(time, 3) * 4;

            using (Pen line = new Pen(Ink, 3))
            using (Pen pole = new Pen(Color.FromArgb(150, 110, 70), 5))
            using (Brush sea = new SolidBrush(Color.FromArgb(70, 170, 220)))
            using (Brush sand = new SolidBrush(Color.FromArgb(240, 212, 150)))
            using (Brush coconut = new SolidBrush(Color.FromArgb(125, 82, 50)))
            {
                graphics.FillRectangle(sea, -150, -9 - wave * 0.4f, 60 + wave, 9 + wave * 0.4f);
                graphics.FillRectangle(Brushes.White, -92 + wave, -9 - wave * 0.4f, 5, 9 + wave * 0.4f);
                graphics.FillPie(sand, -110, -14, 172, 28, 180, 180);
                graphics.DrawLine(pole, -62, -6, -46, -112);
                DrawCanopy(graphics, new RectangleF(-106, -128, 124, 84), 188, Color.Crimson, Color.White);
                stance.Eyes = Eyes.Shades;
                stance.HasLegs = false;
                stance.Lift = 9;
                stance.Squash = 0.95f + Wave(time, 4) * 0.02f;
                stance.LeftArm = 25;
                stance.RightArm = 5;
                DrawFigure(graphics, stance);
                graphics.DrawLine(line, 48, -32, 55, -52);
                graphics.FillEllipse(coconut, 34, -37, 25, 22);
                graphics.DrawEllipse(line, 34, -37, 25, 22);
                graphics.FillEllipse(Brushes.White, 38, -36, 17, 6);
            }
        }

        // Draws the mascot fishing in a small pond
        // Input: graphics, stance to change, time
        // Output: none
        private static void DrawFishing(Graphics graphics, Stance stance, double time)
        {
            float bob = Wave(time, 2.2) * 2;
            float pull = time % 9 > 8 ? Math.Abs(Wave(time, 0.25)) * 8 : 0;
            PointF tip = new PointF(-112, -78 + pull);

            stance.Look = StrawHat;
            stance.LeftArm = -18;
            stance.Gaze = new PointF(-1, 0.8f);
            using (Brush water = new SolidBrush(Color.FromArgb(70, 170, 220)))
            using (Pen shine = new Pen(Color.FromArgb(190, 230, 250), 3))
            using (Pen line = new Pen(Ink, 3))
            using (Pen thread = new Pen(Ink, 1.6f))
            using (Pen rod = new Pen(Color.FromArgb(140, 95, 55), 5))
            {
                graphics.FillEllipse(water, -148, -13, 78, 14);
                graphics.DrawEllipse(line, -148, -13, 78, 14);
                graphics.DrawArc(shine, -122 - pull, -10, 22 + pull * 2, 7, 0, 180);
                DrawFigure(graphics, stance);
                graphics.DrawLine(rod, -48, -34, tip.X, tip.Y);
                graphics.DrawLine(thread, tip.X, tip.Y, -112, -14 + bob + pull * 0.5f);
                graphics.FillEllipse(Brushes.Crimson, -117, -17 + bob + pull * 0.5f, 10, 10);
                graphics.DrawEllipse(thread, -117, -17 + bob + pull * 0.5f, 10, 10);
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
            using (StringFormat format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = box.Height > 50 ? StringFormatFlags.LineLimit : StringFormatFlags.NoWrap })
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
        public static float Wave(double time, double period)
        {
            return (float)Math.Sin(time * 2 * Math.PI / period);
        }
    }
}
