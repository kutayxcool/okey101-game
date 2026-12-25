using System.Collections;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Araba, bisiklet ve scooter denemesi (-okeyCareerPart sehir:12): galeri, Veysel'in yeni sergisi, satın alma, her aracın sürüşü, pompa, atölye, garaj, trafik.
    internal static partial class CareerShots
    {
        // Verilen noktalardan geçer; süre dolarsa kalanı döner.
        static IEnumerator Through(float seconds, params Vector3[] points)
        {
            var rides = CityRides.Current;
            rides.Auto.Clear();
            foreach (var p in points) rides.Auto.Enqueue(new Vector2(p.x, p.z));
            for (float until = Time.time + seconds; rides.Auto.Count > 0 && Time.time < until;) yield return null;
        }

        static IEnumerator Halt()
        {
            var rides = CityRides.Current;
            rides.Auto.Clear();
            rides.Hold = true;
            for (float until = Time.time + 6; Mathf.Abs(rides.Speed) > .2f && Time.time < until;) yield return null;
            rides.Hold = false;
        }

        static IEnumerator CityCars()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            var rides = CityRides.Current;
            Check(CityGallery.Current, "galeri kuruldu");
            if (!CityGallery.Current) yield break;
            Vector3 L(float x, float y, float z) => CityGallery.There(x, y, z);
            const float East = RichCity.East, South = RichCity.South;
            float ground = Apartman.StreetY;
            foreach (float hour in new[] { 11f, 21.5f })
            {
                s.Data.minute = hour * 60;
                Fed();
                foreach (var (name, at, look) in new[]
                {
                    ("yol", L(9, 1.75f, 10.5f), L(-2, 3, -6)), ("cephe", L(-15, 1.75f, 6.5f), L(1, 3, -6)), ("salon", L(-.4f, 1.75f, -5.6f), L(1.5f, 1.1f, -13)),
                    ("sag", L(1.2f, 1.75f, -14.4f), L(5, .9f, -8.6f)), ("sol", L(-5.6f, 1.75f, -6.4f), L(-9.6f, .9f, -9.4f)), ("tezgah", L(6.4f, 1.75f, -11.6f), L(10, 1.4f, -16)), ("kose", L(-6.6f, 1.75f, -14), L(-12, .9f, -15.8f)),
                    ("veysel", Sk(-14.4f, 1.75f, -113.5f), Sk(-24, .9f, -119.5f)), ("veysel_sag", Sk(-15.2f, 1.75f, -124.6f), Sk(-23, .8f, -118))
                })
                {
                    yield return Stand(at, look, .9f);
                    var m = new Meter();
                    for (float until = Time.unscaledTime + .5f; Time.unscaledTime < until;) { yield return null; m.Tick(); }
                    Debug.Log($"OKEY galeri hız {(int)hour} {name}: {m}");
                    yield return Shot($"g{(int)hour}_{name}");
                }
            }
            s.Data.minute = 11 * 60;
            Fed();
            s.Data.money = 2500000;
            // Defterin dört sayfası.
            foreach (int first in new[] { 0, 3, 5, 7 })
            {
                ui.YardPanel(first, -1, true);
                yield return new WaitForSecondsRealtime(.35f);
                yield return Shot($"y_sayfa_{first}");
                ui.CloseCareerPage();
            }
            // On araç alınır; hiçbiri ötekine binmez.
            for (int i = 0; i < CareerState.RideModels.Length; i++)
            {
                if (s.RideOf(i) != null) continue;
                var (x, z, yaw) = i >= CityGallery.First ? CityGallery.Handover(i) : CityYard.Handover(i);
                Check(s.BuyRide(i, x, z, yaw, out var why), $"{CareerState.RideModels[i].Name} alındı {why}");
                rides.Refresh();
                Physics.SyncTransforms();
            }
            bool apart = true;
            foreach (var d in s.Rides) apart &= CityRides.Free(d.model, d.x, d.z, d.yaw, d);
            Check(apart, "teslim edilenler üst üste binmiyor");
            Check(CityGallery.Current && s.Rides.Count == 10, "on araç");
            yield return Stand(L(12, 1.75f, 9.5f), L(4, .8f, -2), .8f);
            yield return Shot("t_galeri_onu");
            yield return Stand(Sk(-12.4f, 1.75f, -112), Sk(-17, .6f, -121), .8f);
            yield return Shot("t_veysel_onu");

            // Sürüş denemelerinde yol boştur; trafik en sonda geri gelir.
            var traffic = Object.FindAnyObjectByType<CityTraffic>();
            traffic.gameObject.SetActive(false);
            // Her aracın yanından, arkasından ve içinden görünüşü; düz yolda hızı.
            foreach (int model in new[] { 3, 4, 5, 6, 7, 8, 9 })
            {
                Fed();
                var d = s.RideOf(model);
                var m = CareerState.RideModels[model];
                d.wear = 0;
                yield return Ride(d, new Vector3(East - 1.75f, ground, 64), 180);
                foreach (var (name, around, up) in new[] { ("arka", 0f, 4f), ("yan", 90f, 2f), ("on", 150f, 4f) })
                {
                    rides.Turn(around, up);
                    yield return new WaitForSeconds(.25f);
                    yield return Shot($"a{model}_{name}");
                }
                rides.Turn(0, 0);
                int hits = rides.Crashes;
                float top = 0, low = 9, high = -9;
                rides.Auto.Clear();
                rides.Auto.Enqueue(new Vector2(East - 1.75f, 30));
                rides.Auto.Enqueue(new Vector2(East - 1.75f, 6));
                rides.Auto.Enqueue(new Vector2(East - 1.75f, -40));
                bool took = false;
                for (float until = Time.time + 9; rides.Auto.Count > 0 && Time.time < until;)
                {
                    yield return null;
                    top = Mathf.Max(top, rides.Kmh);
                    float y = rides.Machine.Root.localPosition.y;
                    (low, high) = (Mathf.Min(low, y), Mathf.Max(high, y));
                    if (took || rides.Kmh < Mathf.Min(24, m.Kmh * .6f)) continue;
                    took = true;
                    rides.FirstPerson = true;
                    yield return new WaitForSeconds(.5f);
                    yield return Shot($"a{model}_ic");
                    rides.FirstPerson = false;
                }
                Check(rides.Crashes == hits, $"{m.Name} düz yolda çarpmadı");
                Check(top > 20 && high - low < .3f, $"{m.Name} en çok {top:F0} km/sa, yükseklik {low:F2}..{high:F2}");
                yield return Halt();
                rides.Dismount();
                yield return new WaitForSeconds(.2f);
                var me = HouseMode.Walker.transform.localPosition;
                float away = Vector2.Distance(new Vector2(me.x, me.z), new Vector2(d.x, d.z));
                Check(HouseMode.Walker.enabled && away < rides_reach(model) && me.y < ground + .5f, $"{m.Name} yanına inildi, {away:F1} m");
                s.FetchRide(d, East + 60, 40 + model * 6, 0, true); // yoldan kaldır
                rides.Refresh();
            }
            static float rides_reach(int model) => Vehicle.Size(model).half + 1.6f;

            // Araba köşeyi döner, kaldırıma çıkar, duvara vurur.
            {
                Fed();
                var d = s.RideOf(6);
                d.wear = 0;
                yield return Ride(d, new Vector3(East - 1.75f, ground, South + 42), 180);
                int hits = rides.Crashes;
                yield return Through(16, new Vector3(East - 1.4f, 0, South + 1), new Vector3(East - 14, 0, South + 1.8f), new Vector3(East - 26, 0, South + 1.8f));
                Check(rides.Auto.Count == 0 && rides.Crashes == hits, $"araba köşeyi döndü {HouseMode.Walker.transform.localPosition:F1}, çarpma {rides.Crashes - hits}");
                yield return Shot("b0_kose");
                yield return Through(8, new Vector3(East - 40, 0, South + 1.8f));
                yield return Halt();
                // Galerinin önündeki kaldırım: tekerler taşın üstüne çıkar.
                yield return Ride(d, L(-6, 0, 5.4f), 200);
                yield return Through(5, L(-8.6f, 0, -3.4f)); // hedefe dört buçuk metre kala durur
                yield return Halt();
                float up1 = rides.Machine.Root.localPosition.y - (ground - StreetBuilder.Offset.y);
                rides.Turn(120, 4);
                yield return new WaitForSeconds(.3f);
                yield return Shot("b1_kaldirim");
                Check(up1 is > .03f and < .2f, $"araba kaldırımda {up1:F2} m");
                float wear = d.wear;
                yield return Ride(d, new Vector3(RichCity.Home, ground, -140), 90);
                hits = rides.Crashes;
                rides.Auto.Clear();
                rides.Auto.Enqueue(new Vector2(40, -140));
                for (float until = Time.time + 5; rides.Crashes == hits && Time.time < until;) yield return null;
                yield return new WaitForSeconds(.3f);
                yield return Shot("b2_carpma");
                Check(d.wear > wear + 1 && d.x < RichCity.Home + 5.5f, $"araba duvarda durdu x={d.x:F1}, hasar {d.wear:F0}");
                yield return Halt();
                rides.Dismount();
            }

            // Pompa ve atölye arabayla.
            {
                Fed();
                var d = s.RideOf(5);
                d.burnt = 60;
                var p1 = CityStation.There(-8.0f, 0, -2.6f);
                yield return Ride(d, new Vector3(p1.x, ground + .12f, p1.z), 180);
                yield return Through(6, CityStation.There(1.6f, 0, -2.6f));
                yield return Halt();
                yield return new WaitForSeconds(.3f);
                var offer = CityStation.Current.Serve(d);
                Check(offer != null, $"arabayla pompada R: {offer?.prompt}");
                offer?.go();
                yield return new WaitForSeconds(1.2f);
                rides.Turn(120, 6);
                yield return new WaitForSeconds(.3f);
                yield return Shot("c0_pompa");
                for (float until = Time.time + 9; CityStation.Current.Filling(d) && Time.time < until;) yield return null;
                Check(CareerState.Fuel(d) > 99, $"arabanın deposu %{CareerState.Fuel(d):F0}");
                rides.Dismount();
                Check(CityStation.Current.Serve(s.RideOf(3)) == null, "bisiklet pompada iş yapmaz");
            }
            foreach (int model in new[] { 9, 3 })
            {
                var d = s.RideOf(model);
                CityGarage.Open(d, Runner);
                yield return new WaitForSecondsRealtime(.6f);
                var shop = CityGarage.Current;
                Check(shop, $"atölye {CareerState.RideModels[model].Name}");
                if (!shop) continue;
                yield return Shot($"d{model}_boya");
                shop.Show(1);
                yield return new WaitForSecondsRealtime(.4f);
                yield return Shot($"d{model}_serit");
                if (CareerState.RideModels[model].Plated) { shop.Show(2); yield return new WaitForSecondsRealtime(.4f); yield return Shot($"d{model}_plaka"); }
                shop.Show(3);
                shop.Try(new RideLook { Paint = 9, Stripe = 5, Neon = 1, Plate = model == 9 ? "KAPTAN" : null });
                yield return new WaitForSecondsRealtime(.4f);
                yield return Shot($"d{model}_neon");
                shop.Do();
                for (float until = Time.realtimeSinceStartup + 8; shop.Working && Time.realtimeSinceStartup < until;) yield return null;
                Check(d.neon == 1 && d.paint == 9, $"süslendi {d.paint}/{d.stripe}/{d.neon} {d.plate}");
                shop.Leave();
                yield return new WaitForSeconds(.4f);
                yield return Shot($"d{model}_cikis");
            }
            // Bütün araçlar garaja: sığmayan kaldırımda bekler.
            foreach (var d in s.Rides) if (!CityWorks.Here(d)) CityWorks.Current.Bring(d);
            apart = true;
            foreach (var d in s.Rides) apart &= CityRides.Free(d.model, d.x, d.z, d.yaw, d);
            Check(apart, "garajdakiler üst üste binmiyor");
            yield return Stand(CityWorks.There(8.6f, 1.75f, 3.2f), CityWorks.There(8.6f, .8f, -13), .8f);
            yield return Shot("d_garaj");
            ui.GaragePage();
            yield return new WaitForSecondsRealtime(.35f);
            yield return Shot("d_garaj_defteri");
            ui.CloseCareerPage();

            // Gece: farlar, stoplar ve neon.
            s.Data.minute = 21.5f * 60;
            Fed();
            CityPolice.Current.Place((RichCity.Home + 4.2f, 41, 0));
            CityPolice.Current.Hold = true;
            yield return Ride(s.RideOf(9), new Vector3(East - 1.75f, ground, 40), 180);
            yield return new WaitForSeconds(1.2f);
            yield return Shot("n_arka");
            rides.Turn(145, 5);
            yield return new WaitForSeconds(.3f);
            yield return Shot("n_on");
            rides.Turn(0, 0);
            rides.FirstPerson = true;
            yield return new WaitForSeconds(.4f);
            yield return Shot("n_ic");
            rides.FirstPerson = false;
            yield return Halt();
            traffic.gameObject.SetActive(true);
            // Yolun ortasında bırakılan arabada trafik durur, uzun sürerse araba garaja çekilir.
            var left = s.RideOf(7);
            yield return Ride(left, new Vector3(East + 1.2f, ground, 10), 0);
            rides.Dismount();
            yield return Stand(new Vector3(East - 4.9f, ground + 1.75f, 24), new Vector3(East + 1, ground + .8f, 6), 1);
            // Garajın gözleri doluysa önündeki kaldırıma konur.
            bool Gone() => Mathf.Abs(left.x - East) > 3.6f && left.z < RichCity.WorksTo;
            for (float until = Time.time + 70; !Gone() && Time.time < until;) yield return null;
            Check(Gone(), $"yolu kapatan araba garaja çekildi ({left.x:F0}, {left.z:F0})");
            yield return Shot("n_trafik");
            for (int i = 0; i < 10; i++) if (s.RideOf(i) is { } d) s.SellRide(d);
            rides.Refresh();
            Check(s.Rides.Count == 0, "hepsi geri satıldı");
        }
    }
}
