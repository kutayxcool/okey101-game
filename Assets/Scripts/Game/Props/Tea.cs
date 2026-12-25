using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    internal sealed class Tea
    {
        public static readonly Vector3 Rest = new(-.716f, .846f, -1.727f);
        public static readonly Bounds Target = new(Rest, new(.144f, .126f, .144f));
        public readonly Transform Glass;
        public readonly Transform Spoon;
        readonly MeshFilter liquid;
        readonly AudioSource sfx;
        readonly AudioSource sipSource;
        bool wasSipping;
        static AudioClip clinkClip, pourClip, sipClip;
        internal static AudioClip SipSound => sipClip;
        static Mesh shell, saucer;
        // Shared levels, one per millimetre. Never shrink the waist with the liquid.
        const int Depth = 78;
        static readonly Mesh[] levels = new Mesh[Depth + 1];
        static readonly Vector2[] inside =
        {
            new(17, -42), new(23, -39), new(26, -33), new(27, -26), new(25, -16),
            new(21, -5), new(19, 5), new(19, 12), new(21, 23), new(25, 35), new(30, 48)
        };
        float consumed, received, nextClink;
        int level = -1;
        static readonly Vector3 SpoonRest = new(.045f, .006f, 0);
        static readonly Quaternion SpoonRestRot = Quaternion.Euler(-4, -12, 0);

        public Tea(Transform seat)
        {
            var foot = new Vector3(-.77f, 0, -1.66f);
            if (!RoomArt.Place(seat, "side_table_01", foot) && !RoomArt.Place(seat, "small_wooden_table_01", foot))
            {
                var stand = Root(seat, "Sehpa", foot + Vector3.up * .7835f);
                Disc(stand, new(0, -.0265f, 0), .51f, .053f, 0x974823);
                Disc(stand, new(0, -.406f, 0), .096f, .72f, 0x5c341c);
                Disc(stand, new(0, -.75f, 0), .37f, .058f, 0x5c341c);
            }
            if (!RoomArt.Place(seat, "cigarette_pack", new(-.922f, .7835f, -1.696f), 18))
            {
                var pack = Root(seat, "SigaraPaketi", new(-.922f, .7835f, -1.696f));
                pack.localRotation = Quaternion.Euler(0, 18, 0);
                Box(pack, new(0, .048f, 0), new(.056f, .096f, .024f), 0xefe9dc);
                Box(pack, new(0, .078f, 0), new(.057f, .034f, .025f), 0x9b2226);
                Box(pack, new(0, .060f, 0), new(.057f, .005f, .025f), 0xd4a44a);
            }
            var plate = Root(seat, "Çay tabağı", Rest - Vector3.up * .05f);
            if (!saucer) saucer = Lathe(new(0, -12), new(36, -12), new(58, -5), new(69, 4),
                new(68, 7), new(65, 7), new(54, 2), new(38, 0), new(0, 0));
            Vessel(plate, "Porselen", saucer, Paint(0xfffaf0));
            Spoon = Root(plate, "Kaşık", SpoonRest);
            Spoon.localRotation = SpoonRestRot;
            Box(Spoon, new(0, 0, .012f), new(.005f, .002f, .083f), 0xd6d6d1);
            Ball(Spoon, new(0, 0, -.039f), new(.019f, .005f, .031f), 0xc4c6c5);

            sfx = plate.gameObject.AddComponent<AudioSource>();
            sfx.spatialBlend = 1f;
            sfx.minDistance = .6f;
            sfx.maxDistance = 5f;
            if (!clinkClip) clinkClip = MakeClinkClip();
            if (!pourClip) pourClip = MakePourClip();

            Glass = Root(seat, "Çay", Rest);
            sipSource = Glass.gameObject.AddComponent<AudioSource>();
            sipSource.spatialBlend = 1f;
            sipSource.minDistance = .65f;
            sipSource.maxDistance = 5f;
            sipSource.dopplerLevel = 0f;
            if (!sipClip) sipClip = MakeSipClip();
            if (!shell)
            {
                var profile = new List<Vector2> { new(0, -50), new(22, -50), new(24, -48), new(22, -44) };
                foreach (var point in inside) profile.Add(point + new Vector2(2.5f, 0));
                profile.Add(new Vector2(32, 50));
                profile.Add(new Vector2(30, 50));
                for (int i = inside.Length - 1; i >= 0; i--) profile.Add(inside[i]);
                profile.Add(new Vector2(0, -42));
                shell = Lathe(profile.ToArray());
            }
            Vessel(Glass, "İnce belli", shell, Bootstrap.Current.glass);
            liquid = Vessel(Glass, "Dem", null, Paint(0x8b2e09));
            Tick(false);
        }

        static AudioClip MakeSipClip()
        {
            const int rate = 44100;
            var samples = new float[rate * 3 / 5];
            var random = new System.Random(101);
            float air = 0, phase = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float u = Mathf.Clamp01(t / .46f);
                air += Mathf.Lerp(.52f, .07f, u) * ((float)random.NextDouble() * 2 - 1 - air);
                float gulp = Mathf.Clamp01((t - .38f) / .21f);
                phase += 2 * Mathf.PI * Mathf.Lerp(390, 145, gulp) / rate;
                samples[i] = .58f * air * Mathf.Sin(Mathf.PI * u)
                    + .14f * Mathf.Sin(phase) * Mathf.Sin(Mathf.PI * gulp);
            }
            var clip = AudioClip.Create("ÇayYudumu", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioClip MakeClinkClip()
        {
            float[] s = new float[8800];
            var r = new System.Random(88);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / 44100f;
                // Warm, delicate Turkish ince-belli glass & teaspoon chime (not shrill).
                float strike = (float)(r.NextDouble() * 2 - 1) * Mathf.Exp(-950f * t) * .28f;
                float ring = Mathf.Sin(2f * Mathf.PI * 2380f * t) * .44f
                    + Mathf.Sin(2f * Mathf.PI * 4190f * t) * .22f
                    + Mathf.Sin(2f * Mathf.PI * 6310f * t) * .09f;
                s[i] = (ring * Mathf.Exp(-22f * t) + strike) * .40f;
            }
            var c = AudioClip.Create("ÇayKaşığı", s.Length, 1, 44100, false);
            c.SetData(s, 0);
            return c;
        }

        static AudioClip MakePourClip()
        {
            float[] s = new float[26000];
            var r = new System.Random(101);
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / 44100f;
                float n = (float)(r.NextDouble() * 2 - 1);
                lp = lp * .86f + n * .14f;
                float env = Mathf.Sin(Mathf.PI * i / s.Length);
                s[i] = (lp * .65f + Mathf.Sin(2600f * t + Mathf.Sin(24f * t) * 3f) * .08f) * env * .35f;
            }
            var c = AudioClip.Create("ÇayDolum", s.Length, 1, 44100, false);
            c.SetData(s, 0);
            return c;
        }

        public void PlayRefill()
        {
            if (sfx && pourClip) sfx.PlayOneShot(pourClip, .75f);
        }

        public void Sync(byte sip)
        {
            consumed = sip;
            received = Time.time;
        }

        /// <param name="own">Bu bilgisayarın oyuncusunun çayı: kariyerde yudum susuzluğu alır.</param>
        public void Tick(bool sipping, bool clinking = false, bool own = false)
        {
            if (sipping && !wasSipping)
            {
                sipSource.PlayOneShot(sipClip);
                if (own && CareerMode.Active) CareerMode.State.SipTea();
            }
            wasSipping = sipping;
            if (clinking)
            {
                // Stir spoon energetically inside/around the glass rim ("tıngır tıngır").
                float ang = Time.time * 16f;
                Spoon.localPosition = new Vector3(Mathf.Cos(ang) * .018f, .062f + Mathf.Sin(ang * 2f) * .004f, Mathf.Sin(ang) * .018f);
                Spoon.localRotation = Quaternion.Euler(76f, -ang * Mathf.Rad2Deg, 12f);
                if (Time.time >= nextClink)
                {
                    nextClink = Time.time + Random.Range(.18f, .27f);
                    sfx.pitch = Random.Range(.94f, 1.12f);
                    sfx.PlayOneShot(clinkClip, .7f);
                }
            }
            else
            {
                float blend = 1f - Mathf.Exp(-14f * Time.deltaTime);
                Spoon.localPosition = Vector3.Lerp(Spoon.localPosition, SpoonRest, blend);
                Spoon.localRotation = Quaternion.Slerp(Spoon.localRotation, SpoonRestRot, blend);
            }

            float elapsed = consumed + (sipping ? (Time.time - received) * 10 : 0);
            int mm = Mathf.RoundToInt(Depth * Mathf.Clamp01(1 - elapsed / Chair.Empty));
            if (mm == level) return;
            level = mm;
            if (mm > 0 && !levels[mm])
            {
                float top = inside[0].y + mm;
                var profile = new List<Vector2> { new(0, inside[0].y) };
                foreach (var point in inside)
                {
                    if (point.y < top) { profile.Add(point); continue; }
                    var last = profile[profile.Count - 1];
                    float radius = Mathf.Lerp(last.x, point.x, Mathf.InverseLerp(last.y, point.y, top));
                    profile.Add(new Vector2(radius, top));
                    profile.Add(new Vector2(radius - 1, top));
                    profile.Add(new Vector2(0, top));
                    break;
                }
                levels[mm] = Lathe(profile.ToArray());
            }
            liquid.sharedMesh = levels[mm];
        }
    }
}
