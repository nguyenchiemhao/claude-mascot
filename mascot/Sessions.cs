using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;

namespace ClaudeMascot
{
    // What a Claude session is doing; a higher value matters more to the user.
    // Done and Failed only last seconds, so they may cover a working session.
    internal enum Mood
    {
        Idle,
        Working,
        Done,
        Failed,
        Waiting,
    }

    // What an agent or a session is busy with
    internal enum Work
    {
        Think,
        Search,
        Type,
        Write,
        Rest,
        Bye,
        Test,
        Watch,
    }

    // How a mascot comes to its place or leaves it
    internal enum Way
    {
        None,
        Jump,
        Spin,
        Portal,
        Balloon,
        Smoke,
        Ufo,
    }

    // What the taskbar shows for one agent
    internal class AgentStatus
    {
        public int Look;
        public Work Work;

        // How it comes or leaves, and which part of that is done, 0 to 1
        public Way Way;
        public float Coming = 1;
        public float Leaving = 0;
        public string Name = "";
        public TimeSpan Time = TimeSpan.Zero;

        // True when the agent has finished and is about to leave
        public bool IsDone
        {
            get { return Work == Work.Rest || Work == Work.Bye; }
        }
    }

    // What a session does between its work and its leave
    internal enum Leisure
    {
        None,
        Rest,
        Chat,
        Bye,
    }

    // What the taskbar shows for one session
    internal class Status
    {
        public Mood Mood;
        public string Folder = "";
        public int Look = -1;
        public TimeSpan Time = TimeSpan.Zero;

        // What the session itself is busy with while it works
        public Work Work = Work.Type;

        // Process whose window shows the session, 0 when unknown
        public int App = 0;

        // True for a session that runs on the machines of Anthropic
        public bool IsCloud
        {
            get { return App == Sessions.CloudApp; }
        }

        // True when only a letter is left, because the user has not seen the work yet
        public bool IsLetter = false;

        // Id of the session, empty for the idle mascot
        public string Session = "";

        // Whole path of the project, empty when unknown
        public string Path = "";

        // Folder around the project, only when another project has the same folder name
        public string Parent = "";

        // Folder, with the one around it when needed
        public string Label
        {
            get { return Parent == "" ? Folder : Parent + "/" + Folder; }
        }

        // Folder as the user reads it
        public string Name
        {
            get { return IsCloud ? Label + " (cloud)" : Label; }
        }

        // Link that opens the session in its app, empty when there is none
        public string Link = "";

        // True when Claude has waited for the user for a long time
        public bool IsUrgent = false;

        // True when one command has run for so long that it may hang
        public bool IsStuck = false;

        // True when Claude has just finished long work
        public bool IsParty = false;

        // Side of the neighbour to clap hands or bump fists with: -1 left, 1 right, 0 none
        public int Clap = 0;
        public List<AgentStatus> Agents = new List<AgentStatus>();

        // What Claude wants to know from the user, empty when it wants nothing
        public string Question = "";

        // Height of the jump in the current frame
        public float Lift = 0;

        public Leisure Leisure = Leisure.None;

        // How it comes or leaves, and which part of that is done, 0 to 1
        public Way Way;
        public float Coming = 1;
        public float Leaving = 0;

        // True just after it came to the taskbar
        public bool IsNewcomer = false;

        // True while it waves to a newcomer, or is one
        public bool IsGreeting = false;

        // True for the one that speaks in a chat
        public bool IsTalking = false;

        // Side of the one it talks or waves to: -1 left, 1 right, 0 nobody
        public int Facing = 0;

        // True while the news is fresh enough to show it unasked
        public bool IsNew = false;

        // What the mascot says on its own, empty for nothing
        public string News
        {
            get
            {
                if (!IsNew || Folder == "")
                {
                    return "";
                }
                if (Mood == Mood.Done)
                {
                    return RunningAgents == 0 ? Label + ", done in " + MascotArt.Describe(Time) : "";
                }
                if (Mood == Mood.Failed && Limit != "")
                {
                    return Label + ": " + Limit;
                }
                return Question != "" ? Label + ": " + Question : "";
            }
        }

        // Organization that pays for it, empty for the one that Claude Code is signed in to
        public string Org = "";

        // Commands and other tasks that go on without Claude
        public List<BackgroundTask> BackgroundTasks = new List<BackgroundTask>();

        // Usage of that organization that floats over this mascot, or null
        public Usage Usage;

        // Word about the usage limit that has stopped it, empty when none has
        public string Limit = "";

        // Steps of the work, 0 when Claude keeps no list; the one it works on
        public int Steps = 0;
        public int StepsDone = 0;
        public string Step = "";

        // Tokens in the memory of the session, 0 when unknown
        public int Context = 0;

        // True just after Claude has pushed to Git
        public bool IsPushed = false;

        // Counts the agents that still work
        public int RunningAgents
        {
            get { return Agents.Count(agent => !agent.IsDone); }
        }
    }

    // Follows all Claude sessions on this PC through their hook events.
    internal class Sessions
    {
        // Stands for the process of a cloud session, which has none on this PC
        public const int CloudApp = -1;
        private static readonly TimeSpan LongWork = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan PartyTime = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan QuestionTime = TimeSpan.FromMinutes(30);
        private static readonly TimeSpan HelloTime = TimeSpan.FromSeconds(3);
        private static readonly TimeSpan BumpRound = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan BumpTime = TimeSpan.FromSeconds(3);
        private static readonly TimeSpan CoffeeTime = TimeSpan.FromSeconds(20);
        private static readonly TimeSpan ChatTime = TimeSpan.FromSeconds(12);
        private static readonly TimeSpan TalkTime = TimeSpan.FromSeconds(2.5);
        private static readonly TimeSpan ByeTime = TimeSpan.FromSeconds(3);
        private static readonly TimeSpan LimitTime = TimeSpan.FromSeconds(8);

