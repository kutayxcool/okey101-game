using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Oyuncunun mekânlarını semtlere bağlar: satılık levhaları, satın alma, benzetimin yürütülmesi, haberler, kendi
    // masasında oyun. Kurallar Okey.Core.Career.Venue'dedir.
    internal sealed class CareerVenues : MonoBehaviour
    {
        // Kurulmuş bir mekân: kıraathane sokakta, kahvehane meydanda, kumarhane Fener Burnu'ndadır.
        sealed class Site { public Venue V; public OwnShop Shop; public OwnService Service; public Palace House; public PalaceWork Work; }

        CareerRunner runner;
        CareerState S => CareerMode.State;
        Interface Ui => runner.Ui;
        readonly Dictionary<VenueKind, Site> sites = new();
        /// <summary>Bulunulan semtteki mekânımız; yoksa null.</summary>
        internal OwnShop Shop => sites.TryGetValue(KindAt(S.Place), out var s) ? s.Shop : null;
        internal Palace House => sites.TryGetValue(KindAt(S.Place), out var s) ? s.House : null;
        internal PalaceWork Work => sites.TryGetValue(KindAt(S.Place), out var s) ? s.Work : null;
        internal OwnService Service => sites.TryGetValue(KindAt(S.Place), out var s) ? s.Service : null;
        readonly List<(Transform board, VenueKind kind, int shop)> boards = new();
        CareerTable table;                 // oyun kurulan masa: yeri ve oyunu her seferinde değişir
        int tableIndex = -1;
        DecorBody seat;

        internal static VenueKind KindAt(CareerPlace place) => place switch { CareerPlace.Meydan => VenueKind.Kahvehane, CareerPlace.Fener => VenueKind.Kumarhane, _ => VenueKind.Kiraathane };
        static bool Stands(VenueKind kind) => kind switch { VenueKind.Kahvehane => Meydan.Root, VenueKind.Kumarhane => Fener.Root, _ => true }; // semti kuruldu mu?

        internal void Init(CareerRunner owner)
        {
            runner = owner;
            Sale();
            Open(VenueKind.Kiraathane);
            Parlak.Begin(runner);
        }

        /// <summary>Semt ilk kez kuruldu: oradaki mekânımız ya da satılık levhası yerine konur.</summary>
        internal void Arrived(CareerPlace place)
        {
            if (place == CareerPlace.Fener)
            {
                Gate();
                Boards();
                Open(VenueKind.Kumarhane);
                if (TownLife.On) Mirror(TownLife.Current.Shops);
            }
            if (place != CareerPlace.Meydan) return;
            TitleStage.Begin(runner);
            Board(VenueKind.Kahvehane, 0, HouseRoom.Group(Meydan.Root, "Satılık", Vector3.zero), "devren kahvehane");
            Boards();
            Open(VenueKind.Kahvehane);
            if (TownLife.On) Mirror(TownLife.Current.Shops);
        }

        // ---------- Satılık levhaları ----------

        void Sale()
        {
            var street = HouseMode.Root.Find("Mahalle");
            for (int i = 0; i < StreetBuilder.Lots.Length; i++)
                Board(VenueKind.Kiraathane, i, HouseRoom.Group(street, "Satılık", new(-6.1f, .12f, StreetBuilder.Lots[i].z), -90), "devren kıraathane");
            Boards();
        }

        // Kepenge asılı branda: kırmızı zemin, beyaz yazı.
        void Board(VenueKind kind, int shop, Transform g, string what)
        {
            boards.Add((g, kind, shop));
            var spec = VenueSpec.All[(int)kind].Shops[shop];
            float x = kind == VenueKind.Kahvehane ? -1.2f : (spec.Split + spec.Right) / 2;
            PlaceKit.Soft(g, new(x, 1.72f, .10f), new(2.7f, 1.06f, .02f), .008f, PlaceKit.Finish(0xf4ecd8, .2f));
            PlaceKit.Soft(g, new(x, 1.72f, .114f), new(2.58f, .94f, .012f), .006f, PlaceKit.Finish(0xb01c20, .3f));
            StreetKit.Sign(g, "SATILIK", new(x, 1.90f, .124f), .36f, new Color(1, .95f, .84f), 180);
            StreetKit.Sign(g, what, new(x, 1.58f, .124f), .15f, new Color(1, .90f, .70f), 180);
            StreetKit.Sign(g, Interface.Cash(VenueSpec.All[(int)kind].Price), new(x, 1.38f, .124f), .15f, new Color(1, .84f, .40f), 180);
            foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Ball(g, new(x + s * 1.28f, 1.72f + k * .47f, .118f), Vector3.one * .03f, 0xd8b060);
            var box = g.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(x, 1.4f, .2f);
            box.size = new Vector3(3.2f, 2.4f, .5f);
            var act = g.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = "Satılık dükkâna bak";
            act.Use = () => { if (!runner.Busy) Ui.VenueBuyPanel(kind, shop); };
        }

        // Mühürlü sarayın kapısındaki satış ilanı.
        void Gate()
        {
            var g = HouseRoom.Group(Fener.Root, "Satış ilanı", new(0, 0, .12f));
            boards.Add((g, VenueKind.Kumarhane, 0));
            PlaceKit.Soft(g, new(0, 2.42f, 0), new(1.7f, .92f, .03f), .01f, PlaceKit.Finish(0xf4ecd8, .2f));
            StreetKit.Sign(g, "SAHİBİNDEN", new(0, 2.66f, .02f), .17f, new Color(.55f, .08f, .1f), 180);
            StreetKit.Sign(g, "deniz sarayı", new(0, 2.46f, .02f), .12f, new Color(.18f, .16f, .14f), 180);
            StreetKit.Sign(g, Interface.Cash(VenueSpec.All[(int)VenueKind.Kumarhane].Price), new(0, 2.22f, .02f), .19f, new Color(.62f, .42f, .08f), 180);
            var box = g.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0, 1.7f, .3f);
            box.size = new Vector3(4.6f, 3.2f, .6f);
            var act = g.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = "Satılık saraya bak";
            StreetBuilder.SetLayer(g, StreetBuilder.Outside);
            act.Use = () => { if (!runner.Busy) Ui.VenueBuyPanel(VenueKind.Kumarhane, 0); };
        }

        void Boards()
        {
            foreach (var (b, kind, shop) in boards) if (b) b.gameObject.SetActive(S.VenueOf(kind) == null && !(TownLife.On && TownLife.Current.Taken(kind, shop) != null));
        }

        internal void Buy(VenueKind kind, int shop, int title) => Notary(kind, shop, title, (out string why) => Grant(kind, shop, title, out why), null);

        /// <summary>Ortakların payı yattı: fiyatın tamamı ödenir, mekân kurucunun üstüne geçer.</summary>
        internal void BuyShared(VenueKind kind, int shop, int title, int[] partners, string[] names, long paid, System.Action failed) =>
            Notary(kind, shop, title, (out string why) =>
            {
                var v = S.BuyShared(kind, shop, title, partners, names, paid, out why);
                if (v == null) { failed(); return null; }
                Boards();
                Open(kind);
                TownLife.Current.PublishShops(true);
                return v;
            }, string.Join(", ", names));

        delegate Venue Signing(out string why);

        void Notary(VenueKind kind, int shop, int title, Signing sign, string with)
        {
            if (runner.Busy) return;
            StartCoroutine(Deal());

            System.Collections.IEnumerator Deal()
            {
                runner.Hold(true);
                if (TownLife.On && TownLife.Current.Taken(kind, shop) is { } quick)
                {
                    runner.Hold(false);
                    Ui.Toast($"Geç kaldın, burayı {TownLife.Current.NameOf(quick.owner)} aldı.");
                    yield break;
                }
                yield return Ui.CareerFade(1, .8f, $"Noterde imzalar atılıyor…\n{VenueSpec.All[(int)kind].Titles[title]}");
                var v = sign(out var why);
                if (v != null)
                {
                    CareerMode.Save();
                    runner.MoneyChanged();
                    ScreenSound.Play("kazan1", .7f);
                    Debug.Log($"OKEY mekân alındı {v.Name} dükkân={shop} para={S.Money}");
                }
                for (int i = 0; i < 4; i++) yield return null;
                yield return new WaitForSecondsRealtime(.5f);
                yield return Ui.CareerFade(0, .8f);
                runner.Hold(false);
                Ui.Toast(v == null ? why : $"{v.Name} artık {(with == null ? "senin" : $"{with} ile senin")}! Kapıdaki levhayı çevirince açılır. Telefonda “Mekânlarım” seni bekliyor.");
                if (!S.FinaleReady) yield break;
                yield return new WaitForSecondsRealtime(3.2f);
                runner.Finale();
            }
        }

        /// <summary>Karartmasız satın alma (denemeler de bunu çağırır).</summary>
        internal Venue Grant(VenueKind kind, int shop, int title, out string why)
        {
            var v = S.BuyVenue(kind, shop, title, out why);
            if (v == null) return null;
            Boards();
            Open(kind);
            return v;
        }

        // ---------- Dükkân ----------

        void Open(VenueKind kind)
        {
            var v = S.VenueOf(kind);
            if (v == null || !Stands(kind)) return;
            if (kind == VenueKind.Kumarhane)
            {
                var house = sites[kind] = new Site { V = v, House = Palace.Open(v) };
                house.House.Life = PalaceLife.Begin(house.House);
                house.Work = PalaceWork.Begin(house.House, runner);
                EnsureTable();
                return;
            }
            var site = sites[kind] = new Site { V = v, Shop = OwnShop.Open(v) };
            site.Shop.Life = OwnLife.Begin(site.Shop);
            site.Shop.Life.Redress();
            site.Service = OwnService.Begin(site.Shop, runner);
            site.Shop.Life.Soiled = site.Service.Dirty;
            OwnPost.Begin(site.Shop, runner);
            if (site.Shop.Cafe) OwnDen.Begin(site.Shop, runner);
            if (site.Shop.Door) site.Shop.Plate.Snap(v.D.open);
            EnsureTable();
        }

        /// <summary>Donanım ya da yeni yer alındı: dükkân baştan kurulur. Semti henüz kurulmamışsa ilk gidişte yeni hâliyle kurulur.</summary>
        internal void Rebuilt(Venue v = null)
        {
            var site = v == null ? Here : sites.TryGetValue((VenueKind)v.D.kind, out var s) ? s : null;
            if (site == null) return;
            if (site.House) site.House.Rebuild();
            else
            {
                site.Shop.Rebuild();
                site.Shop.Blackout(site.V.Dark);
            }
            Arranged(site);
        }

        /// <summary>Ortak dünyada arkadaş bir dükkânı değiştirdi: yeni alınan kurulur, eşyası değişenin yalnız eşyası yenilenir.</summary>
        internal void Reshaped(Dictionary<int, bool> which)
        {
            Boards();
            foreach (var kind in new List<VenueKind>(sites.Keys)) if (S.VenueOf(kind) != sites[kind].V) { Raze(sites[kind]); sites.Remove(kind); }
            foreach (var v in S.Venues)
            {
                var kind = (VenueKind)v.D.kind;
                if (!sites.TryGetValue(kind, out var site)) { Open(kind); continue; }
                if (!which.TryGetValue(v.D.kind, out bool whole)) continue;
                if (whole) { Rebuilt(v); continue; }
                var bodies = site.House ? site.House.Bodies : site.Shop.Bodies;
                foreach (var b in bodies.ToArray()) if (!v.D.decor.items.Contains(b.Item)) { if (site.House) site.House.Remove(b); else site.Shop.Remove(b); }
                foreach (var i in v.D.decor.items) if (!bodies.Exists(b => b.Item == i)) { if (site.House) site.House.Add(i); else site.Shop.Add(i); }
                Arranged(site);
            }
        }

        /// <summary>Evin uzayındaki nokta bu mekânın içinde mi? Semti burada kurulmamışsa oradaki arkadaş içeride sayılır.</summary>
        internal bool Around(Venue v, Vector3 at) => !sites.TryGetValue((VenueKind)v.D.kind, out var s) || (s.House ? Palace.Grounds(at) : s.Shop.Has(at));

        /// <summary>Masadayken de ortak dünyanın dükkânları yürür.</summary>
        internal void Keep()
        {
            if (Time.unscaledTime < keepAt) return;
            keepAt = Time.unscaledTime + .5f;
            S.RunVenues();
        }
        float keepAt;

        /// <summary>Mekânımızın önü: yerelinde +Z sokağa bakar.</summary>
        internal Transform Stand(VenueKind kind) => sites.TryGetValue(kind, out var s) ? s.House ? s.House.transform : s.Shop.transform : null;

        Site Here => sites.TryGetValue(KindAt(S.Place), out var s) ? s : null;

        /// <summary>Eşya değişti: yollar ve bağlar yenilenir.</summary>
        void Arranged(Site site)
        {
            site.V.SyncTables();
            if (site.House)
            {
                site.House.Life.Rearrange();
                if (site.Work) site.Work.Bind();
                return;
            }
            site.Shop.Life.Rearrange();
            if (site.Service) site.Service.Bind();
            if (site.Shop.TryGetComponent<OwnDen>(out var den)) den.Arrange();
            if (site.Shop.TryGetComponent<OwnPost>(out var post)) post.Build();
        }

        // ---------- Her kare ----------

        /// <summary>Saat ilerledi: mekânlar yürür, haberler okunur.</summary>
        internal void Tick()
        {
            var eye = HouseMode.Root.InverseTransformPoint(HouseMode.Eye.transform.position);
            foreach (var v in S.Venues) v.Present = KindAt(S.Place) == (VenueKind)v.D.kind && (v.IsHouse ? Palace.Grounds(eye) : OwnShop.Holds(eye));
            S.RunVenues();
            foreach (var v in S.Venues) News(v);
            Supplies();
            Drift();
            var site = Here;
            if (site == null) { Ui.VenueHud(null); Ui.PostGuide(null); return; }
            if (site.House)
            {
                Ui.VenueHud(site.V.Present && !CareerMode.AtTable && !runner.AtWork ? site.V : null);
                Ui.PostGuide(null);
                return;
            }
            site.Shop.Blackout(site.V.Dark);
            if (site.Shop.Plate) site.Shop.Plate.Show(site.V.D.open);
            ShopRadio.Of(site.Shop);
            Ui.PostGuide(!CareerMode.AtTable && !runner.AtWork && site.Shop.TryGetComponent<OwnPost>(out var parcel) ? parcel.Guide() : null);
            Ui.VenueHud(site.V.Present && !CareerMode.AtTable && !runner.AtWork ? site.V : null);
        }

        void News(Venue v)
        {
            while (v.TakeNews(out var what, out _, out int amount, out var text))
            {
                if (v.Runs && TownLife.Shared && what is not (VenueNews.PartyIn or VenueNews.Asked or VenueNews.Served or VenueNews.Angry or VenueNews.Paid or VenueNews.PartyOut or VenueNews.Turned))
                    TownLife.Current.Report(v, what, amount, text);
                switch (what)
                {
                    case VenueNews.Trouble:
                        if (v.Present) { ScreenSound.Play("bildirim", .6f); Ui.Toast(text); }
                        break;
                    case VenueNews.Over: if (v.Present) Ui.Toast(text); break;
                    case VenueNews.Closed: Ui.Toast($"{v.Name}: {text}"); break;
                    case VenueNews.LevelUp: if (v.Present) Ui.Toast(text); break;
                    case VenueNews.Supplies: supplies += amount; suppliesAt = Time.unscaledTime + .3f; supplied = v; break;
                    case VenueNews.Brewed: if (v.Present && !v.HasJob(StaffJob.Hearth)) { ScreenSound.Play("tik", .5f); Ui.Toast("Çay demini aldı."); } break;
                    case VenueNews.Match: if (v.Present) { ScreenSound.Play("bildirim", .5f); Ui.Toast(text); } break;
                    case VenueNews.Goal:
                        if (!v.Present) break;
                        if (sites.TryGetValue((VenueKind)v.D.kind, out var site)) site.Shop.Cheer(amount);
                        Ui.Toast(text);
                        break;
                    case VenueNews.Cup:
                        if (v.Present || v.D.cup.joined) { ScreenSound.Play(amount == 3 && v.D.cup.wins[6] == 0 && v.D.cup.joined ? "kazan2" : "bildirim", .7f); Ui.Toast(text); }
                        break;
                    case VenueNews.Craft:
                        if (!v.Present) break;
                        ScreenSound.Play("para", .3f);
                        HandmadeCase.Sold(v);
                        Ui.Toast(text);
                        break;
                    case VenueNews.Star: if (v.Present) { ScreenSound.Play("kazan1", .5f); Ui.Toast(text); } break;
                    case VenueNews.Den: if (v.Present || amount == 3) Ui.Toast(text); break;
                    case VenueNews.Post:
                        // 0: telefon çaldı, 1: paket ulaştı, 2: arayan vazgeçti.
                        if (amount == 0 && v.Present) { ScreenSound.Play("zil", .5f); Ui.Toast(text); }
                        else if (amount == 2 && (v.Present || v.Couriers == 0)) { ScreenSound.Play("hata", .4f); Ui.Toast(text); }
                        else if (amount == 1 && text != null && v.Present) Ui.Toast(text);
                        break;
                    case VenueNews.House:
                        if (sites.TryGetValue(VenueKind.Kumarhane, out var house) && house.Work) house.Work.News(amount, text);
                        if (v.Present || amount is HouseNews.Robbery or HouseNews.Audit && S.Place == CareerPlace.Fener) Ui.Toast(text);
                        break;
                }
                if (what is VenueNews.Trouble or VenueNews.Over or VenueNews.Closed or VenueNews.Match or VenueNews.Goal or VenueNews.Cup or VenueNews.Star or VenueNews.Den or VenueNews.House) Debug.Log($"OKEY mekân haberi {what} {text}");
            }
        }

        void Supplies()
        {
            if (supplies == 0 || Time.unscaledTime < suppliesAt) return;
            Ui.Toast(supplied.Present ? $"Kamyonet geldi, {supplies} parça mal depoya kondu." : $"{supplied.Name}: toptancı {supplies} parça mal bıraktı.");
            supplies = 0;
        }
        int supplies;
        float suppliesAt;
        Venue supplied;

        // ---------- Düzenleme ----------

        /// <summary>Dükkânın içindeyken eşya ve yüzey düzenlemesini açar.</summary>
        internal DecorEditor Decorate()
        {
            var site = Here;
            if (site == null || runner.Busy || !site.V.Present) return null;
            return DecorEditor.Begin(site.House ? new PalaceSite(site.House, () => Arranged(site)) : new ShopSite(site.Shop, () => Arranged(site)), runner);
        }

        // ---------- Kendi masanda oyun ----------

        void EnsureTable()
        {
            if (tableIndex >= 0) return;
            // CareerRunner masa listesine bir kez girer; yeri Deal'de belirlenir.
            var spot = Root(transform, "Kendi masam");
            table = new CareerTable { Game = Core.RoomRules.Okey, Venue = CareerVenue.Own, Spot = spot, Clear = Clear };
            tableIndex = runner.Tables.Count;
            runner.Add(table);
        }

        internal void Deal(DecorBody body, int game)
        {
            Put(body, game);
            Ui.CareerSitPanel(tableIndex);
        }

        /// <summary>Turnuva maçı bu masada oynanır.</summary>
        internal void DealCup(DecorBody body)
        {
            var site = Here;
            if (site == null || runner.Busy) return;
            if (!S.CanSitCup(site.V, out var why)) { Ui.Toast(why); return; }
            Put(body, site.V.Cup.game);
            runner.SitCup(tableIndex, site.V);
        }

        /// <summary>Arkadaşın dükkânındaki masa: bizdeki görüntüsünde aynı yerdeki masa kullanılır.</summary>
        internal int Guest(TownTable t)
        {
            EnsureTable();
            seat = null;
            float best = .5f;
            foreach (var body in HouseMode.Root.GetComponentsInChildren<DecorBody>())
                if ((HouseMode.Root.InverseTransformPoint(body.transform.position) - t.at).sqrMagnitude is var d && d < best) { best = d; seat = body; }
            (table.Game, table.Variant, table.At, table.Yaw) = (t.game, t.variant, t.at, t.yaw);
            return tableIndex;
        }

        // ---------- Arkadaşların mekânları ----------

        /// <summary>Mahalledeki mekânlar değişti: satılık levhaları ve arkadaşların dükkânları yenilenir.</summary>
        internal void Mirror(TownShop[] all)
        {
            Boards();
            var gone = new List<(int, int)>(ghosts.Keys);
            foreach (var s in all)
            {
                var kind = (VenueKind)s.kind;
                if (s.owner == TownLife.Current.Me || !Stands(kind) || S.VenueOf(kind) is { } mine && (kind != VenueKind.Kiraathane || mine.D.shop == s.shop)) continue;
                gone.Remove((s.kind, s.shop));
                VenueData data;
                try { data = JsonUtility.FromJson<VenueData>(s.data); }
                catch (System.ArgumentException) { continue; }
                (data.kind, data.shop) = (s.kind, s.shop);
                string look = JsonUtility.ToJson(data.decor);
                if (ghosts.TryGetValue((s.kind, s.shop), out var g))
                {
                    if (g.look == look && !g.site.V.Follow(data)) continue;
                    Raze(g.site);
                }
                var v = Venue.Shadow(data, S.Data.day, S.Data.minute);
                var site = new Site { V = v };
                if (v.IsHouse)
                {
                    site.House = Palace.Open(v);
                    site.House.Life = PalaceLife.Begin(site.House);
                }
                else
                {
                    site.Shop = OwnShop.Open(v);
                    site.Shop.Life = OwnLife.Begin(site.Shop);
                    site.Shop.Life.Redress();
                    if (site.Shop.Door) site.Shop.Plate.Snap(v.D.open);
                }
                ghosts[(s.kind, s.shop)] = (site, look);
                Debug.Log($"OKEY mahalle mekân görüntüsü {v.Name} sahibi={s.owner} eşya={data.decor.items.Count} kadro={data.staff.Count}");
            }
            foreach (var key in gone)
            {
                var site = ghosts[key].site;
                ghosts.Remove(key);
                if (site.Shop) site.Shop.Shutters(true);
                else if (Fener.Closed) Fener.Closed.gameObject.SetActive(true);
                Raze(site);
            }
        }
        readonly Dictionary<(int kind, int shop), (Site site, string look)> ghosts = new();

        static void Raze(Site site) => DestroyImmediate(site.House ? site.House.gameObject : site.Shop.gameObject);

        void Drift()
        {
            foreach (var (site, _) in ghosts.Values)
            {
                if (KindAt(S.Place) != site.V.Kind) continue;
                site.V.Drift(S.Data.day, S.Data.minute);
                if (!site.Shop) continue;
                site.Shop.Blackout(site.V.Dark);
                if (site.Shop.Plate) site.Shop.Plate.Show(site.V.D.open);
                ShopRadio.Of(site.Shop);
            }
        }

        void Put(DecorBody body, int game)
        {
            seat = body;
            table.Game = game;
            table.At = HouseMode.Root.InverseTransformPoint(body.transform.position);
            table.Yaw = (Quaternion.Inverse(HouseMode.Root.rotation) * body.transform.rotation).eulerAngles.y;
        }

        // Gerçek masa kurulurken dükkândaki masa ve yanındakiler çekilir.
        void Clear(bool seated)
        {
            if (seat) seat.gameObject.SetActive(!seated);
        }
    }
}
