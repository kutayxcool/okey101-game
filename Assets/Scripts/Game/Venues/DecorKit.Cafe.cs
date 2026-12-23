using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Kahvehaneye özel eşya: kumar masaları, bahçe ve teras takımları, ünlülerin imzalı fotoğrafları.
    internal static partial class DecorKit
    {
        static void BuildCafe(Transform g, DecorBody d, DecorItem item, int a, int b, System.Random r)
        {
            Dye New(string name, int c, float smooth = -1, float metal = 0, float glow = 0) => new(name, Mathf.Max(0, c), -1, smooth, metal, glow);
            switch (item.id)
            {
                case 35: d.A = New("çuha", a); d.B = New("ahşap", b, .55f); Gamble(g, d, RoomRules.Blackjack); break;
                case 36: d.A = New("çuha", a); d.B = New("ahşap", b, .55f); Gamble(g, d, RoomRules.Roulette); break;
                case 37: d.A = New("çuha", a); d.B = New("ahşap", b, .55f); Gamble(g, d, RoomRules.Poker); break;
                case 38: d.A = New("çuha", a); d.B = New("ahşap", b, .55f); DiceTable(g, d); break;
                case 39: d.A = New("ahşap", a, .6f); Signed(g, d, item.style); break;
                case 40: d.A = New("düz", a, .45f); d.B = New("düz", b, .4f, .3f); Wrought(g, d); break;
                case 41: d.A = New("kumaş", a); d.B = New("ahşap", b); Parasol(g, d); break;
                case 42: d.A = New("düz", a, .8f, .6f); Heater(g, d); break;
                case 43: d.A = New("sıva", a); Olive(g, d, r); break;
                case 44: d.A = New("düz", a, .45f, .3f); GroundLantern(g, d); break;
                default: BuildHouse(g, d, item, a, b, r); break;
            }
        }

        // ---------- Kumar masaları ----------

        const float Cloth = Okey.Game.CardTable.Felt;
        const float Snug = .78f; // gerçek masaların ölçüsü; oynanan masa kartlar okunsun diye daha büyüktür

        static void Gamble(Transform g, DecorBody d, int game)
        {
            d.Top = Cloth + .01f;
            bool poker = game == RoomRules.Poker, wheel = game == RoomRules.Roulette;
            float back = game == RoomRules.Blackjack ? .15f : .06f;
            var body = Group(g, "Masa", P(0, 0, back), poker ? 90 : 0);
            CasinoTable.Decor(body, game);
            if (body.Find("SayıTabelası") is { } board) d.Moving.Add(board);
            body.localScale = P(Snug, 1, Snug);
            // Çuha ve ahşap eşyanın seçilen renginden gelir.
            foreach (var m in body.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (m.name == "Çuha") m.sharedMaterial = d.A.M;
                else if (m.name is "Etek" or "AhşapŞerit" || m.transform.parent == body && m.name.StartsWith("Cylinder")) m.sharedMaterial = d.B.M;
            }
            var seats = game switch
            {
                RoomRules.Blackjack => Fan(1.33f, -62, -21, 21, 62),
                RoomRules.Roulette => new[] { (P(-.98f, 0, -1.03f), 0f), (P(-.26f, 0, -1.03f), 0f), (P(.46f, 0, -1.03f), 0f), (P(1.16f, 0, -1.03f), -6f) },
                _ => new[] { (P(-.62f, 0, -1.12f), 0f), (P(.62f, 0, -1.12f), 0f), (P(-1.40f, 0, -.42f), 62f), (P(1.40f, 0, -.42f), -62f) }
            };
            // Dolma sırası ortadan dışarıdır: 1 ve 2 orta koltuklar.
            if (poker) seats = new[] { seats[2], seats[0], seats[1], seats[3] };
            for (int i = 0; i < 4; i++) Stool(g, d, i, seats[i].Item1 + P(0, 0, back), seats[i].Item2);
            var spot = Root(g, "Krupiye yeri", P(wheel ? -.45f : 0, 0, back + (wheel ? .98f : poker ? 1.05f : .92f)));
            spot.localRotation = Quaternion.Euler(0, 180, 0);
            d.Moving.Add(spot);
            Stock(g, P(wheel ? .55f : .28f, Cloth, back + (wheel ? .50f : poker ? .52f : .40f)));
            StreetKit.Blocker(g, P(0, .5f, back), wheel ? P(2.5f, 1, 1.35f) : poker ? P(2.45f, 1, 1.45f) : P(1.95f, 1, 1.6f));
        }

        static (Vector3, float)[] Fan(float reach, params float[] yaws)
        {
            var list = new (Vector3, float)[yaws.Length];
            for (int i = 0; i < yaws.Length; i++) list[i] = (Quaternion.Euler(0, yaws[i], 0) * P(0, 0, -reach), yaws[i]);
            return list;
        }

        static void Stool(Transform g, DecorBody d, int i, Vector3 at, float yaw)
        {
            SalonChair(g, at, yaw, .47f, 0x5a1420, 0x2a180e);
            var seat = Group(g, "Yer " + i, at, yaw);
            d.Chairs.Add(seat);
            d.Moving.Add(seat);
        }

        // Krupiyenin önündeki fiş tablası.
        static void Stock(Transform g, Vector3 at)
        {
            Soft(g, at + P(0, .010f, 0), P(.36f, .02f, .13f), .006f, Finish(0x1c100a, .6f));
            int[] colors = { 0xb01c28, 0x1c4a9a, 0x1f6a3c, 0x1a1a1c, 0xd8b050 };
            for (int c = 0; c < 5; c++)
                for (int k = 0; k < 9 + c * 3 % 7; k++) Disc(g, at + P(-.13f + c * .065f, .024f + k * .0056f, 0), .052f, .0052f, colors[c]);
        }

        // Barbut masası: yüksek yastıklı kenar, iki bahis alanı, ortada zarlar ve hokka.
        static void DiceTable(Transform g, DecorBody d)
        {
            const float W = 1.72f, D = .98f, Y = .76f;
            d.Top = Y + .012f;
            StreetKit.Piece(g, P(-W / 2 + .05f, Y - .03f, -D / 2 + .05f), P(W / 2 - .05f, Y, D / 2 - .05f), d.A.M, .5f, false, "Çuha");
            var pad = Finish(0x24100c, .45f);
            foreach (int s in new[] { -1, 1 })
            {
                Soft(g, P(0, Y + .035f, s * (D / 2 - .01f)), P(W + .06f, .13f, .10f), .04f, pad);
                Soft(g, P(s * (W / 2 - .01f), Y + .035f, 0), P(.10f, .13f, D + .02f), .04f, pad);
                Soft(g, P(0, Y - .07f, s * (D / 2 - .03f)), P(W, .12f, .04f), .01f, d.B.M);
                Soft(g, P(s * (W / 2 - .03f), Y - .07f, 0), P(.04f, .12f, D), .01f, d.B.M);
                foreach (int t in new[] { -1, 1 })
                {
                    Soft(g, P(s * (W / 2 - .10f), (Y - .1f) / 2, t * (D / 2 - .10f)), P(.10f, Y - .1f, .10f), .016f, d.B.M);
                    foreach (float y in new[] { .05f, .58f }) Soft(g, P(s * (W / 2 - .10f), y, t * (D / 2 - .10f)), P(.125f, .03f, .125f), .008f, Brass);
                }
                // Bahis alanları ve yazıları.
                var line = new Color(.96f, .86f, .52f);
                float x = s * .47f;
                foreach (var (u, v) in new[] { (P(x - .30f, Y + .001f, -.28f), P(x + .30f, Y + .001f, -.28f)), (P(x + .30f, Y + .001f, -.28f), P(x + .30f, Y + .001f, .16f)), (P(x + .30f, Y + .001f, .16f), P(x - .30f, Y + .001f, .16f)), (P(x - .30f, Y + .001f, .16f), P(x - .30f, Y + .001f, -.28f)) })
                    Line(g, u, v, .006f, 0xe8d090);
                var tm = StreetKit.Sign(g, s < 0 ? "DÜŞEŞ" : "HEPYEK", P(x, Y + .002f, -.18f), .085f, line, 0);
                tm.transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
            var white = Finish(0xf4f0e4, .75f);
            foreach (var (x, z, yaw) in new[] { (-.05f, .02f, 18f), (.05f, -.03f, 52f) })
            {
                var die = Soft(g, P(x, Y + .014f, z), P(.027f, .027f, .027f), .005f, white);
                die.localEulerAngles = P(0, yaw, 0);
                foreach (var p in new[] { P(-.007f, 0, -.007f), P(.007f, 0, .007f), P(-.007f, 0, .007f), P(.007f, 0, -.007f) }) Disc(g, P(x, Y + .0277f, z) + Quaternion.Euler(0, yaw, 0) * p, .0055f, .0006f, 0x101010);
            }
            Put(g, "Hokka", Turned(new Vector2(0, 86), new Vector2(38, 86), new Vector2(40, 80), new Vector2(34, 74), new Vector2(38, 4), new Vector2(34, 0), new Vector2(0, 0)), Finish(0x3a1a10, .5f), P(.22f, Y, .22f)).localEulerAngles = P(0, 0, 0);
            Stock(g, P(0, Y, .33f));
            var seats = new[] { (P(-1.20f, 0, -.05f), 84f), (P(-.46f, 0, -.82f), 0f), (P(.46f, 0, -.82f), 0f), (P(1.20f, 0, -.05f), -84f) };
            for (int i = 0; i < 4; i++) Stool(g, d, i, seats[i].Item1, seats[i].Item2);
            var spot = Root(g, "Krupiye yeri", P(0, 0, .80f));
            spot.localRotation = Quaternion.Euler(0, 180, 0);
            d.Moving.Add(spot);
            StreetKit.Blocker(g, P(0, .45f, 0), P(W, .9f, D));
        }

        /// <summary>Kumar masasının üstünü kapatan okey tablası: ıstakalar, taşlar ve çaylar.</summary>
        internal static Transform OkeyCover(Transform parent, DecorBody body)
        {
            var g = Root(parent, "Okey tablası");
            float w = 2.0f, l = 1.36f, z = .10f;
            switch (body.Item.id) { case 36: (w, l, z) = (2.62f, 1.50f, .06f); break; case 37: (w, l, z) = (2.58f, 1.62f, .06f); break; case 38: (w, l, z) = (1.86f, 1.10f, 0); break; }
            float y = body.Item.id == 38 ? .885f : .815f;
            if (body.Item.id == 35) (w, l, z) = (2.12f, 1.86f, -.02f);
            Put(g, "Tabla", Slab2(w, l), Finish(0x5a3420, .5f), P(0, y, z));
            Put(g, "Çuha", Slab2(w - .10f, l - .10f), Finish(0x2a5c3a, .05f), P(0, y + .010f, z));
            Put(g, "Örtü", Slab2(w + .02f, l + .02f, .10f), Finish(0x4a2a18, .4f), P(0, y - .09f, z));
            var r = new System.Random(body.Item.id);
            var wood = Finish(0xb98a4c, .45f);
            var ivory = Finish(0xf0e8d4, .5f);
            int[] ink = { 0xb01c24, 0x1c3a8a, 0x1a1a1a, 0xc87a10 };
            for (int s = 0; s < 4; s++)
            {
                float reach = s % 2 == 0 ? l / 2 - .20f : w / 2 - .22f;
                var k = Group(g, "Istaka", P(0, y + .026f, z) + Quaternion.Euler(0, s * 90, 0) * P(0, 0, reach), s * 90);
                Soft(k, P(0, .012f, 0), P(.62f, .024f, .12f), .006f, wood);
                foreach (var (dz, dy) in new[] { (.028f, .024f), (-.026f, .048f) })
                {
                    Soft(k, P(0, dy, dz - .014f), P(.62f, .036f, .020f), .005f, wood);
                    for (int i = 0; i < 13; i++)
                    {
                        if (r.Next(7) == 0) continue;
                        var t = Soft(k, P(-.27f + i * .045f, dy + .028f, dz + .004f), P(.036f, .050f, .012f), .003f, ivory);
                        t.localEulerAngles = P(-16, 0, 0);
                        Box(k, P(-.27f + i * .045f, dy + .036f, dz + .0095f), P(.014f, .018f, .002f), ink[r.Next(4)]).localEulerAngles = P(-16, 0, 0);
                    }
                }
            }
            for (int i = 0; i < 22; i++) Soft(g, P(((float)r.NextDouble() - .5f) * .5f, y + .033f + i % 3 * .012f, z + ((float)r.NextDouble() - .5f) * .3f), P(.036f, .012f, .050f), .003f, ivory).localEulerAngles = P(0, r.Next(180), 0);
            for (int i = 0; i < 3; i++) CupGlass(g, P((i - 1) * w * .36f, y + .028f, z + (i % 2 == 0 ? -l * .33f : l * .33f)), .8f);
            Weld(g, 0);
            g.gameObject.SetActive(false);
            return g;
        }
        static readonly Dictionary<(int, int, int), Mesh> slabs = new();
        static Mesh Slab2(float w, float l, float h = .025f)
        {
            var key = (Mathf.RoundToInt(w * 100), Mathf.RoundToInt(l * 100), Mathf.RoundToInt(h * 1000));
            if (slabs.TryGetValue(key, out var m) && m) return m;
            const float C = .30f;
            var path = new List<Vector2>();
            for (int c = 0; c < 4; c++)
                for (int i = 0; i <= 8; i++)
                {
                    float t = (c * 90 + i * 90 / 8f) * Mathf.Deg2Rad;
                    path.Add(new Vector2((c is 0 or 3 ? 1 : -1) * (w / 2 - C) + Mathf.Cos(t) * C, (c < 2 ? 1 : -1) * (l / 2 - C) + Mathf.Sin(t) * C));
                }
            return slabs[key] = Prism(path, h, .5f);
        }

        // ---------- İmzalı fotoğraf ----------

        static readonly Material[] portraits = new Material[6];
        static void Signed(Transform g, DecorBody d, int star)
        {
            const float W = .50f, H = .64f, F = .042f;
            foreach (int s in new[] { -1, 1 })
            {
                Soft(g, P(s * (W / 2 - F / 2), 0, .018f), P(F, H, .036f), .010f, d.A.M);
                Soft(g, P(0, s * (H / 2 - F / 2), .018f), P(W - F, F, .036f), .010f, d.A.M);
            }
            Block3(g, P(0, 0, .009f), P(W - F, H - F, .012f), Finish(0xf0e9d8, .2f));
            var q = Part(g, PrimitiveType.Quad, P(0, .035f, .0165f), P(.34f, .42f, 1), 0xffffff);
            q.localRotation = Quaternion.Euler(0, 180, 0);
            star = Mathf.Clamp(star, 0, VenueStars.All.Length - 1);
            q.GetComponent<Renderer>().sharedMaterial = Portrait(star);
            var s2 = VenueStars.All[star];
            StreetKit.Sign(g, s2.Name, P(0, -.215f, .017f), .036f, new Color(.16f, .12f, .10f), 180);
            // İmza: tek kalemde atılmış kıvrım.
            var r = new System.Random(star * 17 + 3);
            var path = new List<Vector3>();
            for (int i = 0; i < 15; i++) path.Add(P(.135f - i * .0185f, -.112f + (i < 3 ? .038f : .017f) * Mathf.Sin(i * 2.3f + star) + ((float)r.NextDouble() - .5f) * .014f, .0185f));
            var ink = Finish(0xf6efdc, .3f);
            Put(g, "İmza", Tube(Smooth(6, path.ToArray()), .0021f, 5), ink);
            Put(g, "İmza", Tube(Smooth(4, P(.10f, -.146f, .0185f), P(0, -.139f, .0185f), P(-.14f, -.150f, .0185f)), .0016f, 5), ink);
        }

        // Uydurma ünlünün siyah beyaz portresi: karakterin kendisi stüdyo ışığında bir kez çekilir.
        internal static Texture Photo(int star) => Portrait(star).GetTexture("_BaseMap");

        static Material Portrait(int star)
        {
            if (portraits[star]) return portraits[star];
            var s = VenueStars.All[star];
            var tex = PortraitStudio.Shoot(s.Face, 256, 316);
            var m = new Material(Bootstrap.Current.lit) { name = "Portre " + s.Name };
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", .55f);
            return portraits[star] = m;
        }

        // ---------- Bahçe ve teras ----------

        // Ferforje masa: kıvrımlı demir ayak, mozaik tabla.
        static void Wrought(Transform g, DecorBody d)
        {
            d.Top = .752f;
            Put(g, "Tabla", Round(.46f, .022f, .5f), d.A.M, P(0, .730f, 0));
            Put(g, "Çember", ironRim = ironRim ? ironRim : Tube(Arc(P(0, .741f, 0), .465f, 0, 350, 35), .013f, 8, true), d.B.M);
            var tile = Finish(0x2a6a8a, .6f);
            for (int i = 0; i < 24; i++) { var q = Quaternion.Euler(0, i * 15, 0); Soft(g, q * P(0, .7525f, .37f), P(.05f, .003f, .05f), .001f, i % 2 == 0 ? tile : Finish(0xc89a48, .5f)).localRotation = q; }
            for (int i = 0; i < 12; i++) { var q = Quaternion.Euler(0, i * 30, 0); Soft(g, q * P(0, .7525f, .16f), P(.045f, .003f, .045f), .001f, i % 2 == 0 ? Finish(0xb8503a, .5f) : tile).localRotation = q * Quaternion.Euler(0, 45, 0); }
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90 + 45, 0);
                Put(g, "Ayak", ironLeg = ironLeg ? ironLeg : Tube(Smooth(6, P(0, .725f, .34f), P(0, .62f, .16f), P(0, .42f, .05f), P(0, .24f, .16f), P(0, .06f, .34f), P(0, .02f, .30f), P(0, .06f, .26f), P(0, .09f, .30f)), .012f, 8), d.B.M).localRotation = q;
            }
            Put(g, "Halka", Tube(Arc(P(0, .42f, 0), .055f, 0, 340, 17), .010f, 7, true), d.B.M);
            Sugar(g, .754f);
            Stop(g, .86f, .76f, .86f);
            Chairs(g, d, .47f);
        }
        static Mesh ironRim, ironLeg;

        // Şemsiyeli masa: sekiz dilimli bez, ahşap direk, saçaklı etek.
        static void Parasol(Transform g, DecorBody d)
        {
            d.Top = .762f;
            Put(g, "Tabla", Round(.47f, .030f, .8f), d.B.M, P(0, .732f, 0));
            foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 })
                Put(g, "Ayak", Tube(new[] { P(s * .24f, .73f, t * .24f), P(s * .33f, .01f, t * .33f) }, .022f, 8), d.B.M);
            Disc(g, P(0, 1.30f, 0), .042f, 2.56f, 0x8a5a30).GetComponent<Renderer>().sharedMaterial = d.B.M;
            Disc(g, P(0, .035f, 0), .42f, .07f, 0x4a4a4e);
            if (!canopy)
            {
                // Dilimlerin ortası direkten kenara gergin, kenarı hafif içe kıvrık; iki yüzü de görünür.
                const int N = 48, M = 7;
                var v = new List<Vector3>();
                var uv = new List<Vector2>();
                var tri = new List<int>();
                for (int face = 0; face < 2; face++)
                {
                    int from = v.Count;
                    for (int j = 0; j <= M; j++)
                        for (int i = 0; i <= N; i++)
                        {
                            float a = i * 2 * Mathf.PI / N, k = j / (float)M, rib = Mathf.Abs(Mathf.Sin(a * 4));
                            float rr = k * (1.32f - .045f * rib * k), y = 2.62f - .44f * k * (.72f + .28f * k) - .035f * rib * k;
                            v.Add(P(Mathf.Sin(a) * rr, y, Mathf.Cos(a) * rr));
                            uv.Add(new Vector2(a * 1.32f, rr) / .5f);
                        }
                    for (int j = 0; j < M; j++)
                        for (int i = 0; i < N; i++)
                        {
                            int p = from + j * (N + 1) + i, q = p + N + 1;
                            tri.AddRange(face == 0 ? new[] { p, q, p + 1, p + 1, q, q + 1 } : new[] { p, p + 1, q, p + 1, q + 1, q });
                        }
                }
                canopy = new Mesh { name = "Şemsiye" };
                canopy.SetVertices(v); canopy.SetUVs(0, uv); canopy.SetTriangles(tri, 0);
                canopy.RecalculateNormals(); canopy.RecalculateTangents(); canopy.RecalculateBounds();
                // Etek: aşağı sarkan dalgalı şerit.
                v.Clear(); uv.Clear(); tri.Clear();
                for (int face = 0; face < 2; face++)
                {
                    int from = v.Count;
                    for (int i = 0; i <= N * 2; i++)
                    {
                        float a = i * Mathf.PI / N, rib = Mathf.Abs(Mathf.Sin(a * 4)), rr = 1.32f - .045f * rib, y = 2.18f - .035f * rib, drop = .11f + .035f * Mathf.Abs(Mathf.Sin(a * 12));
                        var o = P(Mathf.Sin(a) * rr, y, Mathf.Cos(a) * rr);
                        v.Add(o); v.Add(o + P(0, -drop, 0));
                        uv.Add(new Vector2(a * 1.32f, 0) / .5f); uv.Add(new Vector2(a * 1.32f, drop) / .5f);
                    }
                    for (int i = 0; i < N * 2; i++) { int p = from + i * 2; tri.AddRange(face == 0 ? new[] { p, p + 1, p + 2, p + 2, p + 1, p + 3 } : new[] { p, p + 2, p + 1, p + 2, p + 3, p + 1 }); }
                }
                skirt = new Mesh { name = "Etek" };
                skirt.SetVertices(v); skirt.SetUVs(0, uv); skirt.SetTriangles(tri, 0);
                skirt.RecalculateNormals(); skirt.RecalculateBounds();
            }
            Put(g, "Şemsiye", canopy, d.A.M);
            Put(g, "Etek", skirt, Finish(0xf4ead4, .1f));
            for (int i = 0; i < 8; i++)
            {
                var q = Quaternion.Euler(0, i * 45, 0);
                Put(g, "Tel", Tube(new[] { q * P(0, 2.59f, 0), q * P(0, 2.36f, .66f), q * P(0, 2.165f, 1.31f) }, .010f, 5), d.B.M);
                Put(g, "Gergi", Tube(new[] { q * P(0, 2.05f, .02f), q * P(0, 2.36f, .62f) }, .008f, 5), d.B.M);
            }
            Ball(g, P(0, 2.66f, 0), P(.07f, .10f, .07f), 0xb98d45);
            Sugar(g, .764f, .17f);
            Stop(g, .88f, .78f, .88f);
            Chairs(g, d, .47f);
        }
        static Mesh canopy, skirt;

        // Mantar ısıtıcı: silindir gövde, alevli ızgara, geniş çelik şapka.
        static void Heater(Transform g, DecorBody d)
        {
            Put(g, "Gövde", Turned(new Vector2(0, 760), new Vector2(180, 760), new Vector2(200, 720), new Vector2(210, 60), new Vector2(250, 40), new Vector2(250, 0), new Vector2(0, 0)), d.A.M);
            Disc(g, P(0, 1.22f, 0), .06f, .94f, 0xb8bcc2).GetComponent<Renderer>().sharedMaterial = d.A.M;
            Put(g, "Başlık", Turned(new Vector2(0, 2010), new Vector2(92, 2010), new Vector2(108, 1960), new Vector2(100, 1700), new Vector2(60, 1660), new Vector2(0, 1660)), Finish(0x2a2a2c, .5f, .4f));
            for (int i = 0; i < 18; i++) { var q = Quaternion.Euler(0, i * 20, 0); Line(g, q * P(0, 1.72f, .108f), q * P(0, 1.95f, .114f), .008f, i % 2 == 0 ? 0xff7a2c : 0xffa040); }
            foreach (float y in new[] { 1.76f, 1.84f, 1.92f }) Put(g, "Kızıl halka", Tube(Arc(P(0, y, 0), .112f, 0, 345, 23), .006f, 5, true), Shapes.Paint(0xff6a24, true));
            Put(g, "Şapka", Turned(new Vector2(0, 2170), new Vector2(60, 2168), new Vector2(300, 2120), new Vector2(410, 2070), new Vector2(408, 2062), new Vector2(280, 2098), new Vector2(0, 2120)), d.A.M);
            Disc(g, P(0, .70f, .195f), .05f, .02f, 0x1c1c1e).localEulerAngles = P(90, 0, 0);
            Stop(g, .5f, 2.1f, .5f);
            d.Lamp = Lamp(g, P(0, 1.84f, 0), 2.1f, new Color(1, .52f, .24f), 4.4f);
        }

        // Yaşlı zeytin: burgulu gövde, gümüş yeşili ince yapraklar.
        static void Olive(Transform g, DecorBody d, System.Random r)
        {
            Pot(g, Vector3.zero, .29f, .46f, d.A.M);
            Put(g, "Bilezik", Tube(Arc(P(0, .40f, 0), .285f, 0, 345, 23), .018f, 7, true), d.A.M);
            var bark = Finish(0x6a5c48, .1f);
            var fork = P(.05f, 1.12f, -.02f);
            for (int i = 0; i < 3; i++)
            {
                float t = i * 120 * Mathf.Deg2Rad;
                Put(g, "Gövde", Tube(Smooth(8, P(Mathf.Cos(t) * .05f, .42f, Mathf.Sin(t) * .05f), P(Mathf.Cos(t + 1.4f) * .055f - .03f, .66f, Mathf.Sin(t + 1.4f) * .055f), P(Mathf.Cos(t + 2.8f) * .045f + .02f, .90f, Mathf.Sin(t + 2.8f) * .045f), fork + P(Mathf.Cos(t + 4) * .02f, 0, Mathf.Sin(t + 4) * .02f)), .036f, 7), bark);
            }
            int[] greens = { 0x6a7a58, 0x7f9070, 0x556648, 0x93a284 };
            for (int b = 0; b < 9; b++)
            {
                var q = Quaternion.Euler(0, b * 137.5f, 0);
                float reach = .20f + (float)r.NextDouble() * .20f, rise = .34f + (float)r.NextDouble() * .42f;
                var limb = Smooth(6, fork, fork + q * P(0, rise * .5f, reach * .45f), fork + q * P(.03f, rise, reach));
                Put(g, "Dal", Tube(limb, .010f, 5), bark);
                for (int i = 0; i < 34; i++)
                {
                    var at = limb[3 + r.Next(limb.Count - 3)] + P((float)r.NextDouble() - .5f, (float)r.NextDouble() - .4f, (float)r.NextDouble() - .5f) * .24f;
                    Leaf(g, at, r.Next(360), r.Next(-50, 60), .10f, .022f, greens[r.Next(4)], .15f);
                    if (i % 11 == 0) Ball(g, at, P(.018f, .024f, .018f), i % 2 == 0 ? 0x2a2230 : 0x6a7a34);
                }
            }
            Stop(g, .56f, 1.6f, .56f);
        }

        // Yer feneri: camlı demir kutu, içinde iri mum.
        static void GroundLantern(Transform g, DecorBody d)
        {
            var m = d.A.M;
            Soft(g, P(0, .02f, 0), P(.24f, .04f, .24f), .008f, m);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Block3(g, P(x * .10f, .20f, z * .10f), P(.016f, .34f, .016f), m);
            Soft(g, P(0, .375f, 0), P(.24f, .025f, .24f), .006f, m);
            Put(g, "Çatı", Turned(new Vector2(0, 110), new Vector2(34, 104), new Vector2(40, 84), new Vector2(128, 6), new Vector2(128, 0), new Vector2(0, 0)), m, P(0, .385f, 0));
            Put(g, "Halka", Tube(Arc(Vector3.zero, .035f, 0, 330, 15), .005f, 6, true), m, P(0, .53f, 0)).localEulerAngles = P(90, 0, 0);
            Disc(g, P(0, .115f, 0), .085f, .15f, 0xf4ead0);
            Ball(g, P(0, .215f, 0), P(.022f, .055f, .022f), 0xffc860, true);
            if (Bootstrap.Current.glass) foreach (int s in new[] { -1, 1 }) { d.Moving.Add(Block3(g, P(s * .10f, .20f, 0), P(.004f, .32f, .19f), Bootstrap.Current.glass)); d.Moving.Add(Block3(g, P(0, .20f, s * .10f), P(.19f, .32f, .004f), Bootstrap.Current.glass)); }
            Stop(g, .22f, .5f, .22f);
            d.Lamp = Lamp(g, P(0, .26f, 0), .9f, new Color(1, .70f, .36f), 3.0f);
        }
    }
}
