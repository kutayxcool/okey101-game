using System.Collections;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Kapalı Çarşı, geçitler, Depolar, kayıp taşlar ve şişeler (-okeyCareerPart sehir:16).
    internal static partial class CareerShots
    {
        static IEnumerator BazaarTour()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            s.Data.money = 60000;
            s.Data.minute = 14 * 60;
            Fed();
            Vector3 R(float x, float y, float z) => new(x, Apartman.StreetY + y, z);
            foreach (var (name, at, look) in new[]
            {
                ("a1_kervan_agzi", R(-16, 1.8f, -96), R(4, 2.0f, -92.6f)), ("a2_kervan", R(8, 1.8f, -93.4f), R(32, 1.6f, -92.4f)), ("a3_gecit_kuzey", R(30.2f, 1.8f, -89), R(31, 1.7f, -50)),
                ("a4_bati_kapisi", R(30.4f, 1.8f, -45.6f), R(38, 2.6f, -41.4f)), ("a5_dogu_gecidi", R(123.5f, 1.8f, -46), R(108, 2.2f, -41.6f)), ("a6_dogu_ici", R(109, 1.8f, -42.4f), R(92, 2.6f, -41.4f)),
                ("a7_avlu", R(60, 1.8f, -18), R(65, 1.7f, -6)), ("a8_avludan_carsi", R(67, 1.8f, -7.4f), R(63.6f, 2.6f, -20)), ("a9_guney", R(64.8f, 1.8f, -73), R(63.8f, 2.4f, -62)),
                ("b1_carsi_bati", CityBazaar.There(-26, 1.8f, 1.2f), CityBazaar.There(0, 2.2f, -.4f)), ("b2_carsi_dogu", CityBazaar.There(25, 1.8f, -1.4f), CityBazaar.There(0, 2.4f, .6f)),
                ("b3_kubbe", CityBazaar.There(-4.4f, 1.8f, -3.4f), CityBazaar.There(2, 4.6f, 2)), ("b4_kuzey_kol", CityBazaar.There(.8f, 1.8f, 4), CityBazaar.There(-1, 1.8f, 20)),
                ("b5_guney_kol", CityBazaar.There(-.8f, 1.8f, -4), CityBazaar.There(1, 1.8f, -20)),
                ("d1_depo_kapisi", R(107.5f, 1.8f, -99.6f), R(98, 1.8f, -106)), ("d2_avlu", CityDepots.There(30, 1.9f, -15), CityDepots.There(-4, 2.2f, 2)), ("d3_avlu_bati", CityDepots.There(8, 1.9f, -4), CityDepots.There(-24, 3, -12)), ("z1_depolar_ust", R(98, 34, -128), R(66, 0, -90)), ("z2_gecit_ust", R(2, 30, -112), R(38, 0, -66)), ("z3_avlu_ust", R(64, 16, -28), R(64, 0, -9)), ("a10_gecit_dirsek", R(35, 1.8f, -70.6f), R(35.2f, 1.9f, -52)), ("a11_avlu_ici", R(57.4f, 1.8f, -16.4f), R(66, 1.5f, -6)), ("a12_levha", R(-11.6f, 1.8f, -84), R(-8, 1.8f, -90.4f)),
                ("d4_depo2", CityDepots.There(7.2f, 1.8f, 3), CityDepots.There(7.4f, 1.7f, 14)), ("d5_kafes", CityDepots.There(6.4f, 1.8f, 11), CityDepots.There(11, 1.2f, 16.6f)), ("d6_yol", R(106.6f, 1.9f, -168), R(106.8f, 2, -120)),
                ("d7_yol_ici", R(105.4f, 1.9f, -140), R(107, 1.4f, -104))
            }) yield return Street(name, at, look);

            // Esnafın her birine bakılır, sayfası açılır.
            foreach (var (name, eye, face) in new[]
            {
                ("Kuyumcu Narin", CityBazaar.There(10.5f, 1.77f, 6.6f), CityBazaar.There(10.5f, 1.4f, 8.6f)), ("Halıcı Şevket", CityBazaar.There(12.2f, 1.77f, -7.0f), CityBazaar.There(12.4f, 1.4f, -8.95f)),
                ("Aktar Safiye", CityBazaar.There(-10.5f, 1.77f, 6.6f), CityBazaar.There(-10.5f, 1.4f, 8.6f)), ("Lokumcu Hamdi", CityBazaar.There(-10.5f, 1.77f, -6.6f), CityBazaar.There(-10.5f, 1.4f, -8.6f)),
                ("Antikacı Yakup", CityBazaar.There(-6.7f, 1.77f, 14.5f), CityBazaar.There(-8.7f, 1.4f, 14.5f)), ("Hurdacı Zeliha", CityDepots.There(4.4f, 1.65f, 2.9f), CityDepots.There(4.4f, 1.3f, 4.7f)),
                ("Bekçi Halit", CityDepots.There(25.8f, 1.65f, -4.2f), CityDepots.There(26.2f, 1.3f, -2.4f))
            })
            {
                yield return Stand(eye, face, .5f);
                var act = HouseInteraction.Instance.Aimed();
                Check(act && act.name == name, $"{name} bakılıyor: {(act ? act.name : "yok")}");
                yield return Shot("e_" + name.Split(' ')[1].ToLowerInvariant());
                if (!act || act.name != name) continue;
                act.Use();
                yield return new WaitForSecondsRealtime(name is "Halıcı Şevket" or "Antikacı Yakup" ? 3.2f : .6f);
                yield return Shot("f_" + name.Split(' ')[1].ToLowerInvariant());
                ui.CloseCareerPage();
                yield return null;
            }
            // Altın: al, ertesi güne geç, sat.
            Check(s.BuyGold(100) && s.Bazaar.gold == 100, "altın alındı");
            s.Data.day += 5;
            ui.GoldPage();
            yield return new WaitForSecondsRealtime(.5f);
            yield return Shot("g_altin");
            ui.CloseCareerPage();
            Check(s.SellGold(100) > 0 && s.Bazaar.gold == 0 && s.Bazaar.paid == 0, "altın satıldı");

            // Taşlar: her birinin yanına gidilir, bakılır; üçü alınır.
            long money = s.Money;
            for (int i = 0; i < CareerState.StoneCount; i++)
            {
                var spot = CityStones.Spots[i];
                yield return Stand(R(spot.x + 1.2f, spot.y + 1.9f, spot.z + .6f), R(spot.x, spot.y, spot.z), .9f);
                var p = CityStones.Current.Seat(i);
                HouseMode.Walker.enabled = false;
                var eye = HouseMode.Eye;
                eye.transform.SetPositionAndRotation(HouseMode.Root.TransformPoint(p + new Vector3(1.0f, 1.1f, .8f)), HouseMode.Root.rotation * Quaternion.LookRotation(new Vector3(-1.0f, -.9f, -.8f)));
                yield return null;
                Check(CityStones.Current.Shown(i), $"taş {i} görünüyor {p.y - Apartman.StreetY:F2}");
                yield return Shot($"t{i:00}");
                HouseMode.Walker.enabled = true;
            }
            for (int i = 0; i < 5; i++) Check(s.FindStone(i) > 0, $"taş {i} alındı");
            Check(s.Money > money && s.Stones == 5, $"taş parası geldi {s.Money - money}");

            // Şişeler: sokakta görünür, alınır, satılır.
            int seen = 0, got = 0;
            foreach (var (x, z) in new[] { (RichCity.Home + 1f, -70f), (RichCity.Home + 1f, -130f), (0f, -165f), (60f, -165f), (128f, -120f), (128f, -30f), (128f, 60f), (40f, 100f) })
            {
                yield return Stand(R(x, 1.8f, z), R(x, 1.6f, z + 5), 1.1f);
                for (int i = 0; i < CareerState.BottleSpots; i++)
                {
                    if (!CityBottles.Current.Shown(i)) continue;
                    seen++;
                    if (got == 0)
                    {
                        var p = CityBottles.Current.Seat(i);
                        yield return Stand(p + new Vector3(.9f, 1.75f, .7f), p + Vector3.up * .1f, .4f);
                        var act = HouseInteraction.Instance.Aimed();
                        Check(act && act.name == "Boş şişe", "şişeye bakılıyor: " + (act ? act.name : "yok"));
                        yield return Shot("h_sise");
                    }
                    if (s.TakeBottle(i)) got++;
                }
            }
            Check(got > 8, $"şişe toplandı {got}, görülen {seen}");
            Check(s.SellBottles() > 0 && s.Bazaar.bottles == 0, "şişeler satıldı");

            s.Data.minute = 21 * 60 + 30;
            foreach (var (name, at, look) in new[]
            {
                ("n1_kervan", R(8, 1.8f, -93.4f), R(32, 1.6f, -92.4f)), ("n2_gecit", R(30.2f, 1.8f, -76), R(31, 1.7f, -50)), ("n3_avlu", R(60, 1.8f, -18), R(65, 1.7f, -6)),
                ("n4_carsi", CityBazaar.There(-26, 1.8f, 1.2f), CityBazaar.There(0, 2.2f, -.4f)), ("n5_depo", CityDepots.There(30, 1.9f, -15), CityDepots.There(-4, 2.2f, 2)), ("n6_yol", R(105.4f, 1.9f, -140), R(107, 1.4f, -104))
            }) yield return Street(name, at, look);
        }
    }
}
