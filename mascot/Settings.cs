using System;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace ClaudeMascot
{
    // One choice of the user; the menu shows the same words.
    internal class Setting
    {
        public readonly string Name;
        public readonly string[] Options;
        public string Value;

        // True when several options can be on; the value lists them with commas
        public bool IsList;

        // Tells whether an option is on
        // Input: option
        // Output: boolean
        public bool IsOn(string option)
        {
            return IsList ? Value.Split(',').Contains(option) : Value == option;
        }

        // Turns an option of a list on or off
        // Input: option
        // Output: none
        public void Toggle(string option)
        {
            Value = string.Join(",", Options.Where(other => IsOn(other) != (other == option)));
        }

        // Tells whether a value can be used
        // Input: value
        // Output: boolean
        public bool IsValid(string value)
        {
            return Options.Contains(value) || (IsList && value.Split(',').All(part => part == "" || Options.Contains(part)));
        }

        // Creates a setting
        // Input: name, value at first, all options
        // Output: none
        public Setting(string name, string value, params string[] options)
        {
            Name = name;
            Value = value;
            Options = options;
        }
    }

    // What the user can change in the tray menu.
    internal class Settings
    {
        private static readonly Pose[] RestPoses = { Pose.Sit, Pose.Coffee, Pose.Beach, Pose.Music, Pose.Fish, Pose.Sleep };
        public readonly Setting Size = new Setting("Size", "100%", "75%", "100%", "125%", "150%", "200%");
        public readonly Setting Sound = new Setting("Sound", "Harp", "Harp", "Bell", "Marimba", "Lullaby", "Off");
        public readonly Setting Cheer = new Setting("Cheering sound", "Sparkle", "Sparkle", "Fanfare", "Gentle", "Off");
        public readonly Setting Volume = new Setting("Volume", "Normal", "Quiet", "Normal", "Loud");
        public readonly Setting Rest = new Setting("Free time", "By the hour", "By the hour", "Coffee", "Beach", "Music", "Fishing", "Sleep");

        public readonly Setting Ways = new Setting("Coming and leaving", "Jump,Spin,Portal,Balloon,Smoke,Ufo", "Jump", "Spin", "Portal", "Balloon", "Smoke", "Ufo") { IsList = true };

        // Claude Code sums up a session at about 367k tokens, or earlier in a small model.
        public readonly Setting PaperPile = new Setting("Paper pile", "Full at 370k", "Full at 170k", "Full at 370k", "Full at 950k", "Off");

        // Tells whether to draw the usage of an account
        // Input: percent left
        // Output: boolean
        public bool IsUsageShown(int left)
        {
            return Usage.Value == "Always" || (Usage.Value != "Off" && left < 50);
        }

        // Gets how mascots may come and leave
        public Way[] ChosenWays
        {
            get { return Ways.Options.Where(Ways.IsOn).Select(name => (Way)Enum.Parse(typeof(Way), name)).ToArray(); }
        }

        // Tells how high the paper pile of a session is
        // Input: tokens in its memory
        // Output: 0 to 1, 0 without a pile
        public float FillOf(int tokens)
        {
            return PaperPile.Value == "Off" ? 0 : Math.Min(1, tokens / (1000f * int.Parse(PaperPile.Value.Substring("Full at ".Length).TrimEnd('k'), CultureInfo.InvariantCulture)));
        }

        public readonly Setting Usage = new Setting("Usage", "Always", "Always", "Below 50%", "Off");
        public readonly Setting Weather = new Setting("Weather", Sky.BySeason, Sky.BySeason, Sky.Auto, "Rain", "Snow", "Hanoi", "Da Nang", "Ho Chi Minh City", "Singapore", "Tokyo", "London", "New York", Sky.Off);

        public const string NoBreak = "Off";
        public readonly Setting Break = new Setting("Break reminder", "After 90 minutes", "After 90 minutes", NoBreak);

        public readonly Setting Awake = new Setting("Keep the PC awake", "While Claude works", "While Claude works", "Off");

        public readonly Setting Side = new Setting("Side", "Right", "Right", "Left");
        public readonly Setting Hotkey = new Setting("Hotkey", "Ctrl+Alt+J", "Ctrl+Alt+J", "Ctrl+Alt+M", "Ctrl+Shift+F12", "Off");

        public readonly Setting Cloud = new Setting("Cloud sessions", "Off", "Off", "On");

        // Tells whether to follow cloud sessions
        public bool IsCloudOn
        {
            get { return Cloud.Value == "On"; }
        }

        // Tells whether the mascots stand at the left end of the taskbar
        public bool IsLeft
        {
            get { return Side.Value == "Left"; }
        }

        // Splits the hotkey into what Windows wants to know
        // Input: none
        // Output: true when there is one; its modifiers, its key code
        public bool TryGetHotkey(out uint modifiers, out uint key)
        {
            string[] parts = Hotkey.Value.Split('+');
            Keys code;

            modifiers = (parts.Contains("Alt") ? Native.MOD_ALT : 0) | (parts.Contains("Ctrl") ? Native.MOD_CONTROL : 0) | (parts.Contains("Shift") ? Native.MOD_SHIFT : 0);
            key = modifiers != 0 && Enum.TryParse(parts.Last(), out code) ? (uint)code : 0;
            return key != 0;
        }

        // Lists the settings in the order of the menu
        public Setting[] All
        {
            get { return new[] { Side, Size, Sound, Cheer, Volume, Rest, Ways, PaperPile, Usage, Weather, Break, Awake, Hotkey, Cloud }; }
        }

        // Gets the size, 1 for 100%
        public float Scale
        {
            get { return int.Parse(Size.Value.TrimEnd('%'), CultureInfo.InvariantCulture) / 100f; }
        }

        // Gets how loud the sound is, 0 to 1
        public double Loudness
        {
            get { return Volume.Value == "Quiet" ? 0.08 : Volume.Value == "Loud" ? 0.4 : 0.18; }
        }

        // Gets the chosen rest, Sit to follow the time of day
        public Pose RestPose
        {
            get { return RestPoses[Array.IndexOf(Rest.Options, Rest.Value)]; }
        }

        // Writes one line for each setting
        // Input: none
        // Output: text
        public string ToText()
        {
            return string.Join(Environment.NewLine, All.Select(setting => setting.Name + "=" + setting.Value));
        }

        // Reads what ToText wrote; unknown values keep the default
        // Input: text
        // Output: settings
        public static Settings FromText(string text)
        {
            Settings settings = new Settings();

            foreach (string[] parts in text.Split('\n').Select(line => line.Trim().Split('=')).Where(parts => parts.Length == 2))
            {
                foreach (Setting setting in settings.All.Where(setting => setting.Name == parts[0] && setting.IsValid(parts[1])))
                {
                    setting.Value = parts[1];
                }
            }
            return settings;
        }
    }
}
