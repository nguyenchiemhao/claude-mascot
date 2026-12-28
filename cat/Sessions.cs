using System;
using System.Collections.Generic;
using System.Linq;

namespace ClaudeCat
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

    // What an agent is busy with
    internal enum Work
    {
        Think,
        Search,
        Type,
        Write,
    }

    // What the taskbar shows for one agent
    internal class AgentStatus
    {
        public int Look;
        public Work Work;
    }

    // What the taskbar shows for one session
    internal class Status
    {
        public Mood Mood;
        public string Folder = "";
        public List<AgentStatus> Agents = new List<AgentStatus>();
    }

    // Follows all Claude sessions on this PC through their hook events.
    internal class Sessions
    {
        // Everything known about one session
        private class Session
        {
            public readonly Dictionary<string, Agent> Agents = new Dictionary<string, Agent>();
            public Mood Mood;
            public Mood MoodBeforeWait;
            public string Folder = "";
            public string WaitingTool = "";
            public string WaitingAgent = "";
            public DateTime Since;
            public DateTime LastNews;
            public long Order;
            public int Number;
        }

        // One background helper of a session
        private class Agent
        {
            public bool IsRunning;
            public bool IsToolRunning;
            public string Tool = "";
            public int Look;
            public DateTime LastNews;
            public long Order;
        }

        private static readonly TimeSpan Forgotten = TimeSpan.FromHours(12);
        private readonly Dictionary<string, Session> all = new Dictionary<string, Session>();
        private int lastNumber;

        // Updates a session with one event
        // Input: event, current time
        // Output: none
        public void Apply(HookEvent hook, DateTime now)
        {
            Session session;
            Mood? mood;

            if (!all.TryGetValue(hook.Session, out session))
            {
                session = new Session { Number = ++lastNumber };
                all.Add(hook.Session, session);
            }
            session.LastNews = now;
            session.Folder = hook.Folder;
            FollowAgents(session, hook, now);
            // Hooks run side by side, so an older event can arrive last.
            if (hook.Order < session.Order)
            {
                return;
            }
            mood = MoodAfter(hook, session);
            if (mood == null)
            {
                return;
            }
            if (mood == Mood.Waiting && session.Mood != Mood.Waiting)
            {
                session.MoodBeforeWait = session.Mood == Mood.Working ? Mood.Working : Mood.Idle;
                session.WaitingTool = hook.Tool;
                session.WaitingAgent = hook.Agent;
            }
            session.Order = hook.Order;
            session.Mood = mood.Value;
            session.Since = now;
        }

        // Lists the sessions to show, oldest first so that nobody changes places
        // Input: current time, how many fit
        // Output: at least one status; a single idle one when nothing happens
        public List<Status> Visible(DateTime now, int most)
        {
            List<Status> shown;

            foreach (string key in all.Keys.Where(key => now - all[key].LastNews > Forgotten).ToList())
            {
                all.Remove(key);
            }
            shown = all.Values
                .Select(session => new { session.Number, session.Since, Status = StatusOf(session, now) })
                .Where(item => item.Status.Mood != Mood.Idle || item.Status.Agents.Count > 0)
                .OrderByDescending(item => item.Status.Mood)
                .ThenByDescending(item => item.Since)
                .Take(most)
                .OrderBy(item => item.Number)
                .Select(item => item.Status)
                .ToList();
            if (shown.Count == 0)
            {
                shown.Add(new Status());
            }
            return shown;
        }

        // Describes a session without its outdated news
        // Input: session, current time
        // Output: status
        private static Status StatusOf(Session session, DateTime now)
        {
            return new Status
            {
                Mood = now - session.Since <= LongestStay(session.Mood) ? session.Mood : Mood.Idle,
                Folder = session.Folder,
                Agents = session.Agents.Values
                    .Where(agent => agent.IsRunning && now - agent.LastNews <= LongestStay(Mood.Working))
                    .OrderBy(agent => agent.Look)
                    .Select(agent => new AgentStatus { Look = agent.Look, Work = WorkOf(agent, now) })
                    .ToList(),
            };
        }

        // Notes which agents of a session are running
        // Input: session, event, current time
        // Output: none
        private static void FollowAgents(Session session, HookEvent hook, DateTime now)
        {
            Agent agent;

            if (hook.Name == "SessionEnd" || hook.Name == "Interrupt")
            {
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
                if (!agent.IsRunning)
                {
                    agent.Look = FreeLook(session);
                }
                agent.Order = hook.Order;
                agent.LastNews = now;
                agent.IsRunning = hook.Name != "SubagentStop";
                agent.IsToolRunning = hook.Name == "PreToolUse" || hook.Name == "PermissionRequest";
                if (hook.Tool != "")
                {
                    agent.Tool = hook.Tool;
                }
            }
        }

        // Finds the first look that no running agent of a session has
        // Input: session
        // Output: look, from 0
        private static int FreeLook(Session session)
        {
            int look = 0;

            while (session.Agents.Values.Any(agent => agent.IsRunning && agent.Look == look))
            {
                look++;
            }
            return look;
        }

        // Works out what an agent is busy with
        // Input: agent, current time
        // Output: work
        private static Work WorkOf(Agent agent, DateTime now)
        {
            // Most tools end within a moment, so their work stays visible a little longer.
            if (agent.Tool == "" || (!agent.IsToolRunning && now - agent.LastNews > TimeSpan.FromSeconds(3)))
            {
                return Work.Think;
            }
            switch (agent.Tool)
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
                case "PermissionRequest":
                    return Mood.Waiting;
                case "Notification":
                    return MoodAfterNote(hook.Note);
                case "Stop":
                    return Mood.Done;
                case "StopFailure":
                    return Mood.Failed;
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
