using System.Collections;
using System.Linq;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Kaçak mal, yaya devriye, konteynere saklanma, üst araması ve kasadan geçirme (-okeyCareerPart sehir:24); ara sokakta satış, devriye
    // arabası, aranma kademeleri ve barikat (sehir:29).
    internal static partial class CareerShots
    {
        static IEnumerator SmuggleTour()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            var crowd = CityCrowd.Current;
            crowd.Send = false;
            CityWatch.Current.Send = false;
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
            Check(!crowd.Chased && s.Wanted > 0, $"memur bıraktı ama aranma sürüyor: {s.Wanted}, {s.Police.wanted:F0}");
            yield return Shot("d4_araniyor");
            for (float t = 0; s.Wanted > 0 && t < 30; t += Time.deltaTime) yield return null;
            Check(s.Wanted == 0 && s.HotEscapes == 1 && s.HotCarried == 6, $"kurtuldu: {crowd.Duty}, kaçış {s.HotEscapes}, mal {s.HotCarried}");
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
            Check(s.CarryCount == 0, $"çantadaki bütün mal gitti: {s.CarryCount}");
            yield return Press("Karakola");
            yield return new WaitForSeconds(5);
            Check(s.InCell, "nezarethanede");
            yield return Shot("f2_nezarethane");
        }

        // Ara sokakta elden satış, devriye arabası, üç aranma kademesi, barikat ve gece çevirmesi.
        static IEnumerator WantedTour()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            var crowd = CityCrowd.Current;
            var watch = CityWatch.Current;
            var buyers = CityBuyers.Current;
            (crowd.Send, watch.Send) = (false, false);
            s.Data.money = 300000;
            s.Data.fame = 100;
            s.Data.minute = 13 * 60;
            Fed();
            s.BuyLeaves(Brew.Tea);
            s.BuyExtra(0);
            int tea = s.Cook(Brew.Tea, new[] { 0 }, .95f, out _);
            void Pack(int n)
            {
                s.Data.craft.bag.Clear();
                if (n > 0) s.Data.craft.bag.Add(new Packs { recipe = tea, grade = 2, count = n });
            }
            Vector3 Up(Vector3 p, float h = 1.62f) => p + Vector3.up * h;

            // Müşteri sokakta değil, konteynerin yanında alır.
            Pack(8);
            int id = 0;
            while (!s.BuyerOut(id)) id++;
            s.Data.buyers.met |= 1 << id;
            var b = CareerState.Buyers[id];
            var seat = buyers.Seat(id);
            var side = Quaternion.Euler(0, b.Yaw, 0) * Vector3.forward;
            yield return Stand(Up(seat + side * 2), Up(seat, 1.4f), 1.2f);
            Check(buyers.Shown(id) != null && !buyers.Tucked(id), $"{b.Name} yerinde, kuytuda değil");
            ui.BuyerTalk(id);
            yield return Press("Mal sat");
            yield return new WaitForSecondsRealtime(2.4f);
            yield return Shot("a1_nerede");
            yield return Press("Ara sokakta buluşalım");
            var nook = RichCity.Nooks[RichCity.NookBy(b.X, b.Z)];
            Check(buyers.Meeting(id), $"buluşma: {RichCity.NameAt(nook.x, nook.z)}");
            // Konteynerin önüne ondan önce varılır: içinden çıkar.
            var bin = CityBins.AtNook(RichCity.NookBy(b.X, b.Z));
            Check(bin, "kuytunun konteyneri var");
            if (!bin) yield break;
            Vector3 Bin(float x, float y, float z) => HouseMode.Root.InverseTransformPoint(bin.TransformPoint(new Vector3(x, y, z)));
            yield return Stand(Bin(.8f, 1.72f, 3.6f), Bin(.7f, 1.0f, 0), .3f);
            for (float t = 0; (buyers.Shown(id) == null || buyers.Shown(id).Nook < 0) && t < 6; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(.25f);
            yield return Shot("a2_atliyor");
            yield return new WaitForSeconds(1.2f);
            Check(buyers.Tucked(id), "müşteri kuytuda");
            var him = HouseMode.Root.InverseTransformPoint(buyers.Shown(id).F.Frame.position);
            yield return Stand(Vector3.Lerp(Up(him), Bin(.4f, 1.72f, 4.4f), .5f), Up(him, 1.35f), .6f);
            var act = HouseInteraction.Instance.Aimed();
            Check(act && act.CurrentPrompt.Contains(b.Name), "kuytuda konuşuluyor: " + (act ? act.CurrentPrompt : "yok"));
            ui.BuyerTalk(id);
            yield return Press("Mal sat");
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("a3_pazarlik");
            ui.CloseCareerPage();
            yield return null;
            buyers.Take(id);
            yield return new WaitForSeconds(.5f);
            yield return Shot("a4_aldi");

            // Devriye arabası: önce uzaktan gelir, malı sezince durur, memur iner.
            Vector3 Kerb(float z) => new(RichCity.Home + 4.95f, Apartman.StreetY + .12f, z);
            yield return Stand(Up(Kerb(-58)), Up(Kerb(-80), 1.3f), .4f);
            watch.Send = true;
            watch.Tip();
            for (float t = 0; watch.Now == CityWatch.Beat.Off && t < 12; t += Time.deltaTime) yield return null;
            Check(watch.Now == CityWatch.Beat.Patrol, $"devriye yolda: {watch.Now}, {(watch.CarSpot(Vector3.zero) - HouseMode.Walker.transform.localPosition).magnitude:F0} m");
            bool shot = false;
            float limit = Time.time + 60, say = 0;
            Vector3 Car(float x, float y, float z) => watch.CarSpot(new Vector3(x, y, z));
            float Off() { var d = Car(0, 0, 0) - HouseMode.Walker.transform.localPosition; return new Vector2(d.x, d.z).magnitude; }
            void Face(Vector3 at)
            {
                var from = Up(HouseMode.Walker.transform.localPosition);
                var d = at - from;
                HouseMode.Walker.TeleportView(from, new Vector3(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0));
            }
            while (watch.Now == CityWatch.Beat.Patrol && Time.time < limit)
            {
                Face(Car(0, .9f, 0));
                if (Time.time > say) { say = Time.time + 4; Debug.Log($"OKEY devriye {watch.Now} {Off():F0} m {watch.CarSpot(Vector3.zero):F0} {watch.Pace:F1}"); }
                if (!shot && Off() < 11) { shot = true; yield return Shot("b1_devriye"); }
                yield return null;
            }
            Check(shot && watch.Now is CityWatch.Beat.Brake or CityWatch.Beat.Wait, $"araba durdu: {watch.Now}, {Off():F0} m");
            for (float t = 0; crowd.OfficerAt == null && t < 6; t += Time.deltaTime) yield return null;
            Face(Car(0, 1.0f, 0));
            yield return new WaitForSeconds(.8f);
            Face(Car(0, 1.0f, 0));
            yield return Shot("b2_indi");
            Check(crowd.OfficerAt != null && crowd.Duty is CityCrowd.Beat.Call or CityCrowd.Beat.Talk, $"memur indi: {crowd.Duty}");
            for (float t = 0; crowd.Duty == CityCrowd.Beat.Call && t < 12; t += Time.deltaTime) yield return null;
            // Yalnız el emeği taşıyan: mal gider, içeri girilmez.
            yield return new WaitForSecondsRealtime(2.6f);
            yield return Press("Çantayı aç");
            yield return new WaitForSecondsRealtime(.5f);
            yield return Shot("b3_tutanak");
            Check(s.CarryCount == 0, "çanta boşaldı");
            yield return Press("Yoluna git");
            yield return null;
            Check(!s.InCell && s.Wanted == 0, "bu kez bırakıldı");

            // İkinci kademe: araba sirenle gelir.
            crowd.Send = false;
            Pack(8);
            yield return Stand(Up(Kerb(20)), Up(Kerb(0), 1.3f), .4f);
            s.Commit(Crime.Sale);
            s.Commit(Crime.Flee);
            Check(s.Wanted == 2, $"ikinci kademe: {s.Wanted}");
            limit = Time.time + 40;
            shot = false;
            while (Time.time < limit && !crowd.Chased)
            {
                Face(Car(0, .9f, 0));
                if (!shot && watch.Now == CityWatch.Beat.Rush && Off() < 24) { shot = true; yield return Shot("c1_siren"); }
                yield return null;
            }
            Check(shot && crowd.Chased, $"arabadan inip koştu: {watch.Now}, {Off():F0} m");
            yield return Shot("c2_kostu");

            // Üçüncü kademe: yollar tutulur, araçla geçen barikatı yarmış sayılır.
            s.Commit(Crime.Flee);
            for (float t = 0; watch.Blocks == 0 && t < 8; t += Time.deltaTime) yield return null;
            Check(s.Wanted == 3 && watch.Blocks > 0, $"barikat {watch.Blocks}, kademe {s.Wanted}");
            Debug.Log($"OKEY barikatlar {string.Join(" ", Enumerable.Range(0, watch.Blocks).Select(i => $"{watch.BlockSpot(i, Vector3.zero):F0}"))}");
            if (watch.Blocks > 0)
            {
                yield return Stand(watch.BlockSpot(0, new Vector3(.6f, 1.7f, -11)), watch.BlockSpot(0, new Vector3(0, .9f, 0)), .5f);
                yield return Shot("d1_barikat");
                if (watch.Blocks > 0) yield return Stand(watch.BlockSpot(0, new Vector3(3.2f, 1.7f, 8.5f)), watch.BlockSpot(0, new Vector3(0, .9f, 0)), .3f);
                yield return Shot("d2_arkadan");
            }

            // Saklanınca söner, barikatlar kalkar.
            crowd.Dip();
            var den = CityBins.At(0);
            for (int i = 1; i < CityBins.Count; i++) if ((HouseMode.Walker.transform.position - CityBins.At(i).position).sqrMagnitude < (HouseMode.Walker.transform.position - den.position).sqrMagnitude) den = CityBins.At(i);
            yield return Stand(HouseMode.Root.InverseTransformPoint(den.TransformPoint(new Vector3(0, 1.62f, 1.6f))), HouseMode.Root.InverseTransformPoint(den.TransformPoint(new Vector3(0, .8f, 0))), .3f);
            var enter = HouseInteraction.Instance.Aimed();
            if (enter) enter.Use();
            yield return new WaitForSeconds(1);
            Check(CityBins.Inside, "konteynere girdi");
            yield return Shot("d3_saklandi");
            for (float t = 0; s.Wanted > 0 && t < 45; t += Time.deltaTime) yield return null;
            Check(s.Wanted == 0, $"aranma söndü: {s.Police.wanted:F0}");
            CityBins.Out();
            watch.Send = false;
            yield return Stand(Up(Kerb(-100)), Up(Kerb(-120), 1.3f), 2.5f);
            Check(watch.Blocks == 0, $"barikatlar kalktı: {watch.Blocks}");

            // Gece çevirmesi: levha ve dubalar.
            s.Data.minute = 21 * 60;
            var post = CityPolice.Current;
            Pack(0);
            yield return Stand(Up(post.At + new Vector3(0, 0, post.At.z > 0 ? -70 : 70)), post.At, .6f);
            var bike = post.At;
            // Yolun içinden, iki yandan.
            RichCity.Nearest(bike.x, bike.z, out float rx, out float rz, true);
            Vector3 toRoad = new(rx - bike.x, 0, rz - bike.z), along = Vector3.Cross(toRoad, Vector3.up).normalized;
            yield return Stand(bike + toRoad * .8f - along * 7 + Vector3.up * 1.6f, Up(bike, .9f), .8f);
            yield return Shot("e1_cevirme");
            yield return Stand(bike + toRoad * .8f + along * 7 + Vector3.up * 1.6f, Up(bike, .9f), .5f);
            yield return Shot("e2_cevirme");
        }
    }
}
