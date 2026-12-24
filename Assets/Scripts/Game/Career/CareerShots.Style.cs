using System.Collections;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Kendi çiplerin turu: tasarım sayfası, basım, tabela, çuha, çipler, krupiyenin eli ve oynanan masa.
    internal static partial class CareerShots
    {
        static IEnumerator StyleTour()
        {
            var data = CareerMode.State.Data;
            data.minute = 21 * 60;
            yield return Arrive(CareerPlace.Fener);
            var v = BusyPalace(21);
            v.H.cheatStep = v.H.robStep = v.H.auditStep = v.H.vipStep = 0;
            Vector3 Pal(float x, float y, float z) => HouseMode.Root.InverseTransformPoint(palace.transform.TransformPoint(new(x, y, z)));
            var want = new HouseStyle { badge = 0, ink = 0, tones = 1, edge = 2, back = 1, backTone = 1 };
            yield return Runner.Phone.StyleTour(v, want, Shot);
            long money = CareerMode.State.Money;
            Check(v.PrintStyle(want, out var why), "takım basıldı " + why);
            Check(CareerMode.State.Money == money - Venue.StylePrice && v.Branded, "basım parası");
            Runner.Venues.Rebuilt(v);
            yield return new WaitForSeconds(2.5f);
            yield return View("cp0_tabela", Pal(0, 1.7f, 15), Pal(0, 6.2f, 0));
            // Çiplerin ve çuhanın yakını: her masa türünden bir tane.
            foreach (int id in new[] { DecorShop.Blackjack, DecorShop.Poker, DecorShop.Roulette })
            {
                var b = palace.Bodies.Find(o => o.Item.id == id);
                if (!b) continue;
                Vector3 T(float x, float y, float z) => HouseMode.Root.InverseTransformPoint(b.transform.TransformPoint(new(x, y, z)));
                yield return View($"cp1_masa_{id}", T(0, 1.75f, 1.35f), T(0, .78f, 0));
                yield return View($"cp2_cip_{id}", T(.25f, 1.16f, .30f), T(-.12f, .78f, -.42f));
            }
            var deal = palace.Bodies.Find(o => o.Item.id == DecorShop.Blackjack);
            if (deal)
            {
                Look(Pal(0, 1.62f, -3), Pal(0, 1.4f, -12));
                Runner.Venues.Work.OpenDeal(deal);
                Runner.Venues.Work.Deal.Scripted = true;
                yield return new WaitForSecondsRealtime(4.5f);
                yield return Shot("cp3_krupiye");
                Runner.Venues.Work.Deal.Close();
                yield return new WaitForSecondsRealtime(1.2f);
            }
            yield return FrameTime("kendi çiplerin");
        }
    }
}
