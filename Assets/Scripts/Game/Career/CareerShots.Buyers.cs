using System.Collections;
using System.Linq;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Tanıdık müşteriler: otuz yer, tanışma, tattırma, pazarlık, sipariş, sohbet ve müşterinin üstündeki hâller (-okeyCareerPart sehir:21).
    internal static partial class CareerShots
    {
        static IEnumerator BuyerTour()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            s.Data.money = 5000;
            s.Data.fame = 80;
            s.Data.phone.model = PhoneShop.Models.Length - 1;
            Fed();
            // Raf: dört aileden mal.
            foreach (var (brew, mix) in new[] { (Brew.Tea, new[] { 0, 5 }), (Brew.Coffee, new[] { 4, 8, 15 }), (Brew.Lokum, new[] { 6, 7, 10, 13, 17 }), (Brew.Candy, new[] { 5, 2 }) })
            {
                s.BuyLeaves(brew);
                foreach (int m in mix) s.BuyExtra(m);
                s.Cook(brew, mix, .8f, out _);
            }
            s.Data.craft.satchel = CareerState.Satchels.Length - 1;
            foreach (var p in s.Stock.ToArray()) s.Load(p.recipe, p.grade, 99);
            Check(s.StockCount == 0 && s.CarryCount == 32, $"çantada {s.CarryCount} paket");

            // Otuz müşteri: yerinde mi, bakınca konuşuluyor mu?
            int far = 0;
            for (int i = 0; i < CareerState.BuyerCount; i++)
            {
                var b = CareerState.Buyers[i];
                float mid = b.From < b.To ? (b.From + b.To) / 2f : (b.From + (b.To + 24)) / 2f % 24;
                s.Data.minute = (mid < 6 ? mid + 24 : mid) * 60;
                Fed();
                float a = b.Yaw * Mathf.Deg2Rad;
                Vector3 out2 = new(Mathf.Sin(a), 0, Mathf.Cos(a)), spot = new(b.X, Apartman.StreetY + 1.75f, b.Z);
                float ground = CityHill.Over(new Vector3(b.X, Apartman.StreetY, b.Z)) ? CityHill.High(b.X, b.Z) : 0;
                yield return Stand(spot + out2 * 1.9f + Vector3.up * ground, spot + Vector3.up * (ground - .35f), .5f);
                float limit = Time.time + 3;
                while (CityBuyers.Current.Shown(i) == null && Time.time < limit) yield return null;
                var o = CityBuyers.Current.Shown(i);
                Check(o != null, $"{b.Name} sokakta (saat {s.Clock})");
                if (o == null) continue;
                var seat = CityBuyers.Current.Seat(i);
                float off = new Vector2(seat.x - b.X, seat.z - b.Z).magnitude;
                if (off > .9f) far++;
                Debug.Log($"OKEY müşteri {i} {b.Name}: kayma {off:F2} m, zemin {seat.y - Apartman.StreetY:F2}, yol {RichCity.NameAt(b.X, b.Z)}");
                Check(seat.y - Apartman.StreetY > -.02f, $"{b.Name} zemine basıyor");
                Check(off < 2.2f, $"{b.Name} yerinden {off:F1} m kaydı");
                // Oturduğu yere göre yeniden bakılır: konuşma mesafesi.
                yield return Stand(seat + out2 * 1.7f + Vector3.up * 1.72f, seat + Vector3.up * 1.35f, .5f);
                var act = HouseInteraction.Instance.Aimed();
                Check(act && act.name == b.Name, $"{b.Name} konuşulabiliyor: {(act ? act.name : "yok")}");
                yield return Shot($"a{i:00}_{b.Name.Split(' ')[1].ToLowerInvariant()}");
            }
            Debug.Log($"OKEY müşteri: {far} kişi bir metreden çok kaydı");

            // Tanışma ve tattırma.
            s.Data.minute = 12 * 60;
            Fed();
            var one = CareerState.Buyers[0];
            var home = CityBuyers.Current.Seat(0);
            float yaw = one.Yaw * Mathf.Deg2Rad;
            Vector3 front = home + new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * 2.2f + Vector3.up * 1.72f, face = home + Vector3.up * 1.2f;
            yield return Stand(front, face, 1.2f);
            HouseInteraction.Instance.Aimed()?.Use();
            yield return new WaitForSecondsRealtime(2.6f);
            yield return Shot("b1_tanis");
            ui.SamplePage(0);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("b2_tattir");
            ui.CloseCareerPage();
            var tea = s.Carry.First(p => s.RecipeBook[p.recipe].brew == (int)Brew.Tea);
            Check(s.GiveSample(0, tea.recipe, tea.grade, 0) == 1 && s.Knows(0), "ilk müşteri oldu");
            ui.BuyerTalk(0);
            yield return new WaitForSecondsRealtime(2.2f);
            yield return Shot("b3_tanidik");
            ui.DealPage(0);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("b4_pazarlik");
            ui.DealPage(0, "Biraz insaf! Fiyatı kır, konuşalım.");
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("b5_pazarlik_ters");
            ui.CloseCareerPage();
            long money = s.Money;
            Check(s.Offer(0, tea.recipe, tea.grade, 1, 40, 0, out int paid) == Sale.Done && s.Money == money + paid, "satış parası geldi");

            // Malı tadan müşteri.
            foreach (var t in new[] { Trip.Giant, Trip.Tiny, Trip.Upside, Trip.Dragon, Trip.Disco, Trip.Bubble, Trip.Feather, Trip.Glitter, Trip.Meow, Trip.Bouncy })
            {
                CityBuyers.Current.Taste(0, 1 << (int)t);
                yield return new WaitForSeconds(t is Trip.Meow ? 1.3f : 1.7f);
                yield return Shot($"c_{t}");
            }
            yield return new WaitForSeconds(15);
            var stood = CityBuyers.Current.Shown(0).F.Frame;
            Check((stood.localScale - Vector3.one).magnitude < .01f && Mathf.Abs(stood.localEulerAngles.z) < .5f, "hâl geçince müşteri eski hâline döndü");

            // Sohbet, davet ve sipariş.
            s.Data.buyers.favour[0] = 70;
            Check(s.Invite(0, 0) && s.Inviter == 0, "davet geldi");
            long before = s.Money;
            Check(s.InviteWon(s.InviteVenue) > 0 && s.Money > before, "davet parası ödendi");
            ui.BuyerTalk(0);
            yield return new WaitForSecondsRealtime(.3f);
            var chat = Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include).FirstOrDefault(q => q.GetComponentInChildren<UnityEngine.UI.Text>(true) is { } x && x.text is "Sohbet et" or "Chat");
            Check(chat, "sohbet düğmesi var");
            if (chat) chat.onClick.Invoke();
            yield return new WaitForSecondsRealtime(3);
            yield return Shot("b6_sohbet");
            ui.CloseCareerPage();
            for (int i = 1; i < 8; i++)
            {
                s.Data.buyers.met |= 1 << i;
                s.Data.buyers.favour[i] = 20 + i * 9;
                s.HearTaste(i);
            }
            s.Data.day++;
            s.Data.minute = 10 * 60;
            Fed();
            Check(s.PhoneOrders.Count > 0, $"{s.PhoneOrders.Count} telefon siparişi");
            yield return new WaitForSeconds(2.5f);
            if (s.PhoneOrders.Count > 0) Check(s.TakeOrder(s.PhoneOrders[0]), "sipariş alındı");
            Phone.Current.ShowBuyers(0);
            yield return new WaitForSecondsRealtime(.7f);
            yield return Shot("d1_siparis");
            Phone.Current.ShowBuyers(1);
            yield return new WaitForSecondsRealtime(.5f);
            yield return Shot("d2_defter");
            Phone.Current.Close(true);
            Phone.Current.Open();
            yield return new WaitForSecondsRealtime(.7f);
            yield return Shot("d3_ana");
            Phone.Current.Close(true);
            if (s.PhoneOrders.Count == 0) yield break;
            var order = s.PhoneOrders[0];
            // Siparişe uyan mal çantaya konur, teslim sayfasına bakılır.
            int mask = order.trip < 0 ? 0 : 1 << order.trip;
            s.Data.craft.book.Add(new Recipe { brew = order.brew, mix = new[] { 0 }, trips = mask, name = "Sipariş malı" });
            s.Data.craft.bag.Add(new Packs { recipe = s.RecipeBook.Count - 1, grade = 1, count = 9 });
            var buyer = CareerState.Buyers[order.buyer];
            s.Data.minute = Mathf.Max(s.Data.minute, buyer.From * 60 + 30);
            var where = CityBuyers.Current.Seat(order.buyer);
            float turn = buyer.Yaw * Mathf.Deg2Rad;
            yield return Stand(where + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * 3 + Vector3.up * 1.72f, where + Vector3.up * 1.4f, 1.5f);
            yield return Shot("d4_bekleyen");
            ui.OrderPage(order.buyer);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("d5_teslim");
            ui.CloseCareerPage();
            Check(s.Deliver(order, s.RecipeBook.Count - 1, 1) > 0 && s.OrderOf(order.buyer) == null, "sipariş teslim edildi");
        }
    }
}
