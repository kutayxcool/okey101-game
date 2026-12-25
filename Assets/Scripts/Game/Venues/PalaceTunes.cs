using System.Threading.Tasks;
using UnityEngine;

namespace Okey.Game
{
    // Sahne müzikleri: beş gösterinin beş ezgisi. Hepsi bu oyun için yazıldı; arka planda bir kez hesaplanır, döngü olarak çalar.
    internal static class PalaceTunes
    {
        const int Rate = 22050;
        static readonly AudioClip[] clips = new AudioClip[6];
        static readonly Task<float[]>[] scores = new Task<float[]>[6];

        internal const int Anthem = 5; // büyük finalin marşı
        internal static void Compose(int act) { if (!clips[act]) scores[act] ??= Task.Run(() => Score(act)); }

        /// <summary>Hazırsa ezgi; hâlâ yazılıyorsa null.</summary>
        internal static AudioClip Clip(int act)
        {
            if (clips[act]) return clips[act];
            Compose(act);
            if (!scores[act].IsCompleted) return null;
            var data = scores[act].Result;
            scores[act] = null;
            clips[act] = AudioClip.Create("Gösteri " + act, data.Length, 1, Rate, false);
            clips[act].SetData(data, 0);
            return clips[act];
        }

        enum Tone { Strings, Reed, Piano, Bass, Bell, Brass, Voice, Pluck }

        // Tek kanal nota defteri: vuruş ve yarım ses (0 = la3) ile yazılır, sonu başına bağlanır.
        sealed class Sheet
        {
            public readonly float[] Data;
            readonly float beat;
            uint dust = 77;
            public Sheet(float beats, float beat) { this.beat = beat; Data = new float[Mathf.RoundToInt(beats * beat * Rate)]; }
            float Noise() { dust ^= dust << 13; dust ^= dust >> 17; dust ^= dust << 5; return dust / 2147483648f - 1; }

