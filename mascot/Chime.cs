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
        private static readonly Dictionary<string, Tune> Tunes = new Dictionary<string, Tune>
        {
            { "Bell", new Tune { Notes = new[] { 392.0, 523.3 }, Step = 0.18, Decay = 0.4, Overtone = 2, OvertoneLevel = 0.25 } },
            { "Marimba", new Tune { Notes = new[] { 261.6, 329.6, 392.0 }, Step = 0.12, Decay = 0.16, Overtone = 4, OvertoneLevel = 0.18 } },
            { "Harp", new Tune { Notes = new[] { 261.6, 329.6, 392.0, 523.3 }, Step = 0.09, Decay = 0.35, Overtone = 2, OvertoneLevel = 0.4 } },
            { "Lullaby", new Tune { Notes = new[] { 392.0, 329.6, 261.6 }, Step = 0.28, Decay = 0.4, Attack = 0.04, Overtone = 3, OvertoneLevel = 0.06 } },
        };
        // Fanfare for finished work, on the chosen instrument: three quick notes, two
        // higher ones and a chord
        private static readonly double[] PartyNotes = { 392.0, 392.0, 392.0, 523.3, 659.3, 523.3, 659.3, 784.0 };
        private static readonly double[] PartyTimes = { 0, 0.11, 0.22, 0.33, 0.55, 0.72, 0.72, 0.72 };
        private static SoundPlayer player;

        // Plays a sound, or nothing for "Off"
        // Input: name, loudness (0 to 1), whether Claude is done
        // Output: none
        public static void Play(string name, double loudness, bool isDone)
        {
            if (Tunes.ContainsKey(name))
            {
                player = new SoundPlayer(new MemoryStream(CreateWave(name, loudness, isDone)));
                player.Play();
            }
        }

        // Creates a sound as a 16-bit mono WAV file
        // Input: name, loudness (0 to 1), whether Claude is done
        // Output: file content
        public static byte[] CreateWave(string name, double loudness, bool isDone)
        {
            double[] samples = CreateSamples(Tunes[name], isDone);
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

        // Lets all notes of a tune ring into each other
        // Input: tune, whether to play the fanfare on its instrument
        // Output: samples of any strength
        private static double[] CreateSamples(Tune tune, bool isParty)
        {
            double[] notes = isParty ? PartyNotes : tune.Notes;
            double[] times = isParty ? PartyTimes : tune.Notes.Select((note, i) => i * tune.Step).ToArray();
            double seconds = times.Last() + tune.Decay * 4;
            double[] samples = new double[(int)(seconds * Rate)];

            for (int n = 0; n < notes.Length; n++)
            {
                for (int i = (int)(times[n] * Rate); i < samples.Length; i++)
                {
                    double time = (double)i / Rate - times[n];
                    double angle = 2 * Math.PI * notes[n] * time;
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
