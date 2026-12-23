using System;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Mekânlarım'ın kahvehane sayfaları: turnuva, maç yayını, ünlü müdavimler ve gizli kat.
    internal sealed partial class Phone
    {
        static readonly Color night = ScreenKit.Hex("161B2F"), goldInk = ScreenKit.Hex("F0C050");

        static string Hour(int minute) => $"{minute / 60 % 24:00}:{minute % 60:00}";

        static int StarCount(Venue v)
        {
            int n = 0;
            for (int i = 0; i < VenueStars.All.Length; i++) if (v.Signed(i)) n++;
            return n;
        }

        // Yan yana seçim düğmeleri.
        static void Choices(Column c, string[] names, int on, string hue, Action<int> pick, int perRow = 3)
        {
            for (int from = 0; from < names.Length; from += perRow)
            {
                int n = Mathf.Min(perRow, names.Length - from);
                var row = c.Empty(48, 6);
                float w = c.Wide / perRow;
                for (int i = 0; i < n; i++)
                {
                    int id = from + i;
                    ScreenKit.Btn(row, (i - (perRow - 1) / 2f) * w, 0, w - 8, 44, names[id], id == on ? ScreenKit.Hex(hue) : ScreenKit.Hex("2A3354"), () => pick(id), 17, 14);
                }
            }
        }

        // ---------- Turnuva ----------

        int cupGame, cupFee, cupExtra;
        bool cupJoin = true;

        void CupPage(Venue v, Action back)
        {
            Action again = () => CupPage(v, back);
            var cup = v.Cup;
            if (v.CupPlanned)
            {
                var d = App("Turnuva", "B8892E", back, note: v.CupOn ? $"{Venue.CupRounds[cup.round]} oynanıyor" : $"{(cup.day == S.Data.day ? "Bu akşam" : "Yarın akşam")} {Hour(Venue.CupStart)}");
                Prize(d, cup.game, v.CupPot);
                if (v.CupReady) d.Line($"Sıra sende: rakibin {v.CupRival}. Sana bir masa ayrıldı; boş masanın başına geç, “Turnuva” yazan düğmeye bas.", 54, 17, green, TextAnchor.MiddleCenter, true);
                else if (v.CupAlive) d.Line("Turu geçtin. Öteki maçlar bitince sıradaki rakibin belli olur.", 46, 16, soft, TextAnchor.MiddleCenter);
                Bracket(d, v);
                tick = Watch(() => (cup.round, cup.mine, cup.over, cup.started), again);
                return;
            }
            var c = App("Turnuva", "B8892E", back, note: "Sekiz kişi, üç tur, tek kupa");
            int day = v.Minute < 18 * 60 ? 0 : 1;
            long pot = Venue.CupFees[cupFee] * (long)Venue.CupSize + Venue.CupExtras[cupExtra];
            Prize(c, Venue.CupGames[cupGame], pot);
            c.Title("Oyun");
            Choices(c, Array.ConvertAll(Venue.CupGames, g => RoomRules.GameNames[g]), cupGame, "B8892E", i => { cupGame = i; again(); });
            c.Title("Katılım parası");
            Choices(c, Array.ConvertAll(Venue.CupFees, f => ScreenKit.Cash(f)), cupFee, "B8892E", i => { cupFee = i; again(); });
            c.Title("Ödüle senden");
            Choices(c, Array.ConvertAll(Venue.CupExtras, f => f == 0 ? "Yok" : ScreenKit.Cash(f)), cupExtra, "B8892E", i => { cupExtra = i; again(); });
            c.Title("Sen");
            Choices(c, new[] { "Ben de oynarım", "Yalnız ev sahibiyim" }, cupJoin ? 0 : 1, "B8892E", i => { cupJoin = i == 0; again(); }, 2);
            long cost = Venue.CupExtras[cupExtra] + (cupJoin ? Venue.CupFees[cupFee] : 0);
            ScreenKit.Btn(c.Empty(70), 0, 0, c.Wide, 60, $"{(day == 0 ? "Bu akşama" : "Yarına")} duyur" + (cost > 0 ? $"   {ScreenKit.Cash(cost)}" : ""), S.Money >= cost ? leaf : dull, () =>
            {
                if (!v.PlanCup(Venue.CupGames[cupGame], Venue.CupFees[cupFee], Venue.CupExtras[cupExtra], cupJoin, out var why)) { Snack(why, true); return; }
                Spent();
                ScreenSound.Play("kazan1", .6f);
                again();
                Snack("Duyuru meydana asıldı.");
            }, 21, 18);
            c.Line("Turnuva akşamı salon yarı yarıya daha kalabalık olur. İki turnuva arasında iki gün geçmeli.", 52, 16, soft, TextAnchor.MiddleCenter);
        }

        static void Prize(Column c, int game, long pot)
        {
            var (first, second, house) = Venue.CupShares(pot);
            var top = c.Card(148, ScreenKit.Hex("4A3410"));
            ScreenKit.Rim(top, new Color(1, .84f, .4f, .45f), 18);
            ScreenKit.Txt(top, RoomRules.GameNames[game] + " Turnuvası", 0, 48, c.Wide - 40, 32, 23, Color.white, heavy: true);
            ScreenKit.Txt(top, ScreenKit.Cash(pot), 0, 8, c.Wide - 40, 50, 38, goldInk, heavy: true);
            void Part(string name, long n, int col)
            {
                float x = (col - 1) * c.Wide / 3.1f;
                ScreenKit.Txt(top, name, x, -32, c.Wide / 3, 22, 15, soft);
                ScreenKit.Txt(top, ScreenKit.Cash(n), x, -53, c.Wide / 3, 24, 18, Color.white, heavy: true);
            }
            Part("Birinci", first, 0); Part("İkinci", second, 1); Part("Mekân", house, 2);
        }

        // Eleme tablosu: soldan sağa üç tur, aralarında bağ çizgileri.
        static void Bracket(Column c, Venue v)
        {
            var cup = v.Cup;
            const float Hi = 372;
            var g = c.Card(Hi, card);
            float w = (c.Wide - 44) / 3, x0 = -c.Wide / 2 + 14 + w / 2;
            float Y(int m) => m < 4 ? Hi / 2 - 72 - m * 82 : m < 6 ? Hi / 2 - 113 - (m - 4) * 164 : Hi / 2 - 195;
            float X(int m) => x0 + (m < 4 ? 0 : m < 6 ? 1 : 2) * (w + 8);
            for (int r = 0; r < 3; r++) ScreenKit.Txt(g, Venue.CupRounds[r], x0 + r * (w + 8), Hi / 2 - 20, w, 24, 15, r == cup.round && cup.started ? goldInk : soft, heavy: true);
            var link = new Color(1, 1, 1, .22f);
            for (int m = 0; m < 6; m++)
            {
                int to = m < 4 ? 4 + m / 2 : 6;
                float xa = X(m) + w / 2, xb = X(to) - w / 2, mid = (xa + xb) / 2;
                ScreenKit.Plate(g, (xa + mid) / 2, Y(m), mid - xa, 2, link, 0);
                ScreenKit.Plate(g, mid, (Y(m) + Y(to)) / 2, 2, Mathf.Abs(Y(m) - Y(to)), link, 0);
                ScreenKit.Plate(g, (mid + xb) / 2, Y(to), xb - mid, 2, link, 0);
            }
            for (int m = 0; m < 7; m++)
            {
                var (a, b) = v.CupPair(m);
                ScreenKit.Plate(g, X(m), Y(m), w, 68, ScreenKit.Hex("222A48"), 10);
                foreach (var (who, side) in new[] { (a, 1), (b, -1) })
                {
                    bool won = who >= 0 && cup.wins[m] == who, out_ = who >= 0 && cup.wins[m] >= 0 && !won, me = cup.joined && who == 0;
                    if (won) ScreenKit.Plate(g, X(m), Y(m) + side * 16, w - 6, 29, ScreenKit.Hex("2F6A3E"), 7);
                    var t = ScreenKit.Txt(g, who < 0 ? "?" : cup.names[who], X(m), Y(m) + side * 16, w - 14, 28, 14, me ? goldInk : out_ ? new Color(1, 1, 1, .38f) : who < 0 ? soft : Color.white, TextAnchor.MiddleLeft, me || won);
                    t.resizeTextForBestFit = true;
                    t.resizeTextMinSize = 9;
                    t.resizeTextMaxSize = 14;
                }
            }
        }

        // İzlenen değer değişince sayfayı yeniler.
        static Action Watch<T>(Func<T> read, Action changed)
        {
            var was = read();
            return () => { if (!EqualityComparer<T>.Default.Equals(was, read())) { was = read(); changed(); } };
        }

        // ---------- Maç yayını ----------

        static string MatchNote(Venue v)
        {
            if (!v.HasScreen) return "Önce dev ekran ya da perde al";
            if (v.Airing is { } on) return $"Canlı: {MatchDay.Teams[on.Home]} {v.GoalsHome} - {v.GoalsAway} {MatchDay.Teams[on.Away]}";
            foreach (var m in MatchDay.From(S.Data.day, 7)) if (v.HasRight(m.Id) && v.D.clock < m.Starts) return $"Sırada {m.Title}, {(m.Day == S.Data.day ? "bugün" : m.Day == S.Data.day + 1 ? "yarın" : Weekday(m.Day))} {Hour(m.Minute)}";
            return "Bu haftanın maçları satışta";
        }

        static string Weekday(int day) => new[] { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar" }[day % 7];

        void MatchPage(Venue v, Action back)
        {
            Action again = () => MatchPage(v, back);
            var c = App("Maç Yayını", "D0453A", back, note: v.HasScreen ? "Yayını alınan maç kendiliğinden ekrana gelir" : "Ekranın yok");
            if (!v.HasScreen)
            {
                var need = c.Card(92, ScreenKit.Hex("4A1E26"));
                ScreenKit.Txt(need, "Maç göstermek için dev ekran ya da dev perde gerekir.", -54, 0, c.Wide - 160, 60, 17, Color.white, TextAnchor.MiddleLeft);
                ScreenKit.Btn(need, c.Wide / 2 - 66, 0, 108, 46, "Donanım", ScreenKit.Hex("5A6A8A"), () => GearPage(v, again), 17, 15);
            }
            if (v.Airing is { } on)
            {
                var live = c.Card(128, ScreenKit.Hex("14442A"));
                ScreenKit.Rim(live, new Color(.5f, 1, .65f, .4f), 18);
                ScreenKit.Txt(live, "CANLI", 0, 44, 120, 24, 16, red, heavy: true);
                ScreenKit.Txt(live, MatchDay.Teams[on.Home], -c.Wide / 4 - 24, 4, c.Wide / 2 - 70, 34, 19, Color.white, heavy: true);
                ScreenKit.Txt(live, MatchDay.Teams[on.Away], c.Wide / 4 + 24, 4, c.Wide / 2 - 70, 34, 19, Color.white, heavy: true);
                var score = ScreenKit.Txt(live, "", 0, 4, 110, 48, 36, goldInk, heavy: true);
                var min = ScreenKit.Txt(live, "", 0, -38, 160, 24, 16, soft);
                tick = () =>
                {
                    score.text = $"{v.GoalsHome} - {v.GoalsAway}";
                    float at = v.D.clock - on.Starts;
                    min.text = at < 47 ? $"{Mathf.Max(1, (int)at)}. dakika" : at < 62 ? "Devre arası" : $"{Mathf.Min(90, (int)at - 15)}. dakika";
                    if (v.Airing == null) { tick = null; again(); }
                };
                tick();
            }
            int day = -1;
            foreach (var m in MatchDay.From(S.Data.day, 7))
            {
                bool past = v.D.clock > m.Starts + MatchDay.Length - 20, own = v.HasRight(m.Id);
                if (past) continue;
                if (m.Day != day) { day = m.Day; c.Title(day == S.Data.day ? "Bugün" : day == S.Data.day + 1 ? "Yarın" : Weekday(day)); }
                var row = c.Card(88, m.Grade == 2 ? ScreenKit.Hex("3A1E3E") : card, null, 8);
                if (m.Grade == 2) ScreenKit.Rim(row, new Color(1, .7f, 1, .35f), 18);
                ScreenKit.Txt(row, Hour(m.Minute), -c.Wide / 2 + 42, 0, 66, 30, 21, Color.white, heavy: true);
                ScreenKit.Txt(row, m.Title, -19, 18, c.Wide - 206, 28, 18, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, $"{MatchDay.GradeNames[m.Grade]}, müşteri %{Mathf.RoundToInt((m.Pull - 1) * 100)} artar", -19, -14, c.Wide - 206, 24, 14, m.Grade == 2 ? ScreenKit.Hex("FFB0F0") : soft, TextAnchor.MiddleLeft);
                if (own) { ScreenKit.Txt(row, "✓ Senin", c.Wide / 2 - 62, 0, 108, 30, 18, green, heavy: true); continue; }
                int id = m.Id;
                ScreenKit.Btn(row, c.Wide / 2 - 62, 0, 104, 46, ScreenKit.Cash(m.Price), v.HasScreen && S.Money >= m.Price ? leaf : dull, () =>
                {
                    if (!v.BuyRight(id, out var why)) { Snack(why, true); return; }
                    Spent();
                    ScreenSound.Play("para");
                    again();
                    Snack($"{new MatchDay(id).Title} yayını senin.");
                }, 17, 15);
            }
            c.Line("Derbi akşamı başka yerde oynanıyorsa salonun boşalır; yayını sende olursa kapıda kuyruk olur.", 52, 16, soft, TextAnchor.MiddleCenter);
        }

        // ---------- Ünlü müdavimler ----------

        void StarsPage(Venue v, Action back)
        {
            var c = App("Ünlü Müdavimler", "C8941A", back, note: $"{StarCount(v)} / {VenueStars.All.Length} imzalı fotoğraf");
            for (int i = 0; i < VenueStars.All.Length; i++)
            {
                var s = VenueStars.All[i];
                bool signed = v.Signed(i), due = v.StarTonight == i;
                var row = c.Card(112, due ? ScreenKit.Hex("4A3410") : card);
                if (due) ScreenKit.Rim(row, new Color(1, .84f, .4f, .5f), 18);
                if (signed || due) Thing(row, DecorKit.Photo(i), -c.Wide / 2 + 50, 0, 80);
                else
                {
                    var blank = ScreenKit.Plate(row, -c.Wide / 2 + 50, 0, 80, 80, night, 18);
                    ScreenKit.Txt(blank.transform, "?", 0, 0, 78, 78, 40, soft, heavy: true);
                }
                ScreenKit.Txt(row, signed || due ? s.Name : "Henüz tanışmadın", 46, 30, c.Wide - 132, 30, 20, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, Cap(s.Job), 46, 4, c.Wide - 132, 24, 16, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, due ? v.StarInside ? "Şu an içeride!" : $"Bu akşam gelebilir, {VenueMenu.All[s.Wish].Name.ToLower(ScreenKit.Turkish)} ister" : signed ? $"Fotoğrafı duvarda. En sevdiği {VenueMenu.All[s.Wish].Name.ToLower(ScreenKit.Turkish)}" : "Puanın 2,8'i geçince uğrayabilir",
                    46, -26, c.Wide - 132, 34, 15, due ? goldInk : signed ? green : soft, TextAnchor.MiddleLeft, due);
            }
            c.Line("Ünlü gelince boş masa ve sevdiği şey hazır olmalı. Memnun ayrılırsa imzalı fotoğraf bırakır, ünün artar ve iki saat salon dolar taşar.", 70, 16, soft, TextAnchor.MiddleCenter);
        }

        static string Cap(string s) => char.ToUpper(s[0], ScreenKit.Turkish) + s.Substring(1);

        // ---------- Gizli kat ----------

        void DenPage(Venue v, Action back)
        {
            Action again = () => DenPage(v, back);
            var d = v.D;
            if (!v.HasDen)
            {
                var g = v.Spec.Grow[Venue.DenGrow];
                var n = App("Gizli Kat", "5A1420", back, note: "Bu işin dönüşü zor");
                var top = n.Card(190, ScreenKit.Hex("2E0C14"));
                ScreenKit.Rim(top, new Color(1, .4f, .4f, .35f), 18);
                ScreenKit.Txt(top, "Kitaplığın arkasındaki merdiven", 0, 62, n.Wide - 40, 34, 22, Color.white, heavy: true);
                ScreenKit.Txt(top, "Eski sahibi aşağıda bir mahzen bırakmış. Kumar masaları konur, para su gibi akar. Ama polis kokuyu alırsa baskın olur, ceza ve mühür gelir.", 0, 8, n.Wide - 44, 84, 17, soft);
                ScreenKit.Btn(top, 0, -62, n.Wide - 48, 50, $"Mahzeni aç   {ScreenKit.Cash(g.price)}", S.Money >= g.price ? wine : dull, () =>
                {
                    if (!v.Grow(Venue.DenGrow, out var why)) { Snack(why, true); return; }
                    Spent();
                    ScreenSound.Play("para");
                    Runner.Venues.Rebuilt(v);
                    again();
                    Snack("Kitaplık artık açılıyor.");
                }, 19, 16);
                return;
            }
            var c = App("Gizli Kat", "5A1420", back, note: v.DenShut ? $"Mühürlü, {d.denSealed - S.Data.day + 1} gün sonra açılır" : v.DenRuns ? "Aşağıda oyun dönüyor" : d.denOn ? "Akşam sekizde açılır" : "Kapalı");
            var card1 = c.Card(172, ScreenKit.Hex("2E0C14"));
            ScreenKit.Rim(card1, new Color(1, .4f, .4f, .35f), 18);
            var sum = BigNumber.On(card1, -c.Wide / 2 + 22, 48, 36, align: -1, room: c.Wide - 180);
            ScreenKit.Txt(card1, "bugün aşağıdan", -c.Wide / 2 + 92, 14, 150, 22, 15, soft, TextAnchor.MiddleLeft);
            var info = ScreenKit.Txt(card1, "", c.Wide / 4 + 6, 36, c.Wide / 2 - 40, 60, 17, Color.white, TextAnchor.MiddleRight);
            ScreenKit.Btn(card1, 0, -46, c.Wide - 48, 52, d.denOn ? "Gizli katı kapat" : "Gizli katı aç", d.denOn ? dull : v.DenShut ? dull : wine, () =>
            {
                if (!v.SwitchDen(!d.denOn, out var why)) { Snack(why, true); return; }
                Runner.Touched();
                again();
            }, 20, 16);
            c.Title("Bahis boyu");
            Choices(c, Venue.DenTiers, d.denTier, "A02030", i => { v.SetDenTier(i); Runner.Touched(); again(); });
            c.Line($"Oyuncu başına saatte yaklaşık {ScreenKit.Cash(Venue.DenStakes[d.denTier] * 60)} gelir. Baskında yakalanırsan {ScreenKit.Cash(Venue.DenFines[d.denTier])} ceza ve iki gün mühür.", 52, 15, soft, TextAnchor.MiddleCenter);
            // Polisin ilgisi.
            var heat = c.Card(104, card);
            ScreenKit.Txt(heat, "Polisin ilgisi", -c.Wide / 4 + 12, 30, c.Wide / 2 - 20, 26, 18, Color.white, TextAnchor.MiddleLeft, true);
            var mood = ScreenKit.Txt(heat, "", c.Wide / 4 - 12, 30, c.Wide / 2 - 20, 26, 17, soft, TextAnchor.MiddleRight, true);
            ScreenKit.Plate(heat, 0, 2, c.Wide - 40, 14, new Color(1, 1, 1, .12f), 7);
            var fill = ScreenKit.Plate(heat, 0, 2, 14, 14, green, 7);
            var odds = ScreenKit.Txt(heat, "", 0, -28, c.Wide - 40, 26, 15, soft, TextAnchor.MiddleLeft);
            void Need(string name, string note, bool ok, string verb, Action go)
            {
                var row = c.Card(74, night, null, 8);
                ScreenKit.Txt(row, ok ? "✓" : "!", -c.Wide / 2 + 30, 0, 40, 44, 26, ok ? green : amber, heavy: true);
                ScreenKit.Txt(row, name, -14, 13, c.Wide - 190, 26, 18, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, note, -14, -13, c.Wide - 190, 24, 14, soft, TextAnchor.MiddleLeft);
                if (verb != null) ScreenKit.Btn(row, c.Wide / 2 - 58, 0, 96, 42, verb, ScreenKit.Hex("3A5AA8"), go, 16, 14);
            }
            int dealers = 0;
            foreach (var w in d.staff) if (w.job == (int)StaffJob.Dealer) dealers++;
            c.Title("Hazırlık");
            Need($"{v.DenTables} kumar masası", v.DenTables == 0 ? "Aşağıdayken Düzenle'den koyulur" : $"En çok {Venue.MaxDenTables} masa sığar", v.DenTables > 0, null, null);
            Need($"{dealers} krupiye", $"Biri iki masaya bakar, {Mathf.Min(v.DenTables, dealers * 2)} masa döner", dealers * 2 >= v.DenTables && dealers > 0, "Ara", () => StaffPage(v, again, true));
            Need(v.HasJob(StaffJob.Lookout) ? "Gözcü kapıda" : "Gözcü yok", v.HasJob(StaffJob.Lookout) ? "Polisi uzaktan görür, ilgi yavaş artar" : "Sirenden önce haberin olmaz", v.HasJob(StaffJob.Lookout), v.HasJob(StaffJob.Lookout) ? null : "Ara", () => StaffPage(v, again, true));
            c.Line("Polis gelirken merdivenin ağzındaki pirinç kolu çek: masalar okey masasına döner, bir şey bulamazlar.", 54, 16, amber, TextAnchor.MiddleCenter);
            float full = c.Wide - 40;
            tick = () =>
            {
                sum.Value = (d.today.den < 0 ? "-" : "") + ScreenKit.Cash(Math.Abs(d.today.den));
                info.text = v.DenRuns ? $"{v.DenGuests} oyuncu\n{v.DenServed} masa dönüyor" : v.Raided ? "Polis aşağıda" : d.denHidden ? "Masalar gizli" : "Şu an oyun yok";
                float k = Mathf.Clamp01(d.heat / 100), w = Mathf.Max(14, full * k);
                fill.rectTransform.sizeDelta = new Vector2(w, 14);
                fill.rectTransform.anchoredPosition = new Vector2(-full / 2 + w / 2, 2);
                fill.color = k < .3f ? green : k < .6f ? amber : red;
                mood.text = k < .15f ? "Kimsenin haberi yok" : k < .3f ? "Bir iki laf dolaşıyor" : k < .6f ? "Gözleri üstünde" : "Her an gelebilirler";
                odds.text = $"Bu gece baskın olasılığı %{v.RaidChance}. Sen yokken gizlenme %{v.AutoHide}.";
            };
            tick();
        }
    }
}
