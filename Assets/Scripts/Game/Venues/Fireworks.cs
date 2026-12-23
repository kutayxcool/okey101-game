using System.Collections.Generic;
using UnityEngine;

namespace Okey.Game
{
    // Denizin üstünde havai fişekler: ıslıkla yükselen roketler, küre, halka, salkım söğüt, palmiye ve çıtırtılı yıldızlar.
    internal sealed class Fireworks : MonoBehaviour
    {
        enum Shape { Ball, Ring, Willow, Palm, Crackle, Twin }

        struct Rocket { public Vector3 At, Speed; public float Left; public Shape Kind; public Color A, B; public float Size; }

        ParticleSystem sparks, falling, bloom;
        Light flash;
        readonly List<Rocket> rockets = new();
        readonly List<(float at, Vector3 where, Color tone)> crackles = new();
        AudioSource[] voices;
        int voice;
        float next, power;
        System.Random rng;

        /// <summary>Saniyede atılan fişek; 0 ise durur.</summary>
        internal float Rate;
        /// <summary>Fişeklerin çıktığı yerler, kökün yerelinde.</summary>
        internal Vector3[] Pads;
        internal int Burst { get; private set; }

        internal static Fireworks Begin(Transform parent, params Vector3[] pads)
        {
            var f = Shapes.Root(parent, "Havai fişekler").gameObject.AddComponent<Fireworks>();
            f.Pads = pads;
            f.rng = new System.Random(pads.Length * 31 + 7);
            f.sparks = f.Cloud("Kıvılcımlar", .35f, .055f, 9000);
            f.falling = f.Cloud("Salkımlar", .85f, .09f, 6000);
            f.bloom = f.Cloud("Göbek ışığı", 0, 0, 200);
            f.flash = new GameObject("Parıltı").AddComponent<Light>();
            f.flash.transform.SetParent(f.transform, false);
            f.flash.type = LightType.Point;
            f.flash.range = 130;
            f.flash.shadows = LightShadows.None;
            f.flash.cullingMask = 1 << StreetBuilder.Outside;
            f.flash.intensity = 0;
            f.voices = new AudioSource[8];
            for (int i = 0; i < f.voices.Length; i++)
            {
                var a = f.voices[i] = f.gameObject.AddComponent<AudioSource>();
                a.playOnAwake = false;
                a.spatialBlend = 0;
            }
            return f;
        }

