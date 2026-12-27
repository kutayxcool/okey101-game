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
    /// Satılık üç ev: Fener Yolu'nda küçük ev ve bahçeli ev, Sahil Yolu'nun ucunda villa. Satılmadan da gezilir; yatağı, dolabı ve
    /// banyosu sahibine açıktır. Yerel çerçeve: köken kaldırımın iç kenarı, +Z yola bakar.
    /// </summary>
    internal static partial class CityHomes
    {
        const float GardenHalf = 11, GardenDeep = 20, VillaHalf = 17, VillaDeep = 30;
        const float West = RichCity.East - 5.5f, East = RichCity.East + 5.5f;
        internal static readonly CityHome[] All = new CityHome[4]; // HomeKind sırası; eski daire boştur

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static float Mid(HomeKind k) => k switch
        {
            HomeKind.Small => (RichCity.SmallFrom + RichCity.SmallTo) / 2, HomeKind.Garden => (RichCity.GardenFrom + RichCity.GardenTo) / 2,
            _ => (RichCity.VillaFrom + RichCity.VillaTo) / 2
        };
        static (float half, float deep) Size(HomeKind k) => k switch { HomeKind.Small => (SmallHalf, SmallDeep), HomeKind.Garden => (GardenHalf, GardenDeep), _ => (VillaHalf, VillaDeep) };
        // Küçük ev yolun batısındadır, öteki ikisi doğusunda.
        internal static float Turn(HomeKind k) => k == HomeKind.Small ? 90 : -90;
        static Vector2 Local(HomeKind k, Vector3 at) => k == HomeKind.Small ? new(Mid(k) - at.z, at.x - West) : new(at.z - Mid(k), East - at.x);

        /// <summary>Arsadaki nokta, evin kökünün uzayında.</summary>
        // Yeni evlerin malzemeleri: eski apartmanların akmış sıvası yerine temiz boya, iki renkli banyo fayansı.
        static readonly System.Collections.Generic.Dictionary<long, Material> paints = new();
        static Material Clean(int rgb)
        {
            if (paints.TryGetValue(rgb, out var m) && m) return m;
            var c = StreetKit.Rgb(rgb);
            return paints[rgb] = StreetKit.Lit(StreetKit.Tex(128, (x, y) => c * (.965f + .035f * Hash(x, y))), .1f);
        }
        internal static Material Tiles(int a, int b)
        {
            long key = (long)a << 24 | (uint)b | 1L << 60;
            if (paints.TryGetValue(key, out var m) && m) return m;
            Color ca = StreetKit.Rgb(a), cb = StreetKit.Rgb(b), joint = new(.74f, .73f, .70f);
            return paints[key] = StreetKit.Lit(StreetKit.Tex(256, (x, y) => x % 64 < 2 || y % 64 < 2 ? joint : ((x / 64 + y / 64) % 2 == 0 ? ca : cb) * (.96f + .04f * Mathf.PerlinNoise(x * .06f, y * .06f))), .78f);
        }

        internal static Vector3 There(HomeKind k, float x, float y, float z) =>
            k == HomeKind.Small ? P(West + z, Apartman.StreetY + y, Mid(k) - x) : P(East - z, Apartman.StreetY + y, Mid(k) + x);

        internal static bool Over(HomeKind k, Vector3 at)
        {
            var p = Local(k, at);
            var (half, deep) = Size(k);
            return Mathf.Abs(p.x) < half && p.y < .3f && p.y > -deep;
        }

        /// <summary>Evin dört duvarının içi: araçla girilmez.</summary>
        internal static bool Inside(HomeKind k, Vector3 at)
        {
            var p = Local(k, at);
            return k switch
            {
                HomeKind.Small => p.x is > -7.4f and < 3.6f && p.y is < -4.7f and > -13,
                HomeKind.Garden => p.x is > -10.4f and < 4.6f && p.y is < -5.9f and > -17.6f,
                HomeKind.Villa => p.x is > -15.6f and < 7 && p.y is < -10.1f and > -24,
                _ => false
            };
        }

        /// <summary>Noktanın içinde olduğu satılık ev; yoksa Flat.</summary>
        internal static HomeKind At(Vector3 at)
        {
            for (var k = HomeKind.Small; k <= HomeKind.Villa; k++) if (Inside(k, at)) return k;
            return HomeKind.Flat;
        }
        internal static bool Indoors(Vector3 at) => At(at) != HomeKind.Flat;
        internal static bool Over(Vector3 at, out HomeKind kind)
        {
            for (kind = HomeKind.Small; kind <= HomeKind.Villa; kind++) if (Over(kind, at)) return true;
            kind = HomeKind.Flat;
            return false;
        }

        /// <summary>Sabah ayağa kalkılan yer: yatağın ayak ucu, yüzü pencereye dönük.</summary>
        internal static (Vector3 at, float yaw) Bed(HomeKind k)
        {
            var (x, z, yaw) = k switch { HomeKind.Small => (-4.1f, -7.5f, -11f), HomeKind.Garden => (-6.4f, -8.9f, -16f), _ => (-11.6f, -13.1f, 12f) };
            return (There(k, x, .24f, z), Turn(k) + yaw);
        }

        /// <summary>Evin araçlık yerleri, yakından uzağa.</summary>
        internal static IEnumerable<(float x, float z, float yaw)> Parking(HomeKind k)
        {
            var spots = k switch
            {
                HomeKind.Small => new[] { (5.9f, -4.4f), (5.9f, -3f) },
                HomeKind.Garden => new[] { (6.75f, -9.2f), (9.05f, -9.2f), (6.75f, -3.6f), (9.05f, -3.6f) },
                HomeKind.Villa => new[] { (-9.9f, -5.6f), (-12.5f, -5.6f), (-15.1f, -5.6f), (-6.6f, -7.2f) },
                _ => System.Array.Empty<(float, float)>()
            };
            foreach (var (x, z) in spots) { var at = There(k, x, 0, z); yield return (at.x, at.z, Turn(k)); }
        }

        internal static void Build(Transform root, Transform statik, Transform lamps, CareerRunner owner)
        {
            for (var k = HomeKind.Small; k <= HomeKind.Villa; k++)
            {
                var spec = CareerState.Homes[(int)k];
                var at = There(k, 0, 0, 0) - P(0, Apartman.StreetY, 0) - P(StreetBuilder.Offset.x, 0, 0);
                float yaw = Turn(k);
                var g = Group(statik, spec.Name, at, yaw);
                var night = Group(lamps, spec.Name + " ışıkları", at, yaw);
                var live = Group(root, spec.Name + " canlı", at, yaw);
                var lit = Group(live, "İç ışıklar", default);
                var r = new System.Random(70 + (int)k);
                if (k == HomeKind.Small) Small(g, night, lit, r); else if (k == HomeKind.Garden) Garden(g, night, lit, r); else Villa(g, night, lit, r);
                var (a, b) = k switch { HomeKind.Small => (4.2f, 7.6f), HomeKind.Garden => (5.4f, 10.4f), _ => (-9f, -4.4f) };
                CityStation.Apron(g, a, b);
                All[(int)k] = CityHome.Begin(live, lit, k, owner);
                StreetBuilder.SetLayer(live, StreetBuilder.Outside);
            }
        }
    }

    /// <summary>Evin yaşayan yanı: kapılar, yatak, dolap, banyo, tabela; villada piyano ve davet.</summary>
    internal sealed class CityHome : MonoBehaviour
    {
        HomeKind kind;
        CareerRunner runner;
        Transform live, lit, board;
        AudioSource voice, fire;
        Light flame;
        CareerState S => CareerMode.State;
        bool Mine => S.OwnsHome(kind);

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal static CityHome Begin(Transform live, Transform lit, HomeKind kind, CareerRunner owner)
        {
            var me = live.gameObject.AddComponent<CityHome>();
            (me.kind, me.runner, me.live, me.lit) = (kind, owner, live, lit);
            me.voice = HouseSounds.Source(live);
            me.Doors();
            me.Rooms();
            me.BackDoor();
            me.Board();
            me.Refresh();
            return me;
        }

        /// <summary>Satılınca tabela kalkar, geri verilince yerine döner.</summary>
        internal void Refresh() { if (board.gameObject.activeSelf == Mine) board.gameObject.SetActive(!Mine); }

        void Update()
        {
            var eye = HouseMode.Eye;
            bool near = eye && (eye.transform.position - live.position).sqrMagnitude < 55 * 55;
            if (lit.gameObject.activeSelf != near) lit.gameObject.SetActive(near);
            if (!near) { if (fire && fire.isPlaying) fire.Stop(); return; }
            Refresh();
            if (flame)
            {
                flame.intensity = 2.6f + 1.1f * Mathf.PerlinNoise(Time.time * 5.2f, .3f) + .5f * Mathf.Sin(Time.time * 17);
                if (!fire.isPlaying && !HouseHud.Paused) fire.Play();
            }
        }

        // ---------- Kapılar ----------

        // Kanat menteşeden (yerel sıfır) +X'e uzanır; açılınca çerçevenin +Z yanına döner.
        Transform Leaf(Vector3 at, float yaw, float w, float h, int color, bool front)
        {
            var frame = Group(live, front ? "Dış kapı" : "İç kapı", at, yaw);
            var pivot = Root(frame, "Menteşe", P(-w / 2 + .01f, 0, 0));
            var wood = Finish(color, .34f);
            float mid = w / 2 - .01f, wide = w - .03f;
            Solid(pivot, P(mid, h / 2 + .01f, 0), P(wide, h - .03f, .05f), color);
            foreach (int s in new[] { -1, 1 })
            {
                float z = s * .031f;
                // Üst göz dış kapıda buzlu cam, iç kapıda tabla.
                foreach (var (y, tall) in new[] { (h * .72f, h * .36f), (h * .28f, h * .34f) })
                {
                    bool pane = front && y > h / 2;
                    Block(pivot, P(mid, y, z), P(wide - .26f, tall, .012f), pane ? Finish(0xbfd6da, .85f) : wood, 0);
                    foreach (int k in new[] { -1, 1 })
                    {
                        Block(pivot, P(mid + k * (wide / 2 - .13f), y, z), P(.035f, tall + .035f, .024f), Finish(Darker(color, .74f), .4f), 0);
                        Block(pivot, P(mid, y + k * tall / 2, z), P(wide - .26f, .035f, .024f), Finish(Darker(color, .74f), .4f), 0);
                    }
                }
                Disc(pivot, P(w - .10f, h * .46f, s * .035f), .055f, .02f, 0xc9a155).localEulerAngles = P(90, 0, 0);
                Box(pivot, P(w - .155f, h * .46f, s * .062f), P(.13f, .022f, .022f), 0xc9a155);
            }
            return pivot;
        }

        static int Darker(int c, float k) => (int)((c >> 16) * k) << 16 | (int)((c >> 8 & 255) * k) << 8 | (int)((c & 255) * k);

        void Doors()
        {
            var doors = new HouseLayout();
            void Hang(float x, float z, float yaw, float w, float h, int color, bool front = false)
            {
                var pivot = Leaf(P(x, .24f, z), yaw, w, h, color, front);
                doors.RoomDoors.Add(pivot);
                doors.RoomDoorOpenAngles.Add(-96);
            }
            switch (kind)
            {
                case HomeKind.Small:
                    Hang(0, -4.7f, 180, 1.10f, 2.2f, 0x2f6a92, true);
                    Hang(-2, -7.1f, -90, 1, 2.2f, 0xd9c29a);
                    Hang(-2, -11.3f, -90, 1, 2.2f, 0xd9c29a);
                    break;
                case HomeKind.Garden:
                    Hang(0, -5.9f, 180, 1.2f, 2.3f, 0x6a3a26, true);
                    Hang(-3.7f, -7.9f, -90, 1, 2.24f, 0xf0e4cc);
                    Hang(-3.7f, -14.1f, -90, 1, 2.24f, 0xf0e4cc);
                    break;
                case HomeKind.Villa:
                    Hang(-5.1f, -13.25f, -90, 1.1f, 2.44f, 0x5a3a2a);
                    Slide("Villa kapısı", P(0, .24f, -9.93f), 0, 2, 2.56f, .92f, false);
                    Slide("Teras kapısı", P(7.08f, .24f, -17.2f), 90, 1.6f, 2.7f, .8f, true);
                    Gate();
                    break;
            }
            HouseInteraction.Instance.Bind(doors);
        }

        // Yaklaşınca iki yana kayan kapı: villanın girişi ceviz, terası cam.
        void Slide(string name, Vector3 at, float yaw, float w, float h, float travel, bool glass)
        {
            var frame = Group(live, name, at, yaw);
            var slide = frame.gameObject.AddComponent<SlideDoor>();
            (slide.Half, slide.Travel, slide.Front, slide.Reach) = (w / 4, travel, 0, new Vector2(w / 2 + .9f, 2.1f));
            Transform Half(int s)
            {
                var leaf = Root(frame, s < 0 ? "Sol kanat" : "Sağ kanat", P(s * w / 4, 0, 0));
                float wide = w / 2 - .01f;
                if (glass)
                {
                    Block(leaf, P(0, h / 2, 0), P(wide - .08f, h - .1f, .02f), Bootstrap.Current.glass, 0x90b8cd);
                    foreach (int k in new[] { -1, 1 })
                    {
                        Box(leaf, P(k * (wide / 2 - .025f), h / 2, 0), P(.05f, h, .05f), 0x20252b);
                        Box(leaf, P(0, h / 2 + k * (h / 2 - .025f), 0), P(wide - .1f, .05f, .05f), 0x20252b);
                    }
                }
                else
                {
                    Box(leaf, P(0, h / 2, 0), P(wide, h, .06f), 0x5a3527);
                    for (int i = 0; i < 6; i++) Box(leaf, P(0, .24f + i * h / 6.3f, .034f), P(wide - .1f, .03f, .012f), 0x3d2219);
                }
                Box(leaf, P(-s * (wide / 2 - .10f), 1.05f, .06f), P(.035f, .9f, .035f), 0xc69952);
                Blocker(leaf, P(0, h / 2, 0), P(wide, h, .07f));
                return leaf;
            }
            slide.Left = Half(-1);
            slide.Right = Half(1);
        }

        // Villanın demir kapıları: yaya kapısı ortada, araç kapısı solda; ikisi de duvarın arkasına kayar.
        void Gate()
        {
            Transform Bars(Transform frame, string name, float w)
            {
                var leaf = Root(frame, name);
                foreach (float y in new[] { .12f, .28f, 1.9f }) Box(leaf, P(0, y, 0), P(w, .055f, .05f), 0x20252b);
                for (float x = -w / 2 + .03f; x <= w / 2; x += .155f)
                {
                    Box(leaf, P(x, 1.02f, 0), P(.028f, 1.84f, .028f), 0x20252b);
                    Ball(leaf, P(x, 2.0f, 0), P(.055f, .11f, .055f), 0xc69952);
                }
                Blocker(leaf, P(0, 1.1f, 0), P(w, 2.2f, .08f));
                return leaf;
            }
            var walk = Group(live, "Yaya kapısı", P(0, .12f, -.62f));
            var a = walk.gameObject.AddComponent<SlideDoor>();
            (a.Half, a.Travel, a.Front, a.Reach) = (.5f, .98f, 0, new Vector2(1.9f, 2.4f));
            a.Left = Bars(walk, "Sol kanat", .99f);
            a.Right = Bars(walk, "Sağ kanat", .99f);
            var drive = Group(live, "Araç kapısı", P(-6.7f, .12f, -.72f));
            var b = drive.gameObject.AddComponent<SlideDoor>();
            (b.Half, b.Travel, b.Front, b.Reach, b.Wheels) = (1.15f, 2.3f, 0, new Vector2(4, 8), true);
            b.Left = Bars(drive, "Sol kanat", 2.29f);
            b.Right = Bars(drive, "Sağ kanat", 2.29f);
        }

        // ---------- Oda ----------

        HouseInteractable Spot(string name, Vector3 at, Vector3 size)
        {
            var t = Root(live, name, at).gameObject;
            var hit = t.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.size = size;
            return t.AddComponent<HouseInteractable>();
        }

        string ForSale => $"Satılık. {CareerState.Homes[(int)kind].Name} için Emlak Ofisi'ne uğra";

        void Rooms()
        {
            float yaw = CityHomes.Turn(kind);
            var layout = new HouseLayout();
            // Göz yeri ve bakılan yön, evin kendi çerçevesinde.
            HouseSpot Place(string say, string name, Vector3 at, Vector3 size, Vector3 eye, Vector3 look)
            {
                var t = Root(live, name, at);
                var hit = t.gameObject.AddComponent<BoxCollider>();
                hit.isTrigger = true;
                hit.size = size;
                return new HouseSpot { Prompt = say, Target = t, EyePos = live.TransformPoint(eye), EyeEuler = P(look.x, yaw + look.y, look.z) };
            }
            var (bedAt, bedSize, pillow, fridge, bath) = kind switch
            {
                HomeKind.Small => (P(-5.94f, .85f, -7.2f), P(2.3f, .7f, 1.5f), P(-6.55f, 1.22f, -7.2f), P(2.92f, 1.2f, -11.68f), P(-6.35f, .8f, -11.2f)),
                HomeKind.Garden => (P(-8.72f, .9f, -9), P(2.5f, .7f, 2.3f), P(-9.45f, 1.42f, -9), P(3.9f, 1.3f, -16.25f), P(-8.89f, .75f, -16.24f)),
                _ => (P(-13.92f, .9f, -13.4f), P(2.5f, .7f, 2.3f), P(-14.65f, 1.42f, -13.4f), P(-14.2f, 1.4f, -18.4f), P(-14.08f, .75f, -15.99f))
            };
            layout.Beds.Add(Place("Yatağa uzan", "Yatak", bedAt, bedSize, pillow, P(-18, 90, 0)));
            // Koltuklar.
            if (kind == HomeKind.Small)
                foreach (int s in new[] { -1, 1 }) layout.Seats.Add(Place("Otur", "Kanepe", P(2.5f, .85f, -7.62f + s * .45f), P(.9f, .4f, .8f), P(2.6f, 1.35f, -7.62f + s * .45f), P(6, -90 - s * 8, 0)));
            if (kind == HomeKind.Garden)
            {
                foreach (float z in new[] { -9.35f, -10.15f }) layout.Seats.Add(Place("Otur", "Kanepe", P(-2.2f, .8f, z), P(.9f, .5f, .75f), P(-2.3f, 1.35f, z), P(6, 90, 0)));
                layout.Seats.Add(Place("Hamağa uzan", "Hamak", P(-7.5f, .9f, -2.8f), P(2.6f, .8f, 1), P(-6.6f, 1.05f, -2.8f), P(-16, -96, 0)));
            }
            if (kind == HomeKind.Villa)
            {
                foreach (float z in new[] { -13.05f, -14.6f }) layout.Seats.Add(Place("Otur", "Kanepe", P(3, .8f, z), P(.9f, .5f, .75f), P(3, 1.35f, z), P(3, -108, 0)));
                foreach (float x in new[] { 9.54f, 11.32f, 12.94f, 14.72f }) layout.Seats.Add(Place("Şezlonga uzan", "Şezlong", P(x, .75f, -10.6f), P(.8f, .5f, 1.9f), P(x, 1.12f, -10.1f), P(2, 180, 0)));
                foreach (int s in new[] { -1, 1 }) layout.Seats.Add(Place("Otur, ateşi seyret", "Ateş başı", P(11 + s * 2.3f, .8f, -25.6f), P(.9f, .5f, 2.6f), P(11 + s * 2.3f, 1.35f, -25.6f), P(8, -s * 90, 0)));
            }
            HouseInteraction.Instance.Bind(layout);
            layout.Beds[0].Target.GetComponent<HouseInteractable>().Blocked = () => Mine ? null : ForSale;

            var food = Spot("Buzdolabı", fridge, kind == HomeKind.Villa ? P(.5f, 2.2f, 1.6f) : P(.95f, 2, .5f));
            food.Prompt = "Dolaptan bir şeyler ye";
            food.Blocked = () => !Mine ? ForSale : S.SnackReady ? null : "Dolap yarın yeniden dolar";
            food.Hold = () => 1.4f;
            food.Use = () =>
            {
                if (!S.Snack()) return;
                HouseSounds.Play(voice, HouseSounds.Cue.Seal, .6f);
                runner.Ui.Toast("Dolapta ne varsa yedin. Karnın doydu, susuzluğun geçti.");
                CareerMode.Save();
            };
            var tub = Spot("Küvet", bath, P(1.4f, 1.1f, 2));
            tub.Prompt = "Duş al";
            tub.Blocked = () => !Mine ? ForSale : S.WashReady ? null : "Bugün yıkandın";
            tub.Hold = () => 1.6f;
            tub.Use = () =>
            {
                if (!S.Wash()) return;
                voice.PlayOneShot(CitySounds.Shower, .55f);
                runner.Ui.Toast("Buz gibi su iyi geldi, uykun açıldı.");
                CareerMode.Save();
            };
            // Ocak başı her evin tezgâhında, bahçeli evle villada adanın üstünde.
            var (stove, turn) = kind switch { HomeKind.Small => (P(.765f, 1.11f, -12.36f), 0f), HomeKind.Garden => (P(.3f, 1.34f, -12.4f), 0f), _ => (P(-11.85f, 1.33f, -20.2f), 90f) };
            CraftCorner.Build(live, stove, turn, runner, () => Mine ? null : ForSale);
            // Pencere saksısı: salonun ön penceresinin altında, yüzü odaya.
            var sill = kind switch { HomeKind.Small => P(1.85f, .24f, -5.24f), HomeKind.Garden => P(2.5f, .24f, -6.42f), _ => P(4.9f, .24f, -10.66f) };
            GrowCorner.Window(live, sill, 180, runner, () => Mine ? null : ForSale);
            if (kind == HomeKind.Garden)
            {
                flame = Lamp(live, P(3.2f, .95f, -9), 3, Rgb(0xff9a48), 6);
                fire = CitySounds.Loop(Root(live, "Şömine", P(3.8f, .6f, -9)).gameObject, CitySounds.Hearth, 9);
                fire.volume = .45f;
            }
            if (kind == HomeKind.Villa) gameObject.AddComponent<VillaNight>().Begin(runner, live);
        }

        // Arka oda her evde vardır: iç duvardaki kapı ekran bir an kararıp o odaya geçirir.
        void BackDoor()
        {
            // Kapının duvardaki yeri; yaw: kapının önünde duranın geldiği yön (kapıdan odaya bakan).
            var (at, yaw) = kind switch { HomeKind.Small => (P(3.375f, .24f, -10.45f), -90f), HomeKind.Garden => (P(4.385f, .24f, -7.15f), -90f), _ => (P(-10.2f, .24f, -17.215f), 180f) };
            const float W = .9f, H = 2.12f;
            int wood = kind switch { HomeKind.Small => 0xd9c29a, HomeKind.Garden => 0xf0e4cc, _ => 0x5a3a2a };
            var frame = Group(live, "Arka oda kapısı", at, yaw);
            var leaf = Leaf(at + Quaternion.Euler(0, yaw, 0) * P(0, 0, .035f), yaw, W, H, wood, false);
            leaf.parent.name = "Arka oda kanadı";
            foreach (int s in new[] { -1, 1 }) Block(frame, P(s * (W / 2 + .035f), (H + .07f) / 2, .03f), P(.07f, H + .07f, .09f), Finish(Darker(wood, .72f), .4f), 0);
            Block(frame, P(0, H + .035f, .03f), P(W + .14f, .07f, .09f), Finish(Darker(wood, .72f), .4f), 0);
            var act = Spot("Arka oda", at + Quaternion.Euler(0, yaw, 0) * P(0, 1.1f, .1f), kind == HomeKind.Villa ? P(.95f, 2.1f, .3f) : P(.3f, 2.1f, .95f));
            act.Prompt = "Arka odaya geç";
            act.Blocked = () => Mine ? null : ForSale;
            act.Use = () =>
            {
                var stand = at + Quaternion.Euler(0, yaw, 0) * P(0, 0, .75f);
                BackRoom.Current.Come(kind, CityHomes.There(kind, stand.x, stand.y, stand.z), CityHomes.Turn(kind) + yaw);
            };
        }

        // ---------- Tabela ----------

        void Board()
        {
            var spec = CareerState.Homes[(int)kind];
            float x = kind switch { HomeKind.Small => 2.5f, HomeKind.Garden => 3.2f, _ => 4.2f };
            board = Group(live, "Satılık tabelası", P(x, .12f, .42f), 0);
            foreach (int s in new[] { -1, 1 }) Block(board, P(s * .52f, .92f, 0), P(.07f, 1.84f, .07f), Finish(0x6b4a30, .2f), 0);
            Soft(board, P(0, 1.42f, .05f), P(1.24f, .82f, .05f), .02f, Finish(0xf6f0de, .3f), "Levha");
            Box(board, P(0, 1.72f, .078f), P(1.18f, .2f, .008f), 0x1f6a50);
            Sign(board, "SATILIK", P(0, 1.72f, .086f), .15f, Color.white, 180);
            Sign(board, spec.Name.ToUpper(new System.Globalization.CultureInfo("tr-TR")), P(0, 1.50f, .08f), .10f, Rgb(0x2b2f33), 180);
            Sign(board, Interface.Cash(spec.Price), P(0, 1.31f, .08f), .16f, Rgb(0xa8231b), 180);
            Sign(board, "RICHCITY EMLAK", P(0, 1.12f, .08f), .07f, Rgb(0x1f6a50), 180);
            Blocker(board, P(0, .95f, 0), P(1.24f, 1.9f, .12f));
            var act = Spot("Satılık", P(x, 1.4f, .5f), P(1.3f, 1, .4f));
            act.transform.SetParent(board, true);
            act.Prompt = $"{spec.Name}  ·  {Interface.Cash(spec.Price)}";
            act.Use = () => runner.Ui.EstatePanel((int)kind);
        }
    }
}
