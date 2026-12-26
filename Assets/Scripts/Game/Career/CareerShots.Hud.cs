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
    }
}