        static Material glow;
        ParticleSystem Cloud(string name, float fall, float stretch, int most)
        {
            var p = Shapes.Root(transform, name).gameObject.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = most;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.gravityModifier = fall;
            main.startSpeed = 0;
            var e = p.emission;
            e.enabled = false;
            var s = p.shape;
            s.enabled = false;
            var drag = p.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 1.15f;
            drag.multiplyDragByParticleSize = drag.multiplyDragByParticleVelocity = false;
            var color = p.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, .6f), new GradientColorKey(new Color(1, .62f, .36f), 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.92f, .45f), new GradientAlphaKey(0, 1) });
            color.color = g;
            var draw = p.GetComponent<ParticleSystemRenderer>();
            draw.renderMode = stretch > 0 ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            draw.maxParticleSize = 3;
            draw.velocityScale = stretch;
            draw.lengthScale = 1.1f;
            draw.sharedMaterial = glow ? glow : glow = new Material(Resources.Load<Shader>("Shaders/Kivilcim")) { name = "Kıvılcım" };
            draw.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            p.Play();
            return p;
        }

        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        static readonly Color[] tones =
        {
            new(1, .30f, .26f), new(.36f, .66f, 1), new(.42f, 1, .56f), new(1, .80f, .34f), new(.86f, .46f, 1), new(1, .52f, .74f), new(.52f, 1, .96f), new(1, .96f, .86f)
        };

        internal void Launch(int kind = -1)
        {
            var pad = Pads[rng.Next(Pads.Length)] + new Vector3(R(-5, 5), 0, R(-3, 3));
            float rise = R(1.35f, 1.8f), high = R(26, 39);
            int a = rng.Next(tones.Length);
            rockets.Add(new Rocket
            {
                At = pad, Speed = new Vector3(R(-2.4f, 2.4f), high / rise, R(-1, 1)), Left = rise, Kind = kind < 0 ? (Shape)rng.Next(6) : (Shape)kind,
                A = tones[a], B = tones[(a + 1 + rng.Next(tones.Length - 1)) % tones.Length], Size = R(.85f, 1.25f)
            });
            Play(Whistle(), .10f, R(.9f, 1.25f));
        }

        void Emit(ParticleSystem p, Vector3 at, Vector3 speed, Color c, float life, float size)
        {
            // Bir kıvılcım denizin üstünden seksen metreden görülür: iriliği ona göre.
            if (p != bloom) size *= 1.55f;
            var e = new ParticleSystem.EmitParams { position = at, velocity = speed, startColor = c, startLifetime = life, startSize = size };
            p.Emit(e, 1);
        }

        Vector3 Way()
        {
            float y = R(-1, 1), a = R(0, 2 * Mathf.PI), r = Mathf.Sqrt(1 - y * y);
            return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        }

        void Open(Rocket r)
        {
            Burst++;
            float v = 19 * r.Size;
            switch (r.Kind)
            {
                case Shape.Ball:
                    for (int i = 0; i < 230; i++) Emit(sparks, r.At, Way() * v * R(.90f, 1.02f), r.A, R(1.5f, 2.2f), .34f);
                    for (int i = 0; i < 70; i++) Emit(sparks, r.At, Way() * v * .45f, r.B, R(1.1f, 1.6f), .30f);
                    break;
                case Shape.Ring:
                {
                    var tilt = Quaternion.Euler(R(-60, 60), R(0, 180), R(-40, 40));
                    for (int i = 0; i < 120; i++) { float a = i * 2 * Mathf.PI / 120; Emit(sparks, r.At, tilt * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * v * 1.05f, r.A, R(1.6f, 2), .36f); }
                    for (int i = 0; i < 110; i++) Emit(sparks, r.At, Way() * v * .52f, r.B, R(1.3f, 1.8f), .30f);
                    break;
                }
                case Shape.Willow:
                    for (int i = 0; i < 210; i++) Emit(falling, r.At, Way() * v * R(.55f, .86f), Color.Lerp(tones[3], tones[7], R(0, .5f)), R(2.6f, 3.8f), .28f);
                    break;
                case Shape.Palm:
                    for (int arm = 0; arm < 11; arm++)
                    {
                        float a = arm * 2 * Mathf.PI / 11 + R(-.1f, .1f);
                        var way = new Vector3(Mathf.Cos(a), R(.35f, .8f), Mathf.Sin(a)).normalized;
                        for (int i = 0; i < 20; i++) Emit(falling, r.At, way * v * (.35f + .040f * i) + Way() * .5f, Color.Lerp(r.A, tones[3], i / 26f), R(1.9f, 2.6f), .36f);
                    }
                    break;
                case Shape.Crackle:
                    for (int i = 0; i < 150; i++) Emit(sparks, r.At, Way() * v * R(.7f, 1), r.A, R(1.2f, 1.6f), .32f);
                    for (int i = 0; i < 26; i++) crackles.Add((Time.time + R(1.0f, 1.9f), r.At + Way() * R(8, 14) * r.Size, tones[7]));
                    break;
                default:
                    foreach (int s in new[] { -1, 1 })
                        for (int i = 0; i < 130; i++) { var w = Way(); Emit(sparks, r.At, w * v * .9f, w.x * s > 0 ? r.A : r.B, R(1.5f, 2.1f), .34f); }
                    break;
            }
            // Göbekte bir anlık çiçek ve çevreye vuran ışık.
            Emit(bloom, r.At, default, Color.Lerp(r.A, Color.white, .35f) * new Color(1, 1, 1, .34f), .55f, 24 * r.Size);
            Emit(bloom, r.At, default, new Color(1, 1, 1, .55f), .16f, 7 * r.Size);
            flash.transform.localPosition = r.At;
            flash.color = Color.Lerp(r.A, Color.white, .3f);
            power = Mathf.Max(power, 260 * r.Size);
            Play(Boom(), R(.34f, .50f), R(.82f, 1.12f));
            if (r.Kind is Shape.Crackle or Shape.Willow) Play(Crackle(), .20f, R(.9f, 1.15f));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Rate > 0 && (next -= dt * Rate) <= 0) { next += R(.6f, 1.4f); Launch(); if (rng.Next(3) == 0) Launch(); }
            for (int i = rockets.Count - 1; i >= 0; i--)
            {
                var r = rockets[i];
                r.Left -= dt;
                r.At += r.Speed * dt;
                r.Speed.y -= r.Speed.y * .55f * dt;
                rockets[i] = r;
                for (int k = 0; k < 3; k++) Emit(sparks, r.At - r.Speed * (dt * k / 3f), Way() * .8f + Vector3.down * 2, new Color(1, .78f, .46f, .75f), R(.25f, .6f), R(.16f, .26f));
                if (r.Left > 0) continue;
                rockets.RemoveAt(i);
                Open(r);
            }
            for (int i = crackles.Count - 1; i >= 0; i--)
            {
                var (at, where, tone) = crackles[i];
                if (Time.time < at) continue;
                crackles.RemoveAt(i);
                Emit(bloom, where, default, new Color(1, 1, 1, .8f), .12f, 2.2f);
                for (int k = 0; k < 9; k++) Emit(sparks, where, Way() * 5, tone, R(.25f, .5f), .22f);
            }
            power = Mathf.MoveTowards(power, 0, dt * (120 + power * 2.6f));
            flash.intensity = power;
        }

        // ---------- Sesler: hepsi burada hesaplanır ----------

        void Play(AudioClip c, float volume, float pitch)
        {
            var a = voices[voice = (voice + 1) % voices.Length];
            a.Stop();
            a.clip = c;
            a.pitch = pitch;
            a.panStereo = R(-.4f, .4f);
            a.volume = volume * (Bootstrap.Current ? Mathf.Clamp01(Bootstrap.Current.settings.sfxVolume) : 1);
            a.Play();
        }

        const int Hz = 22050;
        static AudioClip boom, whistle, crackle;
        static AudioClip Make(string name, float seconds, global::System.Func<float, float, float> wave)
        {
            var d = new float[(int)(seconds * Hz)];
            uint dust = 91;
            float peak = .001f;
            for (int i = 0; i < d.Length; i++)
            {
                dust ^= dust << 13; dust ^= dust >> 17; dust ^= dust << 5;
                d[i] = wave((float)i / Hz, dust / 2147483648f - 1);
                peak = Mathf.Max(peak, Mathf.Abs(d[i]));
            }
            for (int i = 0; i < d.Length; i++) d[i] *= .92f / peak * Mathf.Clamp01((d.Length - i) / 400f);
            var c = AudioClip.Create(name, d.Length, 1, Hz, false);
            c.SetData(d, 0);
            return c;
        }
        static AudioClip Boom()
        {
            if (boom) return boom;
            float low = 0, mid = 0;
            // Gövdeye vuran bas, ardından koydan dönen iki yankı.
            return boom = Make("Fişek patlaması", 2.4f, (t, n) =>
            {
                float Hit(float k) => k < 0 ? 0 : Mathf.Exp(-k * 6);
                low += (n - low) * .045f;
                mid += (n - mid) * .30f;
                float e = Hit(t) + .30f * Hit(t - .42f) + .16f * Hit(t - .86f);
                return 3.4f * low * e + .55f * mid * Mathf.Exp(-t * 26) + .8f * Mathf.Sin(2 * Mathf.PI * (44 * t + 1.6f * (1 - Mathf.Exp(-t * 20)))) * Mathf.Exp(-t * 7);
            });
        }
        static AudioClip Whistle()
        {
            if (whistle) return whistle;
            float phase = 0;
            return whistle = Make("Fişek ıslığı", 1.5f, (t, n) =>
            {
                phase += (900 + 1500 * t - 420 * t * t + 30 * Mathf.Sin(t * 60)) / Hz;
                return (Mathf.Sin(2 * Mathf.PI * phase) + .16f * n) * Mathf.Clamp01(t * 8) * Mathf.Pow(Mathf.Clamp01(1 - t / 1.5f), 1.4f);
            });
        }
        static AudioClip Crackle()
        {
            if (crackle) return crackle;
            float pop = 0, held = 0;
            return crackle = Make("Fişek çıtırtısı", 2.2f, (t, n) =>
            {
                float near = Mathf.Exp(-(t - 1.1f) * (t - 1.1f) / .22f);
                if (Mathf.Abs(n) > 1 - .0035f * near) pop = 1;
                pop *= .985f;
                float edge = n - held;
                held = n;
                return edge * pop * near;
            });
        }
    }
}
