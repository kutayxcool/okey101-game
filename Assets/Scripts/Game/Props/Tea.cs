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
        readonly MeshFilter liquid;
        static Mesh shell, saucer;
        // Shared levels, one per millimetre. Never shrink the waist with the liquid.
        const int Depth = 78;
        static readonly Mesh[] levels = new Mesh[Depth + 1];
        static readonly Vector2[] inside =
        {
            new(17, -42), new(23, -39), new(26, -33), new(27, -26), new(25, -16),
            new(21, -5), new(19, 5), new(19, 12), new(21, 23), new(25, 35), new(30, 48)
        };
        float consumed, received;
        int level = -1;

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
            RoomArt.Place(seat, "cigarette_pack", new(-.922f, .7835f, -1.696f), 18);
            var plate = Root(seat, "Çay tabağı", Rest - Vector3.up * .05f);
            if (!saucer) saucer = Lathe(new(0, -12), new(36, -12), new(58, -5), new(69, 4),
                new(68, 7), new(65, 7), new(54, 2), new(38, 0), new(0, 0));
            Vessel(plate, "Porselen", saucer, Paint(0xfffaf0));
            var spoon = Root(plate, "Kaşık", new(.045f, .006f, 0));
            spoon.localRotation = Quaternion.Euler(-4, -12, 0);
            Box(spoon, new(0, 0, .012f), new(.005f, .002f, .083f), 0xd6d6d1);
            Ball(spoon, new(0, 0, -.039f), new(.019f, .005f, .031f), 0xc4c6c5);

            Glass = Root(seat, "Çay", Rest);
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

        public void Sync(byte sip)
        {
            consumed = sip;
            received = Time.time;
        }

        public void Tick(bool sipping)
        {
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
