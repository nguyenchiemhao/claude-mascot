using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.Script.Serialization;

namespace ClaudeMascot
{
    // The few facts the mascot needs from one Claude Code hook call.
    // Prompts, commands and results are left out on purpose.
    internal class HookEvent
    {
        private const int FieldCount = 11;

        public string Name = "";
        public string Session = "";
        public string Tool = "";
        public string Note = "";
        public string Agent = "";
        public string Folder = "";
        public string AgentType = "";

        // Kind of app that runs the session, and its own id for the session
        public string Host = "";
        public string HostSession = "";
        public int App;
        public long Order;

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
                Order = order,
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

            if (parts.Length != FieldCount
                || !long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out order)
                || !int.TryParse(parts[8], NumberStyles.None, CultureInfo.InvariantCulture, out app))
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
            };
        }

        // Writes the event as one line for the running mascot
        // Input: none
        // Output: text
        public string ToText()
        {
            return string.Join("\t", Order.ToString(CultureInfo.InvariantCulture), Name, Session, Tool, Note, Agent, Folder, AgentType, App.ToString(CultureInfo.InvariantCulture), Host, HostSession);
        }

        // Reads one text field
        // Input: fields, field name
        // Output: value without tabs, empty when missing
        private static string Read(Dictionary<string, object> fields, string name)
        {
            object value;

            fields.TryGetValue(name, out value);
            return (value as string ?? "").Replace('\t', ' ');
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
