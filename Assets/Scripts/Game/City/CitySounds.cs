using System.Collections.Generic;
using UnityEngine;

namespace Okey.Game
{
    // Yolun sesleri; hepsi burada üretilir. Motor sesi tek silindirin patlamalarıdır, perdesi devirle yükselir.
    internal static class CitySounds
    {
        const int Rate = 22050;
        static readonly Dictionary<string, AudioClip> clips = new();

        static AudioClip Make(string name, float length, System.Func<float, int, float> wave)
        {
            if (clips.TryGetValue(name, out var c) && c) return c;
            var data = new float[Mathf.RoundToInt(Rate * length)];
            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(wave((float)i / Rate, i), -1, 1);
            c = AudioClip.Create(name, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            return clips[name] = c;
        }

        /// <summary>Dönen motor sesi: 0 küçük ve tıkırtılı, 1 tok, 2 kalın ve hırçın, 3 otomobil.</summary>
        internal static AudioClip Engine(int kind)
        {
            // Bir saniyede tam sayıda patlama olur, döngünün eki duyulmaz.
            int beats = kind switch { 0 => 15, 1 => 13, 2 => 18, _ => 30 };
            float low = kind switch { 0 => 118, 1 => 84, 2 => 96, _ => 62 }, high = kind switch { 0 => 510, 1 => 300, 2 => 420, _ => 190 };
            float fall = kind == 3 ? 26 : 34, rasp = kind switch { 0 => .26f, 1 => .14f, 2 => .24f, _ => .06f };
            var rng = new System.Random(41 + kind);
            var noise = new float[Rate];
            float soft = 0;
            for (int i = 0; i < noise.Length; i++) noise[i] = soft = Mathf.Lerp(soft, (float)rng.NextDouble() * 2 - 1, .32f);
            return Make("Motor " + kind, 1, (t, i) =>
            {
                float sum = 0;
                // Önceki patlamanın kuyruğu da duyulur.
                for (int k = 0; k < 3; k++)
                {
                    float beat = Mathf.Floor(t * beats) - k, u = t - beat / beats;
                    int n = ((int)beat + beats * 3) % beats;
                    float hard = kind == 3 ? 1 : n % 2 == 0 ? 1 : .72f;   // dört zamanlının tekdüze olmayan vuruşu
                    float hit = Mathf.Exp(-fall * u) * Mathf.Min(1, u * 900) * hard;
                    sum += hit * (.62f * Mathf.Sin(2 * Mathf.PI * low * u) + .30f * Mathf.Sin(2 * Mathf.PI * high * u + 1) + rasp * noise[(int)(u * Rate * 1.0f + n * 977) % Rate] * 2.2f);
                }
                return sum * .62f;
            });
        }

        internal static AudioClip Horn(int kind) => Make("Korna " + kind, kind == 3 ? .55f : .34f, (t, i) =>
        {
            float a = kind == 3 ? 392 : kind == 2 ? 466 : 587, b = kind == 3 ? 494 : kind == 2 ? 587 : 740, len = kind == 3 ? .55f : .34f;
            float Reed(float hz) { float p = t * hz % 1; return (p < .5f ? 1 : -1) * .30f + Mathf.Sin(2 * Mathf.PI * p) * .5f; }
            return (Reed(a) + Reed(b)) * .42f * Mathf.Clamp01(Mathf.Min(t, len - t) * 60);
        });

        static float hiss;
        static readonly System.Random dice = new(7);
        internal static AudioClip Crash => Make("Çarpma", .8f, (t, i) =>
        {
            hiss = Mathf.Lerp(hiss, (float)dice.NextDouble() * 2 - 1, .45f);
            float ring = 0;
            foreach (var (hz, d) in new[] { (311f, 9f), (547f, 12f), (883f, 15f), (1370f, 21f) }) ring += Mathf.Sin(2 * Mathf.PI * hz * t) * Mathf.Exp(-d * t);
            return (hiss * 1.5f * Mathf.Exp(-14 * t) + ring * .20f + Mathf.Sin(2 * Mathf.PI * 64 * t) * Mathf.Exp(-11 * t) * .8f) * Mathf.Min(1, t * 700);
        });

        static float grit;
        internal static AudioClip Skid => Make("Fren izi", 1, (t, i) =>
        {
            grit = Mathf.Lerp(grit, (float)dice.NextDouble() * 2 - 1, .5f);
            return (grit * .5f + .28f * Mathf.Sin(2 * Mathf.PI * (820 * t + .8f * Mathf.Sin(2 * Mathf.PI * 9 * t)))) * .7f;
        });

        // Akaryakıt pompası: alçak motor uğultusu ve hortumda akan sıvı.
        static float rush;
        internal static AudioClip Pump => Make("Pompa", 1, (t, i) =>
        {
            rush = Mathf.Lerp(rush, (float)dice.NextDouble() * 2 - 1, .18f);
            float hum = Mathf.Sin(2 * Mathf.PI * 100 * t) * .16f + Mathf.Sin(2 * Mathf.PI * 50 * t) * .20f + Mathf.Sin(2 * Mathf.PI * 300 * t) * .05f;
            return hum + rush * .75f * (.8f + .2f * Mathf.Sin(2 * Mathf.PI * 7 * t));
        });

        /// <summary>Tabancanın yuvaya oturması, şalterin atması.</summary>
        internal static AudioClip Clunk => Make("Tak", .28f, (t, i) =>
        {
            float a = Mathf.Exp(-60 * t), b = t > .07f ? Mathf.Exp(-45 * (t - .07f)) : 0;
            return (Mathf.Sin(2 * Mathf.PI * 240 * t) * a + Mathf.Sin(2 * Mathf.PI * 1430 * t) * a * .4f + Mathf.Sin(2 * Mathf.PI * 170 * t) * b * .9f + ((float)dice.NextDouble() * 2 - 1) * (a + b) * .35f) * .8f;
        });

        static float mist;
        /// <summary>Boya tabancası: açılıp kapanan tiz hava.</summary>
        internal static AudioClip Spray => Make("Boya tabancası", 1.7f, (t, i) =>
        {
            float raw = (float)dice.NextDouble() * 2 - 1;
            mist = Mathf.Lerp(mist, raw, .25f);
            float gate = Mathf.Clamp01(Mathf.Min(t, 1.7f - t) * 14) * (t % .58f < .47f ? 1 : .12f);
            return (raw - mist) * .52f * gate;
        });

        /// <summary>Neonun yanması: cızırtı ve tutunan vızıltı.</summary>
        internal static AudioClip Zap => Make("Neon", 1.1f, (t, i) =>
        {
            float on = t < .08f || t is > .17f and < .24f || t > .36f ? 1 : 0, fade = Mathf.Clamp01((1.1f - t) * 3);
            float buzz = Mathf.Sin(2 * Mathf.PI * 100 * t) > 0 ? 1 : -1;
            return (buzz * .13f + Mathf.Sin(2 * Mathf.PI * 2100 * t) * .05f + ((float)dice.NextDouble() * 2 - 1) * .32f * Mathf.Exp(-14 * (t % .18f))) * on * fade;
        });

        /// <summary>Somun sıkma: havalı tabancanın üç vuruşu.</summary>
        internal static AudioClip Wrench => Make("Havalı anahtar", 1.5f, (t, i) =>
        {
            float u = t % .5f, gate = u < .36f ? Mathf.Clamp01(u * 40) : 0;
            float tick = t * 34 % 1;
            return gate * (Mathf.Sin(2 * Mathf.PI * 610 * t) * Mathf.Exp(-9 * tick) * .42f + Mathf.Sin(2 * Mathf.PI * 1270 * t) * Mathf.Exp(-13 * tick) * .22f + ((float)dice.NextDouble() * 2 - 1) * .12f);
        });

        internal static AudioSource Loop(GameObject at, AudioClip clip, float range)
        {
            var s = KiraathanePeople.Source(at, range);
            s.clip = clip;
            s.loop = true;
            s.volume = 0;
            s.minDistance = 2;
            return s;
        }

        /// <summary>Vitesli devir: her viteste düşükten yükseğe çıkar. speed 0–1; sonuç 0–1.</summary>
        internal static float Revs(float speed, bool gas)
        {
            float a = Mathf.Abs(speed);
            if (a < .02f) return gas ? .25f : 0;
            float[] gears = { 0, .20f, .40f, .64f, 1.02f };
            int g = 0;
            while (g < 3 && a > gears[g + 1]) g++;
            return Mathf.Lerp(g == 0 ? .12f : .42f, 1, Mathf.InverseLerp(gears[g], gears[g + 1], a)) * (gas ? 1 : .82f);
        }

        /// <summary>Polis sireni: iki sesin arasında kayan tiz ses.</summary>
        internal static AudioClip Siren => Make("Siren", 2, (t, i) =>
        {
            // Frekans düzgün iner çıkar; faz toplanır ki döngüde çıt sesi olmasın.
            float f = 880 + 330 * Mathf.Sin(2 * Mathf.PI * t / 2);
            wail = i == 0 ? 0 : wail + 2 * Mathf.PI * f / Rate;
            return Mathf.Sin(wail) * .42f + Mathf.Sin(wail * 2) * .16f + Mathf.Sin(wail * 3) * .07f;
        });
        static float wail;

        static float near1, near2, far1;
        /// <summary>Yağmur: uğultu ve yakına düşen damlalar.</summary>
        internal static AudioClip Shower => Make("Yağmur", 3, (t, i) =>
        {
            float raw = (float)dice.NextDouble() * 2 - 1;
            near1 = Mathf.Lerp(near1, raw, .55f);
            near2 = Mathf.Lerp(near2, near1, .30f);
            far1 = Mathf.Lerp(far1, raw, .03f);
            float drop = dice.NextDouble() < .0011 ? raw * .9f : 0;
            // Döngünün iki ucu birbirine karışır.
            float seam = Mathf.Clamp01(Mathf.Min(t, 3 - t) * 30);
            return ((near1 - near2) * .55f + far1 * 1.4f + drop) * (.85f + .15f * seam);
        });
    }
}
