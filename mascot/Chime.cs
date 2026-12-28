using System;
using System.IO;
using System.Media;

namespace ClaudeMascot
{
    // A quiet two-note sound for the moment when Claude needs the user.
    internal static class Chime
    {
        private const int Rate = 22050;
        private const double NoteSeconds = 0.16;
        private const double Volume = 0.12;
        private static readonly double[] Notes = { 659.3, 880 };
        private static readonly string OffFile = Path.Combine(Log.Folder, "sound-off.txt");
        private static readonly SoundPlayer Player = new SoundPlayer(new MemoryStream(CreateWave()));

        // Tells whether the sound is on
        // Input: none
        // Output: boolean
        public static bool IsEnabled()
        {
            return !File.Exists(OffFile);
        }

        // Turns the sound on or off, also for the next start
        // Input: enabled
        // Output: none
        public static void SetEnabled(bool enabled)
        {
            if (enabled)
            {
                File.Delete(OffFile);
                Play();
                return;
            }
            Directory.CreateDirectory(Log.Folder);
            File.WriteAllText(OffFile, "");
        }

        // Plays the sound unless it is off
        // Input: none
        // Output: none
        public static void Play()
        {
            if (IsEnabled())
            {
                Player.Play();
            }
        }

        // Creates the notes as a 16-bit mono WAV file
        // Input: none
        // Output: file content
        private static byte[] CreateWave()
        {
            int perNote = (int)(Rate * NoteSeconds);
            int size = Notes.Length * perNote * 2;

            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                writer.Write("RIFF".ToCharArray());
                writer.Write(36 + size);
                writer.Write("WAVEfmt ".ToCharArray());
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(Rate);
                writer.Write(Rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write("data".ToCharArray());
                writer.Write(size);
                foreach (double note in Notes)
                {
                    for (int i = 0; i < perNote; i++)
                    {
                        // Each note swells and fades, so that nothing clicks.
                        double loudness = Math.Sin(Math.PI * i / perNote) * Volume;

                        writer.Write((short)(Math.Sin(2 * Math.PI * note * i / Rate) * loudness * short.MaxValue));
                    }
                }
                writer.Flush();
                return stream.ToArray();
            }
        }
    }
}
