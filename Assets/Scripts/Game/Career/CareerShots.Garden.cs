using System.Collections;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // El işlerini turda kendi eliyle yapan çalışma: her işin doğru hareketi.
    internal sealed partial class GrowPlay
    {
        float selfTime;
        int selfStep;
        bool selfDown;

        /// <summary>Turun eli: işi elle, düzgün hareketle bitirir.</summary>
        internal static (Vector3 to, bool left, bool right) Steady(GrowPlay g) => g.Steady();

        (Vector3 to, bool left, bool right) Steady()
        {
            if (blend < 1) { selfTime = 0; return (V(0, height), false, false); }
            selfTime += dt;
            switch (act)
            {
                case Act.Fill: return (V(.08f, height, Mathf.Lerp(.12f, -.26f, selfTime / .8f)), selfTime > .1f, false);
                case Act.Sow:
                    if (count < 3)
                    {
                        var hole = Quaternion.Euler(0, count * 120, 0) * V(0, 0, .07f) + V(0, height);
                        selfDown = Flat(cursor - hole).magnitude < .01f && !selfDown;
                        return (hole, selfDown, false);
                    }
                    return (V(.11f * Mathf.Sin(selfTime * 4), height), drop > 1.2f, false);
                case Act.Pour: return (V(0, height), Meter < (Zone.from + Zone.to) / 2 + .03f, false);
                case Act.Clip:
                    int i = System.Array.IndexOf(pot.Picked, 0);
                    if (i < 0) return (V(0, height), false, false);
                    var stem = stage.InverseTransformPoint(plant.Parts[i].position);
                    selfDown = selfTime - selfStep * .16f > .16f;
                    if (selfDown) selfStep++;
                    return (stem, selfDown, false);
                case Act.Stir: return (Quaternion.Euler(0, selfTime * 360, 0) * V(0, 0, .095f) + V(0, height), true, false);
                case Act.Weigh: return (V(0, height), !bench.Perfect && bench.Grams < bench.Target, false);
                case Act.Seal:
                    if (Jar) return (Quaternion.Euler(0, selfTime * 300, 0) * V(0, 0, .05f) + V(0, height), true, false);
                    if (Carton && Meter < .35f) return (V(0, height), true, false);
                    float start = Carton ? .35f : 0, edge = -.07f + .14f * (Meter - start) / (1 - start);
                    selfDown = grabbed || Mathf.Abs(Flat(cursor).x - edge) < .012f && !selfDown;
                    return (V(grabbed ? edge + .03f : edge, height), selfDown, false);
                default:
                    var home = slot + V(0, 0, height);
                    if (!grabbed) { selfDown = Vector3.Distance(cursor, home) < .02f && !selfDown; return (home, selfDown, false); }
                    return (V(0, .081f, height), alignment < 1.66f, false);
            }
        }
    }

    // Saksılar: pencere, elle ekim, sulama, hasat, arka odanın tezgâhları, sayfalar, paketleme, yeni hâller, öbür evler.
    internal static partial class CareerShots
    {
        static IEnumerator GardenTour()
        {
            var s = CareerMode.State;
            var data = s.Data;
            var ui = Bootstrap.Current.UI;
            const float X = BackRoom.X;
            data.minute = 11 * 60;
            data.money = 200000;
            Fed();
            Runner.MoneyChanged();
            GrowPlay.Self = GrowPlay.Steady;

            // Evin penceresi: herkesin ilk saksısı.
            Vector3 pot = H(-3.14f, .62f, -4.12f), front = H(-3.10f, 1.62f, -2.85f);
            yield return View("a0_pencere", H(-1.2f, 1.66f, -1.6f), pot);
            yield return Stand(front, pot, .8f);
            var it = HouseInteraction.Instance.Aimed();
            Check(it && it.CurrentPrompt == "Tohum ek", $"pencere saksısı: {(it ? it.name + " " + it.CurrentPrompt : "yok")}");
            yield return Shot("a1_bos_saksi");
            if (it) it.Use(); else ui.SeedPage(0);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("a2_tohum_dolabi");

            // Toprak, tohum, su: elle, art arda.
            GrowCorner.Sow(0, Plant.Tea);
            foreach (var act in new[] { GrowPlay.Act.Fill, GrowPlay.Act.Sow, GrowPlay.Act.Pour }) yield return ByHand(act, "b");
            var p = s.PotNow(0);
            Check(p.PlantId == (int)Plant.Tea && p.Watered && p.Skipped == 0 && s.Seeds(Plant.Tea) == 1, $"çay elle ekildi, nem {p.Moisture:F0}");
            yield return Shot("b9_ekildi");
            data.minute += 420;
            yield return Aged("c0_fide", front, pot);
            it = HouseInteraction.Instance.Aimed();
            Check(it && it.CurrentPrompt.StartsWith("Çay  ·  %"), "büyürken yazı: " + (it ? it.CurrentPrompt : "yok"));
            if (it) it.Use();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("c1_saksi_sayfasi");
            ui.CloseCareerPage();
            Garden(0).Moisture = 12;
            yield return Aged("c2_susamis", front, pot);
            it = HouseInteraction.Instance.Aimed();
            Check(it && it.CurrentPrompt.Contains("susamış"), "susayınca yazı: " + (it ? it.CurrentPrompt : "yok"));
            if (it) it.Use();
            yield return ByHand(GrowPlay.Act.Pour, "c3");
            Garden(0).Growth = 1;
            Garden(0).Elapsed = Garden(0).Balanced = 1440;
            yield return Aged("d0_olgun", front, pot);
            int had = s.Leaves(Brew.Tea);
            it = HouseInteraction.Instance.Aimed();
            Check(it && it.CurrentPrompt.Contains("olgun"), "olunca yazı: " + (it ? it.CurrentPrompt : "yok"));
            if (it) it.Use();
            yield return ByHand(GrowPlay.Act.Clip, "d1");
            Check(s.Leaves(Brew.Tea) == had + 2 && s.LeafGood(Brew.Tea) > 0, $"iki partilik çay toplandı, kalite {s.LeafGood(Brew.Tea)}");
            yield return Shot("d9_toplandi");

            // Arka oda: on saksı, on bir bitki.
            data.day++;
            data.minute = 11 * 60;
            data.fame = 70;
            while (s.FreeSpot >= 0 && s.BuyPot(out _)) { }
            Check(s.PotCount == CareerState.PotSpots, "bütün yerler doldu");
            for (int i = 0; i < CareerState.PotSpots; i++) Ripe(i, (Plant)i, i % 4 == 3 ? .55f : 1, i % 3 == 0 ? GrowGear.Clay : i % 3 == 1 ? GrowGear.Large : GrowGear.Self, i == 5 ? GrowGear.Lamp : i == 7 ? GrowGear.Drip : (GrowGear?)null);
            GrowCorner.Fresh();
            yield return new WaitForSeconds(.9f);
            yield return View("e0_arka_oda", H(X + .7f, 1.66f, 1.4f), H(X + 6, .9f, -3));
            foreach (int b in new[] { 0, 1, 2 })
            {
                var bench = Place(1 + b * 3 + 1);
                Check(bench, $"tezgâh {b}");
                if (!bench) continue;
                var at = HouseMode.Root.InverseTransformPoint(bench.position);
                var ahead = HouseMode.Root.InverseTransformDirection(bench.forward);
                yield return View($"e{b + 1}_tezgah", at + ahead * 1.25f + Vector3.up * .50f, at + Vector3.up * .28f);
            }
            Ripe(0, Plant.Tobacco, 1, GrowGear.Clay, null);
            GrowCorner.Fresh();
            yield return Aged("e4_tutun", front, pot);

            // Sayfalar.
            s.SetHand(GardenHand.Gardener, true);
            s.BuyWraps(Pack.Jar, 5);
            s.BuyWraps(Pack.Box, 5);
            for (int i = CareerState.FirstGrown; i < CareerState.Extras.Length; i++) data.craft.shelf[i] = 2;
            data.craft.leaf[(int)Brew.Tobacco] = 2;
            s.BuyLeaves(Brew.Tea, 4);
            s.BuyExtra(0, 4);
            int id = s.Cook(Brew.Tea, new[] { 0 }, .8f, out _);
            s.Cook(Brew.Tea, new[] { 0 }, .8f, out _);
            s.Cook(Brew.Tea, new[] { 0 }, .8f, out _);
            s.NameRecipe(id, "Boğaz Esintisi");
            ui.GardenPage(null);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("f0_defter");
            ui.PackingPage(null);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("f1_paketleme");
            ui.SeedPage(-1);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("f2_dolap");
            ui.CloseCareerPage();

            // Paketleme: kavanoz mutfakta ocak başında, kutu arka odanın tezgâhında.
            foreach (var pack in new[] { Pack.Jar, Pack.Box })
            {
                if (pack == Pack.Jar) yield return Stand(H(4.55f, 1.62f, -3.2f), H(5.56f, .98f, -3.34f), .8f);
                else
                {
                    var table = HouseMode.Root.Find("Arka oda").GetComponentsInChildren<HouseInteractable>();
                    HouseInteractable bench = null;
                    foreach (var h in table) if (h.name == "Paketle") bench = h;
                    Check(bench, "paketleme tezgâhı");
                    if (!bench) continue;
                    var at = HouseMode.Root.InverseTransformPoint(bench.transform.position);
                    yield return Stand(at + H(0, .6f, 0) + HouseMode.Root.InverseTransformDirection(bench.transform.forward) * 1.0f, at, .8f);
                }
                it = HouseInteraction.Instance.Aimed();
                Debug.Log("OKEY bahçe paketleme önünde: " + (it ? it.name : "yok"));
                if (it) it.Use();
                yield return new WaitForSecondsRealtime(.4f);
                yield return Shot($"g{(int)pack}_sayfa");
                var stock = s.Stock[0];
                bool done = false, quit = false, sloppy = false;
                HandWork.Pack(pack, s.RecipeBook[id].name, 0xb5651d, bad => (done, sloppy) = (true, bad), () => quit = true);
                foreach (var act in new[] { GrowPlay.Act.Weigh, GrowPlay.Act.Seal, GrowPlay.Act.Label }) yield return ByHand(act, $"g{(int)pack}");
                yield return new WaitForSecondsRealtime(.3f);
                Check(done && !sloppy && !quit, $"{pack} elle hazırlandı");
                Check(s.Wrap(id, s.Stock[0].grade, pack, false, out string no) >= 0, "kaba girdi " + no);
            }
            bool mixed = false;
            float score = 0;
            yield return Stand(H(4.55f, 1.62f, -3.2f), H(5.56f, .98f, -3.34f), .5f);
            HandWork.Stir(0x9a6a2a, x => (mixed, score) = (true, x), () => { });
            yield return ByHand(GrowPlay.Act.Stir, "h");
            Check(mixed && score > .7f, $"tütün karıştırıldı, puan {score:F2}");

            // Yeni üç hâl sokakta.
            var craft = data.craft;
            foreach (var t in new[] { Trip.Snore, Trip.Tickle, Trip.Gossip })
            {
                (craft.trips, craft.tripDay, craft.tripEnd) = (1 << (int)t, data.day, data.minute + 25);
                yield return Stand(new Vector3(RichCity.Home - 4.4f, Apartman.StreetY + 1.75f, -58), new Vector3(RichCity.Home - 4.0f, Apartman.StreetY + 1.75f, -88), .2f);
                CareerTrips.Current.Snap();
                yield return new WaitForSeconds(1.4f);
                yield return Shot("i_" + t);
                yield return new WaitForSeconds(2.2f);
                yield return Shot("i_" + t + "_2");
            }
            craft.trips = 0;
            yield return new WaitForSeconds(1.5f);

            // Öbür evlerin pencere saksısı aynı saksıdır.
            foreach (var (kind, at) in new[] { (HomeKind.Small, H(1.85f, .72f, -5.24f)), (HomeKind.Garden, H(2.5f, .72f, -6.42f)), (HomeKind.Villa, H(4.9f, .72f, -10.66f)) })
            {
                yield return Stand(CityHomes.There(kind, at.x - .3f, 1.86f, at.z - 1.7f), CityHomes.There(kind, at.x, at.y + .15f, at.z), 1);
                it = HouseInteraction.Instance.Aimed();
                Check(it && it.name == "Saksı işi", $"{kind} penceresi: {(it ? it.name : "yok")}");
                yield return Shot("j_" + kind);
            }
            GrowPlay.Self = null;
        }

        static PotData Garden(int spot) => CareerMode.State.Data.craft.garden.pots.Find(p => p.Spot == spot);

        static void Ripe(int spot, Plant plant, float growth, GrowGear pot, GrowGear? extra)
        {
            var g = Garden(spot);
            var a = Growing.Plants[(int)plant];
            (g.Filled, g.Watered, g.PlantId, g.Last, g.Health, g.Growth) = (true, true, (int)plant, (int)plant, 1, growth);
            g.PlantedAt = g.Minute = CareerMode.State.Data.day * 1440 + (int)CareerMode.State.Data.minute;
            g.Moisture = (a.Low + a.High) / 2f;
            g.Tools = 1 << (int)pot | (extra is { } e ? 1 << (int)e : 0);
            g.Elapsed = g.Balanced = (int)(Growing.Length(g) * growth);
            g.Picked = new int[a.Parts];
        }

        static Transform Place(int spot)
        {
            int n = 1;
            foreach (var h in HouseMode.Root.Find("Arka oda").GetComponentsInChildren<HouseInteractable>())
                if (h.name == "Saksı işi" && n++ == spot) return h.transform;
            return null;
        }

        static IEnumerator Aged(string name, Vector3 from, Vector3 to)
        {
            GrowCorner.Fresh();
            yield return Stand(from, to, 1);
            yield return Shot(name);
        }

        // Bir el işi başından sonuna: ortasında ve sonunda resim.
        static IEnumerator ByHand(GrowPlay.Act act, string mark)
        {
            for (float until = Time.realtimeSinceStartup + 3; (!GrowPlay.Current || GrowPlay.Current.Doing != act) && Time.realtimeSinceStartup < until;) yield return null;
            var g = GrowPlay.Current;
            Check(g && g.Doing == act, $"{act} açıldı");
            if (!g || g.Doing != act) yield break;
            float from = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(.45f);
            for (; g && g.Meter < .45f && Time.realtimeSinceStartup - from < 14;) yield return null;
            yield return Shot($"{mark}_{act}_yarida");
            for (; g && GrowPlay.Current == g && Time.realtimeSinceStartup - from < 30;)
            {
                if (g.Meter > .97f && act != GrowPlay.Act.Label) { yield return Shot($"{mark}_{act}_sonda"); while (g && GrowPlay.Current == g && Time.realtimeSinceStartup - from < 30) yield return null; }
                else yield return null;
            }
            bool stuck = g && GrowPlay.Current == g;
            Check(!stuck, $"{act} {Time.realtimeSinceStartup - from:F1} saniyede bitti{(stuck ? $", gösterge {g.Meter:F2}, söz {g.Word}" : "")}");
            if (stuck) { g.Cancel(); yield return new WaitForSecondsRealtime(.8f); }
        }
    }
}