        // The message about a limit has no seconds
        private static readonly TimeSpan LimitMargin = TimeSpan.FromMinutes(1);
        public const string LimitOver = "the limit is over, you can go on";
        private static readonly TimeSpan FlagTime = TimeSpan.FromSeconds(6);

        // Stands for the tool of a command that runs tests
        private const string TestTool = "test";
        private static readonly TimeSpan NewsTime = TimeSpan.FromSeconds(5);

        // Everything known about one session
        private class Session
        {
            public Dictionary<string, Agent> Agents = new Dictionary<string, Agent>();
            public Mood Mood;
            public Mood MoodBeforeWait;
            public string Folder = "";
            public string Path = "";
            public string Id = "";

            // True from the wish of the user until the next message to the session
            public bool IsHidden;

            // True from the end of its work until the user has a look
            public bool IsUnseen;
            public DateTime PromptedAt;
            public string WaitingTool = "";
            public string WaitingAgent = "";

            // Only in memory: what Claude asks is nobody's business on the disk
            [ScriptIgnore]
            public string Question = "";

            // Steps of the work, only in memory for the same reason
            [ScriptIgnore]
            public Steps Steps = new Steps();

            // Commands and other tasks that go on after the turn
            public List<BackgroundTask> Tasks = new List<BackgroundTask>();

            // Number of these tasks as an older version has saved it, only to read it
            public int BackgroundTasks;

            [ScriptIgnore]
            public DateTime? PushedAt;
            public int Context;
            public string Limit = "";
            public string Org = "";

            // When it says goodbye, null before the rest after its work
            [ScriptIgnore]
            public DateTime? LeaveAt;

            // When it came to the taskbar
            [ScriptIgnore]
            public DateTime? ArrivedAt;

            // End of the talk with other resting sessions
            [ScriptIgnore]
            public DateTime? ChatUntil;
            public DateTime Since;
            public DateTime WaitingSince;
            public DateTime ToolNews;
            public int RunningTools;
            public string Tool = "";
            public DateTime StartedAt;
            public DateTime? StoppedAt;
            public int App;
            public string Link = "";
            public DateTime LastNews;
            public long Order;
            public int Number;
            public int Look = -1;
            public bool HasEnded;
        }

        // Everything that a restart must not lose
        private class State
        {
            public DateTime LastCount;
            public int LastNumber;
            public Dictionary<string, int> Hats;
            public Dictionary<string, string> Accounts;
            public Dictionary<string, Session> All;
        }

        // One background helper of a session
        private class Agent
        {
            public bool IsRunning;
            public bool IsToolRunning;
            public string Tool = "";
            public string Name = "";
            public DateTime StartedAt;
            public int Look = -1;

            // When it came to its session
            [ScriptIgnore]
            public DateTime? ArrivedAt;
            public DateTime? DoneAt;
            public DateTime LastNews;
            public long Order;
        }

        // How many looks there are; more projects than this repeat them
        public const int SessionLooks = 10;
        private static readonly TimeSpan RestTime = TimeSpan.FromSeconds(7);
        private static readonly TimeSpan LeaveTime = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan TravelTime = TimeSpan.FromSeconds(1.2);
        private static readonly TimeSpan Patience = TimeSpan.FromMinutes(2);
        private static readonly TimeSpan LongCommand = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan Forgotten = TimeSpan.FromHours(12);
        private Dictionary<string, Session> all = new Dictionary<string, Session>();

        // Look of each project folder
        private Dictionary<string, int> hats = new Dictionary<string, int>();
        // Name of the account of each organization
        private Dictionary<string, string> accounts = new Dictionary<string, string>();
        private int lastNumber;
        private DateTime lastCount;

        // When the idle mascot came, null while sessions are there
        private DateTime? idleSince;

        // Ways to come and leave that the user likes
        public Way[] Ways = ((Way[])Enum.GetValues(typeof(Way))).Where(way => way != Way.None).ToArray();

        // Last time that the account which Claude Code is signed in to was used, and stopped
        // by a limit
        public DateTime LoginUsedAt = DateTime.MinValue;
        public DateTime LoginStoppedAt = DateTime.MinValue;

        // Totals of the current day
        public Day Today = new Day();

        // Gives usages the names of their accounts, as far as sessions have told them
        // Input: usages
        // Output: none
        public void NameAccounts(List<Usage> usages)
        {
            foreach (Usage usage in usages.Where(item => accounts.ContainsKey(item.Org)))
            {
                usage.Name = accounts[usage.Org];
            }
        }

        // Writes all sessions for the next start
        // Input: none
        // Output: text
        public string ToText()
        {
            return new JavaScriptSerializer().Serialize(new State { LastCount = lastCount, LastNumber = lastNumber, Hats = hats, Accounts = accounts, All = all });
        }

        // Reads what ToText wrote and forgets sessions whose window has closed
        // Input: text, function that tells whether a program runs since a time
        // Output: none
        public void Restore(string text, Func<int, DateTime, bool> isOpen)
        {
            State state;

            try
            {
                state = new JavaScriptSerializer().Deserialize<State>(text);
            }
            catch (ArgumentException)
            {
                return;
            }
            catch (InvalidOperationException)
            {
                return;
            }
            if (state == null || state.Hats == null || state.All == null || state.All.Values.Any(session => session == null || session.Agents == null))
            {
                return;
            }
            lastCount = state.LastCount;
            lastNumber = state.LastNumber;
            hats = state.Hats;
            accounts = state.Accounts ?? accounts;
            all = state.All.Where(item => isOpen(item.Value.App, item.Value.LastNews)).ToDictionary(item => item.Key, item => item.Value);
            foreach (Session session in all.Values.Where(session => session.BackgroundTasks > 0))
            {
                session.Tasks = Enumerable.Range(1, session.BackgroundTasks).Select(i => new BackgroundTask { StartedAt = session.Since }).ToList();
                session.BackgroundTasks = 0;
            }
        }

