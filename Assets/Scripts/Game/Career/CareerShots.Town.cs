using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // İki oyunla ortak mahalle denemesi: -okeyTownShots <klasör> [-okeyTownJoin adres] -okeyPort n -okeyKey a|b -name ad [-okeyTownOnline]
    // Biri kurar öteki katılır; adımlar klasördeki dosyalarla eşleşir. İkisi de kendi görüntülerini ve denetimlerini yazar.
    internal static partial class TownShots
    {
        static string folder, who, other;
        static int errors;
        static bool online;   // internet üzerinden: kurucu kodu klasöre yazar, arkadaş oradan okur
        static Bootstrap app;
        static TownLife Town => TownLife.Current;
        static CareerState S => CareerMode.State;
        static CareerRunner Runner => HouseMode.Root.GetComponent<CareerRunner>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args = System.Environment.GetCommandLineArgs();
            string Of(string key) { int i = System.Array.IndexOf(args, key); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            folder = Of("-okeyTownShots");
            if (folder == null) return;
            string join = Of("-okeyTownJoin");
            online = System.Array.IndexOf(args, "-okeyTownOnline") >= 0;
            (who, other) = join == null ? ("k", "a") : ("a", "k");
            var runner = new GameObject("Mahalle denemesi");
            Object.DontDestroyOnLoad(runner);
            runner.AddComponent<HouseShotRunner>().StartCoroutine(Play(join, ushort.Parse(Of("-okeyPort") ?? "7790"), int.Parse(Of("-okeyTownPart") ?? "0")));
        }

        static void Check(bool ok, string what)
        {
            if (!ok) errors++;
            Debug.Log($"OKEY mahalle {(ok ? "tamam" : "HATA")}: {what}");
        }

        static IEnumerator Shot(string name)
        {
            yield return new WaitForSecondsRealtime(.35f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{name}_{who}.png"));
            yield return null;
            yield return null;
        }

        static void Mark(string step) => File.WriteAllText(Path.Combine(folder, $"{step}.{who}"), "");

        static IEnumerator Meet(string step, float seconds = 60)
        {
            Mark(step);
            float until = Time.unscaledTime + seconds;
            string file = Path.Combine(folder, $"{step}.{other}");
            while (!File.Exists(file) && Time.unscaledTime < until) yield return null;
            if (!File.Exists(file)) Check(false, "öteki gelmedi: " + step);
        }

        static IEnumerator Until(System.Func<bool> ok, string what, float seconds = 25)
        {
            for (float until = Time.unscaledTime + seconds; !ok() && Time.unscaledTime < until;) yield return null;
            Check(ok(), what);
        }

        static void Stand(Vector3 at, Vector3 look)
        {
            HouseInteraction.Instance?.Stand();
            HouseMode.Walker.TeleportView(at, Quaternion.LookRotation(look - at).eulerAngles);
        }

        static IEnumerator Play(string join, ushort port, int part)
        {
            Directory.CreateDirectory(folder);
            CareerMode.Volatile = TownLife.Volatile = Interface.IgnoreFocus = SceneAudit.Muted = true;
            while (Bootstrap.Current?.UI == null || !Bootstrap.Current.MenuReady) yield return null;
            app = Bootstrap.Current;
            var ui = app.UI;
            bool host = join == null;
            yield return new WaitForSecondsRealtime(.5f);
            if (part >= 9) { yield return WorldPlay(join, port, part); yield break; }
            ui.CareerPage();
            yield return new WaitForSecondsRealtime(1);
            if (host) yield return Shot("00_kariyer");
            ui.TownPage();
            yield return new WaitForSecondsRealtime(.8f);
            yield return Shot("01_sayfa");
            if (!host) yield return Meet("kuruldu");
            string code = Path.Combine(folder, "kod.txt");
            if (host) TownLife.Found(app, online, true, port); else TownLife.Join(app, online ? File.ReadAllText(code) : null, join, port);
            yield return Until(() => TownLife.On && CareerMode.Active && Runner.Places.Ready, "mahalleye girildi");
            if (!TownLife.On) { yield return Quit(); yield break; }
            yield return new WaitForSecondsRealtime(2);
            yield return Shot("02_baslangic");
            ui.CloseCareerPage();
            if (host && online) File.WriteAllText(code, Town.Code);
            if (host) yield return Meet("kuruldu");
            yield return Until(() => Town.Friends.Any(), "arkadaş mahallede");
            int friend = Town.Friends.FirstOrDefault();
            yield return Meet("tanistik");
            Check(S.Money == CareerState.StartMoney, "herkes kendi parasıyla başlar");

            if (part is 0 or 1) yield return Street(host, friend);
            if (part is 0 or 2) yield return Share(host, friend);
            if (part is 0 or 3) yield return Game(host, friend);
            if (part is 0 or 4) yield return Home(host, friend);
            if (part is 0 or 5) yield return Night(host, friend);
            if (part == 6) yield return Abroad(host, friend);
            if (part == 7) yield return Bikes(host, friend);
            if (part == 8) yield return Lift(host, friend);

            yield return Meet("bitti");
            if (host)
            {
                ui.LeaveHouse();
                yield return new WaitForSecondsRealtime(3);
            }
            else yield return Until(() => !CareerMode.Active && !HouseMode.Active, "kurucu kapatınca menüye dönüldü", 12);
            yield return Shot("90_menu");
            yield return Quit();
        }

        static IEnumerator Quit()
        {
            Debug.Log($"OKEY mahalle denemesi bitti hata={errors}");
            yield return new WaitForSecondsRealtime(1);
            Application.Quit();
        }

        // ---------- Başka semtte buluşma ----------

        static IEnumerator Abroad(bool host, int friend)
        {
            Runner.Travel(CareerPlace.Meydan);
            yield return Until(() => S.Place == CareerPlace.Meydan && !Runner.Busy, "meydana varıldı");
            Vector3 a = Meydan.Offset + new Vector3(-2, 1.62f, 27), b = Meydan.Offset + new Vector3(1.4f, 1.62f, 27);
            var (mine, theirs) = host ? (a, b) : (b, a);
            Stand(mine, theirs);
            yield return Meet("meydan");
            yield return new WaitForSecondsRealtime(1.5f);
            var person = Town.Person(friend);
            Check(person?.Shown == true, "arkadaş meydanda görünüyor");
            float off = person == null ? 99 : Vector3.Distance(HouseMode.Root.InverseTransformPoint(person.HeadTop), theirs);
            Check(off < .6f, $"arkadaş meydanda doğru yerde ({off:F2} m)");
            yield return Shot("60_meydan");
            yield return Meet("meydan_bitti");
        }

        // ---------- Motorla buluşma ----------

        // Kurucu motorla Bizim Sokak'tan caddeye iner; arkadaşı kaldırımdan izler, sonra yürüyerek meydana geçer.
        static IEnumerator Bikes(bool host, int friend)
        {
            var road = new Vector3(-13.9f, Apartman.StreetY, 0);
            Stand(road + new Vector3(host ? -3 : -4, 1.76f, host ? -100 : -131), road + new Vector3(0, 1, -116));
            if (host)
            {
                S.Data.money = 60000;
                S.BuyRide(2, road.x, -96, 180, out _);
                CityRides.Current.Refresh();
                CityRides.Current.Mount(S.RideOf(2));
            }
            yield return Meet("motor");
            yield return Until(() => Town.Person(friend)?.Shown == true, "arkadaş sokakta görünüyor");
            if (host)
            {
                CityRides.Current.Auto.Enqueue(new Vector2(road.x, -130));
                float until = Time.time + 12;
                while (CityRides.Current.Auto.Count > 0 && Time.time < until) yield return null;
                CityRides.Current.Hold = true;
                yield return new WaitForSecondsRealtime(3);
                CityRides.Current.Hold = false;
            }
            else
            {
                var p = Town.Person(friend);
                Check(p.Rides && p.Pose.Ride == 2, "arkadaş motorun üstünde");
                float top = 0, wait = Time.time + 9;
                bool shot = false;
                while (Time.time < wait)
                {
                    yield return null;
                    top = Mathf.Max(top, p.Speed);
                    if (shot || p.Pose.At.z > -119) continue;
                    shot = true;
                    var head = HouseMode.Root.InverseTransformPoint(p.HeadTop);
                    Stand(road + new Vector3(-4, 1.76f, -131), head - Vector3.up * .6f);
                    yield return Shot("70_motorda");
                }
                Check(top > 6, $"arkadaşın motoru akıcı gidiyor ({top:F1} m/sn)");
                Stand(p.Pose.At + new Vector3(-2.2f, 1.62f, 1.8f), p.Pose.At + Vector3.up * .9f);
                yield return new WaitForSecondsRealtime(.6f);
                yield return Shot("71_yaninda");
            }
            yield return Meet("motor_durdu");
            // Biri sınırın öte yanında, meydan semtindeyken de birbirlerini görürler.
            if (host) CityRides.Current.Dismount();
            else Stand(road + new Vector3(-6, 1.76f, -165.5f), road + new Vector3(0, 1, -150));
            yield return new WaitForSecondsRealtime(1.5f);
            Check(host == (S.Place == CareerPlace.Home), $"semtler ayrı: {S.Place}");
            var other = Town.Person(friend);
            Check(other?.Shown == true, "sınırın iki yanından görünüyorlar");
            if (!host) Check(!other.Rides, "inince motor görüntüsü kalktı");
            yield return Meet("motor_bitti");
        }

        // ---------- Arkadaşın aracında yolculuk ----------

        // Kurucu önce motorla, sonra arabayla durur; arkadaşı biner, birlikte giderler, durunca iner.
        static IEnumerator Lift(bool host, int friend)
        {
            var road = new Vector3(-13.9f, Apartman.StreetY, 0);
            var rides = CityRides.Current;
            foreach (int model in new[] { 1, 7 })
            {
                bool car = CareerState.RideModels[model].Car;
                Stand(road + new Vector3(host ? -2 : 2.2f, 1.76f, -96), road + new Vector3(0, 1, -97));
                if (host)
                {
                    S.Data.money = 900000;
                    Check(S.BuyRide(model, road.x, -96, 180, out string no), "araç alındı " + no);
                    rides.Refresh();
                    rides.Mount(S.RideOf(model));
                }
                yield return Meet("binis" + model);
                if (host)
                {
                    yield return Until(() => Town.Aboard == 1, "arkadaş araca bindi", 15);
                    yield return new WaitForSecondsRealtime(1.2f);
                    rides.Turn(150, 4);
                    yield return Shot($"80_yolculu_{model}");
                    rides.Turn(0, 0);
                    yield return Meet("yola" + model);
                    rides.Auto.Enqueue(new Vector2(road.x, -132));
                    for (float until = Time.time + 14; rides.Auto.Count > 0 && Time.time < until;) yield return null;
                    rides.Hold = true;
                    yield return new WaitForSecondsRealtime(2.5f);
                    yield return Meet("durdu" + model);
                    yield return Until(() => Town.Aboard == 0, "arkadaş indi", 10);
                    rides.Hold = false;
                    rides.Dismount();
                }
                else
                {
                    yield return Until(() => Town.Person(friend)?.Machine != null, "arkadaşın aracı görünüyor");
                    yield return new WaitForSecondsRealtime(1);
                    Town.Meet(friend);
                    Check(TownLift.On && TownLift.Current.Machine?.Model == model, "arkadaşın aracına binildi");
                    if (!TownLift.On) Mark("binemedi");
                    yield return new WaitForSecondsRealtime(1);
                    yield return Shot($"81_yolcu_{model}");
                    yield return Meet("yola" + model);
                    var from = HouseMode.Walker.transform.position;
                    yield return new WaitForSecondsRealtime(2.2f);
                    yield return Shot($"82_giderken_{model}");
                    Check((HouseMode.Walker.transform.position - from).magnitude > 6, "yolcu araçla gidiyor");
                    Check(Town.WhereIs(friend).Length > 0 && Town.Self.Driver == friend, "yolcu olduğu bildiriliyor");
                    yield return Meet("durdu" + model);
                    if (TownLift.On) TownLift.Current.Leave();
                    yield return new WaitForSecondsRealtime(.6f);
                    Check(!TownLift.On && HouseMode.Walker.enabled, "araçtan inildi");
                    yield return Shot($"83_inince_{model}");
                }
                yield return Meet("bitti" + model);
            }
        }

        // ---------- Sokakta buluşma, defter, havale ----------

        static IEnumerator Street(bool host, int friend)
        {
            var a = StreetBuilder.Offset + new Vector3(-4.4f, 1.74f, -24);
            var b = a + new Vector3(-.2f, 0, 2.6f);
            Stand(host ? a : b, host ? b - Vector3.up * .3f : a - Vector3.up * .3f);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Meet("sokak");
            yield return Until(() => Town.Person(friend)?.Shown == true, "arkadaş görünüyor");
            yield return new WaitForSecondsRealtime(.8f);
            yield return Shot("10_sokak");
            app.UI.ToggleTown();
            yield return Shot("11_defter");
            app.UI.CloseCareerPage();
            app.UI.TownFriend(friend);
            yield return Shot("12_arkadas");
            app.UI.CloseCareerPage();
            yield return Meet("havale");
            long before = S.Money;
            if (host)
            {
                Check(Town.Pay(friend, 250), "havale gitti");
                Check(S.Money == before - 250, "havale hesaptan düştü");
            }
            else yield return Until(() => S.Money == before + 250, "havale geldi");
            yield return Shot("13_havale");
            Runner.Phone.Open();
            yield return new WaitForSecondsRealtime(1);
            Runner.Phone.BankApp();
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("14_banka");
            Runner.Phone.Close(true);
            // Yürürken nasıl göründüğüne uzaktan da bakılır.
            Stand(host ? a + new Vector3(-3, 0, -3) : b, host ? b - Vector3.up * .5f : a);
            yield return Shot("15_yandan");
            yield return Meet("sokak_bitti");
        }

        // ---------- Ortak mekân ----------

        static Vector3 Shop(float x, float y, float z) => HouseMode.Root.InverseTransformPoint(Lot.TransformPoint(new Vector3(x, y, z)));
        static Transform Lot => HouseMode.Root.Find("Mahalle/Kendi mekânımız");

        static IEnumerator Share(bool host, int friend)
        {
            S.Data.money = 1000000;
            S.Data.phone.model = 3;
            Runner.MoneyChanged();
            long before = S.Money, price = VenueSpec.All[0].Price;
            yield return Meet("ortaklik");
            if (host)
            {
                app.UI.VenueBuyPanel(VenueKind.Kiraathane, 0, 1, new[] { friend });
                yield return Shot("20_satinal");
                app.UI.CloseCareerPage();
                Check(Town.Propose(VenueKind.Kiraathane, 0, 1, new[] { friend }, out var why), "teklif gitti " + why);
                yield return Shot("21_teklif");
            }
            else
            {
                yield return Until(() => Town.Asked != null, "teklif geldi");
                app.UI.ToggleTown();
                yield return Shot("21_teklif");
                Check(Town.Reply(Town.Asked, true, out var why), "ortak olundu " + why);
                app.UI.CloseCareerPage();
            }
            yield return Until(() => (bool)Lot, "dükkân kuruldu", 30);
            yield return new WaitForSecondsRealtime(3);
            Check(S.Money == before - price / 2, $"yarısı ödendi {before - S.Money}");
            if (host)
            {
                var v = S.VenueOf(VenueKind.Kiraathane);
                for (int i = 0; i < v.D.stock.Length; i++) v.D.stock[i] = v.Unlocked(i) ? 60 : 0;
                v.Seekers();
                foreach (var job in new[] { StaffJob.Hearth, StaffJob.Waiter }) if (v.D.pool.FirstOrDefault(w => w.job == (int)job) is { } w) v.Hire(w, out _);
                if (!v.D.open) v.Flip(out _);
                Town.PublishShops(true);
                yield return Meet("acildi");
            }
            else
            {
                yield return Meet("acildi");
                Check(S.VenueOf(VenueKind.Kiraathane) == null && Town.Partner(Town.Shops[0]), "arkadaşın üstüne, ben ortağım");
            }
            yield return new WaitForSecondsRealtime(8);
            Stand(Shop(host ? -1.8f : .2f, 1.65f, 7), Shop(.5f, 2, 0));
            yield return Shot("22_cephe");
            Stand(Shop(host ? 1.2f : 3.6f, 1.62f, -1.2f), Shop(1.6f, 1.1f, -7));
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("23_icerisi");
            Runner.Phone.Open();
            yield return new WaitForSecondsRealtime(1);
            Runner.Phone.VenuesApp();
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("24_mekanlar");
            Runner.Phone.Close(true);
            yield return Meet("mekan");

            // Dükkânın kendi masasında oyun.
            if (host)
            {
                var body = OwnShop.Current.Bodies.First(b => DecorShop.IsTable(b.Item.id));
                Runner.Venues.Deal(body, RoomRules.Tavla);
                yield return Shot("25_oturma");
                app.UI.CloseCareerPage();
                Runner.HostTable(Runner.Tables.Count - 1, 100, RoomRules.Tavla);
            }
            yield return Round(host, friend, "26", 100);
        }

        // ---------- Aynı masada ----------

        static IEnumerator Round(bool host, int friend, string name, int stake)
        {
            long before = S.Money + (host ? S.Data.pendingStake : 0);
            if (!host)
            {
                yield return Until(() => Town.TableOf(friend) != null, "masa duyuldu", 30);
                var t = Town.TableOf(friend);
                if (t == null) yield break;
                app.UI.TownJoin(t);
                yield return Shot(name + "a_davet");
                app.UI.CloseCareerPage();
                Runner.JoinTable(t);
            }
            yield return Until(() => CareerMode.Waiting && app.View?.chairs?.Count(c => !c.bot && !string.IsNullOrEmpty(c.name)) >= 2, "ikisi de masada", 30);
            if (!CareerMode.Waiting) yield break;
            yield return new WaitForSecondsRealtime(1);
            yield return Shot(name + "b_bekleme");
            yield return Meet(name + "oturduk");
            Check(S.Money == before - stake, $"bahis kondu {before - S.Money}");
            if (host) app.link.Send(Intent.Start);
            yield return Until(() => CareerMode.AtTable && !CareerMode.Waiting && app.board != null, "oyun açıldı", 20);
            yield return new WaitForSecondsRealtime(4);
            yield return Shot(name + "c_oyun");
            yield return Meet(name + "oynadik");
            if (host)
            {
                // Masayı kuran kalkar: onun bahsi yanar, arkadaşınki geri döner.
                yield return new WaitForSecondsRealtime(.5f);
                app.Leave();
                yield return Until(() => !CareerMode.AtTable, "masadan kalkıldı");
                Check(S.Money == before - stake, "kaçanın bahsi yandı");
            }
            else
            {
                yield return Until(() => !CareerMode.AtTable, "masa dağıldı", 30);
                Check(S.Money == before, $"bahis geri geldi {S.Money - before}");
            }
            yield return new WaitForSecondsRealtime(2);
            yield return Shot(name + "d_sonra");
            yield return Meet(name + "bitti");
        }

        static IEnumerator Game(bool host, int friend)
        {
            yield return Meet("oyun");
            int table = -1;
            for (int i = 0; i < Runner.Tables.Count && table < 0; i++) if (Runner.Tables[i].Venue == CareerVenue.Cicek && Runner.Tables[i].Game == RoomRules.Pisti && Runner.Tables[i].Regular < 0) table = i;
            var at = Runner.Tables[table].At;
            S.Data.money = 5000;
            Stand(at + new Vector3(host ? -1.6f : 1.6f, 1.64f, .4f), at + Vector3.up * .8f);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Meet("oyun_yeri");
            if (host)
            {
                app.UI.CareerSitPanel(table);
                yield return Shot("30_oturma");
                app.UI.CloseCareerPage();
                Runner.HostTable(table, 200, RoomRules.Pisti);
            }
            yield return Round(host, friend, "31", 200);
        }

        // ---------- Misafirlik ----------

        static IEnumerator Home(bool host, int friend)
        {
            if (host)
            {
                foreach (int g in new[] { CareerGoods.Sofa, CareerGoods.Rug, CareerGoods.Tv, CareerGoods.Kitchen }) if (!S.Owns(g)) S.Data.goods.Add(g);
                Runner.Home.Refresh(true);
                Stand(new Vector3(-1.2f, 1.63f, -3.6f), new Vector3(-3.4f, 1.2f, -1.6f));
            }
            yield return Meet("ev");
            if (!host)
            {
                Town.Visit(friend);
                yield return Until(() => Town.Visiting == friend && !Runner.Busy, "misafirliğe gelindi", 20);
                Stand(new Vector3(-3.6f, 1.63f, -1.2f), new Vector3(-1.2f, 1.2f, -3.6f));
            }
            yield return new WaitForSecondsRealtime(2);
            yield return Meet("evde");
            yield return new WaitForSecondsRealtime(1);
            yield return Shot("40_salon");
            Check(Town.Person(friend)?.Shown == true, "evde birbirini görüyorlar");
            yield return Meet("mutfak");
            Stand(new Vector3(host ? 1.7f : 4.4f, 1.63f, -.6f), new Vector3(3.42f, .8f, -2.9f));
            yield return new WaitForSecondsRealtime(1);
            yield return Shot("41_mutfak");
            S.Data.money = 5000;
            int table = Runner.Tables.ToList().FindIndex(t => t.Venue == CareerVenue.Ev);
            yield return Meet("evoyun");
            if (host)
            {
                app.UI.HomeGames(table);
                yield return Shot("42_secim");
                app.UI.CloseCareerPage();
                Runner.Tables[table].Game = RoomRules.Okey;
                Runner.HostTable(table, 100, RoomRules.Okey);
            }
            yield return Round(host, friend, "43", 100);
            if (!host)
            {
                Runner.GoHome();
                yield return new WaitForSecondsRealtime(3);
                Check(Town.Visiting < 0 && !S.Owns(CareerGoods.Sofa), "kendi evine dönüldü");
                yield return Shot("44_kendi_evi");
            }
            yield return Meet("ev_bitti");
        }

        // ---------- Uyku ----------

        static IEnumerator Night(bool host, int friend)
        {
            int day = S.Data.day;
            yield return Meet("gece");
            if (host)
            {
                HouseMode.Layout.Beds[0].Target.GetComponent<HouseInteractable>().Use();
                yield return new WaitForSecondsRealtime(1.2f);
                CareerMode.Sleep();
                Check(Town.InBed, "yatağa girildi");
                yield return new WaitForSecondsRealtime(2);
                yield return Shot("50_uyku");
                Check(S.Data.day == day, "öteki ayaktayken sabah olmaz");
                yield return Meet("yattim");
            }
            else
            {
                yield return Meet("yattim");
                HouseMode.Layout.Beds[0].Target.GetComponent<HouseInteractable>().Use();
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Shot("50_uyku");
                CareerMode.Sleep();
            }
            yield return Until(() => S.Data.day == day + 1, "birlikte sabah oldu", 40);
            yield return new WaitForSecondsRealtime(1);
            yield return Shot("51_sabah");
            app.UI.CloseCareerPage();
        }
    }
}
