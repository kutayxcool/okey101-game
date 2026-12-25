using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    /// <summary>
    /// Senin adına satan adamlar: her semtte biri, boynunda tablasıyla durur; Eski Şekerci'nin tezgâhtarı dükkânla gelir.
    /// Kurallar CareerState.Quarters.cs'tedir.
    /// </summary>
    internal sealed class CitySellers : MonoBehaviour
    {
        internal static CitySellers Current { get; private set; }
        static CareerState S => CareerMode.State;
        const float Near = 46, Gone = 58;

        internal sealed class One
        {
            public int Id;
            public Folk F;
            public Transform Tray, Goods;
            public readonly List<Vector3> Cells = new();
            public Vector3 Seat;
            public float Owed, TalkUntil;
            public long Shown = -1;
        }

        readonly One[] all = new One[CareerState.Sellers.Length];
        readonly Vector3?[] seats = new Vector3?[CareerState.Sellers.Length];
        CareerRunner runner;
        float scan, run;
        int crowned = -1;

        internal static void Begin(Transform root, CareerRunner runner)
        {
            var me = Group(root, "Satıcılar", new Vector3(-StreetBuilder.Offset.x, 0, 0)).gameObject.AddComponent<CitySellers>();
            me.runner = runner;
            Current = me;
        }

        internal One Shown(int id) => all[id];
        /// <summary>Satıcının durduğu yer, evin yerelinde.</summary>
        internal Vector3 Seat(int id) => HouseMode.Root.InverseTransformPoint(transform.TransformPoint(Place(id)));
        /// <summary>Yol tarifi için sokak düzlemindeki yeri.</summary>
        internal static (float x, float z) Spot(int id)
        {
            var k = CareerState.Sellers[id];
            if (id != CareerState.Counter) return (k.X, k.Z);
            var s = RichCity.Spots[(int)RichCity.Place.Sweet];
            return (s.X, s.Z);
        }

        Vector3 Place(int id)
        {
            if (seats[id] is { } known) return known;
            if (id == CareerState.Counter)
            {
                var at = transform.InverseTransformPoint(HouseMode.Root.TransformPoint(CraftPlaces.There(CraftPlace.Sweet, -6.5f, .12f, -4.92f)));
                seats[id] = at;
                return at;
            }
            var p = CityBuyers.Settle(transform, CareerState.Sellers[id].X, CareerState.Sellers[id].Z);
            if (p.y > -.02f) seats[id] = p; else p.y = .12f;
            return p;
        }

        static bool Out(int id)
        {
            var k = CareerState.Sellers[id];
            float h = S.Data.minute / 60;
            return S.SellerOpen(id) && h >= k.From && h < k.To;
        }

        void Update()
        {
            if (S == null || !HouseMode.Eye || !CareerMode.Active) return;
            if (Time.time > run) { run = Time.time + 2; S.SellersRun(); Crown(); }
            var eye = HouseMode.Eye.transform;
            var me = transform.InverseTransformPoint(eye.position);
            if (Time.time > scan)
            {
                scan = Time.time + .5f;
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] == null && !Out(i)) continue;
                    var at = Place(i);
                    float far = new Vector2(at.x - me.x, at.z - me.z).magnitude;
                    bool on = Out(i) && me.y is > -4 and < 26 && far < (all[i] == null ? Near : Gone);
                    bool seen = far < 32 && i != CareerState.Counter && Vector3.Angle(eye.forward, transform.TransformPoint(at + Vector3.up) - eye.position) < 50 && Time.time - moved > 1.5f;
                    if (on == (all[i] != null) || seen) continue;
                    if (on) all[i] = Make(i, at); else { all[i].F.Free(); all[i] = null; }
                }
            }
            if ((me - last).magnitude > 12) moved = Time.time;
            last = me;
            foreach (var o in all) if (o != null) Live(o, eye);
        }

        Vector3 last;
        float moved = -9;

        // Semtte söz geçmeye başlayınca bir kez haber verilir.
        void Crown()
        {
            int now = 0;
            for (int q = 0; q < CareerState.QuarterCount; q++) if (S.Crowned((Quarter)q)) now |= 1 << q;
            int fresh = crowned < 0 ? 0 : now & ~crowned;
            crowned = now;
            for (int q = 0; q < CareerState.QuarterCount; q++)
                if ((fresh >> q & 1) == 1)
                {
                    ScreenSound.Play("kazan2", .8f);
                    runner.Ui.Toast($"{CareerState.QuarterNames[q]} artık senin semtin. +{CareerState.SwayFame} ün");
                }
        }

        One Make(int id, Vector3 at)
        {
            var k = CareerState.Sellers[id];
            int look = Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, k.Outfit), Cosmetics.Slot.Hair, k.Hair);
            var f = Folk.Create(transform, k.Style, look, 700 + id * 5);
            if (f == null) return null;
            f.Dress(look);
            f.Frame.name = k.Name;
            f.Frame.localPosition = at;
            f.Frame.localRotation = Quaternion.Euler(0, k.Yaw, 0);
            var o = new One { Id = id, F = f, Seat = at };
            var hit = f.Frame.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new Vector3(0, .95f, 0);
            hit.size = new Vector3(.7f, 1.85f, .7f);
            var act = f.Frame.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => S.Works(id) ? S.Seller(id).owed + S.Seller(id).under > 0 ? $"{k.Name}  ·  hesabın hazır" : $"{k.Name}  ·  konuş" : $"{k.Name}  ·  iş arıyor";
            act.Use = () => { o.TalkUntil = Time.time + 3; runner.Ui.SellerTalk(id); };
            if (id != CareerState.Counter)
            {
                o.Tray = Shapes.Root(f.Frame, "Tabla", new Vector3(0, .99f, .33f));
                CraftGear.Tray(o.Tray, o.Cells);
                o.Goods = Shapes.Root(o.Tray, "Mal");
                foreach (var c in o.Tray.GetComponentsInChildren<Collider>()) Destroy(c);
            }
            StreetBuilder.SetLayer(f.Frame, id == CareerState.Counter ? 0 : StreetBuilder.Outside);
            return o;
        }

        void Live(One o, Transform eye)
        {
            bool mine = S.Works(o.Id);
            if (o.Tray)
            {
                if (o.Tray.gameObject.activeSelf != mine) o.Tray.gameObject.SetActive(mine);
                long key = 3;
                foreach (var p in S.Seller(o.Id).goods) key = key * 31 + p.recipe * 7 + (p.count + 2) / 3;
                if (mine && key != o.Shown) { o.Shown = key; PackArt.Fill(o.Goods, o.Cells, S.Seller(o.Id).goods, 3, StreetBuilder.Outside); }
            }
            var k = CareerState.Sellers[o.Id];
            var d = o.F.Frame.position - eye.position;
            float far = d.magnitude;
            bool close = far < 4.5f && !CareerMode.AtTable;
            o.F.Look = close ? eye.position : null;
            o.F.Talking = Time.time < o.TalkUntil;
            o.F.Mood = mine ? .8f : .3f;
            // Tablayı iki yanından tutar.
            (o.F.LeftGoal, o.F.RightGoal) = mine && o.Tray ? (new Vector3(-.33f, 1.0f, .30f), new Vector3(.33f, 1.0f, .30f)) : ((Vector3?)null, (Vector3?)null);
            float yaw = k.Yaw;
            if (close && o.Id != CareerState.Counter) { var to = transform.InverseTransformDirection(-d); yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; }
            // İş beklerken ağırlığını bir o yana bir bu yana verir.
            else yaw += 14 * Mathf.Sin(Time.time * .4f + o.Id);
            o.F.Frame.localRotation = Quaternion.RotateTowards(o.F.Frame.localRotation, Quaternion.Euler(0, yaw, 0), Time.deltaTime * 120);
            o.Owed += Time.deltaTime;
            bool seen = far < 60 && Vector3.Angle(eye.forward, d) < 58;
            int every = !seen ? 6 : far > 26 ? 3 : far > 14 ? 2 : 1;
            if ((Time.frameCount + o.Id) % every != 0) return;
            o.F.Tick(o.Owed, 0);
            o.Owed = 0;
        }
    }

    /// <summary>Kâğıda sarılı, iplikle bağlı paketler: tablada, vitrinde ve tezgâhta aynıdır.</summary>
    internal static class PackArt
    {
        static readonly int[] wraps = { 0x2f7a46, 0x6b4226, 0xd05a88, 0xd8842a };

        internal static void Put(Transform g, Vector3 at, int brew, int grade, bool hot = false)
        {
            int cord = hot ? 0xd03426 : 0xf0e0b0;
            const float W = .118f, H = .078f, D = .088f;
            at.y += H / 2 + .002f;
            PlaceKit.Soft(g, at, new Vector3(W, H, D), .008f, PlaceKit.Finish(wraps[brew], .3f));
            Shapes.Box(g, at, new Vector3(W + .003f, H + .003f, .012f), cord);
            Shapes.Box(g, at, new Vector3(.012f, H + .003f, D + .003f), cord);
            if (grade >= 2) Shapes.Ball(g, at + new Vector3(0, H / 2 + .003f, 0), new Vector3(.032f, .012f, .032f), grade == 3 ? 0xe8b23a : 0xc0c8d0);
        }

        /// <summary>Hücreleri malla doldurur; her paket "each" gerçek paketi gösterir.</summary>
        internal static void Fill(Transform g, List<Vector3> cells, IReadOnlyList<Packs> goods, int each, int layer)
        {
            for (int i = g.childCount - 1; i >= 0; i--) Object.Destroy(g.GetChild(i).gameObject);
            int k = 0;
            foreach (var p in goods)
                for (int j = 0; j < (p.count + each - 1) / each && k < cells.Count; j++, k++)
                    Put(g, cells[k], CareerMode.State.RecipeBook[p.recipe].brew, p.grade, CareerMode.State.IsHot(p.recipe));
            foreach (var c in g.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            StreetBuilder.SetLayer(g, layer);
        }
    }
}
