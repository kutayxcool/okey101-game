using System.Collections;
using System.Linq;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Semt adamları, nüfuz ve mekândaki el emeği vitrini (-okeyCareerPart sehir:23).
    internal static partial class CareerShots
    {
        static IEnumerator QuarterTour()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            s.Data.money = 300000;
            s.Data.fame = 100;
            s.Data.minute = 14 * 60 + 10;
            s.Data.phone.model = PhoneShop.Models.Length - 1;
            Fed();
            foreach (var (brew, mix) in new[] { (Brew.Tea, new[] { 0, 5 }), (Brew.Coffee, new[] { 4, 8, 15 }), (Brew.Lokum, new[] { 6, 7, 10, 13, 17 }), (Brew.Candy, new[] { 5, 2 }) })
            {
                s.BuyLeaves(brew);
                foreach (int m in mix) s.BuyExtra(m);
                s.Cook(brew, mix, .95f, out _);
            }
            Check(s.BuySite(CraftPlace.Sweet), "şekerci alındı");
            CraftPlaces.All[(int)CraftPlace.Sweet].Refresh();
            void Refill()
            {
                s.Data.craft.satchel = CareerState.Satchels.Length - 1;
                s.Data.craft.bag.Clear();
                for (int r = 0; r < 4; r++) s.Data.craft.bag.Add(new Packs { recipe = r, grade = 1 + r % 3, count = 11 });
            }
            Refill();
            IEnumerator At(int id)
            {
                var seat = CitySellers.Current.Seat(id);
                float a = CareerState.Sellers[id].Yaw * Mathf.Deg2Rad;
                Vector3 front = new(Mathf.Sin(a), 0, Mathf.Cos(a));
                // Tezgâhtar evin yerelinde sola döner; önü ayrıca hesaplanır.
                if (id == CareerState.Counter) front = (CraftPlaces.There(CraftPlace.Sweet, 0, 0, 1) - CraftPlaces.There(CraftPlace.Sweet, 0, 0, 0)).normalized;
                yield return Stand(seat + front * 2.1f + Vector3.up * 1.72f, seat + Vector3.up * 1.2f, .8f);
                float limit = Time.time + 4;
                while (CitySellers.Current.Shown(id) == null && Time.time < limit) yield return null;
                seat = CitySellers.Current.Seat(id);
                yield return Stand(seat + front * 1.9f + Vector3.up * 1.72f, seat + Vector3.up * 1.2f, .8f);
            }
            for (int i = 0; i < CareerState.Sellers.Length; i++)
            {
                var k = CareerState.Sellers[i];
                yield return At(i);
                var o = CitySellers.Current.Shown(i);
                Check(o != null, $"{k.Name} yerinde");
                if (o == null) continue;
                var seat = CitySellers.Current.Seat(i);
                Debug.Log($"OKEY satıcı {i} {k.Name}: zemin {seat.y - Apartman.StreetY:F2}, kayma {(i == CareerState.Counter ? 0 : new Vector2(seat.x - k.X, seat.z - k.Z).magnitude):F2}, yol {RichCity.NameAt(seat.x, seat.z)}");
                Check(seat.y - Apartman.StreetY > -.02f, $"{k.Name} zemine basıyor");
                var act = HouseInteraction.Instance.Aimed();
                Check(act && act.name == k.Name, $"{k.Name} konuşulabiliyor: {(act ? act.name : "yok")}");
                if (i == 0)
                {
                    yield return Shot("a0_bos");
                    ui.SellerTalk(0);
                    yield return new WaitForSecondsRealtime(2.6f);
                    yield return Shot("a1_nufuz_yok");
                    ui.CloseCareerPage();
                    Check(!s.CanHire(0), "nüfuz yetmeden tutulmaz");
                }
                s.Data.quarters.sway[(int)k.Area] = 24 + i * 14;
                if (i == 0)
                {
                    ui.SellerTalk(0);
                    yield return new WaitForSecondsRealtime(2.6f);
                    yield return Shot("a2_tut");
                    ui.CloseCareerPage();
                }
                if (i != CareerState.Counter) Check(s.Hire(i), $"{k.Name} tutuldu");
                Refill();
                foreach (var p in s.Carry.ToArray()) s.Supply(i, p.recipe, p.grade, 7);
                yield return new WaitForSeconds(1.2f);
                yield return Shot($"b{i}_{k.Name.Split(' ')[1].ToLowerInvariant()}");
            }
            // Üç saat sonra: satış ve hesap.
            s.Data.minute = 17 * 60 + 10;
            Fed();
            s.SellersRun();
            Check(s.Seller(0).owed > 0 && s.Seller(4).owed > s.Seller(0).owed, $"satış yürüdü: {s.Seller(0).owed} ve {s.Seller(4).owed}");
            yield return At(0);
            ui.SellerTalk(0);
            yield return new WaitForSecondsRealtime(2.6f);
            yield return Shot("c1_hesap");
            Refill();
            ui.SellerPage(0);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("c2_mal");
            ui.CloseCareerPage();
            long money = s.Money, owed = s.Seller(0).owed;
            Check(s.Collect(0) == owed && s.Money == money + owed, "hesap toplandı");
            Phone.Current.ShowBuyers(2);
            yield return new WaitForSecondsRealtime(.7f);
            yield return Shot("d1_semtler");
            Phone.Current.Close(true);
            // Semt senin: kutlama.
            s.Data.quarters.sway[0] = 74;
            s.Data.buyers.met |= 1;
            s.Offer(0, 0, 1, 1, 10, 0, out _);
            Check(s.Crowned(Quarter.Ev), "mahalle senin oldu");
            yield return new WaitForSecondsRealtime(2.6f);
            yield return Shot("d2_senin");

            // Mekânda vitrin.
            var v = BuyCafe((1 << 9) - 1, 0);
            var item = DecorPlan.Of(v.D).Place(DecorShop.Showcase, 0, -4.4f, 0, v.D.decor.items);
            Check(item != null, "vitrine yer bulundu");
            if (item == null) yield break;
            v.D.decor.items.Add(item);
            Furnish(v, 6, 0, 0);
            Crew(v);
            v.D.rating = 90;
            Runner.Venues.Rebuilt(v);
            s.Data.minute = 18 * 60;
            Fed();
            // Vitrinin önünde, içeride.
            float turn = item.yaw * Mathf.Deg2Rad;
            Vector3 ahead = new(Mathf.Sin(turn), 0, Mathf.Cos(turn));
            var own = OwnShop.Current;
            Vector3 Spot(Vector3 p) => HouseMode.Root.InverseTransformPoint(own.transform.TransformPoint(p));
            yield return Stand(M(0, 1.75f, 4), M(0, 1.6f, -4), 2.5f);
            own = OwnShop.Current;
            Check(own, "kahvehane kuruldu");
            if (!own) yield break;
            var at = new Vector3(item.x, 0, item.z);
            Check(v.Flip(out var why), "açıldı " + why);
            Refill();
            foreach (var p in s.Carry.ToArray()) v.FillCase(p.recipe, p.grade, 9);
            Check(v.CaseCount == Venue.CaseRoom, $"vitrinde {v.CaseCount} paket");
            yield return Stand(Spot(at + ahead * 1.7f + Vector3.up * 1.72f), Spot(at + Vector3.up * 1.0f), 1.6f);
            yield return Shot("e1_vitrin");
            var hand = HouseInteraction.Instance.Aimed();
            Check(hand && hand.name == "El emeği vitrini", $"vitrin kullanılıyor: {(hand ? hand.name : "yok")}");
            Refill();
            ui.CasePage(v);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("e2_vitrin_sayfa");
            ui.CloseCareerPage();
            float until = Time.time + 45;
            while (v.D.today.crafts == 0 && Time.time < until) { s.Data.minute += Time.deltaTime * 6; Fed(); yield return null; }
            Check(v.D.today.crafts > 0, $"vitrinden {v.D.today.crafts} paket satıldı, kasada {v.D.till}");
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("e3_satildi");
        }
    }
}
