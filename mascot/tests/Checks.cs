using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;

namespace ClaudeMascot
{
    // Checks the mascot's logic; with a file name it also draws every pose there.
    internal static class Checks
    {
        private static readonly DateTime Start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        private const int SkySheetHeight = MascotArt.Height + SkyArt.Height;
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
            CheckDirecting();
            CheckTimeOfDay();
            CheckClock();
            CheckLongWait();
            CheckStuck();
            CheckHighFive();
            CheckDay();
            CheckSettings();
            CheckFavouriteRest();
            CheckSounds();
            CheckRestart();
            CheckList();
            CheckFocus();
            CheckLinks();
            CheckClaudeApps();
            CheckCloud();
            CheckHiding();
            CheckTwins();
            CheckLetters();
            CheckHandback();
            CheckSky();
            CheckCloudOverSun();
            CheckGear();
            CheckBreaks();
            CheckParty();
            CheckDoneSound();
            CheckQuestions();
            CheckCat();
            CheckBubbleJump();
            CheckLeisure();
            CheckChat();
            CheckTravel();
            CheckWays();
            CheckChosenWays();
            CheckSteps();
            CheckPaperPile();
            CheckLimits();
            CheckResume();
            CheckAwake();
            CheckUsage();
            CheckServers();
            CheckForecast();
            CheckFaces();
            CheckBackground();
            CheckCommands();
            CheckFistBump();
            CheckSide();
            CheckWork();
            CheckHotkey();
            CheckHello();
            CheckPetting();
            CheckSun();
            CheckArc();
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
            Equal("waves first", 0f, Current(sessions, Start.AddSeconds(8.5)).Agents[0].Leaving);
            Equal("then jumps away", true, Current(sessions, Start.AddSeconds(9.8)).Agents[0].Leaving > 0.5f);
            Equal("is gone", 0, Current(sessions, Start.AddSeconds(10.1)).Agents.Count);
            Send(sessions, "SubagentStart", "", "", "a");
            Equal("comes back to work", Work.Think, Current(sessions, Start.AddSeconds(1)).Agents[0].Work);
            Send(sessions, "Interrupt");
            Equal("jumps away at once after an interrupt", 0f, Current(sessions, Start).Agents[0].Leaving);
            Equal("without a rest", 0, Current(sessions, Start.AddSeconds(1.3)).Agents.Count);
        }

        // Gives every project its own hat, also after a restart
        // Input: none
        // Output: none
        private static void CheckSessionLooks()
        {
            Sessions sessions = new Sessions();
            Sessions restarted = new Sessions();

            Equal("idle one wears nothing", -1, Current(sessions, Start).Look);
            Equal("first project", 0, LookIn(sessions, "a", "shop"));
            Equal("second project", 1, LookIn(sessions, "b", "blog"));
            Equal("same project, same hat", 0, LookIn(sessions, "c", "shop"));
            restarted.Restore(sessions.ToText(), (app, since) => true);
            Equal("same hat after a restart", 1, LookIn(restarted, "d", "blog"));
            Equal("new project after a restart", 2, LookIn(restarted, "e", "docs"));
            for (int i = 3; i < Sessions.SessionLooks; i++)
            {
                Equal("another hat for project " + i, i, LookIn(restarted, "s" + i, "project" + i));
            }
            Equal("hats repeat when all are taken", true, LookIn(restarted, "x", "one more") < Sessions.SessionLooks);
            Equal("project keeps its hat", 0, LookIn(restarted, "y", "shop"));
        }

        // Starts a turn in a project and tells which hat it gets
        // Input: sessions, session id, folder
        // Output: look
        private static int LookIn(Sessions sessions, string session, string folder)
        {
            HookEvent hook = Create("UserPromptSubmit", "", "", "", session, ++order);
            int look;

            hook.Folder = folder;
            sessions.Apply(hook, Start);
            look = sessions.Visible(Start, 99).First(status => status.Folder == folder).Look;
            hook = Create("Interrupt", "", "", "", session, ++order);
            hook.Folder = folder;
            sessions.Apply(hook, Start);
            return look;
        }

