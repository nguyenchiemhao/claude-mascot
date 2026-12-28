using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Media;

namespace ClaudeMascot
{
    // Soft sounds for the moments when Claude needs the user or is done.
    internal static class Chime
    {
        // How one sound is built from struck notes
        private class Tune
        {
            // Frequencies, played one after the other
            public double[] Notes;
            public double Step;

            // Seconds until a note has lost most of its strength
            public double Decay;
            public double Attack = 0.006;

            // Second tone inside each note: how many times higher, how strong
            public double Overtone;
            public double OvertoneLevel;
        }

        private const int Rate = 44100;
        private const double FadeSeconds = 0.05;
        private const double MeowSeconds = 0.6;
        private static readonly Dictionary<string, Tune> Tunes = new Dictionary<string, Tune>
        {
            { "Bell", new Tune { Notes = new[] { 392.0, 523.3 }, Step = 0.18, Decay = 0.4, Overtone = 2, OvertoneLevel = 0.25 } },
            { "Marimba", new Tune { Notes = new[] { 261.6, 329.6, 392.0 }, Step = 0.12, Decay = 0.16, Overtone = 4, OvertoneLevel = 0.18 } },
            { "Harp", new Tune { Notes = new[] { 261.6, 329.6, 392.0, 523.3 }, Step = 0.09, Decay = 0.35, Overtone = 2, OvertoneLevel = 0.4 } },
            { "Lullaby", new Tune { Notes = new[] { 392.0, 329.6, 261.6 }, Step = 0.28, Decay = 0.4, Attack = 0.04, Overtone = 3, OvertoneLevel = 0.06 } },
        };
        // Tunes for finished work, played on the chosen instrument: a frequency and its
        // time for each note; notes at the same time are a chord
        private static readonly Dictionary<string, double[,]> Cheers = new Dictionary<string, double[,]>
        {
            { "Fanfare", new[,] { { 392.0, 0 }, { 392.0, 0.11 }, { 392.0, 0.22 }, { 523.3, 0.33 }, { 659.3, 0.55 }, { 523.3, 0.72 }, { 659.3, 0.72 }, { 784.0, 0.72 } } },
            { "Sparkle", new[,] { { 523.3, 0 }, { 659.3, 0.07 }, { 784.0, 0.14 }, { 1046.5, 0.21 }, { 1318.5, 0.28 }, { 784.0, 0.45 }, { 1046.5, 0.45 } } },
            { "Gentle", new[,] { { 523.3, 0 }, { 392.0, 0.14 }, { 329.6, 0.28 }, { 261.6, 0.42 }, { 392.0, 0.42 } } },
        };
        private static SoundPlayer player;

        // Plays a sound, or nothing for "Off"
        // Input: name, loudness (0 to 1), tune of finished work or empty
        // Output: none
        public static void Play(string name, double loudness, string cheer)
        {
            if (Tunes.ContainsKey(name) && (cheer == "" || Cheers.ContainsKey(cheer)))
            {
                PlayFile(CreateWave(name, loudness, cheer));
            }
        }

        // Plays a WAV file in the background
        // Input: file content
        // Output: none
        public static void PlayFile(byte[] file)
        {
            player = new SoundPlayer(new MemoryStream(file));
            player.Play();
        }

        // Creates the voice of the cat as a WAV file
        // Input: loudness (0 to 1)
        // Output: file content
        public static byte[] CreateMeow(double loudness)
        {
            return CreateFile(CreateMeowSamples(), loudness);
        }

        // Creates a sound as a 16-bit mono WAV file
        // Input: name, loudness (0 to 1), tune of finished work or empty
        // Output: file content
        public static byte[] CreateWave(string name, double loudness, string cheer)
        {
            return CreateFile(CreateSamples(Tunes[name], cheer), loudness);
        }

        // Writes samples as a WAV file
        // Input: samples of any strength, loudness (0 to 1)
        // Output: file content
        private static byte[] CreateFile(double[] samples, double loudness)
        {
            double scale = loudness * short.MaxValue / samples.Max(sample => Math.Abs(sample));
            int size = samples.Length * 2;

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
                foreach (double sample in samples)
                {
                    writer.Write((short)(sample * scale));
                }
                writer.Flush();
                return stream.ToArray();
            }
        }

        // Sings a meow: the pitch rises and falls while the mouth opens and closes
        // Input: none
        // Output: samples of any strength
        private static double[] CreateMeowSamples()
        {
            double[] samples = new double[(int)(MeowSeconds * Rate)];
            double turns = 0;

            for (int i = 0; i < samples.Length; i++)
            {
                double part = (double)i / samples.Length;
                double open = Math.Sin(Math.PI * Math.Pow(part, 0.7));
                double pitch = 480 + 260 * open;
                double mouth = 700 + 1100 * open;

                turns += pitch / Rate;
                for (int tone = 1; tone <= 6; tone++)
                {
                    double distance = (tone * pitch - mouth) / 600;

                    samples[i] += open * (Math.Exp(-distance * distance) + 0.1) * Math.Sin(2 * Math.PI * tone * turns);
                }
            }
            return samples;
        }

        // Lets all notes of a tune ring into each other
        // Input: tune, tune of finished work to play instead or empty
        // Output: samples of any strength
        private static double[] CreateSamples(Tune tune, string cheer)
        {
            double[,] notes = cheer == "" ? null : Cheers[cheer];
            int count = notes == null ? tune.Notes.Length : notes.GetLength(0);
            double last = notes == null ? (count - 1) * tune.Step : notes[count - 1, 1];
            double seconds = last + tune.Decay * 4;
            double[] samples = new double[(int)(seconds * Rate)];

            for (int n = 0; n < count; n++)
            {
                double note = notes == null ? tune.Notes[n] : notes[n, 0];
                double start = notes == null ? n * tune.Step : notes[n, 1];

                for (int i = (int)(start * Rate); i < samples.Length; i++)
                {
                    double time = (double)i / Rate - start;
                    double angle = 2 * Math.PI * note * time;
                    double strength = Math.Max(0, Math.Min(1, time / tune.Attack)) * Math.Exp(-time / tune.Decay);

                    // High tones die away first, as in a real instrument.
                    samples[i] += strength * (Math.Sin(angle) + tune.OvertoneLevel * Math.Exp(-time * 2 / tune.Decay) * Math.Sin(angle * tune.Overtone));
                }
            }
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] *= Math.Min(1, (samples.Length - 1 - i) / (FadeSeconds * Rate));
            }
            return samples;
        }
    }
}
