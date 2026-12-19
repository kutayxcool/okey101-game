using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Procedural kahvehane ambience: soft background murmur, distant tile shuffling & teacup clinks, deal shuffle SFX.
    internal sealed class Ambience
    {
        readonly AudioSource roomLoop, fxSource, distantSource;
        static AudioClip murmurClip, shuffleClip, distantClinkClip, dealClip, popClip;
        float nextDistant, lastDealAt = -10f;

        public static void PrewarmClips() => EnsureClips();

        public Ambience(Transform root)
        {
            EnsureClips();

            roomLoop = Root(root, "KahveOrtamSesi").gameObject.AddComponent<AudioSource>();
            roomLoop.clip = murmurClip;
            roomLoop.loop = true;
            roomLoop.volume = .16f;
            roomLoop.spatialBlend = 0f;
            roomLoop.Play();

            fxSource = Root(root, "MasaEfektSesi", new(0, .82f, 0)).gameObject.AddComponent<AudioSource>();
            fxSource.spatialBlend = .35f;

            distantSource = Root(root, "UzakMasaSesi", new(3.2f, 1.0f, 3.2f)).gameObject.AddComponent<AudioSource>();
            distantSource.spatialBlend = 1f;
            distantSource.minDistance = 1.5f;
            distantSource.maxDistance = 12f;
            nextDistant = Time.time + Random.Range(5f, 11f);
        }

        static void EnsureClips()
        {
            if (!murmurClip)
            {
                // Seamless 4-second warm kahvehane background murmur (gentle low-passed pink/brown room tone).
                const int n = 44100 * 4;
                float[] s = new float[n];
                var r = new System.Random(1010);
                float b0 = 0, b1 = 0, b2 = 0, prev = 0;
                for (int i = 0; i < n; i++)
                {
                    float t = i / 44100f;
                    float w = (float)(r.NextDouble() * 2 - 1);
                    b0 = .985f * b0 + w * .04f;
                    b1 = .955f * b1 + w * .06f;
                    b2 = .880f * b2 + w * .08f;
                    // Gentle syllabic low murmur modulation (distant indistinct conversation warmth).
                    float cad1 = .55f + .45f * Mathf.Sin(t * 2.5f * Mathf.PI) * Mathf.Sin(t * 1.0f * Mathf.PI);
                    float cad2 = .6f + .4f * Mathf.Sin(t * 3.5f * Mathf.PI + 1.3f);
                    float raw = (b0 * 1.1f + b1 * .7f * cad1 + b2 * .35f * cad2);
                    prev = prev * .90f + raw * .10f;
                    s[i] = prev * .55f;
                }
                // Cross-fade ends so loop boundary is completely inaudible.
                const int fade = 4410;
                for (int i = 0; i < fade; i++)
                {
                    float k = (float)i / fade;
                    s[i] = Mathf.Lerp(s[n - fade + i], s[i], k);
                }
                murmurClip = AudioClip.Create("KahvehaneUğultu", n, 1, 44100, false);
                murmurClip.SetData(s, 0);
            }

            if (!shuffleClip) shuffleClip = MakeTileCascade("UzakTaşKarıştırma", 1.8f, 22, 202);
            if (!dealClip) dealClip = MakeTileCascade("TaşDağıtma", 1.55f, 28, 303);

            if (!distantClinkClip)
            {
                float[] s = new float[14000];
                for (int i = 0; i < s.Length; i++)
                {
                    float t = i / 44100f;
                    float a = (Mathf.Sin(2f * Mathf.PI * 2340f * t) * .45f + Mathf.Sin(2f * Mathf.PI * 4120f * t) * .22f) * Mathf.Exp(-24f * t);
                    float t2 = t - .15f;
                    float b = t2 > 0 ? (Mathf.Sin(2f * Mathf.PI * 2460f * t2) * .40f + Mathf.Sin(2f * Mathf.PI * 4320f * t2) * .18f) * Mathf.Exp(-26f * t2) : 0f;
                    s[i] = (a + b) * .22f;
                }
                distantClinkClip = AudioClip.Create("UzakKaşık", s.Length, 1, 44100, false);
                distantClinkClip.SetData(s, 0);
            }

            if (!popClip)
            {
                float[] s = new float[3600];
                for (int i = 0; i < s.Length; i++)
                {
                    float t = i / 44100f;
                    float freq = 520f + 980f * Mathf.Exp(-40f * t);
                    s[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-42f * t) * .35f;
                }
                popClip = AudioClip.Create("SözBalonu", s.Length, 1, 44100, false);
                popClip.SetData(s, 0);
            }
        }

        // Realistic acrylic/melamine Okey tile click synthesizer (band-passed noise + woody resonance, zero sine beep!).
        public static void StampTileHit(float[] buf, int start, float pitch, float amp, bool felt, System.Random r)
        {
            const float sr = 44100f;
            // Two-pole resonant band-pass filters tuned to real melamine tile formants (~1650 Hz & ~3350 Hz) + wood thud (~260 Hz).
            float f1 = (felt ? 1350f : 1750f) * pitch, f2 = (felt ? 2850f : 3550f) * pitch, fLow = (felt ? 210f : 340f) * pitch;
            float w1 = 2f * Mathf.PI * f1 / sr, r1 = felt ? .92f : .945f;
            float w2 = 2f * Mathf.PI * f2 / sr, r2 = .93f;
            float wL = 2f * Mathf.PI * fLow / sr, rL = .955f;
            float a1 = -2f * r1 * Mathf.Cos(w1), b1 = r1 * r1;
            float a2 = -2f * r2 * Mathf.Cos(w2), b2 = r2 * r2;
            float aL = -2f * rL * Mathf.Cos(wL), bL = rL * rL;
            float y1a = 0, y1b = 0, y2a = 0, y2b = 0, yLa = 0, yLb = 0;

            int len = Mathf.Min(felt ? 2400 : 1600, buf.Length - start);
            for (int i = 0; i < len; i++)
            {
                float t = i / sr;
                // Ultra-short dry contact impulse (~2.5ms) excites the tile & rack/felt body.
                float exc = (float)(r.NextDouble() * 2 - 1) * Mathf.Exp(-780f * t);
                float y1 = exc * .45f - a1 * y1a - b1 * y1b; y1b = y1a; y1a = y1;
                float y2 = exc * .32f - a2 * y2a - b2 * y2b; y2b = y2a; y2a = y2;
                float yL = exc * (felt ? .58f : .30f) - aL * yLa - bL * yLb; yLb = yLa; yLa = yL;
                float env = Mathf.Exp(-(felt ? 72f : 115f) * t);
                float v = (y1 * .52f + y2 * .30f + yL * (felt ? .75f : .35f)) * env * amp;
                buf[start + i] = Mathf.Clamp(buf[start + i] + v, -.95f, .95f);
            }
        }

        public static AudioClip MakeTileClip(string name, bool felt, bool doubleBounce, int seed)
        {
            int len = doubleBounce ? 3800 : 2600;
            float[] s = new float[len];
            var r = new System.Random(seed);
            StampTileHit(s, 0, 1f, felt ? .85f : .78f, felt, r);
            if (doubleBounce)
                StampTileHit(s, felt ? 720 : 1050, 1.09f, felt ? .34f : .48f, felt, r);
            var c = AudioClip.Create(name, len, 1, 44100, false);
            c.SetData(s, 0);
            return c;
        }

        static AudioClip MakeTileCascade(string name, float seconds, int hits, int seed)
        {
            int n = Mathf.RoundToInt(44100 * seconds);
            float[] s = new float[n];
            var r = new System.Random(seed);
            for (int h = 0; h < hits; h++)
            {
                int start = Mathf.RoundToInt(((float)h / hits + (float)(r.NextDouble() - .5) * .04f) * (n - 2600));
                start = Mathf.Clamp(start, 0, n - 2600);
                float pitch = .86f + (float)r.NextDouble() * .32f;
                float amp = .22f + (float)r.NextDouble() * .20f;
                StampTileHit(s, start, pitch, amp, (h % 3) == 0, r);
            }
            var c = AudioClip.Create(name, n, 1, 44100, false);
            c.SetData(s, 0);
            return c;
        }

        public void PlayDeal()
        {
            if (Time.unscaledTime - lastDealAt < 1.2f) return;
            lastDealAt = Time.unscaledTime;
            if (fxSource && dealClip)
            {
                fxSource.Stop();
                fxSource.pitch = Random.Range(.97f, 1.03f);
                fxSource.PlayOneShot(dealClip, .55f);
            }
        }

        public void PlayChatPop()
        {
            if (fxSource && popClip)
            {
                fxSource.pitch = Random.Range(.95f, 1.10f);
                fxSource.PlayOneShot(popClip, .5f);
            }
        }

        public void Tick()
        {
            if (Time.time < nextDistant || !distantSource) return;
            nextDistant = Time.time + Random.Range(8f, 17f);
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(3.2f, 5.2f);
            distantSource.transform.localPosition = new Vector3(Mathf.Cos(ang) * dist, 1.0f, Mathf.Sin(ang) * dist);
            distantSource.pitch = Random.Range(.90f, 1.12f);
            if (Random.value < .68f)
                distantSource.PlayOneShot(shuffleClip, .32f);
            else
                distantSource.PlayOneShot(distantClinkClip, .28f);
        }
    }
}
