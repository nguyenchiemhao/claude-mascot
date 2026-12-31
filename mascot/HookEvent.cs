using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace ClaudeMascot
{
    // The few facts the mascot needs from one Claude Code hook call.
    // Prompts, commands and results are left out on purpose; only questions to the
    // user and the steps of the work are taken, to show them.
    internal class HookEvent
    {
        private const int FieldCount = 20;
        private const int LongestQuestion = 200;
        private const string BackAt = ", back at ";

        public string Name = "";
        public string Session = "";
        public string Tool = "";
        public string Note = "";
        public string Agent = "";
        public string Folder = "";
        public string AgentType = "";

        // Whole path of the project, empty for a cloud session
        public string Path = "";

        // Kind of app that runs the session, and its own id for the session
        public string Host = "";
        public string HostSession = "";
        public int App;
        public long Order;

        // What Claude asks the user, empty for every other call
        public string Question = "";

        // Change in the steps of the work, for the class Steps
        public string Change = "";

        // What a shell command is good for, for the class Command
        public string Job = "";

        // Word about a usage limit that has stopped the work, empty for all else
        public string Limit = "";

        // Organization that pays for the session, empty for the one that Claude Code is
        // signed in to
        public string Org = "";

        // Name of the account of that organization, empty when unknown
        public string Account = "";

        // Commands and other tasks that go on without Claude, null when the event does not tell
        public List<BackgroundTask> BackgroundTasks;

        // Tokens in the memory of the session, 0 when unknown
        public int Context;

        // Log of the session; only the hook itself reads it
        public string LogFile = "";

        // Reads the JSON that Claude Code gives to a hook
        // Input: JSON text, order (grows with time)
        // Output: event, or null when the text is not a hook call
        public static HookEvent FromJson(string json, long order)
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            Dictionary<string, object> fields;

            try
            {
                fields = serializer.DeserializeObject(json) as Dictionary<string, object>;
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
            if (fields == null)
            {
                return null;
            }
            return new HookEvent
            {
                Name = Read(fields, "hook_event_name"),
                Session = Read(fields, "session_id"),
                Tool = Read(fields, "tool_name"),
                Note = Read(fields, "notification_type"),
                Agent = Read(fields, "agent_id"),
                AgentType = Read(fields, "agent_type"),
                Folder = LastPart(Read(fields, "cwd")),
                Path = Read(fields, "cwd"),
                Order = order,
                Question = ReadQuestion(fields),
                Change = ReadChange(fields),
                Job = ReadJob(fields),
                Limit = ReadLimit(fields),
                BackgroundTasks = BackgroundTask.Read(fields),
                LogFile = Read(fields, "transcript_path"),
            };
        }

        // Reads what ToText wrote
        // Input: text
        // Output: event, or null when the text is damaged
        public static HookEvent FromText(string text)
        {
            string[] parts = text.Split('\t');
            long order;
            int app;
            int context;

            if (parts.Length != FieldCount
                || !long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out order)
                || !int.TryParse(parts[8], NumberStyles.None, CultureInfo.InvariantCulture, out app)
                || !int.TryParse(parts[15], NumberStyles.None, CultureInfo.InvariantCulture, out context))
            {
                return null;
            }
            return new HookEvent
            {
                Order = order,
                Name = parts[1],
                Session = parts[2],
                Tool = parts[3],
                Note = parts[4],
                Agent = parts[5],
                Folder = parts[6],
                AgentType = parts[7],
                App = app,
                Host = parts[9],
                HostSession = parts[10],
                Question = parts[11],
                Path = parts[12],
                Change = parts[13],
                Job = parts[14],
                Context = context,
                Limit = parts[16],
                Org = parts[17],
                Account = parts[18],
                BackgroundTasks = BackgroundTask.FromText(parts[19]),
            };
        }

        // Writes the event as one line for the running mascot
        // Input: none
        // Output: text
        public string ToText()
        {
            return string.Join("\t", Order.ToString(CultureInfo.InvariantCulture), Name, Session, Tool, Note, Agent, Folder, AgentType, App.ToString(CultureInfo.InvariantCulture), Host, HostSession, Question, Path, Change, Job, Context.ToString(CultureInfo.InvariantCulture), Limit, Org, Account, BackgroundTask.ToText(BackgroundTasks));
        }

        // Reads one text field
        // Input: fields, field name
        // Output: value without tabs, empty when missing
        public static string Read(Dictionary<string, object> fields, string name)
        {
            object value;

            fields.TryGetValue(name, out value);
            return (value as string ?? "").Replace('\t', ' ');
        }

        // Finds the question to the user in the input of the tools that ask one: the
        // question tool, and the next-step box of the desktop app
        // Input: fields of the hook call
        // Output: question in one line, empty when there is none
        private static string ReadQuestion(Dictionary<string, object> fields)
        {
            string tool = Read(fields, "tool_name");
            Dictionary<string, object> input = ReadPart(fields, "tool_input") as Dictionary<string, object>;
            object[] questions;
            Dictionary<string, object> first;
            string text = "";

            if (input == null)
            {
                return "";
            }
            if (tool.EndsWith("__wrap_up", StringComparison.Ordinal))
            {
                text = Read(input, "ask");
            }
            if (tool == "AskUserQuestion")
            {
                questions = ReadPart(input, "questions") as object[] ?? new object[0];
                first = questions.Length > 0 ? questions[0] as Dictionary<string, object> : null;
                text = first == null ? "" : Read(first, "question");
                text = text != "" && questions.Length > 1 ? "(1/" + questions.Length + ") " + text : text;
            }
            text = text.Replace('\r', ' ').Replace('\n', ' ').Trim();
            return text.Length > LongestQuestion ? text.Substring(0, LongestQuestion) + "\u2026" : text;
        }

        // Finds a change in the steps of the work
        // Input: fields of the hook call
        // Output: change for the class Steps, empty when there is none
        private static string ReadChange(Dictionary<string, object> fields)
        {
            Dictionary<string, object> input = ReadPart(fields, "tool_input") as Dictionary<string, object>;

            // Before that the call can still be refused. An agent has its own list.
            if (input == null || Read(fields, "hook_event_name") != "PostToolUse" || Read(fields, "agent_id") != "")
            {
                return "";
            }
            return Steps.ReadChange(Read(fields, "tool_name"), input, ReadPart(fields, "tool_response") as Dictionary<string, object>);
        }

        // Finds out what a shell command is good for
        // Input: fields of the hook call
        // Output: word of the class Command, empty for all other calls
        private static string ReadJob(Dictionary<string, object> fields)
        {
            string tool = Read(fields, "tool_name");
            Dictionary<string, object> input = ReadPart(fields, "tool_input") as Dictionary<string, object>;
            Dictionary<string, object> answer = ReadPart(fields, "tool_response") as Dictionary<string, object>;
            bool hasRun = Read(fields, "hook_event_name") == "PostToolUse" && answer != null;

            if (input == null || (tool != "Bash" && tool != "PowerShell"))
            {
                return "";
            }
            return Command.JobOf(Read(input, "command"), hasRun ? Read(answer, "stdout") + "\n" + Read(answer, "stderr") : null);
        }

        // Words why a usage limit has stopped the work, and when it can go on
        // Input: fields of the hook call
        // Output: text, empty when something else has happened
        private static string ReadLimit(Dictionary<string, object> fields)
        {
            Match reset;

            if (Read(fields, "hook_event_name") != "StopFailure" || Read(fields, "error") != "rate_limit")
            {
                return "";
            }
            // shortcut: only the message for the user has the time, such as "resets 7:30pm
            // (Asia/Tokyo)"; if its words change, the time is missing.
            reset = Regex.Match(Read(fields, "last_assistant_message"), @"\bresets ([\w:, ]{1,30})");
            return "limit reached" + (reset.Success ? BackAt + reset.Groups[1].Value.Trim() : "");
        }

        // Works out when a limit is over
        // Input: what ReadLimit wrote, when the limit has stopped the work
        // Output: time, null when it is not known
        public static DateTime? ResetOf(string limit, DateTime since)
        {
            // shortcut: takes the time zone of the message for the one of this PC, which
            // Claude Code uses; read the zone if that changes.
            DateTime start = since.ToLocalTime();
            string text = limit.Split(new[] { BackAt }, StringSplitOptions.None).Last();
            DateTime time;

            if (DateTime.TryParseExact(text, new[] { "h:mmtt", "htt" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out time))
            {
                time = start.Date + time.TimeOfDay;
                // The limit can end in the minute in which it stops the work.
                time = time < start.AddMinutes(-10) ? time.AddDays(1) : time;
            }
            else if (DateTime.TryParseExact(text, new[] { "MMM d, h:mmtt", "MMM d, htt" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out time))
            {
                time = time.AddYears(start.Year - time.Year);
                time = time < start.AddDays(-1) ? time.AddYears(1) : time;
            }
            else
            {
                return null;
            }
            return DateTime.SpecifyKind(time, DateTimeKind.Local).ToUniversalTime();
        }

        // Reads one field of any kind
        // Input: fields, field name
        // Output: value, null when missing
        public static object ReadPart(Dictionary<string, object> fields, string name)
        {
            object value;

            return fields.TryGetValue(name, out value) ? value : null;
        }

        // Shortens a path to its last folder
        // Input: path
        // Output: folder name
        public static string LastPart(string path)
        {
            string trimmed = path.TrimEnd('\\', '/');

            return trimmed.Substring(trimmed.LastIndexOfAny(new[] { '\\', '/' }) + 1);
        }
    }
}
