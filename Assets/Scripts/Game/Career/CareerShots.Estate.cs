using System.Collections;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Emlak denemesi (-okeyCareerPart sehir:14): ofis, üç ev ve odaları, satın alma, H ile dönüş, uyku, dolap, park, piyano, davet, işyeri kasaları.
    internal static partial class CareerShots
    {
        static IEnumerator RealEstate()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            Check(CityEstate.Current && CityHomes.All[1] && CityHomes.All[2] && CityHomes.All[3], "emlak ofisi ve üç ev kuruldu");
            if (!CityEstate.Current) yield break;
            Vector3 O(float x, float y, float z) => CityEstate.There(x, y, z);
            Vector3 K(float x, float y, float z) => CityHomes.There(HomeKind.Small, x, y, z);
            Vector3 B(float x, float y, float z) => CityHomes.There(HomeKind.Garden, x, y, z);
            Vector3 V(float x, float y, float z) => CityHomes.There(HomeKind.Villa, x, y, z);
            foreach (float hour in new[] { 13f, 21.5f })
            {
                s.Data.minute = hour * 60;
                Fed();
                foreach (var (name, at, look) in new[]
                {
                    ("ofis_yol", O(5, 1.75f, 9), O(-1, 1.9f, -4)), ("ofis_ic", O(-.2f, 1.75f, -2.8f), O(1.6f, 1.2f, -9)), ("ofis_maket", O(.9f, 1.75f, -4.4f), O(-3.4f, .9f, -7.4f)), ("nermin", O(2.6f, 1.75f, -6.2f), O(3.5f, 1.3f, -9.5f)),
                    ("kucuk_yol", K(5.4f, 1.75f, 9), K(-2, 2, -6)), ("kucuk_bahce", K(.4f, 1.75f, -.8f), K(-3, 1.6f, -5)), ("kucuk_salon", K(-.6f, 1.75f, -5.4f), K(1.6f, 1, -11)), ("kucuk_mutfak", K(-.9f, 1.75f, -9.2f), K(2.6f, 1, -12.4f)),
                    ("kucuk_yatak", K(-2.5f, 1.75f, -8.8f), K(-6.2f, .8f, -6)), ("kucuk_banyo", K(-2.5f, 1.75f, -11.3f), K(-6.6f, .7f, -11.2f)),
                    ("bahceli_yol", B(-6, 1.75f, 10), B(0, 3, -7)), ("bahceli_bahce", B(-2.2f, 1.75f, -1), B(-8.6f, .9f, -4)), ("bahceli_garaj", B(7.9f, 1.75f, .6f), B(7.9f, 1.3f, -12)),
                    ("bahceli_salon", B(-.6f, 1.75f, -6.6f), B(3.4f, 1, -11)), ("bahceli_kanepe", B(3, 1.75f, -7), B(-3, 1, -11)), ("bahceli_mutfak", B(-2.4f, 1.75f, -11.8f), B(2.4f, 1.1f, -16.6f)),
                    ("bahceli_yatak", B(-4.4f, 1.75f, -6.7f), B(-9.8f, .9f, -10)), ("bahceli_banyo", B(-4.5f, 1.75f, -12.7f), B(-9.6f, .8f, -16.2f)),
                    ("villa_yol", V(8, 1.75f, 9), V(-2, 3.4f, -9)), ("villa_avlu", V(5.4f, 1.75f, -1.4f), V(-6, 2.4f, -10)), ("villa_salon", V(.8f, 1.75f, -10.9f), V(2, 1, -20)), ("villa_tv", V(5.9f, 1.75f, -12), V(-4, 1.2f, -17.5f)),
                    ("villa_piyano", V(1.6f, 1.75f, -18.8f), V(5, .9f, -22)), ("villa_mutfak", V(-5.9f, 1.75f, -18.2f), V(-13, 1, -21.6f)), ("villa_yatak", V(-7, 1.75f, -11.2f), V(-15, .9f, -14)), ("villa_banyo", V(-9.6f, 1.75f, -14), V(-14.4f, .9f, -16.2f)),
                    ("villa_havuz", V(8.2f, 1.75f, -10.2f), V(13, .4f, -20)), ("villa_teras", V(8.4f, 1.75f, -27), V(12, 1.2f, -14)), ("villa_arka", V(-14, 1.75f, -28.6f), V(-2, 1.8f, -26))
                })
                {
                    yield return Stand(at, look, .6f);
                    var m = new Meter();
                    for (float until = Time.unscaledTime + .35f; Time.unscaledTime < until;) { yield return null; m.Tick(); }
                    Debug.Log($"OKEY emlak hız {(int)hour} {name}: {m}");
                    yield return Shot($"w{(int)hour}_{name}");
                }
            }
            s.Data.minute = 11 * 60;
            Fed();
            // İşyerlerinin tabelaları ve ilan ekranı.
            foreach (var (k, at, look) in new[]
            {
                (FirmKind.Cabs, CityTaxi.There(-4.2f, 1.75f, 2), CityTaxi.There(-6.2f, .6f, -.6f)), (FirmKind.Station, CityStation.There(6.4f, 1.75f, -9.8f), CityStation.There(8.6f, .6f, -12.6f)),
                (FirmKind.Gallery, CityGallery.There(10.4f, 1.75f, .2f), CityGallery.There(12.6f, .6f, -2.6f))
            })
            {
                yield return Stand(at, look, .5f);
                yield return Shot($"d_{k}");
            }
            yield return Stand(O(1.4f, 1.75f, -6), O(3.4f, 1.3f, -9.5f), .5f);
            s.Data.money = 150000;
            ui.EstatePanel();
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("e_evler");
            ui.EstatePanel(11);
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("e_isyerleri");
            ui.CloseCareerPage();
            yield return Living(s, HomeKind.Small, K);
            s.Data.money = 9000000;
            yield return Living(s, HomeKind.Garden, B);
            yield return Living(s, HomeKind.Villa, V);
            yield return Evening(s, V);
            yield return Tills(s, ui);
        }

        // Ev alınır, H ile gidilir, yürünür, yemek yenir, yatılır, sabah aynı evde kalkılır.
        static IEnumerator Living(CareerState s, HomeKind k, System.Func<float, float, float, Vector3> At)
        {
            string name = CareerState.Homes[(int)k].Name;
            Check(s.BuyHome(k, out var why) && s.Living == k, $"{name} alındı {why}");
            Vector3 Me() => HouseMode.Root.InverseTransformPoint(HouseMode.Walker.transform.position);
            yield return Stand(CityEstate.There(0, 1.75f, 4), CityEstate.There(0, 1.6f, 10), .3f);
            Runner.GoHome();
            yield return new WaitForSecondsRealtime(3.4f);
            Check(!Runner.Busy && CityHomes.Inside(k, Me()) && CareerRunner.AtHome, $"{name}: H ile eve {Me():F1}");
            yield return Shot($"h_{(int)k}_uyanma");
            // Bahçe kapısından yatağın başına kapıları açarak yürünür.
            var path = k switch
            {
                HomeKind.Small => new[] { (0f, 1.2f), (0f, -3.6f), (-.2f, -5.8f), (-1.2f, -7.1f), (-3.6f, -7.3f) },
                HomeKind.Garden => new[] { (0f, 1.2f), (0f, -4.8f), (-.2f, -7), (-2.6f, -7.6f), (-5.2f, -7.9f) },
                _ => new[] { (0f, 1.6f), (0f, -1.6f), (2.4f, -5), (0f, -8.6f), (0f, -11.2f), (-3.9f, -13.2f), (-6.6f, -13.2f) }
            };
            var (sx, sz) = path[0];
            yield return Stand(At(sx, 1.75f, sz), At(path[1].Item1, 1.6f, path[1].Item2), .4f);
            for (int i = 1; i < path.Length; i++)
            {
                var goal = At(path[i].Item1, 0, path[i].Item2);
                // Önündeki kapıyı açar.
                var eye = Me() + Vector3.up * 1.62f;
                var to = At(path[i].Item1, 1.3f, path[i].Item2) - eye;
                HouseMode.Walker.TeleportView(eye, new Vector3(4, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0));
                yield return null;
                var seen = HouseInteraction.Instance.Aimed();
                if (seen && seen.CurrentPrompt.StartsWith("Kapıyı aç")) { seen.Use(); yield return new WaitForSeconds(.7f); }
                yield return WalkAt(goal, 6);
            }
            var end = At(path[^1].Item1, 0, path[^1].Item2);
            Check(new Vector2(Me().x - end.x, Me().z - end.z).magnitude < .6f, $"{name}: yoldan yatağa yüründü, kalan {new Vector2(Me().x - end.x, Me().z - end.z).magnitude:F2}");
            Check(s.SnackReady && s.Snack() && !s.SnackReady, $"{name}: dolap günde bir öğün");
            // Araç evin yerine iner.
            if (s.Rides.Count == 0) s.BuyRide(0, 0, 0, 0, out _);
            foreach (var d in s.Rides)
            {
                var (x, z, _) = CityRides.Curb(d);
                Check(CityHomes.Over(k, new Vector3(x, 0, z)), $"{name}: {CareerState.RideModels[d.model].Name} evin park yerine {x:F1} {z:F1}");
                (d.x, d.z, d.yaw) = CityRides.Curb(d);
            }
            CityRides.Current.Refresh();
            // Yatak: uzanılır, F ile sabaha.
            var bed = CityHomes.Bed(k);
            HouseMode.Walker.TeleportView(bed.at + Vector3.up * 1.62f, new Vector3(30, bed.yaw, 0));
            yield return new WaitForSeconds(.3f);
            int day = s.Data.day;
            CareerMode.Sleep();
            yield return new WaitForSecondsRealtime(2.6f);
            yield return Shot($"h_{(int)k}_sabah");
            foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
                if (b.GetComponentInChildren<UnityEngine.UI.Text>() is { } t && t.text is "Güne Başla" or "Start the Day" or "Start the day") { b.onClick.Invoke(); break; }
            yield return Until(() => !Runner.Busy, 12);
            Check(s.Data.day == day + 1 && s.Data.minute >= 7 * 60 && s.Data.minute < 8 * 60 && CityHomes.Inside(k, Me()), $"{name}: sabah {s.Clock} evde uyandı {Me():F1}");
            Fed();
        }

        // Piyano ve davet: ekran kararmaz, konuklar terasta görünür.
        static IEnumerator Evening(CareerState s, System.Func<float, float, float, Vector3> V)
        {
            var night = CityHomes.All[3].GetComponent<VillaNight>();
            s.Data.minute = 20 * 60;
            Runner.Sky.Snap(s.Data.minute);
            yield return Stand(V(4.6f, 1.75f, -19.6f), V(4.6f, .9f, -21.6f), .4f);
            var keys = HouseInteraction.Instance.Aimed();
            Check(keys && keys.name == "Piyano", $"piyanoya bakıldı: {(keys ? keys.name : "yok")}");
            if (keys) keys.Use();
            yield return Until(() => night.Playing, 8);
            Check(night.Playing, "piyano çalıyor");
            yield return Shot("p_piyano");
            yield return Stand(V(-9.4f, 1.75f, -20.6f), V(-11, 1.1f, -20.6f), .4f);
            var call = HouseInteraction.Instance.Aimed();
            Check(call && call.name == "Davet" && call.Blocked() == null, $"davet verilebilir: {(call ? call.CurrentPrompt : "yok")}");
            if (call) call.Use();
            yield return new WaitForSeconds(.5f);
            Check(night.Guests >= 8 && s.Data.minute >= 21 * 60, $"davette {night.Guests} konuk, saat {s.Clock}");
            foreach (var (name, at, look) in new[] { ("p_davet_kapi", V(7.6f, 1.75f, -17.2f), V(11.6f, 1.2f, -23)), ("p_davet_havuz", V(9.2f, 1.75f, -9.8f), V(12, .9f, -21)), ("p_davet_dans", V(14.4f, 1.75f, -21.2f), V(11.4f, 1.1f, -23.4f)) })
            {
                yield return Stand(at, look, 1.2f);
                var m = new Meter();
                for (float until = Time.unscaledTime + .5f; Time.unscaledTime < until;) { yield return null; m.Tick(); }
                Debug.Log($"OKEY emlak hız {name}: {m}");
                yield return Shot(name);
            }
            yield return Stand(CityEstate.There(0, 1.75f, 4), CityEstate.There(0, 1.6f, -4), .6f);
            Check(!night.On, "ev sahibi gidince davet bitti");
        }

        // Üç işyeri: alınır, sabah kasalar dolar, elden ve telefonla toplanır, arıza giderilir.
        static IEnumerator Tills(CareerState s, Interface ui)
        {
            for (var k = FirmKind.Cabs; k <= FirmKind.Gallery; k++) Check(s.BuyFirm(k, out var why), $"{CareerState.Firms[(int)k].Name} alındı {why}");
            for (int i = 0; i < 2; i++) s.Morning(true);
            Fed();
            s.Data.minute = 12 * 60;
            Runner.Sky.Snap(s.Data.minute);
            yield return new WaitForSeconds(.7f);
            foreach (var (k, at) in new[] { (FirmKind.Cabs, CityTaxi.There(1.4f, 1.75f, -7.2f)), (FirmKind.Station, CityStation.There(-2.2f, 1.75f, -15.1f)), (FirmKind.Gallery, CityGallery.There(12.2f, 1.75f, -15)) })
            {
                var till = CityEstate.Current.Till(k);
                var f = s.FirmOf(k);
                Check(till.Owned && f.till > 0, $"{k} kasası dolu {f.till}");
                yield return Stand(at, HouseMode.Root.InverseTransformPoint(till.Spot) + Vector3.up * .55f, .6f);
                var seen = HouseInteraction.Instance.Aimed();
                yield return Shot($"k_{k}");
                bool mine = seen && seen.transform.IsChildOf(till.transform);
                Check(mine, $"{k} kasasına bakıldı: {(seen ? seen.name + " " + seen.CurrentPrompt : "yok")}");
                long before = s.Money, pay = f.till;
                f.trouble = 0;
                if (mine) seen.Use();
                Check(s.Money == before + pay && f.till == 0, $"{k} kasası alındı {pay}");
            }
            Check(s.Litre == 0 && s.CabShare == 0 && s.RidePrice(7) < CareerState.RideModels[7].Price, "sahibine kolaylık");
            s.Morning(true);
            Fed();
            var g = s.FirmOf(FirmKind.Gallery);
            (g.trouble, g.until) = (1, s.Data.day + 3);
            ui.EstatePanel(-1, -1, true);
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("e_benim_isyerleri");
            ui.EstatePanel(3);
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("e_benim_evler");
            ui.CloseCareerPage();
            s.Data.phone.model = PhoneShop.Models.Length - 1;
            for (int i = 0; i < 3; i++)
            {
                Phone.Current.ShowEstate(i);
                yield return new WaitForSecondsRealtime(.8f);
                yield return Shot($"z_emlak_{i}");
            }
            Phone.Current.CityApp((int)RichCity.Place.Villa);
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("z_harita");
            Phone.Current.Close(true);
            Check(s.SellHome(HomeKind.Villa) && s.Living == HomeKind.Flat && s.SellFirm(g), "villa ve galeri geri satıldı");
        }
    }
}