            public void Note(float at, float beats, int semi, Tone tone, float gain)
            {
                float tail = tone switch { Tone.Piano => 1.1f, Tone.Bell => 1.4f, Tone.Strings or Tone.Voice => .12f, _ => .05f };
                int from = Mathf.RoundToInt(at * beat * Rate), n = Mathf.RoundToInt((beats * beat + tail) * Rate);
                float hz = 220 * Mathf.Pow(2, semi / 12f), phase = 0, held = beats * beat;
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / Rate, end = (float)(n - i) / Rate, over = Mathf.Max(0, t - held);
                    float slow = Mathf.Clamp01(t * 3), vib = tone switch { Tone.Strings => .005f * Mathf.Sin(t * 34) * slow, Tone.Voice => .009f * Mathf.Sin(t * 35) * Mathf.Clamp01(t * 2 - .3f), Tone.Reed => .006f * Mathf.Sin(t * 32) * slow, _ => 0 };
                    phase += hz * (1 + vib) / Rate;
                    float w = phase * 2 * Mathf.PI, s, e;
                    switch (tone)
                    {
                        case Tone.Strings:
                            s = Mathf.Sin(w) + .5f * Mathf.Sin(2 * w) + .32f * Mathf.Sin(3.004f * w) + .2f * Mathf.Sin(4 * w) + .12f * Mathf.Sin(5.006f * w);
                            e = Mathf.Clamp01(t * 6) * Mathf.Clamp01(end * 8) * .5f;
                            break;
                        case Tone.Reed:
                            s = Mathf.Sin(w) + .62f * Mathf.Sin(2 * w) + .55f * Mathf.Sin(3 * w) + .30f * Mathf.Sin(4 * w) + .18f * Mathf.Sin(5 * w) + .10f * Mathf.Sin(6 * w);
                            e = Mathf.Clamp01(t * 26) * Mathf.Clamp01(end * 18) * (.42f + .12f * Mathf.Exp(-t * 9));
                            break;
                        case Tone.Piano:
                            s = Mathf.Sin(w) + .45f * Mathf.Sin(2.002f * w) * Mathf.Exp(-t * 2) + .22f * Mathf.Sin(3.006f * w) * Mathf.Exp(-t * 4) + .10f * Mathf.Sin(4.01f * w) * Mathf.Exp(-t * 7);
                            e = Mathf.Clamp01(t * 260) * Mathf.Exp(-t * (1.5f + hz * .0016f)) * Mathf.Exp(-over * 5) * Mathf.Clamp01(end * 20);
                            break;
                        case Tone.Bass:
                            s = Mathf.Sin(w) + .55f * Mathf.Sin(2 * w) + .26f * Mathf.Sin(3 * w) + .1f * Mathf.Sin(4 * w);
                            e = Mathf.Clamp01(t * 110) * Mathf.Exp(-t * 2.4f) * Mathf.Clamp01(end * 30);
                            break;
                        case Tone.Bell:
                            s = Mathf.Sin(w) + .5f * Mathf.Sin(3.01f * w) * Mathf.Exp(-t * 5) + .25f * Mathf.Sin(5.4f * w) * Mathf.Exp(-t * 9);
                            e = Mathf.Clamp01(t * 400) * Mathf.Exp(-t * 3) * Mathf.Clamp01(end * 20);
                            break;
                        case Tone.Brass:
                        {
                            float open = Mathf.Clamp01(t * 12) * Mathf.Exp(-t * 1.2f);
                            s = Mathf.Sin(w) + open * (.8f * Mathf.Sin(2 * w) + .7f * Mathf.Sin(3 * w) + .5f * Mathf.Sin(4 * w) + .34f * Mathf.Sin(5 * w) + .2f * Mathf.Sin(6 * w));
                            e = Mathf.Clamp01(t * 40) * Mathf.Clamp01(end * 24) * .42f;
                            break;
                        }
                        case Tone.Voice:
                        {
                            // Şarkıcının “a”sı: harmonikler ağız boşluğunun iki tınısında güçlenir.
                            s = 0;
                            for (int k = 1; k <= 9; k++)
                            {
                                float f = hz * k;
                                s += Mathf.Sin(k * w) * (.95f * Mathf.Exp(-Sq((f - 760) / 240)) + .55f * Mathf.Exp(-Sq((f - 1180) / 260)) + .2f * Mathf.Exp(-Sq((f - 2700) / 420)) + .32f / k);
                            }
                            e = Mathf.Clamp01(t * 11) * Mathf.Clamp01(end * 9) * .55f;
                            break;
                        }
                        default:
                            s = Mathf.Sin(w) + .4f * Mathf.Sin(2 * w) + .2f * Mathf.Sin(3 * w);
                            e = Mathf.Clamp01(t * 200) * Mathf.Exp(-t * 11) * Mathf.Clamp01(end * 40);
                            break;
                    }
                    Data[(from + i) % Data.Length] += gain * e * s;
                }
            }
            static float Sq(float x) => x * x;

