using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace ClaudeMascot
{
    // A command or another task that goes on without Claude.
    internal class BackgroundTask
    {
        private const char Between = '\u001e';
        private const char Inside = '\u001f';
        private const string NotTold = "-";
        private const int LongestName = 40;
        private const int MostDescribed = 3;
        private static readonly string[] Agents = { "subagent", "teammate" };
        private static readonly string[] Ends = { "completed", "failed", "killed" };

        public string Id = "";

        // True for a server or a watcher, which runs until somebody stops it
        public bool IsServer;
        public DateTime StartedAt;

        // Only in memory, like the steps of the work
        [ScriptIgnore]
        public string Name = "";

        // Finds the tasks that an event tells about: all of them at the end of a turn, or
        // the one that a command has just become. Agents send news of their own.
        // Input: fields of the hook call
        // Output: tasks, null when the event does not tell
        public static List<BackgroundTask> Read(Dictionary<string, object> fields)
        {
            object[] all = HookEvent.ReadPart(fields, "background_tasks") as object[];
            string name = HookEvent.Read(fields, "hook_event_name");
            Dictionary<string, object> input = HookEvent.ReadPart(fields, "tool_input") as Dictionary<string, object>;
            Dictionary<string, object> answer = HookEvent.ReadPart(fields, "tool_response") as Dictionary<string, object>;
            string id = answer == null ? "" : HookEvent.Read(answer, "backgroundTaskId");

            if (all != null)
            {
                return all.OfType<Dictionary<string, object>>()
                    .Where(task => !Agents.Contains(HookEvent.Read(task, "type")) && !Ends.Contains(HookEvent.Read(task, "status")))
                    .Select(task => Create(HookEvent.Read(task, "id"), task))
                    .ToList();
            }
            if (name == "PostToolUse" && id != "" && input != null)
            {
                return new List<BackgroundTask> { Create(id, input) };
            }
            return name == "Stop" ? new List<BackgroundTask>() : null;
        }

        // Describes one task without its command
        // Input: id, fields with the command and the description
        // Output: task
        private static BackgroundTask Create(string id, Dictionary<string, object> fields)
        {
            string command = HookEvent.Read(fields, "command");
            string name = HookEvent.Read(fields, "description");

            return new BackgroundTask { Id = id, IsServer = Command.IsServer(command, name), Name = name == command ? "" : Clean(name) };
        }

        // Makes a name fit in one short line
        // Input: text
        // Output: text
        private static string Clean(string text)
        {
            string line = Regex.Replace(text, @"[\s\p{Cc}]+", " ").Trim();

            return line.Length > LongestName ? line.Substring(0, LongestName) + "\u2026" : line;
        }

        // Writes tasks as one text without tabs
        // Input: tasks or null
        // Output: text
        public static string ToText(List<BackgroundTask> tasks)
        {
            return tasks == null ? NotTold : string.Join(Between.ToString(), tasks.Select(task => string.Join(Inside.ToString(), task.Id, task.IsServer ? "1" : "", task.Name)));
        }

        // Reads what ToText wrote
        // Input: text
        // Output: tasks or null
        public static List<BackgroundTask> FromText(string text)
        {
            return text == NotTold ? null : text.Split(Between)
                .Select(task => task.Split(Inside))
                .Where(parts => parts.Length == 3)
                .Select(parts => new BackgroundTask { Id = parts[0], IsServer = parts[1] != "", Name = parts[2] })
                .ToList();
        }

        // Names tasks with the time that they have run
        // Input: tasks, current time
        // Output: text
        public static string Describe(List<BackgroundTask> tasks, DateTime now)
        {
            string between = tasks.Count == 1 ? ", " : " ";
            string rest = tasks.Count > MostDescribed ? ", " + (tasks.Count - MostDescribed) + " more" : "";

            return string.Join(", ", tasks.Take(MostDescribed).Select(task => (task.Name != "" ? task.Name : task.IsServer ? "server" : "background task") + between + MascotArt.Describe(now - task.StartedAt))) + rest;
        }
    }
}