        // Keeps sessions and their times when the mascot starts again
        // Input: none
        // Output: none
        private static void CheckRestart()
        {
            DateTime noon = new DateTime(2026, 3, 2, 12, 0, 0, DateTimeKind.Local).ToUniversalTime();
            Sessions sessions = new Sessions();
            Sessions restarted = new Sessions();
            Sessions closed = new Sessions();
            Status status;
            string saved;

            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 1), noon);
            sessions.Apply(Create("SubagentStart", "", "", "a", "s", 2), noon.AddMinutes(4));
            sessions.Apply(Create("PreToolUse", "Bash", "", "", "s", 3), noon.AddMinutes(5));
            saved = sessions.ToText();
            restarted.Today = Day.FromText(sessions.Today.ToText());
            restarted.Restore(saved, (app, since) => app == 77 && since == noon.AddMinutes(5));
            status = Current(restarted, noon.AddMinutes(6));
            Equal("still works after a restart", Mood.Working, status.Mood);
            Equal("turn time after a restart", 6.0, status.Time.TotalMinutes);
            Equal("agent time after a restart", 2.0, status.Agents[0].Time.TotalMinutes);
            Equal("agent name after a restart", "Explore", status.Agents[0].Name);
            Equal("day includes the gap", 6.0, restarted.Today.Worked.TotalMinutes);
            Equal("turns are not counted twice", 1, restarted.Today.Turns);
            restarted.Apply(Create("PostToolUse", "Bash", "", "", "s", 4), noon.AddMinutes(7));
            Equal("turn goes on after a restart", 8.0, Current(restarted, noon.AddMinutes(8)).Time.TotalMinutes);
            restarted.Apply(Create("SubagentStop", "", "", "a", "s", 5), noon.AddMinutes(9));
            restarted.Apply(Create("Stop", "", "", "", "s", 6), noon.AddMinutes(10));
            Equal("finished turn", 10.0, restarted.List(noon.AddMinutes(30), (app, since) => true)[0].Time.TotalMinutes);
            closed.Restore(saved, (app, since) => false);
            Equal("a closed window is forgotten", Mood.Idle, Current(closed, noon.AddMinutes(6)).Mood);
            foreach (string damaged in new[] { "", "{", "[]", "5", "{\"All\":5}", "{\"All\":{\"s\":null},\"Hats\":{}}" })
            {
                closed.Restore(damaged, (app, since) => true);
                Equal("damaged file " + damaged, Mood.Idle, Current(closed, noon.AddMinutes(6)).Mood);
            }
        }

        // Lists the open sessions, those that need the user first
        // Input: none
        // Output: none
        private static void CheckList()
        {
            Sessions sessions = new Sessions();
            List<Status> list;

            sessions.Apply(Create("Stop", "", "", "", "done", 1), Start);
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "busy", 2), Start.AddSeconds(20));
            sessions.Apply(Create("PermissionRequest", "Bash", "", "", "asks", 3), Start.AddSeconds(30));
            sessions.Apply(Create("SessionEnd", "", "", "", "over", 4), Start.AddSeconds(40));
            list = sessions.List(Start.AddSeconds(60), (app, since) => true);
            Equal("list", "Waiting Working Idle", string.Join(" ", list.Select(status => status.Mood)));
            Equal("closed windows are not listed", 0, sessions.List(Start.AddSeconds(60), (app, since) => false).Count);
        }

        // Chooses the app that a click on the idle mascot opens
        // Input: none
        // Output: none
        private static void CheckClaudeApps()
        {
            Func<ClaudeApp, bool> all = app => true;
            Func<ClaudeApp, bool> none = app => false;
            Func<ClaudeApp, bool> onlyEditor = app => app.File == "Code.exe";
            Func<string[], Func<ClaudeApp, bool>, string> choose = (open, isInstalled) =>
            {
                ClaudeApp app = ClaudeApp.Choose(open, isInstalled);

                return app == null ? "" : app.Link;
            };

            Equal("the app used last", "vscode://anthropic.claude-code/open", choose(new[] { "chrome.exe", "code.exe", "Claude.exe" }, all));
            Equal("another editor", "cursor://anthropic.claude-code/open", choose(new[] { "Cursor.exe" }, all));
            Equal("editor without the extension", "", choose(new[] { "Code.exe" }, none));
            Equal("nothing open starts the desktop app", "claude://claude.ai/new", choose(new[] { "chrome.exe" }, all));
            Equal("nothing open and no desktop app", "vscode://anthropic.claude-code/open", choose(new string[0], onlyEditor));
            Equal("no app at all", "", choose(new string[0], none));
        }

        // Shows the agents of a cloud session, also after its own turn
        // Input: function that wraps a message like the channel does
        // Output: none
        private static void CheckCloudAgents(Func<string, string> wrap)
        {
            Sessions sessions = new Sessions();
            Func<int, string, string, string> write = (second, name, agent) => wrap("2\t17672256" + second.ToString("00") + "000000000\t" + name + "\tcse_1\t\t" + agent + "\tweb-shop");
            Action<int, string, string> send = (second, name, agent) =>
            {
                CloudNews news = CloudNews.FromJson(write(second, name, agent));

                Equal("read " + name, true, news != null);
                if (news != null)
                {
                    sessions.Apply(news.Hook, Start.AddSeconds(second));
                }
            };
            Status status;

            Equal("strange agent", null, CloudNews.FromJson(write(1, "SubagentStart", "a/b\tExplore")));
            Equal("agent without a type", null, CloudNews.FromJson(write(1, "SubagentStart", "a1")));
            send(1, "UserPromptSubmit", "\t");
            send(2, "SubagentStart", "a1\tExplore");
            send(3, "SubagentStart", "a2\tPlan");
            status = Current(sessions, Start.AddSeconds(4));
            Equal("cloud agents", "Explore Plan", string.Join(" ", status.Agents.Select(agent => agent.Name)));
            Equal("cloud agent types", true, status.Agents.Count > 0 && status.Agents.All(agent => agent.Work == Work.Type));
            send(5, "SubagentStop", "a1\tExplore");
            send(6, "Stop", "\t");
            status = Current(sessions, Start.AddMinutes(10));
            Equal("the session stays for its agent", "web-shop 1", status.Folder + " " + status.RunningAgents);
            send(7, "PostToolUse", "\t");
            Equal("it works on after the agent", Mood.Working, Current(sessions, Start.AddSeconds(8)).Mood);
        }

        // Leaves a letter for finished work until the user has seen it
        // Input: none
        // Output: none
        private static void CheckLetters()
        {
            Sessions sessions = new Sessions();
            Sessions restarted = new Sessions();
            DateTime later = Start.AddMinutes(5);
            long order = 0;
            Action<string, string, DateTime> send = (name, id, time) => sessions.Apply(Create(name, "", "", "", id, ++order), time);
            // A letter in brackets, the idle mascot as a dash
            Func<Sessions, DateTime, bool, string> show = (all, now, isReversed) => string.Join(" ", all.Visible(now, 5, isReversed).Select(status => status.IsLetter ? "[" + status.Session + "]" : status.Session == "" ? "-" : status.Session));
            Func<int, DateTime, bool> isOpen = (app, since) => true;

            send("UserPromptSubmit", "a", Start);
            send("UserPromptSubmit", "b", Start.AddSeconds(1));
            send("Stop", "a", Start.AddSeconds(2));
            Equal("no letter while it rests", "a b", show(sessions, Start.AddSeconds(12), false));
            Equal("the letter stands behind the others", "b [a]", show(sessions, later, false));
            Equal("also on the left side", "[a] b", show(sessions, later, true));
            send("StopFailure", "b", Start.AddSeconds(3));
            Equal("letters beside the idle mascot", "- [a] [b]", show(sessions, later, false));
            Equal("nobody greets a letter", false, sessions.Visible(later, 5).Any(status => status.IsLetter && status.IsGreeting));
            restarted.Restore(sessions.ToText(), isOpen);
            Equal("letters after a restart", "- [a] [b]", show(restarted, later, false));
            sessions.See(status => false, isOpen);
            Equal("nothing in front", "- [a] [b]", show(sessions, later, false));
            sessions.See(status => true, isOpen);
            Equal("in a shared window the last prompt counts", "- [a]", show(sessions, later, false));
            sessions.See("a");
            sessions.See("unknown");
            Equal("opened by the user", "-", show(sessions, later, false));
            restarted.See(status => false, (app, since) => false);
            Equal("no letters of closed apps", "-", show(restarted, later, false));
            send("UserPromptSubmit", "a", later);
            send("Stop", "a", later.AddSeconds(1));
            send("UserPromptSubmit", "a", later.AddSeconds(2));
            Equal("an answer from the user is enough", "a", show(sessions, later.AddSeconds(9), false));
            send("Interrupt", "a", later.AddSeconds(10));
            Equal("no letter after a stop by the user", "-", show(sessions, later.AddMinutes(5), false));
        }

        // Calls a session back when its usage limit is over
        // Input: none
        // Output: none
        private static void CheckResume()
        {
            Func<string, DateTime, string> reset = (limit, since) => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:yyyy-MM-dd HH:mm}", HookEvent.ResetOf(limit, since.ToUniversalTime()) == null ? (object)"-" : HookEvent.ResetOf(limit, since.ToUniversalTime()).Value.ToLocalTime());
            DateTime day = new DateTime(2026, 12, 30, 16, 8, 0, DateTimeKind.Local);
            DateTime stop = day.ToUniversalTime();
            DateTime back = stop.AddMinutes(152);
            Sessions sessions = new Sessions();
            Sessions restarted = new Sessions();
            HookEvent end = Create("StopFailure", "", "", "", "s", 2);
            Status status;

            Equal("later that day", "2026-12-30 18:40", reset("limit reached, back at 6:40pm", day));
            Equal("a whole hour after midnight", "2026-12-31 01:00", reset("limit reached, back at 1am", day));
            Equal("a moment ago", "2026-12-30 16:07", reset("limit reached, back at 4:07pm", day));
            Equal("a day of the week limit", "2026-12-31 17:00", reset("limit reached, back at Dec 31, 5pm", day));
            Equal("a day in the next year", "2027-01-02 17:30", reset("limit reached, back at Jan 2, 5:30pm", day));
            Equal("no time", "-", reset("limit reached", day));
            Equal("strange time", "-", reset("limit reached, back at noon", day));

            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 1), stop.AddHours(-1));
            end.Limit = "limit reached, back at 6:40pm";
            sessions.Apply(end, stop);
            restarted.Restore(sessions.ToText(), (app, since) => true);
            Equal("too early", false, sessions.Resume(back, (app, since) => true));
            Equal("its window has closed", false, sessions.Resume(back.AddMinutes(1), (app, since) => false));
            Equal("the limit is over", true, sessions.Resume(back.AddMinutes(1), (app, since) => true));
            Equal("only once", false, sessions.Resume(back.AddMinutes(2), (app, since) => true));
            status = Current(sessions, back.AddMinutes(1).AddSeconds(2));
            Equal("comes back and tells", "app: the limit is over, you can go on", status.News);
            Equal("without a party", false, status.IsParty);
            Equal("stays for a while", "the limit is over, you can go on", Current(sessions, back.AddMinutes(20)).Question);
            Equal("the hotkey finds it", "s", sessions.NextWaiting(back.AddMinutes(20), (app, since) => true).Session);
            Equal("then leaves a letter", true, sessions.Visible(back.AddMinutes(40), 5).Any(item => item.IsLetter));
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 3), back.AddMinutes(41));
            Equal("goes on", "", Current(sessions, back.AddMinutes(41)).Limit + Current(sessions, back.AddMinutes(41)).Question);
            Equal("also after a restart", true, restarted.Resume(back.AddHours(1), (app, since) => true));

            sessions = new Sessions();
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 1), stop);
            end.Limit = "limit reached, back at Jan 2, 5pm";
            sessions.Apply(end, stop);
            sessions.Visible(stop.AddDays(2), 5);
            Equal("waits for days", true, sessions.Resume(stop.AddDays(3).AddHours(2), (app, since) => true));

            sessions = new Sessions();
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 1), stop);
            end.Limit = "limit reached, back at 6:40pm";
            sessions.Apply(end, stop);
            sessions.Hide("s");
            Equal("a hidden one makes no sound", false, sessions.Resume(back.AddMinutes(1), (app, since) => true));
        }

        // Tells when the PC must not go to sleep
        // Input: none
        // Output: none
        private static void CheckAwake()
        {
            Sessions sessions = new Sessions();
            HookEvent stop = Create("Stop", "", "", "", "s", 5);

            Equal("nobody works", false, sessions.IsWorking(Start));
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 1), Start);
            Equal("Claude works", true, sessions.IsWorking(Start.AddMinutes(1)));
            sessions.Apply(Create("PermissionRequest", "Bash", "", "", "s", 2), Start.AddMinutes(2));
            Equal("Claude waits for the user", false, sessions.IsWorking(Start.AddMinutes(3)));
            sessions.Apply(Create("SubagentStart", "", "", "a", "s", 3), Start.AddMinutes(3));
            Equal("an agent works", true, sessions.IsWorking(Start.AddMinutes(4)));
            sessions.Apply(Create("SubagentStop", "", "", "a", "s", 4), Start.AddMinutes(4));
            stop.BackgroundTasks = new List<BackgroundTask> { new BackgroundTask { Id = "1", IsServer = true } };
            sessions.Apply(stop, Start.AddMinutes(5));
            Equal("only a server runs", false, sessions.IsWorking(Start.AddMinutes(6)));
            stop.Order = 6;
            stop.BackgroundTasks = new List<BackgroundTask> { new BackgroundTask { Id = "2" } };
            sessions.Apply(stop, Start.AddMinutes(6));
            Equal("a task runs", true, sessions.IsWorking(Start.AddMinutes(7)));

            sessions = new Sessions();
            sessions.Apply(new HookEvent { Name = "UserPromptSubmit", Session = "c", Folder = "app", App = Sessions.CloudApp, Order = 1 }, Start);
            Equal("the cloud needs no PC", false, sessions.IsWorking(Start.AddMinutes(1)));
        }

        // Lets sessions and agents go that a usage limit has stopped
        // Input: none
        // Output: none
        private static void CheckLimits()
        {
            Sessions sessions = new Sessions();
            Sessions restarted = new Sessions();
            Func<string, string, string, string> limit = (name, error, message) => HookEvent.FromText(HookEvent.FromJson("{\"hook_event_name\":\"" + name + "\",\"session_id\":\"s\",\"cwd\":\"D:\\\\app\",\"error\":\"" + error + "\",\"last_assistant_message\":\"" + message + "\"}", 1).ToText()).Limit;
            HookEvent end = Create("StopFailure", "", "", "", "s", 5);
            Status left;

            Equal("time of the next start", "limit reached, back at 7:30pm", limit("StopFailure", "rate_limit", "You've hit your 5-hour limit \u00b7 resets 7:30pm (Asia/Ho_Chi_Minh)"));
            Equal("a date", "limit reached, back at Dec 31, 5pm", limit("StopFailure", "rate_limit", "You've hit your weekly limit \u00b7 resets Dec 31, 5pm (Asia/Ho_Chi_Minh)"));
            Equal("no time given", "limit reached", limit("StopFailure", "rate_limit", "API Error: Request rejected (429)"));
            Equal("another failure", "", limit("StopFailure", "server_error", "API Error: resets 5pm"));
            Equal("no failure", "", limit("Stop", "rate_limit", "resets 5pm"));

            // Claude Code sends no SubagentStop for an agent that a limit has stopped.
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 1), Start);
            sessions.Apply(Create("SubagentStart", "", "", "a", "s", 2), Start.AddSeconds(1));
            sessions.Apply(Create("SubagentStart", "", "", "b", "s", 3), Start.AddSeconds(1));
            sessions.Apply(Create("StopFailure", "", "", "a", "s", 4), Start.AddSeconds(5));
            Equal("the agent has stopped", 1, Current(sessions, Start.AddSeconds(6)).RunningAgents);
            Equal("the session goes on", Mood.Working, Current(sessions, Start.AddSeconds(6)).Mood);
            Equal("the agent leaves", 1, Current(sessions, Start.AddSeconds(16)).Agents.Count);
            sessions.Apply(Create("StopFailure", "", "", "b", "s", 4), Start.AddSeconds(17));
            end.Limit = "limit reached, back at 7:30pm";
            sessions.Apply(end, Start.AddSeconds(20));
            Equal("it says why", "app: limit reached, back at 7:30pm", Current(sessions, Start.AddSeconds(21)).News);
            Equal("only for a moment", "", Current(sessions, Start.AddSeconds(26)).News);
            Equal("waves goodbye", Leisure.Bye, Current(sessions, Start.AddSeconds(30)).Leisure);
            left = sessions.Visible(Start.AddSeconds(33), 5).Single(status => status.Folder != "");
            Equal("leaves a letter", true, left.IsLetter);
            Equal("the letter tells the time", "limit reached, back at 7:30pm", left.Limit);
            restarted.Restore(sessions.ToText(), (app, since) => true);
            Equal("also after a restart", "limit reached, back at 7:30pm", restarted.Visible(Start.AddSeconds(33), 5).Single(status => status.IsLetter).Limit);
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 6), Start.AddHours(1));
            Equal("forgotten when it goes on", "", Current(sessions, Start.AddHours(1)).Limit);

            // An agent that has asked for permission can also be stopped.
            sessions.Apply(Create("PermissionRequest", "Bash", "", "c", "s", 7), Start.AddHours(1));
            sessions.Apply(Create("StopFailure", "", "", "c", "s", 8), Start.AddHours(1));
            Equal("nobody waits any more", Mood.Working, Current(sessions, Start.AddHours(1)).Mood);
        }

        // Keeps a session at work while commands go on in the background
        // Input: none
        // Output: none
        private static void CheckBackground()
        {
            Func<string, string, int> tasks = (name, list) => HookEvent.FromText(HookEvent.FromJson("{\"hook_event_name\":\"" + name + "\",\"session_id\":\"s\"" + list + "}", 1).ToText()).BackgroundTasks == null ? -1 : HookEvent.FromText(HookEvent.FromJson("{\"hook_event_name\":\"" + name + "\",\"session_id\":\"s\"" + list + "}", 1).ToText()).BackgroundTasks.Count;
            Func<string, int, int, HookEvent> create = (name, order, count) =>
            {
                HookEvent hook = Create(name, "", "", "", "s", order);

                hook.BackgroundTasks = count < 0 ? null : Enumerable.Range(1, count).Select(id => new BackgroundTask { Id = "t" + id }).ToList();
                return hook;
            };
            Sessions sessions = new Sessions();
            Sessions restarted = new Sessions();
            Status status;

            Equal("tasks that go on", 2, tasks("Stop", ",\"background_tasks\":[{\"type\":\"shell\",\"status\":\"running\"},{\"type\":\"monitor\",\"status\":\"running\"},{\"type\":\"subagent\",\"status\":\"running\"},{\"type\":\"teammate\",\"status\":\"running\"},{\"type\":\"shell\",\"status\":\"completed\"}]"));
            Equal("no tasks", 0, tasks("Stop", ",\"background_tasks\":[]"));
            Equal("not told at the end", 0, tasks("Stop", ""));
            Equal("not told", -1, tasks("PreToolUse", ""));

            sessions.Apply(create("UserPromptSubmit", 1, -1), Start);
            Equal("the turn has ended", Mood.Done, sessions.Apply(create("Stop", 2, 1), Start.AddSeconds(60)));
            Equal("glad for a moment", Mood.Done, Current(sessions, Start.AddSeconds(62)).Mood);
            foreach (int seconds in new[] { 70, 200, 7000 })
            {
                status = Current(sessions, Start.AddSeconds(seconds));
                Equal("stays at work " + seconds, "Working Type None 1", status.Mood + " " + status.Work + " " + status.Leisure + " " + status.BackgroundTasks.Count);
            }
            Equal("time in the background", TimeSpan.FromSeconds(140), Current(sessions, Start.AddSeconds(200)).Time);
            restarted.Restore(sessions.ToText(), (program, time) => true);
            Equal("also after a restart", Mood.Working, Current(restarted, Start.AddSeconds(200)).Mood);
            restarted = new Sessions();
            restarted.Restore(System.Text.RegularExpressions.Regex.Replace(sessions.ToText(), "\"BackgroundTasks\":0|\"Tasks\":\\[[^\\]]*\\]", match => match.Value[1] == 'T' ? "\"BackgroundTasks\":2" : "\"Old\":0"), (program, time) => true);
            status = Current(restarted, Start.AddSeconds(200));
            Equal("saved by the version before", "Working 2 00:02:20", status.Mood + " " + status.BackgroundTasks.Count + " " + status.Time);
            restarted.See(item => false, (program, time) => false);
            Equal("its app has closed", 0, restarted.List(Start.AddSeconds(200), (program, time) => true).Single().BackgroundTasks.Count);

            sessions.Apply(create("UserPromptSubmit", 3, -1), Start.AddSeconds(300));
            sessions.Apply(create("Stop", 4, 0), Start.AddSeconds(310));
            status = Current(sessions, Start.AddSeconds(312));
            Equal("a turn of its own", "app, done in 10s", status.News);
            Equal("all done", Mood.Idle, Current(sessions, Start.AddSeconds(320)).Mood);

            sessions.Apply(create("UserPromptSubmit", 5, -1), Start.AddSeconds(400));
            sessions.Apply(create("Stop", 6, 1), Start.AddSeconds(410));
            sessions.Apply(create("SessionEnd", 7, -1), Start.AddSeconds(420));
            Equal("the session has ended", 0, sessions.Visible(Start.AddSeconds(440), 5).Sum(item => item.BackgroundTasks.Count));
            sessions.Apply(create("UserPromptSubmit", 8, -1), Start.AddSeconds(500));
            sessions.Apply(create("Stop", 9, 1), Start.AddSeconds(510));
            sessions.Apply(create("Interrupt", 10, -1), Start.AddSeconds(520));
            Equal("the user has stopped it", 0, sessions.Visible(Start.AddSeconds(540), 5).Sum(item => item.BackgroundTasks.Count));
        }

        // Tells servers from other commands in the background, and names them
        // Input: none
        // Output: none
        private static void CheckServers()
        {
            long order = 0;
            Func<string, string, HookEvent> read = (name, rest) => HookEvent.FromText(HookEvent.FromJson("{\"hook_event_name\":\"" + name + "\",\"session_id\":\"s\",\"cwd\":\"app\"" + rest + "}", ++order).ToText());
            Func<string, string, string, string> task = (id, command, description) => "{\"id\":\"" + id + "\",\"type\":\"shell\",\"status\":\"running\",\"command\":\"" + command + "\",\"description\":\"" + description + "\"}";
            Func<string, HookEvent> stop = list => read("Stop", ",\"background_tasks\":[" + list + "]");
            string server = task("a", "cd web && npm run dev --token=secret", "Start the\\n\\tdev server");
            string build = task("b", "npm run build", "Build the app");
            Sessions sessions = new Sessions();
            Sessions restarted = new Sessions();
            Habits habits = new Habits(new Random(3));
            TimeSpan worked;
            Status status;

            foreach (string command in new[] { "npm run dev", "npm start", "pnpm --filter web dev", "npm --prefix web run dev:api", "PORT=1 yarn serve", "cd x && npx vite --port 3000", "npx next dev", "ng serve", "php artisan serve", "php artisan queue:work", "php -S localhost:80", "python -m http.server 8000", "uvicorn main:app --reload", "python manage.py runserver", "dotnet watch run", "dotnet run", "rails s", "docker compose up", "npx tsc --watch", "tail -f x.log", "./node_modules/.bin/nodemon a.js" })
            {
                Equal("a server: " + command, true, Command.IsServer(command, ""));
            }
            foreach (string command in new[] { "npm run build", "npm test", "npx vite build", "docker compose up -d", "docker compose up --detach db", "echo npm run dev", "python train.py", "tail -5 x.log", "npm run deploy", "npm install dev", "git commit -m 'npm start'", "sleep 60" })
            {
                Equal("no server: " + command, false, Command.IsServer(command, "Build the app"));
            }
            Equal("Claude calls it a server", true, Command.IsServer("python -m my.app", "Restart the tool in test mode"));
            Equal("only a word", false, Command.IsServer("python check.py", "Check the server"));

            Equal("the command itself stays here", false, stop(server).ToText().Contains("secret"));
            sessions.Apply(read("UserPromptSubmit", ""), Start);
            sessions.Apply(read("PostToolUse", ",\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\"npm run dev\",\"description\":\"Start the dev server\"},\"tool_response\":{\"stdout\":\"\",\"backgroundTaskId\":\"a\"}"), Start.AddSeconds(10));
            Equal("Claude still works", 0, Current(sessions, Start.AddSeconds(11)).BackgroundTasks.Count);
            sessions.Apply(stop(server + "," + build), Start.AddSeconds(60));
            status = Current(sessions, Start.AddSeconds(100));
            Equal("a build is work", Work.Type, status.Work);
            Equal("both with their time", "Start the dev server 1m 30s, Build the app 40s", BackgroundTask.Describe(status.BackgroundTasks, Start.AddSeconds(100)));

            sessions.Apply(read("UserPromptSubmit", ""), Start.AddSeconds(200));
            sessions.Apply(stop(server), Start.AddSeconds(210));
            status = Current(sessions, Start.AddSeconds(310));
            Equal("only watches", "Working Watch", status.Mood + " " + status.Work);
            Equal("sits by the server", Pose.Watch, habits.Next(status, 1, 14));
            Equal("calm", Face.Calm, Faces.For(status, Pose.Watch, false, false, false));
            Equal("since its start", TimeSpan.FromSeconds(300), status.Time);
            Equal("alone", "Start the dev server, 5m 00s", BackgroundTask.Describe(status.BackgroundTasks, Start.AddSeconds(310)));
            sessions.Visible(Start.AddSeconds(310), 5);
            worked = sessions.Today.Worked;
            sessions.Visible(Start.AddSeconds(900), 5);
            Equal("no work of the day", worked, sessions.Today.Worked);

            Equal("the name is not saved", false, sessions.ToText().Contains("dev server"));
            restarted.Restore(sessions.ToText(), (program, time) => true);
            status = Current(restarted, Start.AddSeconds(310));
            Equal("a server after a restart", "Watch server, 5m 00s", status.Work + " " + BackgroundTask.Describe(status.BackgroundTasks, Start.AddSeconds(310)));

            sessions.Apply(stop(string.Join(",", Enumerable.Range(1, 5).Select(id => task("n" + id, "sleep 9", "")))), Start.AddSeconds(1000));
            Equal("many", "background task 5s, background task 5s, background task 5s, 2 more", BackgroundTask.Describe(Current(sessions, Start.AddSeconds(1007)).BackgroundTasks, Start.AddSeconds(1005)));
            Equal("a long name", 41, stop(task("l", "x", new string('m', 90))).BackgroundTasks[0].Name.Length);
            Equal("no name but the command", "", stop(task("l", "run --secret", "run --secret")).BackgroundTasks[0].Name);
        }

        // Tells when the 5 hours will be used up
        // Input: none
        // Output: none
        private static void CheckForecast()
        {
            DateTime at = new DateTime(2026, 12, 29, 9, 0, 0, DateTimeKind.Utc);
            Func<int, double, Usage> used = (minutes, percent) => new Usage { Name = "sam", FiveHours = percent, Week = 20, ReadAt = at.AddMinutes(minutes) };
            Func<Usage[], string> of = samples =>
            {
                DateTime? end = Usage.Forecast(samples.ToList());

                return end == null ? "-" : Math.Round((end.Value - at).TotalMinutes).ToString();
            };
            Func<string, string, string> sample = (minutes, percent) => "{\"t\":" + (1798534800000 + long.Parse(minutes) * 60000) + ",\"org\":\"o2\",\"u\":{\"fh\":" + percent + ",\"sd\":20}}";
            Usage soon = used(30, 70);
            Usage late = used(0, 30);
            string time = at.AddMinutes(60).ToLocalTime().ToString("HH:mm");

            Equal("goes on like this", "60", of(new[] { used(0, 40), used(15, 55), used(30, 70) }));
            Equal("only the last hour counts", "180", of(new[] { used(0, 30), used(60, 40), used(120, 70) }));
            Equal("one number", "-", of(new[] { used(0, 40) }));
            Equal("too close together", "-", of(new[] { used(0, 40), used(2, 50) }));
            Equal("nobody works", "-", of(new[] { used(0, 40), used(30, 40) }));
            Equal("used up already", "-", of(new[] { used(0, 40), used(30, 100) }));
            Equal("the window ends first", "-", of(new[] { used(0, 4), used(30, 10) }));
            Equal("new hours in between", "-", of(new[] { used(0, 90), used(30, 5) }));
            Equal("after new hours", "50", of(new[] { used(0, 90), used(20, 40), used(35, 70) }));
            late.FiveHoursEnd = soon.FiveHoursEnd = at.AddMinutes(50);
            Equal("the known end comes first", "-", of(new[] { late, soon }));
            late.FiveHoursEnd = soon.FiveHoursEnd = at.AddMinutes(90);
            Equal("before the known end", "52", of(new[] { late, soon }));
            Equal("none", "-", of(new Usage[0]));

            soon = used(30, 30);
            soon.RunsOutAt = at.AddMinutes(61);
            Equal("in short", "sam: 70%, out ~" + time + ", week 80%", soon.Title(at.AddMinutes(30)));
            Equal("in words", "sam: 70% left, out at about " + time + ", week 80%", soon.Describe(at.AddMinutes(30)));
            Equal("darker within an hour", 2, soon.GloomAt(at.AddMinutes(35)));
            Equal("old numbers", 0, soon.GloomAt(at.AddMinutes(60.5)));
            soon.RunsOutAt = at.AddMinutes(150);
            Equal("a little darker before", 1, soon.GloomAt(at.AddMinutes(30)));
            soon.RunsOutAt = null;
            Equal("white", 0, soon.GloomAt(at.AddMinutes(30)));
            Equal("the rest of the numbers", "1 2 3", string.Join(" ", new[] { 60, 90, 100 }.Select(percent => used(0, percent).GloomAt(at))));
            Equal("from the app", at.AddMinutes(60), Usage.FromDesktop("{\"samples\":[" + sample("30", "70") + "," + sample("0", "40") + "]}")[0].RunsOutAt);
        }

        // Chooses faces, and notices a stroke with the mouse
        // Input: none
        // Output: none
        private static void CheckFaces()
        {
            Func<Mood, Pose, Face> of = (mood, pose) => Faces.For(new Status { Mood = mood, Work = pose == Pose.Think ? Work.Think : pose == Pose.Search ? Work.Search : Work.Type }, pose, false, false, false);
            Stroking mouse = new Stroking();
            float[] rub = { 0, 20, 40, 20, 0, 20, 40, 20 };
            List<bool> felt = rub.Select((x, i) => mouse.Follow("s", x, i * 0.1)).ToList();

            Equal("rests", Face.Calm, of(Mood.Idle, Pose.Coffee));
            Equal("rests with music", Face.Glad, of(Mood.Idle, Pose.Music));
            Equal("sleeps", Face.Sleepy, of(Mood.Idle, Pose.Sleep));
            Equal("reminds of a break", Face.Sleepy, of(Mood.Working, Pose.Stretch));
            Equal("types", Face.Focused, of(Mood.Working, Pose.Type));
            Equal("leads agents", Face.Focused, of(Mood.Idle, Pose.Direct));
            Equal("thinks", Face.Curious, of(Mood.Working, Pose.Think));
            Equal("searches", Face.Curious, of(Mood.Working, Pose.Search));
            Equal("is stuck", Face.Curious, of(Mood.Working, Pose.Scratch));
            Equal("bumps fists", Face.Glad, of(Mood.Working, Pose.BumpLeft));
            Equal("has pushed", Face.Thrilled, of(Mood.Working, Pose.Flag));
            Equal("asks", Face.Asking, of(Mood.Waiting, Pose.Beg));
            Equal("is done", Face.Glad, of(Mood.Done, Pose.Jump));
            Equal("long work is done", Face.Thrilled, Faces.For(new Status { Mood = Mood.Done, IsParty = true }, Pose.Jump, false, false, false));
            Equal("fails", Face.Worried, of(Mood.Failed, Pose.Shake));
            Equal("limit", Face.Crying, Faces.For(new Status { Mood = Mood.Failed, Limit = "limit reached" }, Pose.Shake, false, false, false));
            Equal("a full memory", Face.Tired, Faces.For(new Status { Mood = Mood.Working }, Pose.Type, true, false, false));
            Equal("a full memory rests", Face.Calm, Faces.For(new Status(), Pose.Coffee, true, false, false));
            Equal("a full memory asks", Face.Asking, Faces.For(new Status { Mood = Mood.Waiting }, Pose.Wave, true, false, false));
            Equal("says hi", Face.Cheeky, Faces.For(new Status { Mood = Mood.Working }, Pose.Type, false, false, true));
            Equal("is stroked", Face.Loving, Faces.For(new Status { Mood = Mood.Failed }, Pose.Shake, false, true, true));

            Equal("an agent thinks", Face.Curious, Faces.For(Work.Think));
            Equal("an agent types", Face.Focused, Faces.For(Work.Type));
            Equal("an agent rests", Face.Calm, Faces.For(Work.Rest));
            Equal("an agent leaves", Face.Glad, Faces.For(Work.Bye));

            Equal("to and fro", "False False False False False False False True", string.Join(" ", felt));
            Equal("enjoys it for a while", true, mouse.Follow("s", 20, 2));
            Equal("another one", false, mouse.Follow("t", 20, 2.1));
            Equal("no mascot", false, mouse.Follow(null, 20, 2.2));
            Equal("passing by", false, Enumerable.Range(0, 20).Any(i => new Stroking().Follow("s", i * 5, i * 0.1)));
            mouse = new Stroking();
            Equal("slow turns", false, rub.Select((x, i) => mouse.Follow("s", x, i * 2.0)).Any(isFelt => isFelt));
            mouse = new Stroking();
            Equal("a trembling hand", false, rub.Select((x, i) => mouse.Follow("s", x / 20, i * 0.1)).Any(isFelt => isFelt));
        }

        // Reads how much of its limits an account has used, and finds a mascot to show it
        // Input: none
        // Output: none
        private static void CheckUsage()
        {
            DateTime read = new DateTime(2026, 12, 29, 9, 0, 0, DateTimeKind.Utc);
            Func<string, string> login = parts => "{\"oauthAccount\":{\"accountUuid\":\"a1\",\"organizationUuid\":\"o1\",\"displayName\":\"Acme\",\"emailAddress\":\"me@example.com\"}" + parts + "}";
            Func<string, string, string> saved = (account, five) => ",\"cachedUsageUtilization\":{\"fetchedAtMs\":1798534800000,\"accountUuid\":\"" + account + "\",\"utilization\":{\"five_hour\":" + five + ",\"seven_day\":{\"utilization\":22,\"resets_at\":\"2027-01-01T11:00:00+00:00\"}}}";
            Usage work = Usage.FromLogin(login(saved("a1", "{\"utilization\":27.4,\"resets_at\":\"2026-12-29T11:20:00+00:00\"}")));
            Usage full = Usage.FromLogin(login(saved("a1", "{\"utilization\":100,\"resets_at\":\"2026-12-29T11:20:00+00:00\"}")));
            Usage fresh = Usage.FromLogin(login(saved("a1", "{\"utilization\":0,\"resets_at\":null}")));
            List<Usage> app = Usage.FromDesktop("{\"version\":2,\"samples\":[{\"t\":1798530000000,\"org\":\"o2\",\"u\":{\"fh\":39,\"sd\":37}},{\"t\":1798534800000,\"org\":\"o2\",\"u\":{\"fh\":30,\"sd\":88}},{\"t\":1798534000000,\"org\":\"o3\",\"u\":{\"fh\":1}}]}");
            string evening = new DateTime(2026, 12, 29, 11, 20, 0, DateTimeKind.Utc).ToLocalTime().ToString("HH:mm");
            List<Status> shown;
            HookEvent hook = Create("Stop", "", "", "", "s", 1);
            Sessions sessions = new Sessions();
            Settings settings = new Settings();
            List<Usage> shownUsages;

            Equal("the cloud fits beside the edge", true, UsageArt.OverHead.X + UsageArt.HalfWidth + 3 <= MascotArt.Width);
            if (work == null || full == null || fresh == null || app.Count == 0)
            {
                Equal("usage is read", true, false);
                return;
            }
            Equal("account", "o1 Acme", work.Org + " " + work.Name);
            Equal("time of the news", read, work.ReadAt);
            Equal("what is left", 73, work.LeftAt(read));
            Equal("in words", "Acme: 73% left until " + evening + ", week 78%", work.Describe(read));
            Equal("in short", "Acme: 73%, week 78%", work.Title(read));
            Equal("waits in short", "Acme: back at " + evening, full.Title(read));
            Equal("a new window", 78, work.LeftAt(read.AddHours(3)));
            Equal("nothing left", 0, full.LeftAt(read));
            Equal("waits in words", "Acme: limit reached, back at " + evening, full.Describe(read));
            Equal("nothing used", 78, fresh.LeftAt(read));
            Equal("not signed in", null, Usage.FromLogin("{}"));
            Equal("news of another account", null, Usage.FromLogin(login(saved("a9", "{\"utilization\":27}"))));
            Equal("no news", null, Usage.FromLogin(login("")));
            Equal("damaged", null, Usage.FromLogin("{\"oauthAccount\":"));
            Equal("the address has a name, too", "me", Usage.FromLogin(login(saved("a1", "null")).Replace("Acme", "")).Name);
            Equal("no address", "", Usage.NameOf(""));
            Equal("always", true, settings.IsUsageShown(73));
            settings.Usage.Value = "Below 50%";
            Equal("not low", false, settings.IsUsageShown(50));
            Equal("low", true, settings.IsUsageShown(49));

            Equal("each organization of the app", 2, app.Count);
            Equal("the week can be shorter", 12, app.Single(usage => usage.Org == "o2").LeftAt(read));
            Equal("no time in the app", "Claude app: 70% left, week 12%", app.Single(usage => usage.Org == "o2").Describe(read));
            Equal("no time to come back", "Claude app: limit reached", new Usage { Name = "Claude app", FiveHours = 100, ReadAt = read }.Title(read));
            Equal("after five hours", 12, app.Single(usage => usage.Org == "o2").LeftAt(read.AddHours(6)));
            Equal("damaged history", 0, Usage.FromDesktop("[").Count);
            Equal("old news is no news", 0, Usage.Merge(app, read.AddHours(30)).Count);
            app.Add(work);
            app.Add(new Usage { Org = "o1", Name = "Old", ReadAt = read.AddHours(-1) });
            Equal("the latest of each, in order", "Acme, Claude app, Claude app", string.Join(", ", Usage.Merge(app, read).Select(usage => usage.Name)));

            app = Usage.Merge(app, read);
            shownUsages = app;
            shown = new List<Status> { new Status { Folder = "a", IsLetter = true }, new Status { Folder = "b", App = Sessions.CloudApp }, new Status { Folder = "c" }, new Status { Folder = "d" }, new Status { Folder = "e", Org = "o2" } };
            Equal("the rest stays in the sky", "o3", string.Join(" ", Usage.Settle(shown, app, "o1").Select(usage => usage.Org)));
            Equal("one mascot for each account", "- - o1 - o2", string.Join(" ", shown.Select(status => status.Usage == null ? "-" : status.Usage.Org)));
            Equal("alone in the sky", 3, Usage.Settle(new List<Status> { new Status() }, app, "o1").Count);

            hook.Org = "o2";
            hook.Account = "sam";
            Equal("the hook tells it", "o2", HookEvent.FromText(hook.ToText()).Org);
            sessions.Apply(hook, Start);
            Equal("the session knows it", "o2", Current(sessions, Start).Org);
            sessions.Restore(sessions.ToText(), (program, time) => true);
            sessions.NameAccounts(shownUsages);
            Equal("the name of an account stays", "Acme, sam, Claude app", string.Join(", ", shownUsages.Select(usage => usage.Name)));
            Equal("another account", DateTime.MinValue, sessions.LoginUsedAt);
            sessions.Apply(Create("StopFailure", "", "", "", "t", 2), Start);
            Equal("the account of Claude Code", Start, sessions.LoginUsedAt);
            Equal("no limit", DateTime.MinValue, sessions.LoginStoppedAt);
            hook = Create("StopFailure", "", "", "a", "t", 3);
            hook.Limit = "limit reached";
            sessions.Apply(hook, Start.AddSeconds(1));
            Equal("a limit", Start.AddSeconds(1), sessions.LoginStoppedAt);
        }

        // Tells two projects apart whose folders have the same name
        // Input: none
        // Output: none
        private static void CheckTwins()
        {
            Sessions sessions = new Sessions();
            Sessions restarted = new Sessions();
            long order = 0;
            Action<Sessions, string, string> work = (all, id, path) =>
            {
                HookEvent hook = Create("UserPromptSubmit", "", "", "", id, ++order);

                hook.Path = path;
                hook.Folder = "shop";
                all.Apply(hook, Start.AddSeconds(order));
            };
            Func<Sessions, string> names = all => string.Join(" ", all.Visible(Start.AddSeconds(order), 9).Select(status => status.Name));
            Func<Sessions, string> looks = all => string.Join(" ", all.Visible(Start.AddSeconds(order), 9).Select(status => status.Look));

            // Saved before hats belonged to paths
            sessions.Restore("{\"Hats\":{\"other\":0,\"shop\":1},\"All\":{}}", (app, since) => true);
            work(sessions, "a", @"D:\v2\shop");
            Equal("a single project keeps its short name", "shop", names(sessions));
            Equal("a known project keeps its hat", "1", looks(sessions));
            work(sessions, "b", "d:/v2/shop/");
            Equal("one folder in two spellings", "shop shop, 1 1", names(sessions) + ", " + looks(sessions));
            work(sessions, "c", @"D:\v3\shop");
            Equal("projects with the same folder name", "v2/shop v2/shop v3/shop", names(sessions));
            Equal("their hats", "1 1 2", looks(sessions));
            work(sessions, "d", @"D:\");
            Equal("a whole drive", 4, sessions.Visible(Start.AddSeconds(order), 9).Count);
            sessions.Hide("d");
            restarted.Restore(sessions.ToText(), (app, since) => true);
            Equal("the same after a restart", "v2/shop v2/shop v3/shop, 1 1 2", names(restarted) + ", " + looks(restarted));
        }

        // Hides a session until the user writes to it again
        // Input: none
        // Output: none
        private static void CheckHiding()
        {
            Sessions sessions = new Sessions();
            Sessions restarted = new Sessions();
            HookEvent hook = Create("UserPromptSubmit", "", "", "", "s", 1);
            Func<Sessions, DateTime, string> show = (all, now) => string.Join(" ", all.Visible(now, 5).Select(status => status.Session));

            hook.Path = @"D:\work\app";
            sessions.Apply(hook, Start);
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "t", 1), Start.AddSeconds(1));
            Equal("path of a session", @"D:\work\app", sessions.List(Start.AddSeconds(1), (app, since) => true).Where(status => status.Session == "s").Select(status => status.Path).First());
            Equal("both are visible", "s t", show(sessions, Start.AddSeconds(2)));
            sessions.Hide("s");
            sessions.Hide("unknown");
            Equal("hidden session", "t", show(sessions, Start.AddSeconds(3)));
            Equal("a hidden session makes no sound", null, sessions.Apply(Create("PermissionRequest", "Bash", "", "", "s", 2), Start.AddSeconds(4)));
            Equal("it stays away while it waits", "t", show(sessions, Start.AddSeconds(5)));
            Equal("the hotkey leaves it alone", null, sessions.NextWaiting(Start.AddSeconds(5), (app, since) => true));
            Equal("the menu still lists it", 2, sessions.List(Start.AddSeconds(5), (app, since) => true).Count);
            restarted.Restore(sessions.ToText(), (app, since) => true);
            Equal("still hidden after a restart", "t", show(restarted, Start.AddSeconds(6)));
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 3), Start.AddSeconds(7));
            Equal("a new message brings it back", "s t", show(sessions, Start.AddSeconds(8)));
        }

        // Reads the news of cloud sessions, and refuses what others may write
        // Input: none
        // Output: none
        private static void CheckCloud()
        {
            Func<string, string> wrap = text => "{\"id\":\"mD8TSBx4eTUb\",\"time\":1767225600,\"event\":\"message\",\"message\":\"" + text.Replace("\t", "\\t") + "\"}";
            Func<string, bool> isRefused = text => CloudNews.FromJson(wrap(text)) == null;
            const string start = "1\t1767225600000000100\tUserPromptSubmit\tcse_013dvZZ\t\tweb-shop";
            CloudNews news = CloudNews.FromJson(wrap(start));
            Sessions sessions = new Sessions();
            Sessions restarted = new Sessions();
            Status status;

            Equal("no news in a sign of life", null, CloudNews.FromJson("{\"id\":\"a\",\"time\":1767225600,\"event\":\"keepalive\"}"));
            Equal("no news in nonsense", null, CloudNews.FromJson("<html>"));
            Equal("no news in a list", null, CloudNews.FromJson("[1]"));
            Equal("other version", true, isRefused(start.Replace("1\t176", "3\t176")));
            Equal("unknown event", true, isRefused(start.Replace("UserPromptSubmit", "Format")));
            Equal("strange session", true, isRefused(start.Replace("cse_", "cse_/../")));
            Equal("missing field", true, isRefused("1\t1767225600000000100\tStop\tcse_013dvZZ\t"));
            Equal("broken order", true, isRefused(start.Replace("0100\t", "x\t")));
            Equal("cloud news is read", true, news != null);
            if (news == null)
            {
                return;
            }
            Equal("number of the message", "mD8TSBx4eTUb", news.Id);
            Equal("time of the message", Start, news.Time);
            Equal("order in ticks", Start.Ticks + 1, news.Hook.Order);
            Equal("long folder", 60, CloudNews.FromJson(wrap(start + new string('x', 500))).Hook.Folder.Length);
            sessions.Apply(news.Hook, news.Time);
            status = Current(sessions, Start.AddMinutes(20));
            Equal("cloud session works", Mood.Working, status.Mood);
            Equal("cloud session is marked", true, status.IsCloud);
            Equal("cloud session types", Work.Type, status.Work);
            Equal("link of a cloud session", "https://claude.ai/code/session_013dvZZ", status.Link);
            Equal("name of a cloud session", "web-shop (cloud)", status.Name);
            sessions.Apply(CloudNews.FromJson(wrap(start.Replace("0100\t", "0200\t").Replace("UserPromptSubmit", "PreToolUse").Replace("\t\t", "\tAskUserQuestion\t"))).Hook, Start.AddMinutes(21));
            Equal("cloud session waits", Mood.Waiting, Current(sessions, Start.AddMinutes(22)).Mood);
            Equal("cloud question", "Claude has a question", Current(sessions, Start.AddMinutes(22)).Question);
            restarted.Restore(sessions.ToText(), (app, since) => app == Sessions.CloudApp);
            Equal("cloud session after a restart", true, Current(restarted, Start.AddMinutes(23)).IsCloud);
            sessions.Apply(CloudNews.FromJson(wrap(start.Replace("0100\t", "0300\t").Replace("UserPromptSubmit", "Stop"))).Hook, Start.AddMinutes(24));
            Equal("cloud session is done", Mood.Done, Current(sessions, Start.AddMinutes(24)).Mood);
            CheckCloudAgents(wrap);
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "local", 1), Start.AddMinutes(25));
            sessions.ForgetCloud();
            Equal("only cloud sessions are forgotten", "app", string.Join(" ", sessions.List(Start.AddMinutes(25), (app, since) => true).Select(item => item.Name)));
            Equal("a session on this PC", false, new Status { App = 77 }.IsCloud);
            Equal("cloud is off at first", "Off", new Settings().Cloud.Value);
        }

        // Builds the link that opens exactly one session, from trusted parts only
        // Input: none
        // Output: none
        private static void CheckLinks()
        {
            const string id = "c4a80bbd-de79-44bd-98c6-b631873fcb79";
            Sessions sessions = new Sessions();
            HookEvent hook = Create("UserPromptSubmit", "", "", "", id, 1);

            Equal("desktop app", "claude://code/continue?session=local_" + id, SessionLink.For("claude-desktop", "local_" + id, id));
            Equal("editor", "vscode://anthropic.claude-code/open?session=" + id, SessionLink.For("claude-vscode", "", id));
            Equal("terminal", "", SessionLink.For("cli", "", id));
            Equal("desktop without its own id", "", SessionLink.For("claude-desktop", "", id));
            Equal("no other parameters", "", SessionLink.For("claude-desktop", "local_a&x=1", id));
            Equal("no line break", "", SessionLink.For("claude-desktop", "local_a\n", id));
            Equal("no other parameters in the editor", "", SessionLink.For("claude-vscode", "", id + "&prompt=x"));
            Equal("address without https", true, SessionLink.IsSamePage("claude.ai/code/session_1a", "https://claude.ai/code/session_1a"));
            Equal("full address", true, SessionLink.IsSamePage("https://claude.ai/code/session_1a?tab=diff#top", "https://claude.ai/code/session_1a"));
            Equal("address of another session", false, SessionLink.IsSamePage("claude.ai/code/session_1ab", "https://claude.ai/code/session_1a"));
            Equal("session in the address of another site", false, SessionLink.IsSamePage("a.com/?u=claude.ai/code/session_1a", "https://claude.ai/code/session_1a"));
            Equal("empty address", false, SessionLink.IsSamePage("", "https://claude.ai/code/session_1a"));
            hook.Host = "claude-desktop";
            hook.HostSession = "local_" + id;
            sessions.Apply(HookEvent.FromText(hook.ToText()), Start);
            Equal("link of a session", SessionLink.For(hook.Host, hook.HostSession, id), Current(sessions, Start).Link);
        }

        // An agent that hands back its result is done, no other event follows
        // Input: none
        // Output: none
        private static void CheckHandback()
        {
            Sessions sessions = new Sessions();

            sessions.Apply(Create("PreToolUse", "SubagentHandback", "", "a", "s", 1), Start);
            Equal("still hands back", Work.Type, Current(sessions, Start).Agents[0].Work);
            sessions.Apply(Create("PostToolUse", "SubagentHandback", "", "a", "s", 2), Start.AddSeconds(1));
            Equal("rests after the handback", Work.Rest, Current(sessions, Start.AddSeconds(2)).Agents[0].Work);
            Equal("leaves after the handback", 0, Current(sessions, Start.AddSeconds(12)).Agents.Count);
            sessions.Apply(Create("PreToolUse", "Read", "", "a", "s", 3), Start.AddSeconds(20));
            Equal("comes back for a new message", Work.Search, Current(sessions, Start.AddSeconds(20)).Agents[0].Work);
        }

        // Dresses the mascot for the weather
        // Input: none
        // Output: none
        private static void CheckGear()
        {
            DateTime noon = new DateTime(2026, 4, 10, 12, 0, 0);
            DateTime summer = new DateTime(2026, 7, 10, 12, 0, 0);
            WeatherReport sun = new WeatherReport { Weather = Weather.Clear, Temperature = 30 };
            WeatherReport coldRain = new WeatherReport { Weather = Weather.Rain, Temperature = 12 };

            Equal("umbrella in the rain", Gear.Umbrella, Sky.At(noon, "Rain", null).Gear);
            Equal("umbrella in a storm", Gear.Umbrella, new Sky { Time = noon, Weather = Weather.Storm, Season = Season.Spring }.Gear);
            Equal("scarf in the snow", Gear.Scarf, Sky.At(noon, "Snow", null).Gear);
            Equal("cold rain", Gear.Umbrella | Gear.Scarf, Sky.At(noon, "Hanoi", coldRain).Gear);
            Equal("shades in real sun", Gear.Shades, Sky.At(noon, "Hanoi", sun).Gear);
            Equal("no shades at night", Gear.None, Sky.At(noon.AddHours(9), "Hanoi", sun).Gear);
            Equal("shades in summer", Gear.Shades, Sky.At(summer, Sky.BySeason, null).Gear);
            Equal("open eyes in spring", Gear.None, Sky.At(noon, Sky.BySeason, null).Gear);
            Equal("nothing without news", Gear.None, Sky.At(noon, "Hanoi", null).Gear);
            Equal("an old report is not used", Gear.None, Sky.At(noon, Sky.BySeason, coldRain).Gear);
        }

        // Shows what Claude asks until the user answers, and what it has finished
        // Input: none
        // Output: none
        private static void CheckQuestions()
        {
            const string Ask = "{\"hook_event_name\":\"PreToolUse\",\"session_id\":\"s\",\"cwd\":\"D:\\\\app\",\"tool_name\":\"AskUserQuestion\",\"tool_input\":{\"questions\":[{\"question\":\"Which\\ncolour?\"}QQ]}}";
            Sessions sessions = new Sessions();
            HookEvent asked = HookEvent.FromText(HookEvent.FromJson(Ask.Replace("QQ", ""), 2).ToText());
            HookEvent next = HookEvent.FromJson("{\"hook_event_name\":\"PreToolUse\",\"session_id\":\"s\",\"cwd\":\"app\",\"tool_name\":\"mcp__ccd_turn__wrap_up\",\"tool_input\":{\"ask\":\"Push it?\",\"recap\":\"x\"}}", 6);
            DateTime end = Start.AddMinutes(12);

            Equal("reads the question", "Which colour?", asked.Question);
            Equal("counts more questions", "(1/2) Which colour?", HookEvent.FromJson(Ask.Replace("QQ", ",{}"), 2).Question);
            Equal("a long question is cut", true, HookEvent.FromJson(Ask.Replace("Which", new string('x', 5000)).Replace("QQ", ""), 2).Question.Length < 250);
            foreach (string damaged in new[] { "5", "{}", "{\"questions\":[]}", "{\"questions\":[7]}", "{\"questions\":\"x\"}" })
            {
                Equal("no question in " + damaged, "", HookEvent.FromJson("{\"tool_name\":\"AskUserQuestion\",\"tool_input\":" + damaged + "}", 1).Question);
            }
            Equal("other tools stay private", "", HookEvent.FromJson("{\"tool_name\":\"Bash\",\"tool_input\":{\"ask\":\"secret\",\"questions\":[{\"question\":\"secret\"}]}}", 1).Question);

            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 1), Start);
            sessions.Apply(asked, Start);
            Equal("shows the question", "app: Which colour?", Current(sessions, Start.AddSeconds(4)).News);
            Equal("only for five seconds", "", Current(sessions, Start.AddSeconds(6)).News);
            Equal("keeps the question for the mouse", "Which colour?", Current(sessions, Start.AddMinutes(5)).Question);
            Equal("goes on waving", Mood.Waiting, Current(sessions, Start.AddMinutes(5)).Mood);
            Equal("does not save the question", false, sessions.ToText().Contains("colour"));
            sessions.Apply(Create("PostToolUse", "AskUserQuestion", "", "", "s", 3), Start.AddMinutes(6));
            Equal("answered", "", Current(sessions, Start.AddMinutes(6)).Question);
            sessions.Apply(Create("PermissionRequest", "mcp__db__run_query", "", "", "s", 4), Start.AddMinutes(7));
            Equal("asks for a permission", "app: May I use run_query?", Current(sessions, Start.AddMinutes(7)).News);
            sessions.Apply(Create("PostToolUse", "mcp__db__run_query", "", "", "s", 5), Start.AddMinutes(8));
            sessions.Apply(next, Start.AddMinutes(9));
            Equal("not before the end of the turn", "", Current(sessions, Start.AddMinutes(9)).Question);
            sessions.Apply(Create("Stop", "", "", "", "s", 7), end);
            Equal("says what is done", "app, done in 12m 00s", Current(sessions, end.AddSeconds(2)).News);
            Equal("then asks what is next", "app: Push it?", Current(sessions, end.AddSeconds(16)).News);
            Equal("the label leaves before the party ends", "", Current(sessions, end.AddSeconds(6)).News);
            Equal("asks for five seconds", "app: Push it?", Current(sessions, end.AddSeconds(19)).News);
            Equal("stays quiet later", "", Current(sessions, end.AddSeconds(21)).News);
            Equal("but still knows the question", "Push it?", Current(sessions, end.AddMinutes(2)).Question);
            Equal("gives up after half an hour", "", Current(sessions, end.AddMinutes(31)).Question);
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 8), end.AddMinutes(3));
            sessions.Apply(Create("Stop", "", "", "", "s", 9), end.AddMinutes(3));
            Equal("a new prompt is an answer", "", Current(sessions, end.AddMinutes(3).AddSeconds(20)).Question);
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 10), end.AddMinutes(4));
            sessions.Apply(Create("PreToolUse", "Read", "", "a", "s", 11), end.AddMinutes(4));
            sessions.Apply(Create("Stop", "", "", "", "s", 12), end.AddMinutes(4));
            Equal("not done while an agent works", "", Current(sessions, end.AddMinutes(4)).News);
        }

        // Lets a session rest after its work and say goodbye
        // Input: none
        // Output: none
        private static void CheckLeisure()
        {
            Sessions sessions = new Sessions();
            Sessions restarted = new Sessions();
            Habits habits = new Habits(new Random(3));

            sessions.Apply(Create("Stop", "", "", "", "a", 1), Start);
            Equal("joy comes first", Leisure.None, Current(sessions, Start.AddSeconds(5)).Leisure);
            Equal("then a rest", Leisure.Rest, Current(sessions, Start.AddSeconds(7)).Leisure);
            Equal("rests with coffee", Pose.Coffee, habits.Next(Current(sessions, Start.AddSeconds(8)), 8, 14));
            Equal("says goodbye", Pose.Bye, habits.Next(Current(sessions, Start.AddSeconds(27)), 27, 14));
            Equal("waves first", 0f, Current(sessions, Start.AddSeconds(27)).Leaving);
            Equal("jumps away at the end", true, Current(sessions, Start.AddSeconds(28.8)).Leaving > 0.5);
            Equal("is gone", "", Current(sessions, Start.AddSeconds(30)).Folder);
            restarted.Restore(sessions.ToText(), (program, time) => true);
            Equal("does not come back after a restart", "", Current(restarted, Start.AddSeconds(60)).Folder);

            sessions = new Sessions();
            sessions.Apply(Create("SubagentStart", "", "", "x", "b", 2), Start);
            sessions.Apply(Create("Stop", "", "", "", "b", 3), Start);
            Equal("no rest while an agent works", Leisure.None, Current(sessions, Start.AddSeconds(8)).Leisure);

            sessions = new Sessions();
            sessions.Apply(Ask("a", 1), Start);
            sessions.Apply(Create("Stop", "", "", "", "a", 2), Start);
            Equal("rests with a question, too", Leisure.Rest, Current(sessions, Start.AddSeconds(8)).Leisure);
            Equal("a question keeps it here", Leisure.None, Current(sessions, Start.AddSeconds(27)).Leisure);
            Equal("and stays readable", "Push it?", Current(sessions, Start.AddSeconds(40)).Question);
            Equal("goodbye when it gives up", Leisure.Bye, Current(sessions, Start.AddMinutes(30).AddSeconds(1)).Leisure);
            Equal("then it is gone", "", Current(sessions, Start.AddMinutes(30).AddSeconds(4)).Folder);

            sessions = new Sessions();
            sessions.Apply(Ask("a", 1), Start);
            sessions.Apply(Create("Stop", "", "", "", "a", 2), Start);
            Current(sessions, Start.AddSeconds(50));
            sessions.Apply(Create("SessionEnd", "", "", "", "a", 3), Start.AddSeconds(60));
            Equal("goodbye when its window closes", Leisure.Bye, Current(sessions, Start.AddSeconds(60)).Leisure);
            Equal("and it does not return", "", Current(sessions, Start.AddMinutes(30).AddSeconds(1)).Folder);
        }

        // Lets sessions and agents come and leave with a jump
        // Input: none
        // Output: none
        private static void CheckTravel()
        {
            Sessions sessions = new Sessions();
            Func<double, Status> at = seconds => Current(sessions, Start.AddSeconds(seconds));
            Func<Way, float, float, float, PointF> headAt = (way, coming, leaving, home) =>
            {
                PointF[] head = { new PointF(0, -95) };

                using (Bitmap picture = new Bitmap(1, 1))
                using (Graphics graphics = Graphics.FromImage(picture))
                {
                    TravelArt.Move(graphics, way, coming, leaving, home);
                    graphics.Transform.TransformPoints(head);
                }
                return head[0];
            };
            float highest = 0;

            Equal("the idle mascot drops in", 0f, at(-60).Coming);
            Equal("and stays", 1f, at(-50).Coming);
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 1), Start);
            Equal("a session starts in the air", 0f, at(0).Coming);
            Equal("on its way", true, at(0.4).Coming > 0 && at(0.4).Coming < 1);
            Equal("has landed", 1f, at(1.3).Coming);
            sessions.Apply(Create("SubagentStart", "", "", "x", "s", 2), Start.AddSeconds(5));
            Equal("an agent comes", 0f, at(5).Agents[0].Coming);
            Equal("its session is here already", 1f, at(5).Coming);
            Equal("the agent has landed", 1f, at(6.3).Agents[0].Coming);
            sessions.Apply(Create("SubagentStop", "", "", "x", "s", 3), Start.AddSeconds(7));
            sessions.Apply(Create("SubagentStart", "", "", "x", "s", 4), Start.AddSeconds(9));
            Equal("one that was still here does not come again", 1f, at(9).Agents[0].Coming);
            sessions.Apply(Create("Interrupt", "", "", "", "s", 5), Start.AddSeconds(10));
            Equal("an interrupted session leaves", Leisure.Bye, at(10.1).Leisure);
            Equal("with its agents", true, at(10.9).Leaving > 0.5f && at(10.9).Agents[0].Leaving > 0.5f);
            Equal("and is gone", "", at(11.3).Folder);
            Equal("its clock has stopped", TimeSpan.FromSeconds(10), sessions.List(Start.AddSeconds(60), (app, since) => true)[0].Time);
            Equal("the idle mascot comes after it", 0f, at(11.3).Coming);
            sessions.Apply(Create("SessionEnd", "", "", "", "s", 6), Start.AddSeconds(20));
            Equal("nobody leaves twice", "", at(20.1).Folder);
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 7), Start.AddSeconds(30));
            sessions.Apply(Create("StopFailure", "", "", "", "s", 8), Start.AddSeconds(31));
            Equal("shakes after an error", Mood.Failed, at(50).Mood);
            Equal("then says goodbye", Leisure.Bye, at(52).Leisure);
            Equal("and leaves", true, at(55).IsLetter || at(55).Folder == "");
            sessions.Apply(Create("SubagentStart", "", "", "y", "u", 10), Start.AddSeconds(56));
            sessions.Apply(Create("StopFailure", "", "", "", "u", 11), Start.AddSeconds(57));
            Equal("stays for its agent after an error", Leisure.None, sessions.Visible(Start.AddSeconds(78), 5).Single(status => status.Session == "u").Leisure);
            sessions.Apply(Create("PermissionRequest", "Bash", "", "", "t", 9), Start.AddSeconds(60));
            Equal("one that waits at once comes, too", 0f, sessions.Visible(Start.AddSeconds(60), 5).Single(status => status.Session == "t").Coming);

            Equal("comes from above", true, headAt(Way.Jump, 0, 0, 0).Y < -100);
            Equal("an agent comes from its session", -80f, headAt(Way.Jump, 0, 0, -80).X);
            Equal("and goes back there", -80f, headAt(Way.Jump, 1, 1, -80).X);
            foreach (Way way in Enum.GetValues(typeof(Way)))
            {
                Equal("ends at its place: " + way, new PointF(0, -95), headAt(way, 1, 0, 0));
                for (float part = 0; part <= 1; part += 0.02f)
                {
                    highest = Math.Min(highest, Math.Min(headAt(way, part, 0, 0).Y, headAt(way, 1, part, 0).Y));
                }
            }
            Equal("the picture does not cut its hat", true, highest > -MascotArt.Height);
        }

        // Chooses a new way for every coming and leaving
        // Input: none
        // Output: none
        private static void CheckWays()
        {
            Sessions sessions = new Sessions();
            int all = Enum.GetValues(typeof(Way)).Length - 1;
            List<Way> coming = new List<Way>();
            List<Way> leaving = new List<Way>();
            List<Way> agents = new List<Way>();
            bool isSteady = true;
            DateTime time = Start;
            Status status;

            for (int i = 0; i < 100; i++)
            {
                time = time.AddSeconds(60);
                sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 4 * i + 1), time);
                sessions.Apply(Create("SubagentStart", "", "", "x", "s", 4 * i + 2), time);
                sessions.Apply(Create("SubagentStart", "", "", "y", "s", 4 * i + 3), time);
                status = Current(sessions, time.AddSeconds(0.1));
                coming.Add(status.Way);
                agents.Add(status.Agents[0].Way);
                isSteady &= Current(sessions, time.AddSeconds(1)).Way == status.Way;
                isSteady &= Current(sessions, time.AddSeconds(1)).Agents[0].Way == status.Agents[0].Way;
                sessions.Apply(Create("Interrupt", "", "", "", "s", 4 * i + 4), time.AddSeconds(10));
                status = Current(sessions, time.AddSeconds(10.1));
                leaving.Add(status.Way);
                isSteady &= Current(sessions, time.AddSeconds(11)).Way == status.Way;
            }
            Equal("sessions come in every way", all, coming.Distinct().Count());
            Equal("and leave in every way", all, leaving.Distinct().Count());
            Equal("agents, too", all, agents.Distinct().Count());
            Equal("nobody changes the way on the way", true, isSteady);
            Equal("no way is rare", true, coming.GroupBy(way => way).All(group => group.Count() >= 5));
            Equal("an agent does not copy its session", true, Enumerable.Range(0, 100).Count(i => coming[i] == agents[i]) < 50);
        }

        // Uses only the ways that the user has chosen
        // Input: none
        // Output: none
        private static void CheckChosenWays()
        {
            Sessions sessions = new Sessions();
            Settings settings = new Settings();
            HashSet<Way> used = new HashSet<Way>();

            Equal("all ways at first", 6, settings.ChosenWays.Length);
            settings.Ways.Toggle("Jump");
            settings.Ways.Toggle("Ufo");
            Equal("two are off", "Spin Portal Balloon Smoke", string.Join(" ", settings.ChosenWays));
            Equal("saved", "Spin Portal Balloon Smoke", string.Join(" ", Settings.FromText(settings.ToText()).ChosenWays));
            settings.Ways.Toggle("Jump");
            Equal("on again in its old place", true, settings.ChosenWays[0] == Way.Jump);
            Equal("damaged value", 6, Settings.FromText("Coming and leaving=Jump,Fly").ChosenWays.Length);
            Equal("none", 0, Settings.FromText("Coming and leaving=").ChosenWays.Length);
            sessions.Ways = new[] { Way.Spin, Way.Portal };
            for (int i = 0; i < 40; i++)
            {
                sessions.Apply(Create("UserPromptSubmit", "", "", "", "s" + i, i + 1), Start.AddSeconds(i));
                used.Add(sessions.Visible(Start.AddSeconds(i), 99).Single(status => status.Session == "s" + i).Way);
            }
            Equal("only the chosen ones", "Portal Spin", string.Join(" ", used.Select(way => way.ToString()).OrderBy(name => name)));
            sessions.Ways = new Way[0];
            Equal("no way at all", Way.None, sessions.Visible(Start.AddSeconds(50), 99)[0].Way);
        }

        // Follows the steps of the work, in all tools that list them
        // Input: none
        // Output: none
        private static void CheckSteps()
        {
            Sessions sessions = new Sessions();
            long order = 0;
            Func<string, string, string, string> json = (name, tool, rest) => "{\"hook_event_name\":\"" + name + "\",\"session_id\":\"s\",\"cwd\":\"D:\\\\app\",\"tool_name\":\"" + tool + "\"," + rest + "}";
            Action<string, string, string> send = (name, tool, rest) => sessions.Apply(HookEvent.FromText(HookEvent.FromJson(json(name, tool, rest), ++order).ToText()), Start);
            Action<string> plan = input => send("PostToolUse", "mcp__ccd_turn__update_plan", "\"tool_input\":" + input);
            Func<string> show = () => Current(sessions, Start).StepsDone + "/" + Current(sessions, Start).Steps + " " + Current(sessions, Start).Step;

            send("UserPromptSubmit", "", "\"prompt\":\"x\"");
            Equal("no steps yet", "0/0 ", show());
            send("PreToolUse", "mcp__ccd_turn__update_plan", "\"tool_input\":{\"items\":[{\"content\":\"Look\",\"status\":\"in_progress\"}]}");
            Equal("a call that has not run", "0/0 ", show());
            plan("{\"items\":[{\"content\":\"Look\\tat\\nit\",\"status\":\"in_progress\"},{\"content\":\"Build\",\"status\":\"pending\"},{\"content\":\"Test\",\"status\":\"pending\"},{\"content\":\"Ship\",\"status\":\"pending\"}]}");
            Equal("a new list", "0/4 Look at it", show());
            plan("{\"advance\":true}");
            Equal("the next step", "1/4 Build", show());
            plan("{\"done\":[2,3],\"start\":4}");
            Equal("out of order", "3/4 Ship", show());
            plan("{\"done\":[9],\"start\":0}");
            Equal("unknown steps", "3/4 Ship", show());
            Equal("steps stay off the disk", false, sessions.ToText().Contains("Ship"));
            send("PostToolUse", "mcp__ccd_turn__wrap_up", "\"tool_input\":{\"recap\":\"x\"}");
            Equal("the end checks all off", "4/4 ", show());
            send("UserPromptSubmit", "", "\"prompt\":\"x\"");
            Equal("a finished list goes with the next message", "0/0 ", show());

            send("PostToolUse", "TodoWrite", "\"tool_input\":{\"todos\":[{\"content\":\"One\",\"status\":\"completed\",\"activeForm\":\"Doing one\"},{\"content\":\"Two\",\"status\":\"in_progress\",\"activeForm\":\"Doing two\"}]}");
            Equal("the to-do list", "1/2 Two", show());
            send("UserPromptSubmit", "", "\"prompt\":\"x\"");
            Equal("an open list stays", "1/2 Two", show());
            send("PostToolUse", "TodoWrite", "\"tool_input\":{\"todos\":[]}");
            Equal("an empty list", "0/0 ", show());

            send("PostToolUse", "TaskCreate", "\"tool_input\":{\"subject\":\"First\"},\"tool_response\":{\"task\":{\"id\":\"7\",\"subject\":\"First\"}}");
            send("PostToolUse", "TaskCreate", "\"tool_input\":{\"subject\":\"Second\"},\"tool_response\":{\"task\":{\"id\":\"8\",\"subject\":\"Second\"}}");
            send("PostToolUse", "TaskUpdate", "\"tool_input\":{\"taskId\":\"7\",\"status\":\"completed\"}");
            send("PostToolUse", "TaskUpdate", "\"tool_input\":{\"taskId\":\"8\",\"status\":\"in_progress\"}");
            Equal("the task list", "1/2 Second", show());
            send("PostToolUse", "TaskUpdate", "\"tool_input\":{\"taskId\":\"8\",\"status\":\"deleted\"}");
            Equal("a deleted task", "1/1 ", show());
            send("PostToolUse", "TaskUpdate", "\"tool_input\":{\"taskId\":\"7\"}");
            Equal("a damaged change", "1/1 ", show());
            send("PostToolUse", "TodoWrite", "\"agent_id\":\"x\",\"tool_input\":{\"todos\":[{\"content\":\"A\",\"status\":\"pending\"},{\"content\":\"B\",\"status\":\"pending\"}]}");
            Equal("the list of an agent is its own", "1/1 ", show());
        }

        // Reads how full the memory of a session is from the end of its log
        // Input: none
        // Output: none
        private static void CheckPaperPile()
        {
            Sessions sessions = new Sessions();
            Sessions restarted = new Sessions();
            string file = System.IO.Path.GetTempFileName();
            Func<int, string, string> answer = (tokens, more) => "{\"type\":\"assistant\"," + more + "\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"\\\"usage\\\"\"}],\"usage\":{\"input_tokens\":2,\"cache_read_input_tokens\":" + tokens + ",\"cache_creation_input_tokens\":1000,\"output_tokens\":50}}}\n";
            Func<string, int> read = text =>
            {
                System.IO.File.WriteAllText(file, text);
                return ContextReader.Read(file);
            };
            HookEvent hook = Create("PostToolUse", "Bash", "", "", "s", 1);

            Equal("last answer counts", 51002, read(answer(20000, "") + answer(50000, "") + "{\"type\":\"user\",\"message\":{\"content\":\"hi\"}}\n"));
            Equal("answers of agents do not", 21002, read(answer(20000, "") + answer(50000, "\"isSidechain\":true,")));
            Equal("half a line at the end", 21002, read(answer(20000, "") + "{\"type\":\"assistant\",\"message\":{\"usage\":{"));
            Equal("after a compaction", 9000, read(answer(360000, "") + "{\"type\":\"system\",\"subtype\":\"compact_boundary\",\"compactMetadata\":{\"trigger\":\"auto\",\"preTokens\":361002,\"postTokens\":9000}}\n"));
            Equal("a long log", 21002, read(new string('x', 3000000) + "\n" + answer(20000, "")));
            Equal("nothing to read", 0, read(""));
            System.IO.File.Delete(file);
            Equal("no log", 0, ContextReader.Read(file));

            hook.Context = 185000;
            sessions.Apply(HookEvent.FromText(hook.ToText()), Start);
            Equal("the session knows it", 185000, Current(sessions, Start).Context);
            sessions.Apply(Create("PreToolUse", "Bash", "", "", "s", 2), Start);
            Equal("and keeps it", 185000, Current(sessions, Start).Context);
            restarted.Restore(sessions.ToText(), (program, time) => true);
            Equal("also after a restart", 185000, Current(restarted, Start).Context);
            Equal("half full", 0.5f, new Settings().FillOf(185000));
            Equal("never more than full", 1f, new Settings().FillOf(900000));
            Equal("another size", 1f, Settings.FromText("Paper pile=Full at 170k").FillOf(170000));
            Equal("no paper pile", 0f, Settings.FromText("Paper pile=Off").FillOf(300000));
        }

        // Sees in a command only whether it pushes or tests
        // Input: none
        // Output: none
        private static void CheckCommands()
        {
            Sessions sessions = new Sessions();
            Habits habits = new Habits(new Random(3));
            long order = 0;
            const string pushed = "To https://x.y/z.git\\n   1a2b3c4..5d6e7f8  main -> main";
            Func<string, string, string, string, HookEvent> call = (name, tool, command, output) => HookEvent.FromText(HookEvent.FromJson("{\"hook_event_name\":\"" + name + "\",\"session_id\":\"s\",\"cwd\":\"app\",\"tool_name\":\"" + tool + "\",\"tool_input\":{\"command\":\"" + command + "\"},\"tool_response\":{\"stdout\":\"" + output + "\",\"stderr\":\"\"}}", ++order).ToText());
            Func<string, string> jobOf = command => call("PreToolUse", "Bash", command, "").Job;
            Func<string, string, string> pushOf = (command, output) => call("PostToolUse", "PowerShell", command, output).Job;

            foreach (string command in new[] { "npm test", "cd app && npm run test:unit", "npx vitest run", "python -m pytest -q", "./vendor/bin/pest", "php artisan test", "dotnet test", "CI=1 yarn test", "go test ./...", "cargo test" })
            {
                Equal("tests: " + command, "test", jobOf(command));
            }
            foreach (string command in new[] { "cat test.txt", "git commit -m 'npm test'", "npm install", "echo pytest", "ls tests", "npm run testimonials" })
            {
                Equal("no tests: " + command, "", jobOf(command));
            }
            Equal("a push", "push", pushOf("git push origin main", pushed));
            Equal("a push after a commit", "push", pushOf("cd x && git commit -m a; git -C d push 2>&1 | tail -2", pushed));
            Equal("a new branch", "push", pushOf("git push -u origin a", " * [new branch]      a -> a"));
            Equal("a rejected push", "", pushOf("git push", " ! [rejected]        main -> main (fetch first)"));
            Equal("nothing to push", "", pushOf("git push", "Everything up-to-date"));
            Equal("only a try", "", pushOf("git push --dry-run", pushed));
            Equal("another command", "", pushOf("git fetch", pushed));
            Equal("a push that has not run", "", call("PreToolUse", "Bash", "git push", "").Job);
            Equal("the command itself stays here", false, call("PreToolUse", "Bash", "npm test --secret", "").ToText().Contains("secret"));

            sessions.Apply(call("PreToolUse", "Bash", "npm test", ""), Start);
            Equal("holds a test tube", Pose.Test, habits.Next(Current(sessions, Start), 1, 14));
            sessions.Apply(call("PostToolUse", "Bash", "git push", pushed), Start.AddSeconds(5));
            Equal("waves a flag", Pose.Flag, habits.Next(Current(sessions, Start.AddSeconds(6)), 6, 14));
            Equal("then works on", false, habits.Next(Current(sessions, Start.AddSeconds(12)), 12, 14) == Pose.Flag);
            sessions.Apply(Create("SubagentStart", "", "", "x", "s", ++order), Start.AddSeconds(20));
            HookEvent agentTest = call("PreToolUse", "Bash", "npm test", "");
            agentTest.Agent = "x";
            sessions.Apply(agentTest, Start.AddSeconds(21));
            Equal("an agent tests, too", Work.Test, Current(sessions, Start.AddSeconds(22)).Agents[0].Work);
        }

        // Lets sessions that rest together talk and leave together
        // Input: none
        // Output: none
        private static void CheckChat()
        {
            Sessions sessions = new Sessions();
            List<Status> shown;
            List<Status> later;

            sessions.Apply(Create("Stop", "", "", "", "a", 1), Start);
            sessions.Apply(Create("Stop", "", "", "", "b", 2), Start.AddSeconds(10));
            Equal("waits for company", Leisure.Rest, sessions.Visible(Start.AddSeconds(12), 5)[0].Leisure);
            shown = sessions.Visible(Start.AddSeconds(17), 5);
            Equal("they talk", "Chat Chat", LeisureOf(shown));
            Equal("one at a time", 1, shown.Count(status => status.IsTalking));
            Equal("face to face", "-1 1", string.Join(" ", shown.Select(status => status.Facing)));
            later = sessions.Visible(Start.AddSeconds(19.5), 5);
            Equal("then the other one", true, later[0].IsTalking != shown[0].IsTalking && later.Count(status => status.IsTalking) == 1);
            Equal("no room for the other one", Leisure.Rest, sessions.Visible(Start.AddSeconds(20), 1)[0].Leisure);
            Equal("they leave together", "Bye Bye", LeisureOf(sessions.Visible(Start.AddSeconds(30), 5)));
            Equal("both are gone", "None", LeisureOf(sessions.Visible(Start.AddSeconds(33), 5)));

            sessions.Apply(Create("Stop", "", "", "", "a", 3), Start.AddMinutes(1));
            sessions.Apply(Ask("b", 4), Start.AddMinutes(1));
            sessions.Apply(Create("Stop", "", "", "", "b", 5), Start.AddMinutes(1));
            Equal("a question does not stop the talk", "Chat Chat", LeisureOf(sessions.Visible(Start.AddSeconds(67), 5)));
            Equal("it waves to its friend", "Bye Bye", LeisureOf(sessions.Visible(Start.AddSeconds(80), 5)));
            shown = sessions.Visible(Start.AddSeconds(81.8), 5);
            Equal("only the friend leaves", true, shown[0].Leaving > 0.5 && shown[1].Leaving == 0);
            Equal("the question stays", "Push it?", sessions.Visible(Start.AddSeconds(84), 5).Single(status => !status.IsLetter).Question);

            sessions.Apply(Create("Stop", "", "", "", "a", 6), Start.AddMinutes(2));
            Equal("talks to the one that waits", "Chat Chat", LeisureOf(sessions.Visible(Start.AddSeconds(127), 5)));
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "b", 7), Start.AddSeconds(128));
            Equal("goes on resting alone", "Rest None", LeisureOf(sessions.Visible(Start.AddSeconds(129), 5)));
        }

        // Lets neighbours at work bump fists now and then
        // Input: none
        // Output: none
        private static void CheckFistBump()
        {
            Sessions sessions = new Sessions();
            Habits habits = new Habits(new Random(3));
            string pair;

            sessions.Apply(Create("UserPromptSubmit", "", "", "", "a", 1), Start);
            Equal("nobody to bump with", "Think", PosesOfMinute(sessions, habits));
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "b", 2), Start);
            pair = PosesOfMinute(sessions, habits);
            Equal("both bump at once, and mostly work", "BumpLeft BumpRight,Think Think", pair);
            Equal("not for long", true, Enumerable.Range(0, 60).Count(second => sessions.Visible(Start.AddSeconds(second), 5)[0].Clap != 0) <= 8);
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "c", 3), Start);
            Equal("the middle one takes turns", "BumpLeft BumpRight Think,Think BumpLeft BumpRight,Think Think Think", PosesOfMinute(sessions, habits));
            sessions.Apply(Create("PermissionRequest", "Bash", "", "", "b", 4), Start);
            Equal("does not disturb a question", "Think Wave Think", PosesOfMinute(sessions, habits));
            sessions.Apply(Create("PostToolUse", "Bash", "", "", "b", 5), Start);
            sessions.Apply(Create("SubagentStart", "", "", "x", "b", 6), Start);
            Equal("does not disturb a director", "Think Direct Think", PosesOfMinute(sessions, habits));
            Equal("feet on the ground", 0f, MascotArt.LiftOf(Pose.BumpLeft, 0.35));
        }

        // Turns the row around at the left end of the taskbar
        // Input: none
        // Output: none
        private static void CheckSide()
        {
            Sessions sessions = new Sessions();
            List<Status> shown;

            Equal("right at first", false, Settings.FromText("").IsLeft);
            Equal("left is saved", true, Settings.FromText("Side=Left").IsLeft);
            foreach (string name in new[] { "a", "b", "c" })
            {
                HookEvent hook = Create("Stop", "", "", "", name, 1);

                hook.Folder = name;
                sessions.Apply(hook, Start);
            }
            Equal("oldest first", "a b c", string.Join(" ", sessions.Visible(Start, 5).Select(status => status.Folder)));
            shown = sessions.Visible(Start, 5, true);
            Equal("the other way round", "c b a", string.Join(" ", shown.Select(status => status.Folder)));
            Equal("still clap towards each other", "-1 1 0", string.Join(" ", shown.Select(status => status.Clap)));
        }

        // Shows what the session itself is doing
        // Input: none
        // Output: none
        private static void CheckWork()
        {
            Sessions sessions = new Sessions();
            Habits habits = new Habits(new Random(3));
            Func<double, Pose> poseAt = seconds => habits.Next(Current(sessions, Start.AddSeconds(seconds)), seconds, 14);

            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 1), Start);
            Equal("thinks first", Pose.Think, poseAt(1));
            sessions.Apply(Create("PreToolUse", "Grep", "", "", "s", 2), Start.AddSeconds(2));
            Equal("searches", Pose.Search, poseAt(30));
            sessions.Apply(Create("PostToolUse", "Grep", "", "", "s", 3), Start.AddSeconds(30));
            Equal("for a moment longer", Pose.Search, poseAt(32));
            Equal("then thinks again", Pose.Think, poseAt(34));
            sessions.Apply(Create("PreToolUse", "Edit", "", "", "s", 4), Start.AddSeconds(35));
            Equal("writes", Pose.Write, poseAt(36));
            sessions.Apply(Create("PreToolUse", "Bash", "", "", "s", 5), Start.AddSeconds(37));
            Equal("types a command", Pose.Type, poseAt(38));
            sessions.Apply(Create("PreToolUse", "Read", "", "x", "s", 6), Start.AddSeconds(39));
            sessions.Apply(Create("SubagentStop", "", "", "x", "s", 7), Start.AddSeconds(40));
            Equal("the tool of an agent is its own", Pose.Type, poseAt(41));
            sessions.Apply(Create("Stop", "", "", "", "s", 8), Start.AddSeconds(42));
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 9), Start.AddSeconds(43));
            Equal("a new turn forgets the last tool", Pose.Think, poseAt(44));
        }

        // Reads the hotkey, and finds the session that it opens
        // Input: none
        // Output: none
        private static void CheckHotkey()
        {
            Sessions sessions = new Sessions();
            uint modifiers;
            uint key;

            Equal("a hotkey at first", true, Settings.FromText("").TryGetHotkey(out modifiers, out key));
            Equal("Ctrl+Alt", 3u, modifiers);
            Equal("J", (uint)'J', key);
            Equal("a function key", true, Settings.FromText("Hotkey=Ctrl+Shift+F12").TryGetHotkey(out modifiers, out key));
            Equal("Ctrl+Shift", 6u, modifiers);
            Equal("F12", 0x7Bu, key);
            Equal("no hotkey", false, Settings.FromText("Hotkey=Off").TryGetHotkey(out modifiers, out key));

            sessions.Apply(Named("UserPromptSubmit", "", "busy", 1), Start);
            Equal("nobody waits", null, sessions.NextWaiting(Start, (app, time) => true));
            sessions.Apply(Named("PreToolUse", "mcp__ccd_turn__wrap_up", "next", 2), Start);
            sessions.Apply(Named("Stop", "", "next", 3), Start);
            Equal("a question about the next step", "next", sessions.NextWaiting(Start.AddMinutes(1), (app, time) => true).Folder);
            sessions.Apply(Named("PermissionRequest", "Bash", "late", 4), Start.AddMinutes(3));
            sessions.Apply(Named("PermissionRequest", "Bash", "later", 5), Start.AddMinutes(4));
            Equal("work that stands still comes first", "late", sessions.NextWaiting(Start.AddMinutes(5), (app, time) => true).Folder);
            sessions.Apply(Named("PostToolUse", "Bash", "late", 7), Start.AddMinutes(6));
            Equal("then the next one", "later", sessions.NextWaiting(Start.AddMinutes(6), (app, time) => true).Folder);
            Equal("closed windows do not count", null, sessions.NextWaiting(Start.AddMinutes(6), (app, time) => false));
        }

        // Creates an event of a session whose folder has the same name
        // Input: event name, tool, session, order
        // Output: event
        private static HookEvent Named(string name, string tool, string session, long order)
        {
            HookEvent hook = Create(name, tool, "", "", session, order);

            hook.Folder = session;
            hook.Question = tool.EndsWith("wrap_up") ? "Push it?" : "";
            return hook;
        }

        // Lets the others wave when a session arrives
        // Input: none
        // Output: none
        private static void CheckHello()
        {
            Sessions sessions = new Sessions();
            Habits habits = new Habits(new Random(3));
            Func<double, string> posesAt = seconds => string.Join(" ", sessions.Visible(Start.AddSeconds(seconds), 5).Select(status => habits.Next(status, seconds, 14)));

            sessions.Apply(Create("UserPromptSubmit", "", "", "", "a", 1), Start);
            Equal("nobody to greet", "Think", posesAt(1));
            sessions.Apply(Create("PreToolUse", "Bash", "", "", "a", 2), Start.AddSeconds(9));
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "b", 3), Start.AddSeconds(10));
            Equal("both wave", "Hello Hello", posesAt(11));
            Equal("face to face", "-1 1", string.Join(" ", sessions.Visible(Start.AddSeconds(11), 5).Select(status => status.Facing)));
            Equal("then back to work", "Type Think", posesAt(14));
            sessions.Apply(Create("Stop", "", "", "", "b", 4), Start.AddSeconds(20));
            Equal("rests", "Type Coffee", posesAt(28));
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "b", 5), Start.AddSeconds(29));
            Equal("one that was still here is not new", false, posesAt(30.5).Contains("Hello"));
            sessions.Apply(Create("PermissionRequest", "Bash", "", "", "a", 6), Start.AddSeconds(40));
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "c", 7), Start.AddSeconds(41));
            Equal("one that needs the user goes on waving", "Wave Hello Hello", posesAt(42));
        }

        // Finds the cat under the mouse, and lets it meow
        // Input: none
        // Output: none
        private static void CheckPetting()
        {
            byte[] meow = Chime.CreateMeow(0.2);

            Equal("no cat yet", false, CatArt.IsAt(105, 160, 10, 0));
            Equal("strokes the sitting cat", true, CatArt.IsAt(105, 160, 72, 0));
            Equal("but not the air above", false, CatArt.IsAt(105, 60, 72, 0));
            Equal("nor the mascot", false, CatArt.IsAt(290, 160, 72, 0));
            Equal("finds it on its way in", true, CatArt.IsAt(-200, 160, 61.6, 240));
            Equal("not where it will sit", false, CatArt.IsAt(105, 160, 61.6, 240));
            Equal("a short meow", true, meow.Length > 44 + 0.3 * 88200 && meow.Length < 44 + 88200);
            Equal("that can be heard", true, Enumerable.Range(0, (meow.Length - 44) / 2).Max(i => Math.Abs((int)BitConverter.ToInt16(meow, 44 + i * 2))) > 6000);
        }

        // Lists what the mascots do together within a minute
        // Input: sessions, habits
        // Output: every combination once, in alphabetical order
        private static string PosesOfMinute(Sessions sessions, Habits habits)
        {
            return string.Join(",", Enumerable.Range(0, 60)
                .Select(second => string.Join(" ", sessions.Visible(Start.AddSeconds(second + 5), 5).Select(status => habits.Next(status, second, 14))))
                .Distinct()
                .OrderBy(poses => poses, StringComparer.Ordinal));
        }

        // Creates the next-step question of the desktop app
        // Input: session, order
        // Output: event
        private static HookEvent Ask(string session, long order)
        {
            HookEvent hook = Create("PreToolUse", "mcp__ccd_turn__wrap_up", "", "", session, order);

            hook.Question = "Push it?";
            return hook;
        }

        // Names what the sessions do in their free time
        // Input: statuses
        // Output: text
        private static string LeisureOf(List<Status> shown)
        {
            return string.Join(" ", shown.Where(status => !status.IsLetter).Select(status => status.Leisure));
        }

        // Lets the text jump with the mascot, but never out of the picture
        // Input: none
        // Output: none
        private static void CheckBubbleJump()
        {
            Equal("top of a jump", 30.0, Math.Round(MascotArt.LiftOf(Pose.Jump, 0.275), 1));
            Equal("begging jumps, too", 24.0, Math.Round(MascotArt.LiftOf(Pose.Beg, 0.175), 1));
            Equal("sitting stays down", 0f, MascotArt.LiftOf(Pose.Sit, 0.275));
            Equal("text jumps along", 20, TopOfBubble("Hi!", 0) - TopOfBubble("Hi!", 20));
            Equal("long text stays inside", true, TopOfBubble(new string('x', 200), 30) >= 0);
            Equal("long text keeps its frame", TopOfBubble(new string('x', 200), 0), TopOfBubble(new string('x', 200), 30));
        }

        // Finds the upper edge of a bubble
        // Input: text, height of the jump
        // Output: first row that is not empty
        private static int TopOfBubble(string text, float lift)
        {
            using (Bitmap picture = new Bitmap(400, 180))
            using (Graphics graphics = Graphics.FromImage(picture))
            {
                MascotArt.DrawBubble(graphics, text, 200, 400, lift);
                return Enumerable.Range(0, 180).First(y => picture.GetPixel(200, y).A > 128);
            }
        }

        // Lets the cat come, play, sleep and leave
        // Input: none
        // Output: none
        private static void CheckCat()
        {
            List<CatAct> acts = Enumerable.Range(0, 240).Select(second => CatArt.ActAt(second)).ToList();
            List<CatAct> order = acts.Where((act, i) => i == 0 || acts[i - 1] != act).ToList();

            Equal("a visit", "Away Come Sit Play Sleep Leave Away", string.Join(" ", order));
            Equal("comes again", CatAct.Come, CatArt.ActAt(240 + acts.IndexOf(CatAct.Come)));
            Equal("away for most of the time", true, acts.Count(act => act == CatAct.Away) > 120);
        }

        // Rings when all the work of a session is done
        // Input: none
        // Output: none
        private static void CheckDoneSound()
        {
            Sessions sessions = new Sessions();

            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 1), Start);
            Equal("rings when done", Mood.Done, sessions.Apply(Create("Stop", "", "", "", "s", 2), Start));
            Equal("rings once when done", null, sessions.Apply(Create("Stop", "", "", "", "s", 3), Start));
            Equal("no ring for the end", null, sessions.Apply(Create("SessionEnd", "", "", "", "s", 4), Start));
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 5), Start);
            Equal("no ring for a failure", null, sessions.Apply(Create("StopFailure", "", "", "", "s", 6), Start));
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 7), Start);
            sessions.Apply(Create("PreToolUse", "Read", "", "a", "s", 8), Start);
            Equal("no ring while an agent works", null, sessions.Apply(Create("Stop", "", "", "", "s", 9), Start));
            sessions.Apply(Create("PostToolUse", "SubagentHandback", "", "a", "s", 10), Start);
            sessions.Apply(Create("PreToolUse", "Read", "", "", "s", 11), Start);
            Equal("rings after the agent", Mood.Done, sessions.Apply(Create("Stop", "", "", "", "s", 12), Start));
            foreach (string name in new[] { "Harp", "Bell", "Marimba", "Lullaby" })
            {
                Equal(name + " has a tune for each choice", 4, new[] { "", "Fanfare", "Sparkle", "Gentle" }.Select(cheer => Convert.ToBase64String(Chime.CreateWave(name, 0.2, cheer))).Distinct().Count());
            }
            Equal("cheering can be chosen", "Sparkle Fanfare Gentle Off", string.Join(" ", new Settings().Cheer.Options));
            Equal("cheering starts with the sparkle", "Sparkle", Settings.FromText("Sound=Bell").Cheer.Value);
            Equal("cheering is saved", "Off", Settings.FromText("Cheering sound=Off").Cheer.Value);
        }

        // Celebrates the end of long work only
        // Input: none
        // Output: none
        private static void CheckParty()
        {
            Sessions sessions = new Sessions();
            DateTime end = Start.AddMinutes(10);

            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 1), Start);
            sessions.Apply(Create("PreToolUse", "Bash", "", "", "s", 2), Start.AddMinutes(9));
            Equal("no party at work", false, Current(sessions, end).IsParty);
            sessions.Apply(Create("Stop", "", "", "", "s", 3), end);
            Equal("party after 10 minutes", true, Current(sessions, end).IsParty);
            Equal("a long party", true, Current(sessions, end.AddSeconds(14)).IsParty);
            Equal("the party ends", Mood.Idle, Current(sessions, end.AddSeconds(16)).Mood);
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 4), end.AddMinutes(1));
            sessions.Apply(Create("Stop", "", "", "", "s", 5), end.AddMinutes(10));
            Equal("no party for short work", false, Current(sessions, end.AddMinutes(10)).IsParty);
            Equal("short work is done", Mood.Done, Current(sessions, end.AddMinutes(10)).Mood);
            Equal("short work ends soon", Mood.Idle, Current(sessions, end.AddMinutes(10).AddSeconds(8)).Mood);
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 6), end.AddMinutes(11));
            sessions.Apply(Create("StopFailure", "", "", "", "s", 7), end.AddMinutes(31));
            Equal("no party after a failure", false, Current(sessions, end.AddMinutes(31)).IsParty);
        }

        // Lets the sun and the moon rise, climb and set on an arc, in the colors of the hour
        // Input: none
        // Output: none
        private static void CheckArc()
        {
            Func<double, Sky> at = hour => Sky.At(new DateTime(2026, 7, 10).AddHours(hour), Sky.BySeason, null);
            Func<double, string> place = hour => (int)Math.Round(at(hour).Place.X * 100) + " " + (int)Math.Round(at(hour).Place.Y * 100);

            Equal("sunrise", "0 0", place(6));
            Equal("morning", "15 71", place(9));
            Equal("noon", "50 100", place(12));
            Equal("afternoon", "85 71", place(15));
            Equal("sunset", "100 0", place(17.9999));
            Equal("moonrise", "0 0", place(18));
            Equal("midnight", "50 100", place(24));
            Equal("a color for each hour", 24, Enumerable.Range(0, 24).Select(hour => at(hour).Light).Distinct().Count());
            Equal("red sunrise", true, at(6).Light.G < 130);
            Equal("bright noon", true, at(12).Light.G > 220);
            Equal("red sunset", true, at(17.99).Light.G < 100);
            Equal("orange moonrise", true, at(18).Light.B < 130);
            Equal("silver midnight", true, at(24).Light.B > 240);
            Equal("no jump between two minutes", true, Enumerable.Range(0, 718).All(minute => Math.Abs(at(6 + minute / 60.0).Light.G - at(6 + (minute + 1) / 60.0).Light.G) < 3));
        }

        // Follows the real sunrise and sunset
        // Input: none
        // Output: none
        private static void CheckSun()
        {
            // Hanoi on 28 December 2026: 23:32 to 10:24 UTC
            const string Current = "{\"current\":{\"temperature_2m\":19.1,\"weather_code\":0}";
            WeatherReport hanoi = WeatherReport.FromJson(Current + ",\"daily\":{\"sunrise\":[1798414336],\"sunset\":[1798453443]}}");
            WeatherReport polar = WeatherReport.FromJson(Current + ",\"daily\":{\"sunrise\":[1798416000],\"sunset\":[1798416000]}}");
            DateTime rise = new DateTime(2026, 12, 27, 23, 32, 16, DateTimeKind.Utc).ToLocalTime();
            DateTime set = new DateTime(2026, 12, 28, 10, 24, 3, DateTimeKind.Utc).ToLocalTime();

            Equal("before sunrise", false, Sky.At(rise.AddMinutes(-1), "Hanoi", hanoi).IsDay);
            Equal("after sunrise", true, Sky.At(rise.AddMinutes(1), "Hanoi", hanoi).IsDay);
            Equal("before sunset", true, Sky.At(set.AddMinutes(-1), "Hanoi", hanoi).IsDay);
            Equal("after sunset", false, Sky.At(set.AddMinutes(1), "Hanoi", hanoi).IsDay);
            Equal("sun at noon", 0.5, Math.Round(Sky.At(rise.AddTicks((set - rise).Ticks / 2), "Hanoi", hanoi).Progress, 2));
            Equal("moon at midnight", 0.5, Math.Round(Sky.At(rise.AddTicks((set - rise).Ticks / 2).AddHours(12), "Hanoi", hanoi).Progress, 2));
            Equal("red at sunset", 1.0, Math.Round(Sky.At(set.AddSeconds(-1), "Hanoi", hanoi).Dusk, 2));
            Equal("no red at noon", 0f, Sky.At(rise.AddHours(5), "Hanoi", hanoi).Dusk);
            Equal("no red at night", 0f, Sky.At(set.AddMinutes(5), "Hanoi", hanoi).Dusk);
            Equal("polar night", false, Sky.At(rise.AddHours(5), "Hanoi", polar).IsDay);
            Equal("other modes keep 6:00", false, Sky.At(new DateTime(2026, 12, 28, 5, 59, 0), Sky.BySeason, hanoi).IsDay);
            Equal("asks for the sun", true, WeatherReport.UrlFor("Hanoi").Contains("&daily=sunrise,sunset&forecast_days=1&timeformat=unixtime"));
            foreach (string damaged in new[] { "", ",\"daily\":5", ",\"daily\":{}", ",\"daily\":{\"sunrise\":[],\"sunset\":[]}", ",\"daily\":{\"sunrise\":[null],\"sunset\":[1]}" })
            {
                Equal("weather without the sun " + damaged, true, Sky.At(new DateTime(2026, 12, 28, 6, 0, 0), "Hanoi", WeatherReport.FromJson(Current + damaged + "}")).IsDay);
            }
            Equal("fireflies on summer nights", true, Sky.At(new DateTime(2026, 7, 10, 21, 0, 0), Sky.BySeason, null).HasFireflies);
            Equal("no fireflies by day", false, Sky.At(new DateTime(2026, 7, 10, 9, 0, 0), Sky.BySeason, null).HasFireflies);
            Equal("no fireflies in the rain", false, Sky.At(new DateTime(2026, 7, 10, 21, 0, 0), "Rain", null).HasFireflies);
            Equal("no fireflies in winter", false, Sky.At(new DateTime(2026, 1, 10, 21, 0, 0), Sky.BySeason, null).HasFireflies);
        }

        // Works out when to remind of a break
        // Input: none
        // Output: none
        private static void CheckBreaks()
        {
            BreakTime breaks = new BreakTime();

            Equal("nothing at first", false, WorkFor(breaks, 0, 89));
            Equal("after 90 minutes", true, WorkFor(breaks, 90, 90));
            Equal("shows the time", TimeSpan.FromMinutes(90), breaks.Worked);
            Equal("not all the time", false, WorkFor(breaks, 91, 104));
            Equal("again after 15 minutes", true, WorkFor(breaks, 105, 105));
            breaks.Update(Start.AddMinutes(106), TimeSpan.FromMinutes(4));
            Equal("a short pause is no break", true, WorkFor(breaks, 107, 120));
            breaks.Update(Start.AddMinutes(121), TimeSpan.FromMinutes(5));
            Equal("starts again after a break", false, WorkFor(breaks, 122, 210));
            Equal("90 minutes after the break", true, WorkFor(breaks, 211, 211));
            Equal("a PC that slept was a break", false, WorkFor(breaks, 226, 300));
            Equal("can be switched off", true, new Settings().Break.Options.Contains(Settings.NoBreak));
        }

        // Lets the user work without a pause
        // Input: break time, first and last minute
        // Output: true when the last minute brings a reminder
        private static bool WorkFor(BreakTime breaks, int first, int last)
        {
            for (int minute = first; minute <= last; minute++)
            {
                breaks.Update(Start.AddMinutes(minute), TimeSpan.Zero);
            }
            return breaks.IsDue;
        }

        // Rain leaves a quarter of the sun to be seen, all day long
        // Input: none
        // Output: none
        private static void CheckCloudOverSun()
        {
            for (int hour = 7; hour < 18; hour++)
            {
                float visible = (float)CountSun(Weather.Rain, hour, hour * 7) / CountSun(Weather.Clear, hour, hour * 7);

                Equal("a quarter of the sun at " + hour + " (" + visible + ")", true, visible > 0.17f && visible < 0.33f);
            }
        }

        // Counts the pixels of the sun that can be seen
        // Input: weather, hour, time in seconds
        // Output: number of pixels
        private static int CountSun(Weather weather, int hour, double time)
        {
            int count = 0;
            Sky sky = new Sky { Time = new DateTime(2026, 7, 1, hour, 0, 0), Weather = weather, Season = Season.Summer };

            using (Bitmap picture = new Bitmap(400, 130))
            using (Graphics graphics = Graphics.FromImage(picture))
            {
                SkyArt.Draw(graphics, 400, 270, sky, time);
                for (int i = 0; i < 400 * 130; i++)
                {
                    count += picture.GetPixel(i % 400, i / 400).ToArgb() == sky.Light.ToArgb() ? 1 : 0;
                }
            }
            return count;
        }

        // Works out season, holiday and weather
        // Input: none
        // Output: none
        private static void CheckSky()
        {
            WeatherReport report = WeatherReport.FromJson("{\"current\":{\"temperature_2m\":23.6,\"weather_code\":63}}");

            Equal("a calm winter", Weather.Clear, Sky.At(new DateTime(2026, 1, 10, 9, 0, 0), Sky.BySeason, null).Weather);
            Equal("scarf in winter", Gear.Scarf, Sky.At(new DateTime(2026, 1, 10, 9, 0, 0), Sky.BySeason, null).Gear);
            Equal("no scarf in a warm winter", Gear.Shades, Sky.At(new DateTime(2026, 1, 10, 9, 0, 0), "Hanoi", new WeatherReport { Weather = Weather.Clear, Temperature = 25 }).Gear);
            Equal("ice in winter", true, Sky.At(new DateTime(2026, 1, 10), Sky.BySeason, null).IsIcy);
            Equal("no ice in a warm winter", false, Sky.At(new DateTime(2026, 1, 10), "Hanoi", new WeatherReport { Temperature = 25 }).IsIcy);
            Equal("no ice in summer", false, Sky.At(new DateTime(2026, 7, 10), Sky.BySeason, null).IsIcy);
            Equal("birds in summer", true, Sky.At(new DateTime(2026, 7, 10, 9, 0, 0), Sky.BySeason, null).HasBirds);
            Equal("birds sleep at night", false, Sky.At(new DateTime(2026, 7, 10, 21, 0, 0), Sky.BySeason, null).HasBirds);
            Equal("birds stay away from rain", false, Sky.At(new DateTime(2026, 7, 10, 9, 0, 0), "Rain", null).HasBirds);
            Equal("no birds in autumn", false, Sky.At(new DateTime(2026, 10, 10, 9, 0, 0), Sky.BySeason, null).HasBirds);
            Equal("summer sun", Weather.Clear, Sky.At(new DateTime(2026, 7, 10, 9, 0, 0), Sky.BySeason, null).Weather);
            Equal("spring", Season.Spring, Sky.At(new DateTime(2026, 3, 1), Sky.BySeason, null).Season);
            Equal("autumn", Season.Autumn, Sky.At(new DateTime(2026, 11, 30), Sky.BySeason, null).Season);
            Equal("always rain", Weather.Rain, Sky.At(new DateTime(2026, 7, 10), "Rain", null).Weather);
            Equal("a city without news", Weather.Clear, Sky.At(new DateTime(2026, 1, 10), "Hanoi", null).Weather);
            Equal("a city with news", Weather.Rain, Sky.At(new DateTime(2026, 1, 10), "Hanoi", report).Weather);
            Equal("temperature", 24, report.Temperature);
            Equal("day", true, Sky.At(new DateTime(2026, 7, 10, 6, 0, 0), Sky.BySeason, null).IsDay);
            Equal("night", false, Sky.At(new DateTime(2026, 7, 10, 18, 0, 0), Sky.BySeason, null).IsDay);
            Equal("codes", "Clear Cloudy Fog Rain Snow Rain Snow Storm", string.Join(" ", new[] { 1, 3, 48, 55, 75, 82, 86, 99 }.Select(WeatherReport.WeatherOf)));
            foreach (string damaged in new[] { "", "[]", "{}", "{\"current\":5}", "{\"current\":{\"weather_code\":\"x\"}}" })
            {
                Equal("damaged report " + damaged, null, WeatherReport.FromJson(damaged));
            }
            Equal("Christmas", Holiday.Christmas, Sky.HolidayOn(new DateTime(2026, 12, 24)));
            Equal("New Year's Eve", Holiday.NewYear, Sky.HolidayOn(new DateTime(2026, 12, 31)));
            Equal("Tet 2027", Holiday.Tet, Sky.HolidayOn(new DateTime(2027, 2, 6)));
            Equal("days before Tet", Holiday.Tet, Sky.HolidayOn(new DateTime(2027, 2, 3)));
            Equal("Tet after a leap month", Holiday.Tet, Sky.HolidayOn(new DateTime(2026, 2, 17)));
            Equal("Tet is over", Holiday.None, Sky.HolidayOn(new DateTime(2027, 2, 12)));
            Equal("mid-autumn", Holiday.MidAutumn, Sky.HolidayOn(new DateTime(2026, 9, 25)));
            Equal("national day", Holiday.National, Sky.HolidayOn(new DateTime(2026, 9, 2)));
            Equal("Halloween", Holiday.Halloween, Sky.HolidayOn(new DateTime(2026, 10, 31)));
            Equal("Valentine", Holiday.Valentine, Sky.HolidayOn(new DateTime(2027, 2, 14)));
            Equal("ordinary day", Holiday.None, Sky.HolidayOn(new DateTime(2026, 6, 10)));
            Equal("every city has a place", true, new Settings().Weather.Options.All(option => Sky.IsFixed(option) || option == Sky.Auto || WeatherReport.UrlFor(option) != ""));
            Equal("auto can be chosen", true, new Settings().Weather.Options.Contains(Sky.Auto));
            Equal("auto asks the service", false, Sky.IsFixed(Sky.Auto));
            Equal("auto with news", Weather.Rain, Sky.At(new DateTime(2026, 1, 10), Sky.Auto, report).Weather);
            Equal("auto sends only a rough place", true, WeatherReport.UrlFor(12.3456, -98.7654).Contains("?latitude=12.3&longitude=-98.8&"));
        }

        // Works out until when the focus mode lasts
        // Input: none
        // Output: none
        private static void CheckFocus()
        {
            DateTime day = new DateTime(2026, 3, 2, 14, 10, 0);

            Equal("30 minutes", day.AddMinutes(30), FocusTime.EndOf(0, day));
            Equal("1 hour", day.AddHours(1), FocusTime.EndOf(1, day));
            Equal("until the evening", day.Date.AddHours(18), FocusTime.EndOf(2, day));
            Equal("until midnight", day.Date.AddDays(1), FocusTime.EndOf(2, day.Date.AddHours(18)));
            Equal("names by day", "30 minutes|1 hour|Until 18:00", string.Join("|", FocusTime.Options(day)));
            Equal("name in the evening", "Until midnight", FocusTime.Options(day.Date.AddHours(20))[2]);
            Equal("saved end", day, FocusTime.FromText(FocusTime.ToText(day)));
            Equal("damaged end", DateTime.MinValue, FocusTime.FromText("soon"));
            Equal("meeting names", "30 minutes|1 hour|2 hours", string.Join("|", FocusTime.MeetingOptions));
            Equal("meeting ends", "30|60|120", string.Join("|", FocusTime.MeetingOptions.Select((name, i) => (FocusTime.MeetingEndOf(i, day) - day).TotalMinutes)));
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
            Equal("finished one stays for a rest", 3, sessions.Visible(Start.AddSeconds(10), 5).Count);
            Equal("finished one leaves", 2, sessions.Visible(Start.AddSeconds(30), 5).Count(status => !status.IsLetter));
            Equal("crowd keeps the important ones", Mood.Done, sessions.Visible(Start, 2)[0].Mood);
            Equal("one rests when all are gone", 1, sessions.Visible(Start.AddHours(13), 5).Count);
        }

        // Reads hook input and carries it between the two processes
        // Input: none
        // Output: none
        private static void CheckMessage()
        {
            HookEvent read = HookEvent.FromJson("{\"session_id\":\"s1\",\"cwd\":\"D:\\\\work\\\\b\u1ec3 c\u00e1\",\"hook_event_name\":\"PreToolUse\",\"tool_name\":\"Bash\",\"agent_type\":\"Plan\",\"tool_input\":{\"command\":\"a\\tb\"}}", 7);
            HookEvent carried;

            read.App = 1234;
            carried = HookEvent.FromText(read.ToText());
            Equal("app", 1234, carried.App);
            Equal("agent type", "Plan", carried.AgentType);
            Equal("event", "PreToolUse", carried.Name);
            Equal("session", "s1", carried.Session);
            Equal("tool", "Bash", carried.Tool);
            Equal("folder name", "b\u1ec3 c\u00e1", carried.Folder);
            Equal("whole path", "D:\\work\\b\u1ec3 c\u00e1", carried.Path);
            Equal("order", 7L, carried.Order);
            Equal("no agent", "", carried.Agent);
            Equal("not JSON", null, HookEvent.FromJson("nonsense", 1));
            Equal("not an object", null, HookEvent.FromJson("[1]", 1));
            Equal("damaged text", null, HookEvent.FromText("x\ty"));
        }

        // Rests in many ways when nothing happens and wakes when touched
        // Input: none
        // Output: none
        private static void CheckHabits()
        {
            Pose[] rests = { Pose.Coffee, Pose.Beach, Pose.Music, Pose.Fish };
            Habits habits = new Habits(new Random(3));
            Status idle = new Status();
            List<Pose> seen = new List<Pose>();
            Pose pose;

            Equal("starts sitting", Pose.Sit, habits.Next(idle, 0, 14));
            for (double t = 0; t < 1800; t += 0.5)
            {
                pose = habits.Next(idle, t, 14);
                if (rests.Contains(pose) && (seen.Count == 0 || seen.Last() != pose))
                {
                    seen.Add(pose);
                }
            }
            Equal("rests in every way", rests.Length, seen.Distinct().Count());
            Equal("does not hurry", true, seen.Count <= 1800 / 60);
            Equal("does not rest too long", true, seen.Count >= 1800 / 110);
            Equal("rests at the end", true, rests.Contains(habits.Next(idle, 1800, 14)) || habits.Next(idle, 1805, 14) != Pose.Sit);
            habits.Next(idle, 1900, 14);
            while (!rests.Contains(habits.Next(idle, 1905, 14)))
            {
                habits = new Habits(new Random(4));
                habits.Next(idle, 1890, 14);
            }
            habits.Touch(1906);
            Equal("wakes with a stretch", Pose.Stretch, habits.Next(idle, 1906.1, 14));
            Equal("types", Pose.Type, habits.Next(new Status { Mood = Mood.Working }, 2000, 14));
            Equal("waves", Pose.Wave, habits.Next(new Status { Mood = Mood.Waiting }, 2001, 14));
            Equal("jumps", Pose.Jump, habits.Next(new Status { Mood = Mood.Done }, 2002, 14));
            Equal("shakes", Pose.Shake, habits.Next(new Status { Mood = Mood.Failed }, 2003, 14));
            Equal("sits a moment after work", Pose.Sit, habits.Next(idle, 2004, 14));
        }

        // Directs its agents while they work
        // Input: none
        // Output: none
        private static void CheckDirecting()
        {
            Habits habits = new Habits(new Random(3));
            List<AgentStatus> working = new List<AgentStatus> { new AgentStatus { Work = Work.Type } };
            List<AgentStatus> leaving = new List<AgentStatus> { new AgentStatus { Work = Work.Rest } };

            Equal("directs while it works", Pose.Direct, habits.Next(new Status { Mood = Mood.Working, Agents = working }, 1, 14));
            Equal("directs after its own answer", Pose.Direct, habits.Next(new Status { Agents = working }, 500, 14));
            Equal("a question comes first", Pose.Wave, habits.Next(new Status { Mood = Mood.Waiting, Agents = working }, 501, 14));
            Equal("waits for the goodbyes", Pose.Sit, habits.Next(new Status { Agents = leaving }, 900, 14));
            Equal("types when agents have left", Pose.Type, habits.Next(new Status { Mood = Mood.Working, Agents = leaving }, 901, 14));
        }

        // Rests as the time of day suggests, and keeps Santa for December
        // Input: none
        // Output: none
        private static void CheckTimeOfDay()
        {
            Equal("first coffee", Pose.Coffee, RestsAt(7)[0]);
            Equal("no sleep in the morning", false, RestsAt(9).Contains(Pose.Sleep));
            Equal("beach by day", true, RestsAt(14).Contains(Pose.Beach));
            Equal("no beach in the evening", false, RestsAt(20).Contains(Pose.Beach));
            Equal("sleeps at night", "Sleep", string.Join(" ", RestsAt(23).Distinct()));
            Equal("sleeps after midnight", "Sleep", string.Join(" ", RestsAt(3).Distinct()));
            Equal("Santa in December", 2, MascotArt.HatFor(2, new DateTime(2026, 12, 5)));
            Equal("no Santa in June", false, MascotArt.HatFor(2, new DateTime(2026, 6, 5)) == 2);
            Equal("hats still differ in June", Sessions.SessionLooks, Enumerable.Range(0, Sessions.SessionLooks).Select(look => MascotArt.HatFor(look, new DateTime(2026, 6, 5))).Distinct().Count());
            Equal("no hat stays no hat", -1, MascotArt.HatFor(-1, new DateTime(2026, 6, 5)));
        }

        // Lists the rests of half an hour
        // Input: hour of the day
        // Output: rests in order
        private static List<Pose> RestsAt(int hour)
        {
            Habits habits = new Habits(new Random(5));
            Status idle = new Status();
            List<Pose> poses = new List<Pose>();

            for (double t = 0; t < 1800; t += 1)
            {
                poses.Add(habits.Next(idle, t, hour));
            }
            return poses.Where(pose => pose != Pose.Sit && pose != Pose.Stretch && pose != Pose.Scuttle).ToList();
        }

        // Measures the time of a turn and of each agent
        // Input: none
        // Output: none
        private static void CheckClock()
        {
            Sessions sessions = new Sessions();

            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 1), Start);
            sessions.Apply(Create("SubagentStart", "", "", "a", "s", 2), Start.AddSeconds(60));
            Equal("turn", "2m 05s", MascotArt.Describe(Current(sessions, Start.AddSeconds(125)).Time));
            Equal("agent", "1m 05s", MascotArt.Describe(Current(sessions, Start.AddSeconds(125)).Agents[0].Time));
            Equal("agent name", "Explore", Current(sessions, Start.AddSeconds(125)).Agents[0].Name);
            sessions.Apply(Create("Stop", "", "", "", "s", 3), Start.AddSeconds(130));
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 4), Start.AddSeconds(140));
            Equal("news of an agent is the same turn", 150.0, Current(sessions, Start.AddSeconds(150)).Time.TotalSeconds);
            sessions.Apply(Create("SubagentStop", "", "", "a", "s", 5), Start.AddSeconds(160));
            Equal("agent time stops", 100.0, Current(sessions, Start.AddSeconds(165)).Agents[0].Time.TotalSeconds);
            sessions.Apply(Create("Stop", "", "", "", "s", 6), Start.AddSeconds(170));
            Equal("turn time stops", 170.0, Current(sessions, Start.AddSeconds(174)).Time.TotalSeconds);
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 7), Start.AddSeconds(174));
            Equal("a new turn", 6.0, Current(sessions, Start.AddSeconds(180)).Time.TotalSeconds);
            sessions.Apply(Create("SubagentStart", "", "", "b", "s", 8), Start.AddSeconds(200));
            sessions.Apply(Create("Stop", "", "", "", "s", 9), Start.AddSeconds(210));
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 10), Start.AddHours(2));
            Equal("a new turn after an agent vanished", 0.0, Current(sessions, Start.AddHours(2)).Time.TotalSeconds);
            Equal("seconds", "9s", MascotArt.Describe(TimeSpan.FromSeconds(9.7)));
            Equal("hours", "2h 03m", MascotArt.Describe(TimeSpan.FromMinutes(123.5)));
            Equal("app of the session", 77, Current(sessions, Start.AddSeconds(180)).App);
        }

        // Begs when Claude has waited for two minutes, and rings once for each wait
        // Input: none
        // Output: none
        private static void CheckLongWait()
        {
            Sessions sessions = new Sessions();
            Habits habits = new Habits(new Random(3));

            Equal("no ring for work", null, sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 1), Start));
            Equal("rings for a question", Mood.Waiting, sessions.Apply(Create("PermissionRequest", "Bash", "", "", "s", 2), Start));
            Equal("rings once", null, sessions.Apply(Create("Notification", "", "permission_prompt", "", "s", 3), Start.AddSeconds(100)));
            Equal("waves at first", Pose.Wave, habits.Next(Current(sessions, Start.AddSeconds(119)), 1, 14));
            Equal("begs after two minutes", Pose.Beg, habits.Next(Current(sessions, Start.AddSeconds(121)), 2, 14));
            sessions.Apply(Create("PostToolUse", "Bash", "", "", "s", 4), Start.AddSeconds(130));
            Equal("works after the answer", Pose.Think, habits.Next(Current(sessions, Start.AddSeconds(130)), 3, 14));
            Equal("rings again", Mood.Waiting, sessions.Apply(Create("PermissionRequest", "Bash", "", "", "s", 5), Start.AddSeconds(140)));
            Equal("a new wait starts calm", Pose.Wave, habits.Next(Current(sessions, Start.AddSeconds(150)), 4, 14));
        }

        // Scratches its head when one command runs for more than ten minutes
        // Input: none
        // Output: none
        private static void CheckStuck()
        {
            Sessions sessions = new Sessions();
            Habits habits = new Habits(new Random(3));

            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 1), Start);
            Equal("thinking is not stuck", false, Current(sessions, Start.AddMinutes(11)).IsStuck);
            sessions.Apply(Create("PreToolUse", "Bash", "", "", "s", 2), Start);
            sessions.Apply(Create("PreToolUse", "Read", "", "", "s", 3), Start);
            sessions.Apply(Create("PostToolUse", "Read", "", "", "s", 4), Start);
            Equal("not yet", false, Current(sessions, Start.AddMinutes(9)).IsStuck);
            Equal("stuck", true, Current(sessions, Start.AddMinutes(11)).IsStuck);
            Equal("scratches", Pose.Scratch, habits.Next(Current(sessions, Start.AddMinutes(11)), 1, 14));
            sessions.Apply(Create("PostToolUse", "Bash", "", "", "s", 5), Start.AddMinutes(12));
            Equal("goes on", false, Current(sessions, Start.AddMinutes(23)).IsStuck);

            sessions.Apply(Create("PreToolUse", "Agent", "", "", "s", 6), Start.AddMinutes(24));
            sessions.Apply(Create("PreToolUse", "Bash", "", "a", "s", 7), Start.AddMinutes(30));
            Equal("a busy agent is not stuck", false, Current(sessions, Start.AddMinutes(36)).IsStuck);
            Equal("an agent is stuck", true, Current(sessions, Start.AddMinutes(41)).IsStuck);
            sessions.Apply(Create("PostToolUse", "Bash", "", "a", "s", 8), Start.AddMinutes(42));
            Equal("the agent goes on", false, Current(sessions, Start.AddMinutes(43)).IsStuck);
            sessions.Apply(Create("Stop", "", "", "", "s", 9), Start.AddMinutes(44));
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 10), Start.AddMinutes(45));
            Equal("a new turn forgets old commands", false, Current(sessions, Start.AddMinutes(57)).IsStuck);
        }

        // Neighbours that finish together clap hands
        // Input: none
        // Output: none
        private static void CheckHighFive()
        {
            Sessions sessions = new Sessions();
            Habits habits = new Habits(new Random(3));
            List<Status> shown;

            foreach (string name in new[] { "a", "b", "c" })
            {
                sessions.Apply(Create("Stop", "", "", "", name, 1), Start);
            }
            shown = sessions.Visible(Start, 5);
            // The first one stands on the right.
            Equal("right one", Pose.ClapLeft, habits.Next(shown[0], 1, 14));
            Equal("left one", Pose.ClapRight, habits.Next(shown[1], 1, 14));
            Equal("nobody left for the third", Pose.Jump, habits.Next(shown[2], 1, 14));
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "b", 2), Start);
            shown = sessions.Visible(Start, 5);
            Equal("too far apart", Pose.Jump, habits.Next(shown[0], 2, 14));
            sessions.Apply(Create("Stop", "", "", "", "b", 3), Start);
            sessions.Apply(Create("SubagentStart", "", "", "x", "b", 4), Start);
            shown = sessions.Visible(Start, 5);
            Equal("an agent stands between", Pose.Jump, habits.Next(shown[0], 3, 14));
            Equal("other neighbour is free", 1, shown[2].Clap);
        }

        // Adds up the turns and times of one day
        // Input: none
        // Output: none
        private static void CheckDay()
        {
            DateTime noon = new DateTime(2026, 3, 2, 12, 0, 0, DateTimeKind.Local).ToUniversalTime();
            Sessions sessions = new Sessions();
            Day read;

            sessions.Apply(Create("UserPromptSubmit", "", "", "", "s", 1), noon);
            sessions.Apply(Create("PermissionRequest", "Bash", "", "", "s", 2), noon.AddMinutes(10));
            sessions.Apply(Create("PostToolUse", "Bash", "", "", "s", 3), noon.AddMinutes(13));
            sessions.Apply(Create("Stop", "", "", "", "s", 4), noon.AddMinutes(15));
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "t", 5), noon.AddMinutes(20));
            sessions.Visible(noon.AddMinutes(21), 5);
            Equal("turns", 2, sessions.Today.Turns);
            Equal("worked", 13.0, sessions.Today.Worked.TotalMinutes);
            Equal("waited", 3.0, sessions.Today.Waited.TotalMinutes);
            Equal("summary", "Today: 2 turns, worked 13m 00s, waited for you 3m 00s", sessions.Today.Describe());
            read = Day.FromText(sessions.Today.ToText());
            Equal("saved day", sessions.Today.Describe(), read.Describe());
            Equal("saved date", sessions.Today.Date, read.Date);
            Equal("damaged file", 0, Day.FromText("x y").Turns);
            sessions.Apply(Create("UserPromptSubmit", "", "", "", "t", 6), noon.AddHours(12).AddMinutes(-5));
            sessions.Visible(noon.AddHours(12).AddMinutes(4), 5);
            Equal("new day has no turns", 0, sessions.Today.Turns);
            Equal("new day counts from midnight", 4.0, sessions.Today.Worked.TotalMinutes);
        }

        // Saves the choices of the user and ignores damaged ones
        // Input: none
        // Output: none
        private static void CheckSettings()
        {
            Settings settings = new Settings();
            Settings read;

            Equal("default size", 1f, settings.Scale);
            Equal("default rest", Pose.Sit, settings.RestPose);
            Equal("default sound", "Harp", settings.Sound.Value);
            settings.Size.Value = "150%";
            settings.Sound.Value = "Marimba";
            settings.Rest.Value = "Fishing";
            read = Settings.FromText(settings.ToText());
            Equal("saved size", 1.5f, read.Scale);
            Equal("saved sound", "Marimba", read.Sound.Value);
            Equal("saved rest", Pose.Fish, read.RestPose);
            read = Settings.FromText("Size=9000%\r\nnonsense\r\nSound=Off");
            Equal("unknown size", 1f, read.Scale);
            Equal("good line after damaged ones", "Off", read.Sound.Value);
            Equal("no file", 1f, Settings.FromText("").Scale);
        }

        // Keeps to the rest that the user has chosen
        // Input: none
        // Output: none
        private static void CheckFavouriteRest()
        {
            Habits habits = new Habits(new Random(5)) { Favourite = Pose.Fish };
            List<Pose> poses = Enumerable.Range(0, 900).Select(t => habits.Next(new Status(), t, 23)).ToList();

            Equal("fishes even at night", true, poses.Contains(Pose.Fish));
            Equal("rests in no other way", false, poses.Any(pose => pose == Pose.Sleep || pose == Pose.Music || pose == Pose.Beach || pose == Pose.Coffee));
        }

        // Checks that every sound is a gentle WAV file without clicks
        // Input: none
        // Output: none
        private static void CheckSounds()
        {
            foreach (string sound in new Settings().Sound.Options.Where(option => option != "Off").SelectMany(option => new[] { option + " ", option + " Fanfare", option + " Sparkle", option + " Gentle" }))
            {
                byte[] wave = Chime.CreateWave(sound.Split(' ')[0], 0.2, sound.Split(' ')[1]);
                List<int> samples = Enumerable.Range(0, (wave.Length - 44) / 2).Select(i => (int)BitConverter.ToInt16(wave, 44 + i * 2)).ToList();

                Equal(sound + " size", wave.Length - 8, BitConverter.ToInt32(wave, 4));
                Equal(sound + " can be heard", true, samples.Max(sample => Math.Abs(sample)) > 0.19 * short.MaxValue);
                Equal(sound + " is not louder than asked", true, samples.Max(sample => Math.Abs(sample)) <= 0.2 * short.MaxValue + 1);
                Equal(sound + " starts softly", true, Math.Abs(samples[0]) < 50);
                Equal(sound + " fades out", true, samples.Skip(samples.Count - 20).All(sample => Math.Abs(sample) < 50));
                Equal(sound + " is short", true, samples.Count < 2.5 * 44100);
            }
        }

        // Draws every pose at two moments
        // Input: path of the PNG file
        // Output: none
        private static void DrawSheet(string path)
        {
            Pose[] poses = (Pose[])Enum.GetValues(typeof(Pose));

            using (Bitmap sheet = new Bitmap(poses.Length * 2 * MascotArt.Width + 300, 5 * MascotArt.Height + 2 * SkySheetHeight))
            using (Graphics graphics = Graphics.FromImage(sheet))
            {
                graphics.Clear(Color.SteelBlue);
                for (int i = 0; i < poses.Length * 2; i++)
                {
                    graphics.ResetTransform();
                    graphics.TranslateTransform((i / 2 * 2 + 1) * MascotArt.Width, i % 2 * MascotArt.Height);
                    MascotArt.Draw(graphics, poses[i / 2], i % 2 == 0 ? 1.2 : 1.45, new PointF(-1, -0.5f), poses[i / 2] <= Pose.Shake || poses[i / 2] == Pose.Direct || poses[i / 2] >= Pose.Beg ? i % 6 - 1 : -1);
                }
                graphics.ResetTransform();
                graphics.TranslateTransform(poses.Length * 2 * MascotArt.Width, 0);
                MascotArt.DrawAgents(graphics, Enumerable.Range(0, 6).Select(i => new AgentStatus { Look = i, Work = (Work)i }).ToList(), 1.2);
                graphics.TranslateTransform(0, MascotArt.Height);
                MascotArt.DrawAgents(graphics, Enumerable.Range(3, 3).Select(i => new AgentStatus { Look = i, Work = (Work)i }).ToList(), 1.7);
                for (int i = 0; i < 20; i++)
                {
                    graphics.ResetTransform();
                    graphics.TranslateTransform(i * MascotArt.Width, 2 * MascotArt.Height);
                    MascotArt.Draw(graphics, Pose.Sit, 1.2, PointF.Empty, MascotArt.HatFor(i % 10, new DateTime(2026, i < 10 ? 12 : 6, 1)));
                }
                DrawSkies(graphics);
                for (int i = 0; i < 6; i++)
                {
                    graphics.ResetTransform();
                    graphics.TranslateTransform(i * 420, 4 * MascotArt.Height + 2 * SkySheetHeight);
                    CatArt.Draw(graphics, new[] { 64, 72, 82.4, 86.3, 100, 125 }[i], (Season)(i % 4));
                    graphics.TranslateTransform(280, 0);
                    MascotArt.Draw(graphics, i == 4 ? Pose.Fish : Pose.Sit, 1.2, PointF.Empty, -1);
                    MascotArt.DrawQuestionMark(graphics, 1.2);
                    MascotArt.DrawChat(graphics, i * 0.3);
                }
                graphics.ResetTransform();
                graphics.TranslateTransform(sheet.Width - 200, 3 * MascotArt.Height + 2 * SkySheetHeight);
                MascotArt.Draw(graphics, Pose.Jump, 1.2, PointF.Empty, 1);
                MascotArt.DrawConfetti(graphics, 1.2);
                for (int i = 0; i < poses.Length; i++)
                {
                    graphics.ResetTransform();
                    graphics.TranslateTransform((i * 2 + 1) * MascotArt.Width, 3 * MascotArt.Height + 2 * SkySheetHeight);
                    MascotArt.Draw(graphics, poses[i], 1.2, new PointF(-1, 0), i % 5, i % 3 == 2 ? Gear.Shades | Gear.Scarf : Gear.Umbrella | Gear.Scarf);
                }
                sheet.Save(path, ImageFormat.Png);
            }
        }

        // Draws every weather and every holiday below the poses
        // Input: graphics of the sheet
        // Output: none
        private static void DrawSkies(Graphics graphics)
        {
            Weather[] weathers = (Weather[])Enum.GetValues(typeof(Weather));
            Holiday[] holidays = (Holiday[])Enum.GetValues(typeof(Holiday));

            for (int i = 0; i < 16; i++)
            {
                bool isWeather = i < 8;
                Sky sky = new Sky
                {
                    Time = i == 0 ? new DateTime(2026, 1, 1, 17, 40, 0) : new DateTime(2026, 1, 1, i % 2 == 0 ? 9 : 21, 0, 0),
                    Season = i == 6 ? Season.Spring : i == 7 ? Season.Autumn : i == 8 ? Season.Winter : Season.Summer,
                    Weather = isWeather && i < weathers.Length ? weathers[i] : Weather.Clear,
                    Holiday = isWeather ? Holiday.None : holidays[i - 8],
                };

                graphics.ResetTransform();
                graphics.TranslateTransform(i % 8 * 420, 3 * MascotArt.Height + i / 8 * SkySheetHeight + SkyArt.Height);
                MascotArt.Draw(graphics, Pose.Sit, 1.2, PointF.Empty, 1, sky.Gear);
                graphics.TranslateTransform(0, -SkyArt.Height);
                SkyArt.Draw(graphics, 400, SkySheetHeight, sky, 8.2);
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
            return new HookEvent { Name = name, Tool = tool, Note = note, Agent = agent, Session = session, Order = eventOrder, Folder = "app", AgentType = "Explore", App = 77 };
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