        // Lists all open sessions, those that need the user first
        // Input: current time, function that tells whether a program runs since a time
        // Output: statuses
        public List<Status> List(DateTime now, Func<int, DateTime, bool> isOpen)
        {
            return all.Values
                .Where(session => IsOpen(session, now, isOpen))
                .Select(session => new { session.LastNews, Status = StatusOf(session, now) })
                .OrderByDescending(item => item.Status.Mood)
                .ThenByDescending(item => item.LastNews)
                .Select(item => item.Status)
                .ToList();
        }

        // Finds the session that has waited longest for the user
        // Input: current time, function that tells whether a program runs since a time
        // Output: status, null when nobody waits
        public Status NextWaiting(DateTime now, Func<int, DateTime, bool> isOpen)
        {
            return all.Values
                .Where(session => !session.IsHidden && IsOpen(session, now, isOpen))
                .Select(session => new { session.Since, session.WaitingSince, Status = StatusOf(session, now) })
                .Where(item => item.Status.Mood == Mood.Waiting || item.Status.Question != "")
                .OrderByDescending(item => item.Status.Mood == Mood.Waiting)
                .ThenBy(item => item.Status.Mood == Mood.Waiting ? item.WaitingSince : item.Since)
                .Select(item => item.Status)
                .FirstOrDefault();
        }

        // Tells whether the user can still go to a session
        // Input: session, current time, function that tells whether a program runs
        // since a time
        // Output: boolean
        private static bool IsOpen(Session session, DateTime now, Func<int, DateTime, bool> isOpen)
        {
            return !session.HasEnded && !IsForgotten(session, now) && isOpen(session.App, session.LastNews);
        }

        // Tells whether a session had no news for too long; one that a limit has stopped has
        // none before the limit is over
        // Input: session, current time
        // Output: boolean
        private static bool IsForgotten(Session session, DateTime now)
        {
            return now - (HookEvent.ResetOf(session.Limit, session.LastNews) ?? session.LastNews) > Forgotten;
        }

        // Updates a session with one event
        // Input: event, current time
        // Output: Waiting when the session starts to wait for the user, Done when all
        // its work is done, otherwise null
        public Mood? Apply(HookEvent hook, DateTime now)
        {
            Session session;
            Mood? mood;
            bool startsWaiting;
            bool isAllDone;
            bool wasShown;
            bool isCut = hook.Name == "SessionEnd" || hook.Name == "Interrupt";

            CountTime(now);
            if (!all.TryGetValue(hook.Session, out session))
            {
                session = new Session { Number = ++lastNumber, StartedAt = now };
                all.Add(hook.Session, session);
            }
            wasShown = !session.IsHidden && IsBusy(StatusOf(session, now));
            session.LastNews = now;
            session.Id = hook.Session;
            session.Folder = hook.Folder;
            session.Path = hook.Path;
            session.Look = HatOf(hook.Folder, hook.Path);
            session.IsHidden &= hook.Name != "UserPromptSubmit";
            session.App = hook.App;
            session.Org = hook.Org;
            if (hook.Org != "" && hook.Account != "")
            {
                accounts[hook.Org] = hook.Account;
            }
            if (hook.Org == "" && hook.App != CloudApp)
            {
                LoginUsedAt = now;
                LoginStoppedAt = hook.Limit != "" ? now : LoginStoppedAt;
            }
            session.Link = SessionLink.For(hook.Host, hook.HostSession, hook.Session);
            FollowAgents(session, hook, now);
            FollowTools(session, hook, now);
            FollowSteps(session, hook);
            session.Context = hook.Context > 0 ? hook.Context : session.Context;
            session.PushedAt = hook.Job == Command.Push ? now : session.PushedAt;
            // Hooks run side by side, so an older event can arrive last.
            if (hook.Order < session.Order)
            {
                return null;
            }
            FollowTasks(session, hook, isCut, now);
            FollowQuestion(session, hook);
            mood = MoodAfter(hook, session);
            if (!wasShown && (HasRunningAgents(session, now) || (mood ?? Mood.Idle) != Mood.Idle))
            {
                session.ArrivedAt = now;
            }
            if (mood == null)
            {
                return null;
            }
            startsWaiting = mood == Mood.Waiting && session.Mood != Mood.Waiting;
            if (startsWaiting)
            {
                session.WaitingSince = now;
                session.MoodBeforeWait = session.Mood == Mood.Working ? Mood.Working : Mood.Idle;
                session.WaitingTool = hook.Tool;
                session.WaitingAgent = hook.Agent;
            }
            // Background agents may go on after the turn; Claude reports back after them.
            isAllDone = mood == Mood.Done && session.Mood != Mood.Done && !HasRunningAgents(session, now);
            FollowClock(session, mood.Value, now, isCut);
            session.Order = hook.Order;
            session.HasEnded = hook.Name == "SessionEnd";
            session.Mood = mood.Value;
            session.Limit = hook.Limit;
            session.IsUnseen = mood == Mood.Done || mood == Mood.Failed;
            session.PromptedAt = hook.Name == "UserPromptSubmit" ? now : session.PromptedAt;
            session.Since = now;
            session.LeaveAt = session.ChatUntil = null;
            if (isCut && wasShown)
            {
                // No time to wave, only to leave.
                session.LeaveAt = now + TravelTime - ByeTime;
            }
            return session.IsHidden ? null : startsWaiting ? Mood.Waiting : isAllDone ? Mood.Done : (Mood?)null;
        }

        // Notes that the user has seen the work of a session
        // Input: id
        // Output: none
        public void See(string id)
        {
            Session session;

            if (all.TryGetValue(id, out session))
            {
                session.IsUnseen = false;
            }
        }

