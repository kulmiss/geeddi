using System.Collections.Generic;
using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Sound effects and quiet background music, all calculated by the game itself.
    /// There are no audio files, so there is nothing to license or credit.
    /// The songs are new, made for this game. They follow what is usual in Somali music: a scale of
    /// five notes, a plucked lute (kaban), a hand drum and wooden clappers. They are not traditional
    /// songs. To use a real recording, put the file in the project and return it from MusicFor.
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

        void OnEnable() { AudioSettings.OnAudioConfigurationChanged += StartAgain; }
        void OnDisable() { AudioSettings.OnAudioConfigurationChanged -= StartAgain; }

        /// <summary>
        /// Other headphones or a loudspeaker were connected. Unity then stops everything that plays and
        /// may lose sounds that were made in code, so they are made again.
        /// </summary>
        void StartAgain(bool deviceChanged)
        {
            foreach (var c in clips.Values) if (c != null) Destroy(c);
            foreach (var c in songs.Values) if (c != null) Destroy(c);
            clips.Clear();
            songs.Clear();
            int world = playing;
            playing = -1;
            if (world >= 0) Music(world);
        }

        /// <summary>Plays: jump, land, bead, hurt, fall, splash, wake, nothing, fire, win, click, howl.</summary>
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
                case "hurt": return Knock();
                case "fall": return Tone(name, 1.1f, 620, 110, 0.22f, false);
                case "splash": return Splash();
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

        /// <summary>A dull blow: a deep drum with a short rattle.</summary>
        static AudioClip Knock()
        {
            var d = new float[(int)(0.45f * Rate)];
            Drum(d, 0f, 82f, 0.75f);
            Clap(d, 0.01f, 0.35f);
            Drum(d, 0.13f, 60f, 0.4f);
            return Clip("hurt", d);
        }

        /// <summary>Water closing over her: a burst of soft noise, then bubbles.</summary>
        static AudioClip Splash()
        {
            var d = new float[(int)(1.1f * Rate)];
            var random = new System.Random(3);
            float soft = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, open = 0.08f + 0.35f * Mathf.Exp(-t * 6f);
                soft += ((float)random.NextDouble() * 2f - 1f - soft) * open;
                d[i] = soft * Mathf.Min(1f, i / 200f) * Mathf.Exp(-t * 4.5f) * 0.9f;
            }
            for (int b = 0; b < 5; b++)
            {
                int from = (int)((0.35f + b * 0.12f) * Rate), n = (int)(0.07f * Rate);
                float phase = 0f;
                for (int i = 0; i < n && from + i < d.Length; i++)
                {
                    phase += (260f + b * 45f + 260f * i / n) / Rate;
                    d[from + i] += Mathf.Sin(phase * Mathf.PI * 2f) * Mathf.Sin(Mathf.PI * i / n) * 0.13f;
                }
            }
            return Clip("splash", d);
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

        /// <summary>A plucked gut string, like on a lute. The end wraps to the start, so the loop has no gap.</summary>
        static void Lute(float[] d, float start, float pitch, float seconds, float volume)
        {
            int size = Mathf.Max(8, Mathf.RoundToInt(Rate / pitch)), from = (int)(start * Rate), n = (int)(seconds * Rate);
            var wire = new float[size];
            var random = new System.Random(size);
            float last = 0f;
            for (int i = 0; i < size; i++)
            {
                last += ((float)random.NextDouble() * 2f - 1f - last) * 0.55f; // a soft finger, not a sharp pick
                wire[i] = last;
            }
            for (int i = 0, k = 0; i < n; i++)
            {
                int next = k + 1 == size ? 0 : k + 1;
                float value = wire[k];
                wire[k] = (value + wire[next]) * 0.4985f;
                k = next;
                float fade = Mathf.Min(1f, (n - i) / 900f);
                d[(from + i) % d.Length] += value * fade * volume;
            }
        }

        static void Drum(float[] d, float start, float pitch, float volume)
        {
            int from = (int)(start * Rate), n = (int)(0.32f * Rate);
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                phase += pitch * (1f + 0.9f * Mathf.Exp(-t * 45f)) / Rate;
                d[(from + i) % d.Length] += Mathf.Sin(phase * Mathf.PI * 2f) * Mathf.Min(1f, i / 30f) * Mathf.Exp(-t * 14f) * volume;
            }
        }

        /// <summary>Two pieces of wood struck together.</summary>
        static void Clap(float[] d, float start, float volume)
        {
            int from = (int)(start * Rate), n = (int)(0.06f * Rate);
            var random = new System.Random(9);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)random.NextDouble() * 2f - 1f;
                d[(from + i) % d.Length] += (0.5f * noise + 0.5f * Mathf.Sin(t * 1150f * Mathf.PI * 2f)) * Mathf.Exp(-t * 85f) * volume;
            }
        }

        /// <summary>
        /// One song for each world: a call, its answer, the call again and a closing line, over a
        /// swaying drum pattern of six beats. Each world has its own root note, pace and scale.
        /// </summary>
        static AudioClip MusicFor(int world)
        {
            float[] roots = { 146.83f, 110f, 98f, 130.81f, 146.83f };
            float[] beats = { 0.24f, 0.33f, 0.21f, 0.25f, 0.2f };
            float[] bright = { 1f, 1.125f, 1.25f, 1.5f, 1.6667f }, deep = { 1f, 1.2f, 1.3333f, 1.5f, 1.8f };
            int w = Mathf.Clamp(world, 0, roots.Length - 1);
            float[] scale = w == 1 || w == 2 ? deep : bright;
            float root = roots[w], beat = beats[w];
            const int bar = 6, bars = 16;
            var d = new float[(int)(bars * bar * beat * Rate)];
            var random = new System.Random(70 + w);

            // Two phrases of four bars. A phrase is a list of steps in the scale, -1 is a rest.
            var phrases = new int[2][];
            for (int p = 0; p < 2; p++)
            {
                phrases[p] = new int[bar * 4];
                int note = p == 0 ? 2 : 5;
                for (int i = 0; i < phrases[p].Length; i++)
                {
                    bool strong = i % 3 == 0;
                    phrases[p][i] = -1;
                    if (random.NextDouble() < (strong ? 0.12 : 0.5) || i >= bar * 4 - 4) continue;
                    note = Mathf.Clamp(note + random.Next(-2, 3), 0, 8);
                    phrases[p][i] = note;
                }
                phrases[p][bar * 4 - 6] = p == 0 ? 3 : 0; // the call stays open, the answer comes home
            }
            int[] order = { 0, 1, 0, 1 };
            for (int part = 0; part < 4; part++)
                for (int i = 0; i < bar * 4; i++)
                {
                    int note = phrases[order[part]][i];
                    if (note < 0) continue;
                    float pitch = root * 2f * scale[note % 5] * (note >= 5 ? 2f : 1f), at = (part * bar * 4 + i) * beat;
                    Lute(d, at, pitch, 1.5f, 0.34f);
                    if (part == 3 && i % 3 == 0) Lute(d, at + 0.035f, pitch * 0.5f, 1.2f, 0.16f); // fuller the last time
                }
            for (int b = 0; b < bars; b++)
            {
                float at = b * bar * beat;
                Lute(d, at, root * (b % 4 == 2 ? scale[3] : 1f), 2.2f, 0.3f);
                if (w == 1 && b % 2 == 1) continue; // the cave is quieter
                Drum(d, at, 78f, 0.3f);
                Drum(d, at + 3f * beat, 104f, 0.2f);
                Drum(d, at + 5f * beat, 104f, 0.12f);
                if (w != 1 && b >= 4) { Clap(d, at + 2f * beat, 0.07f); Clap(d, at + 4f * beat, 0.05f); }
            }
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
