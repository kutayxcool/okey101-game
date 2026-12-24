using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Okey.Core.Party;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Amiral Battı: her oyuncunun önünde açılır bir kutu durur. Alt göz kendi denizi ve gemileri, dik kapak rakibin
    // denizinin radarıdır. Rakibin gemileri yalnız batınca kapakta görünür (yerleri sunucudan o zaman gelir).
    internal sealed partial class ParlorTable
    {
        const float SeaSide = .80f, SeaCell = SeaSide / 12, LidTilt = 60f, ShellTime = .8f;
        Transform seaDeck, seaLid, seaAim;
        readonly Transform[] ownShips = new Transform[5], wreckShips = new Transform[5];
        readonly Dictionary<int, Transform> pegs = new();       // 0-99 kendi denizim, 100-199 rakip
        int[] seaLayout, shownOwn, shownEnemy;
        int shownShots = -1, heldGrab;
        static Mesh pegMesh;
        static readonly Mesh[] hulls = new Mesh[5];
        static Material seaBad;

        /// <summary>Yerleştirilirken elde tutulan gemi; -1 yok.</summary>
        public int HeldShip { get; private set; } = -1;
        public bool SeaPlacing => info != null && info.stage == 0 && info.ready.Length == 2 && !info.ready[me];
        public int[] SeaLayout => seaLayout;
        /// <summary>Fare ucundaki hücre: 0-99 rakibin denizi, 100-199 kendi denizim, -1 yok.</summary>
        public int SeaHover = -1;

        static Vector3 SeaAt(int cell, float y = 0) => new((cell % 10 - 4.5f) * SeaCell, y, (4.5f - cell / 10) * SeaCell);

        // ---------- Kutu ----------

        void BuildSea()
        {
            for (int s = 0; s < 2; s++)
            {
                var box = Root(root, "Amiral kutusu", SeatPoint(s, Vector3.zero));
                box.localRotation = SeatRot(s);
                var walnut = RoomArt.Current ? RoomArt.Current.walnut : null;
                float half = SeaSide / 2, edge = .026f, mid = -.80f;
                var deck = Root(box, "Alt göz", new(0, Felt, mid));
                Block(deck, new(0, .014f, 0), new(SeaSide, .028f, SeaSide), walnut, 0x4a2a18);
                foreach (int d in new[] { -1, 1 })
                {
                    Block(deck, new(d * (half + edge / 2), .024f, 0), new(edge, .048f, SeaSide + edge * 2), walnut, 0x4a2a18);
                    Block(deck, new(0, .024f, d * (half + edge / 2)), new(SeaSide, .048f, edge), walnut, 0x4a2a18);
                    Box(deck, new(d * (half + .002f), .0485f, 0), new(.004f, .001f, SeaSide + .008f), 0xc49a45);
                    Box(deck, new(0, .0485f, d * (half + .002f)), new(SeaSide + .008f, .001f, .004f), 0xc49a45);
                    foreach (int e in new[] { -1, 1 })
                        Box(deck, new(d * (half + edge - .017f), .024f, e * (half + edge - .017f)), new(.036f, .0496f, .036f), 0xc49a45);
                }
                Quad(deck, new(0, .0286f, 0), new(SeaSide, SeaSide), Sheet("deniz"));
                // Kapak: menteşesi alt gözün arka kenarında, oyuncuya dönük.
                var lid = Root(box, "Kapak", new(0, Felt + .05f, mid + half + edge));
                lid.localRotation = Quaternion.Euler(-LidTilt, 0, 0);
                Block(lid, new(0, -.012f, half), new(SeaSide + edge * 2, .02f, SeaSide + edge * 2), walnut, 0x4a2a18);
                foreach (int d in new[] { -1, 1 })
                {
                    Block(lid, new(d * (half + edge / 2), .004f, half), new(edge, .024f, SeaSide + edge * 2), walnut, 0x4a2a18);
                    Block(lid, new(0, .004f, half + d * (half + edge / 2)), new(SeaSide, .024f, edge), walnut, 0x4a2a18);
                    Box(lid, new(d * (half + .002f), .0165f, half), new(.004f, .001f, SeaSide + .008f), 0xc49a45);
                    Box(lid, new(0, .0165f, half + d * (half + .002f)), new(SeaSide + .008f, .001f, .004f), 0xc49a45);
                    var hinge = Disc(box, new(d * half * .62f, Felt + .05f, mid + half + edge), .02f, .11f, 0xc49a45);
                    hinge.localRotation = Quaternion.Euler(0, 0, 90);
                }
                Quad(lid, new(0, .0004f, half), new(SeaSide, SeaSide), Sheet("radar"));
                Emblem(lid, half);
                if (s != me) continue;
                seaDeck = Root(deck, "Denizim", new(0, .029f, 0));
                seaLid = Root(lid, "Rakibin denizi", new(0, .001f, half));
                for (int c = 0; c < 100; c++)
                {
                    Target(seaLid, SeaAt(c), new(SeaCell, .012f, SeaCell), Spot.Point, c);
                    Target(seaDeck, SeaAt(c), new(SeaCell, .012f, SeaCell), Spot.Point, 100 + c);
                }
            }
        }

        // Kapağın sırtı: pirinç çember, çapa ve ad. Karşıdan bakan bunu görür.
        void Emblem(Transform lid, float half)
        {
            var back = Root(lid, "Sırt", new(0, -.0225f, half));
            back.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
            const int gold = 0xc49a45;
            for (int i = 0; i < 40; i++)
            {
                float a = i * Mathf.PI * 2 / 40;
                var b = Box(back, new(Mathf.Sin(a) * .15f, .05f + Mathf.Cos(a) * .15f, 0), new(.026f, .007f, .003f), gold);
                b.localRotation = Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg);
            }
            Box(back, new(0, .045f, 0), new(.014f, .17f, .003f), gold);
            Box(back, new(0, .095f, 0), new(.09f, .012f, .003f), gold);
            for (int i = -6; i <= 6; i++)
            {
                float a = i * .19f;
                var b = Box(back, new(Mathf.Sin(a) * .075f, .035f - Mathf.Cos(a) * .075f, 0), new(.02f, .013f, .003f), gold);
                b.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
            }
            var ring = Disc(back, new(0, .143f, 0), .034f, .003f, gold);
            ring.localRotation = Quaternion.Euler(90, 0, 0);
            var tm = Flat("AMİRAL BATTI", default, .06f, new Color(.85f, .69f, .34f));
            tm.transform.SetParent(back, false);
            tm.transform.localPosition = new(0, -.2f, -.002f);
            tm.transform.localRotation = Quaternion.identity;
            tm.fontStyle = FontStyle.Bold;
        }

        // ---------- Gemiler ----------

        // Boyuna yirmi dört kesitli tekne: sivri burun, dolgun gövde, düz güverte.
        static Mesh Hull(int kind)
        {
            if (hulls[kind]) return hulls[kind];
            int len = AmiralGame.Fleet[kind];
            float L = len * SeaCell * .93f, W = SeaCell * (kind == 0 ? .74f : kind == 1 ? .62f : .54f), H = kind == 0 ? .024f : .019f;
            const int cuts = 24;
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i <= cuts; i++)
            {
                float u = i / (float)cuts, x = (u - .5f) * L;
                float bow = Mathf.Clamp01((u - .66f) / .34f), stern = Mathf.Clamp01(1 - u / .14f);
                float w = W / 2 * Mathf.Max(.02f, Mathf.Pow(1 - bow * bow, kind == 0 ? .42f : .8f)) * (1 - stern * stern * .3f), lift = bow * bow * .006f;
                // Alt kenar, bel, küpeşte; ardından güverte için ayrı noktalar.
                foreach (var (a, y) in new[] { (-.62f, 0f), (-.98f, H * .5f), (-1f, H + lift), (-1f, H + lift), (1f, H + lift), (1f, H + lift), (.98f, H * .5f), (.62f, 0f) })
                    v.Add(new Vector3(x, y, a * w));
            }
            for (int i = 0; i < cuts; i++)
                foreach (int k in new[] { 0, 1, 3, 5, 6 })
                {
                    int a = i * 8 + k, b = a + 1, c = a + 8, d = c + 1;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            // Kıç aynası
            int s = v.Count;
            foreach (int k in new[] { 0, 1, 2, 5, 6, 7 }) v.Add(v[k]);
            t.AddRange(new[] { s, s + 1, s + 5, s + 1, s + 4, s + 5, s + 1, s + 2, s + 4, s + 2, s + 3, s + 4 });
            var m = new Mesh { name = "Tekne " + kind, vertices = v.ToArray(), triangles = t.ToArray() };
            m.RecalculateNormals();
            // Üçgenler dışa baksın.
            if (m.normals[3].y < 0) { t.Reverse(); m.triangles = t.ToArray(); m.RecalculateNormals(); }
            m.RecalculateBounds();
            return hulls[kind] = m;
        }

        // Gemi ilk hücresinin ortasından +X yönüne uzanır.
        static Transform NewShip(Transform parent, int kind)
        {
            const int grey = 0x7d8b93, deck = 0x9aa5a8, dark = 0x3d474d, brass = 0xc49a45;
            var ship = Root(parent, "Gemi " + kind);
            int len = AmiralGame.Fleet[kind];
            var g = Root(ship, "Gövde", new((len - 1) * SeaCell / 2, 0, 0));
            float H = kind == 0 ? .024f : .019f;
            if (kind != 4) Vessel(g, "Tekne", Hull(kind), Gloss(kind == 0 ? 0x66747c : grey, .4f));

            void Tower(float x, float z, float w, float h, float d, int c = grey) => Box(g, new(x, H + h / 2, z), new(w, h, d), c);
            void Funnel(float x, float r, float h, float lean = 0)
            {
                var f = Disc(g, new(x, H + h / 2, 0), r, h, grey);
                f.localRotation = Quaternion.Euler(0, 0, lean);
                Disc(f, new(0, .92f, 0), 1.06f, .22f, dark);
            }
            void Turret(float x, float r, int barrels, float face)
            {
                Disc(g, new(x, H + .004f, 0), r * 2.1f, .008f, dark);
                Box(g, new(x, H + .0125f, 0), new(r * 1.7f, .010f, r * 1.7f), grey);
                for (int i = 0; i < barrels; i++)
                {
                    var b = Disc(g, new(x + face * r * 1.7f, H + .014f, (i - (barrels - 1) * .5f) * r * .55f), .0034f, r * 2.4f, dark);
                    b.localRotation = Quaternion.Euler(0, 0, 90 - face * 6);
                }
            }
            void Mast(float x, float h) { Disc(g, new(x, H + h / 2, 0), .0026f, h, dark); Box(g, new(x, H + h * .82f, 0), new(.002f, .002f, .024f), dark); }

            switch (kind)
            {
                case 0: // uçak gemisi: düz pist, sağda köprü, güvertede uçaklar
                    Box(g, new(-.004f, H + .0015f, 0), new(len * SeaCell * .80f, .003f, SeaCell * .70f), 0x343c41);
                    for (int i = 0; i < 9; i++) Box(g, new((i - 4) * .029f, H + .0034f, .004f), new(.015f, .0008f, .0022f), 0xe9ecec);
                    foreach (int d in new[] { -1, 1 }) Box(g, new(-.004f, H + .0034f, d * SeaCell * .31f), new(len * SeaCell * .78f, .0008f, .0014f), 0xe9ecec);
                    Tower(.03f, -SeaCell * .27f, .052f, .018f, .013f); Tower(.034f, -SeaCell * .27f, .030f, .030f, .011f, deck); Mast(.03f, .05f);
                    foreach (var (x, z) in new[] { (-.105f, .010f), (-.075f, .012f), (-.045f, .010f), (.085f, -.006f) })
                    {
                        Box(g, new(x, H + .006f, z), new(.021f, .0038f, .0042f), 0xb9c4c8);
                        Box(g, new(x + .001f, H + .0066f, z), new(.0062f, .0018f, .024f), 0xb9c4c8);
                        Box(g, new(x - .009f, H + .008f, z), new(.0036f, .005f, .0088f), 0x7f8c92);
                    }
                    break;
                case 1: // zırhlı: üç ağır taret, kule, iki baca
                    Turret(.074f, .0115f, 3, 1); Turret(.047f, .0115f, 3, 1); Turret(-.082f, .0115f, 3, -1);
                    Tower(.012f, 0, .030f, .024f, .024f); Tower(.014f, 0, .019f, .040f, .016f, deck); Tower(.018f, 0, .011f, .047f, .022f, dark);
                    Funnel(-.016f, .014f, .032f, 4); Funnel(-.038f, .013f, .027f, 4); Mast(-.002f, .068f); Tower(-.056f, 0, .018f, .014f, .018f);
                    break;
                case 2: // kruvazör
                    Turret(.056f, .0092f, 2, 1); Turret(-.062f, .0092f, 2, -1);
                    Tower(.020f, 0, .024f, .020f, .020f); Tower(.022f, 0, .015f, .032f, .013f, deck);
                    Funnel(-.004f, .012f, .029f, 6); Funnel(-.026f, .012f, .026f, 6); Mast(.008f, .054f); Tower(-.042f, 0, .014f, .010f, .016f);
                    break;
                case 3: // muhrip
                    Turret(.058f, .0072f, 1, 1); Turret(-.066f, .0072f, 1, -1); Turret(.040f, .0072f, 1, 1);
                    Tower(.018f, 0, .018f, .017f, .016f); Tower(.019f, 0, .012f, .026f, .012f, deck); Funnel(-.008f, .010f, .025f, 12);
                    Mast(.010f, .046f);
                    foreach (int d in new[] { -1, 0, 1 }) Disc(g, new(-.034f, H + .006f, d * .0052f), .0046f, .026f, dark).localRotation = Quaternion.Euler(0, 0, 90);
                    break;
                default: // denizaltı: yuvarlak gövde, kule, periskop
                {
                    float r = SeaCell * .22f, l = len * SeaCell * .88f;
                    var tube = Part(g, PrimitiveType.Capsule, new(0, .010f, 0), new(r * 2, l / 2, r * 2), 0x46535a);
                    tube.localRotation = Quaternion.Euler(0, 0, 90);
                    tube.GetComponent<Renderer>().sharedMaterial = Gloss(0x46535a, .5f);
                    Box(g, new(-.002f, .0245f, 0), new(l * .74f, .003f, r * .8f), dark);
                    Box(g, new(.010f, .034f, 0), new(.026f, .020f, .0095f), 0x46535a);
                    Disc(g, new(.012f, .052f, 0), .0026f, .02f, brass);
                    Disc(g, new(.006f, .049f, 0), .0022f, .014f, dark);
                    foreach (int d in new[] { -1, 1 }) Box(g, new(-l * .45f, .010f, d * r), new(.014f, .003f, .018f), dark);
                    Box(g, new(-l * .46f, .018f, 0), new(.012f, .018f, .003f), dark);
                    break;
                }
            }
            foreach (var c in g.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            return ship;
        }

        static void PutShip(Transform ship, int spot, float y = 0)
        {
            ship.localPosition = SeaAt(spot / 2, y);
            ship.localRotation = Quaternion.Euler(0, spot % 2 == 1 ? 90 : 0, 0);
        }

        static void Tint(Transform ship, Material m) { foreach (var r in ship.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m; }

        Transform Peg(Transform parent, int cell, bool hit, float y)
        {
            if (!pegMesh) pegMesh = Lathe(new(0, 0), new(5.2f, 0), new(4.4f, 10), new(7, 13), new(12, 17), new(14, 23), new(12, 29.5f), new(7.5f, 33.5f), new(0, 35));
            var p = Vessel(parent, hit ? "İsabet" : "Karavana", pegMesh, Gloss(hit ? 0xe0301f : 0xf1f0ea, .7f)).transform;
            p.localPosition = SeaAt(cell, y);
            return p;
        }

        // ---------- Yerleştirme ----------

        public int ShipAt(int cell) => seaLayout == null ? -1 : System.Array.FindIndex(seaLayout.Select((spot, k) => AmiralGame.CellsOf(k, spot).Contains(cell)).ToArray(), x => x);

        static int Clamped(int ship, int first, int down)
        {
            int end = AmiralGame.Fleet[ship] - 1, x = first % 10, y = first / 10;
            if (down == 1) y = Mathf.Min(y, 9 - end); else x = Mathf.Min(x, 9 - end);
            return (y * 10 + x) * 2 + down;
        }

        // Tutulan geminin, imlecin altındaki hücreye göre yeri.
        int HeldSpot(int cell)
        {
            int down = seaLayout[HeldShip] % 2, x = cell % 10, y = cell / 10;
            if (down == 1) y = Mathf.Max(0, y - heldGrab); else x = Mathf.Max(0, x - heldGrab);
            return Clamped(HeldShip, y * 10 + x, down);
        }

        public bool SeaClick(int cell)
        {
            if (!SeaPlacing || seaLayout == null) return false;
            if (HeldShip < 0)
            {
                int ship = ShipAt(cell);
                if (ship < 0) return false;
                HeldShip = ship;
                heldGrab = AmiralGame.CellsOf(ship, seaLayout[ship]).ToList().IndexOf(cell);
                Knock(.4f, 1.3f);
                PoseLayout();
                return true;
            }
            var next = (int[])seaLayout.Clone();
            next[HeldShip] = HeldSpot(cell);
            if (!AmiralGame.Valid(next)) { app.Toast("Gemiler birbirine değemez, arada bir kare boşluk kalmalı."); return false; }
            seaLayout = next;
            HeldShip = -1;
            Knock(.7f, 1f);
            PoseLayout();
            return true;
        }

        /// <summary>Tutulan ya da imlecin altındaki gemiyi çevirir.</summary>
        public void SeaTurn(int cell)
        {
            if (!SeaPlacing || seaLayout == null) return;
            int ship = HeldShip >= 0 ? HeldShip : cell >= 0 ? ShipAt(cell) : -1;
            if (ship < 0) { app.Toast("Çevirmek için bir geminin üstüne gel."); return; }
            var next = (int[])seaLayout.Clone();
            next[ship] = Clamped(ship, seaLayout[ship] / 2, 1 - seaLayout[ship] % 2);
            if (HeldShip < 0 && !AmiralGame.Valid(next)) { app.Toast("Burada çevrilemez, önce gemiyi boş bir yere al."); return; }
            seaLayout = next;
            Pat(.5f, 1.2f);
            PoseLayout();
        }

        public void SeaShuffle()
        {
            if (!SeaPlacing) return;
            seaLayout = AmiralGame.Shuffle(new System.Random());
            HeldShip = -1;
            Play(CardTable.SweepClip, .5f, 1.1f);
            PoseLayout();
        }

        void PoseLayout()
        {
            for (int k = 0; k < 5; k++)
                if (ownShips[k] && k != HeldShip) { Stop(ownShips[k]); PutShip(ownShips[k], seaLayout[k]); }
        }

        // ---------- Akış ----------

        void RefreshSea()
        {
            if (!seaDeck || info.fleet.Length < 5 || info.board.Length < 100) return;
            bool fresh = seaLayout == null || info.throwSeq < shownShots || info.stage == 0 && shownOwn != null;
            if (fresh)
            {
                foreach (var p in pegs.Values) if (p) Object.Destroy(p.gameObject);
                pegs.Clear();
                for (int k = 0; k < 5; k++)
                {
                    if (ownShips[k]) Object.Destroy(ownShips[k].gameObject);
                    if (wreckShips[k]) Object.Destroy(wreckShips[k].gameObject);
                    wreckShips[k] = null;
                    ownShips[k] = NewShip(seaDeck, k);
                }
                if (info.stage == 0 && shownOwn != null || seaLayout == null || info.throwSeq < shownShots) seaLayout = (int[])info.fleet.Clone();
                HeldShip = -1;
                shownOwn = shownEnemy = null;
                shownShots = info.throwSeq;
                PoseLayout();
            }
            if (!SeaPlacing)
            {
                if (!seaLayout.SequenceEqual(info.fleet)) { seaLayout = (int[])info.fleet.Clone(); HeldShip = -1; PoseLayout(); }
                if (HeldShip >= 0) { HeldShip = -1; PoseLayout(); }
            }
            if (info.stage == 0) return;
            // Yeni atış: gülle uçar, sonuç düştüğü anda işaretlenir.
            bool shot = info.throwSeq > shownShots && shownOwn != null && info.lastTo >= 0;
            float wait = shot ? ShellTime : 0;
            if (shot) Shell(info.roller == me, info.lastTo, info.roller == me ? info.enemy[info.lastTo] : info.board[info.lastTo]);
            Reveal(seaDeck, info.board, shownOwn, 0, wait);
            Reveal(seaLid, info.enemy, shownEnemy, 100, wait);
            shownOwn = (int[])info.board.Clone();
            shownEnemy = (int[])info.enemy.Clone();
            shownShots = info.throwSeq;
            for (int k = 0; k < 5; k++)
            {
                int ship = k;
                // Batan kendi gemim yana yatar.
                bool down = AmiralGame.CellsOf(k, info.fleet[k]).All(c => info.board[c] == 3);
                if (down && ownShips[k] && ownShips[k].name[0] != 'B')
                {
                    ownShips[k].name = "Batık " + k;
                    var body = ownShips[k].GetChild(0);
                    Run(body, wait + .3f, 1.4f, t => { body.localRotation = Quaternion.Euler(26 * t, 0, 0); body.localPosition = new Vector3(body.localPosition.x, -.011f * t, 0); });
                }
                if (info.wrecks.Length < 5 || info.wrecks[k] < 0 || wreckShips[k]) continue;
                bool sunk = info.enemy[info.wrecks[k] / 2] == 3;
                var w = wreckShips[k] = NewShip(seaLid, k);
                PutShip(w, info.wrecks[k], .001f);
                // Batırdığım gemi kızıl, maç bitince açılan sağlam gemi soluk yeşil.
                Tint(w, Gloss(sunk ? 0x9e2a22 : 0x3f8f74, .35f));
                w.localScale = Vector3.zero;
                Run(w, wait + .25f, .5f, t => w.localScale = Vector3.one * Mathf.SmoothStep(0, 1, t));
            }
        }

        void Reveal(Transform sea, int[] now, int[] was, int key, float wait)
        {
            for (int c = 0; c < 100; c++)
            {
                if (now[c] == 0 || pegs.ContainsKey(key + c)) continue;
                int cell = c;
                bool hit = now[c] >= 2, first = was == null, aimed = c == info.lastTo;
                var p = pegs[key + c] = Peg(sea, c, hit, key == 0 && hit ? .014f : 0);
                if (first) continue;
                p.localScale = Vector3.zero;
                // Batan geminin çevresindeki boş kareler sırayla açılır.
                Run(p, wait + (aimed ? 0 : .35f + .02f * (cell % 7)), .18f, t => p.localScale = Vector3.one * t);
            }
        }

        void Shell(bool mine, int cell, int result)
        {
            var sea = mine ? seaLid : seaDeck;
            var from = mine ? SeatPoint(me, new(-.55f, Felt + .10f, -1.12f)) : SeatPoint(1 - me, new(.35f, Felt + .5f, -.75f));
            var to = root.InverseTransformPoint(sea.TransformPoint(SeaAt(cell, .01f)));
            var up = root.InverseTransformDirection(sea.up);
            var b = Ball(root, from, Vector3.one * .024f, 0x15191c);
            b.GetComponent<Renderer>().sharedMaterial = Gloss(0x15191c, .7f);
            Sound("top", .8f, mine ? 1 : .86f);
            Burst(root, from, 0xffb03a, 9, .7f, .016f, .25f, 0, true);
            float puff = 0;
            Run(b, 0, ShellTime, t =>
            {
                b.localPosition = Vector3.Lerp(from, to, t) + Vector3.up * (.42f * 4 * t * (1 - t));
                if (t < puff) return;
                puff += .09f;
                Burst(root, b.localPosition, 0x9a9a96, 1, .05f, .02f, .5f, -.2f, false);
            }, () =>
            {
                Object.Destroy(b.gameObject);
                if (result == 1)
                {
                    Burst(root, to, 0xd9f1fa, 22, .55f, .013f, .55f, 2.2f, false);
                    Sound("su", .8f);
                    return;
                }
                bool sunk = result == 3;
                Burst(root, to + up * .01f, 0xff8a1e, sunk ? 46 : 24, sunk ? 1.1f : .8f, .02f, sunk ? .8f : .5f, .8f, true);
                Burst(root, to + up * .02f, 0x2c2a29, sunk ? 26 : 12, .35f, .04f, sunk ? 1.7f : 1.1f, -.35f, false);
                Sound("isabet", .9f);
                if (sunk) Run(root, .16f, .1f, null, () => Sound("batis", .9f));
            });
        }

        // İmlecin altındaki kare: atışta kırmızı nişan, yerleştirmede tutulan geminin yeri.
        void TickSea()
        {
            if (!seaLid) return;
            if (HeldShip >= 0 && ownShips[HeldShip])
            {
                int cell = SeaHover >= 100 ? SeaHover - 100 : -1;
                if (cell >= 0)
                {
                    int spot = HeldSpot(cell);
                    var next = (int[])seaLayout.Clone();
                    next[HeldShip] = spot;
                    PutShip(ownShips[HeldShip], spot, .032f + .004f * Mathf.Sin(Time.time * 5));
                    ShowSpot(spot, AmiralGame.Valid(next));
                }
            }
            else ShowSpot(-1, true);
            bool aim = info != null && info.stage == 1 && info.turnSeat == me && SeaHover >= 0 && SeaHover < 100 && info.enemy.Length == 100 && info.enemy[SeaHover] == 0;
            if (!seaAim)
            {
                if (!aim) return;
                seaAim = Root(seaLid, "Nişan");
                foreach (int d in new[] { -1, 1 })
                {
                    Box(seaAim, new(d * SeaCell * .47f, .002f, 0), new(.004f, .002f, SeaCell * .98f), 0xff4632, true);
                    Box(seaAim, new(0, .002f, d * SeaCell * .47f), new(SeaCell * .98f, .002f, .004f), 0xff4632, true);
                }
                Box(seaAim, new(0, .002f, 0), new(SeaCell * .5f, .002f, .0026f), 0xff4632, true);
                Box(seaAim, new(0, .002f, 0), new(.0026f, .002f, SeaCell * .5f), 0xff4632, true);
            }
            seaAim.gameObject.SetActive(aim);
            if (aim) { seaAim.localPosition = SeaAt(SeaHover); seaAim.localScale = new Vector3(1, 1, 1) * (1 + .05f * Mathf.Sin(Time.time * 8)); }
        }

        Transform spotMark;
        int spotShown = -1;
        void ShowSpot(int spot, bool ok)
        {
            int key = spot < 0 ? -1 : spot * 2 + (ok ? 1 : 0);
            if (key == spotShown) return;
            spotShown = key;
            if (spotMark) Object.Destroy(spotMark.gameObject);
            if (spot < 0) return;
            spotMark = Root(seaDeck, "Yer");
            foreach (int c in AmiralGame.CellsOf(HeldShip, spot))
                Box(spotMark, SeaAt(c, .0012f), new(SeaCell * .9f, .0012f, SeaCell * .9f), ok ? 0x49c878 : 0xe0523a, true);
        }
    }
}
