using System.Collections.Generic;
using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Sound effects and quiet background music, all calculated by the game itself.
    /// There are no audio files, so there is nothing to license or credit.
    /// The music is a simple placeholder and does not claim to be Somali music. To use a real
    /// recording, put the file in the project and return it from MusicFor.
    /// </summary>
    public class Sound : MonoBehaviour
    {
        const int Rate = 22050;
        static Sound instance;
        AudioSource effects, music;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<int, AudioClip> songs = new Dictionary<int, AudioClip>();
        int playing = -1;

        static Sound Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("Sound");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<Sound>();
                    instance.effects = go.AddComponent<AudioSource>();
                    instance.music = go.AddComponent<AudioSource>();
                    instance.music.loop = true;
                    instance.music.volume = 0.35f;
                }
                return instance;
            }
        }

        /// <summary>Plays: jump, land, bead, hurt, wake, nothing, fire, win, click, howl.</summary>
        public static void Play(string name)
        {
            if (!SaveGame.Data.sound) return;
            var s = Instance;
            AudioClip clip;
            if (!s.clips.TryGetValue(name, out clip) || clip == null)
            {
                clip = Make(name);
                s.clips[name] = clip;
            }
            s.effects.PlayOneShot(clip);
        }

        /// <summary>Plays the music of one world, 0 to 4. The same song is never restarted.</summary>
        public static void Music(int world)
        {
            var s = Instance;
            if (!SaveGame.Data.music)
            {
                s.music.Stop();
                s.playing = -1;
                return;
            }
            if (s.playing == world && s.music.isPlaying) return;
            AudioClip song;
            if (!s.songs.TryGetValue(world, out song) || song == null)
            {
                song = MusicFor(world);
                s.songs[world] = song;
            }
            s.music.clip = song;
            s.music.Play();
            s.playing = world;
        }

        static AudioClip Make(string name)
        {
            switch (name)
            {
                case "jump": return Tone(name, 0.16f, 300, 520, 0.22f, false);
                case "land": return Tone(name, 0.12f, 95, 50, 0.5f, false);
                case "bead": return Tone(name, 0.14f, 880, 1320, 0.2f, false);
                case "hurt": return Tone(name, 0.35f, 220, 70, 0.25f, true);
                case "wake": return Tone(name, 0.7f, 330, 990, 0.25f, false);
                case "nothing": return Tone(name, 0.12f, 160, 120, 0.25f, false);
                case "fire": return Tone(name, 0.35f, 440, 660, 0.22f, false);
                case "howl": return Tone(name, 1.0f, 130, 62, 0.4f, true);
                case "win": return Chime();
                default: return Tone(name, 0.07f, 520, 600, 0.18f, false);
            }
        }

        static AudioClip Tone(string name, float seconds, float from, float to, float volume, bool rough)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                phase += from * Mathf.Pow(to / from, t) / Rate;
                float wave = Mathf.Sin(phase * Mathf.PI * 2f);
                if (rough) wave = 0.6f * wave + 0.4f * (2f * (phase - Mathf.Floor(phase + 0.5f)));
                float fade = Mathf.Min(1f, i / 80f) * (1f - t) * (1f - t);
                d[i] = wave * fade * volume;
            }
            return Clip(name, d);
        }

        static AudioClip Chime()
        {
            var d = new float[(int)(1.1f * Rate)];
            Pluck(d, 0f, 523.25f, 0.6f, 0.2f);
            Pluck(d, 0.14f, 659.25f, 0.6f, 0.2f);
            Pluck(d, 0.28f, 783.99f, 0.8f, 0.2f);
            return Clip("win", d);
        }

        static void Pluck(float[] d, float start, float pitch, float seconds, float volume)
        {
            int from = (int)(start * Rate), n = (int)(seconds * Rate);
            double step = pitch * 2.0 * System.Math.PI / Rate;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float fade = Mathf.Min(1f, i / 60f) * (1f - t) * (1f - t) * (1f - t);
                float wave = (float)(System.Math.Sin(step * i) + 0.35 * System.Math.Sin(step * 2.0 * i));
                d[(from + i) % d.Length] += wave * fade * volume; // wraps around, so the loop has no gap
            }
        }

        /// <summary>A slow five-note tune over a low hum. Each world has its own root note and pace.</summary>
        static AudioClip MusicFor(int world)
        {
            float[] roots = { 146.83f, 110f, 98f, 130.81f, 164.81f };
            float[] beats = { 0.75f, 1f, 0.5f, 0.75f, 0.6f };
            float[] scale = { 1f, 1.125f, 1.25f, 1.5f, 1.6667f, 2f };
            if (world == 1 || world == 2) scale = new[] { 1f, 1.2f, 1.3333f, 1.5f, 1.8f, 2f };
            int w = Mathf.Clamp(world, 0, roots.Length - 1);
            float root = roots[w], beat = beats[w];
            int steps = 32;
            var d = new float[(int)(steps * beat * Rate)];
            var random = new System.Random(40 + w);
            int note = 0;
            for (int i = 0; i < steps; i++)
            {
                if (i % 8 == 0) Pluck(d, i * beat, root * 0.5f, 3.2f, 0.16f);
                if (random.NextDouble() < 0.3) continue;
                note = Mathf.Clamp(note + random.Next(-2, 3), 0, scale.Length - 1);
                Pluck(d, i * beat, root * scale[note], 1.6f, 0.1f);
            }
            // The hum completes whole waves over the loop, so it joins up without a click.
            double wholeWaves = System.Math.Round(root * 0.5 * d.Length / Rate);
            double hum = wholeWaves * 2.0 * System.Math.PI / d.Length, slow = 4.0 * 2.0 * System.Math.PI / d.Length;
            for (int i = 0; i < d.Length; i++)
                d[i] += (float)(System.Math.Sin(hum * i) * (0.05 + 0.03 * System.Math.Sin(slow * i)));
            return Clip("music" + w, d);
        }

        static AudioClip Clip(string name, float[] d)
        {
            for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
            var clip = AudioClip.Create(name, d.Length, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
