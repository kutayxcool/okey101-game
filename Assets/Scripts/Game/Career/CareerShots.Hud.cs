using System.Collections;
using System.Linq;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Yürüyüş ekranının kartları, Esc sayfası ve grafik seçenekleri: her seçenek açıkken ve kapalıyken.
    internal static partial class CareerShots
    {
        static bool PressCard(string text)
        {
            // Üst üste iki sayfa açıksa öndekinin (daha derindeki) düğmesi.
            var b = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(o => o.isActiveAndEnabled && o.GetComponentInChildren<Text>() is { } t && t.Said().StartsWith(text))
                .OrderByDescending(o => o.GetComponentsInParent<Transform>().Length).FirstOrDefault();
            if (b) b.onClick.Invoke();
            Check(b, "düğme: " + text);
            return b;
        }

        static IEnumerator HudTour()
        {
            var s = CareerMode.State;
            var data = s.Data;
            data.minute = 18 * 60 + 40;
            data.money = 12450;
            Runner.MoneyChanged();
            var from = StreetBuilder.Offset + new Vector3(-7.3f, 1.75f, 3.2f);
            var to = from + new Vector3(-1, -.05f, -8);
            int hud = GraphicsLook.Hud, set = Mathf.Max(0, GraphicsLook.Set);
            for (int i = 0; i < GraphicsLook.Sets.Length; i++)
            {
                GraphicsLook.Use(i);
                yield return View("g" + i + "_" + new[] { "hafif", "dengeli", "guzel" }[i], from, to);
            }
            foreach (int size in new[] { 1, 3, 0, 2 })
            {
                while (GraphicsLook.Hud != size) GraphicsLook.NextHud();
                yield return View("h" + size + "_yazi", from, to);
            }
            // Sarhoş, aç, hâlin etkisinde ve üçüncü günden sonra: kart alt alta dizilir.
            data.day = 4;
            data.needs.drunk = 45;
            Runner.Ui.CareerHud();
            yield return View("i_sarhos", from, to);
            data.needs.drunk = 0;
            HouseHud.Toggle();
            yield return new WaitForSecondsRealtime(.3f);
            yield return Shot("j_esc");
            if (PressCard("Ayarlar ve Grafik"))
            {
                yield return null;
                yield return Shot("k_ayarlar");
                if (PressCard("Grafik ayarları")) { yield return null; yield return Shot("l_grafik"); PressCard("← Geri"); yield return null; PressCard("← Geri"); }
            }
            yield return null;
            yield return Shot("m_esc_yine");
            HouseHud.Toggle();
            GraphicsLook.Use(set);
            while (GraphicsLook.Hud != hud) GraphicsLook.NextHud();
        }

        // Sahne seçenekleri: aynı yerler önce kapalı, sonra açık. Kare süresi de yazılır.
        static IEnumerator LookTour()
        {
            var data = CareerMode.State.Data;
            data.money = 12450;
            Vector3 S(float x, float y, float z) => StreetBuilder.Offset + new Vector3(x, y, z);
            Vector3 K(float x, float y, float z) => CityQuay.There(x, y, z);
            Vector3 D(float x, float y, float z) => new(RichCity.Home + x, Apartman.StreetY + y, z);
            int set = Mathf.Max(0, GraphicsLook.Set);
            var spots = new (string name, int hour, Vector3 from, Vector3 to)[]
            {
                ("a_sokak", 13, S(-7.3f, 1.75f, 3.2f), S(-8.3f, 1.70f, -4.8f)),
                ("b_agac", 13, S(-9.6f, 1.7f, -4.2f), S(-7.25f, 2.3f, -9)),
                ("c_bahce", 13, S(17.4f, 1.7f, 3.5f), S(13, 1.2f, 9)),
                ("d_kaldirim", 13, S(-6.6f, 1.65f, -5), S(-5.4f, .2f, -7.4f)),
                ("e_yol", 13, D(0, 1.7f, -30), D(-1, .6f, -40)),
                ("f_deniz", 13, K(4.4f, 1.75f, 107.6f), K(10, .2f, 122)),
                ("g_deniz_aksam", 18, K(60, 1.75f, 107.6f), K(74, 1.2f, 135)),
                ("h_gece", 22, S(-7.3f, 1.75f, 3.2f), S(-8.3f, 1.70f, -4.8f)),
                ("i_gece_yol", 22, D(0, 1.7f, -30), D(-1, 2.0f, -46)),
                ("j_salon", 15, H(-.3f, 1.62f, -.9f), H(-3.6f, .7f, -2.6f)),
                ("k_parke", 15, H(-3.6f, 1.5f, -.6f), H(-2.6f, 0, -2.0f))
            };
            for (int on = 0; on < 2; on++)
            {
                GraphicsLook.Use(1);
                if (on == 0) for (int i = (int)GraphicsLook.Item.Relief; i <= (int)GraphicsLook.Item.Ripple; i++) GraphicsLook.Next(i);
                foreach (var (name, hour, from, to) in spots)
                {
                    data.minute = hour * 60;
                    Fed();
                    yield return Stand(from, to, .5f);
                    yield return View(name + on, from, to);
                    float t = Time.realtimeSinceStartup;
                    for (int f = 0; f < 40; f++) yield return null;
                    Debug.Log($"OKEY kare {name}{on} {(Time.realtimeSinceStartup - t) / 40 * 1000:F1} ms");
                }
            }
            GraphicsLook.Use(set);
        }
    }
}