        // Notes what the user sees in the window in front
        // Input: function that tells whether the window of a session is in front,
        // function that tells whether a program runs since a time
        // Output: none
        public void See(Func<Status, bool> isInFront, Func<int, DateTime, bool> isOpen)
        {
            DateTime now = DateTime.UtcNow;
            Session seen;

            // Without its app nothing goes on, and nobody tells.
            foreach (Session session in all.Values.Where(session => session.Tasks.Count > 0 && !isOpen(session.App, session.LastNews)))
            {
                session.Tasks.Clear();
            }
            if (!all.Values.Any(session => session.IsUnseen))
            {
                return;
            }
            // Sessions can share a window: the user most likely looks at the one written to last.
            seen = all.Values.Where(session => !session.HasEnded && isInFront(StatusOf(session, now))).OrderByDescending(session => session.PromptedAt).FirstOrDefault();
            foreach (Session session in all.Values.Where(session => session.IsUnseen))
            {
                session.IsUnseen = session != seen && isOpen(session.App, session.LastNews);
            }
        }

        // Calls back the sessions whose usage limit is over
        // Input: current time, function that tells whether a program runs since a time
        // Output: true when one comes back that the user wants to see
        public bool Resume(DateTime now, Func<int, DateTime, bool> isOpen)
        {
            List<Session> free = all.Values
                .Where(session => session.Mood == Mood.Failed && now >= HookEvent.ResetOf(session.Limit, session.Since) + LimitMargin && IsOpen(session, now, isOpen))
                .ToList();

            foreach (Session session in free)
            {
                // From here on it is like finished work with a question.
                session.Mood = Mood.Done;
                session.Limit = session.Question = LimitOver;
                session.Since = now - LimitTime;
                session.StartedAt = now;
                session.StoppedAt = session.ArrivedAt = now;
                session.LeaveAt = session.ChatUntil = null;
                session.LastNews = now;
                session.IsUnseen = true;
            }
            return free.Any(session => !session.IsHidden);
        }

        // Tells whether Claude works on this PC, so that it must not go to sleep
        // Input: current time
        // Output: boolean
        public bool IsWorking(DateTime now)
        {
            return all.Values
                .Where(session => session.App != CloudApp)
                .Select(session => StatusOf(session, now))
                .Any(status => status.RunningAgents > 0 || (status.Mood == Mood.Working && status.Work != Work.Watch));
        }

        // Hides a session until the user writes to it again
        // Input: id
        // Output: none
        public void Hide(string id)
        {
            Session session;

            if (all.TryGetValue(id, out session))
            {
                session.IsHidden = true;
            }
        }

        // Forgets all cloud sessions, when the user does not want to see them
        // Input: none
        // Output: none
        public void ForgetCloud()
        {
            all = all.Where(item => item.Value.App != CloudApp).ToDictionary(item => item.Key, item => item.Value);
        }

        // Lists the sessions to show, oldest first so that nobody changes places
        // Input: current time, how many fit, whether the oldest stands on the left
        // Output: at least one status, from right to left; a single idle one when
        // nothing happens
        public List<Status> Visible(DateTime now, int most, bool isReversed = false)
        {
            List<Status> shown;

            CountTime(now);
            foreach (string key in all.Keys.Where(key => IsForgotten(all[key], now)).ToList())
            {
                all.Remove(key);
            }
            FollowLeisure(now);
            shown = all.Values
                .Where(session => !session.IsHidden)
                .Select(session => new { session.Number, session.Since, session.IsUnseen, Status = StatusOf(session, now) })
                .Where(item => IsBusy(item.Status) || item.IsUnseen)
                .OrderByDescending(item => IsBusy(item.Status))
                .ThenByDescending(item => item.Status.Mood)
                .ThenByDescending(item => item.Since)
                .Take(most)
                .OrderBy(item => item.Number)
                .Select(item => item.Status)
                .ToList();
            shown.ForEach(status => status.IsLetter = !IsBusy(status));
            // Letters come and go behind the others, so that nobody changes places.
            shown = shown.OrderBy(status => status.IsLetter).ToList();
            if (shown.All(status => status.IsLetter))
            {
                idleSince = idleSince ?? now;
                shown.Insert(0, new Status { Way = WayAt(idleSince, 0), Coming = ComingAfter(now - idleSince) });
            }
            else
            {
                idleSince = null;
            }
            if (isReversed)
            {
                shown.Reverse();
            }
            PairUp(shown);
            GreetNewcomer(shown);
            BumpFists(shown, now);
            FindCompany(shown, now);
            return shown;
        }

        // Lets finished sessions rest, and talk when another one joins them
        // Input: current time
        // Output: none
        private void FollowLeisure(DateTime now)
        {
            List<Session> resting = all.Values.Where(session => !session.IsHidden && session.Mood == Mood.Done && now >= RestStart(session, now) && session.Tasks.Count == 0 && !HasRunningAgents(session, now)).ToList();
            bool isJoined = false;

            foreach (Session session in all.Values.Where(session => session.Mood == Mood.Failed && now >= RestStart(session, now) && !HasRunningAgents(session, now)))
            {
                session.LeaveAt = RestStart(session, now);
            }
            foreach (Session session in resting)
            {
                if (session.LeaveAt == null)
                {
                    session.LeaveAt = session.Question != "" ? session.Since + QuestionTime : RestStart(session, now) + CoffeeTime;
                    isJoined |= now < session.LeaveAt;
                }
                else if (session.Question == "" && session.LeaveAt - now > CoffeeTime)
                {
                    // Its window has closed, so nobody will answer.
                    session.LeaveAt = now;
                }
            }
            resting.RemoveAll(session => now >= session.LeaveAt);
            if (!isJoined || resting.Count < 2)
            {
                return;
            }
            foreach (Session session in resting)
            {
                session.ChatUntil = now + ChatTime;
                session.LeaveAt = session.Question != "" ? session.LeaveAt : session.ChatUntil;
            }
        }

