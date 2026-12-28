using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace ClaudeCat
{
    // Checks the cat's logic; with a file name it also draws every pose there.
    internal static class Checks
    {
        private static readonly DateTime Start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        private static int failed;
        private static long order;

        // Runs all checks
        // Input: optional path for the picture of all poses
        // Output: exit code, 0 when everything passed
        private static int Main(string[] args)
        {
            CheckTurn();
            CheckWaiting();
            CheckAgents();
            CheckOrderAndExpiry();
            CheckSeveralSessions();
            CheckMessage();
            CheckHabits();
            if (args.Length > 0)
            {
                DrawSheet(args[0]);
            }
            Console.WriteLine(failed == 0 ? "All checks passed" : failed + " checks failed");
            return failed == 0 ? 0 : 1;
        }

        // Follows one normal turn, a failed one and an interrupted one
        // Input: none
        // Output: none
        private static void CheckTurn()
        {
            Sessions sessions = new Sessions();

            Equal("nothing yet", Mood.Idle, sessions.Current(Start).Mood);
            Send(sessions, "UserPromptSubmit");
            Equal("prompt", Mood.Working, sessions.Current(Start).Mood);
            Equal("folder", "app", sessions.Current(Start).Folder);
            Send(sessions, "Stop");
            Equal("stop", Mood.Done, sessions.Current(Start).Mood);
            Send(sessions, "SessionEnd");
            Equal("end keeps the party", Mood.Done, sessions.Current(Start).Mood);
            Equal("party ends", Mood.Idle, sessions.Current(Start.AddSeconds(10)).Mood);
            Send(sessions, "UserPromptSubmit");
            Send(sessions, "StopFailure");
            Equal("API error", Mood.Failed, sessions.Current(Start).Mood);
            Send(sessions, "UserPromptSubmit");
            Send(sessions, "Interrupt");
            Equal("interrupt", Mood.Idle, sessions.Current(Start).Mood);
        }

        // Waves until the user has answered
        // Input: none
        // Output: none
        private static void CheckWaiting()
        {
            Sessions sessions = new Sessions();

            Send(sessions, "PreToolUse", "AskUserQuestion");
            Equal("question", Mood.Waiting, sessions.Current(Start.AddHours(2)).Mood);
            Send(sessions, "PostToolUse", "AskUserQuestion");
            Equal("answered", Mood.Working, sessions.Current(Start).Mood);
            Send(sessions, "PreToolUse", "Bash");
            Send(sessions, "PermissionRequest", "Bash");
            Equal("permission", Mood.Waiting, sessions.Current(Start).Mood);
            Send(sessions, "PostToolUse", "Read");
            Equal("another tool ended", Mood.Waiting, sessions.Current(Start).Mood);
            Send(sessions, "PostToolUse", "Bash");
            Equal("allowed", Mood.Working, sessions.Current(Start).Mood);
            Send(sessions, "Notification", "", "permission_prompt");
            Equal("permission note", Mood.Waiting, sessions.Current(Start).Mood);
            Send(sessions, "PostToolUse", "Bash");
            Send(sessions, "Notification", "", "auth_success");
            Equal("other note", Mood.Working, sessions.Current(Start).Mood);
            Send(sessions, "Stop");
            Send(sessions, "Notification", "", "idle_prompt");
            Equal("idle note", Mood.Done, sessions.Current(Start).Mood);
        }

        // Ignores background agents unless they need the user
        // Input: none
        // Output: none
        private static void CheckAgents()
        {
            Sessions sessions = new Sessions();

            Send(sessions, "Stop");
            Send(sessions, "PreToolUse", "Read", "", "agent1");
            Equal("agent works on", Mood.Done, sessions.Current(Start).Mood);
            Send(sessions, "PermissionRequest", "Bash", "", "agent1");
            Equal("agent needs permission", Mood.Waiting, sessions.Current(Start).Mood);
            Send(sessions, "PostToolUse", "Bash", "", "agent1");
            Equal("agent allowed", Mood.Working, sessions.Current(Start).Mood);
        }

        // Survives late messages and sessions that vanished
        // Input: none
        // Output: none
        private static void CheckOrderAndExpiry()
        {
            Sessions sessions = new Sessions();

            sessions.Apply(Create("PermissionRequest", "Bash", "", "", "s", 20), Start);
            sessions.Apply(Create("PreToolUse", "Bash", "", "", "s", 10), Start);
            Equal("late message", Mood.Waiting, sessions.Current(Start).Mood);
            Equal("forgotten wait", Mood.Idle, sessions.Current(Start.AddHours(13)).Mood);
            sessions.Apply(Create("PreToolUse", "Bash", "", "", "s", 30), Start);
            Equal("long tool", Mood.Working, sessions.Current(Start.AddMinutes(20)).Mood);
            Equal("vanished", Mood.Idle, sessions.Current(Start.AddMinutes(31)).Mood);
        }

        // Shows the session that matters most
        // Input: none
        // Output: none
        private static void CheckSeveralSessions()
        {
            Sessions sessions = new Sessions();

            sessions.Apply(Create("PreToolUse", "Bash", "", "", "a", 1), Start);
            sessions.Apply(Create("Stop", "", "", "", "b", 2), Start);
            Equal("done beats working", Mood.Done, sessions.Current(Start).Mood);
            Equal("then working again", Mood.Working, sessions.Current(Start.AddSeconds(10)).Mood);
            sessions.Apply(Create("PermissionRequest", "Bash", "", "", "c", 3), Start);
            Equal("waiting beats all", Mood.Waiting, sessions.Current(Start).Mood);
        }

        // Reads hook input and carries it between the two processes
        // Input: none
        // Output: none
        private static void CheckMessage()
        {
            HookEvent read = HookEvent.FromJson("{\"session_id\":\"s1\",\"cwd\":\"D:\\\\work\\\\b\u1ec3 c\u00e1\",\"hook_event_name\":\"PreToolUse\",\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\"a\\tb\"}}", 7);
            HookEvent carried = HookEvent.FromText(read.ToText());

            Equal("event", "PreToolUse", carried.Name);
            Equal("session", "s1", carried.Session);
            Equal("tool", "Bash", carried.Tool);
            Equal("folder name", "b\u1ec3 c\u00e1", carried.Folder);
            Equal("order", 7L, carried.Order);
            Equal("no agent", "", carried.Agent);
            Equal("not JSON", null, HookEvent.FromJson("nonsense", 1));
            Equal("not an object", null, HookEvent.FromJson("[1]", 1));
            Equal("damaged text", null, HookEvent.FromText("x\ty"));
        }

        // Naps when nothing happens and wakes when touched
        // Input: none
        // Output: none
        private static void CheckHabits()
        {
            Habits habits = new Habits(new Random(3));
            bool hasLicked = false;
            bool hasStretched = false;
            Pose pose = Pose.Sit;

            for (double t = 0; t < 290; t += 0.05)
            {
                pose = habits.Next(Mood.Idle, t);
                hasLicked |= pose == Pose.Lick;
                hasStretched |= pose == Pose.Stretch;
                if (pose == Pose.Sleep)
                {
                    Equal("no nap yet", "awake", "asleep at " + t);
                    break;
                }
            }
            Equal("licks", true, hasLicked);
            Equal("stretches", true, hasStretched);
            Equal("naps", Pose.Sleep, habits.Next(Mood.Idle, 330));
            habits.Touch(331);
            Equal("wakes with a stretch", Pose.Stretch, habits.Next(Mood.Idle, 331.1));
            Equal("types", Pose.Type, habits.Next(Mood.Working, 340));
            Equal("waves", Pose.Wave, habits.Next(Mood.Waiting, 341));
            Equal("jumps", Pose.Jump, habits.Next(Mood.Done, 342));
            Equal("bristles", Pose.Bristle, habits.Next(Mood.Failed, 343));
            Equal("work keeps it awake", Pose.Sit, habits.Next(Mood.Idle, 344));
        }

        // Draws every pose at two moments
        // Input: path of the PNG file
        // Output: none
        private static void DrawSheet(string path)
        {
            Pose[] poses = (Pose[])Enum.GetValues(typeof(Pose));

            using (Bitmap sheet = new Bitmap(poses.Length * CatArt.Width, 2 * CatArt.Height))
            using (Graphics graphics = Graphics.FromImage(sheet))
            {
                graphics.Clear(Color.SteelBlue);
                for (int i = 0; i < poses.Length * 2; i++)
                {
                    graphics.ResetTransform();
                    graphics.TranslateTransform(i / 2 * CatArt.Width, i % 2 * CatArt.Height);
                    CatArt.Draw(graphics, poses[i / 2], i % 2 == 0 ? 1.2 : 1.5, new PointF(-1, -0.5f), i % 2 == 0 ? "" : "Fish-Desk");
                }
                sheet.Save(path, ImageFormat.Png);
            }
        }

        // Sends the next event of one session
        // Input: sessions, event name, tool, notification type, agent id
        // Output: none
        private static void Send(Sessions sessions, string name, string tool = "", string note = "", string agent = "")
        {
            sessions.Apply(Create(name, tool, note, agent, "s", ++order), Start);
        }

        // Creates an event
        // Input: all fields
        // Output: event
        private static HookEvent Create(string name, string tool, string note, string agent, string session, long eventOrder)
        {
            return new HookEvent { Name = name, Tool = tool, Note = note, Agent = agent, Session = session, Order = eventOrder, Folder = "app" };
        }

        // Reports a value that is not as expected
        // Input: name, expected and actual value
        // Output: none
        private static void Equal(string name, object expected, object actual)
        {
            if (!object.Equals(expected, actual))
            {
                failed++;
                Console.WriteLine("FAIL " + name + ": expected " + (expected ?? "null") + ", got " + (actual ?? "null"));
            }
        }
    }
}
