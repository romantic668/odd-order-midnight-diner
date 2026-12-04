using System;
using UnityEngine;

namespace OddOrder
{
    /// <summary>Every sound the game can play. Recorded clips can replace any of these via GameDatabase.audio.</summary>
    public enum Sfx
    {
        UiTap, UiBack, Select, AddPop, AddPour, CookDone, DishReady, Serve, Coin, Perfect, Mistake,
        DoorBell, Chirp, Walkout, EventSting, PowerDown, PowerUp, Shutter, Critter, Shoo, Swap, Star,
        ShiftComplete, Sparkle, LoopSizzle, LoopFry, LoopBubble,
        // Added with the audio pass. Appended at the end so existing GameDatabase overrides keep their meaning.
        /// <summary>A customer's order ticket prints at the counter.</summary>
        OrderTaken,
        /// <summary>A waiting customer is running low on patience.</summary>
        Hurry,
        CustomerHappy, CustomerUpset,
        /// <summary>Tip coins land in the jar.</summary>
        TipJar,
        /// <summary>Surprise rush: the counter bell.</summary>
        RushBell,
        CriticSting,
        /// <summary>An event is over and things are back to normal.</summary>
        EventEnd,
        /// <summary>Settings switches and sliders.</summary>
        Toggle
    }

    /// <summary>Which music bed is wanted: calm menus and results, or the shift itself.</summary>
    public enum MusicScene { Menu, Shift }

    /// <summary>
    /// PLACEHOLDER AUDIO. Synthesises every sound effect and a short looping music bed in code
    /// so the prototype ships with zero audio files. Replace with recorded audio in an art pass.
    /// </summary>
    public static class ProceduralAudio
    {
        private const int Rate = 22050;
        private enum Wave { Sine, Triangle, Soft }

        public static bool IsLoop(Sfx id) => id == Sfx.LoopSizzle || id == Sfx.LoopFry || id == Sfx.LoopBubble;

