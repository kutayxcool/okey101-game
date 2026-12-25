using System;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Rakipler: şehir şampiyonasının kaydı ile Parlak Kâzım'la süren mahalle yarışı.
    internal sealed partial class Phone
    {
        const string rivalTone = "C23350";

        bool RivalNews => S.CanJoinTitle(out _) || S.TitleReady || S.RivalPending != RivalMove.None || S.RivalHere && S.Rival.ready;

        internal void RivalsApp()
        {
            var c = App("Rakipler", rivalTone, Home, note: S.TitleReady ? "Şampiyonada sıra sende" : S.RivalPending != RivalMove.None ? "Kâzım cevap bekliyor" : "Şampiyona ve mahalle yarışı");
            c.Title("Şehir şampiyonası");
            TitleCard(c);
            if (S.Rival.day >= 0)
            {
                c.Title(CareerState.RivalName);
                RivalCard(c);
            }
            else c.Line("Kendi kıraathaneni açınca mahallede gözü olanlar da çıkar.", 50, 16, soft, TextAnchor.MiddleCenter);
            tick = Watch(() => (S.City.joined, S.City.begun, S.City.round, S.City.mine, S.City.over, S.Rival.move, S.RivalShare, S.Rival.ready, S.Rival.stake), RivalsApp);
        }

        void TitleCard(Column c)
        {
            var t = S.City;
            var top = c.Card(172, ScreenKit.Hex("4A3410"));
            ScreenKit.Rim(top, new Color(1, .84f, .4f, .45f), 18);
            ScreenKit.Pic(top, "u_kupa", c.Wide / 2 - 58, 18, 92, 92);
            float wide = c.Wide - 150;
            void Text(string text, float y, int size, Color color, bool heavy = false) => ScreenKit.Txt(top, text, -56, y, wide, 34, size, color, TextAnchor.MiddleLeft, heavy);
            int left = (S.TitleWeek ? t.day : S.NextTitle) - S.Data.day;
            Text(S.TitleWeek ? RoomRules.GameNames[t.game] : "Sıradaki şampiyona", 58, 23, Color.white, true);
            Text(ScreenKit.Cash(CareerState.TitleMoney[0]), 22, 32, goldInk, true);
            Text(left == 0 ? "Bugün 19:00, Çınaraltı Meydanı" : left == 1 ? "Yarın 19:00, Çınaraltı Meydanı" : $"{left} gün sonra, Çınaraltı Meydanı", -12, 16, soft);
            string state = !S.TitleWeek ? "Kayıtlar beş gün kala açılır." : t.over ? $"Kupa {S.TitleChampion} adına yazıldı."
                : S.TitleReady ? $"{CareerState.TitleRounds[t.round]}: rakibin {S.TitleRival}" : t.joined && t.mine < 0 ? "Bu ay elendin." : t.begun ? $"{CareerState.TitleRounds[t.round]} oynanıyor" : t.joined ? $"Kaydın tamam. İlk rakibin {S.TitleRival}" : "On altı kişi, dört tur. Kayıtlar açık.";
            ScreenKit.Txt(top, state, 0, -56, c.Wide - 36, 40, 17, S.TitleReady ? green : Color.white, TextAnchor.MiddleLeft, true);
            if (!S.TitleWeek) return;
            var row = c.Empty(60);
            bool join = !t.joined && !t.begun && !t.over;
            float half = join ? c.Wide / 2 : c.Wide;
            ScreenKit.Btn(row, join ? -half / 2 : 0, 0, half - 8, 54, "Eşleşmeler", ScreenKit.Hex("2A3354"), () => Runner.Ui.TitlePage(), 19, 16);
            if (join) ScreenKit.Btn(row, half / 2, 0, half - 8, 54, $"Kaydol  {ScreenKit.Cash(CareerState.TitleFee)}", S.Money >= CareerState.TitleFee ? leaf : dull, () =>
            {
                if (!S.CanJoinTitle(out var why)) { Snack(why, true); return; }
                S.JoinTitle();
                Spent();
                Runner.TitleTurned?.Invoke();
                ScreenSound.Play("kazan1", .6f);
                RivalsApp();
                Snack("Kaydın yapıldı.");
            }, 19, 16);
        }

        void RivalCard(Column c)
        {
            var r = S.Rival;
            if (r.beaten)
            {
                c.Line(r.partner ? $"Artık ortaksınız: her sabah {ScreenKit.Cash(CareerState.RivalIncome)} payın gelir." : "Dükkânı sana bırakıp gitti. Sokakta tek çaycı sensin.", 56, 17, Color.white, TextAnchor.MiddleCenter);
                return;
            }
            // Mahallenin payı: solda biz, sağda o.
            var bar = c.Card(136, card);
            float w = c.Wide - 36, mine = Mathf.Round(w * S.RivalShare / 100f);
            var own = S.VenueOf(VenueKind.Kiraathane);
            ScreenKit.Txt(bar, own != null ? own.Name : "Sen", -w / 4, 46, w / 2, 26, 17, green, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(bar, "Parlak", w / 4, 46, w / 2, 26, 17, red, TextAnchor.MiddleRight, true);
            ScreenKit.Plate(bar, 0, 14, w, 24, ScreenKit.Hex("B32A3A"), 12);
            ScreenKit.Plate(bar, -w / 2 + mine / 2, 14, mine, 24, ScreenKit.Hex("2F9A5A"), 12);
            float goal = -w / 2 + w * CareerState.RivalGivesUp / 100f;
            ScreenKit.Plate(bar, goal, 14, 3, 34, goldInk, 0);
            ScreenKit.Txt(bar, $"%{S.RivalShare}", -w / 2 + 30, 14, 60, 24, 16, Color.white, heavy: true);
            ScreenKit.Txt(bar, r.ready ? "Pes etti. Dükkânının kapısında seninle konuşmak istiyor." : $"Payın %{CareerState.RivalGivesUp} olursa pes eder. Temiz, dolu ve beğenilen dükkân payını her gün artırır.", 0, -34, w, 48, 16, r.ready ? green : soft);

            var move = S.RivalPending;
            if (move != RivalMove.None)
            {
                string ask = $"“{Parlak.Ask(S)}”";
                var box = c.Card(74, ScreenKit.Hex("3A1A26"));
                ScreenKit.Plate(box, -c.Wide / 2 + 5, 0, 5, 50, ScreenKit.Hex(rivalTone), 2);
                ScreenKit.Txt(box, ask, 6, 0, c.Wide - 44, 64, 17, Color.white, TextAnchor.MiddleLeft);
                var all = S.RivalAnswers();
                for (int i = 0; i < all.Length; i++)
                {
                    int pick = i;
                    ScreenKit.Btn(c.Empty(54, 4), 0, 0, c.Wide, 50, all[i].Label + (all[i].Cost > 0 ? $"   {ScreenKit.Cash(all[i].Cost)}" : ""), S.Money < all[i].Cost ? dull : i == all.Length - 1 ? ScreenKit.Hex("2A3354") : leaf, () =>
                    {
                        bool done = S.AnswerRival(pick, out var reply);
                        if (done) { Spent(); RivalsApp(); }
                        if (reply != "") Snack(reply, !done);
                    }, 18, 14);
                }
            }
            if (r.ready) return;
            ScreenKit.Btn(c.Empty(60), 0, 0, c.Wide, 54, r.flyerDay == S.Data.day ? "Bugünün afişleri asıldı" : $"Mahalleye afiş as   {ScreenKit.Cash(CareerState.FlyerPrice)}", S.CanFlyer(out _) ? ScreenKit.Hex(rivalTone) : dull, () =>
            {
                if (!S.CanFlyer(out var why)) { Snack(why, true); return; }
                S.Flyer();
                Spent();
                RivalsApp();
                Snack($"Afişler asıldı. Payın %{S.RivalShare}.");
            }, 19, 16);
            c.Line(r.stake > 0 ? $"Kapısının önündeki masada tavla bekliyor: ortada {ScreenKit.Cash(r.stake)}." : r.duelDay == S.Data.day ? "Bugün tavlada kapıştınız." : "Tavlada meydan okumak için dükkânının önüne git.", 48, 16, r.stake > 0 ? goldInk : soft, TextAnchor.MiddleCenter);
            if (r.won + r.lost > 0) c.Line($"Düellolar: {r.won} sen, {r.lost} Kâzım", 30, 15, soft, TextAnchor.MiddleCenter);
        }
    }
}
