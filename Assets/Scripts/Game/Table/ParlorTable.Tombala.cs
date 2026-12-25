using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Okey.Core.Party;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Tombala: ortada doksan gözlü tahta ve torba, herkesin önünde on beş sayılı kartı.
    // Çekilen kütük önce göz hizasına gelir, sonra tahtadaki kendi sayısının üstüne konur.
    internal sealed partial class ParlorTable
    {
        const float TrayCell = .066f, ColW = .064f, RowH = .073f, TokenR = .0285f, TokenH = .021f;
        static Mesh tokenBody, glassRing, purse;
        static readonly Mesh[] tokenTop = new Mesh[TombalaGame.Numbers + 1];

        Transform tray, bagMouth;
        readonly Transform[] tombalaCards = new Transform[8];
        readonly Dictionary<int, Transform> rings = new();        // koltuk * 27 + göz
        readonly HashSet<int> rowsLit = new();                    // koltuk * 3 + satır
        int[] shownCards;
        int shownDrawn;
        /// <summary>Son çekilen taş; daha çekilmediyse 0.</summary>
        public int LastDrawn => info != null && info.drawn.Length > 0 ? info.drawn[^1] : 0;

        // Dokudaki göz: 1-90 sayılı, 91 ve sonrası boş göz (Tools/Masa/dokular.py ile aynı sıra).
        static void AtlasQuad(List<Vector3> v, List<Vector2> uv, List<int> t, int cell, Vector3 at, Vector2 size, float inset = 0)
        {
            int k = v.Count, col = (cell - 1) % 10, row = (cell - 1) / 10;
            float x = size.x / 2, z = size.y / 2, a = .1f * inset;
            v.AddRange(new[] { at + new Vector3(-x, 0, -z), at + new Vector3(-x, 0, z), at + new Vector3(x, 0, z), at + new Vector3(x, 0, -z) });
            float u0 = col * .1f + a, u1 = (col + 1) * .1f - a, v1 = 1 - row * .1f - a, v0 = 1 - (row + 1) * .1f + a;
            uv.AddRange(new[] { new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0) });
            t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        }

        static Mesh MeshOf(string name, List<Vector3> v, List<Vector2> uv, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        // Kütük: damarlı gövde ve sayının yazdığı üst yüz, tek dokudan.
        static Mesh TokenTop(int number)
        {
            if (tokenTop[number]) return tokenTop[number];
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            const int sides = 24;
            var mid = new Vector2(((number - 1) % 10 + .5f) * .1f, 1 - ((number - 1) / 10 + .5f) * .1f);
            void Ring(float r, float y, System.Func<int, Vector2> map)
            {
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides;
                    v.Add(new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r));
                    uv.Add(map(i));
                }
            }
            Vector2 Top(int i, float r) => mid + new Vector2(Mathf.Sin(i * Mathf.PI * 2 / sides), Mathf.Cos(i * Mathf.PI * 2 / sides)) * r;
            // Yan yüz, dokunun en alt sırasındaki tahta damarından.
            Ring(TokenR * .94f, 0, i => new Vector2(i / (float)sides, .006f));
            Ring(TokenR, TokenH * .2f, i => new Vector2(i / (float)sides, .02f));
            Ring(TokenR, TokenH * .86f, i => new Vector2(i / (float)sides, .09f));
            Ring(TokenR, TokenH * .86f, i => Top(i, .0485f));
            Ring(TokenR * .93f, TokenH, i => Top(i, .0455f));
            int step = sides + 1;
            foreach (int ring in new[] { 0, 1, 3 })
                for (int i = 0; i < sides; i++)
                {
                    int a = ring * step + i, b = a + step;
                    t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            int c = v.Count;
            v.Add(new Vector3(0, TokenH, 0));
            uv.Add(mid);
            int last = 4 * step;
            // Üst yüz ayrı noktalarla: kenardaki yumuşak geçiş yazıyı gölgelemesin.
            for (int i = 0; i <= sides; i++) { v.Add(v[last + i]); uv.Add(uv[last + i]); }
            for (int i = 0; i < sides; i++) t.AddRange(new[] { c, c + 1 + i, c + 2 + i });
            return tokenTop[number] = MeshOf("Kütük " + number, v, uv, t);
        }

        void BuildTombala()
        {
            tray = Root(root, "Tombala tahtası", new(0, Felt, 0));
            tray.localRotation = Face;
            float side = TrayCell * 10;
            var walnut = RoomArt.Current ? RoomArt.Current.walnut : null;
            Block(tray, new(0, .006f, 0), new(side, .012f, side), walnut, 0x5a3420);
            foreach (int s in new[] { -1, 1 })
            {
                Block(tray, new(s * (side / 2 + .012f), .011f, 0), new(.024f, .022f, side + .048f), walnut, 0x5a3420);
                Block(tray, new(0, .011f, s * (side / 2 + .012f)), new(side, .022f, .024f), walnut, 0x5a3420);
                Box(tray, new(s * (side / 2 + .002f), .0225f, 0), new(.003f, .001f, side + .006f), 0xc49a45);
                Box(tray, new(0, .0225f, s * (side / 2 + .002f)), new(side + .006f, .001f, .003f), 0xc49a45);
            }
            Quad(tray, new(0, .0126f, 0), new(side, side), Sheet("tombala_kart"));

            // Kadife torba, tahtanın solunda.
            if (!purse)
                purse = Lathe(new(0, 0), new(70, 0), new(92, 14), new(100, 40), new(94, 72), new(74, 104), new(50, 124), new(42, 134), new(43, 140), new(52, 150), new(64, 166),
                    new(60, 167), new(46, 152), new(37, 140), new(36, 130), new(30, 110));
            var bag = Vessel(root, "Torba", purse, Gloss(0x7a1420, .16f)).transform;
            bag.localPosition = Face * new Vector3(-.655f, 0, .02f) + Vector3.up * Felt;
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2 / 14;
                Ball(bag, new(Mathf.Sin(a) * .044f, .137f, Mathf.Cos(a) * .044f), new(.017f, .013f, .017f), 0xd9b45a);
            }
            foreach (int s in new[] { -1, 1 }) Ball(bag, new(.03f * s, .118f, -.06f), Vector3.one * .02f, 0xd9b45a);
            bagMouth = Root(bag, "Ağız", new(0, .15f, 0));
        }

        (Vector3 pos, Quaternion rot, float size) TombalaPose(int s)
        {
            bool mine = s == me;
            float size = mine ? 1f : .74f, tilt = mine ? 20f : 10f;
            float half = RowH * 1.5f * size + .012f;
            var local = new Vector3(0, Felt + .006f + Mathf.Sin(tilt * Mathf.Deg2Rad) * half, mine ? -.80f : -.76f);
            return (SeatPoint(s, local), SeatRot(s) * Quaternion.Euler(-tilt, 0, 0), size);
        }

        static Vector3 CardCell(int cell) => new((cell % 9 - 4) * ColW, .0046f, (1 - cell / 9) * RowH);

        void BuildCard(int s)
        {
            if (tombalaCards[s]) Object.Destroy(tombalaCards[s].gameObject);
            var (pos, rot, size) = TombalaPose(s);
            var card = tombalaCards[s] = Root(root, "Tombala kartı", pos);
            card.localRotation = rot;
            card.localScale = Vector3.one * size;
            float w = ColW * 9, h = RowH * 3;
            Box(card, new(0, 0, 0), new(w + .026f, .008f, h + .026f), SeatPaint[s % 6]).GetComponent<Renderer>().sharedMaterial = Gloss(SeatPaint[s % 6], .4f);
            Box(card, new(0, .0008f, 0), new(w + .008f, .0072f, h + .008f), 0xf3e6c8);
            // Arka ayak
            Box(card, new(0, -.022f, h / 2 - .006f), new(w * .7f, .038f, .008f), 0x5a3420);
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (int i = 0; i < 27; i++)
            {
                int number = info.card[s * 27 + i];
                AtlasQuad(v, uv, t, number > 0 ? number : 91 + s % 6, CardCell(i), new(ColW, RowH), .02f);
                if (s == me && number > 0) Target(card, CardCell(i), new(ColW, .014f, RowH), Spot.Point, i);
            }
            Vessel(card, "Sayılar", MeshOf("Tombala kartı", v, uv, t), Sheet("tombala_kart"));
        }

        void RefreshTombala()
        {
            if (info.card.Length < n * 27) return;
            bool fresh = shownCards == null || !shownCards.SequenceEqual(info.card);
            if (fresh)
            {
                shownCards = (int[])info.card.Clone();
                foreach (var r in rings.Values) if (r) Object.Destroy(r.gameObject);
                rings.Clear();
                rowsLit.Clear();
                foreach (Transform t in tray) if (t.name == "Kütük") Object.Destroy(t.gameObject);
                for (int s = 0; s < n; s++)
                {
                    if (tombalaCards[s]) Object.Destroy(tombalaCards[s].gameObject);
                    if (Enumerable.Range(0, 27).Any(i => info.card[s * 27 + i] > 0)) BuildCard(s);
                }
                shownDrawn = 0;
            }
            // Yeni taşlar: yalnız sonuncusu göz önüne gelir, gerisi yerine konur.
            for (; shownDrawn < info.drawn.Length; shownDrawn++) DrawToken(info.drawn[shownDrawn], shownDrawn == info.drawn.Length - 1 && !(fresh && info.drawn.Length > 1));
            for (int k = 0; k < info.marks.Length; k++)
                if (info.marks[k] != 0 && !rings.ContainsKey(k)) PlaceRing(k / 27, k % 27, fresh);
            for (int s = 0; s < n; s++)
                for (int r = 0; r < 3; r++)
                    if (tombalaCards[s] && !rowsLit.Contains(s * 3 + r) && Enumerable.Range(0, 9).All(c => info.card[s * 27 + r * 9 + c] == 0 || info.marks[s * 27 + r * 9 + c] != 0))
                    {
                        rowsLit.Add(s * 3 + r);
                        // Dolan satırın altına ve üstüne ince altın şerit.
                        foreach (int e in new[] { -1, 1 })
                            Box(tombalaCards[s], CardCell(r * 9 + 4) + new Vector3(0, .0006f, e * (RowH / 2 - .0025f)), new(ColW * 9, .0016f, .005f), 0xffcf4a, true);
                    }
        }

        Vector3 TrayCellAt(int number) => new(((number - 1) % 10 - 4.5f) * TrayCell, .0128f, (4.5f - (number - 1) / 10) * TrayCell);

        void DrawToken(int number, bool show)
        {
            var t = Vessel(tray, "Kütük", TokenTop(number), Sheet("tombala_kutuk")).transform;
            var rest = TrayCellAt(number);
            t.localPosition = rest;
            if (!show) return;
            var from = tray.InverseTransformPoint(bagMouth.position);
            t.localPosition = from;
            Sound("torba", .55f);
            // Torbadan çıkar, oyuncunun gözünün önünde durur, sonra yerine iner.
            Run(t, 0, 2.5f, u =>
            {
                var cam = app.MainCamera ? app.MainCamera.transform : null;
                if (!cam) return;
                float sec = u * 2.5f, near = Mathf.SmoothStep(0, 1, sec / .55f), away = Mathf.SmoothStep(0, 1, (sec - 1.9f) / .6f);
                var face = tray.InverseTransformPoint(cam.position + cam.forward * .86f + cam.up * .20f);
                var look = Quaternion.Inverse(tray.rotation) * Quaternion.LookRotation(cam.up, -cam.forward);
                var pos = Vector3.Lerp(from, face, near) + Vector3.up * (.12f * Mathf.Sin(near * Mathf.PI));
                t.localPosition = Vector3.Lerp(pos, rest, away);
                t.localRotation = Quaternion.Slerp(Quaternion.Slerp(Quaternion.Euler(0, 200, 40), look, near), Quaternion.identity, away);
                t.localScale = Vector3.one * Mathf.Lerp(Mathf.Lerp(.9f, 2.1f, near), 1, away);
            }, () => Knock(.55f, 1.2f));
        }

        void PlaceRing(int s, int cell, bool still)
        {
            if (!tombalaCards[s]) return;
            if (!glassRing) glassRing = Lathe(new(17, 0), new(27, 0), new(29, 3), new(27.5f, 6), new(23, 7.5f), new(18.5f, 6), new(17, 3), new(17, 0));
            var r = Vessel(tombalaCards[s], "Halka", glassRing, Gloss(s == me ? 0xe8412f : SeatPaint[s % 6], .8f)).transform;
            rings[s * 27 + cell] = r;
            var at = CardCell(cell) + Vector3.up * .0006f;
            r.localPosition = at;
            if (still) return;
            r.localPosition = at + Vector3.up * .12f;
            Run(r, 0, .22f, t => r.localPosition = at + Vector3.up * (.12f * (1 - t * t)), () => { if (s == me) Knock(.5f, 1.45f); });
        }

        // Çinko ve tombala: kartın üstünden altın kıvılcım yükselir.
        void RowWon(int seat, bool all)
        {
            if ((uint)seat >= tombalaCards.Length || !tombalaCards[seat]) return;
            Burst(root, tombalaCards[seat].localPosition + Vector3.up * .05f, 0xffd35a, all ? 60 : 26, all ? 1.5f : 1.05f, .013f, all ? 1.5f : 1f, 1.6f, true);
            Knock(.9f, .75f);
        }
    }
}