        public static AudioClip Build(Sfx id)
        {
            float[] b;
            switch (id)
            {
                case Sfx.UiTap:
                    b = Buffer(0.09f); Tone(b, 0f, 0.08f, 660f, 900f, 0.35f, Wave.Sine); break;
                case Sfx.UiBack:
                    b = Buffer(0.1f); Tone(b, 0f, 0.09f, 560f, 380f, 0.35f, Wave.Sine); break;
                case Sfx.Select:
                    b = Buffer(0.2f); Tone(b, 0f, 0.08f, 700f, 700f, 0.3f, Wave.Triangle); Tone(b, 0.07f, 0.12f, 1050f, 1050f, 0.3f, Wave.Triangle); break;
                case Sfx.AddPop:
                    b = Buffer(0.14f); Tone(b, 0f, 0.1f, 280f, 920f, 0.5f, Wave.Sine); Noise(b, 0f, 0.02f, 0.15f, 0.6f, 1); break;
                case Sfx.AddPour:
                    b = Buffer(0.36f); Tone(b, 0f, 0.32f, 380f, 760f, 0.25f, Wave.Sine, 0.03f, 1f, 22f, 0.12f); Noise(b, 0f, 0.3f, 0.12f, 0.25f, 2); break;
                case Sfx.CookDone:
                    b = Buffer(0.7f); Tone(b, 0f, 0.65f, 1320f, 1320f, 0.3f, Wave.Sine, 0.002f, 3f); Tone(b, 0f, 0.5f, 1980f, 1980f, 0.14f, Wave.Sine, 0.002f, 3f); break;
                case Sfx.DishReady:
                    b = Buffer(0.6f); Arp(b, new[] { 84, 88, 91 }, 0.08f, 0.32f, 0.26f, Wave.Sine); break;
                case Sfx.Serve:
                    b = Buffer(0.3f); Noise(b, 0f, 0.26f, 0.2f, 0.35f, 3); Tone(b, 0.02f, 0.22f, 420f, 880f, 0.18f, Wave.Sine, 0.04f); break;
                case Sfx.Coin:
                    b = Buffer(0.45f); Tone(b, 0f, 0.08f, 1568f, 1568f, 0.28f, Wave.Soft); Tone(b, 0.07f, 0.36f, 2093f, 2093f, 0.28f, Wave.Soft, 0.002f, 2.5f); break;
                case Sfx.Perfect:
                    b = Buffer(0.9f); Arp(b, new[] { 84, 88, 91, 96 }, 0.085f, 0.5f, 0.24f, Wave.Sine); break;
                case Sfx.Mistake:
                    b = Buffer(0.28f); Tone(b, 0f, 0.24f, 230f, 150f, 0.4f, Wave.Triangle, 0.005f, 1.5f); break;
                case Sfx.DoorBell:
                    b = Buffer(0.8f); Tone(b, 0f, 0.4f, 988f, 988f, 0.25f, Wave.Sine, 0.003f, 2.5f); Tone(b, 0.24f, 0.5f, 784f, 784f, 0.25f, Wave.Sine, 0.003f, 2.5f); break;
                case Sfx.Chirp:
                    b = Buffer(0.2f); Tone(b, 0f, 0.07f, 480f, 640f, 0.3f, Wave.Triangle); Tone(b, 0.08f, 0.1f, 620f, 520f, 0.3f, Wave.Triangle); break;
                case Sfx.Walkout:
                    b = Buffer(0.7f); Arp(b, new[] { 69, 65, 60 }, 0.17f, 0.3f, 0.26f, Wave.Triangle); break;
                case Sfx.EventSting:
                    b = Buffer(0.7f); Tone(b, 0f, 0.2f, 392f, 392f, 0.26f, Wave.Soft, 0.01f, 1.2f, 9f, 0.04f); Tone(b, 0.18f, 0.48f, 587f, 587f, 0.26f, Wave.Soft, 0.01f, 1.6f, 9f, 0.04f); break;
                case Sfx.PowerDown:
                    b = Buffer(0.8f); Tone(b, 0f, 0.75f, 620f, 70f, 0.35f, Wave.Triangle, 0.01f, 1f); break;
                case Sfx.PowerUp:
                    b = Buffer(0.8f); Tone(b, 0f, 0.45f, 90f, 720f, 0.3f, Wave.Triangle, 0.02f, 0.8f); Tone(b, 0.42f, 0.35f, 1320f, 1320f, 0.2f, Wave.Sine, 0.002f, 2.5f); break;
                case Sfx.Shutter:
                    b = Buffer(0.16f); Noise(b, 0f, 0.035f, 0.5f, 0.7f, 4); Noise(b, 0.07f, 0.05f, 0.4f, 0.5f, 5); break;
                case Sfx.Critter:
                    b = Buffer(0.4f);
                    for (int i = 0; i < 6; i++) Tone(b, i * 0.055f, 0.04f, 1500f + (i % 2) * 500f, 2000f - (i % 3) * 200f, 0.22f, Wave.Triangle);
                    break;
                case Sfx.Shoo:
                    b = Buffer(0.3f); Noise(b, 0f, 0.26f, 0.28f, 0.2f, 6); Tone(b, 0f, 0.2f, 900f, 300f, 0.15f, Wave.Sine); break;
                case Sfx.Swap:
                    b = Buffer(0.4f); Tone(b, 0f, 0.3f, 420f, 840f, 0.22f, Wave.Triangle, 0.02f); Tone(b, 0.05f, 0.3f, 840f, 420f, 0.22f, Wave.Triangle, 0.02f); break;
                case Sfx.Star:
                    b = Buffer(0.6f); Tone(b, 0f, 0.55f, 1760f, 1760f, 0.24f, Wave.Sine, 0.002f, 3f); Tone(b, 0.03f, 0.45f, 2637f, 2637f, 0.14f, Wave.Sine, 0.002f, 3f); break;
                case Sfx.ShiftComplete:
                    b = Buffer(1.6f); Arp(b, new[] { 72, 76, 79, 84 }, 0.13f, 0.5f, 0.2f, Wave.Soft);
                    foreach (int n in new[] { 72, 76, 79, 84 }) Tone(b, 0.56f, 1f, Midi(n), Midi(n), 0.11f, Wave.Soft, 0.01f, 1.4f);
                    break;
                case Sfx.Sparkle:
                    b = Buffer(0.5f);
                    for (int i = 0; i < 5; i++) Tone(b, i * 0.07f, 0.16f, Midi(91 + (i * 5) % 12), Midi(91 + (i * 5) % 12), 0.16f, Wave.Sine, 0.002f, 3f);
                    break;
                case Sfx.OrderTaken:
                    b = Buffer(0.5f);
                    Noise(b, 0f, 0.035f, 0.3f, 0.8f, 21); Noise(b, 0.05f, 0.035f, 0.3f, 0.8f, 22); Noise(b, 0.1f, 0.035f, 0.3f, 0.8f, 23);
                    Tone(b, 0.17f, 0.3f, 1175f, 1175f, 0.22f, Wave.Sine, 0.002f, 3f);
                    break;
                case Sfx.Hurry:
                    b = Buffer(0.3f); Tone(b, 0f, 0.05f, 880f, 880f, 0.28f, Wave.Triangle, 0.002f, 1.5f); Tone(b, 0.13f, 0.05f, 880f, 880f, 0.28f, Wave.Triangle, 0.002f, 1.5f); break;
                case Sfx.CustomerHappy:
                    b = Buffer(0.45f); Arp(b, new[] { 76, 80, 83 }, 0.07f, 0.22f, 0.22f, Wave.Soft); break;
                case Sfx.CustomerUpset:
                    b = Buffer(0.5f); Tone(b, 0f, 0.42f, 340f, 190f, 0.3f, Wave.Triangle, 0.01f, 1.4f, 7f, 0.03f); break;
                case Sfx.TipJar:
                    b = Buffer(0.6f);
                    Tone(b, 0f, 0.2f, 2349f, 2349f, 0.16f, Wave.Soft, 0.001f, 3.5f); Noise(b, 0f, 0.012f, 0.3f, 0.9f, 24);
                    Tone(b, 0.08f, 0.25f, 3136f, 3136f, 0.16f, Wave.Soft, 0.001f, 3.5f); Noise(b, 0.08f, 0.012f, 0.3f, 0.9f, 25);
                    Tone(b, 0.17f, 0.3f, 2637f, 2637f, 0.16f, Wave.Soft, 0.001f, 3.5f); Noise(b, 0.17f, 0.012f, 0.3f, 0.9f, 26);
                    break;
                case Sfx.RushBell:
                    b = Buffer(1f);
                    Tone(b, 0f, 0.5f, 1568f, 1568f, 0.24f, Wave.Sine, 0.001f, 3f); Tone(b, 0f, 0.4f, 3136f, 3136f, 0.1f, Wave.Sine, 0.001f, 3f);
                    Tone(b, 0.22f, 0.7f, 1568f, 1568f, 0.24f, Wave.Sine, 0.001f, 3f); Tone(b, 0.22f, 0.5f, 3136f, 3136f, 0.1f, Wave.Sine, 0.001f, 3f);
                    break;
                case Sfx.CriticSting:
                    b = Buffer(1.1f);
                    Arp(b, new[] { 67, 71, 74, 79 }, 0.11f, 0.7f, 0.2f, Wave.Soft);
                    foreach (int n in new[] { 55, 62 }) Tone(b, 0.34f, 0.7f, Midi(n), Midi(n), 0.12f, Wave.Soft, 0.01f, 1.6f);
                    break;
                case Sfx.EventEnd:
                    b = Buffer(0.6f); Arp(b, new[] { 79, 74 }, 0.14f, 0.4f, 0.18f, Wave.Soft); break;
                case Sfx.Toggle:
                    b = Buffer(0.1f); Tone(b, 0f, 0.08f, 520f, 740f, 0.3f, Wave.Triangle); break;
                case Sfx.LoopSizzle:
                    b = Buffer(1.4f); Crackle(b, 0.16f, 0.75f, 70, 11); return ToClip(id.ToString(), MakeLoop(b, 0.15f));
                case Sfx.LoopFry:
                    b = Buffer(1.4f); Crackle(b, 0.2f, 0.4f, 120, 12); return ToClip(id.ToString(), MakeLoop(b, 0.15f));
                case Sfx.LoopBubble:
                    b = Buffer(1.6f); Noise(b, 0f, 1.6f, 0.05f, 0.06f, 13, false);
                    var rng = new System.Random(14);
                    for (int i = 0; i < 16; i++)
                    {
                        float f = 260f + (float)rng.NextDouble() * 420f;
                        Tone(b, (float)rng.NextDouble() * 1.4f, 0.09f, f, f * 1.7f, 0.17f, Wave.Sine, 0.01f);
                    }
                    return ToClip(id.ToString(), MakeLoop(b, 0.15f));
                default:
                    b = Buffer(0.1f); Tone(b, 0f, 0.08f, 600f, 600f, 0.3f, Wave.Sine); break;
            }
            return ToClip(id.ToString(), b);
        }

