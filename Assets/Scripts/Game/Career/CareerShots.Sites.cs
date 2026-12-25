using System.Collections;
using System.Linq;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Üretim yerleri: satılık levhaları, kapıları, içleri, zula ve çanta, usta, alt sıradaki gözler (-okeyCareerPart sehir:22).
    internal static partial class CareerShots
    {
        static IEnumerator SitesTour()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            var walker = HouseMode.Walker;
            s.Data.money = 5000;
            s.Data.fame = 100;
            s.Data.minute = 12 * 60;
            Fed();
            Vector3 At(CraftPlace p, float x, float y, float z) => CraftPlaces.There(p, x, y, z);
            var spots = new (CraftPlace kind, string name, Vector3 eye, Vector3 look)[]
            {
                (CraftPlace.Cage, "a1_kafes", At(CraftPlace.Cage, 9.4f, 1.7f, 13), At(CraftPlace.Cage, 9.4f, 1.5f, 15.4f)),
                (CraftPlace.Sweet, "a2_sekerci", At(CraftPlace.Sweet, -1, 1.75f, 1.6f), At(CraftPlace.Sweet, -1, .9f, -.5f)),
                (CraftPlace.Works, "a3_imalathane", At(CraftPlace.Works, -29.4f, 1.7f, 3.9f), At(CraftPlace.Works, -29.4f, 1.7f, 6)),
            };
            foreach (var (kind, name, eye, look) in spots)
            {
                yield return Stand(eye, look, .8f);
                var act = HouseInteraction.Instance.Aimed();
                Check(act && act.name == CareerState.CraftSites[(int)kind].Name, $"{kind} levhası okunuyor: {(act ? act.name : "yok")}");
                yield return Shot(name);
            }
            ui.SitePage(CraftPlace.Works);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("a4_ilan");
            ui.CloseCareerPage();
            yield return Stand(At(CraftPlace.Sweet, 0, 1.75f, 9), At(CraftPlace.Sweet, -1, 2.6f, -4), .8f);
            yield return Shot("b1_cephe");
            // Kapalıyken içeri girilmez.
            IEnumerator Walk(Vector3 from, Vector3 to, string what, bool passes)
            {
                yield return Stand(from, to, .3f);
                float until = Time.time + 6;
                walker.Drive = new Vector2(to.x, to.z);
                while (walker.Drive != null && Time.time < until) yield return null;
                walker.Drive = null;
                var me = walker.transform.localPosition;
                bool there = new Vector2(to.x - me.x, to.z - me.z).magnitude < .8f;
                Check(there == passes, $"{what}: {(there ? "girildi" : "girilmedi")}");
            }
            yield return Walk(At(CraftPlace.Sweet, -3.2f, 1.75f, 1), At(CraftPlace.Sweet, -3.2f, 1.75f, -3.6f), "kapalı şekerci", false);
            yield return Walk(At(CraftPlace.Works, -23.5f, 1.75f, 3), At(CraftPlace.Works, -23.5f, 1.75f, 9), "kapalı imalathane", false);
            s.Data.money = 400000;
            for (int i = 1; i < 4; i++) { Check(s.BuySite((CraftPlace)i), $"{(CraftPlace)i} alındı"); CraftPlaces.All[i].Refresh(); }
            s.Data.money = 60000;
            yield return new WaitForSeconds(1);
            yield return Walk(At(CraftPlace.Sweet, -3.2f, 1.75f, 1), At(CraftPlace.Sweet, -3.2f, 1.75f, -3.6f), "açık şekerci", true);
            yield return Walk(At(CraftPlace.Sweet, -3.2f, 1.75f, -3.6f), At(CraftPlace.Sweet, -3.2f, 1.75f, -7), "şekerci mutfağı", true);
            yield return Walk(At(CraftPlace.Works, -23.5f, 1.75f, 3), At(CraftPlace.Works, -23.5f, 1.75f, 9), "açık imalathane", true);
            yield return Walk(At(CraftPlace.Cage, 10.3f, 1.7f, 13.6f), At(CraftPlace.Cage, 10.3f, 1.7f, 16), "kafes", true);

            // Zulayı doldur: dört aileden mal.
            foreach (var (brew, mix) in new[] { (Brew.Tea, new[] { 0, 5 }), (Brew.Coffee, new[] { 4, 8, 15 }), (Brew.Lokum, new[] { 6, 7, 10, 13, 17 }), (Brew.Candy, new[] { 5, 2 }) })
                for (int k = 0; k < 2; k++)
                {
                    s.BuyLeaves(brew);
                    foreach (int m in mix) s.BuyExtra(m);
                    s.Cook(brew, mix, k == 0 ? .8f : .95f, out _, CraftPlace.Works);
                }
            Check(s.StockCount == 192, $"zulada {s.StockCount} paket");
            foreach (var spot in CraftPlaces.All) spot?.Refresh();
            var views = new (string name, Vector3 eye, Vector3 look)[]
            {
                ("c1_kafes", At(CraftPlace.Cage, 10.3f, 1.7f, 14.6f), At(CraftPlace.Cage, 10.2f, 1.0f, 16.7f)),
                ("d1_satis", At(CraftPlace.Sweet, -2, 1.75f, -2.1f), At(CraftPlace.Sweet, -7.4f, 1.2f, -4.6f)),
                ("d2_mutfak", At(CraftPlace.Sweet, -3.2f, 1.75f, -5.9f), At(CraftPlace.Sweet, -4.4f, 1.1f, -11.6f)),
                ("d3_raf", At(CraftPlace.Sweet, -1.2f, 1.75f, -7), At(CraftPlace.Sweet, 2.7f, 1.2f, -9.2f)),
                ("d4_avlu", At(CraftPlace.Sweet, 6.5f, 1.75f, .6f), At(CraftPlace.Sweet, 6.4f, 1, -9)),
                ("e1_kepenk", At(CraftPlace.Works, -26.4f, 1.75f, -1.6f), At(CraftPlace.Works, -23.2f, 2.0f, 9)),
                ("e2_ici", At(CraftPlace.Works, -22.4f, 1.75f, 7.4f), At(CraftPlace.Works, -28, 1.4f, 15)),
                ("e3_bant", At(CraftPlace.Works, -24, 1.75f, 8), At(CraftPlace.Works, -17, 1.3f, 14)),
                ("e4_kazan", At(CraftPlace.Works, -28.6f, 1.75f, 8), At(CraftPlace.Works, -30.8f, 1.2f, 13)),
                ("e5_usta", At(CraftPlace.Works, -22.8f, 1.7f, 13.4f), At(CraftPlace.Works, -22.8f, 1.3f, 15.6f)),
            };
            foreach (var (name, eye, look) in views) { yield return Stand(eye, look, 1.6f); yield return Shot(name); }
            var cevher = HouseInteraction.Instance.Aimed();
            Check(cevher && cevher.name == "Usta Cevher", $"usta konuşuyor: {(cevher ? cevher.name : "yok")}");
            foreach (var (what, eye, look) in new[]
                     {
                         ("Kafes ocağı", At(CraftPlace.Cage, 10.3f, 1.7f, 15.6f), At(CraftPlace.Cage, 10.3f, 1, 16.7f)), ("Tuğla ocak", At(CraftPlace.Sweet, -3.8f, 1.72f, -10), At(CraftPlace.Sweet, -3.8f, 1, -11.5f)),
                         ("Kaynatma hattı", At(CraftPlace.Works, -28.8f, 1.7f, 12), At(CraftPlace.Works, -30.6f, 1.2f, 12)), ("Tezgâh ocağı", At(CraftPlace.Works, -25.3f, 1.7f, 10.4f), At(CraftPlace.Works, -27, 1, 10.4f)),
                         ("Zula", At(CraftPlace.Sweet, 1, 1.72f, -8.7f), At(CraftPlace.Sweet, 2.7f, 1.2f, -8.7f)), ("Zula", At(CraftPlace.Works, -17.6f, 1.72f, 12), At(CraftPlace.Works, -15.7f, 1.4f, 12)),
                     })
            {
                yield return Stand(eye, look, .5f);
                var act = HouseInteraction.Instance.Aimed();
                Check(act && act.name == what, $"{what} kullanılıyor: {(act ? act.name : "yok")}");
            }

            // Ekranlar.
            ui.CraftPage(CraftPlace.Works);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("f1_ocak");
            foreach (var p in s.Stock.Take(5).ToArray()) s.Load(p.recipe, p.grade, 3);
            Check(s.CarryCount == 12, $"çantada {s.CarryCount}");
            ui.StashPage(null);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("f2_zula");
            s.SetForeman(1);
            ui.ForemanPage();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("f3_usta");
            ui.CloseCareerPage();
            yield return Stand(At(CraftPlace.Sweet, -3.2f, 1.75f, 4), At(CraftPlace.Sweet, -2, 1.9f, -4), .8f);
            yield return Shot("g1_gozler");
            Check(CareerTrips.Current && CareerTrips.Current.isActiveAndEnabled, "hâller evden uzakta da çalışıyor");
            ui.PouchHold(1);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("g2_secili");
            Check(ui.InHand != null, "gözden mal seçildi");
            Check(ui.PouchState.StartsWith("açık"), $"gözler ekranda: {ui.PouchState}");
            int had = s.StockCount;
            yield return null;
            s.Data.money = 60000;
            s.Morning(true);
            Check(s.ForemanMade == 48 && s.StockCount == had + 48, $"usta sabah {s.ForemanMade} paket pişirdi");
            s.Data.minute = 23 * 60;
            Fed();
            yield return Stand(At(CraftPlace.Sweet, 0, 1.75f, 9), At(CraftPlace.Sweet, -1, 2.6f, -4), 1.2f);
            yield return Shot("h1_gece");
        }
    }
}
