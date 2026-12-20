using UnityEngine;
using Random = System.Random;

namespace Okey.Game
{
    internal sealed class NpcChatter : MonoBehaviour
    {
        const int Rate = 44100;
        static readonly AudioClip[] Murmurs = new AudioClip[4], Laughs = new AudioClip[3];
        static readonly int[] Lines = { 4, 5, 9, 10, 12, 13, 14, 15 };
        static readonly (int, int)[] Vowels = { (730, 1090), (530, 1840), (300, 2200), (570, 840), (300, 870) };
        AudioSource source;
        Random rng;
        float next;

        public void Init(int seed)
        {
            rng = new Random(seed);
            if (!source) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = .8f;
            source.maxDistance = 9f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.volume = .35f;
            if (!TryGetComponent<AudioLowPassFilter>(out var filter))
                filter = gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = 3500f;
            Schedule();
        }

        void Schedule() => next = Time.time + 5f + 8f * (float)rng.NextDouble();

        void Update()
        {
            if (rng == null || Time.time < next) return;
            Schedule();
            if (!source) return;
            var s = Bootstrap.Current?.settings;
            if (s != null && !s.randomAmbientSfx) return;
            source.volume = .35f * (s != null ? Mathf.Clamp01(s.sfxVolume) : 1f);
            source.pitch = .96f + .08f * (float)rng.NextDouble();
            int voice = rng.Next(Voices.Count);
            int choice = rng.Next(10);
            bool laugh = choice == 7 || choice == 8;
            var line = choice == 9 ? Voices.Emote(voice, Lines[rng.Next(Lines.Length)]) : null;
            if (!line && laugh) line = Voices.Laugh(voice);
            if (!line) line = Voices.Chatter(voice);
            if (!line && !laugh) line = Voices.Laugh(voice);
            if (line)
            {
                source.PlayOneShot(line, choice == 9 ? .3f / .35f : 1f);
                return;
            }

            var clips = laugh ? Laughs : Murmurs;
            int i = rng.Next(clips.Length);
            if (!clips[i]) clips[i] = Synthesize(laugh, i);
            source.PlayOneShot(clips[i]);
        }

        // İkinci dereceden bant geçiren filtre.
        struct Formant
        {
            readonly float gain, a, b;
            float x1, x2, y1, y2;

            public Formant(float frequency, float bandwidth)
            {
                float w = 2f * Mathf.PI * frequency / Rate;
                float alpha = Mathf.Sin(w) * bandwidth / (2f * frequency);
                gain = alpha / (1f + alpha);
                a = 2f * Mathf.Cos(w) / (1f + alpha);
                b = (1f - alpha) / (1f + alpha);
                x1 = x2 = y1 = y2 = 0f;
            }

            public float Process(float x)
            {
                float y = gain * (x - x2) + a * y1 - b * y2;
                x2 = x1;
                x1 = x;
                y2 = y1;
                y1 = y;
                return y;
            }
        }

        static AudioClip Synthesize(bool laugh, int variant)
        {
            var random = new Random((laugh ? 3100 : 7100) + variant);
            float Unit() => (float)random.NextDouble();
            int bursts = laugh ? random.Next(4, 8) : 0;
            int limit = laugh ? Rate * 2 : random.Next(Rate * 3 / 2, Rate * 7 / 2 + 1);
            var data = new float[limit];
            int start = 0, end = 0;
            float peak = 0f;
            float pitch = 115f + 20f * Unit();
            for (int s = 0; start < limit && (!laugh || s < bursts); s++)
            {
                int ms = laugh ? random.Next(90, 141) : random.Next(110, 221);
                int length = Mathf.Min(ms * Rate / 1000, limit - start);
                if (!laugh && length < 110 * Rate / 1000) break;
                end = start + length;
                var (f1, f2) = Vowels[laugh ? 0 : random.Next(Vowels.Length)];
                var low = new Formant(f1, 115f);
                var high = new Formant(f2, 180f);
                float level = laugh ? Mathf.Pow(.84f, s) : .5f + .5f * Unit();
                float baseHz = pitch + 14f * Unit() - 7f;
                float phase = 0f, jitter = 1f, smooth = 0f;
                for (int n = 0; n < length; n++)
                {
                    float t = n / (length - 1f);
                    float arc = 4f * t * (1f - t);
                    float hz = laugh ? baseHz + 55f * arc - 12f * t : baseHz + 7f * arc - 5f * t;
                    phase += hz * jitter / Rate;
                    if (phase >= 1f)
                    {
                        phase -= 1f;
                        jitter = .98f + .04f * Unit();
                    }

                    // Ses teli darbesi ve nefesli hece başlangıcı.
                    float pulse = Mathf.Max(0f, 1f - phase * 10f);
                    float breath = (2f * Unit() - 1f) * (laugh ? .19f : .055f);
                    float x = pulse * Mathf.Min(1f, t * (laugh ? 4f : 10f)) + breath * (2f - t);
                    float voice = low.Process(x) + .7f * high.Process(x);
                    smooth += .17f * (voice - smooth);
                    float sample = smooth * level * arc * (1.3f - .6f * t);
                    data[start + n] = sample;
                    peak = Mathf.Max(peak, Mathf.Abs(sample));
                }
                start = end + Rate * (laugh ? random.Next(45, 95) : random.Next(12, 50)) / 1000;
            }
            if (!laugh) end = limit;
            System.Array.Resize(ref data, end);
            float scale = .85f / Mathf.Max(.001f, peak);
            for (int i = 0; i < end; i++) data[i] *= scale;
            string label = laugh ? "Kahkaha" : "Mırıltı";
            var clip = AudioClip.Create($"{label} {variant}", end, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