        /// <summary>
        /// A mellow 8-bar lo-fi loop (Dm9 - G13 - Cmaj9 - Am9) for the diner jukebox. The shift version has a
        /// beat and a melody; the menu version is slower and drumless (pads and a soft arpeggio) so the two
        /// can crossfade without clashing. Every voice wraps around the loop point, so both loop without a click.
        /// </summary>
        public static AudioClip BuildMusic(MusicScene scene = MusicScene.Shift) =>
            ToClip(scene == MusicScene.Menu ? "DinerMenuLoop" : "DinerLoop", BuildMusicSamples(scene));

        /// <summary>The synthesis itself: pure maths with no Unity objects, so it may run on a worker thread.</summary>
        public static float[] BuildMusicSamples(MusicScene scene)
        {
            bool menu = scene == MusicScene.Menu;
            float bpm = menu ? 70f : 84f;
            float beat = 60f / bpm;
            float bar = beat * 4f;
            int length = Mathf.RoundToInt(bar * 8f * Rate);
            var b = new float[length];

            int[][] chords =
            {
                new[] { 50, 53, 57, 60, 64 },
                new[] { 53, 57, 59, 64 },
                new[] { 52, 55, 59, 62 },
                new[] { 55, 59, 60, 64 }
            };
            int[] bass = { 38, 43, 36, 45 };

            // Melody as (bar, beat, length in beats, midi note).
            float[,] melody =
            {
                { 0, 0f, 1f, 69 }, { 0, 1.5f, 0.5f, 72 }, { 0, 2f, 1.5f, 76 },
                { 1, 0f, 1f, 74 }, { 1, 1f, 1f, 71 }, { 1, 2f, 2f, 69 },
                { 2, 0.5f, 0.5f, 67 }, { 2, 1f, 0.5f, 71 }, { 2, 1.5f, 0.5f, 74 }, { 2, 2f, 2f, 76 },
                { 3, 0f, 1.5f, 72 }, { 3, 1.5f, 0.5f, 71 }, { 3, 2f, 2f, 67 },
                { 4, 0f, 1f, 76 }, { 4, 1f, 1f, 74 }, { 4, 2f, 1f, 72 }, { 4, 3f, 1f, 69 },
                { 5, 0f, 1.5f, 71 }, { 5, 1.5f, 0.5f, 74 }, { 5, 2f, 2f, 79 },
                { 6, 0f, 0.5f, 76 }, { 6, 0.5f, 0.5f, 79 }, { 6, 1f, 1f, 76 }, { 6, 2f, 2f, 74 },
                { 7, 0f, 1f, 72 }, { 7, 1f, 1f, 69 }, { 7, 2f, 2f, 64 }
            };

            for (int barIndex = 0; barIndex < 8; barIndex++)
            {
                float t0 = barIndex * bar;
                int c = barIndex % 4;

                float padAmp = menu ? 0.07f : 0.05f;
                foreach (int note in chords[c])
                {
                    Tone(b, t0, bar * 0.95f, Midi(note), Midi(note), padAmp, Wave.Soft, 0.012f, 2.2f, 0f, 0f, true);
                    if (!menu) Tone(b, t0 + beat * 2.5f, beat * 1.4f, Midi(note), Midi(note), 0.03f, Wave.Soft, 0.012f, 2f, 0f, 0f, true);
                }

                float bassHz = Midi(bass[c]);
                Tone(b, t0, beat * (menu ? 3.4f : 1.8f), bassHz, bassHz, menu ? 0.14f : 0.2f, Wave.Soft, 0.01f, 1.4f, 0f, 0f, true);
                if (!menu) Tone(b, t0 + beat * 2.5f, beat * 1.2f, bassHz, bassHz, 0.15f, Wave.Soft, 0.01f, 1.4f, 0f, 0f, true);

                if (menu)
                {
                    // A slow broken-chord pattern, one note every half beat, instead of drums and melody.
                    int[] chord = chords[c];
                    for (int i = 0; i < 8; i++)
                    {
                        int note = chord[(i * 2 + (i / 4)) % chord.Length] + 12;
                        Tone(b, t0 + i * beat * 0.5f, beat * 1.1f, Midi(note), Midi(note), 0.045f, Wave.Triangle, 0.01f, 2f, 5f, 0.003f, true);
                    }
                    continue;
                }

                for (int i = 0; i < 4; i++)
                {
                    float bt = t0 + i * beat;
                    if (i % 2 == 0) Tone(b, bt, 0.14f, 120f, 46f, 0.3f, Wave.Sine, 0.002f, 1.5f, 0f, 0f, true);
                    else Noise(b, bt, 0.09f, 0.07f, 0.5f, 20 + i, true, true);
                    Noise(b, bt, 0.03f, 0.035f, 0.9f, 30 + i, true, true);
                    Noise(b, bt + beat * 0.58f, 0.03f, 0.022f, 0.9f, 40 + i, true, true);
                }
            }

            for (int i = 0; !menu && i < melody.GetLength(0); i++)
            {
                float start = melody[i, 0] * bar + melody[i, 1] * beat;
                float hz = Midi((int)melody[i, 3]);
                Tone(b, start, melody[i, 2] * beat * 1.15f, hz, hz, 0.075f, Wave.Triangle, 0.02f, 1.3f, 5f, 0.004f, true);
            }

            for (int i = 0; i < b.Length; i++) b[i] = (float)Math.Tanh(b[i] * 1.3f) * 0.8f;
            return b;
        }

