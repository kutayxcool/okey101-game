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
        readonly List<(Transform board, VenueKind kind)> boards = new();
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
            }
            if (place != CareerPlace.Meydan) return;
            TitleStage.Begin(runner);
            Board(VenueKind.Kahvehane, 0, HouseRoom.Group(Meydan.Root, "Satılık", Vector3.zero), "devren kahvehane");
            Boards();
            Open(VenueKind.Kahvehane);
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
            boards.Add((g, kind));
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
            boards.Add((g, VenueKind.Kumarhane));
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
            foreach (var (b, kind) in boards) if (b) b.gameObject.SetActive(S.VenueOf(kind) == null);
        }

        internal void Buy(VenueKind kind, int shop, int title)
        {
            if (runner.Busy) return;
            StartCoroutine(Deal());

            System.Collections.IEnumerator Deal()
            {
                runner.Hold(true);
                yield return Ui.CareerFade(1, .8f, $"Noterde imzalar atılıyor…\n{VenueSpec.All[(int)kind].Titles[title]}");
                var v = Grant(kind, shop, title, out var why);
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
                Ui.Toast(v == null ? why : $"{v.Name} artık senin! Kapıdaki levhayı çevirince açılır. Telefonda “Mekânlarım” seni bekliyor.");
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
                site.Work.Bind();
                return;
            }
            site.Shop.Life.Rearrange();
            site.Service.Bind();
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
