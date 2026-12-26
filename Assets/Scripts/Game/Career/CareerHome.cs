using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Kariyerde evin hâli: alınan eşya kurulur ve eskisi kalkar, hacze gideni eski hâline döner. Telefon sehpası,
    // evcil hayvanlar ve oyuncunun arabası da buradadır.
    internal sealed class CareerHome : MonoBehaviour
    {
        CareerRunner runner;
        HouseLayout layout;
        HouseTv tv;
        Transform goods;
        readonly Dictionary<int, Transform> built = new();
        readonly Dictionary<CareerPlace, Transform> cars = new();
        readonly HashSet<int> shown = new();
        // Misafirlikte evin eşyası, döşemesi ve kupaları ev sahibinindir.
        static CareerState S => CareerMode.HomeState;

        /// <summary>Kedinin uyuduğu yerin yüksekliği: eski kanepede çamaşır yığınının üstü.</summary>
        internal float SofaTop => S.Owns(CareerGoods.Sofa) ? .50f : .61f;
        internal HomeDecor Decor { get; private set; }
        TrophyCase cups;
        internal void Trophies() { if (cups) cups.Refresh(); }
        internal HomePet Pet(int id) => built.TryGetValue(id, out var t) && t ? t.GetComponent<HomePet>() : null;

        internal void Init(CareerRunner owner, HouseLayout home)
        {
            runner = owner;
            layout = home;
            tv = home.TvScreen.GetComponent<HouseTv>();
            goods = Root(HouseMode.Root, "Ev eşyaları");
            Decor = HomeDecor.Create(goods, home);
            BackRoom.Current.Init(owner, Decor);
            Phone(Decor.Anchor(HomePieces.Phone));
            cups = TrophyCase.Build(Decor.Anchor(HomePieces.Trophies), owner);
            Park(CareerPlace.Home, HouseMode.Root.Find("Mahalle"));
            if (CareerMode.InTown) Guests();
            Refresh();
        }

        bool invited;
        /// <summary>Arkadaşlar gelebilir: mutfak masasında oyun kurulur.</summary>
        internal void Guests()
        {
            if (invited) return;
            invited = true;
            GameTable();
        }

        // ---------- Evde oyun masası ----------

        static readonly Vector3 Play = new(2.78f, 0, -1.5f); // mutfağın ortası
        readonly List<GameObject> pushed = new();

        // Ortak mahallede mutfak masasında arkadaşlarla oynanır: oyun masası mutfağın ortasına kurulur, eşya kenara çekilir.
        void GameTable()
        {
            var hit = Root(Decor.Anchor(HomePieces.Dining), "Oyun kur", new(0, .84f, 0)).gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.size = new(1.0f, .34f, .8f);
            int index = runner.Place(new CareerTable
            {
                Game = Okey.Core.RoomRules.Okey, Venue = CareerVenue.Ev, Spot = hit.transform, At = Play, Yaw = 0, Clear = seated =>
                {
                    foreach (var g in pushed) if (g) g.SetActive(true);
                    pushed.Clear();
                    if (!seated) return;
                    foreach (var body in Decor.Bodies)
                    {
                        var at = HouseMode.Root.InverseTransformPoint(body.transform.position) - Play;
                        if (!body.gameObject.activeSelf || Mathf.Abs(at.y) > 1.2f || new Vector2(at.x, at.z).magnitude > 1.95f) continue;
                        pushed.Add(body.gameObject);
                        body.gameObject.SetActive(false);
                    }
                }
            });
            var act = hit.gameObject.AddComponent<HouseInteractable>();
            act.Available = () => TownLife.On;
            act.DynamicPrompt = () => TownLife.On && TownLife.Current.At(CareerPlace.Home, Play) is { } open
                ? $"{TownLife.Current.NameOf(open.owner)} seni {Okey.Core.RoomRules.GameNames[open.game]} masasına bekliyor" : "Arkadaşlarla oyun kur";
            act.Use = () => { if (!runner.Busy) runner.Ui.HomeGames(index); };
        }

        // ---------- Eşyalar ----------

        /// <summary>Evi, sahip olunan eşyalarla eşitler. again: başka semtten dönüşte her parça yeniden uygulanır.</summary>
        internal void Refresh(bool again = false)
        {
            for (int id = 0; id < CareerGoods.All.Length; id++)
            {
                bool own = id == CareerGoods.Car ? CareerMode.State.OwnsCar : S.Owns(id);
                if (own == shown.Contains(id) && !again) continue;
                Apply(id, own);
                if (own) shown.Add(id); else shown.Remove(id);
            }
            Decor.Refresh();
            bool set = S.Owns(CareerGoods.Tv);
            if (tv) tv.Fit(set ? Decor.Carry(HomePieces.Tv, HomeKit.TvScreenAt) : (Vector3?)null, set ? HomeKit.TvSize : layout.TvScreenSize);
        }

        internal bool Inside => !CareerMode.Guest && CareerMode.State.Place == CareerPlace.Home && HomeDecor.Inside(HouseMode.Root.InverseTransformPoint(HouseMode.Eye.transform.position));

        /// <summary>Evin içindeyken düzenleme ekranını açar.</summary>
        internal DecorEditor Decorate()
        {
            if (runner.Busy || !Inside) return null;
            HouseInteraction.Instance.Stand();
            return DecorEditor.Begin(new HomeSite(Decor), runner);
        }

        /// <summary>Semt değişti: araba yalnız bulunulan semtin durağında görünür.</summary>
        internal void Moved()
        {
            foreach (var (place, car) in cars) if (car) car.gameObject.SetActive(CareerMode.State.OwnsCar && place == CareerMode.State.Place);
        }

        void Apply(int id, bool own)
        {
            // Oturulan koltuk ya da yatılan yatak altından alınmasın.
            if (HouseInteraction.Instance && HouseInteraction.Instance.Busy && own != shown.Contains(id)) HouseInteraction.Instance.Stand();
            foreach (var (which, set) in layout.Goods) if (which == id) set(own);
            if (id == CareerGoods.Car)
            {
                Moved();
                return;
            }
            if (own && !built.ContainsKey(id))
            {
                float from = Time.realtimeSinceStartup;
                built[id] = Make(id);
                Debug.Log($"OKEY kariyer eşya {CareerGoods.All[id].Name} {(Time.realtimeSinceStartup - from) * 1000:F0} ms");
            }
            if (built.TryGetValue(id, out var t)) t.gameObject.SetActive(own);
        }

        Transform Make(int id)
        {
            if (id is CareerGoods.Cat or CareerGoods.Dog) return HomePet.Build(goods, this, id == CareerGoods.Dog).transform;
            var d = new HouseLayout();
            var t = HomeKit.Build(id, goods, layout, d);
            // Taşınabilen parçalar kendi içinde birleşir.
            var loose = HomeDecor.Loose(t, id);
            if (id is not (CareerGoods.Stereo or CareerGoods.Walls or CareerGoods.Wiring))
            {
                var apart = new List<Transform>(d.CabinetDoors);
                apart.AddRange(loose);
                Weld(t, 0, apart.ToArray());
                foreach (var part in loose) Weld(part, 0);
            }
            HouseInteraction.Instance.Bind(d);
            Decor.Gather(t, id);
            if (d.TvBody) HouseInteraction.Instance.BindTv(d.TvBody);
            return t;
        }

        internal void Stroked(bool dog)
        {
            if (CareerMode.Guest) { runner.Ui.Toast(dog ? "Köpek kuyruğunu salladı." : "Kedi mırıldandı."); return; }
            if (S.StrokePet() == 0) return;
            runner.MoneyChanged();
            runner.Ui.Toast((dog ? "Köpek" : "Kedi") + " bugün ilk kez sevildi: +1 ün.");
        }

        // ---------- Telefon ve katalog ----------

        void Phone(Transform p)
        {
            Vector3 P(float x, float y, float z) => new(x, y, z);
            var s = Group(p, "Telefon sehpası", Vector3.zero);
            var wood = Finish(0x4a2c1a, .45f);
            Soft(s, P(0, .70f, 0), P(.62f, .03f, .36f), .01f, wood);
            Soft(s, P(0, .62f, 0), P(.56f, .12f, .32f), .008f, wood);
            Ball(s, P(0, .62f, .168f), Vector3.one * .024f, 0xd2a142);
            Soft(s, P(0, .20f, 0), P(.54f, .02f, .30f), .008f, wood);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Block(s, P(x * .26f, .29f, z * .14f), P(.035f, .58f, .035f), wood, 0x4a2c1a);
            for (int i = 0; i < 3; i++) Box(s, P(.05f - i * .01f, .222f + i * .022f, 0), P(.22f, .02f, .28f), new[] { 0xd8c89a, 0x8a2f2a, 0x2f5f8a }[i]).localEulerAngles = P(0, i * 5, 0);
            // Kadranlı telefon.
            var phone = Group(s, "Telefon", P(-.16f, .715f, .0f), 12);
            var red = Finish(0x9c1c1c, .75f);
            Put(phone, "Gövde", Loft((-.105f, .095f, 0, .035f, 5), (-.085f, .085f, 0, .055f, 4), (-.045f, .062f, 0, .085f, 3.5f), (.045f, .062f, 0, .085f, 3.5f), (.085f, .085f, 0, .055f, 4), (.105f, .095f, 0, .035f, 5)), red);
            var dial = Root(phone, "Kadran", P(0, .058f, .062f));
            dial.localEulerAngles = P(52, 0, 0);
            Disc(dial, default, .092f, .008f, 0xe9e2d0);
            Disc(dial, P(0, .006f, 0), .078f, .005f, 0x1c1c1e);
            Disc(dial, P(0, .010f, 0), .034f, .004f, 0xe9e2d0);
            for (int i = 0; i < 10; i++) Disc(dial, P(.028f * Mathf.Sin(i * .52f - 2.2f), .0092f, .028f * Mathf.Cos(i * .52f - 2.2f)), .012f, .002f, 0xe9e2d0);
            Put(phone, "Ahize", Tube(Smooth(4, P(-.10f, .098f, 0), P(-.07f, .118f, 0), P(0, .124f, 0), P(.07f, .118f, 0), P(.10f, .098f, 0)), .015f, 9), red);
            foreach (int x in new[] { -1, 1 }) Disc(phone, P(x * .10f, .090f, 0), .054f, .028f, 0x9c1c1c).GetComponent<Renderer>().sharedMaterial = red;
            // Açık katalog: iki sayfa, renkli kareler.
            var book = Group(s, "Katalog", P(.15f, .717f, .02f), -9);
            foreach (int x in new[] { -1, 1 })
            {
                Box(book, P(x * .075f, .006f, 0), P(.148f, .010f, .20f), 0xf4efe2).localEulerAngles = P(0, 0, x * -3);
                for (int i = 0; i < 4; i++) Box(book, P(x * .075f + (i % 2 - .5f) * .062f, .0135f, .035f - i / 2 * .085f), P(.050f, .002f, .052f), new[] { 0x2a5f5c, 0xb8402e, 0x35546e, 0xc8912f }[(i + (x + 1)) % 4]).localEulerAngles = P(0, 0, x * -3);
            }
            Weld(s, 0);
            StreetKit.Sign(s, "KATALOG", P(.15f, .738f, .118f), .02f, new Color(.6f, .1f, .1f), 180).transform.localEulerAngles = P(90, 171, 0);
            StreetKit.Blocker(s, P(0, .36f, 0), P(.62f, .72f, .36f));
            var hit = Root(s, "Telefona bak", P(0, .84f, .02f)).gameObject.AddComponent<BoxCollider>();
            hit.size = P(.62f, .30f, .38f);
            hit.isTrigger = true;
            var act = hit.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = "Katalogdan sipariş ver";
            act.DynamicPrompt = () => CareerMode.Guest ? "Arkadaşının kataloğu" : act.Prompt;
            act.Use = () => { if (!runner.Busy && !CareerMode.Guest) runner.Ui.CareerCatalog(0); };
        }

        // ---------- Araba ----------

        /// <summary>Semtin durağının yanına oyuncunun arabasını koyar; alınana kadar görünmez.</summary>
        internal void Park(CareerPlace place, Transform scene)
        {
            Transform stop = null;
            foreach (var t in scene.GetComponentsInChildren<Transform>(true)) if (t.name == "Otobüs durağı") { stop = t; break; }
            if (!stop) return;
            float x = place switch { CareerPlace.Home => 5.4f, CareerPlace.Beylerbeyi => 5.4f, _ => 5.3f };
            var spot = Root(stop, "Araba yeri", new(x, -.12f, 1.9f));
            var car = Automobile(spot, Vector3.zero, 0, 0x2c5a86, CarStyle.Hatch);
            var hit = car.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new(0, .8f, 0);
            hit.size = new(4.3f, 1.6f, 2.1f);
            var act = car.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = "Arabana bin";
            act.Use = CareerMode.OpenBus;
            cars[place] = spot;
            Moved();
        }
    }
}