            public void Kick(float at, float gain) => Hit(at, .26f, gain, (t, _) => Mathf.Sin(2 * Mathf.PI * (48 * t + 5.2f * (1 - Mathf.Exp(-t * 28)))) * Mathf.Exp(-t * 13));
            public void Snare(float at, float gain) => Hit(at, .2f, gain, (t, d) => (d * .8f + .5f * Mathf.Sin(2 * Mathf.PI * 185 * t)) * Mathf.Exp(-t * 21));
            float held;
            public void Hat(float at, float gain, float decay = 60) => Hit(at, .3f, gain, (t, d) => { float x = d - held; held = d; return x * .5f * Mathf.Exp(-t * decay); });
            public void Brush(float at, float beats, float gain) => Hit(at, beats * beat, gain, (t, d) => { held += (d - held) * .4f; return held * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / (beats * beat))); });

            void Hit(float at, float seconds, float gain, System.Func<float, float, float> wave)
            {
                int from = Mathf.RoundToInt(at * beat * Rate), n = (int)(seconds * Rate);
                for (int i = 0; i < n; i++) Data[(from + i) % Data.Length] += gain * wave((float)i / Rate, Noise());
            }

            /// <summary>Salon yankısı ve eş yükseklik.</summary>
            public float[] Done(float wet)
            {
                var dry = (float[])Data.Clone();
                foreach (var (ms, k) in new[] { (43, .5f), (71, .4f), (113, .32f), (167, .24f), (241, .16f) })
                {
                    int d = ms * Rate / 1000;
                    for (int i = 0; i < Data.Length; i++) Data[i] += wet * k * dry[(i - d + Data.Length) % Data.Length];
                }
                float peak = .001f;
                foreach (float s in Data) peak = Mathf.Max(peak, Mathf.Abs(s));
                for (int i = 0; i < Data.Length; i++) Data[i] = Data[i] / peak * .9f;
                return Data;
            }
        }

        static float[] Score(int act) => act switch { 0 => Recital(), 1 => Magic(), 2 => Jazz(), 3 => Dance(), 4 => Ballad(), _ => Triumph() };

        // Büyük final: re majör, yaylılar ve bakırlar, timpani ve çanlar.
        static float[] Triumph()
        {
            var s = new Sheet(64, .56f);
            int[][] d = { new[] { -7, 5, 9, 12 }, new[] { -12, 4, 7, 12 }, new[] { -10, 2, 5, 9 }, new[] { -14, 2, 5, 10 }, new[] { -7, 5, 9, 12 }, new[] { -12, 4, 7, 12 }, new[] { -14, 2, 5, 10 }, new[] { -12, 4, 7, 12 },
                new[] { -7, 5, 9, 12 }, new[] { -10, 2, 5, 9 }, new[] { -14, 2, 5, 10 }, new[] { -12, 4, 7, 12 }, new[] { -10, 2, 5, 9 }, new[] { -14, 2, 5, 10 }, new[] { -12, 4, 7, 10 }, new[] { -7, 5, 9, 12 } };
            for (int b = 0; b < 16; b++)
            {
                var h = d[b];
                bool full = b >= 8;
                foreach (int n in h) s.Note(b * 4, 4, n, Tone.Strings, n < 0 ? .20f : .12f);
                s.Note(b * 4, 3.8f, h[0] - 12, Tone.Bass, .34f);
                // Kırık akor: piyano her yarım vuruşta yükselir.
                for (int k = 0; k < 8; k++) s.Note(b * 4 + k * .5f, .5f, h[1 + new[] { 0, 1, 2, 1, 2, 1, 2, 1 }[k]] + (k is 3 or 4 ? 12 : 0), Tone.Piano, .11f);
                s.Kick(b * 4, full ? .55f : .34f);
                if (full) { s.Kick(b * 4 + 2, .36f); s.Snare(b * 4 + 2, .10f); s.Snare(b * 4 + 3.5f, .06f); s.Hat(b * 4 + 1, .10f, 24); s.Hat(b * 4 + 3, .10f, 24); foreach (int n in new[] { h[1], h[2] }) s.Note(b * 4, 1.6f, n, Tone.Brass, .12f); }
                if (b is 7 or 15) for (int k = 0; k < 8; k++) s.Snare(b * 4 + 2 + k * .25f, .04f + k * .014f);
            }
            foreach (var (at, len, n) in new[] {
                (0f, 1f, 5), (1f, 1f, 9), (2f, 2f, 12), (4f, 1f, 14), (5f, 1f, 12), (6f, 1f, 9), (7f, 1f, 7), (8f, 1.5f, 9), (9.5f, .5f, 10), (10f, 2f, 12), (12f, 1f, 14), (13f, 1f, 17), (14f, 2f, 16),
                (16f, 2f, 17), (18f, 1f, 12), (19f, 1f, 9), (20f, 1.5f, 16), (21.5f, .5f, 14), (22f, 2f, 12), (24f, 1f, 14), (25f, 1f, 12), (26f, 1f, 10), (27f, 1f, 9), (28f, 3f, 7), (31f, 1f, 12),
                (32f, 2f, 21), (34f, 1f, 19), (35f, 1f, 17), (36f, 1f, 19), (37f, 1f, 17), (38f, 2f, 14), (40f, 1f, 17), (41f, 1f, 14), (42f, 2f, 22), (44f, 1f, 21), (45f, 1f, 19), (46f, 2f, 16),
                (48f, 2f, 17), (50f, 2f, 21), (52f, 1f, 22), (53f, 1f, 21), (54f, 1f, 19), (55f, 1f, 17), (56f, 2f, 19), (58f, 2f, 16), (60f, 4f, 17) })
            {
                bool full = at >= 32;
                s.Note(at, len, n, Tone.Strings, .30f);
                if (full) { s.Note(at, len, n - 12, Tone.Brass, .22f); s.Note(at, len, n, Tone.Bell, .08f); }
                else s.Note(at, len, n - 12, Tone.Reed, .07f);
            }
            return s.Done(.5f);
        }

        // Mum ışığında: 6/8'e yakın, re bemol majör rengi; sol el dalga gibi gider gelir.
        static float[] Recital()
        {
            var s = new Sheet(48, .66f);
            int[][] c = { new[] { -8, -1, 4, 8 }, new[] { -11, -4, 1, 4 }, new[] { -15, -8, -3, 1 }, new[] { -13, -6, -1, 6 }, new[] { -8, -1, 4, 8 }, new[] { -4, 3, 8, 11 }, new[] { -15, -8, -3, 4 }, new[] { -13, -6, -1, 3 },
                new[] { -11, -4, 1, 4 }, new[] { -15, -8, -3, 1 }, new[] { -8, -1, 4, 8 }, new[] { -13, -6, -1, 6 }, new[] { -15, -8, -3, 1 }, new[] { -13, -6, -1, 3 }, new[] { -8, -1, 4, 8 }, new[] { -8, -1, 4, 8 } };
            for (int b = 0; b < 16; b++)
            {
                for (int k = 0; k < 6; k++) s.Note(b * 3 + k * .5f, .5f, c[b][new[] { 0, 1, 2, 3, 2, 1 }[k]], Tone.Piano, k == 0 ? .26f : .15f);
                s.Note(b * 3, 2.5f, c[b][0] - 12, Tone.Piano, .16f);
            }
            foreach (var (at, len, n) in new[] {
                (0f, 1.5f, 16), (1.5f, .5f, 15), (2f, 1f, 16), (3f, 2f, 20), (5f, 1f, 16), (6f, 1.5f, 13), (7.5f, .5f, 16), (8f, 1f, 18), (9f, 2.5f, 15), (11.5f, .5f, 11),
                (12f, 1.5f, 16), (13.5f, .5f, 18), (14f, 1f, 20), (15f, 1.5f, 23), (16.5f, .5f, 20), (17f, 1f, 18), (18f, 1f, 16), (19f, 1f, 13), (20f, 1f, 16), (21f, 3f, 11),
                (24f, 1f, 13), (25f, .5f, 16), (25.5f, .5f, 20), (26f, 1f, 25), (27f, 1.5f, 21), (28.5f, .5f, 20), (29f, 1f, 18), (30f, 2f, 20), (32f, 1f, 16), (33f, 1.5f, 18), (34.5f, .5f, 15), (35f, 1f, 11),
                (36f, 1f, 13), (37f, 1f, 16), (38f, 1f, 21), (39f, 1.5f, 18), (40.5f, .5f, 16), (41f, 1f, 15), (42f, 4f, 16), (46f, .5f, 11), (46.5f, .5f, 13), (47f, 1f, 15) })
            {
                s.Note(at, len, n, Tone.Piano, .34f);
                if (len >= 1.5f) s.Note(at + .03f, len, n - 12, Tone.Piano, .12f);
            }
            return s.Done(.5f);
        }

        // Sihir: re minör, müzik kutusu, çimdik baslar ve titreyen yaylılar.
        static float[] Magic()
        {
            var s = new Sheet(64, .46f);
            int[][] c = { new[] { -7, -4, 0 }, new[] { -7, -4, 0 }, new[] { -2, 1, 5 }, new[] { -8, -5, -2 }, new[] { -7, -4, 0 }, new[] { -11, -7, -4 }, new[] { -2, 1, 5 }, new[] { -5, -1, 2 } };
            for (int b = 0; b < 16; b++)
            {
                var h = c[b % 8];
                s.Note(b * 4, 1, h[0] - 12, Tone.Pluck, .5f);
                s.Note(b * 4 + 1.5f, .5f, h[2] - 12, Tone.Pluck, .34f);
                s.Note(b * 4 + 2, 1, h[1] - 12, Tone.Pluck, .4f);
                s.Note(b * 4 + 3, 1, h[2] - 12, Tone.Pluck, .4f);
                foreach (int n in h) for (int k = 0; k < 16; k++) s.Note(b * 4 + k * .25f, .16f, n + (k % 2 == 0 ? 12 : 13 - 1), Tone.Strings, .035f + .02f * (b % 4 == 3 ? k / 16f : 0));
                s.Hat(b * 4 + 1, .10f); s.Hat(b * 4 + 3, .10f);
                if (b % 4 == 3) for (int k = 0; k < 12; k++) s.Note(b * 4 + 2 + k * .16f, .2f, new[] { 5, 6, 8, 10, 12, 13, 17, 18, 20, 22, 24, 29 }[k], Tone.Bell, .10f + k * .01f);
            }
            foreach (var (at, len, n) in new[] {
                (0f, .5f, 17), (.5f, .5f, 16), (1f, 1f, 17), (2f, .5f, 20), (2.5f, .5f, 17), (3f, 1f, 24), (4f, .5f, 22), (4.5f, .5f, 20), (5f, 1f, 17), (6f, 2f, 12),
                (8f, .5f, 13), (8.5f, .5f, 17), (9f, 1f, 22), (10f, .5f, 20), (10.5f, .5f, 17), (11f, 1f, 13), (12f, .5f, 16), (12.5f, .5f, 13), (13f, 1f, 10), (14f, 2f, 16),
                (16f, .5f, 17), (16.5f, .5f, 20), (17f, 1f, 24), (18f, .5f, 29), (18.5f, .5f, 24), (19f, 1f, 20), (20f, .5f, 17), (20.5f, .5f, 20), (21f, 1f, 25), (22f, 1f, 24), (23f, 1f, 20),
                (24f, .5f, 22), (24.5f, .5f, 25), (25f, 1f, 29), (26f, 1f, 25), (27f, 1f, 22), (28f, .5f, 23), (28.5f, .5f, 19), (29f, .5f, 16), (29.5f, .5f, 13), (30f, 2f, 19) })
            {
                s.Note(at, len, n, Tone.Bell, .30f);
                s.Note(at + 32, len, n, Tone.Bell, .26f);
                s.Note(at + 32, len, n - 12, Tone.Reed, .10f);
            }
            return s.Done(.45f);
        }

        // Gece cazı: on iki ölçü, yürüyen bas, aksak zil.
        static float[] Jazz()
        {
            var s = new Sheet(96, .385f);
            int[] root = { -9, -9, -9, -9, -4, -4, -9, 0, -7, -2, -9, -2 };
            bool[] minor = { false, false, false, false, false, false, false, false, true, false, false, false };
            const float Off = .66f;
            for (int b = 0; b < 24; b++)
            {
                int r = root[b % 12], next = root[(b + 1) % 12], third = minor[b % 12] ? 3 : 4;
                s.Note(b * 4, .9f, r - 12, Tone.Bass, .50f);
                s.Note(b * 4 + 1, .9f, r - 12 + third, Tone.Bass, .42f);
                s.Note(b * 4 + 2, .9f, r - 5, Tone.Bass, .46f);
                s.Note(b * 4 + 3, .9f, next - 12 + (next > r ? -1 : 1), Tone.Bass, .42f);
                foreach (var (d, l) in b % 2 == 0 ? new[] { (Off, .3f), (2f, .5f) } : new[] { (1f + Off, .8f), (3f, .3f) })
                    foreach (int n in new[] { r + third + 12, r + 10 + (r < -5 ? 12 : 0), r + 14 + (r < -5 ? 0 : -12) }) s.Note(b * 4 + d, l, n, Tone.Piano, .13f);
                for (int k = 0; k < 4; k++) { s.Hat(b * 4 + k, .20f, 22); if (k % 2 == 1) { s.Hat(b * 4 + k + Off, .15f, 26); s.Snare(b * 4 + k, .07f); } }
                s.Brush(b * 4, 2, .10f);
                if (b % 12 == 11) for (int k = 0; k < 4; k++) s.Snare(b * 4 + 2 + k * .5f, .10f + k * .05f);
            }
            // İki koro saksafon sololusu.
            foreach (var (at, len, n) in new[] {
                (.66f, .34f, 3), (1f, .66f, 6), (1.66f, .34f, 7), (2f, 1.4f, 10), (4f, .66f, 12), (4.66f, .34f, 10), (5f, 1.6f, 7), (8.66f, .34f, 3), (9f, .66f, 6), (9.66f, .34f, 7), (10f, .66f, 10), (10.66f, .34f, 12), (11f, 1f, 15), (12f, 2.6f, 13),
                (16.66f, .34f, 8), (17f, .66f, 11), (17.66f, .34f, 12), (18f, 1.4f, 15), (20f, .66f, 17), (20.66f, .34f, 15), (21f, 1.6f, 12), (24f, .66f, 10), (24.66f, .34f, 7), (25f, .66f, 6), (25.66f, .34f, 3), (26f, 1.4f, 0), (28f, .66f, 4), (28.66f, .34f, 7), (29f, 1.6f, 13),
                (32.66f, .34f, 14), (33f, .66f, 12), (33.66f, .34f, 8), (34f, 1.4f, 5), (36.66f, .34f, 2), (37f, .66f, 5), (37.66f, .34f, 8), (38f, 1.4f, 11), (40f, 1f, 10), (41f, .66f, 7), (41.66f, 1.6f, 3), (45f, .5f, 10), (45.66f, .5f, 14), (46.33f, 1f, 17),
                (48f, 1.6f, 22), (49.66f, .34f, 19), (50f, .66f, 18), (50.66f, 1.2f, 15), (52.66f, .34f, 12), (53f, .33f, 15), (53.33f, .33f, 18), (53.66f, .34f, 19), (54f, 1.6f, 22), (56f, .66f, 24), (56.66f, .34f, 22), (57f, .66f, 19), (57.66f, .34f, 18), (58f, 2.4f, 15),
                (64f, .33f, 8), (64.33f, .33f, 12), (64.66f, .34f, 15), (65f, 1f, 20), (66f, .66f, 18), (66.66f, 1.2f, 15), (68.66f, .34f, 11), (69f, 1.6f, 12), (72f, .66f, 15), (72.66f, .34f, 12), (73f, .66f, 10), (73.66f, .34f, 7), (74f, 1.6f, 6), (76f, 1f, 7), (77f, 1.6f, 13),
                (80f, 1.2f, 17), (81.66f, .34f, 14), (82f, .66f, 12), (82.66f, .8f, 8), (84f, .66f, 7), (84.66f, .34f, 10), (85f, 1.6f, 14), (88f, .5f, 15), (88.66f, .5f, 12), (89.33f, .5f, 10), (90f, 3f, 3) })
                s.Note(at, len, n, Tone.Reed, .27f);
            return s.Done(.3f);
        }

        // Yakamoz dansı: hicaz renginde, dört vuruşluk dans ritmi, bakır üflemeler.
        static float[] Dance()
        {
            var s = new Sheet(64, .468f);
            int[] root = { 0, 0, 1, 0, 5, 5, 1, 0 };
            for (int b = 0; b < 16; b++)
            {
                int r = root[b % 8];
                bool minor = r == 5;
                for (int k = 0; k < 4; k++)
                {
                    s.Kick(b * 4 + k, .62f);
                    s.Hat(b * 4 + k + .5f, .20f, 34);
                    s.Hat(b * 4 + k + .25f, .07f); s.Hat(b * 4 + k + .75f, .07f);
                    if (k % 2 == 1) s.Snare(b * 4 + k, .30f);
                    s.Note(b * 4 + k, .4f, r - 24, Tone.Bass, .42f);
                    s.Note(b * 4 + k + .5f, .4f, r - 12, Tone.Bass, .32f);
                }
                foreach (int n in new[] { r, r + (minor ? 3 : 4), r + 7 })
                {
                    s.Note(b * 4, 3.9f, n, Tone.Strings, .07f);
                    if (b % 2 == 1) foreach (var (d, l) in new[] { (1.5f, .3f), (2.25f, .25f), (3f, .7f) }) s.Note(b * 4 + d, l, n + 12, Tone.Brass, .09f);
                }
                if (b % 4 == 3) for (int k = 0; k < 6; k++) s.Snare(b * 4 + 2.5f + k * .25f, .12f + k * .03f);
            }
            var tune = new[] {
                (0f, .5f, 12), (.5f, .5f, 13), (1f, .5f, 16), (1.5f, .5f, 13), (2f, 1f, 12), (3f, .5f, 10), (3.5f, .5f, 8), (4f, 1f, 7), (5f, .5f, 8), (5.5f, .5f, 10), (6f, 2f, 12),
                (8f, .5f, 13), (8.5f, .5f, 16), (9f, .5f, 17), (9.5f, .5f, 16), (10f, 1f, 13), (11f, .5f, 12), (11.5f, .5f, 10), (12f, 1f, 12), (13f, .5f, 13), (13.5f, .5f, 12), (14f, 2f, 12),
                (16f, .5f, 17), (16.5f, .5f, 19), (17f, .5f, 20), (17.5f, .5f, 19), (18f, 1f, 17), (19f, 1f, 20), (20f, 1f, 19), (21f, .5f, 17), (21.5f, .5f, 16), (22f, 2f, 17),
                (24f, .5f, 16), (24.5f, .5f, 17), (25f, .5f, 16), (25.5f, .5f, 13), (26f, 1f, 13), (27f, 1f, 10), (28f, .5f, 12), (28.5f, .5f, 13), (29f, .5f, 10), (29.5f, .5f, 13), (30f, 2f, 12) };
            foreach (var (at, len, n) in tune)
            {
                s.Note(at, len, n, Tone.Reed, .20f);
                s.Note(at + 32, len, n, Tone.Brass, .20f);
                s.Note(at + 32, len, n + 12, Tone.Strings, .11f);
            }
            return s.Done(.28f);
        }

        // Yıldızın şarkısı: ağır başlar, ikinci yarıda davul ve yaylılar girer.
        static float[] Ballad()
        {
            var s = new Sheet(64, .74f);
            int[][] c = { new[] { 0, 3, 7 }, new[] { -4, 0, 3 }, new[] { 3, 7, 10 }, new[] { -2, 2, 5 }, new[] { 0, 3, 7 }, new[] { -4, 0, 3 }, new[] { 5, 8, 12 }, new[] { -5, -1, 2 } };
            for (int b = 0; b < 16; b++)
            {
                var h = c[b % 8];
                for (int k = 0; k < 8; k++) s.Note(b * 4 + k * .5f, .5f, h[new[] { 0, 1, 2, 1, 0, 1, 2, 1 }[k]] + (k is 2 or 6 ? 12 : 0), Tone.Piano, .16f);
                s.Note(b * 4, 2, h[0] - 24 + (h[0] < -3 ? 12 : 0), Tone.Bass, .34f);
                s.Note(b * 4 + 2.5f, 1.4f, h[0] - 24 + (h[0] < -3 ? 12 : 0), Tone.Bass, .28f);
                foreach (int n in h) s.Note(b * 4, 4, n + (b >= 8 ? 12 : 0), Tone.Strings, b >= 8 ? .085f : .05f);
                if (b < 8) continue;
                s.Kick(b * 4, .5f); s.Kick(b * 4 + 2.5f, .4f);
                s.Snare(b * 4 + 1, .22f); s.Snare(b * 4 + 3, .22f);
                for (int k = 0; k < 8; k++) s.Hat(b * 4 + k * .5f, .08f);
            }
            foreach (var (at, len, n) in new[] {
                (0f, 1.5f, 7), (1.5f, .5f, 8), (2f, 1.5f, 10), (3.5f, .5f, 8), (4f, 2.5f, 7), (7f, .5f, 3), (7.5f, .5f, 5), (8f, 1.5f, 7), (9.5f, .5f, 10), (10f, 1.5f, 12), (11.5f, .5f, 10), (12f, 3f, 5),
                (16f, 1.5f, 7), (17.5f, .5f, 8), (18f, 1.5f, 10), (19.5f, .5f, 12), (20f, 2.5f, 15), (23f, .5f, 12), (23.5f, .5f, 10), (24f, 1.5f, 8), (25.5f, .5f, 12), (26f, 2f, 17), (28f, 1f, 14), (29f, 1f, 11), (30f, 1.8f, 14),
                (32f, 1.5f, 15), (33.5f, .5f, 14), (34f, 2f, 12), (36f, 1f, 12), (37f, 1f, 15), (38f, 1.8f, 20), (40f, 1.5f, 19), (41.5f, .5f, 17), (42f, 2f, 15), (44f, 1.5f, 14), (45.5f, .5f, 12), (46f, 1.8f, 10),
                (48f, 1.5f, 12), (49.5f, .5f, 14), (50f, 2f, 15), (52f, 1f, 15), (53f, 1f, 17), (54f, 1.8f, 20), (56f, 2f, 17), (58f, 1f, 15), (59f, 1f, 12), (60f, 1.5f, 11), (61.5f, .5f, 14), (62f, 1.8f, 12) })
            {
                s.Note(at, len, n, Tone.Voice, .30f);
                if (at >= 32) s.Note(at, len, n - 12, Tone.Strings, .08f);
            }
            return s.Done(.5f);
        }
    }
}