        // Works out what a finished session does in its free time. One with a
        // question only waves to its friends, and stays.
        // Input: session, current time
        // Output: leisure
        private static Leisure LeisureOf(Session session, DateTime now)
        {
            if (session.LeaveAt == null || now >= session.LeaveAt + ByeTime)
            {
                return Leisure.None;
            }
            if (now >= session.LeaveAt || (now >= session.ChatUntil && now < session.ChatUntil + ByeTime))
            {
                return Leisure.Bye;
            }
            if (now < session.ChatUntil)
            {
                return Leisure.Chat;
            }
            return now < RestStart(session, now) + CoffeeTime ? Leisure.Rest : Leisure.None;
        }

        // Turns those who talk to each other, and gives them the word in turn
        // Input: sessions to show, current time
        // Output: none
        private static void FindCompany(List<Status> shown, DateTime now)
        {
            List<Status> friends = shown.Where(status => status.Leisure == Leisure.Chat).ToList();
            int speaker;

            if (friends.Count == 1)
            {
                friends[0].Leisure = Leisure.Rest;
            }
            if (shown.Count(status => status.Leisure == Leisure.Bye) == 1)
            {
                // Nobody left to wave to.
                shown.Where(status => status.Leisure == Leisure.Bye && status.Question != "").ToList().ForEach(status => status.Leisure = Leisure.None);
            }
            if (friends.Count < 2)
            {
                return;
            }
            speaker = (int)(now.Ticks / TalkTime.Ticks % friends.Count);
            for (int i = 0; i < friends.Count; i++)
            {
                friends[i].IsTalking = i == speaker;
                // The first one stands on the right.
                friends[i].Facing = i < speaker || (i == speaker && i + 1 < friends.Count) ? -1 : 1;
            }
        }

        // Tells when the current mood is over, for finished work the joy about it
        // Input: session, current time
        // Output: time
        private static DateTime RestStart(Session session, DateTime now)
        {
            bool isParty = session.Mood == Mood.Done && (session.StoppedAt ?? now) - session.StartedAt >= LongWork;

            return session.Since + (isParty ? PartyTime : session.Limit != "" ? LimitTime : LongestStay(session.Mood));
        }

        // Tells whether an agent of a session is still at work
        // Input: session, current time
        // Output: boolean
        private static bool HasRunningAgents(Session session, DateTime now)
        {
            return session.Agents.Values.Any(agent => agent.IsRunning && IsPresent(agent, now));
        }

        // Describes a session without its outdated news
        // Input: session, current time
        // Output: status
        private Status StatusOf(Session session, DateTime now)
        {
            TimeSpan time = (session.StoppedAt ?? now) - session.StartedAt;
            bool isParty = session.Mood == Mood.Done && time >= LongWork;
            DateTime restStart = RestStart(session, now);
            Mood mood = now <= restStart ? session.Mood : Mood.Idle;
            // The next question comes when the joy about the finished work is over.
            DateTime newsSince = mood == Mood.Waiting ? session.WaitingSince : mood == Mood.Idle ? restStart : session.Since;
            Leisure leisure = LeisureOf(session, now);
            // Claude has ended its turn, but commands go on; it reports back after them.
            bool isInBackground = session.Mood == Mood.Done && mood == Mood.Idle && session.Tasks.Count > 0;
            Work work = session.App == CloudApp || isInBackground ? Work.Type : WorkWith(session.Tool, session.RunningTools > 0, now - session.ToolNews);

            return new Status
            {
                Mood = isInBackground ? Mood.Working : mood,
                BackgroundTasks = isInBackground ? session.Tasks : new List<BackgroundTask>(),
                Question = QuestionOf(session, mood, now),
                IsNew = now - newsSince <= NewsTime,
                Leisure = leisure,
                IsNewcomer = now - session.ArrivedAt < HelloTime,
                Way = WayAt(leisure == Leisure.Bye ? session.LeaveAt : session.ArrivedAt, session.Number),
                Coming = ComingAfter(now - session.ArrivedAt),
                Leaving = leisure == Leisure.Bye ? LeavingBefore(session.LeaveAt.Value + ByeTime - now) : 0,
                IsUrgent = mood == Mood.Waiting && now - session.WaitingSince >= Patience,
                IsStuck = IsStuck(session, now),
                // The cloud reports only the tools that ask the user something. A server needs
                // no work, only an eye on it.
                Work = isInBackground && session.Tasks.All(task => task.IsServer) ? Work.Watch : work,
                IsParty = isParty && mood == Mood.Done,
                Steps = session.Steps.Count,
                StepsDone = session.Steps.CountDone,
                Step = session.Steps.Current,
                Context = session.Context,
                IsPushed = now - session.PushedAt < FlagTime,
                Limit = session.Limit,
                Org = session.Org,
                Session = session.Id,
                Folder = session.Folder,
                Parent = CountTwins(session.Path) > 1 ? ParentOf(session.Path) : "",
                Path = session.Path,
                Look = session.Look,
                App = session.App,
                Link = session.Link,
                Time = isInBackground ? now - session.Tasks.Min(task => task.StartedAt) : time,
                Agents = session.Agents.Values
                    .Where(agent => IsPresent(agent, now))
                    .OrderBy(agent => agent.Look)
                    .Select(agent => new AgentStatus { Look = agent.Look, Work = session.App == CloudApp && agent.IsRunning ? Work.Type : WorkOf(agent, now), Way = WayAt(agent.IsRunning ? agent.ArrivedAt : agent.DoneAt, session.Number + agent.Look + 1), Coming = ComingAfter(now - agent.ArrivedAt), Leaving = agent.IsRunning ? 0 : LeavingBefore(LeaveTime - (now - agent.DoneAt.Value)), Name = agent.Name, Time = (agent.DoneAt ?? now) - agent.StartedAt })
                    .ToList(),
            };
        }

