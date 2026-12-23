using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Oyuncunun mekânlarını sokağa bağlar: satılık levhaları, satın alma, benzetimin yürütülmesi, haberler, kendi
    // masasında oyun. Kurallar Okey.Core.Career.Venue'dedir.
    internal sealed class CareerVenues : MonoBehaviour
    {
        CareerRunner runner;
        CareerState S => CareerMode.State;
        Interface Ui => runner.Ui;
        internal OwnShop Shop { get; private set; }
        internal OwnService Service { get; private set; }
        internal Venue Cafe => S.VenueOf(VenueKind.Kiraathane);
        readonly Transform[] boards = new Transform[StreetBuilder.Lots.Length];
        CareerTable table;                 // oyun kurulan masa: yeri ve oyunu her seferinde değişir
        int tableIndex = -1;
        DecorBody seat;

        internal void Init(CareerRunner owner)
        {
            runner = owner;
            Sale();
            if (Cafe != null) Open();
        }

        // ---------- Satılık levhaları ----------

        void Sale()
        {
            var street = HouseMode.Root.Find("Mahalle");
            for (int i = 0; i < boards.Length; i++)
            {
                int shop = i;
                var lot = StreetBuilder.Lots[i];
                var spec = VenueSpec.All[0].Shops[i];
                var g = boards[i] = HouseRoom.Group(street, "Satılık", new(-6.1f, .12f, lot.z), -90);
                // Kepenge asılı branda: kırmızı zemin, beyaz yazı.
                float x = (spec.Split + spec.Right) / 2;
                PlaceKit.Soft(g, new(x, 1.72f, .10f), new(2.7f, 1.06f, .02f), .008f, PlaceKit.Finish(0xf4ecd8, .2f));
                PlaceKit.Soft(g, new(x, 1.72f, .114f), new(2.58f, .94f, .012f), .006f, PlaceKit.Finish(0xb01c20, .3f));
                StreetKit.Sign(g, "SATILIK", new(x, 1.90f, .124f), .36f, new Color(1, .95f, .84f), 180);
                StreetKit.Sign(g, "devren kıraathane", new(x, 1.58f, .124f), .15f, new Color(1, .90f, .70f), 180);
                StreetKit.Sign(g, Interface.Cash(VenueSpec.All[0].Price), new(x, 1.38f, .124f), .15f, new Color(1, .84f, .40f), 180);
                foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Ball(g, new(x + s * 1.28f, 1.72f + k * .47f, .118f), Vector3.one * .03f, 0xd8b060);
                var box = g.gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.center = new Vector3(x, 1.4f, .2f);
                box.size = new Vector3(3.2f, 2.4f, .5f);
                var act = g.gameObject.AddComponent<HouseInteractable>();
                act.Prompt = "Satılık dükkâna bak";
                act.Use = () => { if (!runner.Busy) Ui.VenueBuyPanel(VenueKind.Kiraathane, shop); };
            }
            Boards();
        }

        void Boards()
        {
            bool sale = Cafe == null;
            foreach (var b in boards) if (b) b.gameObject.SetActive(sale);
        }

        internal void Buy(VenueKind kind, int shop, int title)
        {
            if (runner.Busy) return;
            StartCoroutine(Deal());

            System.Collections.IEnumerator Deal()
            {
                runner.Hold(true);
                yield return Ui.CareerFade(1, .8f, $"Noterde imzalar atılıyor…\n{VenueSpec.All[(int)kind].Titles[title]}");
                var v = S.BuyVenue(kind, shop, title, out var why);
                if (v != null)
                {
                    CareerMode.Save();
                    Boards();
                    Open();
                    runner.MoneyChanged();
                    ScreenSound.Play("kazan1", .7f);
                    Debug.Log($"OKEY mekân alındı {v.Name} dükkân={shop} para={S.Money}");
                }
                for (int i = 0; i < 4; i++) yield return null;
                yield return new WaitForSecondsRealtime(.5f);
                yield return Ui.CareerFade(0, .8f);
                runner.Hold(false);
                Ui.Toast(v == null ? why : $"{v.Name} artık senin! Kapıdaki levhayı çevirince açılır. Telefonda “Mekânlarım” seni bekliyor.");
            }
        }

        /// <summary>Karartmasız satın alma (denemeler).</summary>
        internal Venue Grant(VenueKind kind, int shop, int title, out string why)
        {
            var v = S.BuyVenue(kind, shop, title, out why);
            if (v == null) return null;
            Boards();
            Open();
            return v;
        }

        // ---------- Dükkân ----------

        void Open()
        {
            Shop = OwnShop.Open(Cafe);
            Shop.Life = OwnLife.Begin(Shop);
            Shop.Life.Redress();
            Service = OwnService.Begin(Shop, runner);
            Shop.Life.Soiled = Service.Dirty;
            if (Shop.Door) Shop.Plate.Snap(Cafe.D.open);
            EnsureTable();
        }

        /// <summary>Donanım ya da yeni yer alındı: dükkân baştan kurulur.</summary>
        internal void Rebuilt()
        {
            if (!Shop) return;
            Shop.Rebuild();
            Shop.Blackout(Cafe.Dark);
            Arranged();
        }

        /// <summary>Eşya değişti: yollar ve bağlar yenilenir.</summary>
        internal void Arranged()
        {
            Cafe.SyncTables();
            Shop.Life.Rearrange();
            Service.Bind();
        }

        // ---------- Her kare ----------

        /// <summary>Saat ilerledi: mekânlar yürür, haberler okunur.</summary>
        internal void Tick()
        {
            var v = Cafe;
            if (v == null) return;
            var eye = HouseMode.Root.InverseTransformPoint(HouseMode.Eye.transform.position);
            v.Present = S.Place == CareerPlace.Home && OwnShop.Holds(eye);
            S.RunVenues();
            News(v);
            if (!Shop) return;
            Shop.Blackout(v.Dark);
            if (Shop.Plate) Shop.Plate.Show(v.D.open);
            ShopRadio.Of(Shop);
            Ui.VenueHud(v.Present && !CareerMode.AtTable ? v : null);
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
                    case VenueNews.Supplies: supplies += amount; suppliesAt = Time.unscaledTime + .3f; break;
                    case VenueNews.Brewed: if (v.Present && !v.HasJob(StaffJob.Hearth)) { ScreenSound.Play("tik", .5f); Ui.Toast("Çay demini aldı."); } break;
                }
                if (what is VenueNews.Trouble or VenueNews.Over or VenueNews.Closed) Debug.Log($"OKEY mekân haberi {what} {text}");
            }
            if (supplies == 0 || Time.unscaledTime < suppliesAt) return;
            Ui.Toast(v.Present ? $"Kamyonet geldi, {supplies} parça mal depoya kondu." : $"{v.Name}: toptancı {supplies} parça mal bıraktı.");
            supplies = 0;
        }
        int supplies;
        float suppliesAt;

        // ---------- Düzenleme ----------

        /// <summary>Dükkânın içindeyken eşya ve yüzey düzenlemesini açar.</summary>
        internal DecorEditor Decorate()
        {
            if (!Shop || runner.Busy || !Cafe.Present) return null;
            return DecorEditor.Begin(new ShopSite(Shop, Arranged), runner);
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
            seat = body;
            table.Game = game;
            table.At = HouseMode.Root.InverseTransformPoint(body.transform.position);
            table.Yaw = (Quaternion.Inverse(HouseMode.Root.rotation) * body.transform.rotation).eulerAngles.y;
            Ui.CareerSitPanel(tableIndex);
        }

        // Gerçek masa kurulurken dükkândaki masa ve yanındakiler çekilir.
        void Clear(bool seated)
        {
            if (seat) seat.gameObject.SetActive(!seated);
        }
    }
}