        // ---------------------------------------------------------------- synthesis helpers

        private static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];
        private static float Midi(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);

        /// <summary>Wraps finished samples in a clip. Must run on the main thread.</summary>
        public static AudioClip ToClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static void Arp(float[] b, int[] notes, float step, float noteLength, float amp, Wave wave)
        {
            for (int i = 0; i < notes.Length; i++)
                Tone(b, i * step, noteLength, Midi(notes[i]), Midi(notes[i]), amp, wave, 0.003f, 2.5f);
        }

        /// <summary>Adds a pitched tone gliding from f0 to f1 with a simple attack/decay envelope.</summary>
        private static void Tone(float[] b, float start, float duration, float f0, float f1, float amp, Wave wave,
            float attack = 0.004f, float decayPower = 2f, float vibratoHz = 0f, float vibratoDepth = 0f, bool wrap = false)
        {
            int first = Mathf.RoundToInt(start * Rate);
            int count = Mathf.RoundToInt(duration * Rate);
            if (count <= 0) return;
            double phase = 0;
            for (int i = 0; i < count; i++)
            {
                int index = first + i;
                if (index >= b.Length)
                {
                    if (!wrap) break;
                    index %= b.Length;
                }
                float t = i / (float)count;
                float time = i / (float)Rate;
                float freq = f0 * Mathf.Pow(f1 / f0, t);
                if (vibratoHz > 0f) freq *= 1f + Mathf.Sin(time * vibratoHz * Mathf.PI * 2f) * vibratoDepth;
                phase += freq / Rate;
                float p = (float)(phase - Math.Floor(phase));

                float s;
                switch (wave)
                {
                    case Wave.Triangle: s = 1f - 4f * Mathf.Abs(p - 0.5f); break;
                    case Wave.Soft:
                        s = Mathf.Sin(p * Mathf.PI * 2f) * 0.75f + Mathf.Sin(p * Mathf.PI * 4f) * 0.2f + Mathf.Sin(p * Mathf.PI * 6f) * 0.08f;
                        break;
                    default: s = Mathf.Sin(p * Mathf.PI * 2f); break;
                }

                float env = Mathf.Min(1f, time / Mathf.Max(0.0005f, attack)) * Mathf.Pow(1f - t, decayPower);
                b[index] += s * env * amp;
            }
        }

