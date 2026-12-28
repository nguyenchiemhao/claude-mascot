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

    // State of one session
    internal class Status
    {
        public Mood Mood;
        public string Folder = "";
        public string Tool = "";
        public DateTime Since;
        public long Order;
    }

    // Follows all Claude sessions on this PC through their hook events.
    internal class Sessions
    {
        private static readonly Status Nothing = new Status();
        private readonly Dictionary<string, Status> all = new Dictionary<string, Status>();

        // Updates a session with one event
        // Input: event, current time
        // Output: none
        public void Apply(HookEvent hook, DateTime now)
        {
            Status status;
            Mood? mood;

            if (!all.TryGetValue(hook.Session, out status))
            {
                status = new Status();
                all.Add(hook.Session, status);
            }
            // Hooks run side by side, so an older event can arrive last.
            if (hook.Order < status.Order)
            {
                return;
            }
            mood = MoodAfter(hook, status);
            if (mood == null)
            {
                return;
            }
            if (mood == Mood.Waiting && status.Mood != Mood.Waiting)
            {
                status.Tool = hook.Tool;
            }
            status.Order = hook.Order;
            status.Mood = mood.Value;
            status.Folder = hook.Folder;
            status.Since = now;
        }

        // Finds the session that matters most right now
        // Input: current time
        // Output: its status, idle when nothing happens
        public Status Current(DateTime now)
        {
            foreach (string key in all.Keys.Where(key => now - all[key].Since > LongestStay(Mood.Waiting)).ToList())
            {
                all.Remove(key);
            }
            return all.Values
                .Where(status => now - status.Since <= LongestStay(status.Mood))
                .OrderByDescending(status => status.Mood)
                .ThenByDescending(status => status.Since)
                .FirstOrDefault() ?? Nothing;
        }

        // Works out what an event means for a session
        // Input: event, status before it
        // Output: new mood, or null when nothing changes
        private static Mood? MoodAfter(HookEvent hook, Status status)
        {
            bool isWaiting = status.Mood == Mood.Waiting;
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
                        return status.Tool == "" || status.Tool == hook.Tool ? Mood.Working : (Mood?)null;
                    }
                    return isAgent ? (Mood?)null : Mood.Working;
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
                    return status.Mood == Mood.Done ? (Mood?)null : Mood.Idle;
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
                    return TimeSpan.FromHours(12);
            }
        }
    }
}
