using System;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Dükkânların telefondaki iki insan sayfası: müşteri yorumları ve işçinin derdi.
    internal sealed partial class Phone
    {
        static readonly string[] replyNames = { "", "Teşekkür ettin", "Özür diledin", "Çay ısmarladın", "Tersledin" };

        static string ReviewNote(Venue v)
        {
            int fresh = v.FreshReviews;
            return v.Reviews.Count == 0 ? "Daha kimse yazmadı" : fresh > 0 ? $"{fresh} yeni yorum, ortalama {v.ReviewScore:0.0}" : $"Ortalama {v.ReviewScore:0.0} yıldız";
        }

        void ReviewsPage(Venue v, Action back)
        {
            float at = 1;
            Paint();
            foreach (var r in v.D.reviews) r.seen = true;

            void Paint()
            {
                var c = App("Yorumlar", "D89A1E", back, note: v.Name);
                var top = c.Card(128, brown);
                ScreenKit.Rim(top, new Color(1, .84f, .55f, .35f), 18);
                if (v.Reviews.Count == 0)
                {
                    ScreenKit.Txt(top, "Daha yorum yok", 0, 18, c.Wide - 40, 34, 24, Color.white, heavy: true);
                    ScreenKit.Txt(top, "Müşteriler kalkınca arada bir gördüğünü yazar.", 0, -20, c.Wide - 40, 40, 17, soft);
                    return;
                }
                ScreenKit.Txt(top, v.ReviewScore.ToString("0.0", ScreenKit.Turkish), -c.Wide / 2 + 66, 14, 110, 66, 52, Color.white, heavy: true);
                StarLine(top, v.ReviewScore, -c.Wide / 2 + 28, -34, 17);
                // Beş yıldızdan bire dağılım.
                int n = Mathf.Min(Venue.ReviewWindow, v.Reviews.Count);
                for (int s = 5; s >= 1; s--)
                {
                    int have = 0;
                    for (int i = 0; i < n; i++) if (v.Reviews[i].stars == s) have++;
                    float y = 42 - (5 - s) * 16, w = c.Wide - 250, x = 66;
                    ScreenKit.Txt(top, s.ToString(), x - w / 2 - 14, y, 18, 18, 14, soft);
                    ScreenKit.Plate(top, x, y, w, 9, new Color(1, 1, 1, .12f), 4);
                    if (have > 0) ScreenKit.Plate(top, x - w / 2 * (1 - have / (float)n), y, w * have / n, 9, s >= 4 ? green : s == 3 ? amber : red, 4);
                }
                int pull = Mathf.RoundToInt((v.ReviewDraw - 1) * 100);
                ScreenKit.Txt(top, pull == 0 ? "Kalabalığı etkilemiyor" : pull > 0 ? $"Kalabalığa %{pull} katkı" : $"Kalabalıktan %{-pull} götürüyor", 60, -46, c.Wide - 200, 24, 15, pull > 0 ? green : pull < 0 ? red : soft, TextAnchor.MiddleCenter, true);
                foreach (var review in v.Reviews) One(c, review);
                c.Scroll.verticalNormalizedPosition = at;
                keep = c.Scroll;
            }

            void One(Column c, ReviewData r)
            {
                bool open = r.answer == 0;
                string text = v.ReviewText(r);
                int lines = 1 + text.Length / 44;
                string reply = open ? null : $"{replyNames[r.answer]}. “{r.reply}”";
                float words = lines * 23 + 6, said = open ? 0 : (1 + reply.Length / 48) * 20 + 4, high = 62 + words + (open ? 54 : said + 14);
                var row = c.Card(high, r.seen ? card : ScreenKit.Hex("2A2F55"));
                float top = high / 2;
                Face(row, r.who, Hue(r.who), -c.Wide / 2 + 36, top - 32, 44);
                ScreenKit.Txt(row, r.who, 14, top - 21, c.Wide - 140, 26, 19, Color.white, TextAnchor.MiddleLeft, true);
                int ago = S.Data.day - r.day;
                ScreenKit.Txt(row, $"{(ago == 0 ? "bugün" : ago == 1 ? "dün" : ago + " gün önce")} {r.minute / 60 % 24:00}:{r.minute % 60:00}", 14, top - 43, c.Wide - 140, 22, 14, soft, TextAnchor.MiddleLeft);
                StarLine(row, r.stars, c.Wide / 2 - 104, top - 24, 17);
                if (r.stars != r.first) ScreenKit.Txt(row, $"{r.first} idi", c.Wide / 2 - 56, top - 45, 90, 20, 13, r.stars > r.first ? green : red, TextAnchor.MiddleRight);
                ScreenKit.Txt(row, text, 0, top - 60 - words / 2, c.Wide - 36, words, 17, new Color(1, 1, 1, .92f), TextAnchor.UpperLeft);
                if (!open)
                {
                    ScreenKit.Txt(row, reply, 0, -high / 2 + 12 + said / 2, c.Wide - 36, said, 15, r.stars >= r.first ? green : red, TextAnchor.MiddleLeft);
                    return;
                }
                var kinds = r.stars > 3 ? new[] { (ReviewReply.Thank, "Teşekkür et", leaf), (ReviewReply.Scold, "Laf at", dull) }
                    : new[] { (ReviewReply.Sorry, "Özür dile", ScreenKit.Hex("3A5AA8")), (ReviewReply.Treat, $"Çay ısmarla {ScreenKit.Cash(Venue.ReviewTreat)}", leaf), (ReviewReply.Scold, "Tersle", wine) };
                float room = c.Wide - 28, x = -room / 2;
                foreach (var (how, label, hue) in kinds)
                {
                    float w = kinds.Length == 2 ? room / 2 : how == ReviewReply.Treat ? room * .46f : room * .27f;
                    var kind = how;
                    ScreenKit.Btn(row, x + w / 2, -high / 2 + 28, w - 8, 38, label, hue, () =>
                    {
                        if (!v.AnswerReview(r, kind, out var why)) { Snack(why, true); return; }
                        Spent();
                        ScreenSound.Play(r.stars >= r.first ? "kazan0" : "tik", .6f);
                        at = keep ? keep.verticalNormalizedPosition : 1;
                        Paint();
                    }, 15, 13);
                    x += w;
                }
            }
        }

        // ---------- İşçinin derdi ----------

        static Color BondHue(int bond) => bond >= Venue.LoyalBond ? green : bond >= 50 ? ScreenKit.Hex("8FD06A") : bond >= 30 ? amber : red;

        void CrewPage(Venue v, WorkerData w, Action back)
        {
            var c = App(w.name, "C2557A", back, note: $"{VenueStaff.JobNames[w.job]}, {Venue.BondName(w.bond).ToLower(ScreenKit.Turkish)}");
            var top = c.Card(196, card);
            Face(top, w.name, Hue(VenueStaff.JobNames[w.job]), 0, 46, 84);
            ScreenKit.Txt(top, "“" + Venue.TroubleLine(w) + "”", 0, -46, c.Wide - 44, 92, 20, Color.white);
            var answers = v.TroubleAnswers(w);
            for (int i = 0; i < answers.Length; i++)
            {
                int pick = i;
                var a = answers[i];
                bool can = a.Cost <= S.Money;
                var slot = c.Empty(74);
                ScreenKit.Btn(slot, 0, 0, c.Wide, 66, "", can ? i == 0 ? leaf : i == answers.Length - 1 ? wine : ScreenKit.Hex("3A5AA8") : dull, () =>
                {
                    if (!can) { Snack("Paran yetmiyor.", true); return; }
                    int was = w.bond;
                    string says = v.AnswerTrouble(w, pick);
                    if (says == null) return;
                    Spent();
                    ScreenSound.Play(w.bond >= was ? "kazan0" : "tik", .6f);
                    After(says, was);
                }, 19, 18);
                ScreenKit.Txt(slot, a.Label, 0, 11, c.Wide - 40, 30, 19, Color.white, heavy: true).raycastTarget = false;
                string cost = a.Cost > 0 ? ScreenKit.Cash(a.Cost) : "Bedava";
                if (a.Leave > 0) cost += $"  ·  {a.Leave} gün izinli";
                ScreenKit.Txt(slot, cost, 0, -15, c.Wide - 40, 24, 15, new Color(1, 1, 1, .8f)).raycastTarget = false;
            }
            c.Line($"Dinlenmeyen işçi {Venue.TroubleDays} günde içine atar, bağlılığı düşer.", 44, 15, soft, TextAnchor.MiddleCenter);

            void After(string says, int was)
            {
                var d = App(w.name, "C2557A", back, note: VenueStaff.JobNames[w.job]);
                var talk = d.Card(236, card);
                Face(talk, w.name, Hue(VenueStaff.JobNames[w.job]), 0, 64, 84);
                ScreenKit.Txt(talk, "“" + says + "”", 0, -14, d.Wide - 44, 64, 20, Color.white);
                Bond(talk, w, 0, -74, d.Wide - 80);
                int by = w.bond - was;
                ScreenKit.Txt(talk, !v.D.staff.Contains(w) ? "İşten ayrıldı" : by == 0 ? "" : $"Bağlılık {(by > 0 ? "+" : "")}{by}", 0, -98, d.Wide - 60, 24, 16, by >= 0 ? green : red, heavy: true);
                var slot = d.Empty(66);
                ScreenKit.Btn(slot, 0, 0, d.Wide, 58, "Tamam", leaf, back, 21, 18);
            }
        }

        // Bağlılık çubuğu: yüreğiyle birlikte.
        static void Bond(Transform p, WorkerData w, float x, float y, float wide)
        {
            ScreenKit.Txt(p, "♥", x - wide / 2 + 6, y + 1, 20, 22, 16, BondHue(w.bond));
            float room = wide - 24, x0 = x + 12;
            ScreenKit.Plate(p, x0, y, room, 9, new Color(1, 1, 1, .14f), 4);
            if (w.bond > 2) ScreenKit.Plate(p, x0 - room / 2 * (1 - w.bond / 100f), y, room * w.bond / 100f, 9, BondHue(w.bond), 4);
        }
    }
}
