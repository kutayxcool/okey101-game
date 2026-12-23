using System.Threading.Tasks;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Müzik seti: alçak dolabın üstünde pikap, kasetçalar ve ışıklı ekolayzer; iki yanında ayaklı hoparlör.
    internal sealed class HomeStereo : MonoBehaviour
    {
        static readonly string[] Tapes = { "Mahalle Oyunu", "Boğaz Akşamı", "Salon Tangosu" };
        static readonly AudioClip[] clips = new AudioClip[3];
        static readonly Task<float[]>[] scores = new Task<float[]>[2];
        AudioSource source;
        Transform[] bars;
        Transform platter, reelA, reelB;
        Renderer power;
        int tape = -1;
        bool paused;

        internal static void Build(Transform g)
        {
            Vector3 P(float x, float y, float z) => new(x, y, z);
            var s = Group(g, "Müzik seti", P(.88f, 0, -3.1f), -90);
            Material wood = Finish(0x5b3620, .5f), black = Finish(0x1a1b1f, .6f), face = Finish(0xb9bdc4, .6f, .3f);
            Soft(s, P(0, .34f, 0), P(1.30f, .42f, .42f), .015f, wood, "Dolap");
            Soft(s, P(0, .565f, 0), P(1.36f, .035f, .46f), .012f, wood, "Dolap üstü");
            foreach (int k in new[] { -1, 1 })
            {
                // Plak gözü: sırt sırta plaklar.
                Block(s, P(k * .32f, .34f, .205f), P(.56f, .34f, .012f), Finish(0x15110f, .3f), 0x15110f);
                for (int i = 0; i < 26; i++) Box(s, P(k * .32f - .25f + i * .02f, .325f, .212f), P(.013f, .27f + i * 7 % 3 * .008f, .006f), new[] { 0xb8402e, 0x2f5f8a, 0xe4c65a, 0xe9e2d0, 0x4a7a4c, 0x6b3a6e }[(i * 5 + k + 1) % 6]);
                foreach (int z in new[] { -1, 1 }) Disc(s, P(k * .58f, .065f, z * .15f), .035f, .13f, 0x3a2114);
                // Hoparlör: ızgara, üç hoparlör konisi.
                var box = Root(s, "Hoparlör", P(k * .90f, 0, 0));
                Soft(box, P(0, .46f, 0), P(.32f, .90f, .32f), .018f, wood, "Kabin");
                Soft(box, P(0, .46f, .158f), P(.28f, .85f, .012f), .006f, black, "Ön yüz");
                foreach (var (y, r) in new[] { (.26f, .115f), (.52f, .072f), (.70f, .040f) })
                {
                    Disc(box, P(0, y, .166f), r * 2, .012f, 0x3a3c42).localEulerAngles = P(90, 0, 0);
                    Disc(box, P(0, y, .170f), r * 1.72f, .012f, 0x0c0c0e).localEulerAngles = P(90, 0, 0);
                    Ball(box, P(0, y, .175f), P(r * .62f, r * .62f, r * .3f), 0x2a2c31);
                }
                Box(box, P(0, .83f, .166f), P(.07f, .018f, .004f), 0xd2a142);
                StreetKit.Blocker(box, P(0, .46f, 0), P(.32f, .92f, .34f));
            }
            StreetKit.Blocker(s, P(0, .29f, 0), P(1.36f, .58f, .46f));
            // Pikap.
            var deck = Root(s, "Pikap", P(-.33f, .583f, 0));
            Soft(deck, P(0, .045f, 0), P(.46f, .09f, .36f), .012f, wood, "Pikap gövdesi");
            Block(deck, P(0, .092f, 0), P(.44f, .006f, .34f), face, 0xb9bdc4);
            var platter = Root(deck, "Plak", P(-.05f, .102f, 0));
            Disc(platter, default, .30f, .008f, 0x101012);
            for (int i = 0; i < 3; i++) Disc(platter, P(0, .0045f, 0), .27f - i * .05f, .001f, i % 2 == 0 ? 0x1c1c20 : 0x101012);
            Disc(platter, P(0, .006f, 0), .10f, .002f, 0xb8402e);
            Box(platter, P(.028f, .0075f, 0), P(.026f, .001f, .010f), 0xf0e6d2);
            Disc(deck, P(.17f, .115f, -.11f), .045f, .04f, 0x2a2c31);
            Put(deck, "Kol", Tube(Smooth(4, P(.17f, .135f, -.13f), P(.17f, .137f, .02f), P(.13f, .125f, .11f)), .005f, 7), face);
            // Üst üste kasetçalar, ekolayzer ve amfi.
            var tower = Root(s, "Kasetçalar", P(.28f, .583f, 0));
            for (int i = 0; i < 3; i++)
            {
                Soft(tower, P(0, .062f + i * .125f, 0), P(.52f, .118f, .34f), .008f, black, "Kat");
                Block(tower, P(0, .062f + i * .125f, .171f), P(.50f, .104f, .008f), face, 0xb9bdc4);
            }
            Disc(tower, P(.18f, .062f, .182f), .062f, .024f, 0x3a3c42).localEulerAngles = P(90, 0, 0);
            Box(tower, P(.18f, .085f, .196f), P(.004f, .02f, .002f), 0xffffff);
            for (int i = 0; i < 5; i++) Disc(tower, P(-.20f + i * .06f, .062f, .180f), .026f, .018f, 0x3a3c42).localEulerAngles = P(90, 0, 0);
            Block(tower, P(0, .187f, .176f), P(.40f, .082f, .004f), Finish(0x07090c, .8f), 0x07090c);
            var stereo = s.gameObject.AddComponent<HomeStereo>();
            stereo.bars = new Transform[14];
            for (int i = 0; i < 14; i++)
            {
                var bar = Root(tower, "Çubuk", P(-.182f + i * .028f, .152f, .179f));
                Box(bar, P(0, .5f, 0), P(.018f, 1, .002f), i > 10 ? 0xff5a3c : 0x3ce0a0, true);
                bar.localScale = P(1, .004f, 1);
                stereo.bars[i] = bar;
            }
            // Çift kaset gözü: camın ardında dönen makaralar.
            foreach (int k in new[] { -1, 1 })
            {
                Block(tower, P(k * .13f, .318f, .176f), P(.20f, .075f, .004f), Finish(0x101216, .85f), 0x101216);
                Block(tower, P(k * .13f, .318f, .179f), P(.13f, .052f, .002f), Finish(k < 0 ? 0xe9e2d0 : 0xb8402e, .3f), 0xe9e2d0);
            }
            stereo.reelA = Root(tower, "Makara", P(-.153f, .318f, .182f));
            stereo.reelB = Root(tower, "Makara", P(-.107f, .318f, .182f));
            foreach (var reel in new[] { stereo.reelA, stereo.reelB })
            {
                Disc(reel, default, .026f, .003f, 0xf5f5f5).localEulerAngles = P(90, 0, 0);
                for (int i = 0; i < 3; i++) Box(reel, P(0, 0, .002f), P(.022f, .004f, .002f), 0x2a2c31).localEulerAngles = P(0, 0, i * 60);
            }
            var light = Box(tower, P(-.22f, .095f, .178f), P(.012f, .012f, .004f), 0xff3a28, true);
            stereo.power = light.GetComponent<Renderer>();
            stereo.power.enabled = false;
            stereo.platter = platter;
            for (int i = 0; i < 5; i++) Box(s, P(.60f, .592f + i * .017f, .06f), P(.11f, .016f, .07f), new[] { 0xe9e2d0, 0x2f5f8a, 0xb8402e, 0xe9e2d0, 0x4a7a4c }[i]).localEulerAngles = P(0, i * 9 - 12, 0);
            Weld(s, 0, tower, platter);
            stereo.source = HouseSounds.Source(tower);
            stereo.source.minDistance = 1.6f;
            stereo.source.maxDistance = 14;
            var hit = Root(s, "Düğmeler", P(0, .72f, .05f)).gameObject.AddComponent<BoxCollider>();
            hit.size = P(1.3f, .42f, .46f);
            hit.isTrigger = true;
            var act = hit.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => stereo.tape < 0 ? $"Kaset tak: {Tapes[0]}" : stereo.tape + 1 < Tapes.Length ? $"Kaseti değiştir: {Tapes[stereo.tape + 1]}" : "Müzik setini kapat";
            act.Use = stereo.Next;
            Compose();
        }

        /// <summary>Kasetin ezgisi; henüz bestelenmediyse null. Telefonun müzik uygulaması da bunları çalar.</summary>
        internal static AudioClip Tape(int i)
        {
            if (clips[i]) return clips[i];
            if (i == 2) return clips[2] = SalonBand.Tune();
            if (scores[i] == null || !scores[i].IsCompleted) return null;
            var data = scores[i].Result;
            clips[i] = AudioClip.Create(Tapes[i], data.Length, 1, HomeTapes.Rate, false);
            clips[i].SetData(data, 0);
            scores[i] = null;
            return clips[i];
        }

        internal static void Compose()
        {
            for (int i = 0; i < scores.Length; i++)
            {
                int which = i;
                if (!clips[i]) scores[i] ??= Task.Run(() => HomeTapes.Write(which));
            }
            SalonBand.Compose();
        }

        void Next()
        {
            tape = tape + 1 < Tapes.Length ? tape + 1 : -1;
            power.enabled = tape >= 0;
            source.Stop();
            if (tape < 0) return;
            if (tape < 2) scores[tape]?.Wait();
            source.clip = Tape(tape);
            source.loop = true;
            source.volume = .42f * Bootstrap.Current.settings.sfxVolume;
            source.PlayDelayed(.35f);
        }

        void OnDisable()
        {
            if (tape < 0) return;
            tape = Tapes.Length - 1;
            Next();
        }

        readonly float[] wave = new float[256];
        void Update()
        {
            if (paused != HouseHud.Frozen)
            {
                paused = HouseHud.Frozen;
                if (paused) source.Pause(); else source.UnPause();
            }
            if (paused) return;
            bool on = tape >= 0 && source.isPlaying;
            if (on)
            {
                platter.Rotate(0, 200 * Time.deltaTime, 0);
                reelA.Rotate(0, 0, -150 * Time.deltaTime);
                reelB.Rotate(0, 0, -110 * Time.deltaTime);
                source.GetOutputData(wave, 0);
            }
            for (int i = 0; i < bars.Length; i++)
            {
                float loud = 0;
                if (on) for (int k = 0; k < 16; k++) loud = Mathf.Max(loud, Mathf.Abs(wave[(i * 17 + k * 3) % 256]));
                float to = .004f + Mathf.Clamp01(loud * 6 * (.7f + .5f * Mathf.Sin(i * 1.7f + Time.time * 5))) * .066f;
                var scale = bars[i].localScale;
                scale.y = Mathf.Lerp(scale.y, to, Time.deltaTime * (to > scale.y ? 22 : 7));
                bars[i].localScale = scale;
            }
        }
    }

    // Kasetlerin ezgileri: telli saz (Karplus-Strong), yaylı fon, bas ve darbuka. Ezgiler bu oyun için yazıldı.
    internal static class HomeTapes
    {
        internal const int Rate = 22050;

        internal static float[] Write(int tape) => tape == 0 ? Dance() : Evening();

        static float Hz(int semi) => 220 * Mathf.Pow(2, semi / 12f);

        static void Pluck(float[] data, float at, float len, int semi, float gain, float damp = .496f, int seed = 1)
        {
            int from = (int)(at * Rate), n = (int)(len * Rate), size = Mathf.Max(2, Mathf.RoundToInt(Rate / Hz(semi)));
            var r = new System.Random(seed * 31 + semi);
            var ring = new float[size];
            float last = 0;
            for (int i = 0; i < size; i++) ring[i] = last = last * .4f + ((float)r.NextDouble() * 2 - 1) * .6f;
            for (int i = 0; i < n; i++)
            {
                int k = i % size, next = (k + 1) % size;
                float s = ring[k];
                ring[k] = damp * (ring[k] + ring[next]);
                data[(from + i) % data.Length] += s * gain * Mathf.Clamp01((n - i) / (Rate * .03f));
            }
        }

        static void String(float[] data, float at, float len, int semi, float gain)
        {
            int from = (int)(at * Rate), n = (int)(len * 1.08f * Rate);
            float phase = 0, hz = Hz(semi);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, end = (float)(n - i) / Rate;
                phase += hz * (1 + .005f * Mathf.Sin(t * 34) * Mathf.Clamp01(t * 3)) / Rate;
                float w = phase * 2 * Mathf.PI;
                data[(from + i) % data.Length] += gain * Mathf.Clamp01(t * 6) * Mathf.Clamp01(end * 7) * (Mathf.Sin(w) + .4f * Mathf.Sin(2 * w) + .24f * Mathf.Sin(3 * w) + .1f * Mathf.Sin(4 * w));
            }
        }

        static void Drum(float[] data, float at, bool dum, float gain)
        {
            int from = (int)(at * Rate), n = Rate / (dum ? 4 : 9);
            var r = new System.Random(dum ? 5 : 9);
            float low = 0, phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, w = (float)r.NextDouble() * 2 - 1;
                low += (w - low) * .3f;
                phase += (dum ? 72 + 60 * Mathf.Exp(-t * 40) : 340) / Rate;
                float s = dum ? Mathf.Sin(phase * 2 * Mathf.PI) * Mathf.Exp(-t * 15) + low * .25f * Mathf.Exp(-t * 60)
                    : (.35f * Mathf.Sin(phase * 2 * Mathf.PI) + (w - low) * .7f) * Mathf.Exp(-t * 46);
                data[(from + i) % data.Length] += s * gain * Mathf.Clamp01(t * 700);
            }
        }

        static float[] Finish(float[] data)
        {
            float peak = .001f;
            foreach (float s in data) peak = Mathf.Max(peak, Mathf.Abs(s));
            for (int i = 0; i < data.Length; i++) data[i] = data[i] / peak * .88f;
            return data;
        }

        // Dokuz sekizlik (2+2+2+3) oynak ezgi, hicaz dizisi.
        static float[] Dance()
        {
            const float Tick = .168f;
            int[] scale = { 0, 1, 4, 5, 7, 8, 10, 12, 13, 16 };
            (int len, int deg)[][] bars =
            {
                new[] { (2, 4), (2, 5), (2, 4), (1, 3), (1, 2), (1, 3) }, new[] { (2, 4), (2, 4), (2, 5), (1, 4), (1, 3), (1, 2) },
                new[] { (2, 3), (2, 4), (2, 3), (1, 2), (1, 1), (1, 2) }, new[] { (2, 1), (2, 2), (2, 1), (3, 0) },
                new[] { (2, 7), (2, 7), (2, 8), (1, 7), (1, 6), (1, 5) }, new[] { (2, 6), (2, 5), (2, 6), (1, 5), (1, 4), (1, 3) },
                new[] { (2, 4), (2, 5), (2, 4), (1, 3), (1, 2), (1, 1) }, new[] { (2, 2), (2, 1), (2, 1), (3, 0) },
                new[] { (1, 4), (1, 5), (1, 4), (1, 3), (2, 4), (1, 2), (1, 3), (1, 4) }, new[] { (1, 5), (1, 4), (1, 5), (1, 6), (2, 7), (1, 5), (1, 4), (1, 3) },
            };
            int[] form = { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 6, 7, 4, 5, 6, 7, 8, 9, 2, 3 }, root = { 0, 0, 1, 0, 0, 1, 1, 0, 0, 5 };
            var data = new float[(int)(form.Length * 9 * Tick * Rate)];
            for (int b = 0; b < form.Length; b++)
            {
                float t = b * 9 * Tick;
                foreach (var (len, deg) in bars[form[b]])
                {
                    int semi = scale[deg];
                    Pluck(data, t, len * Tick + .35f, semi + 12, .55f, .497f, b);
                    Pluck(data, t + .012f, len * Tick + .3f, semi, .32f, .497f, b + 50);
                    if (len > 1 && form[b] < 8) Pluck(data, t + Tick, Tick + .2f, semi + 12, .24f, .495f, b + 9);
                    if (b >= 8 && b < 16) String(data, t, len * Tick, semi + 12, .055f);
                    t += len * Tick;
                }
                t = b * 9 * Tick;
                foreach (int k in new[] { 0, 2, 4, 6 }) Pluck(data, t + k * Tick, Tick * 1.9f, root[form[b]] - 24 + (k is 2 or 6 ? 7 : 0), .5f, .498f, k);
                foreach (var (k, dum, g) in new[] { (0, true, .75f), (2, false, .4f), (3, false, .2f), (4, true, .6f), (6, false, .45f), (7, false, .22f), (8, false, .34f) }) Drum(data, t + k * Tick, dum, g);
            }
            return Finish(data);
        }

        // Ağır dört dörtlük, la minör: kırık akorlar üstünde yaylı ve saz.
        static float[] Evening()
        {
            const float Beat = .60f;
            int[][] chords =
            {
                new[] { 0, 3, 7 }, new[] { -4, 0, 3 }, new[] { 3, 7, 10 }, new[] { -2, 2, 5 }, new[] { 0, 3, 7 }, new[] { 5, 8, 12 }, new[] { -5, -1, 2 }, new[] { 0, 3, 7 },
                new[] { 5, 8, 12 }, new[] { 0, 3, 7 }, new[] { -2, 2, 5 }, new[] { 3, 7, 10 }, new[] { -4, 0, 3 }, new[] { 5, 8, 12 }, new[] { -5, -1, 2 }, new[] { 0, 3, 7 },
            };
            (float at, float len, int note)[] tune =
            {
                (0, 2, 7), (2, 1, 8), (3, 1, 7), (4, 3, 3), (7, 1, 5), (8, 1.5f, 7), (9.5f, .5f, 10), (10, 2, 12), (12, 3, 10), (15, 1, 8),
                (16, 1.5f, 7), (17.5f, .5f, 8), (18, 1, 7), (19, 1, 3), (20, 2, 8), (22, 2, 5), (24, 1, 2), (25, 1, 3), (26, 1, 5), (27, 1, -1), (28, 4, 0),
                (32, 2, 12), (34, 1, 14), (35, 1, 12), (36, 3, 15), (39, 1, 12), (40, 1.5f, 14), (41.5f, .5f, 12), (42, 2, 10), (44, 3, 7), (47, 1, 10),
                (48, 2, 12), (50, 1, 8), (51, 1, 7), (52, 2, 8), (54, 1, 5), (55, 1, 3), (56, 1, 2), (57, 1, 5), (58, 2, 11), (60, 3.6f, 12),
            };
            var data = new float[(int)(64 * Beat * Rate)];
            for (int b = 0; b < 16; b++)
            {
                var c = chords[b];
                int[] order = { 0, 2, 1, 2, 0, 2, 1, 2 };
                for (int k = 0; k < 8; k++) Pluck(data, (b * 4 + k * .5f) * Beat, Beat * 1.3f, c[order[k]] + (k == 4 ? 12 : 0), .26f, .498f, k);
                foreach (int k in new[] { 0, 2 }) Pluck(data, (b * 4 + k) * Beat, Beat * 2, c[k == 0 ? 0 : 2] - 24, .42f, .4985f, 3);
                foreach (int s in c) String(data, b * 4 * Beat, 4 * Beat, s, .022f);
                Drum(data, b * 4 * Beat, true, .28f);
                Drum(data, (b * 4 + 2.5f) * Beat, false, .10f);
            }
            foreach (var (at, len, note) in tune)
            {
                String(data, at * Beat, len * Beat, note + 12, at >= 32 ? .11f : .05f);
                if (at < 32) Pluck(data, at * Beat, len * Beat + .5f, note + 12, .5f, .4982f, (int)at);
            }
            return Finish(data);
        }
    }
}
