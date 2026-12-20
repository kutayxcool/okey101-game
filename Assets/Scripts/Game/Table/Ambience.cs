using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    internal sealed class Ambience
    {
        readonly AudioSource roomLoop, fxSource, distantSource;
        readonly float baseLoopVolume;
        static AudioClip murmurClip, gardenClip, shuffleClip, distantClinkClip, dealClip, popClip,
            turnCueClip, timerTickClip, pistiClip, jackPistiClip;
        float nextDistant, lastDealAt = -10f;

        public static void PrewarmClips() => EnsureClips();

        // Synthesizes the heavy ambient sample buffers off the main thread so startup stays responsive.
        public static System.Collections.IEnumerator PrewarmClipsAsync()
        {
            if (murmurClip && gardenClip && shuffleClip && dealClip && pistiClip) yield break;
            float[] murmurData = null, gardenData = null, shuffleData = null, dealData = null;
            bool needMurmur = !murmurClip, needGarden = !gardenClip, needShuffle = !shuffleClip, needDeal = !dealClip;

            var task = System.Threading.Tasks.Task.Run(() =>
            {
                if (needMurmur)
                {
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
                        float cad1 = .55f + .45f * Mathf.Sin(t * 2.5f * Mathf.PI) * Mathf.Sin(t * 1.0f * Mathf.PI);
                        float cad2 = .6f + .4f * Mathf.Sin(t * 3.5f * Mathf.PI + 1.3f);
                        float raw = (b0 * 1.1f + b1 * .7f * cad1 + b2 * .35f * cad2);
                        prev = prev * .90f + raw * .10f;
                        s[i] = prev * .55f;
                    }
                    const int fade = 4410;
                    for (int i = 0; i < fade; i++) s[i] = Mathf.Lerp(s[n - fade + i], s[i], (float)i / fade);
                    murmurData = s;
                }
                if (needGarden)
                {
                    const int n = 44100 * 4;
                    float[] s = new float[n];
                    var r = new System.Random(2026);
                    float b0 = 0, b1 = 0, prev = 0;
                    for (int i = 0; i < n; i++)
                    {
                        float t = i / 44100f;
                        float w = (float)(r.NextDouble() * 2 - 1);
                        b0 = .982f * b0 + w * .045f;
                        b1 = .940f * b1 + w * .055f;
                        float breeze = .65f + .35f * Mathf.Sin(t * Mathf.PI * 1.0f);
                        prev = prev * .88f + (b0 * .9f + b1 * .4f) * breeze * .12f;
                        float chirpCycle = (t * 1.5f) % 1f;
                        float chirpEnv = chirpCycle < 0.16f ? Mathf.Sin(chirpCycle / 0.16f * Mathf.PI) * (0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * 36f)) : 0f;
                        float cricket = Mathf.Sin(2f * Mathf.PI * 4150f * t) * chirpEnv * .045f;
                        s[i] = Mathf.Clamp(prev * .52f + cricket, -.95f, .95f);
                    }
                    const int fade = 4410;
                    for (int i = 0; i < fade; i++) s[i] = Mathf.Lerp(s[n - fade + i], s[i], (float)i / fade);
                    gardenData = s;
                }
                if (needShuffle) shuffleData = MakeTileCascadeSamples(1.8f, 22, 202);
                if (needDeal) dealData = MakeTileCascadeSamples(1.55f, 28, 303);
            });

            while (!task.IsCompleted) yield return null;

            if (!murmurClip && murmurData != null)
            {
                murmurClip = AudioClip.Create("KahvehaneUğultu", murmurData.Length, 1, 44100, false);
                murmurClip.SetData(murmurData, 0);
                yield return null;
            }
            if (!gardenClip && gardenData != null)
            {
                gardenClip = AudioClip.Create("CayBahcesiOrtam", gardenData.Length, 1, 44100, false);
                gardenClip.SetData(gardenData, 0);
                yield return null;
            }
            if (!shuffleClip && shuffleData != null)
            {
                shuffleClip = AudioClip.Create("UzakTaşKarıştırma", shuffleData.Length, 1, 44100, false);
                shuffleClip.SetData(shuffleData, 0);
                yield return null;
            }
            if (!dealClip && dealData != null)
            {
                dealClip = AudioClip.Create("TaşDağıtma", dealData.Length, 1, 44100, false);
                dealClip.SetData(dealData, 0);
                yield return null;
            }
            EnsureClips();
        }

        static float[] MakeTileCascadeSamples(float seconds, int hits, int seed)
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
            return s;
        }

        public Ambience(Transform root, int map = 0)
        {
            EnsureClips();

            roomLoop = Root(root, "KahveOrtamSesi").gameObject.AddComponent<AudioSource>();
            string loop = map switch { 1 => "kalabalik_dongu", 2 => "bahce_dongu", _ => "kahvehane_dongu" };
            roomLoop.clip = Resources.Load<AudioClip>("Sounds/Ambience/" + loop);
            if (!roomLoop.clip) roomLoop.clip = map == 2 ? gardenClip : murmurClip;
            roomLoop.loop = true;
            baseLoopVolume = map == 2 ? .20f : .22f;
            roomLoop.volume = baseLoopVolume;
            roomLoop.spatialBlend = 0f;
            roomLoop.timeSamples = Random.Range(0, roomLoop.clip.samples);
            roomLoop.Play();

            var zone = Root(root, "MasaYankısı", new(0, .82f, 0)).gameObject.AddComponent<AudioReverbZone>();
            zone.reverbPreset = map == 2 ? AudioReverbPreset.Plain : AudioReverbPreset.Room;
            zone.minDistance = 4f;
            zone.maxDistance = 14f;

            fxSource = Root(root, "MasaEfektSesi", new(0, .82f, 0)).gameObject.AddComponent<AudioSource>();
            fxSource.spatialBlend = .35f;

            distantSource = Root(root, "UzakMasaSesi", new(3.2f, 1.0f, 3.2f)).gameObject.AddComponent<AudioSource>();
            distantSource.spatialBlend = 1f;
            distantSource.minDistance = 1.5f;
            distantSource.maxDistance = 12f;
            nextDistant = Time.time + Random.Range(5f, 11f);
            ApplySettings(Bootstrap.Current?.settings);
        }

        public void ApplySettings(Settings s)
        {
            float sfx = s != null ? Mathf.Clamp01(s.sfxVolume) : 1f;
            bool bgOn = s == null || s.ambientAudio;
            bool rndOn = s == null || s.randomAmbientSfx;
            if (roomLoop)
            {
                roomLoop.mute = !bgOn;
                roomLoop.volume = bgOn ? baseLoopVolume * sfx : 0f;
            }
            if (fxSource) fxSource.volume = sfx;
            if (distantSource)
            {
                distantSource.mute = !rndOn;
                distantSource.volume = rndOn ? sfx : 0f;
            }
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

            if (!gardenClip)
            {
                // Yazlık Çay Bahçesi: hafif yaz akşamı esintisi + çok nazik cırcır böceği tınısı (4 sn dikişsiz döngü).
                const int n = 44100 * 4;
                float[] s = new float[n];
                var r = new System.Random(2026);
                float b0 = 0, b1 = 0, prev = 0;
                for (int i = 0; i < n; i++)
                {
                    float t = i / 44100f;
                    float w = (float)(r.NextDouble() * 2 - 1);
                    b0 = .982f * b0 + w * .045f;
                    b1 = .940f * b1 + w * .055f;
                    float breeze = .65f + .35f * Mathf.Sin(t * Mathf.PI * 1.0f);
                    prev = prev * .88f + (b0 * .9f + b1 * .4f) * breeze * .12f;

                    // Nazik yaz akşamı cırcır ritmi (4200 Hz yumuşak pulslar)
                    float chirpCycle = (t * 1.5f) % 1f;
                    float chirpEnv = chirpCycle < 0.16f ? Mathf.Sin(chirpCycle / 0.16f * Mathf.PI) * (0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * 36f)) : 0f;
                    float cricket = Mathf.Sin(2f * Mathf.PI * 4150f * t) * chirpEnv * .045f;
                    s[i] = Mathf.Clamp(prev * .52f + cricket, -.95f, .95f);
                }
                const int fade = 4410;
                for (int i = 0; i < fade; i++)
                    s[i] = Mathf.Lerp(s[n - fade + i], s[i], (float)i / fade);
                gardenClip = AudioClip.Create("CayBahcesiOrtam", n, 1, 44100, false);
                gardenClip.SetData(s, 0);
            }

            if (!turnCueClip)
            {
                // Yumuşak sıcak çift nota ("sıra sende" uyarısı)
                const int n = 16000;
                float[] s = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float t = i / 44100f;
                    float n1 = Mathf.Sin(2f * Mathf.PI * 523.25f * t) * Mathf.Exp(-11f * t) * .28f;
                    float t2 = t - .09f;
                    float n2 = t2 > 0 ? Mathf.Sin(2f * Mathf.PI * 659.25f * t2) * Mathf.Exp(-10f * t2) * .30f : 0f;
                    s[i] = n1 + n2;
                }
                turnCueClip = AudioClip.Create("SiraUyari", n, 1, 44100, false);
                turnCueClip.SetData(s, 0);
            }

            if (!timerTickClip)
            {
                const int n = 2205;
                float[] s = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float t = i / 44100f;
                    s[i] = Mathf.Sin(2f * Mathf.PI * 1180f * t) * Mathf.Exp(-75f * t) * .28f;
                }
                timerTickClip = AudioClip.Create("SureTik", n, 1, 44100, false);
                timerTickClip.SetData(s, 0);
            }

            if (!pistiClip) pistiClip = MakeCelebrationClip("PistiKutlama", false);
            if (!jackPistiClip) jackPistiClip = MakeCelebrationClip("ValePistiKutlama", true);
        }

        static AudioClip MakeCelebrationClip(string name, bool jack)
        {
            int n = jack ? 38000 : 28000;
            float[] s = new float[n];
            float[] notes = jack ? new[] { 523.25f, 659.25f, 783.99f, 1046.5f } : new[] { 440f, 554.37f, 659.25f };
            for (int i = 0; i < n; i++)
            {
                float t = i / 44100f;
                float sum = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float dt = t - k * .065f;
                    if (dt < 0f) continue;
                    float env = Mathf.Exp(-4.8f * dt) * Mathf.Clamp01(dt * 120f);
                    sum += (Mathf.Sin(2f * Mathf.PI * notes[k] * dt) * .22f +
                            Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * dt) * .07f) * env;
                }
                s[i] = Mathf.Clamp(sum, -.9f, .9f);
            }
            var clip = AudioClip.Create(name, n, 1, 44100, false);
            clip.SetData(s, 0);
            return clip;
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
            if (fxSource)
            {
                fxSource.Stop();
                fxSource.pitch = Random.Range(.97f, 1.03f);
                fxSource.PlayOneShot(SoundBank.Pick("Sounds/Tiles", "karistirma_") ?? dealClip, .55f);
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

        public void PlayTurnCue()
        {
            if (fxSource && turnCueClip)
            {
                fxSource.pitch = 1f;
                fxSource.PlayOneShot(turnCueClip, .45f);
            }
        }

        public void PlayTimerTick()
        {
            if (fxSource && timerTickClip)
            {
                fxSource.pitch = 1f;
                fxSource.PlayOneShot(timerTickClip, .35f);
            }
        }

        public void PlayPistiCelebration(bool jack)
        {
            var clip = jack ? jackPistiClip : pistiClip;
            if (fxSource && clip)
            {
                fxSource.pitch = 1f;
                fxSource.PlayOneShot(clip, .68f);
            }
        }

        public void Tick()
        {
            if (Time.time < nextDistant || !distantSource) return;
            nextDistant = Time.time + Random.Range(8f, 17f);
            var s = Bootstrap.Current?.settings;
            if (s != null && !s.randomAmbientSfx) return;
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(3.2f, 5.2f);
            distantSource.transform.localPosition = new Vector3(Mathf.Cos(ang) * dist, 1.0f, Mathf.Sin(ang) * dist);
            distantSource.pitch = Random.Range(.95f, 1.05f);
            float choice = Random.value;
            if (choice < .25f && SoundBank.Has("Sounds/Tiles", "tas_"))
                distantSource.PlayOneShot(SoundBank.Pick("Sounds/Tiles", "tas_"), .18f);
            else if (choice < .72f)
                distantSource.PlayOneShot(SoundBank.Pick("Sounds/Tiles", "karistirma_") ?? shuffleClip, .32f);
            else
                distantSource.PlayOneShot(SoundBank.Pick("Sounds/Ambience", "cay_") ?? distantClinkClip, .28f);
        }
    }
}
