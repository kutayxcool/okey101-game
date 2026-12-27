using System.Collections;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Sokak kavgası: Zeliha'nın kasası, hamleler ve aletler yakından, yaya, korkak yaya, müşteri, memur ve pusu (-okeyCareerPart sehir:30).
    internal static partial class CareerShots
    {
        // Karşıdakine dönük durur; dik ise bakış yüzüne değil gövdesinedir.
        internal static void Face(Transform body, float up = 1.35f)
        {
            var d = HouseMode.Root.InverseTransformDirection(body.position + Vector3.up * up - HouseMode.Eye.transform.position);
            HouseMode.Walker.TeleportView(HouseMode.Walker.transform.localPosition + Vector3.up * 1.62f, new Vector3(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0));
        }

        // Hamlenin tam şu anında oyunu durdurup çeker.
        static IEnumerator Freeze(Fighter f, float at, string name, bool still = true)
        {
            for (float t = 0; t < 1.5f && !(f.Now != null && f.Elapsed >= at); t += Time.deltaTime) yield return null;
            if (still) Time.timeScale = 0;
            yield return Shot(name);
            Time.timeScale = 1;
            yield return new WaitForSeconds(.9f);
        }

        internal static IEnumerator Woke()
        {
            yield return new WaitForSeconds(2.5f);
            for (float t = 0; Runner.Busy && t < 20; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSeconds(.6f);
        }

        // Yakındaki bir yayanın önüne geçer.
        internal static IEnumerator Passer(System.Func<FightMark, bool> want)
        {
            found = null;
            for (float t = 0; found == null && t < 40; t += .5f)
            {
                foreach (var f in CityCrowd.Current.Folks)
                    if (f.Frame.GetComponent<FightMark>() is { } m && m && !FightMark.Holds(f) && want(m) && m.Can() && (f.Frame.position - HouseMode.Eye.transform.position).magnitude < 40) { found = m; break; }
                if (found == null) yield return new WaitForSeconds(.5f);
            }
            if (found == null) yield break;
            var body = found.F.Frame;
            var at = HouseMode.Root.InverseTransformPoint(body.position + body.forward * 1.7f);
            yield return Stand(at + Vector3.up * 1.68f, HouseMode.Root.InverseTransformPoint(body.position) + Vector3.up * 1.4f, .1f);
        }
        internal static FightMark found;

        internal static IEnumerator Dare()
        {
            var ring = CityFight.Current;
            Face(found.F.Frame, 1.2f);
            yield return null;
            ring.Daring = true;
            for (float t = 0; !CityFight.On && t < 3; t += Time.deltaTime) { Face(found.F.Frame, 1.2f); yield return null; }
            ring.Daring = null;
            Check(CityFight.On, $"F ile sataşıldı: {found.Name}");
        }

        static IEnumerator FightTour()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            var ring = CityFight.Current;
            CityWatch.Current.Send = false;
            CityCrowd.Current.Send = false;
            s.Data.money = 20000;
            s.Data.minute = 14 * 60;
            Fed();

            // Kasa: sergi, sayfa, alışveriş.
            yield return Stand(CityDepots.There(6.1f, 1.68f, 2.7f), CityDepots.There(5.6f, .95f, 4.7f), 1.6f);
            yield return Shot("a1_kasa");
            var act = HouseInteraction.Instance.Aimed();
            Check(act && act.CurrentPrompt.Contains("kasa"), "kasaya bakılıyor: " + (act ? act.CurrentPrompt : "yok"));
            if (act) act.Use();
            yield return new WaitForSecondsRealtime(.4f);
            for (int g = 1; g < StreetFight.Gears.Length; g++) for (int i = 0; i < 2; i++) s.BuyGear((FightGear)g);
            ui.GearPage();
            yield return Shot("a2_sayfa");
            ui.CloseCareerPage();
            Check(s.GearLeft(FightGear.Bat) == 1 && s.GearLeft(FightGear.Slingshot) == 16, "aletler alındı");

            // Hamleler yakından: karşıdaki kıpırdamadan durur.
            yield return Stand(new Vector3(RichCity.Home + 4.95f, Apartman.StreetY + 1.68f, -30), new Vector3(RichCity.Home + 4.95f, Apartman.StreetY + 1.5f, -10), 2);
            yield return Passer(m => m.Kind == FoeKind.Passer && !m.Timid);
            Check(found, "yaya bulundu");
            if (!found) yield break;
            yield return Shot("b0_satas");
            yield return Dare();
            if (!CityFight.On) yield break;
            var (me, foe) = (ring.Now.All[0], ring.Now.All[1]);
            var brain = foe.Brain;
            foe.Brain = null;
            var body = ring.Foe.Body.Frame;
            IEnumerator Near(float gap)
            {
                var d = HouseMode.Walker.transform.position - body.position;
                d.y = 0;
                var at = HouseMode.Root.InverseTransformPoint(body.position + d.normalized * gap);
                yield return Stand(at + Vector3.up * 1.62f, HouseMode.Root.InverseTransformPoint(body.position) + Vector3.up * 1.35f, .35f);
            }
            yield return Near(1.35f);
            ring.Force = (false, false, false);
            yield return new WaitForSeconds(.3f);
            yield return Shot("b1_durus");
            ring.Now.Press(0);
            ring.Force = (true, false, false);
            yield return null;
            ring.Force = (false, false, false);
            yield return Freeze(me, .15f, "b2_yumruk");
            Check(foe.Health == 90, $"yumruk değdi: {foe.Health}");
            yield return Near(1.35f);
            ring.Force = (true, false, false);
            yield return new WaitForSeconds(.8f);
            yield return Shot("b3_dolu");
            ring.Force = (false, false, false);
            yield return Freeze(me, .33f, "b4_guclu");
            yield return Near(1.6f);
            ring.Force = (false, false, true);
            yield return null;
            ring.Force = (false, false, false);
            yield return Freeze(me, .26f, "b5_tekme");
            yield return Near(1.3f);
            ring.Force = (false, true, false);
            yield return new WaitForSeconds(.3f);
            yield return Shot("b6_gard");
            // Karşıdakinin hamleleri; gardımız açıkken.
            foreach (var (move, name) in new[] { (FightMove.Jab, "c1_onun_yumrugu"), (FightMove.Heavy, "c2_onun_guclusu"), (FightMove.Kick, "c3_onun_tekmesi") })
            {
                yield return Near(1.5f);
                ring.Force = (false, true, false);
                yield return new WaitForSeconds(.7f);
                if (move == FightMove.Kick) ring.Now.Kick(1);
                else { ring.Now.Press(1); yield return new WaitForSeconds(move == FightMove.Heavy ? .5f : .02f); ring.Now.Release(1); }
                yield return Freeze(foe, StreetFight.Moves[(int)move].Prep * .5f, name + "_gerildi", false);
                if (move == FightMove.Kick) ring.Now.Kick(1);
                else { ring.Now.Press(1); yield return new WaitForSeconds(move == FightMove.Heavy ? .5f : .02f); ring.Now.Release(1); }
                yield return Freeze(foe, StreetFight.Moves[(int)move].Prep + .01f, name + "_vurdu");
            }
            // Aletler: önce bizde, sonra onda.
            foreach (var gear in new[] { FightGear.Bat, FightGear.Slingshot, FightGear.Tomato, FightGear.Egg, FightGear.Slipper })
            {
                yield return Near(gear == FightGear.Bat ? 1.8f : 3.2f);
                ring.Force = (false, false, false);
                yield return new WaitForSeconds(.5f);
                ring.Take(gear);
                yield return new WaitForSeconds(.35f);
                yield return Shot($"d{(int)gear}_{gear}_elde");
                var move = gear == FightGear.Bat ? FightMove.Swing : FightMove.Throw;
                ring.Force = (true, false, false);
                yield return null;
                ring.Force = (false, false, false);
                yield return Freeze(me, StreetFight.Moves[(int)move].Prep * .6f, $"d{(int)gear}_{gear}_gerildi");
                yield return Shot($"d{(int)gear}_{gear}_sonra");
                if (foe.Health < 45) break;
            }
            ring.Force = (false, false, false);
            Debug.Log($"OKEY kavga ortası can {me.Health} / {foe.Health}, alet {me.Gear}");
            if (CityFight.On)
            {
                foreach (var gear in new[] { FightGear.Bat, FightGear.Tomato })
                {
                    yield return Near(gear == FightGear.Bat ? 2.1f : 3.4f);
                    ring.Now.Pick(1, gear);
                    yield return new WaitForSeconds(.4f);
                    yield return Shot($"e_{gear}_onda");
                    ring.Now.Press(1);
                    yield return Freeze(foe, StreetFight.Moves[gear == FightGear.Bat ? 3 : 4].Prep + .02f, $"e_{gear}_onda_vurdu");
                    yield return Shot($"e_{gear}_onda_sonra");
                }
                foe.Brain = brain;
                yield return Brawl(true, "f");
            }
            Time.timeScale = 1;
            yield return new WaitForSeconds(1.2f);
            if (body) Face(body, .4f);
            yield return Shot("f4_yerde");
            Check(ring.Settling, "bayılan yerde yatıyor");
            yield return new WaitForSeconds(7.2f);
            if (body) yield return Stand(HouseMode.Root.InverseTransformPoint(body.position + body.right * 2.4f) + Vector3.up * 1.62f, HouseMode.Root.InverseTransformPoint(body.position) + Vector3.up * .8f, .1f);
            yield return Shot("f5_kalkiyor");
            for (float t = 0; ring.Settling && t < 15; t += Time.deltaTime) yield return null;
            Check(!ring.Settling, "yoluna döndü");

            // Korkak yaya kaçar.
            yield return Passer(m => m.Kind == FoeKind.Passer && m.Timid);
            if (found)
            {
                yield return Dare();
                yield return Brawl(true, null);
                yield return new WaitForSeconds(.5f);
                if (found) Face(found.F.Frame, 1);
                yield return Shot("g1_kaciyor");
                for (float t = 0; ring.Settling && t < 18; t += Time.deltaTime) yield return null;
                Check(!ring.Settling, "korkak kaçtı");
            }

            // Tanıdık müşteri darılır.
            s.Data.buyers.met |= 1;
            for (float t = 0; t < 1; t += Time.deltaTime) yield return null;
            var who = Object.FindObjectsByType<FightMark>(FindObjectsSortMode.None);
            FightMark buyer = null;
            foreach (var m in who) if (m.Kind == FoeKind.Buyer && (buyer == null || (m.transform.position - HouseMode.Eye.transform.position).sqrMagnitude < (buyer.transform.position - HouseMode.Eye.transform.position).sqrMagnitude)) buyer = m;
            Check(buyer, "yakında müşteri var");
            if (buyer)
            {
                found = buyer;
                var bodyAt = HouseMode.Root.InverseTransformPoint(buyer.transform.position);
                yield return Stand(HouseMode.Root.InverseTransformPoint(buyer.transform.position + buyer.transform.forward * 1.6f) + Vector3.up * 1.68f, bodyAt + Vector3.up * 1.3f, .4f);
                int warm = s.Regard(buyer.Who);
                yield return Dare();
                yield return Brawl(true, null);
                yield return new WaitForSeconds(1);
                if (buyer) Face(buyer.F.Frame, .4f);
                yield return Shot("h1_musteri");
                Debug.Log($"OKEY müşteri hatırı {warm} → {s.Regard(buyer.Who)}");
                for (float t = 0; ring.Settling && t < 25; t += Time.deltaTime) yield return null;
                Check(buyer && (HouseMode.Root.InverseTransformPoint(buyer.transform.position) - bodyAt).magnitude < .4f, "müşteri yerine döndü");
            }

            // Memur: vurunca iki yıldız, yenilince nezarethane.
            s.Data.craft.bag.Clear();
            CityCrowd.Current.Send = true;
            for (float t = 0; CityCrowd.Current.OfficerAt == null && t < 14; t += Time.deltaTime) yield return null;
            CityCrowd.Current.Send = false;
            yield return Passer(m => m.Kind == FoeKind.Officer);
            Check(found, "memur bulundu");
            if (found)
            {
                yield return Dare();
                ring.Force = (true, false, false);
                yield return null;
                ring.Force = (false, false, false);
                yield return new WaitForSeconds(.5f);
                yield return Shot("i1_memur");
                Check(s.Wanted >= 2, $"memura vurunca kademe {s.Wanted}");
                yield return Brawl(false, "i2");
                yield return new WaitForSeconds(.7f);
                yield return Shot("i3_dustun");
                yield return Woke();
                yield return Shot("i4_kogus");
                Check(s.Place == CareerPlace.Cell && s.Wanted == 0, $"nezarethane: {s.Place}, kademe {s.Wanted}");
                Runner.Bail();
                yield return Woke();
                Check(s.Place != CareerPlace.Cell, $"kefaletle çıkıldı: {s.Place}");
            }

        }

        // Pusu: yürürken arkadan gelir. Önce yenilir, sonra yeneriz.
        static IEnumerator AmbushTour()
        {
            var s = CareerMode.State;
            var ring = CityFight.Current;
            CityWatch.Current.Send = false;
            CityCrowd.Current.Send = false;
            s.Data.money = 20000;
            for (int round = 0; round < 2; round++)
            {
                Fed();
                s.Data.minute = 15 * 60;
                s.Data.craft.bag.Clear();
                yield return Stand(new Vector3(RichCity.Home + 4.95f, Apartman.StreetY + 1.68f, -52), new Vector3(RichCity.Home + 4.95f, Apartman.StreetY + 1.5f, -20), 1.5f);
                yield return WalkAt(new Vector3(RichCity.Home + 4.95f, 0, -24), 16);
                ring.Trap = true;
                for (float t = 0; ring.Thug == null && t < 6; t += Time.deltaTime) yield return null;
                Check(ring.Thug != null, $"pusu kuruldu: {ring.Track}");
                if (ring.Thug == null) break;
                yield return new WaitForSeconds(2);
                if (ring.Thug != null) Face(ring.Thug.Frame, 1.2f);
                yield return Shot($"j{round}_geliyor");
                for (float t = 0; !CityFight.On && t < 14; t += Time.deltaTime) yield return null;
                Check(CityFight.On, "yetişti");
                if (!CityFight.On) break;
                long money = s.Money;
                if (round == 1)
                {
                    ring.Force = (false, true, false);
                    yield return new WaitForSeconds(.6f);
                    ring.Now.Pick(1, FightGear.Slipper);
                    yield return new WaitForSeconds(.25f);
                    yield return Shot("j1_terlik");
                    ring.Force = null;
                }
                yield return Brawl(round == 1, $"j{round}");
                yield return new WaitForSeconds(1.2f);
                if (round == 0)
                {
                    yield return Shot("j0_dustun");
                    yield return Woke();
                    yield return Shot("j0_hastane");
                    Check(money - s.Money >= CareerState.BeatenBill, $"hastane parası: {money - s.Money}");
                    continue;
                }
                var down = ring.Down;
                if (down != null)
                {
                    yield return Stand(HouseMode.Root.InverseTransformPoint(down.position + Vector3.left * 1.3f) + Vector3.up * 1.6f, HouseMode.Root.InverseTransformPoint(down.position), .4f);
                    yield return Shot("j1_cep");
                    var pocket = HouseInteraction.Instance.Aimed();
                    Check(pocket && pocket.CurrentPrompt.Contains("Cep"), "cebe bakılıyor: " + (pocket ? pocket.CurrentPrompt : "yok"));
                    if (pocket) pocket.Use();
                    yield return new WaitForSeconds(.3f);
                    Check(s.Money > money, $"cepten {s.Money - money}");
                }
                for (float t = 0; ring.Settling && t < 32; t += Time.deltaTime) yield return null;
                Check(!ring.Settling, "adam gitti");
            }
        }
    }
}
