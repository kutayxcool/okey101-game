using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Otobüsle gidilen bir semt: kendi kökü, kapıları ve gökyüzü. Bütün noktalar ev kökünün yerelindedir.
    internal sealed class CareerScene
    {
        public Transform Root;
        public HouseLayout Layout;
        public SkyPlan Sky;
        public Vector3 Arrive;      // otobüsten inilen nokta (ayak hizası)
        public float ArriveYaw;
        public System.Action Entered;
    }

    /// <summary>
    /// Semtler arası geçiş. Evin sokağı, Çınaraltı, Beylerbeyi, Risk - Rich ve Fener Burnu RichCity'nin yollarıyla birbirine
    /// bağlıdır: arada yürünür ya da motorla gidilir, ekran kararmaz; yalnız görünmeyen semtler kapatılır. Hepsi kariyer
    /// açılırken kurulur. Otobüs, taksi ve H tuşu hızlı yoldur. Ayrı duran tek yer nezarethanedir.
    /// </summary>
    internal sealed class CareerPlaces
    {
        readonly CareerRunner runner;
        readonly Dictionary<CareerPlace, CareerScene> scenes = new();
        readonly List<GameObject> hidden = new();
        internal CareerPlace Current { get; private set; }
        internal CareerScene Scene => scenes[Current];

        /// <summary>Otobüsün gittiği semtler.</summary>
        internal static readonly CareerPlace[] Served = { CareerPlace.Home, CareerPlace.Beylerbeyi, CareerPlace.Meydan, CareerPlace.RiskRich, CareerPlace.Fener };

        internal CareerPlaces(CareerRunner owner, HouseLayout home)
        {
            runner = owner;
            var street = HouseMode.Root.Find("Mahalle");
            var stop = BusStop.Build(street, street.Find("Sokak ışıkları"), BusStop.Home, 90, "BİZİM SOKAK", CareerMode.OpenBus);
            scenes[CareerPlace.Home] = new CareerScene
            {
                Layout = home, Sky = owner.Sky.Home,
                Arrive = HouseMode.Root.InverseTransformPoint(stop.TransformPoint(new Vector3(1.1f, 0, .95f))), ArriveYaw = 118
            };
        }

        // ---------- Bağlı semtler ----------

        static readonly CareerPlace[] linked = { CareerPlace.Home, CareerPlace.Beylerbeyi, CareerPlace.Meydan, CareerPlace.RiskRich, CareerPlace.Fener };
        readonly bool[] shown = new bool[(int)CareerPlace.Cell + 1];
        Transform city, suns;                 // yollar, trafik ve motorlar; bütün semtlerin güneşleri
        internal Transform City => city;
        internal bool Joined => RichCity.Joined(Current);
        internal bool Shown(CareerPlace place) => shown[(int)place];
        internal SkyPlan SkyOf(CareerPlace place) => scenes[place].Sky;

        /// <summary>Bütün semtler kuruldu mu? O zamana kadar yükleme ekranı durur, oyuncu kıpırdamaz.</summary>
        internal bool Ready { get; private set; }

        /// <summary>
        /// Kariyer açılırken bir kez: yollar ve Boğaz mahallenin çevresine hemen, öteki semtler arkadan birer birer kurulur;
        /// aralarda yükleme ekranı ilerler.
        /// </summary>
        internal void Join()
        {
            float audit = SceneAudit.Spent;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            string times = "";
            void Lap(string name)
            {
                times += $", {name} {watch.ElapsedMilliseconds - (SceneAudit.Spent - audit):F0} ms";
            }
            city = CityRoads.Build(HouseMode.Root, runner);
            runner.Sky.AddLamps(city.Find("Sokak ışıkları"));
            Lap("yollar");
            CityCoast.Build(city);
            runner.Sky.AddLamps(CityCoast.Lamps);
            suns = Root(city, "Güneşler");
            Gather(scenes[CareerPlace.Home].Sky);
            shown[(int)CareerPlace.Home] = true;
            Lap("Boğaz");
            Stream(true);
            Idle(true);
            runner.StartCoroutine(Rest());
            System.Collections.IEnumerator Rest()
            {
                for (int i = 1; i < linked.Length; i++)
                {
                    var place = linked[i];
                    runner.Ui.CityLoading((i + 1f) / (linked.Length + 1), CareerState.PlaceNames[(int)place] + " kuruluyor", scenes.ContainsKey);
                    yield return null;
                    yield return null;
                    audit = SceneAudit.Spent;
                    watch.Restart();
                    Construct(place);
                    Lap(place.ToString());
                }
                runner.Ui.CityLoading(1, "Hazır", scenes.ContainsKey);
                Ready = true;
                Idle(false);
                if (Joined) Stream(true);
                Debug.Log($"OKEY kariyer şehir kuruldu{times}; dokular {StreetKit.TexSpent:F0} ms, birleştirme {PlaceKit.WeldSpent:F0} ms");
                // Gizlenen semtlerin ilk kareleri perdenin arkasında geçsin.
                for (int i = 0; i < 3; i++) yield return null;
                yield return runner.Ui.CityLoaded();
            }
        }

        // Yükleme ekranı dururken yürünmez, bir şeye dokunulmaz.
        static void Idle(bool on)
        {
            HouseMode.Walker.InputEnabled = !on && !HouseInteraction.Instance.Busy;
            HouseInteraction.Idle = on;
        }

        // Güneşler semtle birlikte kapanmasın: uzaktan yaklaşırken ışık semt görünmeden önce dönmeye başlar.
        void Gather(SkyPlan sky)
        {
            foreach (var sun in sky.Suns) sun.transform.SetParent(suns, true);
        }

        static Vector3 Feet => HouseMode.Root.InverseTransformPoint(HouseMode.Walker.transform.position);

        /// <summary>Gezinirken her karede: sınır geçilince semt değişir, görünmeyen semtler kapanır, gökler karışır.</summary>
        internal void Tick()
        {
            if (!Joined) return;
            var p = Feet;
            var now = RichCity.District(Current, p.x, p.z);
            if (now != Current && CareerMode.State.Stroll(now))
            {
                Current = now;
                runner.Home.Moved();
                runner.MoneyChanged();
            }
            Stream(false);
        }

        void Stream(bool at)
        {
            var p = Feet;
            // Beylerbeyi'nin gizli katı penceresizdir: orada yalnız o semt açık kalır.
            bool buried = Current == CareerPlace.Beylerbeyi && p.y < Beylerbeyi.Offset.y - 2.8f;
            foreach (var place in linked)
            {
                if (!scenes.ContainsKey(place)) continue;
                bool was = shown[(int)place];
                Show(place, place == Current || !buried && Seen(place, p.x, p.z, at ? 0 : was ? 6 : 0));
                scenes[place].Sky.Want = RichCity.Share(place, p.x, p.z);
            }
            bool sea = !buried && (p.z > -40 || p.x > 96 && p.z > -110);
            if (CityCoast.Root.gameObject.activeSelf != sea) CityCoast.Root.gameObject.SetActive(sea);
            runner.Sky.Mix(scenes[Current].Sky, at);
        }

        // Semt bu noktadan görünebilir mi? Sokakların iki yanını evler kapatır; kural hangi yoldan bakıldığına göredir. pay: açıkken geç kapanır.
        static bool Seen(CareerPlace place, float x, float z, float pad) => place switch
        {
            CareerPlace.Home => !(x < -31 - pad && z < -76 - pad || x > 8 + pad && z < -120 - pad || x > 96 + pad && z < 36 - pad || x < -36 - pad && z > 88 + pad),
            CareerPlace.Meydan => z < -134 + pad && x < 60 + pad,
            CareerPlace.RiskRich => z < -134 + pad && z > -174 - pad && x > -76 - pad || x > 96 - pad && z < -50 + pad,
            CareerPlace.Beylerbeyi => z > 60 - pad,
            CareerPlace.Fener => z > 60 - pad || x > 96 - pad && z > -24 - pad,
            _ => false
        };

        void Show(CareerPlace place, bool on)
        {
            if (shown[(int)place] == on) return;
            shown[(int)place] = on;
            if (place != CareerPlace.Home) scenes[place].Root.gameObject.SetActive(on);
            else if (on) ShowHome();
            else { HouseMode.QuietTv(); HideHome(); }
        }

        // ---------- Geçiş ----------

        CareerScene Construct(CareerPlace place)
        {
            if (!scenes.TryGetValue(place, out var scene))
            {
                scene = scenes[place] = place switch
                {
                    CareerPlace.Beylerbeyi => Beylerbeyi.Build(HouseMode.Root, runner),
                    CareerPlace.RiskRich => RiskRich.Build(HouseMode.Root, runner),
                    CareerPlace.Meydan => Meydan.Build(HouseMode.Root, runner),
                    CareerPlace.Fener => Fener.Build(HouseMode.Root, runner),
                    CareerPlace.Cell => Nezarethane.Build(HouseMode.Root, runner),
                    _ => throw new System.ArgumentOutOfRangeException(nameof(place))
                };
                runner.Sky.Add(scene.Sky);
                if (RichCity.Joined(place)) Gather(scene.Sky);
                HouseInteraction.Instance.Bind(scene.Layout);
                runner.Home.Park(place, scene.Root);
                runner.Venues.Arrived(place);
                runner.Story.Arrived(place, scene.Root);
                shown[(int)place] = true;
            }
            return scene;
        }

        /// <summary>Verilen semti açar ve oyuncuyu durağa (ya da sabahsa eve) koyar.</summary>
        internal void Enter(CareerPlace place, bool wake = false)
        {
            CityRides.Current?.Drop();
            if (TownLift.On) TownLift.Current.Leave();
            var scene = Construct(place);
            bool near = RichCity.Joined(place);
            if (Current != place)
            {
                if (Current == CareerPlace.Home) HouseMode.LeaveHome();
                if (Joined && !near)
                {
                    foreach (var p in linked) Show(p, false);
                    city.gameObject.SetActive(false);
                }
                else if (!Joined) scenes[Current].Root.gameObject.SetActive(false);
                if (near) city.gameObject.SetActive(true);
                else scene.Root.gameObject.SetActive(true);
                Current = place;
                runner.Home.Moved();
            }
            if (near) Show(place, true); // ayak basılacak zemin önce açılsın
            if (wake) HouseMode.Walker.TeleportView(scene.Layout.Spawn + Vector3.up * 1.62f, new Vector3(8, scene.Layout.SpawnYaw, 0));
            else HouseMode.Walker.TeleportView(scene.Arrive + Vector3.up * 1.62f, new Vector3(4, scene.ArriveYaw, 0));
            Physics.SyncTransforms();
            runner.Sky.Use(scene.Sky);
            if (near) Stream(true);
            scene.Entered?.Invoke();
        }

        /// <summary>Bağlı semtlerden birinde, verilen yerde gözünü açar.</summary>
        internal void WakeAt(CareerPlace place, Vector3 at, float yaw)
        {
            Enter(place, true);
            HouseMode.Walker.TeleportView(at + Vector3.up * 1.62f, new Vector3(6, yaw, 0));
            Physics.SyncTransforms();
            Stream(true);
        }

        // Evin parçaları kökün doğrudan çocuklarıdır; oyuncu dışında açık olanlar gizlenir ve dönüşte açılır.
        void HideHome()
        {
            foreach (Transform t in HouseMode.Root)
            {
                // Yürüyen, şehir ve oyuncunun üstündeki hâller her semtte açık kalır.
                if (t == HouseMode.Walker.transform || t == city || CareerTrips.Current && t == CareerTrips.Current.transform || !t.gameObject.activeSelf || IsScene(t)) continue;
                hidden.Add(t.gameObject);
                t.gameObject.SetActive(false);
            }
        }

        void ShowHome()
        {
            foreach (var t in hidden) if (t) t.SetActive(true);
            hidden.Clear();
        }

        bool IsScene(Transform t)
        {
            foreach (var s in scenes.Values) if (s.Root == t) return true;
            return false;
        }
    }

    // Belediye otobüs durağı: cam sığınak, bank, levha, sefer çizelgesi. Yerel +Z yola bakar.
    internal static class BusStop
    {
        internal static readonly Vector3 Home = new(-16.42f, .12f, 4.6f); // sokağın uzayında, evin karşı kaldırımı

        internal static Transform Build(Transform p, Transform lights, Vector3 at, float yaw, string name, System.Action use)
        {
            const int Frame = 0x2e4d63, Panel = 0x1f5f94;
            var s = HouseRoom.Group(p, "Otobüs durağı", at, yaw);
            var metal = PlaceKit.Finish(Frame, .55f, .2f);
            void Bar(Vector3 c, Vector3 size) => Block(s, c, size, metal, Frame);
            // Dört direk, saçak, arka ve yan camlar.
            foreach (int x in new[] { -1, 1 })
            {
                Bar(new(x * 1.42f, 1.18f, -.42f), new(.07f, 2.36f, .07f));
                Bar(new(x * 1.42f, 1.18f, .3f), new(.06f, 2.36f, .06f));
                Bar(new(x * 1.42f, 2.33f, -.06f), new(.05f, .06f, .66f));
                Bar(new(x * 1.42f, .32f, -.06f), new(.04f, .04f, .66f));
            }
            Bar(new(0, 2.33f, -.42f), new(2.8f, .06f, .05f));
            Bar(new(0, .32f, -.42f), new(2.8f, .04f, .04f));
            Bar(new(0, 1.18f, -.42f), new(.04f, 1.98f, .04f));
            var roof = Block(s, new(0, 2.43f, .06f), new(3.16f, .07f, 1.28f), metal, Frame);
            roof.localEulerAngles = new(-4, 0, 0);
            Box(s, new(0, 2.44f, .705f), new(3.0f, .2f, .03f), Panel);
            StreetKit.Sign(s, name, new(0, 2.44f, .725f), .13f, Color.white, 180);
            var glass = Bootstrap.Current.glass;
            void Pane(Vector3 c, Vector3 size)
            {
                if (glass) Block(s, c, size, glass, 0x2d3440);
            }
            Pane(new(-.71f, 1.32f, -.42f), new(1.34f, 1.94f, .012f));
            Pane(new(.71f, 1.32f, -.42f), new(1.34f, 1.94f, .012f));
            Pane(new(-1.42f, 1.32f, -.06f), new(.012f, 1.94f, .62f));
            // Bank: üç çıta oturak, iki ayak.
            for (int i = 0; i < 3; i++) Block(s, new(-.2f, .46f, -.27f + i * .13f), new(2.0f, .035f, .11f), PlaceKit.Finish(0x9a6a3c, .35f), 0x9a6a3c);
            foreach (int x in new[] { -1, 1 }) Bar(new(-.2f + x * .85f, .23f, -.14f), new(.05f, .44f, .34f));
            // Sefer çizelgesi ve hat haritası, sağ yan panelde.
            var board = Box(s, new(1.42f, 1.32f, -.06f), new(.05f, 1.5f, .58f), 0xe9ecec);
            board.GetComponent<Collider>().enabled = true;
            Box(s, new(1.392f, 1.9f, -.06f), new(.008f, .24f, .5f), Panel);
            StreetKit.Sign(s, "SEFERLER", new(1.386f, 1.9f, -.06f), .085f, Color.white, 90);
            StreetKit.Sign(s, "Bizim Sokak\n\nBeylerbeyi\n\nÇınaraltı\n\nRisk - Rich\n\nFener Burnu", new(1.386f, 1.40f, -.1f), .050f, new Color(.1f, .16f, .22f), 90);
            Box(s, new(1.392f, 1.40f, .13f), new(.006f, .70f, .016f), 0xc23a2e);
            for (int i = 0; i < 5; i++) Disc(s, new(1.388f, 1.73f - i * .165f, .13f), .05f, .008f, 0xc23a2e).localEulerAngles = new(0, 0, 90);
            // Kaldırım kenarında durak levhası.
            Disc(s, new(1.75f, 1.3f, .52f), .06f, 2.6f, 0x9aa0a4);
            var sign = Box(s, new(1.75f, 2.36f, .52f), new(.5f, .62f, .04f), Panel);
            foreach (int f in new[] { -1, 1 })
            {
                Box(s, new(1.75f, 2.45f, .52f + f * .022f), new(.3f, .24f, .006f), 0xf4f4f0);
                Box(s, new(1.75f, 2.47f, .52f + f * .026f), new(.24f, .1f, .004f), 0x24506f);
                foreach (int w in new[] { -1, 1 }) Disc(s, new(1.75f + w * .08f, 2.35f, .52f + f * .026f), .05f, .006f, 0x202020).localEulerAngles = new(90, 0, 0);
                StreetKit.Sign(s, "DURAK", new(1.75f, 2.2f, .52f + f * .026f), .1f, Color.white, f > 0 ? 180 : 0);
            }
            sign.name = "Durak levhası";
            StreetKit.Blocker(s, new(0, 1.2f, -.42f), new(2.9f, 2.4f, .1f));
            StreetKit.Blocker(s, new(-1.42f, 1.2f, -.06f), new(.1f, 2.4f, .7f));
            StreetKit.Blocker(s, new(-.2f, .3f, -.14f), new(2.0f, .5f, .42f));
            StreetKit.Blocker(s, new(1.75f, 1.2f, .52f), new(.12f, 2.4f, .12f));
            // Saçak altı ışığı karanlıkta yanar.
            Box(s, new(0, 2.375f, 0), new(1.3f, .03f, .08f), 0xf2fbff, true);
            var lamp = HouseRoom.Lamp(lights, lights.InverseTransformPoint(s.TransformPoint(new Vector3(0, 2.2f, .2f))), 3.2f, new Color(.86f, .95f, 1), 4.6f);
            lamp.name = "Durak ışığı";
            // Durağın tamamına bakıp E'ye basılır.
            var hit = s.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new(.16f, 1.25f, .05f);
            hit.size = new(3.5f, 2.6f, 1.1f);
            var act = s.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => CareerMode.State.OwnsCar ? "Arabana bin" : CareerMode.State.BusRuns ? "Otobüse bin" : "Gece taksisi çağır";
            act.Use = use;
            return s;
        }
    }
}
