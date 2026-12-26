using System.Collections;
using System.Linq;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Kaçak mal, yaya devriye, konteynere saklanma, üst araması ve kasadan geçirme (-okeyCareerPart sehir:24).
    internal static partial class CareerShots
    {
        static IEnumerator SmuggleTour()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            var crowd = CityCrowd.Current;
            crowd.Send = false;
            s.Data.money = 300000;
            s.Data.fame = 100;
            s.Data.minute = 13 * 60;
            s.Data.phone.model = PhoneShop.Models.Length - 1;
            Fed();
            int Cook(Brew brew, bool hot, params int[] mix)
            {
                if (hot) s.BuyHotLeaves(brew); else s.BuyLeaves(brew);
                foreach (int m in mix) s.BuyExtra(m);
                return s.Cook(brew, mix, .95f, out _, CraftPlace.Kitchen, hot);
            }
            int fiery = Cook(Brew.Coffee, true, 4, 8), plain = Cook(Brew.Tea, false, 0, 5);
            Check(s.IsHot(fiery) && !s.IsHot(plain), "kaçak tarif ayrı");
            s.BuyHotLeaves(Brew.Coffee);
            ui.Smuggling = true;
            ui.CraftPage(CraftPlace.Kitchen);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("a1_ocak");
            ui.CloseCareerPage();
            void Pack(int hot, int clean)
            {
                s.Data.craft.bag.Clear();
                if (hot > 0) s.Data.craft.bag.Add(new Packs { recipe = fiery, grade = 2, count = hot });
                if (clean > 0) s.Data.craft.bag.Add(new Packs { recipe = plain, grade = 1, count = clean });
            }
            Pack(6, 3);

            // Konteynerler: sığdı mı, önünden kullanılıyor mu?
            Check(CityBins.Count >= 8, $"{CityBins.Count} konteyner yerleşti");
            for (int i = 0; i < CityBins.Count; i++)
            {
                var t = CityBins.At(i);
                Vector3 At(Vector3 p) => HouseMode.Root.InverseTransformPoint(t.TransformPoint(p));
                yield return Stand(At(new Vector3(.9f, 1.72f, 2.5f)), At(new Vector3(0, .8f, 0)), .7f);
                var act = HouseInteraction.Instance.Aimed();
                var at = At(Vector3.zero);
                Check(act && act.transform == t || i >= 4, $"konteyner {i} {RichCity.NameAt(at.x, at.z)} ({at.x:F1}, {at.z:F1}): {(act ? act.name : "yok")}");
                yield return Shot($"b{i}_konteyner");
            }

            // Memur: Bizim Sokak'ın doğu kaldırımı.
            const float WalkX = RichCity.Home + 4.95f;
            Vector3 Foot(float z) => new(WalkX, Apartman.StreetY + .12f, z);
            IEnumerator Bring(float me, float his)
            {
                yield return Stand(Foot(me) + Vector3.up * 1.62f, Foot(his) + Vector3.up * 1.3f, .4f);
                crowd.Send = true;
                float limit = Time.time + 12;
                while (crowd.OfficerAt == null && Time.time < limit) yield return null;
                Check(crowd.OfficerAt != null, "memur geldi");
                crowd.Send = false;
                crowd.Post(Foot(his), his > me ? 180 : 0);
            }
            var root = crowd.transform.localPosition;
            // Çınlayan taş da yerinde kalır.
            var tile = CityStones.Current.Seat(3);
            CityStones.Current.Ring(3);
            CityStones.Current.Ring(3);
            Check((CityStones.Current.Seat(3) - tile).magnitude < .01f, "çınlayan taş yerinde");
            yield return Bring(-58, -67);
            float seen = 0;
            for (float t = 0; t < 1.4f; t += Time.deltaTime) { crowd.Post(Foot(-67), 0); yield return null; }
            for (float t = 0; t < 2.2f; t += Time.deltaTime) { seen = Mathf.Max(seen, crowd.Doubt); yield return null; }
            Check(seen > .2f, $"şüphe yükseldi {seen:F2} görüyor={crowd.Sees}");
            yield return Shot("c1_suphe");
            for (float t = 0; crowd.Duty == CityCrowd.Beat.Walk && t < 12; t += Time.deltaTime) yield return null;
            Check(crowd.Chased, $"durdurdu: {crowd.Duty}");
            yield return new WaitForSeconds(.7f);
            Check(crowd.transform.localPosition == root && crowd.OfficerAt is { } near && (near - HouseMode.Walker.transform.position).magnitude < 14, "düdük kalabalığı yerinden oynatmadı");
            yield return Shot("c2_dur");
            for (float t = 0; crowd.Duty == CityCrowd.Beat.Call && t < 9; t += Time.deltaTime) yield return null;
            Check(crowd.Duty == CityCrowd.Beat.Talk, $"yanına geldi: {crowd.Duty}");
            yield return new WaitForSecondsRealtime(2.4f);
            yield return Shot("c3_arama");
            // Kaçış: koşarak uzaklaşılır, memur izden gelir.
            crowd.Flee();
            HouseMode.Walker.DriveFast = true;
            yield return WalkAt(Foot(-34), 9);
            HouseMode.Walker.DriveFast = false;
            Check(crowd.Duty == CityCrowd.Beat.Chase, $"kovalıyor: {crowd.Duty}");
            var chaser = HouseMode.Root.InverseTransformPoint(crowd.OfficerAt ?? Vector3.zero);
            HouseMode.Walker.TeleportView(HouseMode.Walker.transform.position + Vector3.up * 1.62f, new Vector3(4, chaser.z < HouseMode.Walker.transform.localPosition.z ? 180 : 0, 0));
            yield return null;
            yield return Shot("d1_pesinde");
            Debug.Log($"OKEY devriye ara {(chaser - HouseMode.Walker.transform.localPosition).magnitude:F1} m, yer {chaser}");
            // Köşeyi dönüp konteynere girer: memur görmeden.
            var bin = CityBins.At(0);
            Vector3 Bin(Vector3 p) => HouseMode.Root.InverseTransformPoint(bin.TransformPoint(p));
            float d = (HouseMode.Walker.transform.position - bin.position).magnitude;
            if (d < 80) Debug.Log($"OKEY konteyner {d:F0} m ötede");
            for (int i = 1; i < CityBins.Count; i++)
            {
                float k = (HouseMode.Walker.transform.position - CityBins.At(i).position).magnitude;
                if (k < d) (d, bin) = (k, CityBins.At(i));
            }
            crowd.Dip();
            yield return Stand(Bin(new Vector3(0, 1.62f, 1.6f)), Bin(new Vector3(0, .8f, 0)), .3f);
            for (float t = 0; crowd.Sees && t < 3; t += Time.deltaTime) yield return null;
            var enter = HouseInteraction.Instance.Aimed();
            Check(enter && enter.transform == bin, "konteyner kullanılıyor: " + (enter ? enter.CurrentPrompt : "yok"));
            if (enter) enter.Use();
            yield return new WaitForSeconds(1.2f);
            Check(CityBins.Inside, "konteynerin içinde");
            yield return Shot("d2_icinden");
            for (float t = 0; crowd.Chased && t < 25; t += Time.deltaTime)
            {
                if (crowd.Duty == CityCrowd.Beat.Look && t > 0) { yield return new WaitForSeconds(1.5f); yield return Shot("d3_ariyor"); t += 100; }
                yield return null;
            }
            for (float t = 0; crowd.Chased && t < 25; t += Time.deltaTime) yield return null;
            Check(!crowd.Chased && s.HotEscapes == 1 && s.HotCarried == 6, $"kurtuldu: {crowd.Duty}, kaçış {s.HotEscapes}, mal {s.HotCarried}");
            CityBins.Out();
            yield return new WaitForSeconds(.8f);
            Check(!CityBins.Inside, "konteynerden çıktı");

            // Kayıt dışı para: satış, banka ve kasa.
            long money = s.Money;
            s.Data.buyers.met |= 1;
            s.Offer(0, fiery, 2, 1, 60, 0, out int paid);
            Check(paid == 60 && s.Dirty == 60 && s.Money == money, "kaçak satışın parası kayıt dışında");
            s.Data.contraband.dirty = 4860;
            Runner.MoneyChanged();
            Phone.Current.Toggle();
            Phone.Current.BankApp();
            yield return new WaitForSecondsRealtime(.8f);
            yield return Shot("e1_banka");
            Phone.Current.Close(true);
            Check(s.BuySite(CraftPlace.Sweet), "şekerci alındı");
            ui.WashPage();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("e2_kasa");
            ui.CloseCareerPage();
            Check(s.Wash(5000) == 1800, "günlük sınır kadar geçti");

            // Yakalanma: tutanak ve nezarethane.
            Pack(12, 2);
            yield return Bring(-62, -70);
            for (float t = 0; crowd.Duty != CityCrowd.Beat.Talk && t < 22; t += Time.deltaTime) yield return null;
            Check(crowd.Duty == CityCrowd.Beat.Talk, $"yine durdurdu: {crowd.Duty}");
            yield return new WaitForSecondsRealtime(3);
            yield return Press("Çantayı aç");
            yield return new WaitForSecondsRealtime(.5f);
            yield return Shot("f1_tutanak");
            Check(s.HotCarried == 0 && s.CarryCount == 2, $"kaçak gitti, yasal kaldı: {s.CarryCount}");
            yield return Press("Karakola");
            yield return new WaitForSeconds(5);
            Check(s.InCell, "nezarethanede");
            yield return Shot("f2_nezarethane");
        }
    }
}
