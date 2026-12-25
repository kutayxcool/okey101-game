using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.StreetKit;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Risk - Rich Kumarhanesi (docs/planlar/3-risk-rich.png): siyah mermer, zümrüt halı, altın art deco, cam kubbe.
    // İç alan x∈[0,40], z∈[0,32]; giriş ve meydan güneyde (z<0). Zemin y=0, VIP kat y=4.5, tavan y=9.
    internal static partial class RiskRich
    {
        internal static readonly Vector3 Offset = new(Okey.Core.Career.RichCity.RichX, Apartman.StreetY + .12f, Okey.Core.Career.RichCity.South + 10.4f); // ev kökünün yerelinde; önündeki cadde Altın Cadde'dir
        internal const float High = 9f, Upper = 4.5f, Drum = 9.2f, DomeTop = 14.6f;
        internal static readonly Vector3 Heart = new(20, 0, 14.2f); // rotundanın ortası
        const int Onyx = 0x14161b, Ivory = 0xf0e8d6, Emerald = 0x0e5a41;

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        // ---------- Malzemeler ----------

        static Material onyx, carpet, vipCarpet, panel, plazaStone, leaf;

        /// <summary>Altın damarlı siyah mermer.</summary>
        internal static Material BlackMarble => onyx ? onyx : onyx = Lit(Tex(512, (x, y) =>
        {
            float u = x / 512f, v = y / 512f;
            float n = Mathf.PerlinNoise(5 * u + 3, 5 * v), w = Mathf.PerlinNoise(11 * u + n * 3, 11 * v + 9);
            float vein = Mathf.Abs(Mathf.PerlinNoise(3.2f * u + 1.4f * n, 3.2f * v + 7 + n) - .5f), fine = Mathf.Abs(Mathf.PerlinNoise(8 * u + 40 + n, 8 * v + 2) - .5f);
            var c = new Color(.045f, .048f, .056f) * (.75f + .6f * w);
            c = Color.Lerp(new Color(.62f, .50f, .28f), c, Mathf.SmoothStep(0, 1, vein / .018f));
            c = Color.Lerp(new Color(.34f, .34f, .36f), c, Mathf.SmoothStep(.3f, 1, fine / .012f));
            float edge = Mathf.Min(Mathf.Min(x % 256, 255 - x % 256), Mathf.Min(y % 256, 255 - y % 256));
            return edge < 1.5f ? new Color(.42f, .32f, .15f) : c;
        }), .90f);

        // Zümrüt halı: art deco yelpazeler, altın çizgili.
        static Material Rug(ref Material slot, Color ground, Color deep, Color gold) => slot ? slot : slot = Lit(Tex(512, (x, y) =>
        {
            const float C = 128;
            float best = 9;
            // Üst üste binen yarım daireler (pul deseni): en öndeki satır kazanır.
            for (int row = 0; row < 3 && best > 1; row++)
            {
                int r = Mathf.FloorToInt(y / (C / 2)) - row + 1;
                float cx = Mathf.Round(x / C - (r & 1) * .5f) * C + (r & 1) * C * .5f, cy = r * C / 2 - C / 2;
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / (C / 2);
                if (y >= cy && d <= 1) best = d;
            }
            float ring = Mathf.Repeat(best * 4, 1);
            bool line = best > .955f || ring > .90f && best > .3f;
            var c = Color.Lerp(deep, ground, Mathf.Clamp01(best));
            if (line) c = Color.Lerp(c, gold, best > .955f ? .85f : .38f);
            return c * (.84f + .12f * Hash(x, y) + .08f * Mathf.PerlinNoise(x * .03f, y * .03f));
        }), .05f);
        static Material Carpet => Rug(ref carpet, new Color(.045f, .36f, .25f), new Color(.015f, .17f, .12f), new Color(.72f, .54f, .22f));
        static Material VipCarpet => Rug(ref vipCarpet, new Color(.30f, .07f, .40f), new Color(.12f, .02f, .18f), new Color(.76f, .58f, .26f));

        // Duvar panosu: fildişi zemin üstünde altın ışınlar ve basamaklı çerçeve.
        static Material Panel => panel ? panel : panel = Lit(Tex(512, (x, y) =>
        {
            float u = x / 512f, v = y / 512f, ex = Mathf.Min(u, 1 - u), ey = Mathf.Min(v, 1 - v), e = Mathf.Min(ex, ey);
            var ivory = new Color(.90f, .86f, .77f) * (.97f + .03f * Mathf.PerlinNoise(x * .1f, y * .1f));
            var gold = new Color(.80f, .60f, .26f);
            if (e < .012f || e > .030f && e < .040f || e > .052f && e < .056f) return gold;
            float a = Mathf.Atan2(v - .06f, u - .5f) * Mathf.Rad2Deg, r = new Vector2(u - .5f, v - .06f).magnitude;
            if (e > .056f && r < .62f && r > .14f)
            {
                float f = Mathf.Abs(Mathf.Repeat(a, 15) - 7.5f);
                if (f < .55f / Mathf.Max(.2f, r) * .5f) return gold;
                if (Mathf.Abs(r - .36f) < .004f || Mathf.Abs(r - .60f) < .004f) return gold;
            }
            return r <= .14f && v > .06f ? gold * .92f : ivory;
        }), .34f);

        static Material Plaza => plazaStone ? plazaStone : plazaStone = Open(Lit(Tex(512, (x, y) =>
        {
            int cx = x / 128, cy = y / 128;
            float edge = Mathf.Min(Mathf.Min(x % 128, 127 - x % 128), Mathf.Min(y % 128, 127 - y % 128));
            var c = (cx + cy) % 2 == 0 ? new Color(.56f, .53f, .49f) : new Color(.30f, .29f, .30f);
            c *= .84f + .18f * Mathf.PerlinNoise(x * .045f + cx * 7, y * .045f + cy * 3) + .05f * Hash(x, y);
            return edge < 1.5f ? c * .5f : c;
        }), .42f));

        static float Hash(int x, int y) => Mathf.Repeat(Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f, 1);

        // ---------- Kuruluş ----------

        internal static CareerScene Build(Transform home, CareerRunner runner)
        {
            StreetKit.Materials();
            var root = Root(home, "Risk - Rich", Offset);
            var d = new HouseLayout();
            Transform statik = Root(root, "Statik"), outside = Root(root, "Dışarısı"), live = Root(root, "Canlı"), lamps = Root(root, "Gece ışıkları");
            Transform crowd = Root(live, "Kalabalık");
            var life = root.gameObject.AddComponent<RiskLife>();

            Shell(statik);
            Rotunda(statik);
            Wings(statik);
            TwinStairs(statik);
            VipFloor(statik, live);
            Stage(statik);
            Foyer(statik, live, d, life);
            Bar(statik);
            Outside(outside, live, lamps, life);
            var tables = Tables(live, runner);
            Machines(live, runner, d, life);
            Lights(live);
            Reflect(live, P(20, 4.5f, 16), P(41, 10, 33), new(.44f, .37f, .26f), new(.62f, .55f, .42f), new(.06f, .16f, .12f), new(1, .88f, .62f));

            SetWorld(outside);
            if (SceneAudit.Enabled || CareerMode.Volatile) SceneAudit.Run(statik);
            Weld(statik, 6);
            Weld(outside, 12);

            People(life, live, crowd, tables);
            life.Init(runner, live, crowd, tables, d);

            var scene = new CareerScene
            {
                Root = root, Layout = d, Arrive = Offset + P(7.6f, Ground, -5.0f), ArriveYaw = 62,
                Sky = new SkyPlan
                {
                    Lamps = lamps, Zone = Zone, Clear = 1.4f, Room = new Color(1.1f, 1.02f, .9f), Buried = new Color(.66f, .60f, .51f)
                }
            };
            foreach (var (euler, power) in new[] { (new Vector3(42, 160, 0), .46f), (new Vector3(48, -20, 0), .30f) })
            {
                var sun = Root(root, "Güneş").gameObject.AddLight();
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(euler);
                sun.intensity = power;
                sun.shadows = LightShadows.None;
                sun.Only(1 << StreetBuilder.Outside);
                scene.Sky.Suns.Add(sun);
            }
            return scene;
        }

        static void SetWorld(Transform outside) => StreetBuilder.SetLayer(outside, StreetBuilder.Outside);

        static SkyZone Zone(Vector3 p)
        {
            p -= Offset;
            return p.x > -.2f && p.x < 40.2f && p.z > -.1f && p.z < 32.3f ? SkyZone.Sealed : SkyZone.Outside;
        }

        // ---------- Kabuk ----------

        // Kat kat altın silme: duvarın iç yüzü boyunca.
        static void Trim(Transform k, bool alongX, float at, float dir, float a, float b, float y, float h, float depth, Material m = null)
        {
            float lo = Mathf.Min(at, at + dir * depth), hi = Mathf.Max(at, at + dir * depth);
            Piece(k, alongX ? P(a, y - h / 2, lo) : P(lo, y - h / 2, a), alongX ? P(b, y + h / 2, hi) : P(hi, y + h / 2, b), m ? m : Gold, 1, false, "Silme");
        }

        // Yivli duvar ayağı (pilastr): basamaklı art deco başlık.
        static void Pilaster(Transform k, Vector3 foot, float yaw, float h, float w = .62f)
        {
            var g = Group(k, "Pilastr", foot, yaw);
            Soft(g, P(0, h / 2, .06f), P(w, h, .12f), .02f, BlackMarbleSmall, "Gövde");
            for (int i = -2; i <= 2; i++) Block(g, P(i * w * .16f, h / 2 + .1f, .126f), P(.022f, h - 1.5f, .012f), Gold, 0xd2a142);
            foreach (var (y, s, t) in new[] { (.14f, 1.12f, .28f), (.32f, 1.05f, .08f), (h - .42f, 1.06f, .06f), (h - .28f, 1.14f, .16f), (h - .09f, 1.26f, .18f) })
                Block(g, P(0, y, .07f), P(w * s, t, .16f * s), Gold, 0xd2a142);
        }
        static Material BlackMarbleSmall => Finish(0x16181d, .88f);

        static void Shell(Transform k)
        {
            var ivory = Stucco(Ivory);
            // Zemin: siyah mermer; rotunda, kanatlar ve fuaye halısı üstüne serilir.
            Floor(k, 0, 40, 0, 32, 0, .2f, BlackMarble, 2.4f, "Mermer");
            // Dört duvar: altta siyah mermer lambri, ortada altın ışınlı fildişi panolar, üstte zümrüt kuşak.
            var green = Stucco(0x155a43);
            (float, float, float, float)[] door = { (18.2f, 21.8f, 0, 3.1f) };
            void Sides(bool alongX, float at, float a, float b, params (float, float, float, float)[] holes)
            {
                Wall(k, alongX, at, a, b, 0, 1.15f, .2f, BlackMarble, 2.4f, "Lambri", holes);
                Wall(k, alongX, at, a, b, 1.15f, 7.2f, .2f, ivory, 3, "Duvar", holes);
                Wall(k, alongX, at, a, b, 7.2f, High, .2f, green, 3, "Kuşak", holes);
            }
            Sides(true, -.1f, 0, 40, door);
            Sides(true, 32.1f, 0, 40);
            Sides(false, -.1f, 0, 32);
            Sides(false, 40.1f, 0, 32);
            foreach (var (along, at, dir, len) in new[] { (true, 0f, 1f, 40f), (true, 32f, -1f, 40f), (false, 0f, 1f, 32f), (false, 40f, -1f, 32f) })
                for (float s = 0; s < len; s += 4)
                {
                    bool gap = along && dir > 0 && s is >= 16 and < 24; // kapının üstü
                    if (!gap) { Trim(k, along, at, dir, s, s + 4, .10f, .20f, .05f); Trim(k, along, at, dir, s, s + 4, 1.17f, .09f, .06f); }
                    Trim(k, along, at, dir, s, s + 4, 7.2f, .16f, .10f);
                    Trim(k, along, at, dir, s, s + 4, 7.38f, .06f, .06f);
                    Trim(k, along, at, dir, s, s + 4, High - .10f, .20f, .16f);
                    Trim(k, along, at, dir, s, s + 4, High - .30f, .08f, .09f);
                }
            // Pilastrlar ve aralarındaki panolar.
            for (float z = 4; z < 32; z += 4) { Pilaster(k, P(0, 0, z), 90, 7.1f); Pilaster(k, P(40, 0, z), -90, 7.1f); }
            foreach (float x in new[] { 4f, 8f, 12f, 28f, 32f, 36f }) { Pilaster(k, P(x, 0, 32), 180, 7.1f); if (x is not (12f or 28f)) Pilaster(k, P(x, 0, 0), 0, 7.1f); }
            void Plate(Vector3 at, float yaw, float w, float h)
            {
                var g = Group(k, "Pano", at, yaw);
                var q = Put(g, "Yüz", Flat, Panel, P(0, 0, .035f));
                q.localScale = P(w, h, 1);
                foreach (int s in new[] { -1, 1 }) { Block(g, P(s * w / 2, 0, .03f), P(.06f, h + .06f, .06f), Gold, 0xd2a142); Block(g, P(0, s * h / 2, .03f), P(w + .06f, .06f, .06f), Gold, 0xd2a142); }
            }
            for (float z = 2; z < 32; z += 4) { Plate(P(0, 4.2f, z), 90, 2.5f, 5.0f); Plate(P(40, 4.2f, z), -90, 2.5f, 5.0f); }
            foreach (float x in new[] { 2f, 6f, 10f, 30f, 34f, 38f }) { Plate(P(x, 4.2f, 32), 180, 2.5f, 5.0f); if (x is not (10f or 30f)) Plate(P(x, 4.2f, 0), 0, 2.5f, 5.0f); }
            // Pilastr üstü aplikler: alttan yukarı yelpaze.
            void Fan(Vector3 at, float yaw)
            {
                var g = Group(k, "Yelpaze aplik", at, yaw);
                for (int i = -3; i <= 3; i++)
                {
                    var blade = Block(g, Quaternion.Euler(0, 0, -i * 16) * P(0, .20f, .03f), P(.055f, .34f - Mathf.Abs(i) * .025f, .012f), Paint(0xffe2a0, true), 0);
                    blade.localRotation = Quaternion.Euler(0, 0, -i * 16);
                }
                Soft(g, P(0, -.02f, .05f), P(.20f, .10f, .10f), .03f, Gold, "Kap");
            }
            for (float z = 4; z < 32; z += 4) { Fan(P(.13f, 3.4f, z), 90); Fan(P(39.87f, 3.4f, z), -90); }
            foreach (float x in new[] { 4f, 8f, 32f, 36f }) { Fan(P(x, 3.4f, 31.87f), 180); Fan(P(x, 3.4f, .13f), 0); }

            Ceiling(k);
        }

        static Mesh flat;
        // Birim kare, yüzü +Z'ye.
        static Mesh Flat
        {
            get
            {
                if (flat) return flat;
                flat = new Mesh { name = "Kare", vertices = new Vector3[] { new(-.5f, -.5f, 0), new(.5f, -.5f, 0), new(.5f, .5f, 0), new(-.5f, .5f, 0) }, uv = new Vector2[] { new(1, 0), new(0, 0), new(0, 1), new(1, 1) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
                flat.RecalculateNormals();
                flat.RecalculateBounds();
                return flat;
            }
        }

        // Kasetli tavan: kubbenin dairesi açıktır; kare, kesiştiği yerde daireye kadar kesilir.
        static void Ceiling(Transform k)
        {
            const float Hole = 7.6f;
            var cream = Stucco(0xe9dfc8);
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            var h = new Vector2(Heart.x, Heart.z);
            // Daireden dikdörtgene ışınsal şerit; açı adımları köşelerden geçer.
            var angles = new SortedSet<float>();
            for (int i = 0; i < 96; i++) angles.Add(i * 3.75f);
            foreach (var c in new[] { new Vector2(0, 0), new(40, 0), new(40, 32), new(0, 32) }) angles.Add(Mathf.Repeat(Mathf.Atan2(c.x - h.x, c.y - h.y) * Mathf.Rad2Deg, 360));
            var list = new List<float>(angles);
            Vector2 Far(float deg)
            {
                var d = new Vector2(Mathf.Sin(deg * Mathf.Deg2Rad), Mathf.Cos(deg * Mathf.Deg2Rad));
                float s = 1e9f;
                if (d.x > 1e-4f) s = Mathf.Min(s, (40 - h.x) / d.x); else if (d.x < -1e-4f) s = Mathf.Min(s, -h.x / d.x);
                if (d.y > 1e-4f) s = Mathf.Min(s, (32 - h.y) / d.y); else if (d.y < -1e-4f) s = Mathf.Min(s, -h.y / d.y);
                return h + d * s;
            }
            for (int i = 0; i < list.Count; i++)
            {
                float a = list[i], b = list[(i + 1) % list.Count];
                Vector2 na = h + new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * Hole, nb = h + new Vector2(Mathf.Sin(b * Mathf.Deg2Rad), Mathf.Cos(b * Mathf.Deg2Rad)) * Hole, fa = Far(a), fb = Far(b);
                const int Rings = 4;
                for (int r = 0; r < Rings; r++)
                {
                    int s = v.Count;
                    foreach (var q in new[] { Vector2.Lerp(na, fa, r / (float)Rings), Vector2.Lerp(na, fa, (r + 1f) / Rings), Vector2.Lerp(nb, fb, (r + 1f) / Rings), Vector2.Lerp(nb, fb, r / (float)Rings) }) { v.Add(new(q.x, High, q.y)); uv.Add(q / 3); }
                    t.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
                }
            }
            var mesh = new Mesh { name = "Tavan" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Put(k, "Tavan", mesh, cream);
            // Altın kaset kirişleri; kubbenin dairesine girmez.
            void Beam(bool alongX, float at, float a, float b)
            {
                Piece(k, alongX ? P(a, High - .22f, at - .14f) : P(at - .14f, High - .22f, a), alongX ? P(b, High, at + .14f) : P(at + .14f, High, b), Finish(0xe8d8b0, .35f), 2, false, "Kiriş");
                Piece(k, alongX ? P(a, High - .25f, at - .05f) : P(at - .05f, High - .25f, a), alongX ? P(b, High - .22f, at + .05f) : P(at + .05f, High - .22f, b), Gold, 1, false, "Kiriş altını");
            }
            for (float z = 4; z < 32; z += 4)
            {
                float off = Mathf.Abs(z - Heart.z), gap = off < Hole + .3f ? Mathf.Sqrt((Hole + .3f) * (Hole + .3f) - off * off) : 0;
                foreach (var (a, b) in gap > 0 ? new[] { (0f, Heart.x - gap), (Heart.x + gap, 40f) } : new[] { (0f, 20f), (20f, 40f) })
                    for (float s = a; s < b - .01f; s += 5) Beam(true, z, s, Mathf.Min(b, s + 5));
            }
            for (float x = 4; x < 40; x += 4)
            {
                float off = Mathf.Abs(x - Heart.x), gap = off < Hole + .3f ? Mathf.Sqrt((Hole + .3f) * (Hole + .3f) - off * off) : 0;
                foreach (var (a, b) in gap > 0 ? new[] { (0f, Heart.z - gap), (Heart.z + gap, 32f) } : new[] { (0f, 16f), (16f, 32f) })
                    for (float s = a; s < b - .01f; s += 5) Beam(false, x, s, Mathf.Min(b, s + 5));
            }
            // Kaset ortalarında gömme ışıklar.
            for (float x = 2; x < 40; x += 4)
                for (float z = 2; z < 32; z += 4)
                {
                    if (new Vector2(x - Heart.x, z - Heart.z).magnitude < Hole + 1.2f) continue;
                    Disc(k, P(x, High - .02f, z), .62f, .04f, 0xd2a142);
                    Disc(k, P(x, High - .035f, z), .50f, .04f, 0xfff0cc, true);
                }

            // Kubbe: kasnak, camlar ve altın kaburgalar. Camın ardında gece göğü görünür.
            Vector3 On(float deg, float r, float y) => P(Heart.x + Mathf.Sin(deg * Mathf.Deg2Rad) * r, y, Heart.z + Mathf.Cos(deg * Mathf.Deg2Rad) * r);
            Vector3 Dome(float deg, float up) => On(deg, Hole * Mathf.Cos(up * Mathf.Deg2Rad), High + .95f + (DomeTop - High - .95f) * Mathf.Sin(up * Mathf.Deg2Rad));
            Mesh Strip(System.Func<float, Vector3> low, System.Func<float, Vector3> top, float from, float to, int steps)
            {
                var a = new List<Vector3>();
                var q = new List<int>();
                for (int i = 0; i <= steps; i++)
                {
                    float g = Mathf.Lerp(from, to, i / (float)steps);
                    a.Add(low(g)); a.Add(top(g));
                    if (i == 0) continue;
                    int c = a.Count - 4;
                    q.AddRange(new[] { c, c + 1, c + 3, c, c + 3, c + 2 }); // iç yüz
                }
                var m = new Mesh { name = "Şerit" };
                m.SetVertices(a); m.SetTriangles(q, 0);
                m.RecalculateNormals(); m.RecalculateBounds();
                return m;
            }
            for (int i = 0; i < 12; i++) Put(k, "Kasnak", Strip(g => On(g, Hole, High), g => On(g, Hole, High + .95f), i * 30, i * 30 + 30, 6), Finish(0x12513b, .5f));
            foreach (var (y, r) in new[] { (High + .02f, .10f), (High + .90f, .08f) })
            {
                var ring = new List<Vector3>();
                for (int i = 0; i < 72; i++) ring.Add(On(i * 5, Hole, y));
                Put(k, "Kubbe halkası", Tube(ring, r, 8, true), Gold);
            }
            for (int i = 0; i < 24; i++) Box(k, On(i * 15 + 7.5f, Hole - .03f, High + .46f), P(.16f, .16f, .16f), 0xffe2a0, true).localEulerAngles = P(45, i * 15 + 7.5f, 45);
            int[] glass = { 0x0a2a3e, 0x0c3348, 0x0f3d50, 0x144858 };
            for (int band = 0; band < 4; band++)
                for (int i = 0; i < 24; i++)
                {
                    float lo = band * 21, hi = band * 21 + 21;
                    bool lit = (i + band) % 6 == 0;
                    int tone = lit ? new[] { 0x1f7a5a, 0xc08a2a, 0x7a2438, 0x2a5f9a }[(i / 6 + band) % 4] : glass[band];
                    Put(k, "Vitray", Strip(g => Dome(g, lo), g => Dome(g, hi), i * 15, i * 15 + 15, 2), Paint(tone, true));
                }
            for (int i = 0; i < 24; i++)
            {
                var rib = new List<Vector3>();
                for (int j = 0; j <= 14; j++) rib.Add(Dome(i * 15, j * 6));
                Put(k, "Kaburga", Tube(rib, i % 2 == 0 ? .055f : .032f, 6), Gold);
            }
            for (int band = 1; band <= 4; band++)
            {
                var ring = new List<Vector3>();
                for (int i = 0; i < 48; i++) ring.Add(Dome(i * 7.5f, band * 21));
                Put(k, "Kuşak", Tube(ring, .038f, 6, true), Gold);
            }
            Put(k, "Kilit", Turned(new Vector2(0, 0), new Vector2(900, 0), new Vector2(860, -90), new Vector2(620, -120), new Vector2(520, -260), new Vector2(200, -320), new Vector2(0, -330)), Gold, P(Heart.x, DomeTop + .02f, Heart.z));
            Chandelier(k, P(Heart.x, DomeTop - .25f, Heart.z), 4.6f, 1.75f);
        }

        // ---------- Rotunda ----------

        // Halının göz alıcı orta deseni: yelpaze halkalı, altın bordürlü yuvarlak.
        internal static void Round(Transform k, Vector3 c, float r, Material m, float tile)
        {
            var outline = new List<Vector2>();
            for (int i = 0; i < 72; i++) { float a = i * Mathf.PI / 36; outline.Add(new(r * Mathf.Cos(a), r * Mathf.Sin(a))); }
            // Işık sınırı aşılmasın diye pasta dilimleri hâlinde.
            for (int s = 0; s < 12; s++)
            {
                var slice = new List<Vector2> { Vector2.zero };
                for (int i = 0; i <= 6; i++) slice.Add(outline[(s * 6 + i) % 72]);
                var v = new List<Vector3>();
                var uv = new List<Vector2>();
                var t = new List<int>();
                foreach (var q in slice) { v.Add(P(q.x, 0, q.y)); uv.Add(q / tile); }
                for (int i = 1; i + 1 < v.Count; i++) t.AddRange(new[] { 0, i + 1, i });
                var mesh = new Mesh { name = "Halı" };
                mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                Put(k, "Halı", mesh, m, c);
            }
        }

        internal static List<Vector3> Hoop(Vector3 c, float r, int n = 72)
        {
            var ring = new List<Vector3>();
            for (int i = 0; i < n; i++) ring.Add(c + Quaternion.Euler(0, i * 360f / n, 0) * P(0, 0, r));
            return ring;
        }

        // Yuvarlak yivli altın sütun: siyah mermer kaide, basamaklı başlık.
        static Mesh shaft;
        static void Pillar(Transform k, Vector3 foot, float h)
        {
            if (!shaft)
            {
                var o = new List<Vector2>();
                for (int i = 0; i < 80; i++) { float a = i * Mathf.PI / 40, r = .36f - .022f * Mathf.Abs(Mathf.Sin(a * 10)); o.Add(new(r * Mathf.Cos(a), r * Mathf.Sin(a))); }
                shaft = Prism(o, 1);
            }
            var g = Group(k, "Sütun", foot);
            Put(g, "Gövde", shaft, Finish(0xd9ac50, .60f, .3f), P(0, .7f, 0)).localScale = P(1, h - 1.6f, 1);
            Put(g, "Kaide", Turned(new Vector2(0, 700), new Vector2(400, 700), new Vector2(400, 640), new Vector2(470, 600), new Vector2(470, 90), new Vector2(540, 70), new Vector2(540, 0), new Vector2(0, 0)), Finish(Onyx, .9f));
            Put(g, "Kaide halkası", Turned(new Vector2(478, 580), new Vector2(478, 520), new Vector2(470, 520)), Gold);
            Put(g, "Başlık", Turned(new Vector2(0, 900), new Vector2(720, 900), new Vector2(720, 780), new Vector2(600, 760), new Vector2(600, 620), new Vector2(500, 600), new Vector2(500, 440), new Vector2(430, 420), new Vector2(430, 0), new Vector2(0, 0)), Gold, P(0, h - .9f, 0));
            Blocker(g, P(0, 1.5f, 0), P(.86f, 3, .86f));
        }

        static void Rotunda(Transform k)
        {
            Round(k, Heart + Vector3.up * .012f, 8.5f, Carpet, 2.6f);
            Put(k, "Bordür", Tube(Hoop(Heart + Vector3.up * .006f, 8.5f), .03f, 6, true), Gold);
            Round(k, Heart + Vector3.up * .016f, 3.4f, Tint(Carpet, 0xffd8d8), 1.3f);
            Put(k, "Bordür", Tube(Hoop(Heart + Vector3.up * .010f, 3.4f), .022f, 6, true), Gold);
            for (int i = 0; i < 12; i++)
            {
                var q = Heart + Quaternion.Euler(0, 15 + i * 30, 0) * P(0, 0, Drum - .2f);
                Pillar(k, q, High);
            }
            // Sütunların taşıdığı altın halka kiriş.
            foreach (var (r, y, w) in new[] { (Drum - .2f, High - .12f, .12f), (Drum - .2f, High - .95f, .05f) }) Put(k, "Halka kiriş", Tube(Hoop(P(Heart.x, y, Heart.z), r), w, 8, true), Gold);

            // Kulenin gövdesi: siyah mermer, altın yivler; dört yüzünde ikramiye panosu RiskLife'ın ekranlarıdır.
            var g = Group(k, "İkramiye kulesi", Heart);
            Put(g, "Basamak", Turned(new Vector2(0, 100), new Vector2(1180, 100), new Vector2(1200, 80), new Vector2(1200, 0), new Vector2(0, 0)), Finish(Onyx, .9f));
            Put(g, "Gövde", Turned(new Vector2(0, 2550), new Vector2(620, 2550), new Vector2(620, 200), new Vector2(760, 160), new Vector2(760, 90), new Vector2(0, 90)), Finish(Onyx, .9f));
            for (int i = 0; i < 16; i++) Block(g, Quaternion.Euler(0, i * 22.5f, 0) * P(0, 1.4f, .625f), P(.05f, 2.2f, .03f), Gold, 0xd2a142).localEulerAngles = P(0, i * 22.5f, 0);
            Soft(g, P(0, 2.62f, 0), P(2.5f, .16f, 2.5f), .05f, Gold, "Tepsi");
            Soft(g, P(0, 3.20f, 0), P(2.3f, 1.05f, 2.3f), .06f, Finish(0x08090b, .15f), "Pano gövdesi");
            Soft(g, P(0, 3.78f, 0), P(2.5f, .14f, 2.5f), .05f, Gold, "Üst tepsi");
            foreach (float yaw in new[] { 0f, 90f, 180f, 270f })
            {
                var f = Group(g, "Yüz", default, yaw);
                Sign(f, "BÜYÜK İKRAMİYE", P(0, 3.54f, -1.16f), .20f, new Color(1, .86f, .44f));
            }
            // Tepede altın taç.
            Put(g, "Taç", Turned(new Vector2(700, 4300), new Vector2(720, 4290), new Vector2(620, 3870), new Vector2(600, 3850), new Vector2(0, 3850)), Finish(0xe4b04a, .75f, .4f));
            for (int i = 0; i < 8; i++)
            {
                var dir = Quaternion.Euler(0, i * 45, 0);
                var spike = Put(g, "Diş", Prism(new Vector2[] { new(-.24f, 0), new(.24f, 0), new(0, .62f) }, .05f), Finish(0xe4b04a, .75f, .4f), dir * P(0, 4.24f, .69f));
                spike.localRotation = dir * Quaternion.Euler(8, 0, 0) * Quaternion.LookRotation(Vector3.up, Vector3.back);
                Ball(g, dir * P(0, 4.90f, .77f), Vector3.one * .15f, new[] { 0xd02038, 0x2f7ad0, 0x22a868, 0xffd76a }[i % 4], true);
            }
            Ball(g, P(0, 4.10f, 0), Vector3.one * .95f, 0x7a1030).GetComponent<Renderer>().sharedMaterial = Finish(0x7a1030, .35f);
        }

        // ---------- Kanat halıları ----------

        static void Wings(Transform k)
        {
            void Rug(float x0, float x1, float z0, float z1, Material m)
            {
                Floor(k, x0, x1, z0, z1, .012f, .012f, m, 2.6f, "Halı");
                foreach (var (a, b, c, e) in new[] { (x0, x1, z0, z0 + .05f), (x0, x1, z1 - .05f, z1), (x0, x0 + .05f, z0, z1), (x1 - .05f, x1, z0, z1) })
                    Piece(k, P(a, 0, c), P(b, .018f, e), Gold, 1, false, "Halı kenarı");
            }
            Rug(.45f, 10.6f, 6.2f, 23.6f, Carpet);
            Rug(29.4f, 39.55f, 6.2f, 23.6f, Carpet);
            Rug(18.0f, 22.0f, .3f, 5.7f, Tint(Carpet, 0xffe0e0));
            Rug(1.4f, 9.8f, 24.9f, 31.4f, Carpet);
            Rug(30.2f, 39.2f, 24.6f, 31.4f, Carpet);
            // Makine sıralarının arasında alçak palmiyeler.
            foreach (var (x, z) in new[] { (.9f, 5.4f), (39.1f, 5.4f), (.9f, 24.3f), (39.1f, 24.3f), (13.9f, 1.1f), (26.0f, 2.2f) }) Palm(k, P(x, 0, z), 2.6f);
        }

        /// <summary>Altın saksıda salon palmiyesi.</summary>
        internal static void Palm(Transform k, Vector3 at, float h)
        {
            var g = Group(k, "Palmiye", at, at.x * 40);
            Put(g, "Saksı", Turned(new Vector2(0, 470), new Vector2(230, 470), new Vector2(270, 500), new Vector2(280, 460), new Vector2(210, 60), new Vector2(240, 0), new Vector2(0, 0)), Gold);
            Put(g, "Gövde", Tube(Smooth(4, P(0, .4f, 0), P(.05f, h * .4f, .02f), P(.02f, h * .62f, 0)), .045f, 8), Finish(0x6a4a2c, .2f));
            leaf = leaf ? leaf : Finish(0x1f7a3e, .35f);
            var top = P(.02f, h * .62f, 0);
            for (int i = 0; i < 11; i++)
            {
                float a = i * 137.5f, reach = .72f + .2f * (i % 3), rise = .62f - .06f * i;
                var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                var spine = Smooth(5, top, top + dir * reach * .4f + Vector3.up * rise, top + dir * reach + Vector3.up * rise * .72f, top + dir * reach * 1.4f + Vector3.up * (rise * .72f - .45f));
                // Yaprak: orta damardan iki yana daralan şerit, iki yüzlü.
                var v = new List<Vector3>();
                var t = new List<int>();
                var side = Vector3.Cross(Vector3.up, dir);
                foreach (int face in new[] { 1, -1 })
                    for (int j = 0; j < spine.Count; j++)
                    {
                        float u = j / (spine.Count - 1f), w = .15f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * .9f + .08f)) * (j % 2 == 0 ? 1 : .55f);
                        v.Add(spine[j] - side * w - Vector3.up * w * .35f); v.Add(spine[j]); v.Add(spine[j] + side * w - Vector3.up * w * .35f);
                        if (j == 0) continue;
                        int c = v.Count - 6;
                        foreach (int o in new[] { 0, 1 })
                            t.AddRange(face > 0 ? new[] { c + o, c + o + 3, c + o + 4, c + o, c + o + 4, c + o + 1 } : new[] { c + o, c + o + 4, c + o + 3, c + o, c + o + 1, c + o + 4 });
                    }
                var mesh = new Mesh { name = "Yaprak" };
                mesh.SetVertices(v); mesh.SetTriangles(t, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                Put(g, "Yaprak", mesh, leaf);
            }
            Blocker(k, at + Vector3.up * .6f, P(.6f, 1.2f, .6f));
        }

        // ---------- İkiz merdiven ve VIP kat ----------

        const float StairFoot = 24.2f, StairHead = 29.6f;

        static void TwinStairs(Transform k)
        {
            foreach (var (x0, x1) in new[] { (10.4f, 13.2f), (26.8f, 29.6f) })
            {
                Stairs(k, x0, x1, StairFoot, 0, StairHead, Upper, 27, Tint(Carpet, 0xffffff), Tint(Carpet, 0xc8c8c8));
                float run = (StairHead - StairFoot) / 27, rise = Upper / 27;
                for (int i = 0; i < 27; i++) Block(k, P((x0 + x1) / 2, rise * (i + 1) - .012f, StairFoot + run * i - .006f), P(x1 - x0 - .04f, .022f, .014f), Gold, 0xd2a142);
                // Yanlar ve altı siyah mermer.
                foreach (float x in new[] { x0 - .1f, x1 })
                {
                    var t = Put(k, "Yan", Prism(new Vector2[] { new(StairFoot - .05f, 0), new(StairHead, 0), new(StairHead, Upper + .1f), new(StairHead - .02f, Upper + .1f), new(StairFoot - .05f, .12f) }, .1f, 2.4f), BlackMarble, P(x, 0, 0));
                    t.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.right);
                    t.gameObject.AddComponent<MeshCollider>();
                    var rail = Put(k, "Yan altını", Prism(new Vector2[] { new(StairFoot - .07f, .06f), new(StairHead, Upper + .02f), new(StairHead, Upper + .14f), new(StairFoot - .07f, .18f) }, .13f), Gold, P(x - .015f, 0, 0));
                    rail.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.right);
                }
                Balustrade(k, P(x0 - .05f, .12f, StairFoot), P(x0 - .05f, Upper + .1f, StairHead));
                Balustrade(k, P(x1 + .05f, .12f, StairFoot), P(x1 + .05f, Upper + .1f, StairHead));
                // Sahanlık: duvara kadar; VIP salonuna yandan girilir.
                Floor(k, x0 - .1f, x1 + .1f, StairHead, 32, Upper, .3f, Tint(Carpet, 0xffffff), 2.6f, "Sahanlık");
                foreach (float x in new[] { x0 - .05f, x1 + .05f }) if (x < 13 || x > 27) Balustrade(k, P(x, Upper, StairHead), P(x, Upper, 31.95f));
                foreach (int s in new[] { 0, 1 }) Ball(k, P(s == 0 ? x0 - .05f : x1 + .05f, 1.26f, StairFoot), Vector3.one * .22f, 0xffe6b0, true);
            }
        }

        static void VipFloor(Transform k, Transform live)
        {
            const float X0 = 13.3f, X1 = 26.7f, Z0 = 24.2f, Z1 = 32;
            Floor(k, X0, X1, Z0, Z1, Upper, .3f, VipCarpet, 2.2f, "VIP halısı");
            Floor(k, X0, X1, Z0, Z1, Upper - .3f, .04f, Stucco(0xe9dfc8), 3, "Alt tavan");
            foreach (var (y, h, dep) in new[] { (Upper - .15f, .34f, .07f), (Upper + .05f, .10f, .10f), (Upper - .36f, .08f, .10f) }) Trim(k, true, Z0, -1, X0, X1, y, h, dep);
            for (int i = 0; i < 17; i++) Block(k, P(X0 + .4f + i * .79f, Upper - .15f, Z0 - .085f), P(.20f, .20f, .03f), Paint(0x0f6b4c, true), 0x0f6b4c).localEulerAngles = P(0, 0, 45);
            Sign(k, "V I P   S A L O N", P(20, Upper - .62f, Z0 - .02f), .26f, new Color(1, .86f, .46f));
            // Cam korkuluk.
            for (int i = 0; i < 8; i++)
            {
                float a = X0 + i * (X1 - X0) / 8, b = X0 + (i + 1) * (X1 - X0) / 8;
                if (Bootstrap.Current.glass) Block(live, P((a + b) / 2, Upper + .56f, Z0 + .06f), P(b - a - .06f, .82f, .014f), Bootstrap.Current.glass, 0x2d3440);
                Disc(k, P(a, Upper + .52f, Z0 + .06f), .05f, 1.0f, 0xd2a142);
            }
            Disc(k, P(X1, Upper + .52f, Z0 + .06f), .05f, 1.0f, 0xd2a142);
            Put(k, "Küpeşte", Tube(new[] { P(X0, Upper + 1.03f, Z0 + .06f), P(X1, Upper + 1.03f, Z0 + .06f) }, .035f, 10), Gold);
            Blocker(k, P(20, Upper + .7f, Z0 + .06f), P(X1 - X0, 1.5f, .1f));
            // Yan duvarlar (merdiven sahanlığına açılan kapı boşluklu) ve tavan.
            foreach (var (x, dir) in new[] { (X0 + .05f, 1f), (X1 - .05f, -1f) })
            {
                Wall(k, false, x, Z0, Z1, Upper, High, .14f, Velvet3, 1.6f, "Kadife duvar", (30.0f, 31.7f, Upper, Upper + 2.35f));
                foreach (float z in new[] { 29.95f, 31.75f }) Soft(k, P(x, Upper + 1.2f, z), P(.22f, 2.4f, .10f), .02f, Gold, "Söve");
                Soft(k, P(x, Upper + 2.42f, 30.85f), P(.22f, .12f, 1.95f), .02f, Gold, "Söve");
                Quilt(k, P(x + dir * .075f, Upper + 1.7f, 27.3f), dir * 90, 2.2f, 2.0f, 0x4a1064);
                Sconce(k, P(x + dir * .075f, Upper + 2.0f, 29.2f), dir * 90);
                Sconce(k, P(x + dir * .075f, Upper + 2.0f, 25.4f), dir * 90);
            }
            Wall(k, true, 31.93f, X0, X1, Upper, High, .12f, Velvet3, 1.6f, "Kadife duvar");
            // Arka bar.
            Soft(k, P(20, Upper + .55f, 30.6f), P(4.8f, 1.1f, .55f), .03f, Finish(Onyx, .9f), "VIP bar");
            Soft(k, P(20, Upper + 1.13f, 30.58f), P(5.0f, .07f, .70f), .02f, Gold, "Bar üstü");
            Blocker(k, P(20, Upper + .6f, 30.6f), P(4.9f, 1.2f, .6f));
            Bottles(k, P(20, Upper, 31.84f), 4.6f, 180);
            foreach (float x in new[] { 15.8f, 20f, 24.2f }) Chandelier(k, P(x, High - .02f, 28.0f), 1.5f, .55f, 9);
        }

        static Material velvet3;
        static Material Velvet3 => velvet3 ? velvet3 : velvet3 = Lit(Tex(256, (x, y) =>
        {
            float stripe = .5f + .5f * Mathf.Cos(x * 2 * Mathf.PI / 32);
            return Color.Lerp(new Color(.16f, .035f, .23f), new Color(.30f, .08f, .40f), stripe) * (.9f + .12f * Hash(x / 2, y));
        }), .28f);

        /// <summary>Işıklı içki rafları; +Z odaya bakar.</summary>
        internal static void Bottles(Transform k, Vector3 at, float w, float yaw)
        {
            var g = Group(k, "Raf", at, yaw);
            Block(g, P(0, 1.75f, .02f), P(w, 2.1f, .03f), Paint(0x6a4312, true), 0x6a4312);
            foreach (int s in new[] { -1, 1 }) Block(g, P(s * (w / 2 + .04f), 1.75f, .10f), P(.08f, 2.3f, .24f), Gold, 0xd2a142);
            Block(g, P(0, 2.88f, .10f), P(w + .16f, .1f, .26f), Gold, 0xd2a142);
            int[] tones = { 0x1e5a34, 0x7a2a14, 0xc88a2a, 0x2a4a7a, 0xd8d4c8, 0x4a1420, 0x8a5a1a };
            var r = new System.Random(Mathf.RoundToInt(at.x * 10));
            for (int row = 0; row < 3; row++)
            {
                float y = .92f + row * .62f;
                Block(g, P(0, y, .12f), P(w, .03f, .20f), Finish(0x2a1a10, .6f), 0x2a1a10);
                for (float x = -w / 2 + .1f; x < w / 2 - .06f; x += .115f + .03f * (float)r.NextDouble())
                {
                    float h = .22f + .10f * (float)r.NextDouble(), d = .055f + .02f * (float)r.NextDouble();
                    int tone = tones[r.Next(tones.Length)];
                    Disc(g, P(x, y + .015f + h * .34f, .13f), d, h * .68f, tone).GetComponent<Renderer>().sharedMaterial = Finish(tone, .9f);
                    Disc(g, P(x, y + .015f + h * .82f, .13f), d * .38f, h * .36f, tone).GetComponent<Renderer>().sharedMaterial = Finish(tone, .9f);
                    Block(g, P(x, y + .015f + h * .3f, .13f + d * .47f), P(d * .7f, h * .26f, .004f), Finish(0xefe6d0, .3f), 0xefe6d0);
                }
            }
        }

        /// <summary>Kuyruklu piyano; çalan, yerelinde z=-.75'teki tabureye oturur.</summary>
        internal static Transform GrandPiano(Transform k, Vector3 at, float yaw)
        {
            var lacquer = Finish(0x0c0c10, .95f);
            var piano = Group(k, "Piyano", at, yaw);
            var shape = Smooth(6, P(-.75f, 0, .0f), P(-.75f, 0, .9f), P(-.68f, 0, 1.55f), P(-.30f, 0, 1.85f), P(.10f, 0, 1.55f), P(.32f, 0, 1.0f), P(.75f, 0, .62f), P(.75f, 0, .0f)).ConvertAll(q => new Vector2(q.x, q.z));
            shape.Reverse();
            Put(piano, "Kasa", Prism(shape, .28f), lacquer, P(0, .66f, 0));
            var lid = Put(piano, "Kapak", Prism(shape, .025f), lacquer, P(-.72f, .96f, 0));
            lid.localRotation = Quaternion.Euler(0, 0, 38) * Quaternion.identity;
            lid.localPosition = P(-.16f, .98f - .44f + .0f, 0) + P(.0f, .42f, 0);
            Block(piano, P(.40f, 1.18f, .55f), P(.018f, .55f, .018f), Gold, 0xd2a142).localEulerAngles = P(0, 0, 14);
            Soft(piano, P(0, .74f, -.14f), P(1.46f, .10f, .30f), .02f, lacquer, "Klavye tablası");
            Block(piano, P(0, .797f, -.15f), P(1.22f, .014f, .16f), Finish(0xf4efe2, .8f), 0xf4efe2);
            for (int i = 0; i < 35; i++) if (i % 7 is 0 or 1 or 3 or 4 or 5) Block(piano, P(-.582f + i * .0353f, .810f, -.12f), P(.019f, .016f, .09f), Paint(0x0a0a0a), 0x0a0a0a);
            foreach (var (x, z) in new[] { (-.6f, .1f), (.6f, .1f), (-.35f, 1.5f) }) Disc(piano, P(x, .33f, z), .07f, .66f, 0x0c0c10).GetComponent<Renderer>().sharedMaterial = lacquer;
            return piano;
        }

        // ---------- Orkestra sahnesi ----------

        static void Stage(Transform k)
        {
            var lacquer = Finish(0x0c0c10, .95f);
            Piece(k, P(16.2f, 0, 26.2f), P(23.8f, .42f, 29.7f), lacquer, 2, true, "Sahne");
            Floor(k, 16.25f, 23.75f, 26.25f, 29.65f, .432f, .012f, Planks, 1.6f, "Sahne tahtası");
            foreach (var (a, b) in new[] { (P(16.2f, .43f, 26.2f), P(23.8f, .43f, 26.2f)), (P(16.2f, .43f, 26.2f), P(16.2f, .43f, 29.7f)), (P(23.8f, .43f, 26.2f), P(23.8f, .43f, 29.7f)) }) Put(k, "Sahne kenarı", Tube(new[] { a, b }, .035f, 8), Gold);
            for (int i = 0; i < 19; i++) Ball(k, P(16.4f + i * .4f, .22f, 26.17f), Vector3.one * .07f, 0xffe6b0, true);
            Put(k, "Sahne perdesi", Beylerbeyi.Drape(8.0f, 3.6f, 40, .06f, false), Finish(0x0c4a34, .3f), P(20, 4.12f, 29.78f), 180);
            Put(k, "Perde başı", Beylerbeyi.Drape(8.1f, .55f, 15, .06f, true), Finish(0xc08a2a, .4f), P(20, 4.14f, 29.6f), 180);
            // Deniz kabuğu ışınları.
            for (int i = -6; i <= 6; i++)
            {
                var ray = Block(k, P(20, .5f, 29.66f) + Quaternion.Euler(0, 0, -i * 12) * P(0, 1.75f, 0), P(.05f, 2.4f, .02f), Paint(0xffd98a, true), 0);
                ray.localEulerAngles = P(0, 0, -i * 12);
            }
            GrandPiano(k, P(22.35f, .43f, 27.75f), -90);
            Disc(k, P(23.10f, .43f + .22f, 27.75f), .34f, .44f, 0x101014);
            Soft(k, P(23.10f, .43f + .46f, 27.75f), P(.40f, .08f, .40f), .035f, Finish(0x0e5a41, .4f), "Tabure");
            foreach (float x in new[] { 17.2f, 18.45f, 19.7f })
            {
                Disc(k, P(x, .44f, 27.15f), .28f, .02f, 0x1a1a1a);
                Disc(k, P(x, 1.04f, 27.15f), .02f, 1.2f, 0xb98d45);
                Block(k, P(x, 1.46f, 27.12f), P(.46f, .32f, .012f), lacquer, 0x0c0c10).localEulerAngles = P(-24, 0, 0);
            }
            Blocker(k, P(22.0f, 1, 27.75f), P(1.9f, 1.6f, 1.5f));
        }

        // ---------- Bar ----------

        static void Bar(Transform k)
        {
            Bottles(k, P(3.2f, 0, .03f), 4.6f, 0);
            Soft(k, P(3.2f, .54f, 1.25f), P(5.2f, 1.08f, .50f), .03f, Finish(Onyx, .9f), "Bar");
            for (int i = 0; i < 9; i++)
            {
                Block(k, P(.95f + i * .56f, .56f, 1.512f), P(.40f, .78f, .02f), Paint(0x0f5a42, true), 0x0f5a42);
                Block(k, P(.67f + i * .56f, .56f, 1.512f), P(.05f, .92f, .035f), Gold, 0xd2a142);
            }
            Soft(k, P(3.2f, 1.115f, 1.28f), P(5.4f, .07f, .72f), .02f, BlackMarbleSmall, "Bar üstü");
            Put(k, "Bar kenarı", Tube(new[] { P(.5f, 1.09f, 1.65f), P(5.9f, 1.09f, 1.65f) }, .028f, 8), Gold);
            Put(k, "Ayak borusu", Tube(new[] { P(.6f, .22f, 1.68f), P(5.8f, .22f, 1.68f) }, .024f, 8), Gold);
            for (int i = 0; i < 5; i++) SalonChair(k, P(1.2f + .95f * i, 0, 2.15f), 180, .68f, 0x1c6b4c);
            foreach (float x in new[] { 1.4f, 3.2f, 5.0f }) Pendant(k, P(x, 3.3f, 1.25f), 1.1f, 0x0e5a41);
            Block(k, P(3.2f, 3.32f, 1.25f), P(4.4f, .05f, .05f), Gold, 0xd2a142);
            foreach (float x in new[] { 1.3f, 5.1f }) Disc(k, P(x, 6.1f, 1.25f), .012f, 5.6f, 0xd2a142);
            foreach (var (x, tone) in new[] { (2.2f, 0xd8a030), (3.9f, 0xc03040), (4.6f, 0xd8d4c8) })
            {
                Disc(k, P(x, 1.155f, 1.40f), .065f, .01f, 0xdfe6ea);
                Disc(k, P(x, 1.20f, 1.40f), .012f, .09f, 0xdfe6ea);
                Put(k, "Kadeh", Turned(new Vector2(46, 60), new Vector2(40, 20), new Vector2(0, 0)), Finish(tone, .9f), P(x, 1.24f, 1.40f));
            }
            Blocker(k, P(3.2f, .6f, 1.28f), P(5.4f, 1.2f, .75f));
            Blocker(k, P(6.05f, .6f, .75f), P(.2f, 1.2f, 1.5f));
            Soft(k, P(5.92f, .54f, .62f), P(.14f, 1.08f, 1.2f), .03f, Finish(Onyx, .9f), "Bar yanı");
        }

        // ---------- Işıklar ----------

        static void Lights(Transform live)
        {
            var g = Root(live, "Işıklar");
            Color warm = new(1, .87f, .66f), gold = new(1, .78f, .46f), cool = new(.66f, .84f, 1);
            Lamp(g, P(Heart.x, 7.6f, Heart.z), 34, warm, 17).name = "Kubbe avizesi";
            foreach (var (x, z) in new[] { (14.5f, 14.2f), (25.5f, 14.2f), (20f, 19.8f), (20f, 8.4f) }) Lamp(g, P(x, 4.0f, z), 8, warm, 8);
            foreach (float z in new[] { 9.4f, 14.9f, 20.4f }) { Lamp(g, P(3.6f, 4.6f, z), 8, warm, 9); Lamp(g, P(36.0f, 4.6f, z), 8, warm, 9); }
            foreach (float z in new[] { 9.4f, 14.9f, 20.4f }) { Lamp(g, P(8.8f, 4.6f, z), 6, warm, 8); Lamp(g, P(31.4f, 4.6f, z), 6, warm, 8); }
            Lamp(g, P(5.6f, 5.4f, 26.4f), 11, warm, 9);
            Lamp(g, P(34.6f, 4.8f, 27.4f), 10, warm, 9);
            Lamp(g, P(20, 5.2f, 3.4f), 9, warm, 9);
            Lamp(g, P(10.9f, 4.2f, 2.6f), 6, warm, 7);
            Lamp(g, P(10.9f, 2.5f, 4.6f), 2.6f, warm, 3.4f); // görevlinin yüzü tezgâhın arkasında karanlıkta kalmasın
            Lamp(g, P(29.2f, 4.2f, 2.6f), 6, warm, 7);
            Lamp(g, P(3.2f, 2.9f, 2.2f), 5, gold, 6);
            Lamp(g, P(36.4f, 4.6f, 2.8f), 9, new Color(1, .96f, .88f), 6);
            foreach (float x in new[] { 11.8f, 28.2f }) Lamp(g, P(x, 6.6f, 27.6f), 8, warm, 8);
            Lamp(g, P(20, 3.6f, 27.2f), 8, gold, 7);
            foreach (float x in new[] { 15.8f, 20f, 24.2f }) Lamp(g, P(x, 7.2f, 27.9f), 5.5f, new Color(1, .80f, .72f), 6.5f);
        }
    }
}