        // Follows what goes on in the background. The end of a turn tells all tasks, and the
        // start of one tells only that one.
        // Input: session, event, whether the user has ended the work, current time
        // Output: none
        private static void FollowTasks(Session session, HookEvent hook, bool isCut, DateTime now)
        {
            List<BackgroundTask> told = isCut ? new List<BackgroundTask>() : hook.BackgroundTasks;

            if (told == null)
            {
                return;
            }
            foreach (BackgroundTask task in told)
            {
                task.StartedAt = session.Tasks.Where(known => known.Id == task.Id).Select(known => known.StartedAt).DefaultIfEmpty(now).First();
            }
            session.Tasks = hook.Name == "PostToolUse" ? session.Tasks.Concat(told).ToList() : told;
        }

        // Follows the list of steps. A finished one goes with the next message.
        // Input: session, event
        // Output: none
        private static void FollowSteps(Session session, HookEvent hook)
        {
            if (hook.Name == "UserPromptSubmit" && session.Steps.CountDone == session.Steps.Count)
            {
                session.Steps = new Steps();
            }
            if (hook.Change != "")
            {
                session.Steps.Apply(hook.Change);
            }
        }

        // Finds the tool that an event shows
        // Input: event
        // Output: name of the tool, TestTool for a command that runs tests
        private static string ToolOf(HookEvent hook)
        {
            return hook.Job == Command.Test ? TestTool : hook.Tool;
        }

        // Keeps the last question until the user answers
        // Input: session, event
        // Output: none
        private static void FollowQuestion(Session session, HookEvent hook)
        {
            bool isAnswer = hook.Tool == "AskUserQuestion" && (hook.Name == "PostToolUse" || hook.Name == "PostToolUseFailure");

            if (isAnswer || hook.Name == "UserPromptSubmit" || hook.Name == "Interrupt" || hook.Name == "SessionEnd")
            {
                session.Question = "";
            }
            else if (hook.Question != "" && (hook.Name == "PreToolUse" || hook.Name == "PermissionRequest"))
            {
                session.Question = hook.Question;
            }
        }

        // Words what the user has to answer now
        // Input: session, its mood, current time
        // Output: question, empty when there is none
        private static string QuestionOf(Session session, Mood mood, DateTime now)
        {
            if (mood == Mood.Waiting)
            {
                switch (session.WaitingTool)
                {
                    case "":
                        return "";
                    case "AskUserQuestion":
                        return session.Question != "" ? session.Question : "Claude has a question";
                    case "ExitPlanMode":
                        return "The plan is ready. May I start?";
                    default:
                        return "May I use " + session.WaitingTool.Substring(session.WaitingTool.LastIndexOf("__", StringComparison.Ordinal) + (session.WaitingTool.Contains("__") ? 2 : 1)) + "?";
                }
            }
            return (mood == Mood.Done || mood == Mood.Idle) && now - session.Since <= QuestionTime ? session.Question : "";
        }

        // Adds the time since the last call to the totals of the day, which start
        // again at midnight
        // Input: current time
        // Output: none
        private void CountTime(DateTime now)
        {
            DateTime midnight = now.ToLocalTime().Date;
            DateTime from = lastCount;
            Status status;

            if (now <= lastCount)
            {
                return;
            }
            lastCount = now;
            if (Today.Date != midnight)
            {
                Today = new Day { Date = midnight };
                from = from < midnight.ToUniversalTime() ? midnight.ToUniversalTime() : from;
            }
            foreach (Session session in all.Values)
            {
                status = StatusOf(session, now);
                if (status.Mood == Mood.Waiting)
                {
                    Today.Waited += now - from;
                }
                else if ((status.Mood == Mood.Working && status.Work != Work.Watch) || status.RunningAgents > 0)
                {
                    Today.Worked += now - from;
                }
            }
        }

        // Lets neighbours that have both finished clap hands. The first one stands
        // on the right, and the agents of a session stand on its right side.
        // Input: sessions to show
        // Output: none
        private static void PairUp(List<Status> shown)
        {
            for (int i = 0; i + 1 < shown.Count; i++)
            {
                if (shown[i].Mood == Mood.Done && shown[i + 1].Mood == Mood.Done && shown[i + 1].Agents.Count == 0)
                {
                    shown[i].Clap = -1;
                    shown[i + 1].Clap = 1;
                    i++;
                }
            }
        }

        // Lets a session that has just come and all who have a hand free wave
        // Input: sessions to show
        // Output: none
        private static void GreetNewcomer(List<Status> shown)
        {
            int newcomer = shown.FindIndex(status => status.IsNewcomer && CanBump(status));
            List<int> friends = Enumerable.Range(0, shown.Count).Where(i => i != newcomer && (CanBump(shown[i]) || (shown[i].Mood == Mood.Idle && !shown[i].IsLetter && shown[i].RunningAgents == 0 && shown[i].Leisure != Leisure.Bye))).ToList();

            if (newcomer < 0 || friends.Count == 0)
            {
                return;
            }
            shown[newcomer].IsGreeting = true;
            shown[newcomer].Facing = friends.Last() > newcomer ? -1 : 1;
            foreach (int friend in friends)
            {
                shown[friend].IsGreeting = true;
                shown[friend].Facing = friend < newcomer ? -1 : 1;
            }
        }

        // Lets neighbours at work bump fists now and then. With more than two, the
        // pairs change every time.
        // Input: sessions to show, current time
        // Output: none
        private static void BumpFists(List<Status> shown, DateTime now)
        {
            int first = shown.Count > 2 ? (int)(now.Ticks / BumpRound.Ticks % 2) : 0;

            if (now.Ticks % BumpRound.Ticks >= BumpTime.Ticks)
            {
                return;
            }
            for (int i = first; i + 1 < shown.Count; i++)
            {
                if (CanBump(shown[i]) && CanBump(shown[i + 1]) && shown[i + 1].Agents.Count == 0)
                {
                    shown[i].Clap = -1;
                    shown[i + 1].Clap = 1;
                    i++;
                }
            }
        }

        // Tells whether a session has a hand free
        // Input: status
        // Output: boolean
        private static bool CanBump(Status status)
        {
            return status.Mood == Mood.Working && status.RunningAgents == 0 && !status.IsStuck && !status.IsGreeting;
        }

