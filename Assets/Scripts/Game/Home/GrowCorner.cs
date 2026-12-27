using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Saksıların evdeki yerleri: pencere önündeki ayaklık (0) ve arka odanın üç tezgâhı (1–9). Görünüş kayıttan gelir, E sıradaki işi
    /// yapar. Kurallar CareerState.Garden.cs'tedir, elle yapılan iş GrowPlay'de.
    /// </summary>
    internal sealed class GrowCorner : MonoBehaviour
    {
        static CareerState S => CareerMode.State;

        sealed class Place
        {
            public int Spot;
            public Transform At, Body;      // At: saksının tabanı, önü +Z
            public GrowKit.PlantView Plant;
            public Renderer Soil;
            public long Shape = -1;         // saksı, bitki ve aletler: değişince yeniden kurulur
        }
        readonly List<Place> places = new();
        CareerRunner runner;
        System.Func<string> blocked;
        float checkAt;
        static readonly List<GrowCorner> all = new();
        /// <summary>El işi sürerken saksı yeniden kurulmaz: parçalar elde.</summary>
        internal static bool Busy;

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        static GrowCorner Begin(Transform parent, string name, Vector3 at, float yaw, CareerRunner runner, System.Func<string> blocked)
        {
            var g = Root(parent, name, at);
            g.localRotation = Quaternion.Euler(0, yaw, 0);
            var me = g.gameObject.AddComponent<GrowCorner>();
            (me.runner, me.blocked) = (runner, blocked);
            all.Add(me);
            return me;
        }

        /// <summary>Pencere önündeki tek saksı: at ayaklığın tabanı, ön yüz +z'ye bakar.</summary>
        internal static GrowCorner Window(Transform parent, Vector3 at, float yaw, CareerRunner runner, System.Func<string> blocked = null)
        {
            const float High = .46f;
            var me = Begin(parent, "Pencere saksısı", at, yaw, runner, blocked);
            var g = me.transform;
            var wood = Finish(0x8a5a34, .35f);
            Soft(g, P(0, High - .015f, 0), P(.46f, .030f, .46f), .010f, wood);
            Soft(g, P(0, High - .055f, 0), P(.38f, .050f, .38f), .008f, Finish(0x6b4226, .3f));
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                    HouseRoom.Line(g, P(x * .19f, 0, z * .19f), P(x * .15f, High - .06f, z * .15f), .034f, 0x794630);
            foreach (int x in new[] { -1, 1 }) HouseRoom.Line(g, P(x * .178f, .14f, -.178f), P(x * .178f, .14f, .178f), .020f, 0x794630);
            Disc(g, P(0, High + .006f, 0), .42f, .012f, 0xc36540);
            var solid = g.gameObject.AddComponent<BoxCollider>();
            solid.center = P(0, High / 2 + .14f, 0);
            solid.size = P(.44f, High + .28f, .44f);
            me.Add(0, Root(g, "Saksı yeri", P(0, High + .012f, 0)));
            StreetBuilder.SetLayer(g, parent.gameObject.layer);
            return me;
        }

        /// <summary>Tezgâhın üstünde yan yana üç saksı; tezgâhın önü yerel −Z.</summary>
        internal static GrowCorner Bench(Transform bench, int first, CareerRunner runner)
        {
            var me = Begin(bench, "Saksılar", P(0, .9f, .02f), 180, runner, null);
            for (int i = 0; i < 3; i++) me.Add(first + i, Root(me.transform, "Saksı yeri", P((i - 1) * .49f, 0, 0)));
            return me;
        }

        void Add(int spot, Transform at)
        {
            var p = new Place { Spot = spot, At = at };
            places.Add(p);
            var hit = Root(at, "Saksı işi", P(0, .30f, 0));
            var box = hit.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = P(.46f, .62f, .46f);
            var act = hit.gameObject.AddComponent<HouseInteractable>();
            act.Available = () => S != null && (S.HasPot(spot) || spot == S.FreeSpot);
            act.DynamicPrompt = () => Say(spot);
            if (blocked != null) act.Blocked = blocked;
            act.Use = () => Do(p);
        }

        void OnDestroy() => all.Remove(this);

        // ---------- Söz ve iş ----------

        static string Say(int spot)
        {
            if (!S.HasPot(spot)) return $"Saksı al ve koy  ·  {Interface.Cash(CareerState.PotPrice)}";
            var p = S.PotNow(spot);
            if (p.PlantId < 0) return "Tohum ek";
            var a = Growing.Plants[p.PlantId];
            string name = Lang.T(a.Name);
            if (p.Health <= 0) return $"{name} kurumuş  ·  {Lang.T("Sök")}";
            if (p.Growth >= 1) return $"{name} olgun  ·  {Lang.T("Topla")}";
            if (p.Moisture < a.Low) return $"{name} susamış  ·  {Lang.T("Sula")}";
            return $"{name}  ·  %{Mathf.FloorToInt(p.Growth * 100)}  ·  {Interface.GrowTime(CareerState.PotLeft(p))}";
        }

        void Do(Place place)
        {
            int spot = place.Spot;
            var ui = runner.Ui;
            if (!S.HasPot(spot))
            {
                if (S.BuyPot(out string no)) { ScreenSound.Play("para", .6f); runner.MoneyChanged(); CareerMode.Save(); Fresh(); }
                else ui.Toast(no);
                return;
            }
            var p = S.PotNow(spot);
            if (p.PlantId < 0) ui.SeedPage(spot);
            else if (p.Health <= 0) { if (S.ClearPot(spot, out string why)) { ui.Toast("Kuruyan bitkiyi söktün. Saksı yeni tohuma hazır."); CareerMode.Save(); Fresh(); } else ui.Toast(why); }
            else if (p.Growth >= 1) Reap(spot);
            else if (p.Moisture < Growing.Plants[p.PlantId].Low) Water(spot);
            else ui.PotPage(spot);
        }

        static (GrowCorner corner, Place place) Find(int spot)
        {
            // Pencere saksısı her evde vardır: oyuncuya en yakın olan.
            GrowCorner best = null;
            Place at = null;
            float near = float.MaxValue;
            foreach (var c in all)
                foreach (var p in c.places)
                {
                    if (p.Spot != spot || !c.isActiveAndEnabled) continue;
                    float far = (p.At.position - HouseMode.Eye.transform.position).sqrMagnitude;
                    if (far < near) (near, best, at) = (far, c, p);
                }
            return (best, at);
        }

        static void Fail(string why) { if (!string.IsNullOrEmpty(why)) Bootstrap.Current.UI.Toast(why); }

        // Bir iş: kopya üstünde elle yapılır, bitince kayda geçer.
        static void Work(int spot, GrowPlay.Act act, Plant seed, System.Action<PotData> done)
        {
            var (corner, place) = Find(spot);
            var p = S.PotNow(spot);
            if (corner == null || p == null) return;
            corner.Show(place, p);
            Busy = true;
            HandWork.Run(() => GrowPlay.Pot(act, place.At, HouseMode.Eye, p, place.Plant, (int)seed, S.Data.fame, ok =>
            {
                Busy = false;
                HandWork.End(ok);
                if (ok && act != GrowPlay.Act.Clip && !S.KeepPot(p, out string why)) { Fail(why); ok = false; }
                if (ok) done?.Invoke(p);
                CareerMode.Save();
                Fresh();
            }));
        }

        /// <summary>Toprak, tohum ve ilk su: üçü art arda.</summary>
        internal static void Sow(int spot, Plant seed)
        {
            void Pour(PotData _) => Work(spot, GrowPlay.Act.Pour, seed, null);
            void Seed(PotData _) => Work(spot, GrowPlay.Act.Sow, seed, Pour);
            if (S.PotNow(spot).Filled) Seed(null); else Work(spot, GrowPlay.Act.Fill, seed, Seed);
        }
        internal static void Water(int spot) => Work(spot, GrowPlay.Act.Pour, Plant.Tea, null);
        internal static void Reap(int spot) => Work(spot, GrowPlay.Act.Clip, Plant.Tea, p =>
        {
            if (!S.Reap(p, out var got, out string why)) { Fail(why); return; }
            ScreenSound.Play("kasa", .6f);
            string what = got.Leaf ? $"{got.Count} {Lang.T("partilik")} {Lang.T(CareerState.BrewLeaves[CareerState.GoodsOf((Plant)got.Plant).index])}" : $"{got.Count} {Lang.T(CareerState.Extras[CareerState.GoodsOf((Plant)got.Plant).index].Name)}";
            Bootstrap.Current.UI.Toast($"{what}  ·  {Lang.T(Growing.Grades[got.Quality])}");
        });

        // ---------- Görünüş ----------

        /// <summary>Kayıt değişince bütün saksılar hemen yenilenir.</summary>
        internal static void Fresh() { foreach (var c in all) c.checkAt = 0; }

        void Update()
        {
            if (S == null || Busy || Time.time < checkAt) return;
            checkAt = Time.time + .7f;
            foreach (var p in places) Show(p, S.PotNow(p.Spot));
        }

        void Show(Place place, PotData p)
        {
            long shape = p == null ? 0 : 1 + (p.PlantId + 1) * 2 + (p.Filled ? 1 : 0) + ((long)(p.Tools & 55) << 8) + ((long)p.PlantedAt << 16);
            if (shape != place.Shape)
            {
                place.Shape = shape;
                if (place.Body) Destroy(place.Body.gameObject);
                (place.Body, place.Plant, place.Soil) = (null, null, null);
                if (p == null) return;
                Build(place, p);
            }
            if (p == null) return;
            if (place.Soil && p.Filled) place.Soil.sharedMaterial = Paint(p.Moisture > 55 ? 0x3e2519 : p.Moisture > 20 ? 0x513329 : 0x8a6448);
            if (p.PlantId < 0) return;
            float low = Growing.Plants[p.PlantId].Low;
            place.Plant.Grow(p.Growth >= 1 ? 1 : .16f + .80f * p.Growth, p.Health, // fide de uzaktan seçilsin
                 p.Health <= 0 ? 1 : Mathf.Clamp01((low - p.Moisture) / Mathf.Max(1, low)) * .85f);
            // Yarım kalan hasatta kesilen parçalar geri gelmez.
            for (int i = 0; i < p.Picked.Length && i < place.Plant.Parts.Count; i++) if (p.Picked[i] != 0) place.Plant.Parts[i].gameObject.SetActive(false);
        }

        void Build(Place place, PotData p)
        {
            bool Has(GrowGear t) => (p.Tools >> (int)t & 1) == 1;
            var g = place.Body = Root(place.At, "Saksı görünüşü");
            var pot = GrowKit.Pot(g, Vector3.zero, Has(GrowGear.Clay) ? 1 : Has(GrowGear.Large) ? 2 : Has(GrowGear.Self) ? 3 : 0);
            pot.localRotation = Quaternion.Euler(0, 180, 0);
            place.Soil = pot.Find("Toprak").GetComponent<Renderer>();
            if (!p.Filled)
            {
                // Boş saksının dibi görünür.
                place.Soil.transform.localPosition = P(0, .262f, 0);
                place.Soil.sharedMaterial = Paint(0x2a1c16);
            }
            if (p.PlantId >= 0) place.Plant = GrowKit.Plant(pot, (Plant)p.PlantId, p.PlantedAt + place.Spot * 7);
            if (Has(GrowGear.Lamp))
            {
                Soft(g, P(0, .02f, -.235f), P(.20f, .04f, .06f), .008f, Finish(0x324557, .5f, .3f));
                HouseRoom.Line(g, P(0, 0, -.235f), P(0, 1.26f, -.235f), .022f, 0x324557);
                HouseRoom.Line(g, P(0, 1.25f, -.24f), P(0, 1.25f, .02f), .022f, 0x324557);
                Box(g, P(0, 1.25f, 0), P(.36f, .020f, .035f), 0x324557);
                GrowKit.Lamp(g, P(0, 1.24f, 0), .40f);
                var glow = Root(g, "Fide ışığı", P(0, .74f, .10f)).gameObject.AddLight();
                (glow.type, glow.range, glow.intensity, glow.color, glow.shadows) = (LightType.Point, 1.1f, .7f, new Color(1, .93f, .72f), LightShadows.None);
            }
            if (Has(GrowGear.Drip))
            {
                Soft(g, P(.20f, .17f, -.20f), P(.09f, .34f, .09f), .012f, Finish(0x54a0c8, .6f));
                Disc(g, P(.20f, .35f, -.20f), .05f, .02f, 0x324557);
                var hose = Root(g, "Damlama", P(.20f, .34f, -.20f));
                hose.localRotation = Quaternion.Euler(0, 180, 0);
                GrowKit.Drip(hose, Vector3.zero, new[] { P(.20f, -.34f, -.20f) });
            }
            StreetBuilder.SetLayer(g, gameObject.layer);
        }
    }

    /// <summary>
    /// Elle yapılan işin çevresi: yürüyüş durur, imleç açılır, altta yönerge ve gösterge durur. Tezgâh işleri mutfakta ocağın yerine,
    /// bilinen bir yüzey yoksa oyuncunun önüne açılan tepsiye kurulur.
    /// </summary>
    internal static class HandWork
    {
        /// <summary>Son açılan ocağın ya da tezgâhın yüzeyi (önü +Z) ve iş sürerken kalkan eşyası.</summary>
        internal static Transform Surface;
        internal static bool Clear;
        static readonly List<GameObject> aside = new();
        static Transform tray;

        internal static void Run(System.Action begin)
        {
            var ui = Bootstrap.Current.UI;
            ui.CloseCareerPage();
            HouseHud.OpenModal(() => GrowPlay.Current?.Cancel(), true);
            begin();
            if (GrowPlay.Current) ui.GrowBar();
        }

        internal static void End(bool ok)
        {
            foreach (var g in aside) if (g) g.SetActive(true);
            aside.Clear();
            if (tray) Object.Destroy(tray.gameObject);
            tray = null;
            HouseHud.CloseModal();
            Bootstrap.Current.UI.GrowBar(false);
            if (ok) ScreenSound.Play("klik", .5f);
        }

        static Transform Top()
        {
            if (Surface && (Surface.position - HouseMode.Eye.transform.position).magnitude < 2.6f)
            {
                if (Clear) foreach (Transform t in Surface) if (t.gameObject.activeSelf && !t.GetComponent<HouseInteractable>()) { aside.Add(t.gameObject); t.gameObject.SetActive(false); }
                var spot = Root(Surface, "İş tahtası");
                tray = spot;
                Soft(spot, new(0, .012f, 0), new(.74f, .024f, .50f), .010f, Finish(0xc08a54, .35f));
                StreetBuilder.SetLayer(spot, Surface.gameObject.layer);
                return Root(spot, "Yüzey", new(0, .024f, 0));
            }
            // Oyuncunun önünde katlanır tepsi.
            var eye = HouseMode.Eye.transform;
            var ahead = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
            tray = Root(HouseMode.Root, "Tepsi");
            tray.SetPositionAndRotation(eye.position + ahead * .56f + Vector3.down * .50f, Quaternion.LookRotation(-ahead));
            Soft(tray, new(0, -.014f, 0), new(.78f, .028f, .54f), .010f, Finish(0xc08a54, .35f));
            foreach (int s in new[] { -1, 1 })
            {
                Soft(tray, new(s * .385f, .012f, 0), new(.020f, .050f, .54f), .006f, Finish(0x794630, .35f));
                Soft(tray, new(0, .012f, s * .265f), new(.78f, .050f, .020f), .006f, Finish(0x794630, .35f));
            }
            StreetBuilder.SetLayer(tray, HouseMode.Root.gameObject.layer);
            return Root(tray, "Yüzey");
        }

        /// <summary>Tütün gibi karışımlar kâsede elle karıştırılır; sonuç 0–1 puandır, vazgeçilirse çağrılmaz.</summary>
        internal static void Stir(int tone, System.Action<float> done, System.Action quit)
        {
            var bowl = new MixBowl();
            GrowPlay.Tone = tone;
            var top = (Transform)null;
            Run(() => GrowPlay.Table(GrowPlay.Act.Stir, top = Top(), HouseMode.Eye, bowl, null, 1, ok => { End(ok); if (ok) done(bowl.Score); else quit(); }));
        }

        /// <summary>Tart, kapat, etiketle. sloppy: en az biri geçildi.</summary>
        internal static void Pack(Pack pack, string name, int tone, System.Action<bool> done, System.Action quit)
        {
            var bench = new PackBench { Package = pack };
            var steps = new[] { GrowPlay.Act.Weigh, GrowPlay.Act.Seal, GrowPlay.Act.Label };
            GrowPlay.Tone = tone;
            void Step(int i) => Run(() =>
            {
                GrowPlay.Table(steps[i], Top(), HouseMode.Eye, null, bench, 1, ok =>
                {
                    End(ok);
                    if (!ok) quit();
                    else if (i + 1 < steps.Length) Step(i + 1);
                    else done(bench.Skipped);
                }).Name = name;
            });
            Step(0);
        }
    }
}
