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
    // Beylerbeyi Kahvehanesi: Boğaz kıyısında eski ahşap bir kahve (docs/planlar/1-beylerbeyi-ust-kat.png).
    // Çerçeve planınkidir: iç alan x∈[0,18], z∈[0,13]; sokak güneyde (z<0), deniz kuzeyde (z>13). Zemin y=0.
    internal static partial class Beylerbeyi
    {
        internal static readonly Vector3 Offset = new(400, 0, 0); // ev kökünün yerelinde; ev ve sokaktan uzakta
        internal const float High = 3.5f, Pavement = -.12f;
        const int Walnut = 0x5a3520, Trim = 0x2f6178, Cream = 0xe4d8b8, Facade = 0x9c4638, Ivory = 0xeae2cd;

        // Masalar: (oyun, dekor masasının yeri, oyun masasının yeri ve dönüşü, müdavim). Oyuncu yerel -Z'de oturur;
        // cam kenarındaki masalarda yüzü denize gelir.
        internal static readonly (int game, Vector2 at, Vector2 play, float playYaw, int regular)[] Tables =
        {
            (RoomRules.Satranc, new(3.7f, 11.5f), new(4.0f, 10.5f), 0, 0),
            (RoomRules.Satranc, new(6.9f, 11.5f), new(6.9f, 10.5f), 0, -1),
            (RoomRules.Dama, new(11.9f, 11.5f), new(11.9f, 10.5f), 0, 1),
            (RoomRules.Tavla, new(14.9f, 11.5f), new(14.9f, 10.5f), 0, 4),
            (RoomRules.Tavla, new(16.3f, 7.6f), new(15.3f, 7.7f), 0, -1),
            (RoomRules.Okey, new(4.3f, 7.4f), new(4.3f, 7.4f), 0, 2),
            (RoomRules.Okey, new(8.3f, 7.4f), new(8.3f, 7.4f), 0, -1),
            (RoomRules.Pisti, new(12.4f, 7.4f), new(12.4f, 7.4f), 0, 3),
            (RoomRules.BuyukZar, new(6.6f, 3.3f), new(6.7f, 3.3f), 0, -1),
            (RoomRules.Barbut, new(11.9f, 3.1f), new(11.7f, 3.3f), 0, 5),
        };

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal static CareerScene Build(Transform home, CareerRunner runner)
        {
            StreetKit.Materials();
            var root = Root(home, "Beylerbeyi", Offset);
            var d = new HouseLayout();
            var statik = Root(root, "Statik");
            Transform upper = Root(statik, "Üst kat"), gate = Root(statik, "Geçit"), outside = Root(statik, "Dışarısı");
            var live = Root(root, "Canlı");
            var lamps = Root(root, "Gece ışıkları");
            var r = new System.Random(1453);

            Shell(upper, live, d);
            Lavatory(gate, root, d);
            Terrace(outside, live, lamps, d, r);
            Street(outside, live, lamps, r);
            Hearth(upper, live, r);
            Comforts(upper, live, r);
            var tables = new List<Transform>();
            foreach (var t in Tables) tables.Add(GameTable(upper, t.game, t.at, r));
            Lights(upper, live);
            Reflect(live, P(9, 1.7f, 6.5f), P(18.2f, 4.2f, 13.2f), new(.46f, .38f, .27f), new(.50f, .43f, .31f), new(.13f, .07f, .05f), new(1, .86f, .6f));
            var sea = Bosphorus.Build(root, lamps);
            foreach (var t in new[] { live.Find("Kayık") }) if (t) sea.Float(t);

            StreetBuilder.SetLayer(outside, StreetBuilder.Outside);
            StreetBuilder.SetLayer(root.Find("Boğaz"), StreetBuilder.Outside);
            if (SceneAudit.Enabled || CareerMode.Volatile) SceneAudit.Run(statik);
            StaticBatchingUtility.Combine(statik.gameObject);

            var scene = new CareerScene
            {
                Root = root, Layout = d, Arrive = Offset + P(2.5f, Pavement, -1.75f), ArriveYaw = 77,
                Sky = new SkyPlan { Lamps = lamps, Zone = Zone, Clear = 1.8f, Room = new Color(1.12f, 1.02f, .88f) }
            };
            // Güneş denizden ve sokaktan yalnızca dış katmana vurur.
            foreach (var (euler, power) in new[] { (new Vector3(38, 205, 0), .46f), (new Vector3(50, 20, 0), .30f) })
            {
                var sun = Root(root, "Güneş").gameObject.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(euler);
                sun.intensity = power;
                sun.shadows = LightShadows.None;
                sun.cullingMask = 1 << StreetBuilder.Outside;
                scene.Sky.Suns.Add(sun);
            }
            // Camlardan salona dolan gündüz ışığı.
            var day = new List<Light>();
            foreach (float x in new[] { 3.4f, 7.4f, 12.4f, 16.2f }) day.Add(Lamp(live, P(x, 2.1f, 11.9f), 0, Color.white, 6.5f));
            day.Add(Lamp(live, P(6.1f, 2.0f, 1.0f), 0, Color.white, 5));
            day.Add(Lamp(live, P(12.5f, 2.0f, 1.0f), 0, Color.white, 5));
            scene.Sky.Follow = (sky, tint, sun) =>
            {
                sea.Tone(sky, sun);
                for (int i = 0; i < day.Count; i++)
                {
                    day[i].enabled = sun > .02f;
                    day[i].intensity = (i < 4 ? 2.6f : 1.7f) * sun;
                    day[i].color = Color.Lerp(tint, new Color(.86f, .94f, 1), .4f);
                }
            };

            People(live, tables, d);
            Cellar(root, d, runner, upper.gameObject, outside.gameObject, live.gameObject, root.Find("Boğaz").gameObject);
            for (int i = 0; i < Tables.Length; i++)
            {
                int index = i;
                var t = Tables[i];
                runner.Add(new CareerTable
                {
                    Game = t.game, Venue = CareerVenue.Beylerbeyi, Spot = tables[i], Regular = t.regular,
                    At = Offset + P(t.play.x, 0, t.play.y), Yaw = t.playYaw,
                    Clear = seated => ClearFor(tables, index, seated)
                });
            }
            return scene;
        }

        static SkyZone Zone(Vector3 p)
        {
            p -= Offset;
            bool under = p.x > -.2f && p.x < 18.2f && p.z > -.15f && p.z < 13.15f;
            return !under ? SkyZone.Outside : p.y < -1.2f ? SkyZone.Sealed : SkyZone.Inside;
        }

        // Oyun masası (2,7 m) kurulunca çevresindeki dekor masaları kalkar.
        static void ClearFor(List<Transform> tables, int seatedAt, bool seated)
        {
            for (int i = 0; i < tables.Count; i++)
                tables[i].gameObject.SetActive(!seated || i != seatedAt && (Tables[i].at - Tables[seatedAt].play).magnitude > 3.05f);
        }

        // ---------- Kabuk ----------

        static void Shell(Transform k, Transform live, HouseLayout d)
        {
            Floor(k, 1.7f, 18, 5.5f, 13, 0, .28f, Planks, 2.6f, "Döşeme");
            Floor(k, 4.1f, 18, 0, 5.5f, 0, .28f, Planks, 2.6f, "Döşeme");
            var plaster = Plaster(Cream);
            var wood = Tint(Siding, 0xefe7d2);
            // İç yüzler. Boşluklar: (baştan, sona, alt, üst).
            var south = new[] { (4.9f, 7.3f, .85f, 2.75f), (7.8f, 10.2f, 0f, 2.75f), (11.3f, 13.7f, .85f, 2.75f) };
            var north = new[] { (2.1f, 3.8f, .85f, 2.75f), (4.5f, 6.2f, .85f, 2.75f), (6.9f, 8.3f, .85f, 2.75f), (8.6f, 10.0f, 0f, 2.75f), (11.4f, 13.1f, .85f, 2.75f), (13.4f, 15.1f, .85f, 2.75f), (15.4f, 17.1f, .85f, 2.75f) };
            Wall(k, true, -.07f, -.3f, 18.3f, 0, High, .14f, plaster, 2.4f, "Duvar", south);
            Wall(k, true, 13.07f, -.3f, 18.3f, 0, High, .14f, plaster, 2.4f, "Duvar", north);
            Wall(k, false, 18.07f, 0, 13, 0, High, .14f, plaster, 2.4f, "Duvar");
            Wall(k, false, 1.63f, 5.6f, 13, 0, High, .14f, plaster, 2.4f, "Duvar");
            Wall(k, false, 4.05f, 0, 5.5f, 0, High, .1f, plaster, 2.4f, "Duvar", (1.0f, 1.9f, 0, 2.12f));
            Wall(k, true, 5.55f, 1.56f, 4.1f, 0, High, .1f, plaster, 2.4f, "Duvar");
            // Dış yüzler: aşı boyalı ahşap kaplama.
            var skin = Tint(Siding, Facade);
            var shell = Root(k, "Dış kaplama");
            Wall(shell, true, -.22f, -.3f, 18.3f, -.3f, 3.62f, .16f, skin, 1.2f, "Kaplama", south);
            Wall(shell, true, 13.22f, -.3f, 18.3f, -.3f, 3.62f, .16f, skin, 1.2f, "Kaplama", north);
            Wall(shell, false, -.22f, -.14f, 13.14f, -.3f, 3.62f, .16f, skin, 1.2f, "Kaplama");
            Wall(shell, false, 18.22f, -.14f, 13.14f, -.3f, 3.62f, .16f, skin, 1.2f, "Kaplama");
            foreach (float x in new[] { -.3f, 18.3f })
                foreach (float z in new[] { -.3f, 13.3f }) Box(shell, P(x, 1.66f, z), P(.2f, 3.92f, .2f), Ivory);
            StreetBuilder.SetLayer(shell, StreetBuilder.Outside);

            // Tavan: beyaz boyalı tahta, ceviz kirişler, çıta silme.
            Floor(k, 0, 18, 0, 13, High + .1f, .1f, wood, 1.6f, "Tavan");
            var beam = Finish(Walnut, .32f);
            foreach (float x in new[] { 3.0f, 6.0f, 9.0f, 12.0f, 15.0f })
                for (int i = 0; i < 3; i++)
                {
                    float z0 = x == 3f && i == 0 ? 5.6f : i * 13 / 3f, z1 = (i + 1) * 13 / 3f;
                    if (z1 > z0) Piece(k, P(x - .11f, High - .24f, z0), P(x + .11f, High, z1), beam, 1, false, "Kiriş");
                }
            for (int i = 0; i < 5; i++) Piece(k, P(1.7f + i * 3.26f, High - .15f, 6.4f), P(1.7f + (i + 1) * 3.26f, High, 6.62f), beam, 1, false, "Kiriş");
            void Crown(Vector3 a, Vector3 b)
            {
                Piece(k, P(Mathf.Min(a.x, b.x), High - .11f, Mathf.Min(a.z, b.z)), P(Mathf.Max(a.x, b.x), High - .002f, Mathf.Max(a.z, b.z)), Finish(Ivory, .25f), 1, false, "Silme");
            }
            Crown(P(4.1f, 0, 0), P(18, 0, .1f)); Crown(P(1.7f, 0, 12.9f), P(18, 0, 13)); Crown(P(17.9f, 0, .1f), P(18, 0, 12.9f)); Crown(P(1.7f, 0, 5.6f), P(1.8f, 0, 12.9f));
            Crown(P(4.1f, 0, .1f), P(4.2f, 0, 5.6f)); Crown(P(1.8f, 0, 5.6f), P(4.2f, 0, 5.7f));

            // Lambri: ceviz tablalar, süpürgelik ve küpeşte.
            void Wainscot(bool alongX, float at, int into, float a, float b)
            {
                var panel = Finish(0x6d4226, .36f);
                var rail = Finish(0x4a2a18, .42f);
                void Strip(float s, float e, float y0, float y1, float depth, Material m, string name) =>
                    Piece(k, alongX ? P(s, y0, Mathf.Min(at, at + into * depth)) : P(Mathf.Min(at, at + into * depth), y0, s),
                        alongX ? P(e, y1, Mathf.Max(at, at + into * depth)) : P(Mathf.Max(at, at + into * depth), y1, e), m, 1, false, name);
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / .62f));
                float w = (b - a) / n;
                for (int i = 0; i < n; i++) Strip(a + i * w + .045f, a + (i + 1) * w - .045f, .13f, .76f, .022f, panel, "Tabla");
                int parts = Mathf.Max(1, Mathf.CeilToInt((b - a) / 3.2f));
                for (int i = 0; i < parts; i++)
                {
                    float s = Mathf.Lerp(a, b, (float)i / parts), e = Mathf.Lerp(a, b, (i + 1f) / parts);
                    Strip(s, e, 0, .82f, .012f, rail, "Lambri");
                    Strip(s, e, 0, .12f, .034f, rail, "Süpürgelik");
                    Strip(s, e, .78f, .84f, .05f, rail, "Küpeşte");
                }
            }
            Wainscot(true, 0, 1, 4.1f, 7.72f); Wainscot(true, 0, 1, 10.28f, 14.3f);
            Wainscot(true, 13, -1, 1.7f, 8.52f); Wainscot(true, 13, -1, 10.08f, 18);
            Wainscot(false, 18, -1, 3.75f, 12.95f); Wainscot(false, 1.7f, 1, 5.7f, 12.95f);
            Wainscot(false, 4.1f, 1, .05f, .92f); Wainscot(false, 4.1f, 1, 1.98f, 5.6f); Wainscot(true, 5.6f, 1, 1.75f, 4.1f);

            // Pencereler ve kapılar.
            foreach (var (a, b, lo, hi) in south) if (lo > 0) Casement(k, P((a + b) / 2, lo, 0), b - a, hi - lo, 0, false);
            foreach (var (a, b, lo, hi) in north) if (lo > 0) Casement(k, P((a + b) / 2, lo, 13), b - a, hi - lo, 180, true);
            var entry = Group(live, "Ana kapı", P(9, 0, -.14f), 0);
            DoubleDoor(k, entry, P(9, 0, -.14f), 2.4f, 0);
            d.SwingDoors.Add(entry);
            var sea = Group(live, "Teras kapısı", P(9.3f, 0, 13.14f), 180);
            DoubleDoor(k, sea, P(9.3f, 0, 13.14f), 1.4f, 180);
            d.SwingDoors.Add(sea);
            // Halılar.
            foreach (var (x, z, w, l) in new[] { (9.0f, 2.4f, 1.5f, 3.6f), (10.3f, 9.4f, 6.4f, 1.3f), (6.3f, 5.35f, 3.2f, 1.1f) })
            {
                var rug = Block(k, P(x, .008f, z), P(w, .012f, l), Rug, 0x8a2f2a);
                rug.name = "Kilim";
            }
        }

        // Ahşap doğrama: dört göz, vasistas, içte mermer denizlik ve dantel perde. Yerel +Z odaya bakar, y=0 denizliktir.
        static void Casement(Transform p, Vector3 at, float w, float h, float yaw, bool seaside)
        {
            var g = Group(p, "Pencere", at, yaw);
            var paint = Finish(Trim, .42f);
            void Bar(Vector3 c, Vector3 size) => Block(g, c, size, paint, Trim);
            const float Mid = -.17f;
            foreach (int s in new[] { -1, 1 })
            {
                Bar(P(s * (w / 2 - .035f), h / 2, Mid), P(.07f, h, .13f));
                Bar(P(s * (w / 2 + .05f), h / 2, .012f), P(.1f, h + .2f, .024f)); // iç pervaz
            }
            Bar(P(0, h - .035f, Mid), P(w - .14f, .07f, .13f));
            Bar(P(0, .035f, Mid), P(w - .14f, .07f, .13f));
            Bar(P(0, h + .05f, .013f), P(w, .1f, .026f));
            Bar(P(0, h * .5f, Mid), P(.055f, h - .14f, .1f));
            foreach (int s in new[] { -1, 1 })
            {
                Bar(P(s * w * .25f, h * .73f, Mid), P(w / 2 - .1f, .05f, .09f));
                Bar(P(s * w * .25f, h * .37f, Mid), P(w / 2 - .1f, .028f, .06f));
                Bar(P(s * w * .25f, h * .865f, Mid), P(.026f, h * .25f, .05f));
            }
            var glass = Bootstrap.Current.glass;
            if (glass) Block(g, P(0, h / 2, Mid), P(w - .1f, h - .1f, .008f), glass, 0x2d3440);
            Blocker(g, P(0, h / 2, Mid), P(w, h, .1f));
            Block(g, P(0, -.018f, .02f), P(w + .2f, .036f, .3f), Marble, 0xd8d0c0);
            Block(g, P(0, -.03f, -.33f), P(w + .1f, .05f, .12f), Finish(Ivory, .3f), Ivory);
            foreach (int s in new[] { -1, 1 }) // dış pervaz
                Block(g, P(s * (w / 2 + .06f), h / 2, -.312f), P(.12f, h + .24f, .03f), Finish(Ivory, .3f), Ivory);
            Block(g, P(0, h + .08f, -.32f), P(w + .3f, .12f, .05f), Finish(Ivory, .3f), Ivory);
            // Perdeler: üstte dantel, yanlarda toplanmış keten.
            Put(g, "Dantel", Drape(w - .02f, .34f, 15, .018f, true), Finish(0xf4efe2, .05f), P(0, h - .02f, .06f));
            foreach (int s in new[] { -1, 1 })
                Put(g, "Perde", Drape(.24f, h + .1f, 5, .028f, false), Finish(seaside ? 0xd9cba6 : 0xc9b48c, .05f), P(s * (w / 2 - .04f), h + .04f, .07f));
            Disc(g, P(0, h + .06f, .075f), .022f, w + .3f, 0xb98d45).localEulerAngles = new(0, 0, 90);
            // Denizlikte sardunya.
            if (seaside) Flowers(g, P(-w * .28f, 0, .06f), .15f);
        }

        // Kıvrımlı kumaş: üstü y=0, aşağı h; oymalı ise alt kenarı dilimlidir. İki yüzü de çizilir.
        static readonly Dictionary<(int, int, int), Mesh> drapes = new();
        internal static Mesh Drape(float w, float h, int folds, float depth, bool scallop)
        {
            var key = (Mathf.RoundToInt(w * 100), Mathf.RoundToInt(h * 100), folds);
            if (drapes.TryGetValue(key, out var m) && m) return m;
            int n = folds * 6;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float u = (float)i / n, z = depth * Mathf.Sin(u * folds * 2 * Mathf.PI), low = scallop ? h * (.8f + .2f * Mathf.Abs(Mathf.Sin(u * folds * Mathf.PI))) : h;
                v.Add(new((u - .5f) * w, 0, z));
                v.Add(new((u - .5f) * w, -low, z * 1.25f));
                uv.Add(new(u * w * 1.4f, 0));
                uv.Add(new(u * w * 1.4f, -low));
                if (i == 0) continue;
                int k = i * 2;
                t.AddRange(new[] { k - 2, k - 1, k, k, k - 1, k + 1 });
            }
            int count = v.Count, tri = t.Count;
            v.AddRange(v.GetRange(0, count));
            uv.AddRange(uv.GetRange(0, count));
            for (int i = 0; i < tri; i += 3) t.AddRange(new[] { t[i] + count, t[i + 2] + count, t[i + 1] + count });
            m = new Mesh { name = "Kumaş" };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return drapes[key] = m;
        }

        internal static void Flowers(Transform p, Vector3 at, float size)
        {
            var g = Group(p, "Sardunya", at);
            Put(g, "Saksı", Pot(), Finish(0xa8563a, .15f)).localScale = Vector3.one * (size / .15f);
            Disc(g, P(0, size * .86f, 0), size * .9f, .01f, 0x2e2118);
            var r = new System.Random(Mathf.RoundToInt(at.x * 97 + at.z * 31 + size * 7));
            float R(float a) => ((float)r.NextDouble() - .5f) * a;
            for (int i = 0; i < 9; i++) Ball(g, P(R(size * 1.3f), size * (1.05f + (float)r.NextDouble() * .7f), R(size * 1.3f)), P(size * .55f, size * .34f, size * .55f), i % 2 == 0 ? 0x3f6b34 : 0x4f7d3c);
            for (int i = 0; i < 7; i++) Ball(g, P(R(size * 1.4f), size * (1.7f + (float)r.NextDouble() * .4f), R(size * 1.4f)), Vector3.one * size * .3f, i % 3 == 0 ? 0xe0567a : 0xd2362f);
        }

        static Mesh pot;
        static Mesh Pot() => pot ? pot : pot = Turned(new Vector2(0, 132), new Vector2(66, 132), new Vector2(76, 140), new Vector2(76, 116), new Vector2(68, 114), new Vector2(50, 0), new Vector2(0, 0));

        // Çift kanatlı camlı kapı; geniş boşlukta iki yanına sabit cam gelir. Yerel +Z odaya bakar.
        static void DoubleDoor(Transform k, Transform frame, Vector3 at, float gap, float yaw)
        {
            var g = Group(k, "Kapı kasası", at, yaw);
            var paint = Finish(Trim, .42f);
            Transform Bar(Transform p, Vector3 c, Vector3 size, bool solid = true)
            {
                var b = Block(p, c, size, paint, Trim);
                b.GetComponent<Collider>().enabled = solid;
                return b;
            }
            var glass = Bootstrap.Current.glass;
            foreach (int s in new[] { -1, 1 })
            {
                Bar(g, P(s * .7f, 1.2f, 0), P(.08f, 2.4f, .2f));
                if (gap > 1.6f)
                {
                    float w = gap / 2 - .74f, x = s * (.74f + w / 2);
                    Bar(g, P(x, .42f, 0), P(w, .84f, .1f));
                    Bar(g, P(s * (gap / 2 - .03f), 1.6f, 0), P(.06f, 1.52f, .12f));
                    if (glass) Block(g, P(x, 1.6f, 0), P(w, 1.52f, .01f), glass, 0x2d3440).GetComponent<Collider>().enabled = true;
                }
                Block(g, P(s * (gap / 2 + .05f), 1.42f, .152f), P(.1f, 2.86f, .024f), paint, Trim);
            }
            Bar(g, P(0, 2.4f, 0), P(gap, .08f, .2f));
            for (int i = 0; i < Mathf.RoundToInt(gap / .47f); i++) // kapı üstü ışıklığı
                Bar(g, P(-gap / 2 + .235f + i * (gap - .47f) / Mathf.Max(1, Mathf.RoundToInt(gap / .47f) - 1), 2.59f, 0), P(.035f, .31f, .06f), false);
            if (glass) Block(g, P(0, 2.59f, 0), P(gap, .31f, .01f), glass, 0x2d3440);
            Bar(g, P(0, 2.77f, .152f), P(gap + .2f, .1f, .026f), false);
            Block(g, P(0, .002f, 0), P(gap - .02f, .02f, .3f), Finish(0x7a7468, .3f), 0x7a7468);
            foreach (int s in new[] { 1, -1 })
            {
                var leaf = Root(Root(frame, s > 0 ? "Sol menteşe" : "Sağ menteşe", P(-.655f * s, 0, 0)), "Kanat", P(.33f * s, 0, 0));
                Bar(leaf, P(0, .4f, 0), P(.645f, .74f, .045f));
                Block(leaf, P(0, .42f, 0), P(.44f, .5f, .06f), Finish(0x3a7590, .42f), Trim);
                Bar(leaf, P(0, 2.27f, 0), P(.645f, .16f, .045f));
                foreach (int e in new[] { -1, 1 }) Bar(leaf, P(e * .285f, 1.48f, 0), P(.075f, 1.42f, .045f));
                foreach (float y in new[] { 1.24f, 1.72f }) Bar(leaf, P(0, y, 0), P(.5f, .03f, .035f), false);
                Bar(leaf, P(0, 1.48f, 0), P(.03f, 1.42f, .035f), false);
                if (glass) Block(leaf, P(0, 1.48f, 0), P(.5f, 1.42f, .008f), glass, 0x2d3440);
                Blocker(leaf, P(0, 1.48f, 0), P(.5f, 1.42f, .03f));
                Blocker(leaf, P(.322f * s, 1.2f, 0), P(.03f, 2.3f, .03f));
                foreach (int z in new[] { -1, 1 })
                {
                    Block(leaf, P(.285f * s, 1.05f, z * .06f), P(.024f, .3f, .018f), Brass, 0xb98d45);
                    foreach (int y in new[] { -1, 1 }) Block(leaf, P(.285f * s, 1.05f + y * .12f, z * .038f), P(.018f, .018f, .034f), Brass, 0xb98d45);
                }
            }
        }

        // ---------- Oyun masaları ----------

        static Mesh pedestal, turnedLeg, roundTop, roundFelt;

        static Transform GameTable(Transform k, int game, Vector2 at, System.Random r)
        {
            string name = RoomRules.GameNames[game];
            var t = Group(k, name + " masası", P(at.x, 0, at.y));
            bool dice = RoomRules.IsDiceGame(game) && game != RoomRules.Tavla, duel = game is RoomRules.Satranc or RoomRules.Dama or RoomRules.Tavla;
            float size = duel ? .82f : 1.0f;
            const float Y = .768f;
            var wood = Finish(Walnut, .5f);
            var hit = t.gameObject.AddComponent<BoxCollider>();
            hit.size = P(size + .1f, .78f, size + .1f);
            hit.center = P(0, .39f, 0);
            if (!pedestal)
            {
                pedestal = Turned(new Vector2(0, 720), new Vector2(120, 716), new Vector2(110, 690), new Vector2(42, 660), new Vector2(38, 560), new Vector2(62, 470), new Vector2(70, 400), new Vector2(46, 320), new Vector2(40, 240), new Vector2(74, 200), new Vector2(80, 150), new Vector2(40, 130), new Vector2(0, 128));
                turnedLeg = Turned(new Vector2(0, 700), new Vector2(40, 698), new Vector2(40, 600), new Vector2(26, 580), new Vector2(34, 540), new Vector2(38, 420), new Vector2(26, 260), new Vector2(34, 236), new Vector2(22, 210), new Vector2(17, 40), new Vector2(26, 20), new Vector2(24, 0), new Vector2(0, 0));
                roundTop = Turned(new Vector2(0, 40), new Vector2(520, 40), new Vector2(535, 30), new Vector2(535, 10), new Vector2(515, 0), new Vector2(0, 0));
                roundFelt = Turned(new Vector2(0, 9), new Vector2(442, 9), new Vector2(452, 14), new Vector2(490, 14), new Vector2(498, 0));
            }
            if (dice)
            {
                Put(t, "Tabla", roundTop, wood, P(0, .722f, 0));
                Put(t, "Çuha", roundFelt, Finish(0x24466b, .05f), P(0, .756f, 0));
                Put(t, "Ayak", pedestal, wood);
                for (int i = 0; i < 4; i++) Line(t, P(0, .17f, 0), Quaternion.Euler(0, i * 90 + 45, 0) * P(0, .03f, .42f), .055f, Walnut);
            }
            else
            {
                float felt = size - .16f;
                foreach (int s in new[] { -1, 1 })
                {
                    Block(t, P(s * (size / 2 - .04f), .745f, 0), P(.08f, .046f, size), wood, Walnut);
                    Block(t, P(0, .745f, s * (size / 2 - .04f)), P(size - .16f, .046f, .08f), wood, Walnut);
                    Block(t, P(s * (size / 2 - .07f), .68f, 0), P(.03f, .09f, size - .2f), wood, Walnut);
                    Block(t, P(0, .68f, s * (size / 2 - .07f)), P(size - .17f, .09f, .03f), wood, Walnut);
                }
                if (duel) Block(t, P(0, .744f, 0), P(felt, .044f, felt), Finish(0x7a4a2a, .45f), 0x7a4a2a);
                else Block(t, P(0, .742f, 0), P(felt, .042f, felt), Finish(game == RoomRules.Pisti ? 0x6e2226 : 0x1f5b3b, .05f), 0x1f5b3b);
                if (duel)
                {
                    Put(t, "Ayak", pedestal, wood);
                    for (int i = 0; i < 4; i++) Line(t, P(0, .17f, 0), Quaternion.Euler(0, i * 90 + 45, 0) * P(0, .03f, .36f), .05f, Walnut);
                }
                else
                    foreach (var (x, z) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) }) Put(t, "Ayak", turnedLeg, wood, P(x * (size / 2 - .075f), 0, z * (size / 2 - .075f)));
            }
            // Sandalyeler: ikili masalarda doğu ve batıda, yüzleri birbirine.
            int seats = duel ? 2 : 4;
            for (int i = 0; i < seats; i++)
            {
                float a = duel ? i * 180 - 90 : i * 90;
                var c = Quaternion.Euler(0, a, 0) * P(0, 0, size / 2 + .32f);
                Thonet(t, c, a + 180 + ((float)r.NextDouble() - .5f) * 10);
            }
            if (game is RoomRules.Satranc or RoomRules.Dama) BoardGame(t, game == RoomRules.Dama, Y, r);
            else Kiraathane.Props(t, name, size, seats, Y - (dice ? 0 : .004f), r);
            return t;
        }

        // Ortası oynanmış satranç ya da dama tahtası; satrançta gerçek takımın küçüğü.
        static void BoardGame(Transform t, bool dama, float y, System.Random r)
        {
            const float Cell = .056f;
            var b = Group(t, "Tahta", P(0, y - .002f, 0), 90);
            Block(b, P(0, .009f, 0), P(Cell * 8 + .05f, .018f, Cell * 8 + .05f), Finish(0x4a2a18, .5f), 0x4a2a18);
            var top = Part(b, PrimitiveType.Quad, P(0, .0185f, 0), P(Cell * 8, Cell * 8, 1), 0xffffff);
            top.localRotation = Quaternion.Euler(90, 0, 0);
            top.GetComponent<Renderer>().sharedMaterial = BoardPieces.Top();
            Vector3 At(int f, int row) => P((f - 3.5f) * Cell, .019f, (row - 3.5f) * Cell);
            if (dama)
            {
                foreach (var (f, row, white) in new[] { (0, 1, true), (1, 1, true), (2, 2, true), (3, 1, true), (4, 2, true), (6, 1, true), (7, 2, true), (5, 3, true), (2, 4, false), (0, 6, false), (1, 5, false), (3, 6, false), (4, 5, false), (6, 6, false), (7, 5, false), (5, 6, false) })
                {
                    Disc(b, At(f, row) + P(0, .005f, 0), .042f, .01f, white ? 0xe6d3a8 : 0x33201a);
                    Disc(b, At(f, row) + P(0, .0105f, 0), .028f, .002f, white ? 0xd2b981 : 0x1d1210);
                }
                return;
            }
            foreach (var (piece, f, row, white) in new[]
            {
                (6, 6, 0, true), (4, 5, 0, true), (4, 3, 0, true), (5, 4, 2, true), (2, 5, 2, true), (3, 2, 3, true), (1, 0, 1, true), (1, 1, 1, true), (1, 5, 1, true), (1, 6, 1, true), (1, 7, 2, true), (1, 4, 3, true),
                (6, 6, 7, false), (4, 5, 7, false), (4, 0, 7, false), (5, 3, 6, false), (2, 2, 5, false), (3, 6, 6, false), (1, 0, 5, false), (1, 1, 6, false), (1, 3, 5, false), (1, 5, 6, false), (1, 7, 6, false), (1, 4, 4, false)
            })
            {
                var c = BoardPieces.Chess(b, piece, white);
                c.localPosition = At(f, row);
                c.localScale *= Cell / .1f;
            }
        }
    }
}
