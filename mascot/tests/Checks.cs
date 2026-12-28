using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;

namespace ClaudeMascot
{
    // Checks the mascot's logic; with a file name it also draws every pose there.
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
            CheckAgentWork();
            CheckGoodbye();
            CheckSessionLooks();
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

            Equal("nothing yet", Mood.Idle, Current(sessions, Start).Mood);
            Send(sessions, "UserPromptSubmit");
            Equal("prompt", Mood.Working, Current(sessions, Start).Mood);
            Equal("folder", "app", Current(sessions, Start).Folder);
            Send(sessions, "Stop");
            Equal("stop", Mood.Done, Current(sessions, Start).Mood);
            Send(sessions, "SessionEnd");
            Equal("end keeps the party", Mood.Done, Current(sessions, Start).Mood);
            Equal("party ends", Mood.Idle, Current(sessions, Start.AddSeconds(10)).Mood);
            Send(sessions, "UserPromptSubmit");
            Send(sessions, "StopFailure");
            Equal("API error", Mood.Failed, Current(sessions, Start).Mood);
            Send(sessions, "UserPromptSubmit");
            Send(sessions, "Interrupt");
            Equal("interrupt", Mood.Idle, Current(sessions, Start).Mood);
        }

        // Waves until the user has answered
        // Input: none
        // Output: none
        private static void CheckWaiting()
        {
            Sessions sessions = new Sessions();

            Send(sessions, "PreToolUse", "AskUserQuestion");
            Equal("question", Mood.Waiting, Current(sessions, Start.AddHours(2)).Mood);
            Send(sessions, "PostToolUse", "AskUserQuestion");
            Equal("answered", Mood.Working, Current(sessions, Start).Mood);
            Send(sessions, "PreToolUse", "Bash");
            Send(sessions, "PermissionRequest", "Bash");
            Equal("permission", Mood.Waiting, Current(sessions, Start).Mood);
            Send(sessions, "PostToolUse", "Read");
            Equal("another tool ended", Mood.Waiting, Current(sessions, Start).Mood);
            Send(sessions, "PostToolUse", "Bash");
            Equal("allowed", Mood.Working, Current(sessions, Start).Mood);
            Send(sessions, "Notification", "", "permission_prompt");
            Equal("permission note", Mood.Waiting, Current(sessions, Start).Mood);
            Send(sessions, "PostToolUse", "Bash");
            Send(sessions, "Notification", "", "auth_success");
            Equal("other note", Mood.Working, Current(sessions, Start).Mood);
            Send(sessions, "Stop");
            Send(sessions, "Notification", "", "idle_prompt");
            Equal("idle note", Mood.Done, Current(sessions, Start).Mood);
        }

        // Counts running agents without mixing them up with the main session
        // Input: none
        // Output: none
        private static void CheckAgents()
        {
            Sessions sessions = new Sessions();

            Send(sessions, "UserPromptSubmit");
            Send(sessions, "SubagentStart", "", "", "agent1");
            Send(sessions, "PreToolUse", "Read", "", "agent2");
            Equal("two agents", 2, Current(sessions, Start).RunningAgents);
            Equal("main works", Mood.Working, Current(sessions, Start).Mood);
            Send(sessions, "Stop");
            Send(sessions, "PreToolUse", "Read", "", "agent1");
            Equal("agent works on", Mood.Done, Current(sessions, Start).Mood);
            Equal("stays for its agents", 2, Current(sessions, Start.AddMinutes(1)).RunningAgents);
            Equal("rests beside its agents", Mood.Idle, Current(sessions, Start.AddMinutes(1)).Mood);
            Send(sessions, "PermissionRequest", "Bash", "", "agent1");
            Equal("agent needs permission", Mood.Waiting, Current(sessions, Start).Mood);
            Send(sessions, "PostToolUse", "Bash", "", "agent1");
            Equal("agent allowed, main has finished", Mood.Idle, Current(sessions, Start).Mood);
            Send(sessions, "UserPromptSubmit");
            Send(sessions, "PermissionRequest", "Bash", "", "agent1");
            Send(sessions, "SubagentStop", "", "", "agent1");
            Equal("agent gave up, main works", Mood.Working, Current(sessions, Start).Mood);
            Equal("one agent left", 1, Current(sessions, Start).RunningAgents);
            sessions.Apply(Create("PostToolUse", "Bash", "", "agent1", "s", order - 1), Start);
            Equal("late agent message", 1, Current(sessions, Start).RunningAgents);
            Equal("vanished agent", 0, Current(sessions, Start.AddMinutes(31)).RunningAgents);
            Send(sessions, "SessionEnd");
            Equal("end stops agents", 0, Current(sessions, Start).RunningAgents);
        }

        // Shows what each agent does, and gives each its own look
        // Input: none
        // Output: none
        private static void CheckAgentWork()
        {
            Sessions sessions = new Sessions();

            Send(sessions, "SubagentStart", "", "", "a");
            Equal("starts by thinking", Work.Think, Current(sessions, Start).Agents[0].Work);
            Send(sessions, "PreToolUse", "Grep", "", "a");
            Equal("searches", Work.Search, Current(sessions, Start.AddMinutes(2)).Agents[0].Work);
            Send(sessions, "PostToolUse", "Grep", "", "a");
            Equal("a quick tool stays visible", Work.Search, Current(sessions, Start.AddSeconds(1)).Agents[0].Work);
            Equal("then thinks", Work.Think, Current(sessions, Start.AddSeconds(5)).Agents[0].Work);
            Send(sessions, "PreToolUse", "Edit", "", "a");
            Equal("writes", Work.Write, Current(sessions, Start).Agents[0].Work);
            Send(sessions, "PreToolUse", "PowerShell", "", "a");
            Equal("runs a command", Work.Type, Current(sessions, Start).Agents[0].Work);
            Send(sessions, "SubagentStart", "", "", "b");
            Send(sessions, "SubagentStart", "", "", "c");
            Equal("third look", 2, Current(sessions, Start).Agents[2].Look);
            Send(sessions, "SubagentStop", "", "", "b");
            Equal("keeps its look", 2, Current(sessions, Start).Agents[2].Look);
            Send(sessions, "SubagentStart", "", "", "d");
            Equal("look of the leaving one is taken", 3, Current(sessions, Start).Agents[3].Look);
            sessions.Apply(Create("SubagentStart", "", "", "e", "s", ++order), Start.AddSeconds(11));
            Equal("takes the free look", 1, Current(sessions, Start.AddSeconds(11)).Agents[1].Look);
        }

        // Lets a finished agent rest and say goodbye for 10 seconds
        // Input: none
        // Output: none
        private static void CheckGoodbye()
        {
            Sessions sessions = new Sessions();

            Send(sessions, "SubagentStart", "", "", "a");
            Send(sessions, "SubagentStop", "", "", "a");
            Equal("rests", Work.Rest, Current(sessions, Start.AddSeconds(5)).Agents[0].Work);
            Equal("no longer counted", 0, Current(sessions, Start.AddSeconds(5)).RunningAgents);
            Equal("says goodbye", Work.Bye, Current(sessions, Start.AddSeconds(8)).Agents[0].Work);
            Equal("full size", 1f, Current(sessions, Start.AddSeconds(9)).Agents[0].Size);
            Equal("shrinks", true, Current(sessions, Start.AddSeconds(9.8)).Agents[0].Size < 0.5f);
            Equal("is gone", 0, Current(sessions, Start.AddSeconds(10.1)).Agents.Count);
            Send(sessions, "SubagentStart", "", "", "a");
            Equal("comes back to work", Work.Think, Current(sessions, Start.AddSeconds(1)).Agents[0].Work);
            Send(sessions, "Interrupt");
            Equal("no goodbye after an interrupt", 0, Current(sessions, Start).Agents.Count);
        }

        // Gives each session its own look
        // Input: none
        // Output: none
        private static void CheckSessionLooks()
        {
            Sessions sessions = new Sessions();
            DateTime later = Start.AddMinutes(1);

            Equal("idle one wears nothing", -1, Current(sessions, Start).Look);
            sessions.Apply(Create("PreToolUse", "Bash", "", "", "a", 1), Start);
            sessions.Apply(Create("PreToolUse", "Bash", "", "", "b", 2), Start);
            Equal("second look", 1, sessions.Visible(Start, 5)[1].Look);
            sessions.Apply(Create("Stop", "", "", "", "b", 3), Start);
            sessions.Apply(Create("PreToolUse", "Bash", "", "", "c", 4), later);
            Equal("does not take a resting session's look", 2, sessions.Visible(later, 5)[1].Look);
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "b", 5), later);
            Equal("same look in the next turn", 1, sessions.Visible(later, 5)[1].Look);
            sessions.Apply(Create("SessionEnd", "", "", "", "a", 6), later);
            sessions.Apply(Create("PreToolUse", "Bash", "", "", "d", 7), later);
            Equal("an ended session gives its look back", 0, sessions.Visible(later, 5)[2].Look);
            for (int i = 0; i < 9; i++)
            {
                sessions.Apply(Create("PreToolUse", "Bash", "", "", "old" + i, 10), Start);
                sessions.Apply(Create("Stop", "", "", "", "old" + i, 11), Start);
            }
            Equal("busy ones differ after many sessions", 3, sessions.Visible(later, 5).Select(status => status.Look % Sessions.SessionLooks).Distinct().Count());
            sessions.Apply(Create("PreToolUse", "Bash", "", "", "new", 20), later);
            Equal("so does a new one", 4, sessions.Visible(later, 5).Select(status => status.Look % Sessions.SessionLooks).Distinct().Count());
        }

        // Survives late messages and sessions that vanished
        // Input: none
        // Output: none
        private static void CheckOrderAndExpiry()
        {
            Sessions sessions = new Sessions();

            sessions.Apply(Create("PermissionRequest", "Bash", "", "", "s", 20), Start);
            sessions.Apply(Create("PreToolUse", "Bash", "", "", "s", 10), Start);
            Equal("late message", Mood.Waiting, Current(sessions, Start).Mood);
            Equal("forgotten wait", Mood.Idle, Current(sessions, Start.AddHours(13)).Mood);
            sessions.Apply(Create("PreToolUse", "Bash", "", "", "s", 30), Start);
            Equal("long tool", Mood.Working, Current(sessions, Start.AddMinutes(20)).Mood);
            Equal("vanished", Mood.Idle, Current(sessions, Start.AddMinutes(31)).Mood);
        }

        // Shows the session that matters most
        // Input: none
        // Output: none
        private static void CheckSeveralSessions()
        {
            Sessions sessions = new Sessions();

            sessions.Apply(Create("PreToolUse", "Bash", "", "", "a", 1), Start);
            sessions.Apply(Create("Stop", "", "", "", "b", 2), Start);
            Equal("done beats working", Mood.Done, Current(sessions, Start).Mood);
            Equal("then working again", Mood.Working, Current(sessions, Start.AddSeconds(10)).Mood);
            sessions.Apply(Create("PermissionRequest", "Bash", "", "", "c", 3), Start);
            Equal("waiting beats all", Mood.Waiting, Current(sessions, Start).Mood);
            Equal("one mascot each", 3, sessions.Visible(Start, 5).Count);
            Equal("places do not jump", Mood.Working, sessions.Visible(Start, 5)[0].Mood);
            Equal("finished one leaves", 2, sessions.Visible(Start.AddSeconds(10), 5).Count);
            Equal("crowd keeps the important ones", Mood.Done, sessions.Visible(Start, 2)[0].Mood);
            Equal("one rests when all are gone", 1, sessions.Visible(Start.AddHours(13), 5).Count);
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
            bool hasScuttled = false;
            bool hasStretched = false;
            Pose pose = Pose.Sit;

            for (double t = 0; t < 290; t += 0.05)
            {
                pose = habits.Next(Mood.Idle, t);
                hasScuttled |= pose == Pose.Scuttle;
                hasStretched |= pose == Pose.Stretch;
                if (pose == Pose.Sleep)
                {
                    Equal("no nap yet", "awake", "asleep at " + t);
                    break;
                }
            }
            Equal("scuttles", true, hasScuttled);
            Equal("stretches", true, hasStretched);
            Equal("naps", Pose.Sleep, habits.Next(Mood.Idle, 330));
            habits.Touch(331);
            Equal("wakes with a stretch", Pose.Stretch, habits.Next(Mood.Idle, 331.1));
            Equal("types", Pose.Type, habits.Next(Mood.Working, 340));
            Equal("waves", Pose.Wave, habits.Next(Mood.Waiting, 341));
            Equal("jumps", Pose.Jump, habits.Next(Mood.Done, 342));
            Equal("shakes", Pose.Shake, habits.Next(Mood.Failed, 343));
            Equal("work keeps it awake", Pose.Sit, habits.Next(Mood.Idle, 344));
        }

        // Draws every pose at two moments
        // Input: path of the PNG file
        // Output: none
        private static void DrawSheet(string path)
        {
            Pose[] poses = (Pose[])Enum.GetValues(typeof(Pose));

            using (Bitmap sheet = new Bitmap(poses.Length * MascotArt.Width + 300, 2 * MascotArt.Height))
            using (Graphics graphics = Graphics.FromImage(sheet))
            {
                graphics.Clear(Color.SteelBlue);
                for (int i = 0; i < poses.Length * 2; i++)
                {
                    graphics.ResetTransform();
                    graphics.TranslateTransform(i / 2 * MascotArt.Width, i % 2 * MascotArt.Height);
                    MascotArt.Draw(graphics, poses[i / 2], i % 2 == 0 ? 1.2 : 1.45, new PointF(-1, -0.5f), i % 6 - 1);
                }
                graphics.ResetTransform();
                graphics.TranslateTransform(poses.Length * MascotArt.Width, 0);
                MascotArt.DrawAgents(graphics, Enumerable.Range(0, 6).Select(i => new AgentStatus { Look = i, Work = (Work)i }).ToList(), 1.2);
                graphics.TranslateTransform(0, MascotArt.Height);
                MascotArt.DrawAgents(graphics, Enumerable.Range(3, 3).Select(i => new AgentStatus { Look = i, Work = (Work)i }).ToList(), 1.7);
                sheet.Save(path, ImageFormat.Png);
            }
        }

        // Gets the session that matters most
        // Input: sessions, current time
        // Output: its status
        private static Status Current(Sessions sessions, DateTime now)
        {
            return sessions.Visible(now, 1)[0];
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
