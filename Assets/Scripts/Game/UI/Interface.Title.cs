using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Özel maçların sayfaları: şampiyona, koğuş, düello; bir de şampiyonanın iki kanatlı eleme tablosu.
    public sealed partial class Interface
    {
        int dare = -1; // düelloda seçilen bahsin sırası

        internal void BoutPanel(Bout kind)
        {
            var s = CareerMode.State;
            var lines = new List<(string text, string ink, FontStyle style)>();
            void Line(string text, string ink = NotebookInk, FontStyle style = FontStyle.Normal) => lines.Add((text, ink, style));
            string skill = CareerState.SkillNames[s.BoutSkill(kind)].ToLower(Turkish), time = $"Saat {s.Clock}, yaklaşık {CareerTime(s.BoutMinutes(kind))} sürer";
            bool dares = kind == Bout.Duel && s.Rival.stake == 0;
            string title = kind switch { Bout.Title => "Şehir Şampiyonası", Bout.Cell => "Koğuş Okeyi", _ => "Kâzım'la Tavla" };
            switch (kind)
            {
                case Bout.Title when s.City.begun && !s.City.over:
                    int game = s.City.game;
                    Line($"{CareerState.TitleRounds[s.City.round]}  ·  {RoomRules.GameNames[game]}", NotebookRed, FontStyle.Bold);
                    if (s.TitleReady) Line($"Rakibin {s.TitleRival}  ·  {skill}", NotebookDeep, FontStyle.Bold);
                    Line(game == RoomRules.Okey ? "Dört kişilik masada ilk iki tur atlar." : game is RoomRules.Satranc or RoomRules.Dama ? "Kazanan tur atlar, beraberlik de sana yeter." : "Kazanan tur atlar, kaybeden elenir.");
                    Line(s.City.round == 3 ? $"Kupa ve {Cash(CareerState.TitleMoney[0])} bu masada." : s.City.round == 2 ? $"Finale kalan en az {Cash(CareerState.TitleMoney[1])} alır." : "Kazanırsan ödüle bir adım daha yakınsın.", NotebookGreen);
                    Line(time, NotebookMuted);
                    break;
                case Bout.Title:
                    Line($"{RoomRules.GameNames[s.City.game]}  ·  on altı kişi, dört tur", NotebookRed, FontStyle.Bold);
                    Line(s.City.over ? $"Kupayı {s.TitleChampion} aldı." : s.City.joined ? "Kaydın var. Maçlar saat 19:00'da başlar." : $"Kayıt parası {Cash(CareerState.TitleFee)}. Maçlar 19:00'da başlar.");
                    break;
                case Bout.Cell:
                    Line("“Çaya şeker sorulmaz, okeyde taş saklanmaz.”", NotebookInk, FontStyle.Italic);
                    Line($"Dört el okey, rakipler {skill}. Burada para dönmez.", NotebookDeep, FontStyle.Bold);
                    Line(s.CellHalf ? $"İlk galibiyette cezanın yarısı geri gelir: {Cash(s.Cell.fine / 2)}" : s.Cell.tip ? "Tüyoyu da aldın, artık gönlünce oyna." : "Bir kez daha kazanırsan kaçış tüyosu alırsın.", NotebookGreen, FontStyle.Bold);
                    Line(time, NotebookMuted);
                    break;
                default:
                    Line("Tek oyun, mars yok. Kazanan ortadakini alır.");
                    Line(dares ? "Bahsi sen söyle, o kabul eder." : $"Ortada {Cash(s.Rival.stake)}, rakip {skill}", NotebookDeep, FontStyle.Bold);
                    Line($"Mahallenin %{s.RivalShare} kadarı senden yana, kazanan pay alır.", NotebookGreen);
                    Line(time, NotebookMuted);
                    break;
            }
            bool ok;
            string why;
            int[] all = CareerState.DuelStakes;
            if (dares)
            {
                // Daha önce seçilen bahse cep yetmiyorsa en küçüğü açılır.
                if (dare < 0 || s.Data.money < all[dare]) dare = 0;
                ok = s.CanDare(all[dare], out why);
            }
            else ok = s.CanSitBout(kind, out why);
            float high = 250 + lines.Count * 34 + (dares ? 58 : 0) + (ok ? 0 : 34);
            var p = CareerPaper(660, high, title, CloseCareerPage);
            float y = high / 2 - 104;
            foreach (var (text, ink, style) in lines) { CareerLine(p, text, y, 22, 560, ink, style); y -= 34; }
            if (dares)
            {
                y -= 8;
                for (int i = 0; i < all.Length; i++)
                {
                    int pick = i;
                    var b = Action(p, Cash(all[i]), y, () => { dare = pick; BoutPanel(Bout.Duel); }, x: 24 + (i - 2) * 106, w: 100, bg: i == dare ? Pine : "6B5138", h: 40, fontSize: 16);
                    b.interactable = s.Data.money >= all[i];
                }
                y -= 50;
            }
            if (!ok) CareerLine(p, why, y, 22, 560, NotebookRed, FontStyle.Bold);
            float foot = -high / 2 + 54;
            if (!ok)
            {
                bool board = kind == Bout.Title;
                if (board) Action(p, "Tabloya Bak", foot, TitlePage, x: 130, w: 210, bg: Teal, h: 44, fontSize: 18);
                Action(p, "Kapat", foot, CloseCareerPage, x: board ? -96 : 24, w: 170, bg: Crimson, h: 44, fontSize: 17);
                return;
            }
            Action(p, dares ? "Meydan Oku" : "Maça Otur", foot, () =>
            {
                if (dares && !s.Dare(all[dare])) return;
                CloseCareerPage();
                careerRunner.SitBout(kind);
            }, x: 130, w: 210, bg: Pine, h: 44, fontSize: 18);
            Action(p, "Vazgeç", foot, CloseCareerPage, x: -96, w: 170, bg: Crimson, h: 44, fontSize: 17);
        }

        // ---------- Eleme tablosu ----------

        /// <summary>On altı kişilik tablo: iki kanat ortadaki finalde buluşur.</summary>
        internal void TitlePage()
        {
            var s = CareerMode.State;
            var t = s.City;
            if (t.names.Length != CareerState.TitleSize) { Toast("Şampiyonanın kurası daha çekilmedi."); return; }
            var p = CareerPaper(1120, 716, "Şehir Şampiyonası", CloseCareerPage);
            string when = s.TitleToday ? t.over ? "bitti" : t.begun ? $"{CareerState.TitleRounds[t.round]} oynanıyor" : "bugün 19:00" : s.TitleWeek ? $"{t.day - s.Data.day} gün sonra, saat 19:00" : "bitti";
            CareerLine(p, $"{RoomRules.GameNames[t.game]}  ·  Çınaraltı Meydanı  ·  {when}", 257, 21, 900, NotebookRed, FontStyle.Bold);

            const float Wide = 158, Tall = 56;
            float Side(int m) => m < 8 ? m < 4 ? -1 : 1 : m < 12 ? m < 10 ? -1 : 1 : m < 14 ? m == 12 ? -1 : 1 : 0;
            int Round(int m) => m < 8 ? 0 : m < 12 ? 1 : m < 14 ? 2 : 3;
            float X(int m) => 16 + Side(m) * (Round(m) switch { 0 => 447, 1 => 288, 2 => 150, _ => 0 });
            float Y(int m) => Round(m) switch { 0 => 164 - m % 4 * 104, 1 => 112 - (m - 8) % 2 * 208, 2 => 8, _ => -34 };
            float W(int m) => Round(m) switch { 0 => Wide, 1 => 124, 2 => 124, _ => 160 };
            var rule = new Color(.36f, .26f, .16f, .5f);
            void Bar(float x0, float y0, float x1, float y1)
            {
                var r = Rect(p, (x0 + x1) / 2, (y0 + y1) / 2, Mathf.Max(2, Mathf.Abs(x1 - x0)), Mathf.Max(2, Mathf.Abs(y1 - y0)));
                var i = r.gameObject.AddComponent<Image>();
                i.color = rule;
                i.raycastTarget = false;
            }
            for (int m = 0; m < 12; m++)
            {
                // Dallar kutunun iç kenarından çıkıp bir üst turun kutusuna iner.
                int to = m < 8 ? 8 + m / 2 : 12 + (m - 8) / 2;
                float d = -Side(m), a = X(m) + d * W(m) / 2, b = X(to) + (m < 8 ? -d * W(to) / 2 : 0), mid = m < 8 ? (a + b) / 2 : b;
                Bar(a, Y(m), mid, Y(m));
                Bar(mid, Y(m), mid, Y(to));
                if (m < 8) Bar(mid, Y(to), b, Y(to));
            }
            for (int m = 0; m < CareerState.TitleMatches; m++)
            {
                var (a, b) = s.TitlePair(m);
                int won = t.wins.Length > m ? t.wins[m] : -1;
                bool final = m == 14, now = t.begun && !t.over && Round(m) == t.round;
                var cell = Surface(p, X(m), Y(m), W(m), final ? 66 : Tall, final ? "E8CF8CFF" : "F1E4C6FF", radius: 8, rimHex: now ? "B3261EFF" : final ? "9A6A08FF" : "8A6A4488", gradient: 0f);
                foreach (var (who, side) in new[] { (a, 1), (b, -1) })
                {
                    float y = side * (final ? 15 : 12.5f), text = y + 4; // el yazısının gözü satırın altında durur
                    bool me = t.joined && who == 0, through = won >= 0 && won == who, gone = won >= 0 && who >= 0 && won != who;
                    if (through) Surface(cell, 0, y, W(m) - 6, final ? 30 : 25, "4F8A4A55", radius: 6, rimHex: null, gradient: 0f);
                    var name = NoteLabel(cell, who < 0 ? "?" : t.names[who], 0, text, final ? 19 : 17, W(m) - 16, me ? NotebookRed : gone || who < 0 ? NotebookMuted : NotebookInk, 26, me || through ? FontStyle.Bold : FontStyle.Normal);
                    name.resizeTextForBestFit = true;
                    name.resizeTextMinSize = 11;
                    name.resizeTextMaxSize = final ? 19 : 17;
                    if (gone) name.color = new Color(name.color.r, name.color.g, name.color.b, .55f);
                }
            }
            NoteLabel(p, "FİNAL", X(14), Y(14) + 50, 18, 160, NotebookRed, 26, FontStyle.Bold);
            NoteLabel(p, "Yarı final", X(12) - 130, Y(12), 15, 130, NotebookMuted, 24);
            NoteLabel(p, "Yarı final", X(13) + 130, Y(13), 15, 130, NotebookMuted, 24);
            ScreenKit.Pic(p, "u_kupa", X(14), 136, 120, 120);
            CareerLine(p, t.over ? s.TitleChampion : "Kupanın sahibi", 58, t.over ? 23 : 17, 260, t.over ? NotebookRed : NotebookMuted, FontStyle.Bold, x: X(14));

            string[] places = { "Birinci", "İkinci", "Yarı finalistler" };
            for (int i = 0; i < 3; i++)
            {
                NoteLabel(p, places[i], 16 + (i - 1) * 190, -212, 16, 180, NotebookMuted, 24);
                NoteLabel(p, Cash(CareerState.TitleMoney[i]), 16 + (i - 1) * 190, -236, 22, 180, NotebookGreen, 30, FontStyle.Bold);
            }
            if (t.titles > 0) NoteLabel(p, $"Kupaların: {t.titles}", 440, -236, 19, 180, NotebookRed, 30, FontStyle.Bold);
            bool open = s.CanJoinTitle(out var why);
            if (!t.joined && !t.begun && s.TitleWeek)
            {
                var join = Action(p, open ? $"Kaydol, {Cash(CareerState.TitleFee)}" : why, -302, () =>
                {
                    if (!s.JoinTitle()) return;
                    careerRunner.MoneyChanged();
                    ScreenSound.Play("kazan1", .6f);
                    CareerMode.Save();
                    TitlePage();
                    Toast(s.TitleToday ? "Kaydın yapıldı. Saat 19:00'da Çınaraltı'ndaki sahnede ol." : $"Kaydın yapıldı. {t.day - s.Data.day} gün sonra Çınaraltı'ndaki sahnede ol.");
                }, x: 130, w: 250, bg: Pine, h: 44, fontSize: 18);
                join.interactable = open;
                Action(p, "Kapat", -302, CloseCareerPage, x: -116, w: 170, bg: Crimson, h: 44, fontSize: 17);
            }
            else Action(p, "Kapat", -302, CloseCareerPage, x: 16, w: 200, bg: Crimson, h: 44, fontSize: 17);
        }
    }
}