        // Counts the tools that the session itself is running
        // Input: session, event, current time
        // Output: none
        private static void FollowTools(Session session, HookEvent hook, DateTime now)
        {
            if (hook.Agent != "")
            {
                return;
            }
            session.ToolNews = now;
            switch (hook.Name)
            {
                case "PreToolUse":
                    session.RunningTools++;
                    session.Tool = ToolOf(hook);
                    break;
                case "PostToolUse":
                case "PostToolUseFailure":
                    session.RunningTools--;
                    break;
                case "UserPromptSubmit":
                    session.Tool = "";
                    break;
                case "Stop":
                case "StopFailure":
                case "Interrupt":
                case "SessionEnd":
                    session.RunningTools = 0;
                    break;
            }
        }

        // Tells whether a command of the session or of an agent runs for very long.
        // A session that waits for its agents is not stuck.
        // Input: session, current time
        // Output: boolean
        private static bool IsStuck(Session session, DateTime now)
        {
            List<Agent> running = session.Agents.Values.Where(agent => agent.IsRunning && IsPresent(agent, now)).ToList();

            if (running.Count > 0)
            {
                return running.Any(agent => agent.IsToolRunning && now - agent.LastNews >= LongCommand);
            }
            return session.RunningTools > 0 && now - session.ToolNews >= LongCommand;
        }

        // Starts the clock with a new turn and stops it when all work has ended.
        // While agents run, more prompts are only their news, not a new turn.
        // Input: session before the event, mood after it, current time, whether the user
        // has ended the work, so that its agents are only leaving
        // Output: none
        private void FollowClock(Session session, Mood mood, DateTime now, bool isCut)
        {
            bool isBusy = mood == Mood.Working || mood == Mood.Waiting;
            bool wasBusy = session.Mood == Mood.Working || session.Mood == Mood.Waiting;
            bool hasAgents = !isCut && session.Agents.Values.Any(agent => IsPresent(agent, now));

            if (isBusy)
            {
                if (!wasBusy && (session.StoppedAt != null || !hasAgents))
                {
                    session.StartedAt = now;
                    Today.Turns++;
                }
                session.StoppedAt = null;
            }
            else if (!hasAgents && session.StoppedAt == null)
            {
                session.StoppedAt = now;
            }
        }

        // Notes which agents of a session are running
        // Input: session, event, current time
        // Output: none
        private static void FollowAgents(Session session, HookEvent hook, DateTime now)
        {
            Agent agent;
            // Claude Code sends no SubagentStop after an agent has handed back its result, or
            // when an error such as a usage limit has stopped it.
            bool hasStopped = hook.Name == "SubagentStop" || hook.Name == "StopFailure" || (hook.Name == "PostToolUse" && hook.Tool == "SubagentHandback");

            if (hook.Name == "SessionEnd" || hook.Name == "Interrupt")
            {
                foreach (Agent stopped in session.Agents.Values.Where(other => other.IsRunning && IsPresent(other, now)))
                {
                    stopped.DoneAt = now + TravelTime - LeaveTime;
                }
                foreach (Agent stopped in session.Agents.Values)
                {
                    stopped.IsRunning = false;
                }
                return;
            }
            if (hook.Agent == "")
            {
                return;
            }
            if (!session.Agents.TryGetValue(hook.Agent, out agent))
            {
                agent = new Agent();
                session.Agents.Add(hook.Agent, agent);
            }
            if (hook.Order >= agent.Order)
            {
                if (!IsPresent(agent, now))
                {
                    agent.Look = FreeLook(session.Agents.Values.Where(other => IsPresent(other, now)).Select(other => other.Look));
                    agent.ArrivedAt = now;
                }
                if (!agent.IsRunning)
                {
                    agent.StartedAt = now;
                    agent.Name = hook.AgentType;
                }
                if (!hasStopped)
                {
                    agent.DoneAt = null;
                }
                else if (agent.IsRunning)
                {
                    agent.DoneAt = now;
                }
                agent.Order = hook.Order;
                agent.LastNews = now;
                agent.IsRunning = !hasStopped;
                agent.IsToolRunning = hook.Name == "PreToolUse" || hook.Name == "PermissionRequest";
                if (hook.Tool != "")
                {
                    agent.Tool = ToolOf(hook);
                }
            }
        }

        // Finds the look of a project; a new one gets the look that is used least
        // Input: folder name, whole path or empty when unknown
        // Output: look
        private int HatOf(string folder, string path)
        {
            string key = path == "" ? folder : KeyOf(path);
            int look;

            if (!hats.TryGetValue(key, out look))
            {
                // The first project with a name shares its hat with cloud sessions of that name.
                look = path != "" && CountTwins(path) == 0
                    ? HatOf(folder, "")
                    : Enumerable.Range(0, SessionLooks).OrderBy(free => hats.Values.Count(used => used == free)).First();
                // A path without a slash has the same key as its folder.
                hats[key] = look;
            }
            return look;
        }

        // Counts the known projects whose folder has the same name as this one
        // Input: whole path or empty
        // Output: number, with the project itself once it is known
        private int CountTwins(string path)
        {
            string ending = "\\" + HookEvent.LastPart(path).ToLowerInvariant();

            return path == "" ? 0 : hats.Keys.Count(key => key.EndsWith(ending, StringComparison.Ordinal));
        }

        // Finds the name of the folder around a project
        // Input: path
        // Output: name, empty when there is none
        private static string ParentOf(string path)
        {
            string trimmed = path.TrimEnd('\\', '/');

            return HookEvent.LastPart(trimmed.Substring(0, trimmed.Length - HookEvent.LastPart(trimmed).Length));
        }

        // Writes a path in one way, because Windows allows several
        // Input: path
        // Output: path
        private static string KeyOf(string path)
        {
            return path.Replace('/', '\\').TrimEnd('\\').ToLowerInvariant();
        }

