using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    /// <summary>
    /// Evin mutfağından büyük üç üretim yeri: depodaki kafes, Fener Yolu'ndaki Eski Şekerci ve Depo 1'deki imalathane. Alınana dek kapalı durur,
    /// önündeki levhadan satın alınır. Kurallar CareerState.Works.cs'tedir.
    /// </summary>
    internal static partial class CraftPlaces
    {
        const float Mid = (RichCity.SweetFrom + RichCity.SweetTo) / 2, Edge = RichCity.East - 5.5f;
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        internal static readonly CraftSpot[] All = new CraftSpot[4];

        /// <summary>Yerin kendi çerçevesindeki nokta, evin ekseninde.</summary>
        internal static Vector3 There(CraftPlace p, float x, float y, float z) => p == CraftPlace.Sweet ? new(Edge + z, Apartman.StreetY + y, Mid - x) : CityDepots.There(x, y, z);
        internal static bool Indoors(Vector3 at)
        {
            float x = Mid - at.z, z = at.x - Edge;
            if (Mathf.Abs(x) < 9.8f && z < -1 && z > -13 && at.y < Apartman.StreetY + 6) return true;
            var d = at - CityDepots.There(0, 0, 0);
            return d.x is > -32 and < -15 && d.z is > 6 and < 17.6f && at.y < Apartman.StreetY + 7;
        }

        internal static void Build(Transform root, Transform statik, Transform lamps, CareerRunner runner)
        {
            Vector3 shop = P(Edge - StreetBuilder.Offset.x, 0, Mid), depot = P(RichCity.DepotX - StreetBuilder.Offset.x, 0, RichCity.DepotZ);
            Transform Live(string name, Vector3 at, float yaw, out Transform lit)
            {
                var g = Group(root, name, at, yaw);
                lit = Group(g, "İç ışıklar", default);
                return g;
            }
            // Kafes.
            var live = Live("Kafes canlı", depot, 0, out var lit);
            Cage(Group(statik, "Kafes ocağı", depot), lit, new System.Random(211));
            var spot = Begin(live, lit, CraftPlace.Cage, P(10.3f, 1, 16), runner);
            spot.Stove("Kafes ocağı", P(10.3f, 1.05f, 16.6f), P(2.5f, .6f, .8f));
            spot.Shelf(P(9.2f, .9f, 15.95f), P(.6f, 1.8f, .8f), .30f, Grid(2, 3, i => P(9.12f, .19f + i / 2 * .33f, 15.78f + i % 2 * .33f)));
            spot.Board(P(9.3f, 1.55f, 15.33f), 0, .74f);
            // Eski Şekerci.
            live = Live("Eski Şekerci canlı", shop, 90, out lit);
            Sweet(Group(statik, "Eski Şekerci", shop, 90), Group(lamps, "Şekerci ışıkları", shop, 90), lit, new System.Random(223));
            spot = Begin(live, lit, CraftPlace.Sweet, P(-3.2f, 1, -6), runner);
            spot.Stove("Tuğla ocak", P(-3.8f, 1.15f, -11.45f), P(6.4f, .9f, .9f));
            spot.Shelf(P(2.7f, 1.25f, -8.7f), P(.7f, 2.4f, 4.7f), .42f, Grid(9, 4, i => P(2.68f, new[] { .35f, .90f, 1.45f, 2.0f }[i / 9] + .19f, -6.7f - i % 9 * .5f)));
            spot.Glass(live, P(-3.2f, .12f, -1.3f), 0x5f8f6a);
            spot.Board(P(-1.0f, .12f, -.5f), 180, 1.3f, true);
            // İmalathane.
            live = Live("İmalathane canlı", depot, 0, out lit);
            Works(Group(statik, "İmalathane", depot), lit, new System.Random(227));
            spot = Begin(live, lit, CraftPlace.Works, P(-23.5f, 1, 11.8f), runner);
            spot.Stove("Kaynatma hattı", P(-30.5f, 1.2f, 12), P(1.6f, 2.4f, 8.4f));
            spot.Stove("Tezgâh ocağı", P(-27.1f, 1.1f, 10.6f), P(1.7f, .7f, 3.4f));
            spot.Shelf(P(-15.75f, 1.7f, 12.3f), P(.9f, 3.4f, 8.8f), .58f, Grid(12, 4, i => P(-15.72f, new[] { .30f, 1.15f, 2.0f, 2.85f }[i / 12] + .28f, 8.4f + i % 12 * .71f)));
            spot.Shutter(live, P(-23.5f, 0, 6.09f));
            spot.Board(P(-29.4f, 1.75f, 5.9f), 0, 1.3f);
            spot.Foreman(live, P(-22.8f, .02f, 15.6f), 180);
            foreach (var s in All) if (s) { StreetBuilder.SetLayer(s.transform, StreetBuilder.Outside); s.Refresh(); }
        }

        static Vector3[] Grid(int wide, int high, System.Func<int, Vector3> at)
        {
            var list = new Vector3[wide * high];
            for (int i = 0; i < list.Length; i++) list[i] = at(i);
            return list;
        }

        static CraftSpot Begin(Transform live, Transform lit, CraftPlace kind, Vector3 heart, CareerRunner runner)
        {
            var me = live.gameObject.AddComponent<CraftSpot>();
            me.Begin(kind, lit, heart, runner);
            return All[(int)kind] = me;
        }
    }

    /// <summary>Bir üretim yerinin canlı yanı: levhası, kapısı, ocağı, zula rafı ve ustası.</summary>
    internal sealed class CraftSpot : MonoBehaviour
    {
        static CareerState S => CareerMode.State;
        static readonly int[] tones = { 0x2f7a46, 0x6b4226, 0xd05a88, 0xd8842a };
        CraftPlace kind;
        CareerRunner runner;
        Transform lit, board, goods, roll;
        SlideDoor doors;
        Bystander foreman;
        Vector3 heart;
        Vector3[] cells = new Vector3[0];
        float size, open, checkAt;
        long shown = -1;
        BoxCollider gate;

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        internal bool Mine => S.HasSite(kind);
        string Closed => Mine ? null : $"Burası satılık: {Interface.Cash(CareerState.CraftSites[(int)kind].Price)}";

        internal void Begin(CraftPlace place, Transform lamps, Vector3 middle, CareerRunner owner) => (kind, lit, heart, runner) = (place, lamps, middle, owner);

        HouseInteractable Touch(string name, Vector3 at, Vector3 box)
        {
            var t = Root(transform, name, at).gameObject;
            var hit = t.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.size = box;
            return t.AddComponent<HouseInteractable>();
        }

        internal void Stove(string name, Vector3 at, Vector3 box)
        {
            var act = Touch(name, at, box);
            act.Prompt = "Ocağın başına geç";
            act.Blocked = () => Closed;
            act.Use = () => { HandWork.Surface = null; runner.Ui.CraftPage(kind); };
        }

        internal void Shelf(Vector3 at, Vector3 box, float side, Vector3[] at2)
        {
            (cells, size) = (at2, side);
            goods = Root(transform, "Zula malı");
            var act = Touch("Zula", at, box);
            act.DynamicPrompt = () => $"Zulayı aç  ·  {S.StockCount} / {S.StashRoom}";
            act.Blocked = () => Closed;
            act.Use = () => { HandWork.Surface = null; runner.Ui.StashPage(null); };
        }

        /// <summary>Satılık levhası: duvarda ya da kaldırımda ayaklı.</summary>
        internal void Board(Vector3 at, float yaw, float wide, bool legs = false)
        {
            board = Group(transform, "Satılık levhası", at, yaw);
            float high = wide * .62f, y = legs ? .55f + high / 2 : 0;
            Soft(board, P(0, y, 0), P(wide + .08f, high + .08f, .04f), .012f, Finish(0x5a3a22, .3f));
            Box(board, P(0, y, -.022f), P(wide, high, .008f), 0xb03024);
            Sign(board, "SATILIK", P(0, y + high * .22f, -.030f), wide * .19f, Color.white);
            Sign(board, Interface.Cash(CareerState.CraftSites[(int)kind].Price), P(0, y - high * .12f, -.030f), wide * .15f, Rgb(0xffe08a));
            Sign(board, "ocaklı, ruhsatlı", P(0, y - high * .36f, -.030f), wide * .07f, Rgb(0xffe9d0));
            if (legs)
                foreach (int s in new[] { -1, 1 })
                {
                    HouseRoom.Line(board, P(s * wide * .42f, 0, -.05f), P(s * wide * .42f, y + high / 2, 0), .045f, 0x5a3a22);
                    HouseRoom.Line(board, P(s * wide * .42f, 0, .34f), P(s * wide * .42f, y, .02f), .04f, 0x5a3a22);
                }
            var t = Root(board, CareerState.CraftSites[(int)kind].Name, P(0, y, 0)).gameObject;
            var hit = t.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.size = P(wide + .2f, high + .3f, .3f);
            var act = t.AddComponent<HouseInteractable>();
            act.Prompt = $"{CareerState.CraftSites[(int)kind].Name}  ·  satılık, ilanı oku";
            act.Use = () => runner.Ui.SitePage(kind);
        }

        /// <summary>Camlı iki kanat; senin olunca yaklaşınca açılır.</summary>
        internal void Glass(Transform live, Vector3 at, int rgb)
        {
            var frame = Group(live, "Dükkân kapısı", at);
            doors = frame.gameObject.AddComponent<SlideDoor>();
            (doors.Half, doors.Travel, doors.Reach) = (.4f, .80f, new Vector2(1.6f, 2.2f));
            Transform Leaf(int s)
            {
                var leaf = Root(frame, s < 0 ? "Sol kanat" : "Sağ kanat", P(s * .4f, 0, .14f));
                Block(leaf, P(0, 1.18f, 0), P(.72f, 2.2f, .018f), Bootstrap.Current.glass, 0x90b8cd);
                foreach (int k in new[] { -1, 1 })
                {
                    Box(leaf, P(k * .375f, 1.18f, 0), P(.045f, 2.34f, .05f), rgb);
                    Box(leaf, P(0, 1.18f + k * 1.15f, 0), P(.75f, .05f, .05f), rgb);
                }
                Box(leaf, P(0, .42f, 0), P(.75f, .72f, .03f), rgb);
                Box(leaf, P(-s * .29f, 1.1f, .045f), P(.03f, .5f, .03f), 0xeac16a);
                Blocker(leaf, P(0, 1.18f, 0), P(.79f, 2.36f, .06f));
                return leaf;
            }
            (doors.Left, doors.Right) = (Leaf(-1), Leaf(1));
        }

        /// <summary>Deponun kepengi: senin olunca yaklaşınca yukarı sarılır.</summary>
        internal void Shutter(Transform live, Vector3 at)
        {
            var frame = Group(live, "İmalathane kepengi", at);
            Disc(frame, P(0, 4.08f, .16f), .34f, 4.1f, 0x4a5458).localEulerAngles = P(0, 0, 90);
            roll = Root(frame, "Sac", P(0, 4, 0));
            Slab(roll, P(0, -2, 0), P(4, 4, .10f), StreetKit.Shutter, 2, false, "Kepenk");
            Box(roll, P(0, -3.95f, 0), P(4, .10f, .13f), 0xbd3929);
            gate = Root(frame, "Kepenk çarpışması", P(0, 2, 0)).gameObject.AddComponent<BoxCollider>();
            gate.size = P(4, 4, .2f);
        }

        internal void Foreman(Transform live, Vector3 at, float yaw)
        {
            foreman = Stand(live, "Usta Cevher", at, yaw, 5, 2, 1);
            if (!foreman) return;
            var act = foreman.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => S.ForemanRecipe < 0 ? "Usta Cevher  ·  iş ver" : $"Usta Cevher  ·  {S.RecipeBook[S.ForemanRecipe].name} pişiriyor";
            act.Use = () => { foreman.Speak(3); runner.Ui.ForemanPage(); };
        }

        internal void Refresh() { checkAt = 0; shown = -1; }

        void Update()
        {
            var eye = HouseMode.Eye;
            if (S == null || !eye) return;
            var me = transform.InverseTransformPoint(eye.transform.position);
            float far = (me - heart).magnitude;
            bool near = far < 34;
            if (lit.gameObject.activeSelf != near) lit.gameObject.SetActive(near);
            if (roll)
            {
                var d = transform.InverseTransformPoint(HouseMode.Walker ? HouseMode.Walker.transform.position : eye.transform.position) - P(-23.5f, 0, 6);
                bool up = Mine && Mathf.Abs(d.x) < 3.4f && Mathf.Abs(d.z) < 4.2f || Mine && d.z > 0 && d.z < 12 && Mathf.Abs(d.x) < 9;
                open = Mathf.MoveTowards(open, up ? 1 : 0, Time.deltaTime * .8f);
                roll.localScale = P(1, Mathf.Lerp(1, .04f, Mathf.SmoothStep(0, 1, open)), 1);
                if (gate.enabled != open < .55f) gate.enabled = open < .55f;
            }
            if (Time.time < checkAt) return;
            checkAt = Time.time + .7f;
            if (board && board.gameObject.activeSelf == Mine) board.gameObject.SetActive(!Mine);
            if (doors && doors.enabled != Mine)
            {
                doors.enabled = Mine;
                (doors.Left.localPosition, doors.Right.localPosition) = (P(-doors.Half, 0, doors.Front), P(doors.Half, 0, doors.Front));
            }
            if (foreman && foreman.gameObject.activeSelf != Mine) foreman.gameObject.SetActive(Mine);
            if (goods && near) Fill();
        }

        // Rafta duran koliler zulanın doluluğunu gösterir; renkleri malın ailesindendir.
        void Fill()
        {
            int count = Mine ? Mathf.CeilToInt(cells.Length * Mathf.Min(1, S.StockCount / (float)S.StashRoom)) : 0;
            long key = count;
            foreach (var p in S.Stock) key = key * 31 + p.recipe * 5 + p.count / 8;
            if (key == shown) return;
            shown = key;
            for (int i = goods.childCount - 1; i >= 0; i--) Destroy(goods.GetChild(i).gameObject);
            if (count == 0) return;
            var order = new List<int>();
            foreach (var p in S.Stock) for (int k = 0; k < p.count; k++) order.Add(S.RecipeBook[p.recipe].brew);
            for (int i = 0; i < count; i++)
            {
                int tone = tones[order[Mathf.Min(order.Count - 1, i * order.Count / count)]];
                var at = cells[i];
                float h = size * .84f;
                Soft(goods, at, P(size * .94f, h, size * .98f), .012f, Finish(0xc8955a, .2f));
                Box(goods, at, P(size * .95f, h * .30f, size * .99f), tone);
                Box(goods, at + P(0, h / 2 + .002f, 0), P(size * .16f, .004f, size * .96f), 0xe9cf9a);
            }
            StreetBuilder.SetLayer(goods, gameObject.layer);
        }
    }
}
