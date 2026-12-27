using System.Collections;
using System.IO;
using System.Linq;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // İki oyunla ortak dünya denemesi: bölüm 9 ev, para ve araç; 10 dükkân; 11 gece, kopma ve kapanış; 12 arka oda; 13 saksılar ve paketleme; 14 kavga.
    internal static partial class TownShots
    {
        // İki oyuncu: önce birbirleriyle dövüşürler, sonra arkadaş ötekinin kavgasına yardım eder (-okeyTownPart 14).
        static IEnumerator OneFight(bool host, int friend)
        {
            var ring = CityFight.Current;
            (CareerShots.folder, CareerShots.tail) = (folder, "_" + who);
            CityWatch.Current.Send = CityCrowd.Current.Send = false;
            S.Data.minute = 14 * 60;
            Vector3 On(float z, float up = 1.68f) => new(RichCity.Home + 4.95f, Apartman.StreetY + up, z);
            yield return CareerShots.Stand(On(host ? -30 : -28.3f), On(host ? -28.3f : -30, 1.45f), 2);
            yield return Meet("karsi_karsiya");
            yield return new WaitForSeconds(1);
            yield return Shot("20_once");
            var body = Town.Person(friend)?.Body;
            Check(body != null, "arkadaş karşımda");
            if (body == null) yield break;
            if (host)
            {
                CareerShots.found = body.Frame.GetComponent<FightMark>();
                yield return CareerShots.Dare();
            }
            else yield return Until(() => CityFight.On, "arkadaş bana sataştı", 20);
            yield return Meet("basladi");
            yield return CareerShots.Brawl(host, "21");
            yield return new WaitForSeconds(host ? .5f : .9f);
            if (host) CareerShots.Face(body.Frame, .4f);
            yield return Shot("22_bayildi");
            if (!host)
            {
                yield return CareerShots.Woke();
                yield return Shot("23_hastane");
                Check(S.Money < CareerState.StartMoney, $"hastane parası, kalan {S.Money}");
            }
            else Check(S.Money == CareerState.StartMoney, "kazananın cebi değişmedi");
            yield return Meet("bitti1", 40);

            // Kurucu bir yayaya sataşır, arkadaşı yardıma gelir.
            yield return CareerShots.Stand(On(host ? -30 : -27), On(host ? -20 : -30, 1.45f), 2);
            if (host)
            {
                yield return CareerShots.Passer(m => m.Kind == FoeKind.Passer && m.From < 0);
                Check(CareerShots.found, "yaya bulundu");
                if (CareerShots.found) yield return CareerShots.Dare();
                if (CityFight.On) ring.Now.All[1].Brain = null;
                ring.Force = (false, true, false);
                yield return Meet("yayada");
                float until = Time.time + 35;
                while (CityFight.On && Time.time < until) yield return null;
                Check(!CityFight.On, "arkadaşın vuruşlarıyla bitti");
                ring.Force = null;
                yield return new WaitForSeconds(1);
                yield return Shot("32_yerde");
            }
            else
            {
                yield return Meet("yayada", 80);
                FightMark foe = null;
                for (float t = 0; foe == null && t < 8; t += Time.deltaTime)
                {
                    foreach (var m in Object.FindObjectsByType<FightMark>(FindObjectsSortMode.None)) if (m.Kind == FoeKind.Passer && FightMark.Holds(m.F)) foe = m;
                    yield return null;
                }
                Check(foe, "arkadaşın kavgası görünüyor");
                if (foe)
                {
                    var at = HouseMode.Root.InverseTransformPoint(foe.transform.position);
                    yield return CareerShots.Stand(at + new Vector3(0, 1.68f, 1.6f), at + Vector3.up * 1.35f, .4f);
                    yield return Shot("30_uzaktan");
                    CareerShots.found = foe;
                    yield return CareerShots.Dare();
                    yield return CareerShots.Brawl(true, "31");
                    yield return new WaitForSeconds(1);
                    yield return Shot("32_yerde");
                }
            }
            yield return Meet("bitti2", 60);
        }

        static IEnumerator WorldPlay(string join, ushort port, int part)
        {
            var ui = app.UI;
            bool host = join == null;
            ui.WorldPage();
            yield return new WaitForSecondsRealtime(.8f);
            yield return Shot("01_sayfa");
            string code = Path.Combine(folder, "kod.txt");
            if (host)
            {
                ui.EnterCareer(true);
                yield return Until(() => CareerMode.Active && Runner.Places.Ready && !Runner.Busy, "kariyer açıldı", 60);
                ui.CloseCareerPage();
                yield return new WaitForSecondsRealtime(1);
                ui.ToggleTown();
                yield return Shot("02_acma");
                TownLife.Share(app, online, port);
                yield return Until(() => TownLife.Shared, "dünya açıldı");
                yield return Shot("03_acildi");
                ui.CloseCareerPage();
                if (online) File.WriteAllText(code, Town.Code);
                yield return Meet("kuruldu");
            }
            else
            {
                yield return Meet("kuruldu", 90);
                TownLife.Join(app, online ? File.ReadAllText(code) : null, join, port);
                yield return Until(() => TownLife.Shared && CareerMode.Active && Runner.Places.Ready, "dünyaya girildi", 60);
                if (!TownLife.On) { yield return Quit(); yield break; }
                yield return new WaitForSecondsRealtime(2);
                yield return Shot("03_girdi");
                ui.CloseCareerPage();
            }
            yield return Until(() => Town.Friends.Any(), "arkadaş dünyada");
            int friend = Town.Friends.FirstOrDefault();
            yield return Meet("tanistik");
            Check(S.Money == CareerState.StartMoney, $"herkes kendi cebiyle başlar ({S.Money})");
            Check(S.InWorld && S.Joined && S.Follows == !host, "ortak dünyada");
            yield return Same("giris");

            if (part == 9) yield return OneHome(host, friend);
            if (part == 10) yield return OneShop(host, friend);
            if (part == 11) yield return OneNight(host, friend);
            if (part == 12) yield return OneBackRoom(host, friend);
            if (part == 13) yield return OneGarden(host);
            if (part == 14) yield return OneFight(host, friend);

            yield return Meet("bitti");
            if (host)
            {
                long cash = S.Money;
                Town.Close();
                yield return new WaitForSecondsRealtime(2);
                Check(CareerMode.Active && !TownLife.On && !S.InWorld && S.Joined && S.Money == cash, "dünya kapandı, kurucu tek başına sürüyor");
                float clock = S.Data.minute;
                yield return new WaitForSecondsRealtime(3);
                Check(S.Data.minute > clock, "kurucunun saati işliyor");
                yield return Shot("90_tek_basina");
                ui.LeaveHouse();
                yield return new WaitForSecondsRealtime(2);
            }
            else
            {
                yield return Until(() => !CareerMode.Active && !HouseMode.Active, "kurucu kapatınca menüye dönüldü", 12);
                yield return Shot("90_menu");
            }
            yield return Quit();
        }

        // İki oyundaki dünya alan alan aynı mı? Kendi kendine akan dükkân hâli ayrıca bakılır.
        static IEnumerator Same(string step)
        {
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Meet(step + "_esit");
            yield return new WaitForSecondsRealtime(.6f);
            var mine = Town.Marks().Select(m => m.ToString()).ToArray();
            File.WriteAllText(Path.Combine(folder, $"{step}_iz.{who}.gecici"), string.Join(" ", mine));
            File.Move(Path.Combine(folder, $"{step}_iz.{who}.gecici"), Path.Combine(folder, $"{step}_iz.{who}"));
            string file = Path.Combine(folder, $"{step}_iz.{other}");
            for (float until = Time.unscaledTime + 10; !File.Exists(file) && Time.unscaledTime < until;) yield return null;
            var theirs = File.Exists(file) ? File.ReadAllText(file).Split(' ') : new string[0];
            var off = Enumerable.Range(0, mine.Length).Where(i => CareerState.WorldFields[i] != "live" && (i >= theirs.Length || theirs[i] != mine[i])).Select(i => CareerState.WorldFields[i]).ToArray();
            Check(off.Length == 0, $"dünyalar aynı: {step} {string.Join(",", off)}");
        }

        // ---------- Saksılar ----------

        // Biri eker, öbürü sular ve toplar; toplanan yaprak, pişen mal ve kap ikisinin de elindedir.
        static IEnumerator OneGarden(bool host)
        {
            S.Data.money = 20000;
            Runner.MoneyChanged();
            string why = null;
            Stand(new Vector3(host ? -3.35f : -2.6f, 1.62f, -2.7f), new Vector3(-3.14f, .7f, -4.12f));
            yield return Meet("saksi");
            if (host)
            {
                Check(S.BuySeed(Plant.Tea, 2), "tohum alındı");
                var p = S.PotNow(0);
                Check(Growing.SkipFill(p, out why) && Growing.SkipSow(p, Plant.Tea, S.Data.fame, out why) && S.KeepPot(p, out why), "çay ekildi " + why);
                yield return Until(() => S.PotNow(0).Watered, "arkadaşın verdiği su göründü");
                Check(S.BuyPot(out why), "saksı alındı " + why);
                S.BuyWraps(Pack.Jar, 5);
            }
            else
            {
                yield return Until(() => S.PotNow(0) is { PlantId: (int)Plant.Tea }, "arkadaşın ektiği göründü");
                var p = S.PotNow(0);
                Check(Growing.SkipPour(p, out why) && S.KeepPot(p, out why), "su verildi " + why);
                yield return Until(() => S.HasPot(1) && S.Wraps(Pack.Jar) == 5, "arkadaşın aldığı saksı ve kavanozlar göründü");
            }
            yield return Same("ekim");
            if (host)
            {
                var g = S.Data.craft.garden.pots.Find(o => o.Spot == 0);
                (g.Growth, g.Elapsed, g.Balanced) = (1, Growing.Length(g), Growing.Length(g));
            }
            yield return Until(() => S.PotNow(0).Growth >= 1, "olgunluğu ikisi de gördü");
            GrowCorner.Fresh();
            yield return new WaitForSecondsRealtime(.8f);
            yield return Shot("80_saksi");
            int had = S.Leaves(Brew.Tea);
            yield return Meet("olgun");
            if (!host)
            {
                var p = S.PotNow(0);
                Check(Growing.SkipClip(p, out why) && S.Reap(p, out _, out why), "çay toplandı " + why);
            }
            yield return Until(() => S.Leaves(Brew.Tea) > had && S.PotNow(0).PlantId < 0, "toplanan yaprak ortak rafta");
            yield return Meet("toplandi");
            if (host) Check(S.Cook(Brew.Tea, new int[0], .8f, out _) >= 0, "arkadaşın yaprağından mal pişti");
            yield return Until(() => S.Stock.Count > 0, "pişen mal ortak zulada");
            yield return Meet("pisti");
            if (!host)
            {
                var o = S.Stock[0];
                Check(S.Wrap(o.recipe, o.grade, Pack.Jar, false, out why) >= 0, "kavanozlandı " + why);
            }
            yield return Until(() => S.Wraps(Pack.Jar) < 5, "kavanoz ikisinde de eksildi");
            yield return Same("paket");
            app.UI.GardenPage(null);
            yield return Shot("81_defter");
            app.UI.CloseCareerPage();
        }

        // ---------- Arka oda ----------

        // Kurucu masa alır, ikisinin odasında da durur; bahissiz oyun ve fasulyeyle poker birlikte oynanır.
        static IEnumerator OneBackRoom(bool host, int friend)
        {
            const float X = BackRoom.X;
            if (host)
            {
                S.Data.money = 60000;
                foreach (var (id, x, z) in new[] { (DecorShop.Pool, X + 2.5f, -2.6f), (DecorShop.HomePoker, X + 4.6f, 1f) })
                    Check(HomePieces.Plan.Place(id, x, z, HomePieces.BackRoom, S.Home.items) is { } item && S.BuyHome(item, out _), "alındı " + DecorShop.Of(id).Name);
                Runner.Home.Refresh();
                Runner.MoneyChanged();
            }
            yield return Until(() => Runner.Home.Decor.Bodies.Exists(b => b.Item.id == DecorShop.HomePoker), "masa ikisinde de duruyor");
            Stand(new Vector3(X + (host ? .9f : 1.9f), 1.63f, .9f), new Vector3(X + 4.6f, .9f, 1));
            yield return Meet("arkaoda");
            yield return Until(() => Town.Person(friend)?.Shown == true, "arka odada birbirini görüyorlar");
            yield return new WaitForSecondsRealtime(1);
            yield return Shot("70_arka_oda");
            foreach (var (id, game, name) in new[] { (DecorShop.Pool, RoomRules.Bilardo, "71"), (DecorShop.HomePoker, RoomRules.Poker, "72") })
            {
                long money = S.Money;
                yield return Meet(name + "kur");
                if (host)
                {
                    var body = Runner.Home.Decor.Bodies.Find(b => b.Item.id == id);
                    body.transform.Find("Oyun kur").GetComponent<HouseInteractable>().Use();
                    yield return Shot(name + "_kagit");
                    app.UI.CloseCareerPage();
                    Runner.HostTable(Runner.Tables.Count - 1, 0, game);
                }
                yield return Round(host, friend, name, 0);
                Check(S.Money == money && !S.Seated && !S.Beans, name + " sonrası cep aynı");
            }
        }

        // ---------- Ev, para, araç, sokak ----------

        static IEnumerator OneHome(bool host, int friend)
        {
            // Aynı evde birbirini görmek.
            Stand(host ? new Vector3(-1.2f, 1.63f, -3.6f) : new Vector3(-3.6f, 1.63f, -1.2f), host ? new Vector3(-3.4f, 1.2f, -1.6f) : new Vector3(-1.2f, 1.2f, -3.6f));
            yield return Meet("ev");
            yield return Until(() => Town.Person(friend)?.Shown == true, "evde birbirini görüyorlar");
            Check(Town.WhereIs(friend) == "Evde", "yeri: " + Town.WhereIs(friend));

            // Eşya: ikisi de alır, ikisinin evinde de durur.
            S.Data.money = 40000;
            foreach (int g in host ? new[] { CareerGoods.Sofa, CareerGoods.Rug } : new[] { CareerGoods.Tv, CareerGoods.Kitchen }) Check(S.Buy(g, out string no), $"eşya {g} alındı {no}");
            Runner.Home.Refresh(true);
            Runner.MoneyChanged();
            yield return Until(() => new[] { CareerGoods.Sofa, CareerGoods.Rug, CareerGoods.Tv, CareerGoods.Kitchen }.All(S.Owns), "eşyalar ortak");
            yield return new WaitForSecondsRealtime(1);
            yield return Shot("10_ev");
            yield return Same("esya");

            // Ortak hesap.
            long before = S.Money;
            if (host) { Check(S.Deposit(5000, "Kutay"), "para yatırıldı"); yield return Until(() => S.Data.kasa == 3500, "arkadaş hesaptan çekti"); }
            else
            {
                yield return Until(() => S.Data.kasa == 5000, "ortak hesapta 5000 göründü");
                Check(S.Withdraw(1500, "Zulal") && S.Money == before + 1500, "ortak hesaptan çekildi");
            }
            int owed = S.Owed;
            yield return Meet("hesap");
            if (!host) Check(S.PayFromKasa("Zulal") == 3500, "borcun bir kısmı ortak hesaptan ödendi");
            yield return Until(() => S.Owed == owed - 3500 && S.Data.kasa == 0, "borç ikisinde de düştü");
            app.UI.ToggleTown();
            yield return Shot("11_dunyamiz");
            app.UI.CloseCareerPage();
            Runner.Phone.Open();
            yield return new WaitForSecondsRealtime(1);
            Runner.Phone.BankApp();
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("12_banka");
            Runner.Phone.Close(true);
            yield return Same("para");

            // Araç: kurucu alır, arkadaşı sürer.
            var road = new Vector3(-13.9f, Apartman.StreetY, 0);
            Stand(road + new Vector3(host ? -3 : -2, 1.76f, host ? -100 : -98), road + new Vector3(0, 1, -96));
            yield return Meet("sokak");
            if (host)
            {
                S.Data.money = 60000;
                Check(S.BuyRide(2, road.x, -96, 180, out string no), "motor alındı " + no);
                CityRides.Current.Refresh();
            }
            yield return Until(() => S.RideOf(2) != null, "motor ikisinde de var");
            yield return new WaitForSecondsRealtime(1);
            yield return Shot("13_motor");
            yield return Meet("motor");
            if (!host)
            {
                CityRides.Current.Mount(S.RideOf(2));
                Check(CityRides.Riding == S.RideOf(2), "arkadaşın aldığı motora binildi");
                yield return Meet("bindi");
                CityRides.Current.Auto.Enqueue(new Vector2(road.x, -122));
                for (float until = Time.time + 12; CityRides.Current.Auto.Count > 0 && Time.time < until;) yield return null;
                CityRides.Current.Hold = true;
                yield return new WaitForSecondsRealtime(2);
                CityRides.Current.Hold = false;
                CityRides.Current.Dismount();
                yield return Meet("indi");
            }
            else
            {
                yield return Meet("bindi");
                yield return Until(() => Town.Rider(2) == friend, "arkadaş motoru sürüyor");
                CityRides.Current.Mount(S.RideOf(2));
                Check(CityRides.Riding == null, "arkadaşın sürdüğü motora ikinci kez binilmez");
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Shot("14_suruyor");
                yield return Meet("indi");
                yield return new WaitForSecondsRealtime(2);
                var d = S.RideOf(2);
                Check(d.z < -112, $"motor bırakıldığı yerde ({d.z:F0})");
            }
            yield return Same("arac");

            // Sokak: aynı arabalar, aynı yayalar.
            Stand(road + new Vector3(host ? -5 : -4.2f, 1.76f, -108), road + new Vector3(0, 1.2f, -128));
            yield return Meet("cadde");
            yield return new WaitForSecondsRealtime(6);
            yield return Meet("cadde_bak");
            yield return Shot("15_cadde");
            Debug.Log("OKEY mahalle arabalar " + CityTraffic.Current.Where());
            Debug.Log($"OKEY mahalle yayalar kendi={CityCrowd.Current.Own} arkadaşın={CityCrowd.Current.Theirs}");
            Check(CityCrowd.Current.Theirs > 0, "arkadaşın yayaları görünüyor");

            // Uzaktaki arkadaşın işareti ve yanına gitmek.
            if (!host) Stand(road + new Vector3(-4.2f, 1.76f, -30), road + new Vector3(0, 1.2f, -100));
            yield return Meet("uzak");
            yield return new WaitForSecondsRealtime(1.5f);
            Town.GoNear(friend);
            yield return Shot("16_uzak");
            Check(CityMap.GoalName == Town.NameOf(friend), "arkadaşın yolu haritada");
            CityMap.Forget();
        }

        // ---------- Dükkân ----------

        static IEnumerator OneShop(bool host, int friend)
        {
            if (host)
            {
                (S.Data.money, S.Data.phone.model) = (3000000, 3); // dükkân işi akıllı telefon ister
                Check(Runner.Venues.Grant(VenueKind.Kiraathane, 0, 1, out string no) != null, "dükkân alındı " + no);
                Runner.MoneyChanged();
            }
            yield return Until(() => S.VenueOf(VenueKind.Kiraathane) != null, "dükkân ikisinde de var");
            yield return Until(() => (bool)Lot, "dükkân kuruldu", 30);
            if (!Lot) yield break;
            yield return new WaitForSecondsRealtime(3);
            var v = S.VenueOf(VenueKind.Kiraathane);
            Check(OwnShop.Current && OwnShop.Current.Bodies.Count == v.D.decor.items.Count, $"eşyası tam: {OwnShop.Current?.Bodies.Count}/{v.D.decor.items.Count}");
            yield return Meet("dukkan");
            if (!host)
            {
                // Arkadaş dükkânı donatıp açar; kurucu dışarıda kalır.
                S.Data.money = 100000;
                for (int i = 0; i < v.D.stock.Length; i++) v.D.stock[i] = v.Unlocked(i) ? 60 : 0;
                Stand(Shop(3.6f, 1.62f, -1.2f), Shop(1.6f, 1.1f, -7));
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Until(() => v.Runs, "içerideki dükkânı yürütüyor");
                if (!v.D.open) Check(v.Flip(out string why), "arkadaş dükkânı açtı " + why);
            }
            else
            {
                Stand(Shop(-1.8f, 1.65f, 9), Shop(.5f, 2, 0));
                yield return Until(() => !v.Runs, "dışarıdaki dükkânı bıraktı");
                yield return Until(() => v.D.open, "dükkânın açıldığı duyuldu");
            }
            yield return Meet("acik");
            yield return Until(() => v.Parties.Count > 0, "müşteri geldi", 60);
            yield return new WaitForSecondsRealtime(4);
            yield return Shot("20_dukkan");
            // Kurucu da girer: aynı müşterileri görürler.
            if (host) Stand(Shop(1.2f, 1.62f, -1.2f), Shop(1.6f, 1.1f, -7));
            yield return Meet("iceride");
            yield return new WaitForSecondsRealtime(3);
            yield return Shot("21_birlikte");
            string state = string.Join(" ", v.Parties.Select(p => string.Join(",", p.Guests.Select(g => g.Step))));
            Debug.Log($"OKEY mahalle masalar {state} yürüten={(v.Runs ? "ben" : "arkadaş")} kasa={v.D.till} bugün={v.D.today}");
            Check(Town.Person(friend)?.Shown == true, "dükkânda birbirini görüyorlar");
            // Biri eşya koyar, ötekinde görünür.
            int items = v.D.decor.items.Count;
            yield return Meet("esya_koy");
            if (host)
            {
                var copy = JsonUtility.FromJson<DecorItem>(JsonUtility.ToJson(v.D.decor.items[0]));
                (copy.x, copy.z) = (copy.x + .4f, copy.z + .4f);
                v.D.decor.items.Add(copy);
                OwnShop.Current.Add(copy);
            }
            yield return Until(() => v.D.decor.items.Count == items + 1 && OwnShop.Current.Bodies.Count == items + 1, "yeni eşya ikisinde de duruyor");
            // Arkadaş çıkar, dükkân kurucuya kalır.
            if (!host) Stand(Shop(-1.8f, 1.65f, 12), Shop(.5f, 2, 0));
            yield return Until(() => v.Runs == host, host ? "dükkân kurucuya geçti" : "dükkân bırakıldı");
            yield return new WaitForSecondsRealtime(5);
            if (host && v.D.open) v.Flip(out _);
            yield return Until(() => !v.D.open, "dükkân ikisinde de kapandı");
            yield return Until(() => v.Parties.Count == 0, "müşteriler gitti", 90); // siparişini bekler, gelmezse kalkar
            yield return Same("dukkan");
        }

        // ---------- Gece, kopma ----------

        static IEnumerator OneNight(bool host, int friend)
        {
            int day = S.Data.day;
            S.Data.money = 2000;
            if (host) S.Data.kasa = 1000;
            yield return Meet("gece");
            HouseMode.Layout.Beds[0].Target.GetComponent<HouseInteractable>().Use();
            yield return new WaitForSecondsRealtime(1.2f);
            if (host) { CareerMode.Sleep(); yield return Meet("yattim"); }
            else { yield return Meet("yattim"); yield return Shot("50_uyku"); CareerMode.Sleep(); }
            yield return Until(() => S.Data.day == day + 1, "birlikte sabah oldu", 40);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("51_sabah");
            app.UI.CloseCareerPage();
            Check(S.Money == 2000 + S.DailyIncome, $"harçlık herkese geldi ({S.Money})");
            Check(S.Data.worldDay == day + 1 && S.Data.kasa == 1000, $"dünyanın sabahı bir kez işlendi ({S.Data.worldDay}, {S.Data.kasa})");
            yield return Same("sabah");

            // Hat kopar; kopukken iki tarafta da değişiklik olur, dönünce ikisi de durur.
            yield return Meet("kopma");
            if (!host)
            {
                Town.Cut();
                yield return new WaitForSecondsRealtime(.3f);
                Check(Town.Lost, "hat koptu");
                S.Data.money = 40000;
                Check(S.Buy(CareerGoods.Tv, out _), "kopukken televizyon alındı");
                yield return Meet("koptu");
                yield return Until(() => !Town.Lost, "yeniden bağlandı", 40);
            }
            else
            {
                S.Data.money = 40000;
                Check(S.Buy(CareerGoods.Sofa, out _), "kurucu koltuk aldı");
                yield return Meet("koptu");
                yield return Until(() => Town.Friends.Any(), "arkadaş geri geldi", 40);
            }
            yield return Until(() => S.Owns(CareerGoods.Tv) && S.Owns(CareerGoods.Sofa), "kopukken yapılanlar birleşti");
            yield return Same("kopma");
        }
    }
}
