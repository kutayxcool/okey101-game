using System.Linq;
using System.Collections;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Üretim: ocak başı, dört mini oyun, raf, toptancı ve on sekiz etkinin görüntüsü (-okeyCareerPart sehir:20).
    internal static partial class CareerShots
    {
        static IEnumerator CraftTour()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            s.Data.money = 200000;
            s.Data.fame = 60;
            s.Data.minute = 14 * 60;
            Fed();
            // Evin mutfağı: boş ve dolu tezgâh.
            Vector3 stove = new(5.56f, .98f, -3.34f), front = new(4.55f, 1.62f, -3.2f);
            yield return Stand(front, stove, .8f);
            var act = HouseInteraction.Instance.Aimed();
            Check(act && act.name == "Üretim", $"ocak başına bakılıyor: {(act ? act.name : "yok")}");
            yield return Shot("u1_bos");
            for (int b = 0; b < CareerState.BrewNames.Length; b++) if (b != (int)Brew.Tobacco) Check(s.BuyLeaves((Brew)b, 6), "ana malzeme alındı"); // tütün yalnız saksıda
            for (int i = 0; i < CareerState.FirstGrown; i++) Check(s.BuyExtra(i, 3), CareerState.Extras[i].Name + " alındı");
            yield return new WaitForSeconds(.9f);
            yield return Shot("u2_dolu");
            if (act) act.Use(); else ui.CraftPage();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("u3_ocak");

            // Dört mini oyun, tuşun yerine hedefi izleyen el.
            foreach (var (brew, mix) in new[] { (Brew.Tea, new[] { 0, 1, 16 }), (Brew.Coffee, new[] { 4, 8, 15 }), (Brew.Lokum, new[] { 6, 7, 10, 13, 17 }), (Brew.Candy, new[] { 5, 2 }) })
            {
                ui.CraftSet(brew, mix);
                yield return new WaitForSecondsRealtime(.3f);
                yield return Shot($"v{(int)brew}_kap");
                ui.CraftGamePage();
                yield return null;
                var game = Object.FindAnyObjectByType<CraftGame>();
                float from = Time.realtimeSinceStartup;
                bool shot = false;
                while (game && !game.Finished && Time.realtimeSinceStartup < from + 40)
                {
                    game.Press = brew switch { Brew.Tea => game.TooCold, Brew.Coffee => game.RoastNow > .70f, Brew.Lokum => game.LadleOff > -3, _ => game.CutOff > -3 };
                    if (!shot && Time.realtimeSinceStartup > from + 4) { shot = true; yield return Shot($"v{(int)brew}_oyun"); }
                    yield return null;
                }
                Check(game && game.Finished, "mini oyun bitti " + brew);
                yield return new WaitForSecondsRealtime(1.6f);
                yield return Shot($"v{(int)brew}_sonuc");
                int grade = s.Stock.Count > 0 ? s.Stock[^1].grade : -1;
                Check(s.Stock.Count == (int)brew + 1 && grade >= 2, $"{brew} partisi {(grade >= 0 ? CareerState.GradeNames[grade] : "yok")}");
            }
            ui.StashPage(ui.CraftPage);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("w1_raf");
            foreach (var p in s.Stock.ToArray()) s.Load(p.recipe, p.grade, 3);
            ui.StockPage(null, true);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("w2_toptan");
            ui.ExtrasPage(null);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("w3_aktar");
            ui.BagPage();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("w4_canta");
            ui.CloseCareerPage();
            yield return new WaitForSeconds(.9f);
            yield return Shot("u4_paketler");

            // On sekiz hâl: sokakta yürürken.
            Check(s.Taste(0, s.Stock[0].grade) >= 0 && s.TripsNow != 0, "paket denendi");
            var craft = s.Data.craft;
            float z = -58;
            for (int i = 0; i < CareerState.Trips.Length; i++)
            {
                (craft.trips, craft.tripDay, craft.tripEnd) = (1 << i, s.Data.day, s.Data.minute + 25);
                var t = (Trip)i;
                bool walk = t is Trip.Feather or Trip.Glitter or Trip.Bouncy or Trip.Giggle or Trip.Hiccup;
                yield return Stand(new Vector3(RichCity.Home - 4.4f, Apartman.StreetY + 1.75f, z), new Vector3(RichCity.Home - 4.0f, Apartman.StreetY + 1.75f, z - 30), .2f);
                CareerTrips.Current.Snap();
                if (t == Trip.Eagle)
                {
                    // Işıklar görünsün: en yakın şişeye bakılır.
                    int near = -1;
                    var me = HouseMode.Root.InverseTransformPoint(HouseMode.Eye.transform.position);
                    float Far(int k) => (CityBottles.Current.Seat(k) - me).magnitude;
                    for (int k = 0; k < CareerState.BottleSpots; k++) if (CityBottles.Current.Shown(k) && Far(k) > 5 && (near < 0 || Far(k) < Far(near))) near = k;
                    Check(near >= 0, "kartal gözü için yakında şişe var");
                    if (near >= 0) yield return Stand(me, CityBottles.Current.Seat(near) + Vector3.up * 1.2f, .2f);
                }
                if (walk) HouseMode.Walker.Drive = new Vector2(HouseMode.Walker.transform.position.x, HouseMode.Walker.transform.position.z - 6);
                yield return new WaitForSeconds(t is Trip.Bouncy ? .55f : t is Trip.Hiccup or Trip.Giggle or Trip.Meow ? .45f : 1.1f);
                yield return Shot($"h{i:00}_{t}");
                HouseMode.Walker.Drive = null;
                if (t == Trip.Tiny) Check(HouseWalker.Rise < -.9f, $"cüce boyu {HouseWalker.Rise:F2}");
                if (t == Trip.Giant) Check(HouseWalker.Rise > .4f, $"dev boyu {HouseWalker.Rise:F2}");
            }
            craft.trips = 0;
            yield return new WaitForSeconds(2);
            Check(Mathf.Abs(HouseWalker.Rise) < .01f && HouseWalker.Quick is > .99f and < 1.01f && HouseWalker.Drag > .99f, "hâl geçince her şey eskiye döndü");
            yield return Shot("h99_ayik");

            // Aktar ile lokumcu: konuşmadan sayfaya.
            foreach (var (name, eye, face) in new[] { ("Aktar Safiye", CityBazaar.There(-10.5f, 1.77f, 6.6f), CityBazaar.There(-10.5f, 1.4f, 8.6f)), ("Lokumcu Hamdi", CityBazaar.There(-10.5f, 1.77f, -6.6f), CityBazaar.There(-10.5f, 1.4f, -8.6f)) })
            {
                yield return Stand(eye, face, .6f);
                var who = HouseInteraction.Instance.Aimed();
                Check(who && who.name == name, name + " bakılıyor");
                if (who && who.name == name) who.Use();
                yield return new WaitForSecondsRealtime(2.6f);
                yield return Shot("x_" + name.Split(' ')[1].ToLowerInvariant());
                ui.CloseCareerPage();
            }
            // Öbür evlerin ocağı.
            foreach (var (kind, at) in new[] { (HomeKind.Small, new Vector3(.765f, 1.11f, -12.36f)), (HomeKind.Garden, new Vector3(.3f, 1.34f, -12.4f)), (HomeKind.Villa, new Vector3(-11.85f, 1.33f, -20.2f)) })
            {
                var off = kind == HomeKind.Villa ? new Vector3(1.5f, 0, 0) : new Vector3(0, 0, 1.25f);
                yield return Stand(CityHomes.There(kind, at.x + off.x, 1.86f, at.z + off.z), CityHomes.There(kind, at.x, at.y + .1f, at.z), 1);
                var it = HouseInteraction.Instance.Aimed();
                Check(it && it.name == "Üretim", $"{kind} ocağına bakılıyor: {(it ? it.name : "yok")}");
                yield return Shot("y_" + kind);
            }
        }
    }
}
