using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Rehber, mesajlar, banka, taksi, harita ve haberler.
    internal sealed partial class Phone
    {
        static string When(int day, int minute) => (day == S.Data.day ? "Bugün" : day == S.Data.day - 1 ? "Dün" : CareerState.DayNames[day % 7]) + $" {minute / 60 % 24:00}:{minute % 60:00}";

        static void Face(Transform p, string name, string hue, float x, float y, float size)
        {
            var c = ScreenKit.Plate(p, x, y, size, size, ScreenKit.Hex(hue), (int)(size / 2), .3f);
            var bits = name.Split(' ');
            string letters = name.StartsWith("Bilinmeyen") ? "?" : bits.Length > 1 ? $"{bits[0][0]}{bits[^1][0]}" : name.Substring(0, 1);
            ScreenKit.Txt(c.transform, letters, 0, 0, size, size, (int)(size * .4f), Color.white, heavy: true);
        }

        // ---------- Rehber ve arama ----------

        void ContactsApp()
        {
            var c = App("Rehber", "3A9A5A", Home);
            foreach (var who in PhoneTalk.Contacts())
            {
                var it = who;
                var row = c.Card(76, card, () => Call(it), 8);
                Face(row, it.Name, it.Color, -c.Wide / 2 + 42, 0, 54);
                ScreenKit.Txt(row, it.Name, 8, 13, c.Wide - 170, 30, 21, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, it.Note, 8, -14, c.Wide - 170, 24, 15, soft, TextAnchor.MiddleLeft);
                ScreenKit.Pic(row, "i_ahize", c.Wide / 2 - 38, 0, 46, 46);
            }
        }

        void Call(PhoneTalk.Contact who)
        {
            var p = Sheet(ContactsApp, "w" + S.Phone.paper);
            ScreenKit.Plate(p, 0, 0, W, H, new Color(.03f, .04f, .09f, .80f), 0);
            Face(p, who.Name, who.Color, 0, H / 2 - 170, 128);
            ScreenKit.Txt(p, who.Name, 0, H / 2 - 270, W - 40, 44, 32, Color.white, heavy: true);
            var state = ScreenKit.Txt(p, "Aranıyor…", 0, H / 2 - 308, W - 40, 28, 18, soft);
            var body = ScreenKit.Node(p, 0, 0, W, H, "Konuşma");
            ScreenKit.Btn(p, 0, -H / 2 + 84, 76, 76, "", ScreenKit.Hex("E8384A"), ContactsApp, radius: 38).Sound = "kapat";
            ScreenKit.Pic(p, "q_ahize", 0, -H / 2 + 80, 42, 42).transform.localRotation = Quaternion.Euler(0, 0, 135);
            StartCoroutine(Ring());

            IEnumerator Ring()
            {
                for (int i = 0; i < 2 && p; i++) { ScreenSound.Play("cal", .7f); yield return new WaitForSecondsRealtime(.95f); }
                if (!p || page != p) yield break;
                float from = Time.unscaledTime;
                tick = () => { int s = (int)(Time.unscaledTime - from); state.text = $"{s / 60:00}:{s % 60:00}"; };
                Speak(who.Call());
            }

            void Speak(PhoneTalk t)
            {
                if (!p || page != p) return;
                if (t == null) { ContactsApp(); return; }
                ScreenKit.Wipe(body);
                float h = 64 + 26 * Mathf.Ceil(t.Text.Length / 32f), y = H / 2 - 344;
                var bubble = ScreenKit.Plate(body, 0, y - h / 2, W - 44, h, ScreenKit.Hex("232A46F5"), 22);
                ScreenKit.Rim(bubble.transform, new Color(1, 1, 1, .14f), 22);
                ScreenKit.Txt(bubble.transform, t.Text, 0, 0, W - 84, h - 24, 20, Color.white, TextAnchor.MiddleLeft);
                y -= h + 18;
                float room = y + H / 2 - 146, each = Mathf.Min(60, room / Mathf.Max(1, t.Answers.Count));
                foreach (var (label, pick) in t.Answers)
                {
                    var go = pick;
                    ScreenKit.Btn(body, 0, y - each / 2, W - 60, each - 9, label, ScreenKit.Hex("2A5FD0"), () => Speak(go()), 20, 20);
                    y -= each;
                }
            }
        }

        // ---------- Mesajlar ----------

        static readonly string[] hues = { "3E8A4A", "2A62D8", "C2557A", "7A4AE0", "D8761A", "1A8A9A", "9A3A4A", "5A6A8A" };
        static string Hue(string name) { int h = 0; foreach (char c in name) h = (h * 31 + c) & 0xffff; return hues[h % hues.Length]; }

        void MailApp()
        {
            var c = App("Mesajlar", "2F9A4A", Home);
            var seen = new List<string>();
            foreach (var m in S.Phone.messages)
            {
                if (seen.Contains(m.from)) continue;
                seen.Add(m.from);
                int fresh = 0;
                foreach (var k in S.Phone.messages) if (k.from == m.from && !k.read) fresh++;
                string who = m.from;
                var row = c.Card(82, card, () => Thread(who), 8);
                Face(row, who, Hue(who), -c.Wide / 2 + 42, 0, 54);
                ScreenKit.Txt(row, who, -8, 18, c.Wide - 200, 30, 20, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, When(m.day, m.minute), c.Wide / 2 - 66, 20, 104, 22, 13, soft, TextAnchor.MiddleRight);
                var brief = ScreenKit.Txt(row, m.text, 14, -16, c.Wide - 156, 42, 15, fresh > 0 ? Color.white : soft, TextAnchor.UpperLeft, fit: false);
                brief.horizontalOverflow = HorizontalWrapMode.Wrap;
                brief.verticalOverflow = VerticalWrapMode.Truncate;
                if (fresh > 0)
                {
                    var dot = ScreenKit.Plate(row, c.Wide / 2 - 28, -16, 26, 26, ScreenKit.Hex("2FBF5A"), 13);
                    ScreenKit.Txt(dot.transform, fresh.ToString(), 0, 0, 24, 24, 15, Color.white, heavy: true);
                }
            }
            if (seen.Count == 0) c.Line("Henüz mesajın yok. Banka, müdavimler ve alacaklılar buraya yazar.", 80, 18, soft, TextAnchor.MiddleCenter);
        }

        void Thread(string who)
        {
            var c = App(who, "2F9A4A", MailApp);
            for (int i = S.Phone.messages.Count - 1; i >= 0; i--)
            {
                var m = S.Phone.messages[i];
                if (m.from != who) continue;
                m.read = true;
                c.Line(When(m.day, m.minute), 24, 14, soft, TextAnchor.MiddleCenter);
                float h = 30 + 24 * Mathf.Ceil(m.text.Length / 34f);
                var row = c.Empty(h, 12);
                var b = ScreenKit.Plate(row, -18, 0, c.Wide - 36, h, ScreenKit.Hex("27304F"), 20);
                ScreenKit.Txt(b.transform, m.text, 0, 0, c.Wide - 70, h - 16, 18, Color.white, TextAnchor.MiddleLeft);
            }
            c.Scroll.verticalNormalizedPosition = 0;
        }

        // ---------- Banka ----------

        internal void BankApp()
        {
            var c = App("Kıraathane Bank", "2456C8", Home);
            var top = c.Card(148, ScreenKit.Hex("2A5FE0"));
            var art = RoundPic.On(top, "banka", 0, 0, c.Wide, 148, 18);
            art.color = new Color(.75f, .85f, 1.2f);
            ScreenKit.Rim(top, new Color(1, 1, 1, .3f), 18);
            ScreenKit.Txt(top, "Hesabındaki para", 0, 48, c.Wide - 44, 26, 17, new Color(1, 1, 1, .85f), TextAnchor.MiddleLeft);
            BigNumber.On(top, -c.Wide / 2 + 22, 2, 42, align: -1, room: c.Wide - 44).Value = ScreenKit.Cash(S.Money);
            string rest = S.Mobile.Balance > 0 ? $"Şans Cebimde'de {ScreenKit.Cash(S.Mobile.Balance)}" : S.Chips > 0 ? $"Elinde {ScreenKit.Cash(S.Chips)} fiş" : $"TR00 0101 {1000 + S.Data.day * 7 % 9000} 0034";
            ScreenKit.Txt(top, rest, 0, -48, c.Wide - 44, 24, 15, new Color(1, 1, 1, .75f), TextAnchor.MiddleLeft);

            if (S.Joined)
            {
                var both = c.Card(118, ScreenKit.Hex("1F6B4A"));
                ScreenKit.Txt(both, "Ortak hesap", -46, 36, c.Wide - 130, 26, 17, new Color(1, 1, 1, .85f), TextAnchor.MiddleLeft);
                ScreenKit.Txt(both, ScreenKit.Cash(S.Data.kasa), 0, 6, c.Wide - 44, 34, 27, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Btn(both, -(c.Wide - 30) / 4 - 2, -34, (c.Wide - 44) / 2, 38, "Yatır", ScreenKit.Hex("2FA84A"), () => KasaPage(true), 17, 12);
                ScreenKit.Btn(both, (c.Wide - 30) / 4 + 2, -34, (c.Wide - 44) / 2, 38, "Çek", ScreenKit.Hex("12402C"), () => KasaPage(false), 17, 12);
            }
            if (S.Dirty > 0)
            {
                var under = c.Card(74, ScreenKit.Hex("5A2A1E"), () => { Close(true); Runner.Ui.WashPage(); });
                ScreenKit.Txt(under, "Kayıt dışı para", -46, 13, c.Wide - 130, 28, 19, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(under, S.WashLimit == 0 ? "Geçirecek bir kasan yok" : S.WashLeft == 0 ? "Kasalar bugünlük doldu" : $"Bugün {ScreenKit.Cash(S.WashLeft)} kasadan geçer", -46, -14, c.Wide - 130, 24, 15, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(under, ScreenKit.Cash(S.Dirty), c.Wide / 2 - 90, 0, 124, 30, 20, amber, TextAnchor.MiddleRight, true);
                ScreenKit.Txt(under, "›", c.Wide / 2 - 16, 1, 20, 34, 26, soft);
            }

            void Due(string name, string note, long owed, string hue, Action open)
            {
                var row = c.Card(74, card, open);
                ScreenKit.Plate(row, -c.Wide / 2 + 5, 0, 5, 50, ScreenKit.Hex(hue), 2);
                ScreenKit.Txt(row, name, -46, 13, c.Wide - 130, 28, 19, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, note, -46, -14, c.Wide - 130, 24, 15, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, owed > 0 ? ScreenKit.Cash(owed) : "Ödendi", c.Wide / 2 - 90, 0, 124, 30, 20, owed > 0 ? ScreenKit.Hex(hue) : green, TextAnchor.MiddleRight, true);
                if (open != null) ScreenKit.Txt(row, "›", c.Wide / 2 - 16, 1, 20, 34, 26, soft);
            }
            c.Title("Borçlar");
            if (S.Free) Due("Haftalık borç", "Dört ödemeyi de yaptın", 0, "FF7A7A", null);
            else Due("Haftalık borç", S.Owed == 0 ? "Bu haftanınki tamam" : S.DaysLeft == 1 ? "Yarın sabah kapıda alınır" : $"{S.DaysLeft} gün sonra kapıda alınır", S.Owed, "FF7A7A", S.Owed > 0 ? DebtPage : null);
            if (S.Loan > 0) Due("Bilinmeyen numara", S.LoanDaysLeft <= 1 ? "Yarın sabah gelecekler" : $"{S.LoanDaysLeft} gün sonra gelecekler", S.Loan, "FF9A4A", LoanPage);
            if (S.Credit > 0) Due("Banka kredisi", S.CreditDaysLeft <= 1 ? "Yarın hesabından çekilir" : $"{S.CreditDaysLeft} gün sonra hesabından çekilir", S.Credit, "7AB4FF", CreditPage);
            else
            {
                var row = c.Card(74, card, CreditPage);
                ScreenKit.Txt(row, "Kredi", -30, 13, c.Wide - 96, 28, 19, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, S.CreditCap > 0 ? $"{ScreenKit.Cash(S.CreditCap)} hazır, %{S.CreditRate} faiz" : "Ünün artınca kredi verilir", -30, -14, c.Wide - 96, 24, 15, S.CreditCap > 0 ? green : soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, "›", c.Wide / 2 - 16, 1, 20, 34, 26, soft);
            }
            if (TownLife.On)
            {
                c.Title("Arkadaşına para gönder");
                bool any = false;
                foreach (int m in TownLife.Current.Friends)
                {
                    int to = m;
                    any = true;
                    var row = c.Card(66, card, () => SendPage(to));
                    var chip = ScreenKit.Plate(row, -c.Wide / 2 + 36, 0, 42, 42, ScreenKit.Hex("2A5FE0"), 21, .25f);
                    string who = TownLife.Current.NameOf(m);
                    ScreenKit.Txt(chip.transform, who.Substring(0, 1).ToUpper(ScreenKit.Turkish), 0, 0, 40, 40, 22, Color.white, heavy: true);
                    ScreenKit.Txt(row, who, 10, 0, c.Wide - 130, 30, 20, Color.white, TextAnchor.MiddleLeft, true);
                    ScreenKit.Txt(row, "›", c.Wide / 2 - 16, 1, 20, 34, 26, soft);
                }
                if (!any) c.Line("Yanında başka kimse yok.", 40, 17, soft, TextAnchor.MiddleCenter);
            }
            c.Title("Hesap hareketleri");
            S.Note("Diğer");
            foreach (var l in S.Phone.lines)
            {
                var row = c.Card(56, ScreenKit.Hex("161B2F"), null, 6);
                ScreenKit.Txt(row, l.what, -44, 10, c.Wide - 120, 24, 17, Color.white, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, When(l.day, l.minute), -44, -13, c.Wide - 120, 20, 13, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, (l.amount > 0 ? "+" : "-") + ScreenKit.Cash(Math.Abs(l.amount)), c.Wide / 2 - 72, 0, 126, 28, 18, l.amount > 0 ? green : Color.white, TextAnchor.MiddleRight, true);
            }
            if (S.Phone.lines.Count == 0) c.Line("Para hareketlerin burada görünür.", 50, 17, soft, TextAnchor.MiddleCenter);
            if (S.Data.kasaBook == null || S.Data.kasaBook.Count == 0) return;
            c.Title("Ortak hesap hareketleri");
            foreach (var l in S.Data.kasaBook)
            {
                var row = c.Card(56, ScreenKit.Hex("14261F"), null, 6);
                ScreenKit.Txt(row, l.who == "" ? l.what : l.who + " " + Lang.T(l.what), -44, 10, c.Wide - 120, 24, 17, Color.white, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, When(l.day, l.minute), -44, -13, c.Wide - 120, 20, 13, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, (l.amount > 0 ? "+" : "-") + ScreenKit.Cash(Math.Abs(l.amount)), c.Wide / 2 - 72, 0, 126, 28, 18, l.amount > 0 ? green : Color.white, TextAnchor.MiddleRight, true);
            }
        }

        void KasaPage(bool put)
        {
            long most = put ? S.Money : S.Data.kasa;
            if (most <= 0) { BankApp(); Snack(put ? "Hesabında para yok." : "Ortak hesapta para yok.", true); return; }
            string who = TownLife.On ? TownLife.Current.NameOf(TownLife.Current.Me) : Bootstrap.Current.settings.name;
            AmountPage(put ? "Ortak Hesaba Yatır" : "Ortak Hesaptan Çek", $"Hesabında {ScreenKit.Cash(S.Money)}, ortak hesapta {ScreenKit.Cash(S.Data.kasa)} var.", 1, most, put ? Math.Min(1000, most) : most,
                put ? "Yatır" : "Çek", BankApp, a =>
                {
                    bool ok = put ? S.Deposit(a, who) : S.Withdraw(a, who);
                    Spent();
                    BankApp();
                    Snack(!ok ? "Olmadı, ortak hesap az önce değişti." : put ? $"Ortak hesaba {ScreenKit.Cash(a)} yatırdın." : $"Ortak hesaptan {ScreenKit.Cash(a)} çektin.", !ok);
                });
        }

        /// <summary>Tutar seçilen sayfa: sayı, hızlı eklemeler ve onay.</summary>
        void AmountPage(string title, string note, long min, long max, long first, string verb, Action back, Action<long> done)
        {
            var c = App(title, "2456C8", back);
            c.Scroll.enabled = false;
            c.Line(note, 88, 18, soft, TextAnchor.MiddleCenter);
            long amount = Math.Max(min, Math.Min(max, first));
            var number = BigNumber.On(c.Empty(110), 0, 0, 58, room: c.Wide - 20);
            Tap go = null;
            void Paint() { amount = Math.Max(0, Math.Min(max, amount)); number.Value = ScreenKit.Cash(amount); go.Enabled = amount >= min && amount > 0; }
            long[] adds = { 100, 1000, 5000, 10000, 50000, 100000 };
            var pad = c.Empty(196);
            float cw = (c.Wide - 20) / 3;
            for (int i = 0; i < 6; i++)
            {
                long a = adds[i];
                ScreenKit.Btn(pad, (i % 3 - 1) * (cw + 10), 66 - i / 3 * 66, cw, 56, "+" + a.ToString("N0", ScreenKit.Turkish), ScreenKit.Hex("2A3354"), () => { amount += a; Paint(); }, 20, 16);
            }
            ScreenKit.Btn(pad, -(c.Wide + 10) / 4, -66, (c.Wide - 10) / 2, 56, "Sıfırla", ScreenKit.Hex("1C2239"), () => { amount = 0; Paint(); }, 20, 16);
            ScreenKit.Btn(pad, (c.Wide + 10) / 4, -66, (c.Wide - 10) / 2, 56, "En çok", ScreenKit.Hex("1C2239"), () => { amount = max; Paint(); }, 20, 16);
            c.Empty(14);
            go = ScreenKit.Btn(c.Empty(72), 0, 0, c.Wide, 68, verb, ScreenKit.Hex("2FA84A"), () => { done(amount); ScreenSound.Play("para"); }, 26, 22);
            Paint();
        }

        void SendPage(int to)
        {
            if (S.Money <= 0) { BankApp(); Snack("Hesabında para yok.", true); return; }
            string who = TownLife.On ? TownLife.Current.NameOf(to) : "";
            AmountPage("Para Gönder", $"{who} hesabına geçer, geri alınmaz. Hesabında {ScreenKit.Cash(S.Money)} var.", 1, S.Money, Math.Min(1000, S.Money), "Gönder", BankApp, a =>
            {
                bool ok = TownLife.On && TownLife.Current.Pay(to, a);
                BankApp();
                Snack(ok ? $"{who} hesabına {ScreenKit.Cash(a)} gönderildi." : "Havale yapılamadı.", !ok);
            });
        }

        void DebtPage()
        {
            if (S.Money <= 0) { BankApp(); Snack("Hesabında para yok.", true); return; }
            long max = Math.Min(S.Money, S.Owed);
            AmountPage("Borç Öde", $"Kalan borcun {ScreenKit.Cash(S.Owed)}, hesabında {ScreenKit.Cash(S.Money)} var. {(S.DaysLeft == 1 ? "Yarın sabah" : S.DaysLeft + " gün sonra")} alacaklı kapına gelir.", 1, max, max, "Öde", BankApp, a =>
            {
                int paid = S.Pay(a);
                Spent();
                BankApp();
                Snack(S.Owed == 0 ? "Bu haftanın borcunu kapattın!" : $"{ScreenKit.Cash(paid)} ödendi, {ScreenKit.Cash(S.Owed)} kaldı.");
            });
        }

        void LoanPage()
        {
            if (S.Money <= 0) { BankApp(); Snack("Hesabında para yok.", true); return; }
            long max = Math.Min(S.Money, S.Loan);
            AmountPage("Bilinmeyen Numara", $"Borcun {ScreenKit.Cash(S.Loan)}. {(S.LoanDaysLeft <= 1 ? "Adamlar yarın sabah gelecek." : $"Adamlar {S.LoanDaysLeft} gün sonra gelecek.")}", 1, max, max, "Gönder", BankApp, a =>
            {
                int paid = S.RepayLoan(a);
                Spent();
                BankApp();
                Snack(S.Loan == 0 ? "Alt katla hesabın kapandı." : $"{ScreenKit.Cash(paid)} gönderildi, {ScreenKit.Cash(S.Loan)} kaldı.");
            });
        }

        void CreditPage()
        {
            if (S.Credit > 0)
            {
                if (S.Money <= 0) { BankApp(); Snack("Hesabında para yok.", true); return; }
                long max = Math.Min(S.Money, S.Credit);
                AmountPage("Kredi Öde", $"Kredi borcun {ScreenKit.Cash(S.Credit)}. {(S.CreditDaysLeft <= 1 ? "Yarın" : S.CreditDaysLeft + " gün sonra")} hesabından çekilir. Eksik kalırsa faiz biner, ünün düşer.", 1, max, max, "Öde", BankApp, a =>
                {
                    long paid = S.PayCredit(a);
                    Spent();
                    BankApp();
                    Snack(S.Credit == 0 ? "Kredin kapandı." : $"{ScreenKit.Cash(paid)} ödendi, {ScreenKit.Cash(S.Credit)} kaldı.");
                });
                return;
            }
            if (S.CreditCap == 0) { BankApp(); Snack("Banka seni henüz tanımıyor. Ünün artınca kredi açılır.", true); return; }
            AmountPage("Kredi", $"En çok {ScreenKit.Cash(S.CreditCap)}. {CareerState.CreditDays} gün sonra %{S.CreditRate} faiziyle hesabından çekilir.", 1000, S.CreditCap, S.CreditCap / 2, "Krediyi Al", BankApp, a =>
            {
                bool ok = S.TakeCredit((int)a);
                Spent();
                BankApp();
                Snack(ok ? $"{ScreenKit.Cash(a)} hesabında. Geri ödenecek {ScreenKit.Cash(S.Credit)}." : "Şu an kredi verilemiyor.", !ok);
            });
        }

        // ---------- Taksi ----------

        internal void Ride(CareerPlace to)
        {
            Close();
            Runner.Travel(to, true);
        }

        void CabApp()
        {
            var c = App("Taksi", "E0A010", Home, note: $"Bulunduğun yerden alır, her yere {ScreenKit.Cash(S.CabPrice)}");
            foreach (var place in CareerPlaces.Served)
            {
                var to = place;
                bool here = place == S.Place, can = !here && S.Money >= S.CabPrice;
                var row = c.Card(108, card);
                ScreenKit.Pic(row, "i_taksi", -c.Wide / 2 + 46, 0, 62, 62);
                ScreenKit.Txt(row, CareerState.PlaceNames[(int)place], 38, 26, c.Wide - 120, 32, 21, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, here ? "Buradasın" : $"{CareerState.RideMinutes(S.Place, place, true)} dakika sürer", -2, -12, c.Wide - 200, 24, 16, here ? green : soft, TextAnchor.MiddleLeft);
                if (here) continue;
                var b = ScreenKit.Btn(row, c.Wide / 2 - 66, -16, 108, 48, "Çağır", ScreenKit.Hex("D89A10"), () =>
                {
                    if (!can) { Snack("Taksi parası çıkışmıyor.", true); return; }
                    ScreenSound.Play("korna", .6f);
                    Ride(to);
                }, 20, 16);
                b.Enabled = can;
            }
            c.Line(S.OwnsCar ? "Araban durakta bekliyor; onunla gidersen yol bedava." : S.BusRuns ? $"Otobüs {(S.BusPrice == 0 ? "sana bedava" : ScreenKit.Cash(S.BusPrice))}, ama durağa yürümen gerekir." : "Bu saatte otobüs yok.", 50, 16, soft, TextAnchor.MiddleCenter);
        }

        // ---------- Harita ----------

        static readonly string[] cityNotes = { "Üçüncü kat. Uyku, dolap, televizyon", "Sekiz top, üç bant ve dart", "Okey, pişti, batak, tavla ve zar", "İkinci el motor, bisiklet ve araba", "Ulu çınar, şadırvan ve kahvehaneler", "Boğaz kıyısında satranç, dama ve müdavimler", "Kapıda takım elbise aranır", "Kordon, fener kulesi ve burundaki saray", "Depo doldurma, market, hava ve su", "Tamir, boya, plaka, neon ve garaj", "Muayene, eczane, bayılanların uyandığı yer", "Sıfır kilometre lüks arabalar", "İskelede olta, Hacer'de taze balık", "Sarı taksiyle mesai, yolcu taşı", "Perihan Hanım: evler ve devren işyerleri", "Tek katlı, erik ağaçlı, bir araçlık", "Şömineli, hamaklı, üç araçlık", "Havuzlu, piyanolu, kapısı demir", "Bahisli yarış, beş rakip, iki halka", "Kuyumcu, halıcı, aktar, lokumcu ve antikacı", "Hurdacı Zeliha: çuvaldaki şişeler paraya döner", "Fırın, berber, turşucu, sahaf ve kuleden Boğaz manzarası", "Balık ekmek, midye, dondurma, çay bahçesi ve martılar", "Tuğla ocaklı eski dükkân, yan avlusu geniş" };

        // Yerin altındaki durum satırı: açık mı, satılık mı.
        (string text, bool good) CityState(int pick)
        {
            string Own(VenueKind kind, string sale) => S.VenueOf(kind) is { } own ? $"{own.Name} burada" : sale;
            (string, bool) Hours(CareerVenue v) { bool open = S.IsOpen(v); return ((open ? "Şimdi açık" : "Şimdi kapalı") + "   ·   " + CareerState.HoursOf(v), open); }
            (string, bool) House(HomeKind k) => (S.Living == k ? "Evin burası" : S.OwnsHome(k) ? "Senin, boş duruyor" : $"Satılık   ·   {ScreenKit.Cash(CareerState.Homes[(int)k].Price)}", true);
            return pick switch
            {
                14 => ("Hep açık   ·   anahtarlar Perihan Hanım'da", true), 15 => House(HomeKind.Small), 16 => House(HomeKind.Garden), 17 => House(HomeKind.Villa),
                18 => ("Hep açık   ·   aracınla gel", true), 19 => ($"Hep açık   ·   altının gramı {ScreenKit.Cash(S.GoldPrice(S.Data.day))}", true), 20 => ($"Hep açık   ·   çuvalında {S.Bazaar.bottles} şişe", true), 21 => (S.Shaved ? "Hep açık   ·   bugün tıraş oldun" : "Hep açık   ·   araçla çıkılmaz", true), 22 => ("Hep açık   ·   dürbünler bedava", true), 23 => (S.HasSite(CraftPlace.Sweet) ? "Senin üretim yerin" : $"Satılık   ·   {ScreenKit.Cash(CareerState.CraftSites[2].Price)}", true),
                0 => ("Kapın hep açık", true), 1 => Hours(CareerVenue.Salon), 2 => Hours(CareerVenue.Cicek), 5 => Hours(CareerVenue.Beylerbeyi), 6 => Hours(CareerVenue.RiskRich),
                4 => (Own(VenueKind.Kahvehane, "Satılık bir kahvehane var"), true), 7 => (Own(VenueKind.Kumarhane, "Terk edilmiş bir saray satılık"), true),
                8 => ($"24 saat açık   ·   litresi {ScreenKit.Cash(S.Litre)}", true), 9 => ("Hep açık   ·   garaj bedava", true), 11 => ("Hep açık   ·   anahtar teslim", true), 10 => ($"Hep açık   ·   muayene {ScreenKit.Cash(CareerState.ExamFee)}", true), 12 => ("Hep açık   ·   balık günün her saati vurur", true), 13 => ("Gece gündüz   ·   araban yoksa taksi durağın", true), _ => ("Kapısı hep açık", true)
            };
        }

        const int Marked = 300;
        static Vector2 mark;
        /// <summary>Sınama: fare yerine dokunulan nokta.</summary>
        internal static Vector2? Pointer;
        Tap mapTap;
        internal void TapMap() { if (mapTap) mapTap.Press(); }

        /// <summary>
        /// RichCity'nin haritası, bütün yerler tek sayfada: seçilen yerin durumu, yol tarifi ve taksi; bırakılan aracı getirtme.
        /// pick yerin RichCity.Spots sırasıdır; 100 ve üstü araçlar, 200 ve üstü yapılacak işler, Marked oyuncunun işaretidir.
        /// </summary>
        internal void CityApp(int pick = -1)
        {
            var p = Sheet(Home);
            float mapH = W * CityMap.Tall / CityMap.Wide;
            var map = Art(p, CityMap.Picture, 0, H / 2 - mapH / 2, W, mapH);
            Vector2 Px(float x, float z) { var u = CityMap.At(x, z); return new((u.x - .5f) * W, (u.y - .5f) * mapH); }
            bool joined = RichCity.Joined(S.Place);
            var me = HouseMode.Root.InverseTransformPoint(HouseMode.Walker.transform.position);
            if (joined && CityMap.GoalName != null)
            {
                var way = RichCity.Route(me.x, me.z, CityMap.Goal.x, CityMap.Goal.y);
                for (int i = 1; i < way.Count; i++)
                {
                    Vector2 a = Px(way[i - 1].x, way[i - 1].z), b = Px(way[i].x, way[i].z), d = b - a;
                    var line = ScreenKit.Plate(map.transform, (a.x + b.x) / 2, (a.y + b.y) / 2, 7, d.magnitude + 7, ScreenKit.Hex("F2B81C"), 3);
                    line.rectTransform.localEulerAngles = new Vector3(0, 0, -Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg);
                }
            }
            var pins = new List<(int n, string name, Vector2 at, string hue)>();
            // Boş bir yere dokunulunca oraya işaret konur.
            map.raycastTarget = true;
            var ground = mapTap = Tap.On(map, () =>
            {
                var canvas = map.canvas;
                var from = Pointer ?? (UnityEngine.InputSystem.Mouse.current?.position.ReadValue() ?? default);
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(map.rectTransform, from, canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var at)) return;
                mark = new Vector2(CityMap.X0 + (at.x / W + .5f) * CityMap.Wide, CityMap.Z0 + (at.y / mapH + .5f) * CityMap.Tall);
                CityApp(Marked);
            }, null);
            ground.Hover = 1;
            var todos = TodoHud.Now;
            for (int i = 0; i < todos.Count; i++) if (todos[i].Placed) pins.Add((200 + i, todos[i].Goal, Px(todos[i].X, todos[i].Z), todos[i].Color.ToString("X6")));
            if (pick == Marked) pins.Add((Marked, "İşaretin", Px(mark.x, mark.y), "E0523E"));
            for (int i = 0; i < RichCity.Spots.Length; i++) pins.Add((i, RichCity.Spots[i].Name, Px(RichCity.Spots[i].X, RichCity.Spots[i].Z), RichCity.Spots[i].Color.ToString("X6")));
            for (int i = 0; i < S.Rides.Count; i++) if (S.Rides[i] != CityRides.Riding) pins.Add((100 + i, CareerState.RideModels[S.Rides[i].model].Name, Px(S.Rides[i].x, S.Rides[i].z), "3A3F48"));
            // Adlar birbirinin ve iğnelerin üstüne binmesin: her ad, çevresindeki boş yere yazılır; seçilen ve oturulan ev önce yer
            // kapar. Yer kalmayan yalnız iğnesiyle durur, dokununca adı aşağıda okunur.
            const float TagH = 25;
            int lived = (int)CareerState.Homes[(int)S.Living].Spot;
            Rect Around(Vector2 c, float w, float h) => new(c.x - w / 2, c.y - h / 2, w, h);
            static float Clash(Rect a, Rect b) => Mathf.Max(0, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin)) * Mathf.Max(0, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));
            var taken = new List<Rect> { Around(new Vector2(-W / 2 + 40, mapH / 2 - 82), 56, 56), new(-W / 2, mapH / 2 - 44, W, 60) };
            foreach (var pin in pins) taken.Add(Around(pin.at, 26, 26));
            int Rank(int n) => n == pick ? -2 : n == lived ? -1 : n;
            pins.Sort((a, b) => Rank(a.n).CompareTo(Rank(b.n)));
            foreach (var pin in pins)
            {
                float gap = pin.n == pick ? 5 : 0, best = float.MaxValue, TagW = 20 + 8.2f * Okey.Core.Lang.T(pin.name).Length, side = TagW / 2 + 18, half = TagW * .32f;
                Vector2 spot = default;
                int rank = 0;
                foreach (var d in new Vector2[] { new(side + gap, 0), new(-side - gap, 0), new(0, 28 + gap), new(0, -28 - gap), new(half, 28 + gap), new(-half, 28 + gap), new(half, -28 - gap), new(-half, -28 - gap) })
                {
                    var r = Around(pin.at + d, TagW, TagH);
                    float cost = rank++ * 2 + 8 * (TagW * TagH - Clash(r, new Rect(-W / 2 + 4, -mapH / 2 + 18, W - 8, mapH - 22)));
                    foreach (var t in taken) cost += Clash(r, t);
                    if (cost < best) (best, spot) = (cost, pin.at + d);
                }
                if (best > 50 && pin.n != pick) continue;
                taken.Add(Around(spot, TagW, TagH));
                var tag = ScreenKit.Plate(map.transform, spot.x, spot.y, TagW, TagH, new Color(.04f, .06f, .12f, .82f), 12);
                ScreenKit.Txt(tag.transform, pin.name, 0, 0, TagW - 8, 24, 15, Color.white, heavy: true);
            }
            foreach (var (n, _, at, hue) in pins)
            {
                bool on = n == pick;
                var dot = ScreenKit.Plate(map.transform, at.x, at.y, on ? 36 : 26, on ? 36 : 26, ScreenKit.Hex(hue), on ? 18 : 13, .3f);
                dot.raycastTarget = true;
                ScreenKit.Rim(dot.transform, Color.white, on ? 18 : 13, 3);
                Tap.On(dot, () => CityApp(n), null).Hover = 1.15f;
            }
            if (joined)
            {
                var c = Px(me.x, me.z);
                var dot = ScreenKit.Plate(map.transform, c.x, c.y, 20, 20, ScreenKit.Hex("2A8AF6"), 10);
                ScreenKit.Rim(dot.transform, Color.white, 10, 3);
            }
            ScreenKit.Btn(p, -W / 2 + 40, H / 2 - 82, 46, 46, "‹", new Color(.05f, .07f, .14f, .85f), Back, 32, 23).Sound = "kapat";

            float foot = H - mapH + 10;
            var info = ScreenKit.Plate(p, 0, -H / 2 + foot / 2 - 6, W, foot + 12, ScreenKit.Hex("141930"), 24);
            // Tuşlu eski telefonun ekranı kısadır: iki düğme de sığsın diye satırlar yaklaşır, düğmeler incelir.
            bool tight = foot < 285;
            float cy = foot / 2 - (tight ? 30 : 40), step = tight ? 28 : 32, high = tight ? 46 : 58, goY = cy - (tight ? 106 : 124), cabY = cy - (tight ? 158 : 190);
            void Say(string title, string note, string third, Color ink)
            {
                ScreenKit.Txt(info.transform, title, 0, cy, W - 48, 36, 26, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(info.transform, note, 0, cy - step, W - 48, 26, 17, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(info.transform, third, 0, cy - 2 * step, W - 48, 26, 17, ink, TextAnchor.MiddleLeft, true);
            }
            if (pick < 0)
            {
                Say("RichCity", "Bir yere dokun ya da boş yere işaret koy.", joined ? "Mavi nokta sensin" : "Şu an nezarethanedesin", joined ? green : soft);
                if (CityMap.GoalName != null) ScreenKit.Btn(info.transform, 0, goY, W - 48, high, $"Yol tarifini kapat   {CityMap.GoalName}", ScreenKit.Hex("8A3A44"), () => { CityMap.Forget(); CityApp(); }, 20, 18);
                return;
            }
            float x1, z1;
            string goal;
            if (pick == Marked)
            {
                (x1, z1, goal) = (mark.x, mark.y, "İşaretin");
                Say(goal, RichCity.NameAt(x1, z1) is { } near ? $"{near} üzerinde" : "Yolun dışında, en yakın yoldan götürür", "Başka yere dokunursan işaret oraya gider", amber);
            }
            else if (pick >= 200)
            {
                if (pick - 200 >= todos.Count) { CityApp(); return; }
                var todo = todos[pick - 200];
                (x1, z1, goal) = (todo.X, todo.Z, todo.Goal);
                Say(goal, todo.Title == goal ? "" : todo.Title, todo.Note, todo.Urgent ? red : amber);
            }
            else if (pick >= 100)
            {
                var ride = S.Rides[pick - 100];
                (x1, z1, goal) = (ride.x, ride.z, CareerState.RideModels[ride.model].Name);
                Say(goal, RichCity.NameAt(x1, z1) is { } road ? $"{road} üzerinde duruyor" : "Meydanda duruyor", $"Hasar %{Mathf.RoundToInt(ride.wear)}   ·   Depo %{Mathf.RoundToInt(CareerState.Fuel(ride))}   ·   {ride.metres / 1000:N1} km", ride.wear >= 40 || CareerState.Fuel(ride) <= CareerState.LowFuel ? red : green);
            }
            else
            {
                var s = RichCity.Spots[pick];
                (x1, z1, goal) = (s.X, s.Z, s.Name);
                var (state, good) = CityState(pick);
                Say(goal, cityNotes[pick], state, good ? green : red);
                if (s.Cab && s.District != S.Place)
                {
                    bool pays = S.Money >= S.CabPrice;
                    ScreenKit.Btn(info.transform, 0, cabY, W - 48, Mathf.Min(high, 54), $"Taksi çağır   {CareerState.RideMinutes(S.Place, s.District, true)} dk, {ScreenKit.Cash(S.CabPrice)}", ScreenKit.Hex("D89A10"), () => { if (pays) Ride(s.District); else Snack("Taksi parası çıkışmıyor.", true); }, 20, 18).Enabled = pays;
                }
            }
            int far = joined ? Mathf.RoundToInt(RichCity.Length(RichCity.Route(me.x, me.z, x1, z1)) / 10) * 10 : 0;
            bool fetch = pick is >= 100 and < 200;
            float wide = fetch ? (W - 58) / 2 : W - 48;
            var go = ScreenKit.Btn(info.transform, fetch ? -wide / 2 - 5 : 0, goY, wide, high, !joined ? "Buradan yol tarif edilmez" : fetch ? "Yol tarifi" : $"Yol tarifi   {far} m", ScreenKit.Hex("2A7AE0"), () =>
            {
                CityMap.Aim(goal, x1, z1);
                Close();
                Runner.Ui.Toast($"Yol çizildi: {goal}");
            }, 20, 18);
            go.Enabled = joined;
            if (!fetch) return;
            bool can = S.Money >= CareerState.FetchPrice;
            ScreenKit.Btn(info.transform, wide / 2 + 5, goY, wide, high, $"Eve getirt   {ScreenKit.Cash(CareerState.FetchPrice)}", ScreenKit.Hex("D89A10"), () =>
            {
                var ride = S.Rides[pick - 100];
                var (fx, fz, fyaw) = CityRides.Curb(ride);
                if (!S.FetchRide(ride, fx, fz, fyaw)) { Snack("Çırağa verecek paran çıkışmıyor.", true); return; }
                CityRides.Current.Refresh();
                Runner.MoneyChanged();
                CityApp(pick);
                Snack($"Çırak {CareerState.RideModels[ride.model].Name} anahtarını getirdi, evinin önünde.");
            }, 20, 18).Enabled = can;
        }

        // ---------- Haberler ----------

        void NewsApp()
        {
            S.Phone.newsDay = S.Data.day;
            var c = App("Mahalle Postası", "C8343E", Home, note: DayLine);
            int i = 0;
            foreach (var (tag, hue, title, body, art) in PhoneNews.Today(S))
            {
                bool lead = i++ == 0;
                float text = 26 * Mathf.Ceil(body.Length / (lead ? 44f : 42f)), h = (lead ? 176 : 0) + 78 + text;
                var it = c.Card(h, card);
                float y = h / 2;
                if (lead) { RoundPic.On(it, art, 0, y - 84, c.Wide - 14, 154, 14); y -= 168; }
                var badge = ScreenKit.Plate(it, -c.Wide / 2 + 64, y - 22, 100, 22, ScreenKit.Hex(hue), 11);
                ScreenKit.Txt(badge.transform, tag, 0, 0, 92, 20, 13, Color.white, heavy: true);
                ScreenKit.Txt(it, title, 0, y - 49, c.Wide - 30, 30, 20, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(it, body, 0, y - 68 - text / 2, c.Wide - 30, text, 16, soft, TextAnchor.UpperLeft);
            }
        }
    }

    /// <summary>Günün haberleri: bir kısmı oyunun durumundan, bir kısmı mahalle havadisi. Aynı gün hep aynı haberler çıkar.</summary>
    internal static class PhoneNews
    {
        static readonly (string tag, string hue, string title, string body)[] local =
        {
            ("Mahalle", "3A7AE0", "Kıraathanede çay zammı tartışması", "Çiçek Kıraathanesi'nde çay fiyatı masaları ikiye böldü. Cemal Dayı: “Çay benden, dedikodu sizden.”"),
            ("Mahalle", "3A7AE0", "Apartmanın asansörü yine yapılmadı", "Yönetici, üçüncü katta oturanlara sabır diledi. Merdiven, dizlere iyi geliyormuş."),
            ("Mahalle", "3A7AE0", "Bakkalın kedisi kayboldu, bulundu", "İki gün aranan Pamuk, kıraathanenin sobasının arkasında uyurken bulundu. Yeni evi hakkında yorum yapmadı."),
            ("Mahalle", "3A7AE0", "Sokak lambaları yenilendi", "Belediye, Bizim Sokak'ın lambalarını değiştirdi. Geceleri artık bastığınız yer görünüyor."),
            ("Yaşam", "2FA86A", "Lodos vapurları durdurdu", "Boğaz'da akşama kadar lodos bekleniyor. Balıkçı Temel denize çıkmayacağını, dama oynayacağını söyledi."),
            ("Yaşam", "2FA86A", "Beylerbeyi'nde fıstıklı kahve modası", "Ocakçı Hamdi'nin yeni tarifi kuyruk oluşturdu. Şekerli mi, sade mi sorusuna cevabı: “İçince anlarsın.”"),
            ("Yaşam", "2FA86A", "Uzmanlar uyarıyor: uykusuz oynamayın", "Gece yarısından sonra oynanan maçlarda dikkat düşüyor. Sağlam yatakta uyuyan bir saat erken kalkıyor."),
            ("Spor", "E0861A", "Mahalle derbisi berabere bitti", "Üst sokak ile alt sokağın maçı 3-3 bitti. Son golde topun camı kırdığı konusunda herkes hemfikir."),
            ("Spor", "E0861A", "Satranç turnuvasında sürpriz", "Emekli Hoca Nazmi, on iki yaşındaki rakibine kaybetti. “Yarın çalışıp geleceğim” dedi."),
            ("Spor", "E0861A", "Tavla kralı üst üste dördüncü kez", "Kaptan Orhan, düşeş geldiğinde rakibinin yüzüne bakmamayı öneriyor."),
            ("Ekonomi", "8A5AE0", "Kira ve faturalar yükselişte", "Ay başında faturalar kapıya dayanıyor. Banka, ünlü müşterilerine daha yüksek kredi açıyor."),
            ("Ekonomi", "8A5AE0", "İkinci el telefona ilgi arttı", "Akıllı telefon alan, taksiyi de bankayı da cebinden yönetiyor. Eski tuşlular hâlâ düşünce kırılmıyor."),
        };

        internal static IEnumerable<(string tag, string hue, string title, string body, string art)> Today(CareerState s)
        {
            int d = s.Data.day;
            var pick = new System.Random(d * 7919 + 17);
            bool raid = s.Data.raidDay == d && s.Data.raidMinute != 0;
            // Manşet
            if (s.CellarSealed) yield return ("Son dakika", "D83A4A", "Beylerbeyi'nde gece baskını", "Polis, bir kahvehanenin altında bulunan gizli salonu mühürledi. Salonun yarın akşam yeniden açılacağı fısıldanıyor.", "w4");
            else if (raid && s.CanEnterCellar) yield return ("İddia", "D83A4A", "Kaçak salonlara operasyon hazırlığı", "Emniyet kaynakları, bu gece Beylerbeyi çevresinde denetim yapılabileceğini söylüyor. Mahalleli sessiz.", "w4");
            else if (s.Title >= 2 && s.RegularsBeaten > 0 && d % 3 == 0) yield return ("Magazin", "C2557A", $"Masaların yeni {s.TitleName.ToLower(ScreenKit.Turkish)} ismi konuşuluyor", $"Kahvehanelerde herkes aynı kişiyi anlatıyor. {s.RegularsBeaten} müdavimi masadan üzgün kaldıran o isim, sessizliğini koruyor.", "w0");
            else yield return ("Kumarhane", "C8941A", $"Risk - Rich'in kulesinde {ScreenKit.Cash(s.JackpotNow)}", "Büyük ikramiye her gece büyüyor. Kapıda takım elbise aranıyor; içeriden çıkanların yüzü her zaman gülmüyor.", "w7");
            // Hava
            int warm = 9 + pick.Next(17);
            var (from, to) = CitySkies.Span(d);
            static string Hour(float minute) => $"{(int)(minute / 60) % 24:00}.{(int)(minute % 60) / 10 * 10:00}";
            var (sky, tip) = CitySkies.Of(d) switch
            {
                CitySkies.Kind.Rain => ("yağmurlu", $"Yağmur {Hour(from)} gibi başlayıp {Hour(to)} sularında dinecek. Yollar kaygan, motorcular dikkat."),
                CitySkies.Kind.Fog => ("sisli", $"Sis {Hour(to)} sularında dağılacak. Sahil Yolu'nda göz gözü görmüyor."),
                CitySkies.Kind.Cloudy => ("bulutlu", $"Gece {warm - 5 - pick.Next(4)} dereceye düşecek. Annelerin sözü dinlensin, üst giyilsin."),
                _ => ("açık", $"Gece {warm - 5 - pick.Next(4)} dereceye düşecek. Annelerin sözü dinlensin, üst giyilsin.")
            };
            yield return ("Hava", "1A8ACA", $"Bugün {warm} derece ve {sky}", tip, null);
            if (!s.Free && s.DaysLeft <= 2) yield return ("Ekonomi", "8A5AE0", "Pazartesi borçluların kâbusu", "Ödemesini yapamayanın evine haciz geliyor. Uzmanlar borcun gün gelmeden bankadan ödenmesini öneriyor.", null);
            int a = pick.Next(local.Length), b = (a + 1 + pick.Next(local.Length - 1)) % local.Length;
            yield return (local[a].tag, local[a].hue, local[a].title, local[a].body, null);
            yield return (local[b].tag, local[b].hue, local[b].title, local[b].body, null);
            if (s.PhoneModel.Smart)
            {
                var best = s.Mobile.Winners(1);
                if (best.Count > 0) yield return ("Şans", "C81A78", $"{best[0].who}, {GameList.Of(best[0].game).Name} oyununda {ScreenKit.Cash(best[0].prize)} kazandı", "Şans Cebimde uygulamasında günün en büyük kazancı. Kaybedenler haber olmuyor, unutmayın.", null);
            }
        }
    }
}
