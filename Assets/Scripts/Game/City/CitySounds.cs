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

        /// <summary>Kahkaha hâlinin gülüşü: altı kısa "hi", perdesi inerek.</summary>
        internal static AudioClip Giggle => Make("Kıkırdama", 1.5f, (t, i) =>
        {
            float sum = 0;
            for (int k = 0; k < 6; k++)
            {
                float u = t - .06f - k * .19f;
                if (u < 0 || u > .15f) continue;
                float f = 430 - k * 24 + 60 * Mathf.Sin(u * 21), env = Mathf.Sin(Mathf.PI * u / .15f);
                float hiss = Mathf.Sin(i * 12.9898f) * 43758.547f;
                hiss = (hiss - Mathf.Floor(hiss)) * 2 - 1;
                float a = 2 * Mathf.PI * f * u;
                sum += env * env * (.42f * Mathf.Sin(a) + .24f * Mathf.Sin(2 * a) + .20f * Mathf.Sin(5 * a) + .10f * Mathf.Sin(6 * a) + (u < .04f ? .22f * hiss : .03f * hiss));
            }
            return sum * .7f;
        });
        /// <summary>Devin adımı: tok, kısa bir güm.</summary>
        // Horultu: içeri çekilen pütürlü ses, sonra uzun bir soluk.
        internal static AudioClip Snore => Make("Horultu", 1.9f, (t, i) =>
        {
            float draw = Mathf.Clamp01(t * 6) * Mathf.Clamp01((.95f - t) * 7), rough = .5f + .5f * Mathf.Sin(2 * Mathf.PI * 27 * t);
            float hiss = Mathf.Clamp01((t - 1.05f) * 5) * Mathf.Clamp01((1.85f - t) * 2.2f);
            float air = (float)dice.NextDouble() * 2 - 1;
            return draw * rough * (.34f * Mathf.Sin(2 * Mathf.PI * (82 + 20 * t) * t) + .20f * air) + hiss * .10f * air;
        });
        internal static AudioClip Thud => Make("Dev adımı", .42f, (t, i) => Mathf.Exp(-t * 11) * Mathf.Clamp01(t * 260) * (.85f * Mathf.Sin(2 * Mathf.PI * (62 * t - 48 * t * t)) + .18f * Mathf.Sin(2 * Mathf.PI * 118 * t) * Mathf.Exp(-t * 30)));
        internal static AudioClip Hiccup => Make("Hıçkırık", .34f, (t, i) =>
        {
            // Kısa, yukarı kayan bir "hık"; sonunda gırtlak kapanır.
            if (t > .20f) return 0;
            float f = 240 + 1500 * t, a = 2 * Mathf.PI * (240 * t + 750 * t * t);
            return Mathf.Clamp01(t * 90) * Mathf.Clamp01((.20f - t) * 45) * (.5f * Mathf.Sin(a) + .26f * Mathf.Sin(2 * a) + .14f * Mathf.Sin(3 * a)) * (f > 0 ? .8f : 0);
        });

        /// <summary>Aracın sürüş sesi: motorlar 0–2, arabalar 4–8; bisiklette zincir, scooter'da elektrik ıslığı.</summary>
        internal static AudioClip Drive(int model)
        {
            var m = Okey.Core.Career.CareerState.RideModels[model];
            return m.Kind switch
            {
                Okey.Core.Career.RideKind.Motor => Engine(model), Okey.Core.Career.RideKind.Bicycle => Chain, Okey.Core.Career.RideKind.Scooter => Whine,
                _ => Engine(m.Shape == 2 ? 4 : m.Shape == 1 ? m.Lux ? 6 : 5 : m.Price > 400000 ? 8 : 7)
            };
        }

        /// <summary>Kornası: bisiklette zil, scooter'da bip, arabalarda çift düdük.</summary>
        internal static AudioClip Toot(int model) => Okey.Core.Career.CareerState.RideModels[model].Kind switch
        {
            Okey.Core.Career.RideKind.Motor => Horn(model), Okey.Core.Career.RideKind.Bicycle => Bell, Okey.Core.Career.RideKind.Scooter => Beep, _ => Horn(3)
        };

        static float dust;
        // Zincirin tıkırtısı ve lastiğin yere sürtünmesi; saniyede on altı diş.
        static AudioClip Chain => Make("Zincir", 1, (t, i) =>
        {
            float u = t * 16 % 1 / 16, raw = (float)dice.NextDouble() * 2 - 1;
            dust = Mathf.Lerp(dust, raw, .12f);
            return dust * .55f + Mathf.Exp(-420 * u) * (raw * .35f + Mathf.Sin(2 * Mathf.PI * 2600 * u) * .30f);
        });

        static AudioClip Whine => Make("Elektrik", 1, (t, i) =>
        {
            dust = Mathf.Lerp(dust, (float)dice.NextDouble() * 2 - 1, .10f);
            return (Mathf.Sin(2 * Mathf.PI * 310 * t) * .26f + Mathf.Sin(2 * Mathf.PI * 620 * t) * .13f + Mathf.Sin(2 * Mathf.PI * 1240 * t) * .05f) * (.92f + .08f * Mathf.Sin(2 * Mathf.PI * 11 * t)) + dust * .22f;
        });

        static AudioClip Bell => Make("Zil", 1.1f, (t, i) =>
        {
            float Ding(float u) => u < 0 ? 0 : (Mathf.Sin(2 * Mathf.PI * 2093 * u) * .5f + Mathf.Sin(2 * Mathf.PI * 3951 * u) * .24f + Mathf.Sin(2 * Mathf.PI * 5587 * u) * .12f) * Mathf.Exp(-6 * u) * Mathf.Min(1, u * 1500);
            return (Ding(t) + Ding(t - .16f)) * .75f;
        });

        static AudioClip Beep => Make("Bip", .26f, (t, i) => Mathf.Sin(2 * Mathf.PI * 880 * t) * .6f * Mathf.Clamp01(Mathf.Min(t, .26f - t) * 90));

        /// <summary>Dönen motor sesi: 0 küçük ve tıkırtılı, 1 tok, 2 kalın ve hırçın, 3 yoldaki otomobil; 4 küçük araba, 5 aile arabası, 6 makam arabası, 7 sekiz silindir, 8 on iki silindir.</summary>
        internal static AudioClip Engine(int kind)
        {
            // Bir saniyede tam sayıda patlama olur, döngünün eki duyulmaz.
            int beats = kind switch { 0 => 15, 1 => 13, 2 => 18, 4 => 24, 5 => 28, 6 => 38, 7 => 22, 8 => 46, _ => 30 };
            float low = kind switch { 0 => 118, 1 => 84, 2 => 96, 4 => 78, 5 => 68, 6 => 54, 7 => 70, 8 => 112, _ => 62 }, high = kind switch { 0 => 510, 1 => 300, 2 => 420, 4 => 260, 5 => 210, 6 => 150, 7 => 240, 8 => 430, _ => 190 };
            float fall = kind >= 3 ? 26 : 34, rasp = kind switch { 0 => .26f, 1 => .14f, 2 => .24f, 4 => .10f, 6 => .03f, 7 => .20f, 8 => .13f, _ => .06f };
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
                    float hard = kind is >= 3 and not 7 ? 1 : n % 2 == 0 ? 1 : .72f;   // dört zamanlının tekdüze olmayan vuruşu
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

        // Balık tutma: savrulan olta, suya düşen mantar, dalış, makara tıkırtısı ve kopan misina.
        static float spray1, spray2;
        internal static AudioClip Splash => Make("Su sıçraması", .7f, (t, i) =>
        {
            float raw = (float)dice.NextDouble() * 2 - 1;
            spray1 = Mathf.Lerp(spray1, raw, .32f);
            spray2 = Mathf.Lerp(spray2, spray1, .10f);
            return ((spray1 - spray2) * 1.5f * Mathf.Exp(-7 * t) + spray2 * 2.2f * Mathf.Exp(-11 * t)) * Mathf.Min(1, t * 160);
        });
        internal static AudioClip Plop => Make("Mantar", .24f, (t, i) => Mathf.Sin(2 * Mathf.PI * (260 + 620 * t) * t) * Mathf.Exp(-19 * t) * Mathf.Min(1, t * 300) * .8f);
        static float air;
        internal static AudioClip Swish => Make("Olta savruluşu", .42f, (t, i) =>
        {
            air = Mathf.Lerp(air, (float)dice.NextDouble() * 2 - 1, .10f + .5f * Mathf.Sin(Mathf.PI * t / .42f));
            return air * Mathf.Pow(Mathf.Sin(Mathf.PI * t / .42f), 2) * .9f;
        });
        internal static AudioClip Ratchet => Make("Makara", .035f, (t, i) => (Mathf.Sin(2 * Mathf.PI * 2300 * t) * .5f + ((float)dice.NextDouble() - .5f) * .5f) * Mathf.Exp(-150 * t));
        internal static AudioClip Snap => Make("Misina kopması", .5f, (t, i) =>
            (Mathf.Sin(2 * Mathf.PI * (1900 - 2600 * t) * t) * Mathf.Exp(-16 * t) * .6f + ((float)dice.NextDouble() * 2 - 1) * Mathf.Exp(-70 * t)) * .9f);
        /// <summary>Kapı zili: tırtıklı iki kısa vuruş.</summary>
        internal static AudioClip Doorbell => Make("Kapı zili", .75f, (t, i) =>
        {
            float gate = t < .30f || t is > .40f and < .72f ? 1 : 0, hit = Mathf.Repeat(t * 26, 1);
            return gate * (Mathf.Sin(2 * Mathf.PI * 1240 * t) + .6f * Mathf.Sin(2 * Mathf.PI * 1870 * t)) * .32f * Mathf.Exp(-3.2f * hit);
        });

        /// <summary>Şömine: odunun çıtırtısı ve alevin uğultusu.</summary>
        internal static AudioClip Hearth => Make("Şömine", 3, (t, i) =>
        {
            dust = Mathf.Lerp(dust, (float)dice.NextDouble() * 2 - 1, .06f);
            if (dice.NextDouble() < .0007) spark = .5f + .5f * (float)dice.NextDouble();
            spark *= .988f;
            return dust * .8f * (.8f + .2f * Mathf.Sin(2 * Mathf.PI * t / 1.5f)) + spark * ((float)dice.NextDouble() * 2 - 1) * .7f;
        });
        static float spark;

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
        /// <summary>İstasyon ararken duyulan cızırtı.</summary>
        internal static AudioClip Static => Make("Cızırtı", 1.2f, (t, i) => ((float)dice.NextDouble() * 2 - 1) * (.35f + .3f * Mathf.Sin(2 * Mathf.PI * 3.1f * t)) + .12f * Mathf.Sin(2 * Mathf.PI * (700 + 420 * Mathf.Sin(2 * Mathf.PI * 1.7f * t)) * t));
        /// <summary>Yarışın geri sayımı ve kalkışı.</summary>
        /// <summary>Kayıp taşın çınlaması: üç küçük cam tınısı.</summary>
        /// <summary>Makas şakırtısı: iki bıçağın sürtünmesi ve kapanışı, düzensiz aralıklarla altı kez.</summary>
        internal static AudioClip Snip => Make("Makas", 2.2f, (t, i) =>
        {
            float sum = 0;
            foreach (float at in new[] { .05f, .33f, .52f, .95f, 1.18f, 1.62f })
            {
                float u = t - at;
                if (u < 0 || u > .2f) continue;
                float hiss = Mathf.Sin(i * 12.9898f) * 43758.547f;
                hiss = (hiss - Mathf.Floor(hiss)) * 2 - 1;
                sum += hiss * .16f * Mathf.Clamp01(u * 60) * Mathf.Exp(-22 * Mathf.Abs(u - .05f));
                if (u > .07f) sum += (Mathf.Sin(2 * Mathf.PI * 3900 * u) + .6f * Mathf.Sin(2 * Mathf.PI * 6100 * u)) * .22f * Mathf.Exp(-70 * (u - .07f));
            }
            return sum;
        });
        /// <summary>Kulenin yangın çanı: çanın kendi beş sesi, her biri ayrı hızda söner.</summary>
        internal static AudioClip FireBell => Make("Yangın çanı", 4.5f, (t, i) =>
        {
            float Part(float f, float g, float k) => g * Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-k * t);
            return (Part(220, .30f, .9f) + Part(440.8f, .34f, 1.3f) + Part(528, .26f, 1.8f) + Part(661, .16f, 2.6f) + Part(881, .20f, 3.4f) + Part(1330, .10f, 6)) * .62f * Mathf.Min(1, t * 700);
        });
        internal static AudioClip Glint => Make("Taş çınlaması", 1.2f, (t, i) =>
        {
            float Ting(float u, float f) => u < 0 ? 0 : (Mathf.Sin(2 * Mathf.PI * f * u) + .35f * Mathf.Sin(2 * Mathf.PI * f * 2.76f * u)) * Mathf.Exp(-5.5f * u) * Mathf.Min(1, u * 400);
            return (Ting(t, 1568) + Ting(t - .11f, 1976) + Ting(t - .22f, 2637)) * .22f;
        });
        // Çizgi film yumruğu: tok bir vuruş, üstünde kısa bir şaplak.
        internal static AudioClip Smack => Make("Yumruk", .34f, (t, i) =>
        {
            float low = Mathf.Sin(2 * Mathf.PI * (150 * t - 170 * t * t)) * Mathf.Exp(-17 * t), slap = ((float)dice.NextDouble() - .5f) * Mathf.Exp(-60 * t);
            return (low * .75f + slap * .9f) * Mathf.Clamp01(t * 900);
        });
        internal static AudioClip Swipe => Make("Savurma", .20f, (t, i) =>
        {
            airy = i == 0 ? 0 : airy + (((float)dice.NextDouble() - .5f) - airy) * (.10f + .5f * t / .20f);
            return airy * 1.1f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .20f));
        });
        static float airy;
        // Memurun düdüğü: içinde bilyesi titreyen iki kısa üfleme.
        internal static AudioClip Whistle => Make("Düdük", .85f, (t, i) =>
        {
            float u = t < .28f ? t : t - .36f, n = t < .28f ? .28f : .46f;
            if (u < 0) return 0;
            float trill = 1 + .035f * Mathf.Sin(2 * Mathf.PI * 34 * t);
            chirp = i == 0 ? 0 : chirp + 2 * Mathf.PI * 2850 * trill / Rate;
            return (Mathf.Sin(chirp) * .34f + Mathf.Sin(chirp * 1.13f) * .12f + ((float)dice.NextDouble() - .5f) * .07f) * Mathf.Clamp01(Mathf.Min(u * 60, (n - u) * 30)) * (.75f + .25f * Mathf.Sin(2 * Mathf.PI * 34 * t));
        });
        static float chirp;
        internal static AudioClip Ready => Make("Geri sayım", .22f, (t, i) => Mathf.Sin(2 * Mathf.PI * 620 * t) * .5f * Mathf.Clamp01(Mathf.Min(t, .22f - t) * 90));
        internal static AudioClip Go => Make("Kalkış", .7f, (t, i) => (Mathf.Sin(2 * Mathf.PI * 1240 * t) + .4f * Mathf.Sin(2 * Mathf.PI * 1860 * t)) * .4f * Mathf.Clamp01(t * 90) * Mathf.Exp(-3.2f * t));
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