        /// <summary>Adds a burst of filtered noise. Lower 'brightness' = duller.</summary>
        private static void Noise(float[] b, float start, float duration, float amp, float brightness, int seed,
            bool fade = true, bool wrap = false)
        {
            var rng = new System.Random(seed);
            int first = Mathf.RoundToInt(start * Rate);
            int count = Mathf.RoundToInt(duration * Rate);
            float low = 0f;
            for (int i = 0; i < count; i++)
            {
                int index = first + i;
                if (index >= b.Length)
                {
                    if (!wrap) break;
                    index %= b.Length;
                }
                float white = (float)rng.NextDouble() * 2f - 1f;
                low += (white - low) * Mathf.Clamp01(brightness);
                float t = i / (float)count;
                float env = fade ? Mathf.Min(1f, t * 20f) * (1f - t) : 1f;
                b[index] += low * env * amp;
            }
        }

        /// <summary>Steady hiss plus random pops: frying and sizzling.</summary>
        private static void Crackle(float[] b, float amp, float brightness, int pops, int seed)
        {
            Noise(b, 0f, b.Length / (float)Rate, amp * 0.55f, brightness, seed, false);
            var rng = new System.Random(seed * 7 + 1);
            float seconds = b.Length / (float)Rate;
            for (int i = 0; i < pops; i++)
            {
                float at = (float)rng.NextDouble() * (seconds - 0.03f);
                Noise(b, at, 0.008f + (float)rng.NextDouble() * 0.02f, amp * (0.6f + (float)rng.NextDouble()), 0.95f, seed + 100 + i);
            }
        }

        /// <summary>Cross-fades the tail into the head so the clip loops without a click.</summary>
        private static float[] MakeLoop(float[] b, float fadeSeconds)
        {
            int fade = Mathf.Min(Mathf.RoundToInt(fadeSeconds * Rate), b.Length / 3);
            int length = b.Length - fade;
            var result = new float[length];
            Array.Copy(b, result, length);
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                result[i] = b[i] * t + b[length + i] * (1f - t);
            }
            return result;
        }
    }
}
