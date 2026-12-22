using System;
using System.Collections;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Kariyer modu ekranları: köşe göstergesi, masa kâğıdı, cep defteri, sabah kartı, sonuç çubuğu ve kariyer sayfası.
    public sealed partial class Interface
    {
        RectTransform careerRoot, careerCard, careerPage, careerBar;
        Text careerDay, careerMoney, careerDebt, careerFame, careerFadeText;
        CanvasGroup careerFade;
        bool careerBook;

        // Kariyer parası, kıraathane masalarındaki göstergeyle aynı biçimde yazılır.
        internal static string Cash(long amount) =>
            "$" + amount.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));

        // El yazısı satırı: sığmazsa kesilmek yerine küçülür.
        Text CareerLine(Transform p, string text, float y, int size, float width, string ink = NotebookInk,
            FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.MiddleCenter, float x = 24)
        {
            var t = NoteLabel(p, text, x, y, size, width, ink, 38, style, align);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 13;
            t.resizeTextMaxSize = size;
            return t;
        }

        // ---------- Ana menüdeki sayfa ----------

        internal void CareerPage()
        {
            NotebookPanel("Kariyer", "4 HAFTA  ·  4 ÖDEME", Menu);
            var saved = CareerMode.Peek();
            string[] rules =
            {
                $"Pazartesi sabahı evinde {Cash(CareerState.StartMoney)} ile uyanırsın.",
                $"Her sabah cebine {Cash(CareerState.DailyMoney)} daha girer.",
                $"Her pazartesi {Cash(CareerState.WeeklyDebt)} borç var; ödeyemezsen biter.",
                "Kazandıkça ünün artar; ün yeni masaların kapısını açar.",
                "Dört ödemeyi de yapan kurtulur, isterse borçsuz sürdürür."
            };
            for (int i = 0; i < rules.Length; i++)
                CareerLine(card, "•  " + rules[i], 236 - i * 42, 25, 560, align: TextAnchor.MiddleLeft, x: 0);
            NoteRule(card, 40, 560, "A8231B55");

            bool playing = saved != null && saved.Phase != CareerPhase.Lost;
            if (saved != null)
            {
                string state = saved.Phase == CareerPhase.Won ? $"Dört ödemeyi de yaptın. Puanın {saved.Score:N0}, kalan paran {Cash(saved.Money)}."
                    : saved.Free ? $"Borçsuz, {saved.Data.day + 1}. gün   ·   {saved.TitleName}   ·   Cebinde {Cash(saved.Money)}"
                    : saved.Phase == CareerPhase.Lost ? $"Son kariyerin {saved.Data.paidWeeks} ödemeden sonra bitti."
                    : $"{saved.Week}. hafta, {saved.DayName} {saved.Clock}   ·   Cebinde {Cash(saved.Money)}   ·   Kalan borç {Cash(saved.Owed)}";
                CareerLine(card, state, 2, 22, 580, NotebookGreen, FontStyle.Bold, x: 0);
            }
            if (playing)
                NoteButton(card, saved.Phase == CareerPhase.Won ? "Borçsuz Devam Et" : "Devam Et", -70, () => EnterCareer(false), w: 380, h: 62, inkHex: NotebookGreen, fontSize: 30, stamped: true);
            // Yeni kariyer kayıtlı olanın üstüne yazılır: süren bir kariyer varsa ikinci tıklama istenir.
            void Fresh(string label, float x, float y, float w, int level, string ink, int size)
            {
                bool armed = !playing;
                Button b = null;
                b = NoteButton(card, label, y, () =>
                {
                    if (armed) { EnterCareer(true, level); return; }
                    armed = true;
                    b.GetComponentInChildren<Text>().text = "Kayıtlı silinsin mi? Tekrar tıkla";
                }, w: w, h: 56, inkHex: ink, fontSize: size, stamped: true);
                var at = (RectTransform)b.transform;
                at.anchoredPosition += new Vector2(x, 0);
            }
            float row = playing ? -154 : -90;
            string color = playing ? NotebookRed : NotebookGreen;
            if (CareerMode.Best == 0) Fresh("Yeni Kariyer", 0, row, 380, 0, color, playing ? 22 : 30);
            else
            {
                Fresh("Yeni Kariyer", -150, row, 280, 0, color, 22);
                Fresh("Zor Oynayış", 150, row, 280, 1, NotebookRed, 22);
                CareerLine(card, $"En iyi puanın {CareerMode.Best:N0}", row - 48, 22, 560, NotebookDeep, FontStyle.Bold, x: 0);
                CareerLine(card, "Zor oynayışta haftalık borç 25, 40, 60 ve 100 bin", row - 78, 20, 560, NotebookMuted, x: 0);
            }
        }

        internal void EnterCareer(bool fresh, int level = 0)
        {
            if (HouseMode.Active) return;
            EnterHouse();
            CareerMode.Begin(this, fresh, level);
        }

        void RestartCareer(int level)
        {
            CareerMode.End();
            HouseMode.Exit();
            EnterCareer(true, level);
        }

        // ---------- Kurulum ----------

        internal void BuildCareer()
        {
            careerRoot = Rect(canvas, 0, 0, 0, 0);
            Stretch(careerRoot);
            careerRoot.gameObject.name = "Kariyer";

            careerCard = Surface(careerRoot, 0, 0, 262, 128, HudGlass, radius: 12, rimHex: HudRim, gradient: .04f);
            careerCard.anchorMin = careerCard.anchorMax = careerCard.pivot = new Vector2(0, 1);
            careerCard.anchoredPosition = new Vector2(14, -14);
            Surface(careerCard, -127, 0, 3, 102, HudAccent, radius: 1, rimHex: null, gradient: 0f);
            Text Line(float y, int size, string color, float h, FontStyle style = FontStyle.Normal)
            {
                var t = Label(careerCard, "", 4, y, size, 238, color, h, style);
                t.alignment = TextAnchor.MiddleLeft;
                return t;
            }
            careerDay = Line(47, 14, HudAccent, 22, FontStyle.Bold);
            careerMoney = Line(23, 22, Cream, 30, FontStyle.Bold);
            careerDebt = Line(-2, 13, HudText, 22);
            careerFame = Line(-24, 13, HudText, 22);
            Line(-49, 11, HudMuted, 18).text = "Tab  ·  Cep defteri ve borç ödeme";

            var shade = Box(careerRoot, 0, 0, 0, 0, "000000");
            Stretch(shade);
            shade.GetComponent<Image>().raycastTarget = true;
            careerFade = shade.gameObject.AddComponent<CanvasGroup>();
            careerFadeText = NoteLabel(shade, "", 0, 0, 30, 900, Cream, 60, FontStyle.Bold);
            SetFade(0);
            CareerOrder();
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.sizeDelta = Vector2.zero;
        }

        // Kariyer katmanı masa arayüzünün üstünde, bildirimlerin altında durur.
        void CareerOrder()
        {
            if (!careerRoot) return;
            careerRoot.SetAsLastSibling();
            toast.transform.parent.SetAsLastSibling();
        }

        internal void ClearCareer()
        {
            if (careerRoot) UnityEngine.Object.Destroy(careerRoot.gameObject);
            careerRoot = careerCard = careerPage = careerBar = null;
            careerFade = null;
            careerBook = false;
        }

        internal void CareerHud()
        {
            if (!careerCard) return;
            var s = CareerMode.State;
            careerCard.gameObject.SetActive(!CareerMode.AtTable && s.Running);
            careerDay.text = (s.Free ? $"{s.Data.day + 1}. gün" : $"{s.Week}. hafta") + $"  ·  {s.DayName}  ·  {s.Clock}";
            careerFame.text = s.NextTitleFame == 0 ? $"{s.TitleName}  ·  Ün {s.Fame}" : $"{s.TitleName}  ·  Ün {s.Fame} / {s.NextTitleFame}";
            careerMoney.text = "Cebinde " + Cash(s.Money);
            bool last = s.DaysLeft == 1;
            careerDebt.text = s.Free ? "Borcun yok" : s.Owed == 0 ? "Bu haftanın borcu ödendi"
                : $"Borç {Cash(s.Owed)}  ·  {(last ? "yarın sabah!" : s.DaysLeft + " gün kaldı")}";
            careerDebt.color = ColorOf(s.Owed == 0 ? "9BE3B0" : last && s.Money + CareerState.DailyMoney < s.Owed ? "FF9E94" : HudText);
        }

        // ---------- Karartma ----------

        void SetFade(float alpha)
        {
            careerFade.alpha = alpha;
            careerFade.blocksRaycasts = alpha > .4f;
        }

        internal IEnumerator CareerFade(float to, float seconds, string text = null)
        {
            if (to > 0) careerFadeText.text = text ?? "";
            careerFade.transform.SetAsLastSibling();
            float from = careerFade.alpha;
            for (float t = 0; t < 1 && seconds > 0;)
            {
                yield return null;
                // Masa kurulurken uzun süren kare karartmayı atlatmasın.
                t += Mathf.Min(Time.unscaledDeltaTime, .05f) / seconds;
                SetFade(Mathf.Lerp(from, to, t));
            }
            SetFade(to);
        }

        // ---------- Kâğıt sayfalar ----------

        // Ortada yaz-boz kâğıdı açar; yürüme durur, imleç serbest kalır. cancel null ise Esc kapatmaz.
        RectTransform CareerPaper(float w, float h, string title, Action cancel)
        {
            CloseCareerPage();
            HouseHud.OpenModal(cancel);
            careerPage = Box(careerRoot, 0, 0, 0, 0, "0A060499");
            Stretch(careerPage);
            careerPage.GetComponent<Image>().raycastTarget = true;
            var board = Surface(careerPage, 0, 0, w, h, "2B1910FA", radius: 18, rimHex: "C8985566", shadow: true, gradient: .14f);
            board.GetComponent<Image>().raycastTarget = true;
            var paper = Rect(board, 0, -4, w - 36, h - 40);
            var sheet = paper.gameObject.AddComponent<Image>();
            sheet.sprite = MenuVisuals.YazBozPaperSprite();
            sheet.raycastTarget = false;
            Surface(board, 0, h / 2 - 11, 136, 22, "B8893EFF", radius: 6, rimHex: "FFE2A888", gradient: .25f);
            NoteLabel(paper, title, 0, (h - 40) / 2 - 48, 34, w - 90, NotebookRed, 46, FontStyle.Bold);
            careerFade.transform.SetAsLastSibling();
            return paper;
        }

        internal void CloseCareerPage()
        {
            careerBook = false;
            if (!careerPage) return;
            careerPage.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(careerPage.gameObject);
            careerPage = null;
            HouseHud.CloseModal();
        }

        Text CareerRow(Transform paper, float y, string label, string value, string ink = NotebookDeep, float width = 440)
        {
            NoteLabel(paper, label, 26, y, 21, width, NotebookInk, 34, FontStyle.Normal, TextAnchor.MiddleLeft);
            return NoteLabel(paper, value, 26, y, 23, width, ink, 34, FontStyle.Bold, TextAnchor.MiddleRight);
        }

        internal void CareerIntro()
        {
            var p = CareerPaper(660, 480, "Yeni Bir Pazartesi", CloseCareerPage);
            string[] lines =
            {
                $"Cebinde {Cash(CareerState.StartMoney)} var. Her sabah {Cash(CareerState.DailyMoney)} daha gelir.",
                $"Pazartesi sabahına kadar {Cash(CareerMode.State.Owed)} bulmalısın.",
                "Bulamazsan önce eşyalarına haciz gelir, sonra oyun biter.",
                "",
                "Koridorun ucundaki kapıdan çık, merdivenle sokağa in.",
                "Sola dön: sokağın sonunda sağda Çiçek Kıraathanesi.",
                "Bir masaya bakıp E'ye bas. Gece yatağında F ile uyu."
            };
            for (int i = 0; i < lines.Length; i++)
                CareerLine(p, lines[i], 116 - i * 34, 23, 520, style: i < 3 ? FontStyle.Bold : FontStyle.Normal);
            Action(p, "Haydi Bakalım", -176, CloseCareerPage, x: 20, w: 240, bg: Pine, h: 44, fontSize: 18);
        }

        static string CareerStakes(int game) => game switch
        {
            RoomRules.Okey => "4 kişi, 3 el\nBirinci bahsinin 3 katını, ikinci bahsini geri alır",
            RoomRules.Pisti => "4 kişi eşli, 101 sayı\nKazanan taraf bahsinin 2 katını alır",
            RoomRules.Batak => "4 kişi, ihaleli tekli, 5 el\nKazanan ortadaki dört bahsi alır",
            RoomRules.BuyukZar => "4 kişi, tek atış\nEn büyük atan ortadaki dört bahsi alır",
            RoomRules.Barbut => "4 kişi, 6-6 kazanır, 1-1 yanar\nKazanan ortadaki dört bahsi alır",
            RoomRules.Satranc => "2 kişi, kişi başı 10 dakika\nKazanan iki bahsi alır, berabere biterse bahsin geri gelir",
            RoomRules.Dama => "2 kişi, Türk daması, tek oyun\nKazanan iki bahsi alır, berabere biterse bahsin geri gelir",
            _ => "2 kişi, tek oyun\nKazanan iki bahsi alır, mars bir bahis daha götürür"
        };

        static string CareerTime(int minutes) => minutes < 60 ? $"{minutes} dakika"
            : minutes % 60 == 0 ? $"{minutes / 60} saat" : $"{minutes / 60} saat {minutes % 60} dakika";

        internal void CareerSitPanel(int table)
        {
            var s = CareerMode.State;
            var spot = careerRunner.Tables[table];
            int game = spot.Game, min = s.MinStakeAt(spot.Venue);
            int max = (int)Math.Min(s.StakeCap(game), s.Money);
            bool ok = s.CanPlay(game, min, out var why, spot.Venue);
            var p = CareerPaper(660, 440, RoomRules.GameNames[game] + " Masası", CloseCareerPage);
            var stakes = CareerStakes(game).Split('\n');
            CareerLine(p, stakes[0], 104, 23, 520, NotebookDeep, FontStyle.Bold);
            CareerLine(p, stakes[1], 72, 22, 520);
            CareerLine(p, $"Saat {s.Clock}, yaklaşık {CareerTime(CareerState.Duration(game))} sürer", 40, 22, 520, NotebookGreen);
            if (!ok)
            {
                CareerLine(p, why, -24, 23, 520, NotebookRed, FontStyle.Bold);
                Action(p, "Kapat", -150, CloseCareerPage, x: 20, w: 200, bg: Crimson, h: 42, fontSize: 17);
                return;
            }
            app.casinoChip = Mathf.Clamp(s.Data.lastStake > 0 ? s.Data.lastStake : min, min, max);
            AmountPicker(p, 20, -20, 520, min, max, "Bahis", max < s.Money ? "masa sınırı" : "cebin", Cash);
            CareerLine(p, CareerState.IsDice(game) ? $"Zar sınırı {Cash(s.StakeCap(game))}, ünle artar. Bugün {s.DiceLeft} zar maçın kaldı."
                : $"Maç bitmeden kalkarsan bahsin masada kalır, ünün {CareerState.FleePenalty} düşer.", -72, 19, 520, NotebookMuted);
            Action(p, "Masaya Otur", -142, () =>
            {
                int stake = app.casinoChip;
                CloseCareerPage();
                careerRunner.Sit(table, stake);
            }, x: 130, w: 210, bg: Pine, h: 44, fontSize: 18);
            Action(p, "Vazgeç", -142, CloseCareerPage, x: -96, w: 170, bg: Crimson, h: 44, fontSize: 17);
        }

        CareerRunner careerRunner => HouseMode.Root ? HouseMode.Root.GetComponent<CareerRunner>() : null;

        internal void ToggleCareerBook()
        {
            if (careerBook) CloseCareerPage();
            else if (!HouseHud.Paused) CareerBook();
        }

        void CareerBook()
        {
            var s = CareerMode.State;
            var p = CareerPaper(620, 640, "Cep Defteri", CloseCareerPage);
            careerBook = true;
            string marks = "";
            for (int i = 0; i < CareerState.Weeks; i++) marks += i < s.Data.paidWeeks ? " ✓" : " ○";
            CareerRow(p, 188, s.Free ? $"{s.Data.day + 1}. gün, {s.DayName}" : $"{s.Week}. hafta, {s.DayName}", s.Clock);
            CareerRow(p, 152, "Cebindeki para", Cash(s.Money), NotebookGreen);
            if (s.Free) CareerRow(p, 116, "Borç", "Bitti", NotebookGreen);
            else
            {
                CareerRow(p, 116, s.DaysLeft == 1 ? "Kalan borç, yarın sabah" : $"Kalan borç, {s.DaysLeft} gün sonra", Cash(s.Owed), s.Owed > 0 ? NotebookRed : NotebookGreen);
                CareerRow(p, 80, "Yapılan ödemeler", marks.Trim());
            }
            CareerRow(p, 44, "Ün", s.NextTitleFame == 0 ? $"{s.TitleName}, {s.Fame}" : $"{s.TitleName}, {s.Fame} / {s.NextTitleFame}", NotebookDeep);
            CareerRow(p, 8, "Zar hakkı", $"{s.DiceLeft} maç, en çok {Cash(s.StakeCap(RoomRules.Barbut))}");
            CareerRow(p, -28, "Oynanan maç / kazanılan", $"{s.Data.games} / {s.Data.wins}");
            CareerRow(p, -64, "Kazanılan / kaybedilen", $"{Cash(s.Data.won)} / {Cash(s.Data.lost)}");

            int max = (int)Math.Min(s.Money, s.Owed);
            if (max >= 100)
            {
                app.casinoChip = max;
                AmountPicker(p, 16, -124, 500, 100, max, "Ödeme", s.Money < s.Owed ? "cebin" : "borcun", Cash);
                Action(p, "Borca Öde", -194, () =>
                {
                    int paid = s.Pay(app.casinoChip);
                    careerRunner.MoneyChanged();
                    CareerBook();
                    Toast(s.Owed == 0 ? "Bu haftanın borcunu kapattın." : $"{Cash(paid)} ödendi, kalan borç {Cash(s.Owed)}.");
                }, x: 126, w: 200, bg: Pine, h: 42, fontSize: 17);
                Action(p, "Kapat", -194, CloseCareerPage, x: -94, w: 160, bg: Crimson, h: 42, fontSize: 17);
            }
            else Action(p, "Kapat", -194, CloseCareerPage, x: 16, w: 180, bg: Crimson, h: 42, fontSize: 17);
        }

        internal void CareerMorning(MorningReport report, bool slept, Action close)
        {
            var s = CareerMode.State;
            void Done() { CloseCareerPage(); close(); }
            var p = CareerPaper(600, report.DebtDay ? 440 + (report.Seized.Count > 0 ? 76 : 0) : 400, slept ? "Günaydın" : "Sabahı Ettin", Done);
            float y = report.DebtDay ? 104 + (report.Seized.Count > 0 ? 38 : 0) : 84;
            NoteLabel(p, (s.Free ? $"{s.Data.day + 1}. gün" : $"{s.Week}. hafta") + $"   ·   {s.DayName}   ·   {s.Clock}", 24, y, 23, 480, NotebookDeep, 34, FontStyle.Bold);
            y -= 46;
            CareerRow(p, y, report.Fame > 0 ? $"Günlük para, evden +{report.Fame} ün" : "Günlük para", "+" + Cash(report.Allowance), NotebookGreen, 420);
            if (report.DebtDay)
            {
                y -= 38;
                CareerRow(p, y, report.Paid > 0 ? "Haftalık borç kapıda alındı" : "Haftalık borç önceden ödenmişti", report.Paid > 0 ? "-" + Cash(report.Paid) : "✓", NotebookRed, 420);
                if (report.Seized.Count > 0)
                {
                    y -= 42;
                    var names = new System.Collections.Generic.List<string>();
                    foreach (int id in report.Seized) names.Add(CareerGoods.All[id].Name);
                    CareerLine(p, "Paran yetmedi, haciz geldi", y + 8, 21, 460, NotebookRed, FontStyle.Bold);
                    CareerLine(p, string.Join(", ", names), y - 16, 17, 480, NotebookRed);
                }
                y -= 38;
                CareerRow(p, y, "Yapılan ödeme", $"{s.Data.paidWeeks} / {CareerState.Weeks}", NotebookGreen, 420);
            }
            y -= 38;
            CareerRow(p, y, "Cebindeki para", Cash(s.Money), NotebookGreen, 420);
            y -= 38;
            CareerRow(p, y, s.Free ? "Borç" : s.Owed == 0 ? "Bu haftanın borcu" : "Pazartesiye borç", s.Free ? "Yok" : s.Owed == 0 ? "Ödendi" : $"{Cash(s.Owed)}, {s.DaysLeft} gün", s.Owed == 0 ? NotebookGreen : NotebookRed, 420);
            Action(p, "Güne Başla", report.DebtDay ? report.Seized.Count > 0 ? -198 : -160 : -138, Done, x: 20, w: 220, bg: Pine, h: 44, fontSize: 18);
        }

        internal void CareerEndPanel()
        {
            var s = CareerMode.State;
            bool won = s.Phase == CareerPhase.Won;
            careerCard.gameObject.SetActive(false);
            var p = CareerPaper(640, 560, won ? "Borç Bitti!" : "Kapı Çalındı…", null);
            CareerLine(p, won ? "Dört ödemeyi de yaptın, artık borcun yok." : $"Pazartesi sabahı {Cash(s.Owed)} eksik kaldı.",
                156, 24, 500, won ? NotebookGreen : NotebookRed, FontStyle.Bold);
            CareerLine(p, $"Puan  {s.Score:N0}" + (s.Hard ? "  (zor)" : ""), 116, 32, 500, NotebookDeep, FontStyle.Bold);
            CareerRow(p, 70, "Yapılan ödeme / dayandığın gün", $"{s.Data.paidWeeks} / {s.Data.day}");
            CareerRow(p, 34, "Ün", $"{s.TitleName}, {s.Fame}");
            CareerRow(p, -2, "Cebinde kalan", Cash(s.Money), NotebookGreen);
            CareerRow(p, -38, "Evin ve eşyaların", Cash(CareerGoods.Worth(s.Data.goods)));
            CareerRow(p, -74, "Yenilen müdavim", $"{s.RegularsBeaten} / {CareerRegulars.Count}");
            CareerRow(p, -110, "Oynanan maç / kazanma oranı", $"{s.Data.games} / %{s.WinRate}");
            if (won)
            {
                Action(p, "Borçsuz Devam Et", -164, () => { CloseCareerPage(); careerRunner.KeepGoing(); }, x: 130, w: 220, bg: Pine, h: 42, fontSize: 17);
                Action(p, "Zor Oynayış", -164, () => RestartCareer(1), x: -96, w: 190, bg: Crimson, h: 42, fontSize: 17);
                Action(p, "Ana Menü", -212, LeaveHouse, x: 20, w: 180, bg: Walnut, h: 38, fontSize: 16);
                return;
            }
            Action(p, "Yeni Kariyer", -180, () => RestartCareer(s.Data.level), x: 130, w: 200, bg: Pine, h: 44, fontSize: 18);
            Action(p, "Ana Menü", -180, LeaveHouse, x: -90, w: 180, bg: Walnut, h: 44, fontSize: 17);
        }

        // ---------- Masadaki sonuç çubuğu ----------

        internal void CareerResult(int net)
        {
            // Zar masasında sonuç, zarlar durunca görünsün.
            app.StartCoroutine(ShowCareerResult(net, app.View != null && RoomRules.IsDiceGame(app.View.game) ? 2.6f : .8f));
        }

        IEnumerator ShowCareerResult(int net, float delay)
        {
            yield return new WaitForSeconds(delay);
            var s = CareerMode.State;
            if (!CareerMode.AtTable || s.Seated) yield break;
            HideCareerResult();
            careerBar = Surface(careerRoot, 0, 0, 820, 54, "0C100EF4", radius: 14, rimHex: net > 0 ? "7CE6B8AA" : "F5C47866", shadow: true, gradient: .04f);
            careerBar.anchorMin = careerBar.anchorMax = careerBar.pivot = new Vector2(.5f, 0);
            careerBar.anchoredPosition = new Vector2(0, 12);
            careerBar.GetComponent<Image>().raycastTarget = true;
            var text = Label(careerBar, (net > 0 ? $"Kazandın  +{Cash(net)}" : net < 0 ? $"Kaybettin  -{Cash(-net)}" : "Bahsini geri aldın") +
                (careerRunner.LastFame > 0 ? $"  ·  +{careerRunner.LastFame} ün" : "") + $"     Cebinde {Cash(s.Money)}     Saat {s.Clock}", -180, 0, 15, 430, net > 0 ? "9BE3B0" : net < 0 ? "FF9E94" : HudText, 40, FontStyle.Bold);
            text.alignment = TextAnchor.MiddleLeft;
            Action(careerBar, $"Bir Maç Daha ({Cash(s.Data.lastStake)})", 0, app.NewMatch, x: 144, w: 210, bg: Pine, h: 36, accentHex: null, fontSize: 14);
            Action(careerBar, "Masadan Kalk", 0, () => app.Leave(), x: 326, w: 140, bg: Crimson, h: 36, accentHex: null, fontSize: 14);
        }

        internal void HideCareerResult()
        {
            if (careerBar) UnityEngine.Object.Destroy(careerBar.gameObject);
            careerBar = null;
        }

        internal void LeaveCareerTable()
        {
            HideCareerResult();
            Clear();
        }
    }
}
