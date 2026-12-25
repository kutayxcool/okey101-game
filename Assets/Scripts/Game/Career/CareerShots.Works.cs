using System.Collections;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Benzinlik ve sanayi denemesi (-okeyCareerPart sehir:10): depo doldurma, market, tamir, atölye ekranı, garaj; gündüz ve gece görüntüleri.
    internal static partial class CareerShots
    {
        static IEnumerator Ride(RideData d, Vector3 at, float yaw)
        {
            var rides = CityRides.Current;
            if (CityRides.Riding != null) rides.Dismount();
            (d.x, d.z, d.yaw) = (at.x, at.z, yaw);
            yield return Stand(at + new Vector3(1.5f, 1.62f, 1.5f), at + Vector3.up, .4f);
            rides.Refresh();
            rides.Mount(d);
            yield return new WaitForSeconds(.4f);
        }

        static IEnumerator CityServices()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            var rides = CityRides.Current;
            var station = CityStation.Current;
            var works = CityWorks.Current;
            Check(station && works, "benzinlik ve sanayi kuruldu");
            if (!station || !works) yield break;
            if (s.RideOf(0) == null) s.BuyRide(0, RichCity.Home, 8, 0, out _);
            if (s.RideOf(2) == null) { s.Data.money += 40000; s.BuyRide(2, RichCity.Home, 11, 0, out _); }
            RideData d = s.RideOf(0), far = s.RideOf(2);
            Vector3 G(float x, float y, float z) => CityStation.There(x, y, z);
            Vector3 W(float x, float y, float z) => CityWorks.There(x, y, z);

            // Pompa: yoldan yanaşır, R'nin işi depoyu doldurur.
            Fed();
            d.burnt = 70;
            d.wear = 0;
            yield return Ride(d, G(-8.5f, 0, 5.5f), 180);
            rides.Auto.Enqueue(new Vector2(G(-8.0f, 0, 1).x, G(-8.0f, 0, 1).z));
            rides.Auto.Enqueue(new Vector2(G(-6.0f, 0, -2.4f).x, G(-6.0f, 0, -2.4f).z));
            rides.Auto.Enqueue(new Vector2(G(-1.4f, 0, -2.9f).x, G(-1.4f, 0, -2.9f).z));
            for (float until = Time.time + 9; rides.Auto.Count > 0 && Time.time < until;) yield return null;
            rides.Hold = true;
            yield return new WaitForSeconds(1.2f);
            Check(rides.Auto.Count == 0, $"motor pompaya yanaştı {HouseMode.Walker.transform.position:F1}");
            var offer = station.Serve(d);
            Check(offer != null && offer.Value.prompt.Contains("Depoyu doldur"), $"pompada R'nin işi: {offer?.prompt}");
            yield return Shot("s0_pompa");
            long had = s.Data.money;
            offer?.go();
            yield return new WaitForSeconds(1.6f);
            Check(station.Filling(d), "depo doluyor");
            rides.Turn(120, 6);
            yield return new WaitForSeconds(.3f);
            yield return Shot("s1_dolarken");
            for (float until = Time.time + 9; station.Filling(d) && Time.time < until;) yield return null;
            Check(CareerState.Fuel(d) > 99 && s.Data.money < had, $"depo %{CareerState.Fuel(d):F0}, ödenen {had - s.Data.money}");
            yield return new WaitForSeconds(.3f);
            yield return Shot("s2_doldu");
            Check(station.Serve(d) == null, "dolu depoya pompa çalışmaz");
            rides.Hold = false;
            rides.Dismount();

            // Yakıt bitince yedekle sürünür.
            d.burnt = 100;
            Check(Mathf.Approximately(CareerState.TopSpeed(d), CareerState.ReserveSpeed), "boş depoyla yolda kalınmaz, yavaş gidilir");
            d.burnt = 30;

            foreach (float hour in new[] { 11f, 21.5f })
            {
                s.Data.minute = hour * 60;
                Fed();
                string h = $"{(int)hour}";
                foreach (var (name, at, look) in new[]
                {
                    ("benzinlik_yol", G(9, 1.7f, 9), G(0, 2.6f, -6)), ("benzinlik_kuzey", G(-15, 1.7f, 6), G(-1, 2.4f, -8)), ("market_ic", G(4.6f, 1.8f, -13.9f), G(-3, 1.3f, -15.6f)),
                    ("sanayi_yol", W(8, 1.7f, 10), W(-1, 2.8f, -8)), ("sanayi_kapi", W(0, 1.75f, 4), W(0, 2.8f, -12)), ("sanayi_avlu", W(3, 1.75f, -3), W(-9, 1.8f, -13)),
                    ("sanayi_boya", W(1.6f, 1.75f, -8.6f), W(-.6f, 1.5f, -17)), ("sanayi_garaj", W(8, 1.75f, -8.4f), W(9.6f, 1.4f, -17)), ("sanayi_cay", W(5.6f, 1.75f, -7.6f), W(10.4f, 1.2f, -4.6f)),
                    ("rich_dogu", new Vector3(RichCity.RichX + 58, Apartman.StreetY + 2.2f, RichCity.South - 3), new Vector3(RichCity.RichX + 30, Apartman.StreetY + 6, RichCity.South + 18)),
                    ("rich_bati", new Vector3(RichCity.RichX - 20, Apartman.StreetY + 2.2f, RichCity.South - 3), new Vector3(RichCity.RichX + 8, Apartman.StreetY + 6, RichCity.South + 18)),
                })
                {
                    yield return Stand(at, look, .6f);
                    var m = new Meter();
                    for (float until = Time.unscaledTime + .6f; Time.unscaledTime < until;) { yield return null; m.Tick(); }
                    Debug.Log($"OKEY hizmet hız {name} saat {h}: {m}");
                    yield return Shot($"t{h}_{name}");
                }
            }
            s.Data.minute = 12 * 60;
            Fed();

            // Market ve garaj defteri.
            int bag = s.BagTotal;
            string said = s.BuyDish(Dishes.Simit, true);
            Check(s.BagTotal == bag + 1, $"marketten alınan çantada: {said}");
            Check(!CityWorks.Here(far) && works.Bring(far) && CityWorks.Here(far), "uzaktaki motor garaja bedava geldi");
            yield return Stand(W(6.8f, 1.75f, -8.6f), W(11, .8f, -13), .5f);
            yield return Shot("u0_garajda");
            ui.GaragePage();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("u1_garaj_defteri");
            ui.CloseCareerPage();
            // Garajdan sürerek çıkılır.
            rides.Mount(far);
            yield return new WaitForSeconds(.3f);
            foreach (var p in new[] { W(11, 0, -8), W(3, 0, -4.5f), W(0, 0, 3) }) rides.Auto.Enqueue(new Vector2(p.x, p.z));
            for (float until = Time.time + 10; rides.Auto.Count > 0 && Time.time < until;) yield return null;
            Check(rides.Auto.Count == 0, $"garajdan sürerek çıkıldı {HouseMode.Walker.transform.position:F1}");
            rides.Auto.Clear();
            for (float until = Time.time + 6; Mathf.Abs(rides.Speed) > .5f && Time.time < until;) yield return null;
            rides.Dismount();

            // Tamir: sarı çerçevede.
            d.wear = 62;
            yield return Ride(d, W(-9.2f, 0, -6.6f), 270);
            offer = works.Serve(d);
            Check(offer != null && offer.Value.prompt.Contains("Tamir"), $"tamirhanede R'nin işi: {offer?.prompt}");
            offer?.go();
            yield return new WaitForSeconds(.5f);
            yield return Shot("u2_tamir");
            yield return new WaitForSeconds(2.2f);
            Check(d.wear == 0, "tamir bitti");

            // Atölye: motorun üstünden girilir, her sayfa ve işin kendisi.
            yield return Ride(d, W(0, 0, -6.4f), 270);
            offer = works.Serve(d);
            Check(offer != null && offer.Value.prompt.Contains("Atölye"), $"kabinin önünde R'nin işi: {offer?.prompt}");
            offer?.go();
            yield return null;
            var shop = CityGarage.Current;
            Check(shop, "atölye ekranı açıldı");
            if (!shop) yield break;
            s.Data.money = 20000;
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("v0_boya");
            shop.Try(new RideLook { Paint = 8, Stripe = 3, Neon = 0, Plate = null });
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("v1_boya_secili");
            shop.Show(1);
            yield return new WaitForSecondsRealtime(.3f);
            yield return Shot("v2_serit");
            shop.Try(new RideLook { Paint = 8, Stripe = 3, Neon = 3, Plate = "34 KUTU 1" });
            shop.Show(2);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("v3_plaka");
            shop.Show(3);
            shop.View(-40, 7, 3.1f);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("v4_neon");
            shop.Show(4);
            yield return new WaitForSecondsRealtime(.3f);
            yield return Shot("v5_tamir");
            had = s.Data.money;
            int price = CareerState.WorkshopPrice(d, shop.Look);
            shop.Do();
            yield return new WaitForSecondsRealtime(.7f);
            yield return Shot("v6_sis");
            for (float until = Time.unscaledTime + 6; shop.Working && Time.unscaledTime < until;) yield return null;
            yield return new WaitForSecondsRealtime(.3f);
            yield return Shot("v7_bitti");
            Check(had - s.Data.money == price && d.paint == 8 && d.stripe == 3 && d.neon == 3 && d.plate == "34 KUTU 1", $"iş yapıldı, {price} ödendi: {d.paint}/{d.stripe}/{d.neon}/{d.plate}");
            shop.Leave();
            yield return new WaitForSeconds(.5f);
            Check(!CityGarage.Current && CityRides.Riding == d && !Runner.Busy, "çıkınca yine motorun üstünde");
            Check(rides.Machine != null && rides.Machine.Look.Equals(new RideLook(d)), "sokaktaki motor yeni boyasında");
            yield return Shot("v8_cikis");
            rides.Turn(150, 4);
            yield return new WaitForSeconds(.3f);
            yield return Shot("v9_kask");
            rides.Dismount();
            // Gece neonla yolda.
            s.Data.minute = 22 * 60;
            Fed();
            yield return Ride(d, new Vector3(RichCity.East - 1.6f, Apartman.StreetY, -40), 180);
            rides.Auto.Enqueue(new Vector2(RichCity.East - 1.6f, -75));
            rides.Turn(35, 6);
            yield return new WaitForSeconds(1.4f);
            rides.Turn(35, 6);
            yield return Shot("w0_neon_gece");
            rides.Auto.Clear();
            for (float until = Time.time + 6; Mathf.Abs(rides.Speed) > .5f && Time.time < until;) yield return null;
            rides.Dismount();
            // Yürüyerek atölye: vazgeçince hiçbir şey değişmez.
            CityGarage.Open(d, Runner);
            yield return new WaitForSecondsRealtime(.4f);
            shop = CityGarage.Current;
            bool opened = shop;
            had = s.Data.money;
            if (shop) { shop.Try(new RideLook { Paint = 2 }); yield return new WaitForSecondsRealtime(.3f); shop.Leave(); }
            yield return new WaitForSeconds(.4f);
            Check(opened && s.Data.money == had && d.paint == 8 && CityRides.Riding == null, "vazgeçince motor eski hâliyle çıktı");
            yield return Shot("w1_yaya_cikis");
            // Plakanın iki motorda da çamurluğun üstünde durduğu görülür.
            CityGarage.Open(far, Runner);
            yield return new WaitForSecondsRealtime(.4f);
            shop = CityGarage.Current;
            if (!shop) yield break;
            shop.Show(2);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("w2_plaka_dogan");
            shop.Leave();
        }
    }
}
