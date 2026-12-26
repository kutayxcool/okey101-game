using System.Collections;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Motorcular, yapılacaklar listesi ve haritadaki işaretler (-okeyCareerPart sehir:26).
    internal static partial class CareerShots
    {
        static IEnumerator BikerTour()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            var gang = CityBikers.Current;
            CityCrowd.Current.Send = false;
            s.Data.money = 300000;
            s.Data.fame = 60;
            s.Data.phone.model = PhoneShop.Models.Length - 1;
            Fed();
            s.BuyLeaves(Brew.Tea);
            s.BuyExtra(0);
            int tea = s.Cook(Brew.Tea, new[] { 0 }, .9f, out _);
            s.Data.craft.satchel = CareerState.Satchels.Length - 1;
            s.Data.buyers.sold = 30;
            s.Data.bikers = new BikerData { day = s.Data.day, wish = (int)CareerState.Extras[0].Gives };
            int real = s.Data.day;

            // Dört mola yeri: gün ilerletilir, kayıttaki gün eşlenir.
            for (int k = 0; k < CareerState.BikerStops.Length; k++)
            {
                s.Data.day = real / 12 * 12 + k * CareerState.BikerEvery + 2;
                s.Data.bikers.day = s.Data.day;
                s.Data.bikers.bought = 0;
                s.Data.minute = k == 2 ? 20 * 60 + 30 : 15 * 60;
                Fed();
                var stop = s.BikersAt;
                yield return Stand(new Vector3(stop.X + 9, Apartman.StreetY + 1.74f, stop.Z - 1), new Vector3(stop.X, Apartman.StreetY + 1.2f, stop.Z), 2.4f);
                if (gang.At(Vector3.zero) is not { } at) { Check(false, $"motorcular kurulmadı: {stop.Name}"); continue; }
                yield return Stand(gang.At(new Vector3(1.7f, 1.72f, 3.7f)).Value, gang.At(new Vector3(-.2f, 1.05f, 0)).Value, 1.2f);
                yield return Shot($"a{k}_mola");
                yield return Stand(gang.At(new Vector3(0, 1.68f, 3.0f)).Value, gang.At(new Vector3(0, 1.35f, 1.25f)).Value, .5f);
                var act = HouseInteraction.Instance.Aimed();
                Check(act && act.CurrentPrompt.Contains(CareerState.BikerNames[0]), $"{stop.Name} ({at.x:F1}, {at.y:F1}, {at.z:F1}): {(act ? act.CurrentPrompt : "yok")}");
                gang.Clear();
                yield return null;
            }

            // Satış: sahilde.
            s.Data.day = real / 12 * 12 + 2;
            s.Data.bikers.day = s.Data.day;
            s.Data.minute = 15 * 60;
            Fed();
            s.Data.craft.bag.Clear();
            s.Data.craft.bag.Add(new Packs { recipe = tea, grade = 2, count = 14 });
            s.Data.craft.bag.Add(new Packs { recipe = tea, grade = 1, count = 6 });
            yield return Stand(new Vector3(s.BikersAt.X + 9, Apartman.StreetY + 1.74f, s.BikersAt.Z), new Vector3(s.BikersAt.X, Apartman.StreetY + 1.2f, s.BikersAt.Z), 2.4f);
            if (gang.At(Vector3.zero) != null)
            {
                yield return Stand(gang.At(new Vector3(0, 1.68f, 3.0f)).Value, gang.At(new Vector3(0, 1.4f, 1.25f)).Value, .6f);
                ui.BikerTalk();
                yield return new WaitForSecondsRealtime(4.5f);
                yield return Shot("b1_konusma");
                yield return Press("Mal göster");
                yield return new WaitForSecondsRealtime(.5f);
                long was = s.Money;
                yield return Press("»");
                yield return new WaitForSecondsRealtime(.6f);
                yield return Shot("b2_satis");
                Check(s.Money > was && s.BikerRoom is 2 or 10, $"satış {s.Money - was}, kalan yer {s.BikerRoom}");
                yield return Press("Hayırlı yolculuklar");
                yield return new WaitForSeconds(2.2f);
                yield return Shot("b3_deneme");
            }

            // Yapılacaklar: sipariş, satıcı, borç ve hikâye bir arada.
            s.Data.buyers.met |= 0b1111;
            for (int i = 0; i < 4; i++) s.Data.buyers.favour[i] = 60;
            s.Data.buyers.orderDay = s.Data.day;
            s.Data.buyers.orders.Clear();
            for (int i = 0; i < 4; i++) s.Data.buyers.orders.Add(new BuyerOrder { buyer = i, brew = i % 2, trip = -1, count = 2 + i, day = s.Data.day, until = (15 + i) * 60 + 30 });
            s.TakeOrder(s.Data.buyers.orders[0]);
            s.TakeOrder(s.Data.buyers.orders[1]);
            s.Data.quarters.sway[0] = 60;
            s.Data.quarters.sellers[0].hired = true;
            s.Data.quarters.sellers[0].owed = 1850;
            _ = s.PearlOn;
            s.Data.pearl.day = s.Data.day;
            for (int q = 0; q < 5; q++) s.Data.pearl.grip[q] = 50;
            s.Data.pearl.tollDay = s.Data.day;
            s.Data.pearl.offered = true;
            TodoHud.Fresh();
            Check(TodoHud.Now.Count >= 6, $"yapılacaklar {TodoHud.Now.Count}");
            yield return Stand(new Vector3(RichCity.Home + 4.4f, Apartman.StreetY + 1.74f, -6), new Vector3(RichCity.Home + 2, Apartman.StreetY + 1.4f, 20), 1.6f);
            Check(ui.TodoList.Shown, "liste ekranda");
            yield return Shot("c1_liste");
            Phone.Current.Open();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("c2_telefon");
            Phone.Current.ShowTodos();
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("c3_yapilacaklar");
            Phone.Current.CityApp(200);
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("c4_harita_is");
            Phone.Pointer = new Vector2(Screen.width * .5f, Screen.height * .55f);
            Phone.Current.TapMap();
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("c5_isaret");
            Phone.Pointer = null;
            Phone.Current.Close(true);
            s.Data.day = real;
        }
    }
}
