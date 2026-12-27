using System;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Tanıdık müşteriler: konuşma, bedava tattırma, pazarlık ve sipariş teslimi. Kurallar CareerState.Buyers.cs'tedir.
    public sealed partial class Interface
    {
        static readonly string[] strangers =
        {
            "Seni buralarda görüyorum ama tanışmadık. Ne satıyorsun bakalım?",
            "Kendi malını yapıyormuşsun diye duydum. Tadına bakmadan para vermem.",
            "Yeni yüz! Bir şey ikram edeceksen dururum, yoksa işim var."
        };
        static readonly string[] friends = { "Yine geldin, iyi ettin. Ne var elinde?", "Selam! Geçen seferkinin tadı damağımda kaldı.", "Tam da seni düşünüyordum. Çantanda ne var?" };
        static readonly string[] pals = { "Ooo, ustam gelmiş! Senin malın başka, kimseye söyletmem.", "Gel gel, yanımda yerin hazır. Bugün ne pişirdin?", "Seninkini tattıktan sonra başkasınınkini ağzıma sürmüyorum." };
        static readonly string[] liked = { "Vay! Bu tam benlik.", "Bunun içinde ne var böyle? Bir daha isterim!", "Hay maşallah, ayaklarım yerden kesildi!" };
        static readonly string[] refused = { "O paraya ben evde kendim pişiririm.", "Biraz insaf! Fiyatı kır, konuşalım.", "Cebim almaz onu. Başka bir şey söyle." };

        static Func<Vector3> BuyerFace(int id) => () => CityBuyers.Current && CityBuyers.Current.Shown(id) is { } o ? o.F.Frame.position + Vector3.up * 1.55f : HouseMode.Eye.transform.position + HouseMode.Eye.transform.forward;

        static string Pick(string[] from, int id) => from[(CareerMode.State.Data.day + id) % from.Length];

        /// <summary>Müşteriyle konuşma: yabancıya mal tattırılır, tanıdığa satılır.</summary>
        internal void BuyerTalk(int id, string say = null)
        {
            var s = CareerMode.State;
            var b = CareerState.Buyers[id];
            // Alt sırada seçili mal pazarlıkta önde gelir.
            if (InHand is { } hand) for (int i = 0; i < s.Carry.Count; i++) if (s.Carry[i] == hand) (dealPick, dealFrom, dealEach) = (i, i / 5 * 5, 0);
            if (!s.Knows(id))
            {
                bool tired = s.Patience(id) <= 0, empty = s.CarryCount == 0;
                say ??= tired ? "Bugünlük tattığım yeter. Yarın başka bir şeyle gel." : empty ? "Kendi malını yapacakmışsın diye duydum. Evdeki ocağın başına geç, ilk paketi bana getir." : Pick(strangers, id);
                Talk(b.Name, b.Trade, new[] { say }, BuyerFace(id),
                    new TalkOption("Bir paket tattır  ·  bedava", () => SamplePage(id), "24563A", off: tired || empty),
                    new TalkOption("Kolay gelsin", CloseCareerPage));
                return;
            }
            if (s.Lured(id))
            {
                bool shut = s.Patience(id) <= 0;
                Talk(b.Name, b.Trade, new[] { say ?? (shut ? "Tattım ya bugün. Yarın yine getir, bakarız." : "Kusura bakma, bu aralar Siyah İnci'den alıyorum. Yeni bir şey yaptıysan tadına bakarım.") }, BuyerFace(id),
                    new TalkOption("Bir paket tattır  ·  bedava", () => SamplePage(id), "24563A", off: shut || s.CarryCount == 0),
                    new TalkOption("Sen bilirsin", CloseCareerPage));
                return;
            }
            say ??= s.Appetite(id) <= 0 ? "Bugünlük aldım alacağımı. Yarın yine uğra." : Pick(s.Regard(id) >= 50 ? pals : friends, id);
            var options = new List<TalkOption>();
            if (s.OrderOf(id) is { } o)
            {
                say = o.trip < 0 ? $"Siparişim hazır mı? {o.count} paket {CareerState.BrewNames[o.brew]} demiştim." : $"Siparişim hazır mı? {o.count} paket {CareerState.BrewNames[o.brew]} demiştim, {CareerState.Trips[o.trip].Name} yapanından.";
                options.Add(new TalkOption("Siparişi ver", () => Quietly(id, () => OrderPage(id)), "24563A", off: s.CarryCount == 0));
            }
            options.Add(new TalkOption("Mal sat", () => Quietly(id, () => DealPage(id)), "24563A", off: s.CarryCount == 0 || s.Appetite(id) <= 0));
            options.Add(new TalkOption("Sohbet et", () => Chat(id), "1F4F6A"));
            options.Add(new TalkOption("Kolay gelsin", CloseCareerPage));
            Talk(b.Name, b.Trade, new[] { say }, BuyerFace(id), options.ToArray());
        }

        bool openly;    // alışveriş sokağın ortasında: gören olabilir

        // Elden satış kuytuda yapılır: müşteri ara sokağa çağrılır ya da göz önünde, görülme pahasına satılır.
        void Quietly(int id, Action trade)
        {
            var city = CityBuyers.Current;
            openly = city && !city.Tucked(id);
            if (!openly) { trade(); return; }
            var b = CareerState.Buyers[id];
            if (city.Meeting(id))
            {
                Talk(b.Name, b.Trade, new[] { "Anlaştık ya, konteynerin orada buluşuyoruz. Sen önden git, ben arkandan gelirim." }, BuyerFace(id), new TalkOption("Tamam", CloseCareerPage), new TalkOption("Vazgeçtim, burada al", trade, "7A2418"));
                return;
            }
            Talk(b.Name, b.Trade, new[] { "Burada mı? Karşı pencereler göz dolu. Ara sokakta buluşalım, kimse görmesin." }, BuyerFace(id),
                new TalkOption("Ara sokakta buluşalım", () =>
                {
                    city.Meet(id);
                    CloseCareerPage();
                    Toast($"{b.Name}: “{Lang.T("Sen önden git, birlikte görünmeyelim.")}”");
                }, "24563A"),
                new TalkOption($"Burada, çabucak  ·  %{Mathf.RoundToInt(CareerMode.State.WitnessChance * 100)} görülür", trade, "7A2418"),
                new TalkOption("Sonra", CloseCareerPage));
        }

        // Mal el değiştirdi: göz önündeyse biri polisi arayabilir.
        void Handed(int id)
        {
            CityBuyers.Current?.Take(id);
            if (CityMap.GoalName == CareerState.Buyers[id].Name) CityMap.Forget();
            if (!openly || UnityEngine.Random.value >= CareerMode.State.WitnessChance) return;
            CityWatch.Current?.Tip();
            careerRunner.StartCoroutine(Warned());
            System.Collections.IEnumerator Warned()
            {
                yield return new WaitForSeconds(3.2f);
                Toast("Karşı pencereden biri telefona sarıldı. Buradan uzaklaş!");
            }
        }

        // ---------- Sohbet: zevk, tüyo, davet ----------

        void Chat(int id)
        {
            var s = CareerMode.State;
            var b = CareerState.Buyers[id];
            var lines = new List<string>();
            if (s.Invite(id, UnityEngine.Random.value))
            {
                string where = s.InviteVenue switch { CareerVenue.RiskRich => "Risk - Rich", CareerVenue.Beylerbeyi => "Beylerbeyi", _ => "Çiçek Kıraathanesi" };
                lines.Add($"Bugün {where} tarafında masa kuruluyor, yerin hazır. Orada bir masa kazan, üstüne {Cash(s.InvitePrize)} da benden.");
                var spot = RichCity.Spots[(int)(s.InviteVenue switch { CareerVenue.RiskRich => RichCity.Place.Rich, CareerVenue.Beylerbeyi => RichCity.Place.Beylerbeyi, _ => RichCity.Place.Cicek })];
                CityMap.Aim(spot.Name, spot.X, spot.Z);
            }
            else switch (s.Tip(id, UnityEngine.Random.value))
            {
                case Rumour.Gold:
                    lines.Add(s.GoldRumour() ? "Kulağıma geldi: yarın altın yukarı dönermiş. Benden duymadın." : "Kulağıma geldi: yarın altın düşermiş. Benden duymadın.");
                    break;
                case Rumour.Stone:
                    var me = HouseMode.Root.InverseTransformPoint(HouseMode.Walker.transform.position);
                    int stone = s.StoneTip(k => CityStones.Off(k, me));
                    if (stone < 0) goto default;
                    CityMap.Aim("Kayıp taş", CityStones.Spots[stone].x, CityStones.Spots[stone].z);
                    lines.Add("Geçen gün yerde bir okey taşı parladı, haritana işaretledim.");
                    lines.Add(CityStones.Spots[stone].Hint);
                    break;
                case Rumour.Taste:
                    int who = s.LearnTaste(UnityEngine.Random.Range(0, CareerState.BuyerCount), out var trip);
                    if (who < 0) goto default;
                    lines.Add($"Sana bir sır: {CareerState.Buyers[who].Name} en çok {CareerState.Trips[(int)trip].Name} hâline bayılır. Götür, elinden kapar.");
                    break;
                default:
                    // Kendi zevkini anlatır: ilk hâl sohbetle, ikincisi tattıkça öğrenilir.
                    lines.Add((s.Data.day + id) % 2 == 0
                        ? $"Benim gönlüm {CareerState.BrewNames[(int)b.Likes]} ister. İçinde {CareerState.Trips[(int)b.Feels[0]].Name} hâli de varsa tamamdır."
                        : b.Standard switch { 0 => "Kalitesine pek bakmam, gönlüm hoş olsun yeter.", 1 => "Malın iyisinden anlarım. Aceleye gelmiş işi bana getirme.", 2 => "Bana usta işi getir, parasını düşünme.", _ => "Efsane olmayanı ağzıma sürmem, kusura bakma." });
                    s.HearTaste(id);
                    break;
            }
            CareerMode.Save();
            Talk(b.Name, b.Trade, lines, BuyerFace(id), new TalkOption("Geri dön", () => BuyerTalk(id)), new TalkOption("Eyvallah", CloseCareerPage));
        }

        // ---------- Mal seçimi (tattırma, satış ve sipariş aynı listeyi kullanır) ----------

        int dealFrom, dealPick, dealCount = 1, dealEach;

        // Raftaki paketler: seçilen satır çerçevelenir; müşterinin sevdiği bilinen hâller kalpli görünür.
        void DealShelf(Transform p, int id, IReadOnlyList<Packs> all, Action again)
        {
            var s = CareerMode.State;
            const int Rows = 5;
            dealPick = Mathf.Clamp(dealPick, 0, all.Count - 1);
            dealFrom = Mathf.Clamp(dealFrom, 0, Mathf.Max(0, all.Count - 1) / Rows * Rows);
            int liked = s.KnownLikes(id);
            for (int i = 0; i < Rows && dealFrom + i < all.Count; i++)
            {
                int n = dealFrom + i;
                var o = all[n];
                var r = s.RecipeBook[o.recipe];
                float y = 118 - i * 74;
                bool on = n == dealPick;
                var row = Surface(p, -262, y, 500, 68, on ? "FFF6D8FF" : "FFFDF2A8", radius: 11, rimHex: on ? "B8893EFF" : "8A6A4044", gradient: .03f);
                row.GetComponent<Image>().raycastTarget = true;
                row.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (dealPick != n) { dealPick = n; dealCount = 1; dealEach = 0; } again(); });
                Surface(row, -238, 0, 9, 50, BrewHues[r.brew] + "FF", radius: 4, rimHex: "00000022", gradient: .1f);
                Fit(NoteLabel(row, $"{s.PackName(o.recipe)}  ×{o.count}", -86, 14, 19, 282, NotebookDeep, 28, FontStyle.Bold, TextAnchor.MiddleLeft), 13);
                NoteLabel(row, $"{Lang.T(CareerState.GradeNames[o.grade])}  ·  {Cash(s.PackPrice(o))}", 146, 14, 15, 180, GradeHues[o.grade], 24, FontStyle.Bold, TextAnchor.MiddleRight);
                TripChips(row, r.trips, 6, -15, 468, 0, liked, true);
            }
            if (all.Count <= Rows) return;
            Action(p, "‹", -262, () => { dealFrom -= Rows; dealPick = Mathf.Max(0, dealFrom); dealEach = 0; again(); }, x: -330, w: 56, bg: Walnut, h: 38, fontSize: 22).interactable = dealFrom > 0;
            Action(p, "›", -262, () => { dealFrom += Rows; dealPick = dealFrom; dealEach = 0; again(); }, x: -260, w: 56, bg: Walnut, h: 38, fontSize: 22).interactable = dealFrom + Rows < all.Count;
        }

        // Sağdaki kart: müşterinin hatırı, sevdikleri ve sabrı.
        void BuyerCard(Transform p, int id)
        {
            var s = CareerMode.State;
            var b = CareerState.Buyers[id];
            bool known = s.Knows(id);
            NoteLabel(p, $"{Lang.T(b.Trade)}  ·  {Lang.T(RichCity.NameAt(b.X, b.Z) ?? "RichCity")}", 268, 168, 17, 440, NotebookInk, 26, FontStyle.Italic);
            NoteLabel(p, "Hatır", 78, 132, 17, 80, NotebookRed, 26, FontStyle.Bold, TextAnchor.MiddleLeft);
            Surface(p, 300, 132, 340, 16, "00000022", radius: 8, rimHex: "8A6A4066", gradient: 0);
            float k = known ? s.Regard(id) / 100f : 0;
            if (k > 0) { float w = Mathf.Max(16, 340 * k); Surface(p, 130 + w / 2, 132, w, 16, "D8502CFF", radius: 8, rimHex: "00000022", gradient: .2f); }
            NoteLabel(p, "Sevdiği", 78, 98, 17, 90, NotebookRed, 26, FontStyle.Bold, TextAnchor.MiddleLeft);
            int seen = s.KnownLikes(id);
            string tastes = Lang.T(CareerState.BrewNames[(int)b.Likes]);
            foreach (var t in b.Feels) tastes += "  ·  " + ((seen >> (int)t & 1) == 1 ? Lang.T(CareerState.Trips[(int)t].Name) : "?");
            Fit(NoteLabel(p, known || seen != 0 ? tastes : "Tattırınca öğrenirsin", 304, 98, 17, 344, NotebookDeep, 26, FontStyle.Bold, TextAnchor.MiddleLeft), 12);
        }

        // ---------- Bedava tattırma ----------

        internal void SamplePage(int id)
        {
            var s = CareerMode.State;
            var all = s.Carry;
            if (all.Count == 0) { BuyerTalk(id); return; }
            var b = CareerState.Buyers[id];
            var p = CareerPaper(1100, 640, b.Name, () => BuyerTalk(id));
            bool back = s.Lured(id);
            CareerLine(p, back ? "Bir paket ver, eski tadı hatırlasın. Beğenirse sana döner; beğenmezse yarın yine denersin." : "Bir paket ver, tadına baksın. Beğenirse müşterin olur; beğenmezse yarın yine denersin.", 208, 18, 1000, NotebookInk, FontStyle.Italic, x: 0);
            DealShelf(p, id, all, () => SamplePage(id));
            BuyerCard(p, id);
            var o = all[dealPick];
            NoteLabel(p, s.RecipeBook[o.recipe].name, 268, 28, 26, 440, NotebookGreen, 38, FontStyle.Bold);
            TripChips(p, s.RecipeBook[o.recipe].trips, 268, -8, 440, 0, s.KnownLikes(id));
            Action(p, "Tattır", -130, () =>
            {
                int trips = s.RecipeBook[o.recipe].trips, done = back ? s.WinBack(id, o.recipe, o.grade, UnityEngine.Random.value) : s.GiveSample(id, o.recipe, o.grade, UnityEngine.Random.value);
                if (done < 0) { BuyerTalk(id); return; }
                CareerMode.Save();
                CloseCareerPage();
                CityBuyers.Current?.Taste(id, trips);
                ScreenSound.Play(done == 1 ? "kazan2" : "klik", .8f);
                Toast(done == 1 ? back ? $"{b.Name} sana döndü!" : $"{b.Name} artık müşterin!" : $"{b.Name}: “Benlik değil bu. Yarın başka bir şeyle gel.”");
            }, x: 268, w: 260, bg: Pine, h: 52, fontSize: 21);
            Action(p, "Geri", -262, () => BuyerTalk(id), x: 268, w: 180, bg: Crimson, h: 40, fontSize: 17);
        }

        // ---------- Pazarlık ----------

        static readonly (float at, string word, string hue)[] odds = { (.9f, "Hemen alır", "2F8A4A"), (.65f, "Büyük ihtimalle alır", "6A9A2A"), (.4f, "Belki alır", "C8922A"), (.15f, "Zor alır", "C8602A"), (-1, "Almaz", "A8231B") };

        /// <summary>Pazarlık: mal, adet ve fiyat seçilir; müşterinin ne diyeceği çubukta görünür. Üç kez terslenirse bugün almaz.</summary>
        internal void DealPage(int id, string say = null)
        {
            var s = CareerMode.State;
            var all = s.Carry;
            if (all.Count == 0 || s.Appetite(id) <= 0) { BuyerTalk(id, say); return; }
            var b = CareerState.Buyers[id];
            dealPick = Mathf.Clamp(dealPick, 0, all.Count - 1);
            var o = all[dealPick];
            int most = Mathf.Min(o.count, s.Appetite(id));
            dealCount = Mathf.Clamp(dealCount, 1, most);
            if (dealEach <= 0) dealEach = s.PackPrice(o);
            dealEach = Mathf.Clamp(dealEach, 5, 9995);
            var p = CareerPaper(1100, 640, b.Name, () => BuyerTalk(id));
            CareerLine(p, say == null ? $"Bugün {s.Appetite(id)} paket daha alır. Fiyatı sen söyle." : $"“{say}”", 208, 18, 1000, say == null ? NotebookInk : NotebookRed, FontStyle.Italic, x: 0);
            DealShelf(p, id, all, () => DealPage(id));
            BuyerCard(p, id);

            void Step(float y, string name, string value, float wide, params (string text, Action act, bool can)[] keys)
            {
                NoteLabel(p, name, 78, y, 19, 90, NotebookRed, 30, FontStyle.Bold, TextAnchor.MiddleLeft);
                float left = 304 - wide / 2 - keys.Length / 2 * 60 + 30;
                for (int i = 0; i < keys.Length; i++)
                {
                    int half = keys.Length / 2;
                    float at = i < half ? left + i * 60 : 304 + wide / 2 + 30 + (i - half) * 60;
                    var act = keys[i].act;
                    Action(p, keys[i].text, y, () => { act(); DealPage(id); }, x: at, w: 54, bg: Walnut, h: 40, fontSize: 16).interactable = keys[i].can;
                }
                NoteLabel(p, value, 304, y, 26, wide, NotebookDeep, 38, FontStyle.Bold);
            }
            Step(46, "Adet", dealCount.ToString(), 90, ("−", () => dealCount--, dealCount > 1), ("+", () => dealCount++, dealCount < most));
            Step(-6, "Tanesi", Cash(dealEach), 110, ("−25", () => dealEach -= 25, dealEach > 25), ("−5", () => dealEach -= 5, dealEach > 5), ("+5", () => dealEach += 5, true), ("+25", () => dealEach += 25, true));

            // Ne der: çubuk ve söz.
            float chance = s.Chance(id, o, dealCount, dealEach);
            var word = odds[^1];
            foreach (var q in odds) if (chance >= q.at) { word = q; break; }
            Surface(p, 268, -62, 440, 22, "00000022", radius: 11, rimHex: "8A6A4066", gradient: 0);
            if (chance > .02f) { float w = Mathf.Max(22, 440 * chance); Surface(p, 48 + w / 2, -62, w, 22, word.hue + "FF", radius: 11, rimHex: "00000022", gradient: .2f); }
            NoteLabel(p, $"{Lang.T(word.word)}  ·  %{Mathf.RoundToInt(chance * 100)}", 268, -90, 18, 440, word.hue + "FF", 28, FontStyle.Bold);
            // Sabır: kalan teklif hakkı.
            NoteLabel(p, "Sabrı", 78, -124, 17, 90, NotebookRed, 26, FontStyle.Bold, TextAnchor.MiddleLeft);
            for (int i = 0; i < CareerState.BuyerTries; i++) Surface(p, 150 + i * 30, -124, 20, 20, i < s.Patience(id) ? "D8502CFF" : "00000022", radius: 10, rimHex: "8A6A4066", gradient: .2f);

            Action(p, $"Teklif et  ·  {Cash((long)dealCount * dealEach)}", -184, () => Bid(id, o), x: 268, w: 320, bg: Pine, h: 54, fontSize: 21);
            Action(p, "Vazgeç", -262, () => BuyerTalk(id), x: 268, w: 180, bg: Crimson, h: 40, fontSize: 17);
        }

        void Bid(int id, Packs o)
        {
            var s = CareerMode.State;
            var b = CareerState.Buyers[id];
            int trips = s.RecipeBook[o.recipe].trips, n = dealCount;
            var sale = s.Offer(id, o.recipe, o.grade, n, dealEach, UnityEngine.Random.value, out int paid);
            CareerMode.Save();
            switch (sale)
            {
                case Sale.Done:
                    ScreenSound.Play("para", .8f);
                    careerRunner.MoneyChanged();
                    dealEach = 0;
                    dealCount = 1;
                    CloseCareerPage();
                    CityBuyers.Current?.Taste(id, trips);
                    Handed(id);
                    Toast($"{b.Name} {n} paket aldı: {Cash(paid)}. “{Pick(liked, id + n)}”");
                    break;
                case Sale.Refused:
                    ScreenSound.Play("klik", .7f);
                    DealPage(id, refused[UnityEngine.Random.Range(0, refused.Length)]);
                    break;
                default:
                    BuyerTalk(id, sale == Sale.Fed ? "Yok, anlaşamayacağız. Bugünlük bu kadar, yarın gel." : null);
                    break;
            }
        }

        // ---------- Sipariş teslimi ----------

        internal void OrderPage(int id)
        {
            var s = CareerMode.State;
            var o = s.OrderOf(id);
            var all = s.Carry;
            if (o == null || all.Count == 0) { BuyerTalk(id); return; }
            var b = CareerState.Buyers[id];
            dealPick = Mathf.Clamp(dealPick, 0, all.Count - 1);
            // İlk açılışta uyan ilk mal seçilir.
            if (!s.Fits(o, all[dealPick])) for (int i = 0; i < all.Count; i++) if (s.Fits(o, all[i])) { dealPick = i; break; }
            var p = CareerPaper(1100, 640, b.Name, () => BuyerTalk(id));
            CareerLine(p, CityBuyers.Ask(o), 208, 18, 1000, NotebookInk, FontStyle.Italic, x: 0);
            DealShelf(p, id, all, () => OrderPage(id));
            BuyerCard(p, id);
            var pack = all[dealPick];
            bool fits = s.Fits(o, pack), late = s.OrderLate(o);
            NoteLabel(p, s.RecipeBook[pack.recipe].name, 268, 34, 26, 440, NotebookGreen, 38, FontStyle.Bold);
            NoteLabel(p, !fits ? "Bu, istediği mal değil ya da adedi yetmiyor." : late ? "Saat geçti: gelmene sevinir ama az öder." : "Tam istediği mal. Siparişe fazlasını öder.", 268, -8, 18, 440, !fits || late ? NotebookRed : NotebookInk, 30, FontStyle.Bold);
            Action(p, fits ? $"Teslim et  ·  {Cash(s.OrderPay(o, pack))}" : "Teslim et", -110, () =>
            {
                int trips = s.RecipeBook[pack.recipe].trips, pay = s.Deliver(o, pack.recipe, pack.grade);
                if (pay == 0) return;
                ScreenSound.Play("para", .8f);
                careerRunner.MoneyChanged();
                CareerMode.Save();
                CloseCareerPage();
                CityBuyers.Current?.Taste(id, trips);
                Handed(id);
                Toast($"{b.Name} siparişini aldı: {Cash(pay)}. “{(late ? "Geç oldu ama getirdin ya, sağ ol." : Pick(liked, id))}”");
            }, x: 268, w: 320, bg: Pine, h: 54, fontSize: 21).interactable = fits;
            Action(p, "Geri", -262, () => BuyerTalk(id), x: 268, w: 180, bg: Crimson, h: 40, fontSize: 17);
        }
    }
}
