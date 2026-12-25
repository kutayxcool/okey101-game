using System.Collections;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Eski Yokuş: üç ağız, halka sokak, meydan, dört dükkân ve esnafı (-okeyCareerPart sehir:18).
    internal static partial class CareerShots
    {
        static IEnumerator HillTour()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            s.Data.money = 60000;
            s.Data.minute = 14 * 60;
            Fed();
            Vector3 H(float x, float y, float z) => CityHill.There(x, y, z);
            const float T = CityHill.Top + .12f, L = CityHill.Ledge + .12f;
            foreach (var (name, at, look) in new[]
            {
                ("h01_agiz", H(1.4f, 1.8f, -60), H(0, 5, -30)), ("h02_yokus", H(.6f, 1.9f, -46), H(0, 7, -14)), ("h03_kavsak", H(.4f, L + 1.7f, -32), H(0, T + 1, -12)),
                ("h04_yukaridan", H(0, T + 1.7f, -11.5f), H(0, 1, -52)), ("h05_halka_guney", H(12, L + 1.7f, -31.4f), H(33, L + 1, -10)), ("h06_halka_bati", H(-33, L + 1.7f, 16), H(-33, L + 1, -8)),
                ("h07_merdiven_alt", H(-54, 1.9f, 4), H(-30, 5, 4)), ("h08_merdiven", H(-31, L + 1.7f, 4.4f), H(-13, T, 4)), ("h09_sahaf", H(55.5f, 1.9f, 4), H(30, 4.6f, 4)),
                ("h10_halka_kuzey", H(-12, L + 1.7f, 31.4f), H(14, L + 1, 31)), ("m1_meydan", H(0, T + 1.7f, -9.4f), H(0, T + 1.4f, 6)), ("m2_guney", H(1.4f, T + 1.7f, 8.8f), H(0, T + 1.4f, -11)),
                ("m3_manzara", H(-1, T + 1.75f, 9.4f), H(-8, T - 4, 90)), ("m4_dogu", H(-9, T + 1.7f, 2.6f), H(13, T + 1.4f, -3)), ("m5_bati", H(9, T + 1.7f, 2.6f), H(-13, T + 1.4f, -3)),
                ("m6_cay", H(3.4f, T + 1.7f, 4), H(9, T + .8f, 8)), ("z1_ust_guney", H(8, 40, -66), H(0, 2, -6)), ("z2_ust_kuzey", H(-26, 34, 52), H(0, 4, 0)), ("z3_ust_dogu", H(62, 30, -20), H(6, 3, 0)),
                ("k1_kule", H(-1, T + 1.7f, -4), H(-6, T + 5, 13)), ("k2_kule_ic", H(-5.9f, T + 1.7f, 10.2f), H(-7.4f, T + 1.5f, 15)), ("k3_kol", H(-7.9f, T + 1.75f, 11.8f), H(-7.9f, T + 2.6f, 16)), ("k4_kol4", H(-3.9f, T + CityHill.Deck - 1.7f, 11.8f), H(-8.6f, T + CityHill.Deck, 11.6f)),
                ("k5_seyir", H(-5.5f, T + CityHill.Deck + 1.7f, 15), H(6, T, 100)), ("k6_seyir_ic", H(-3.4f, T + CityHill.Deck + 1.7f, 16.2f), H(-7, T + CityHill.Deck + 1, 12)), ("k7_guney", H(-3.6f, T + CityHill.Deck + 1.7f, 12), H(6, 2, -60)),
                ("s1_firin", H(8.5f, T + 1.7f, -10), H(8.5f, T + 1.3f, -17)), ("s2_berber", H(-8.5f, T + 1.7f, -10), H(-8.5f, T + 1.3f, -17)), ("s3_tursucu", H(-12, T + 1.7f, -4.5f), H(-19, T + 1.3f, -4.5f)),
                ("s4_sahaf", H(12, T + 1.7f, -4.5f), H(19, T + 1.3f, -4.5f)), ("s5_firin_ic", H(7, T + 1.7f, -14.6f), H(11, T + 1.2f, -17)), ("s6_berber_ic", H(-7, T + 1.7f, -12), H(-11.4f, T + 1.2f, -14.4f)),
                ("s7_sahaf_ic", H(14, T + 1.7f, -5.8f), H(19, T + 1.4f, -1.6f))
            }) yield return Street(name, at, look);

            foreach (var (name, eye, face) in new[]
            {
                ("Fırıncı Emine", H(9.0f, T + 1.65f, -15.1f), H(9.05f, T + 1.35f, -16.9f)), ("Berber Rıfat", H(-8.5f, T + 1.65f, -15.1f), H(-8.5f, T + 1.35f, -16.9f)),
                ("Turşucu Nuri", H(-17.1f, T + 1.65f, -4.5f), H(-18.9f, T + 1.35f, -4.5f)), ("Sahaf Münir", H(17.1f, T + 1.65f, -4.5f), H(18.9f, T + 1.35f, -4.5f))
            })
            {
                yield return Stand(eye, face, .5f);
                var act = HouseInteraction.Instance.Aimed();
                Check(act && act.name == name, $"{name} bakılıyor: {(act ? act.name : "yok")}");
                string tag = name.Split(' ')[1].ToLowerInvariant();
                yield return Shot("e_" + tag);
                if (!act || act.name != name) continue;
                act.Use();
                yield return new WaitForSecondsRealtime(name == "Berber Rıfat" ? 3 : .6f);
                yield return Shot("f_" + tag);
                ui.CloseCareerPage();
                yield return null;
            }
            // Kuleye yürüyerek çıkılır: merdivenin beş kolu, sonunda seyir katı.
            {
                float tx = CityHill.TowerX, tz = CityHill.TowerZ;
                yield return Stand(H(tx, T + 1.65f, 9.4f), H(tx, T + 1.6f, 14), .3f);
                var body = HouseMode.Walker.GetComponent<CharacterController>();
                HouseMode.Walker.enabled = false;
                foreach (var (x, z) in new[] { (0f, -4f), (0, -2.02f), (-2.02f, -2.02f), (-2.02f, 2.02f), (2.02f, 2.02f), (2.02f, -2.02f), (-2.02f, -2.02f), (-2.02f, 2.3f), (.9f, 1.9f) })
                {
                    var goal = HouseMode.Root.TransformPoint(H(tx + x, 0, tz + z));
                    for (int i = 0; i < 240; i++)
                    {
                        var d = goal - body.transform.position;
                        d.y = 0;
                        if (d.magnitude < .06f) break;
                        body.Move(d.normalized * Mathf.Min(.06f, d.magnitude) + Vector3.down * .08f);
                    }
                    yield return null;
                }
                var top = HouseMode.Root.InverseTransformPoint(HouseMode.Eye.transform.position) - H(tx, T + CityHill.Deck, tz);
                Check(Mathf.Abs(top.x - .9f) < .3f && Mathf.Abs(top.z - 1.9f) < .3f && top.y is > 1.3f and < 2.1f, $"kuleye yürüyerek çıkılıyor {top}");
                HouseMode.Walker.enabled = true;
                yield return Shot("k8_cikti");
            }
            int fame = s.Data.fame;
            Check(s.Shave() && s.Data.fame == fame + 1 && !s.Shave(), "tıraş günde bir");
            Check(s.BuyBook(0) && s.HasBook(0) && !s.BuyBook(0), "kitap bir kez okunur");
            ui.BookPage();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("g_kitaplar");
            ui.CloseCareerPage();
            s.Data.minute = 21 * 60;
            yield return new WaitForSecondsRealtime(1);
            foreach (var (name, at, look) in new[]
            {
                ("n1_meydan_gece", H(1.4f, T + 1.7f, 8.8f), H(0, T + 1.4f, -11)), ("n2_yokus_gece", H(.6f, 1.9f, -46), H(0, 7, -14)), ("n3_halka_gece", H(12, L + 1.7f, -31.4f), H(33, L + 1, -10)), ("n4_merdiven_gece", H(-31, L + 1.7f, 4.4f), H(-13, T, 4))
            }) yield return Street(name, at, look);
            // Telefondaki harita.
            Runner.Phone.Toggle(); yield return new WaitForSecondsRealtime(.8f); Runner.Phone.CityApp((int)RichCity.Place.Hill);
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("p_harita");
            Runner.Phone.Close();
        }
    }
}