        // Tells whether a session has a reason to be on the taskbar
        // Input: status
        // Output: boolean
        private static bool IsBusy(Status status)
        {
            return status.Mood != Mood.Idle || status.Agents.Count > 0 || status.Question != "" || status.Leisure != Leisure.None;
        }

        // Finds the first look that is not taken
        // Input: taken looks
        // Output: look, from 0
        private static int FreeLook(IEnumerable<int> taken)
        {
            HashSet<int> used = new HashSet<int>(taken);
            int look = 0;

            while (used.Contains(look))
            {
                look++;
            }
            return look;
        }

        // Tells whether an agent works or is saying goodbye
        // Input: agent, current time
        // Output: boolean
        private static bool IsPresent(Agent agent, DateTime now)
        {
            return agent.IsRunning ? now - agent.LastNews <= LongestStay(Mood.Working) : agent.DoneAt != null && now - agent.DoneAt < LeaveTime;
        }

        // Works out how far a mascot is on its way to its place
        // Input: time since it set off, null when it has always been there
        // Output: 0 to 1
        private static float ComingAfter(TimeSpan? age)
        {
            return age == null ? 1 : (float)Math.Max(0, Math.Min(1, age.Value.TotalSeconds / TravelTime.TotalSeconds));
        }

        // Chooses a way as if by chance. The same journey always gets the same way, so
        // nobody has to remember it.
        // Input: when the journey starts, number that tells apart those who start together
        // Output: way
        private Way WayAt(DateTime? start, int number)
        {
            ulong mixed = unchecked(((ulong)(start ?? DateTime.MinValue).Ticks + (ulong)number * 7919) * 0x9E3779B97F4A7C15);

            return Ways.Length == 0 ? Way.None : Ways[(int)((mixed >> 32) % (ulong)Ways.Length)];
        }

        // Works out how far a mascot is on its way out
        // Input: time left until it is gone
        // Output: 0 to 1
        private static float LeavingBefore(TimeSpan left)
        {
            return 1 - ComingAfter(left);
        }

        // Works out what an agent is busy with
        // Input: agent, current time
        // Output: work
        private static Work WorkOf(Agent agent, DateTime now)
        {
            if (!agent.IsRunning)
            {
                return now - agent.DoneAt < RestTime ? Work.Rest : Work.Bye;
            }
            return WorkWith(agent.Tool, agent.IsToolRunning, now - agent.LastNews);
        }

        // Works out what a tool is good for
        // Input: last tool, whether it still runs, time since its last news
        // Output: work
        private static Work WorkWith(string tool, bool isRunning, TimeSpan age)
        {
            // Most tools end within a moment, so their work stays visible a little longer.
            if (tool == "" || (!isRunning && age > TimeSpan.FromSeconds(3)))
            {
                return Work.Think;
            }
            switch (tool)
            {
                case "Read":
                case "Grep":
                case "Glob":
                case "WebFetch":
                case "WebSearch":
                case "ToolSearch":
                    return Work.Search;
                case "Edit":
                case "Write":
                case "NotebookEdit":
                    return Work.Write;
                case TestTool:
                    return Work.Test;
                default:
                    return Work.Type;
            }
        }

        // Works out what an event means for a session
        // Input: event, session before it
        // Output: new mood, or null when nothing changes
        private static Mood? MoodAfter(HookEvent hook, Session session)
        {
            bool isWaiting = session.Mood == Mood.Waiting;
            bool isAgent = hook.Agent != "";

            switch (hook.Name)
            {
                case "UserPromptSubmit":
                    return Mood.Working;
                case "PreToolUse":
                    if (hook.Tool == "AskUserQuestion" || hook.Tool == "ExitPlanMode")
                    {
                        return Mood.Waiting;
                    }
                    return isAgent ? (Mood?)null : Mood.Working;
                case "PostToolUse":
                case "PostToolUseFailure":
                    if (isWaiting)
                    {
                        // Tools can run side by side: only the one that asked is an answer.
                        if (session.WaitingTool != "" && session.WaitingTool != hook.Tool)
                        {
                            return null;
                        }
                        return isAgent ? session.MoodBeforeWait : Mood.Working;
                    }
                    return isAgent ? (Mood?)null : Mood.Working;
                case "SubagentStop":
                    return isWaiting && isAgent && session.WaitingAgent == hook.Agent ? session.MoodBeforeWait : (Mood?)null;
                case "StopFailure":
                    // The session goes on without an agent that has failed.
                    return !isAgent ? Mood.Failed : isWaiting && session.WaitingAgent == hook.Agent ? session.MoodBeforeWait : (Mood?)null;
                case "PermissionRequest":
                    return Mood.Waiting;
                case "Notification":
                    return MoodAfterNote(hook.Note);
                case "Stop":
                    return Mood.Done;
                case "Interrupt":
                    return Mood.Idle;
                case "SessionEnd":
                    return session.Mood == Mood.Done ? (Mood?)null : Mood.Idle;
                default:
                    return null;
            }
        }

        // Works out what a notification means
        // Input: notification type
        // Output: new mood, or null when nothing changes
        private static Mood? MoodAfterNote(string note)
        {
            switch (note)
            {
                case "permission_prompt":
                case "elicitation_dialog":
                case "elicitation_url_dialog":
                case "agent_needs_input":
                    return Mood.Waiting;
                case "elicitation_complete":
                case "elicitation_response":
                    return Mood.Working;
                default:
                    return null;
            }
        }

        // Tells how long a mood lasts without news, for sessions that vanished
        // Input: mood
        // Output: time
        private static TimeSpan LongestStay(Mood mood)
        {
            switch (mood)
            {
                case Mood.Done:
                    return TimeSpan.FromSeconds(6);
                case Mood.Failed:
                    return TimeSpan.FromSeconds(20);
                case Mood.Working:
                    return TimeSpan.FromMinutes(30);
                default:
                    return Forgotten;
            }
        }
    }
}
