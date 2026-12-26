using System;
using System.Collections;
using System.Linq;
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
        Text careerDay, careerMoney, careerDebt, careerFame, careerUnder, careerFadeText;
        CanvasGroup careerFade;
        bool careerBook;

        // Kariyer parası, kıraathane masalarındaki göstergeyle aynı biçimde yazılır.
        internal static string Cash(long amount) =>
            "$" + amount.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));

        /// <summary>Sent olarak verilen para: 20 → $0,20; tam dolarda küsurat yazılmaz.</summary>
        internal static string Coins(long cents) => cents % 100 == 0 ? Cash(cents / 100)
            : "$" + (cents / 100m).ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));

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
                NoteButton(card, saved.Phase == CareerPhase.Won ? "Borçsuz Devam Et" : "Devam Et", -70, () => Soon(() => EnterCareer(false)), w: 380, h: 62, inkHex: NotebookGreen, fontSize: 30, stamped: true);
            // Yeni kariyer kayıtlı olanın üstüne yazılır: süren bir kariyer varsa ikinci tıklama istenir.
            void Fresh(string label, float x, float y, float w, int level, string ink, int size)
            {
                bool armed = !playing;
                Button b = null;
                b = NoteButton(card, label, y, () =>
                {
                    if (armed) { Soon(() => EnterCareer(true, level)); return; }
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
            NoteButton(card, "Arkadaşlarla Oyna", -276, WorldPage, w: 440, h: 50, inkHex: NotebookDeep, fontSize: 23, stamped: true, rimHex: "1B335C99");
        }

        internal void EnterCareer(bool fresh, int level = 0)
        {
            if (HouseMode.Active) return;
            EnterHouse(true);
            CareerMode.Begin(this, fresh, level);
        }

        void RestartCareer(int level)
        {
            if (TownLife.Shared)
            {
                // Kurucu baştan başlarsa eski dünya kapanır; arkadaş ancak yeni dünyaya girebilir.
                if (!TownLife.Current.Founder) { LeaveHouse(); return; }
                TownLife.Current.Close();
            }
            if (TownLife.On)
            {
                // Mahalle sürer, içinde sıfırdan başlanır.
                TownLife.Current.StartOver();
                CareerMode.End();
                HouseMode.Exit();
                EnterHouse(true);
                CareerMode.BeginTown(this, TownLife.Current, true);
                TownLife.Current.ShopsAgain();
                return;
            }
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

            careerCard = Surface(careerRoot, 0, 0, 262, 158, HudGlass, radius: 12, rimHex: HudRim, gradient: .04f);
            careerCard.anchorMin = careerCard.anchorMax = careerCard.pivot = new Vector2(0, 1);
            careerCard.anchoredPosition = new Vector2(14, -14);
            Surface(careerCard, -127, 0, 3, 130, HudAccent, radius: 1, rimHex: null, gradient: 0f);
            Text Line(float y, int size, string color, float h, FontStyle style = FontStyle.Normal)
            {
                var t = Label(careerCard, "", 4, y, size, 238, color, h, style);
                t.alignment = TextAnchor.MiddleLeft;
                return t;
            }
            careerDay = Line(62, 14, HudAccent, 22, FontStyle.Bold);
            careerMoney = Line(38, 22, Cream, 30, FontStyle.Bold);
            careerDebt = Line(13, 13, HudText, 22);
            careerFame = Line(-8, 13, HudText, 22);
            careerUnder = Line(-8, 12, "FFB070", 22, FontStyle.Bold);
            careerUnder.alignment = TextAnchor.MiddleRight;
            BuildNeeds(-36);
            Line(-64, 11, HudMuted, 18).text = "T · Telefon    Tab · Defter    C · Çanta    H · Ev";

            var shade = Box(careerRoot, 0, 0, 0, 0, "000000");
            Stretch(shade);
            shade.GetComponent<Image>().raycastTarget = true;
            careerFade = shade.gameObject.AddComponent<CanvasGroup>();
            careerFadeText = NoteLabel(shade, "", 0, 0, 30, 900, Cream, 130, FontStyle.Bold);
            SetFade(0);
            BuildTown();
            BuildCity();
            shade.SetAsLastSibling();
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
            careerRoot = careerCard = careerPage = careerBar = machineBar = alarm = null;
            machine = null;
            careerFade = null;
            careerBook = careerCheat = false;
        }

        bool finale;
        internal bool NoticeShown => friendNotice && friendNotice.gameObject.activeInHierarchy;
        /// <summary>Büyük final sırasında köşedeki kartlar gizlenir.</summary>
        internal void FinaleHud(bool on)
        {
            finale = !on;
            // Arkadaştan gelen kutu finali bölmez, bitince görünür.
            if (friendNotice) { friendNotice.gameObject.SetActive(on); friendNoticeUntil = Time.unscaledTime + 6.5f; }
            CloseCareerPage();
            VenueHud(null);
            toast.transform.parent.gameObject.SetActive(false);
            CareerHud();
        }

        internal void CareerHud()
        {
            if (!careerCard) return;
            var s = CareerMode.State;
            careerCard.gameObject.SetActive(!CareerMode.AtTable && s.Running && !DecorEditor.Current && !finale);
            careerDay.text = (s.Free ? $"{s.Data.day + 1}. gün" : $"{s.Week}. hafta") + $"  ·  {s.DayName}  ·  {s.Clock}";
            // Sağında kayıt dışı para yazıyorsa unvana yer kalmaz.
            string goal = s.NextTitleFame == 0 ? "" : $" / {s.NextTitleFame}";
            careerFame.text = s.Dirty > 0 || s.Joined ? $"{Lang.T("Ün")} {s.Fame}{goal}" : $"{s.TitleName}  ·  Ün {s.Fame}{goal}";
            careerMoney.text = s.Chips > 0 ? "Fiş " + Cash(s.Chips) : "Cebinde " + Cash(s.Money);
            careerUnder.text = s.Dirty > 0 ? $"{Lang.T("Kaçak")} {Cash(s.Dirty)}" : s.Joined ? $"{Lang.T("Ortak")} {Cash(s.Data.kasa)}" : "";
            careerUnder.color = ColorOf(s.Dirty > 0 ? "FFB37A" : "8FE0B0");
            bool last = s.DaysLeft == 1;
            careerDebt.text = s.Free ? "Borcun yok" : s.Owed == 0 ? "Bu haftanın borcu ödendi"
                : s.Chips > 0 ? $"Nakit {Cash(s.Money)}  ·  Borç {Cash(s.Owed)}"
                : $"Borç {Cash(s.Owed)}  ·  {(last ? "yarın sabah!" : s.DaysLeft + " gün kaldı")}";
            ShowNeeds();
            careerDebt.color = ColorOf(s.Owed == 0 ? "9BE3B0" : last && s.Payable + s.DailyIncome < s.Owed ? "FF9E94" : HudText);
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
            Okey.Game.Phone.Current?.Close(true);
            CloseCareerPage();
            toast.transform.parent.gameObject.SetActive(false); // sayfanın üstünü örtmesin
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

        internal bool CareerPageOpen => careerPage;

        internal void CloseCareerPage()
        {
            careerBook = careerCheat = townOpen = bagOpen = false;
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
            var p = CareerPaper(660, 550, "Yeni Bir Pazartesi", CloseCareerPage);
            string[] lines =
            {
                $"Cebinde {Cash(CareerState.StartMoney)} var. Her sabah {Cash(CareerState.DailyMoney)} daha gelir.",
                $"Pazartesi sabahına kadar {Cash(CareerMode.State.Owed)} bulmalısın.",
                "Bulamazsan önce eşyalarına haciz gelir, sonra oyun biter.",
                "",
                "Koridorun ucundaki kapıdan çık, merdivenle sokağa in.",
                "Sola dön: sokağın sonunda sağda Çiçek Kıraathanesi.",
                "Bir masaya bakıp E'ye bas. Gece yatağında F ile uyu.",
                "T ile telefonunu aç: bankadan borcunu öde, taksi çağır, ara.",
                "H ile bulunduğun yerden doğruca eve dön; uzaktaysan yol parası kesilir.",
                TownLife.On ? "Y ile arkadaşlarını gör: ortak hesap, para, yanına gitme." : "Y ile dünyanı arkadaşlarına aç, birlikte oynayın."
            };
            for (int i = 0; i < lines.Length; i++)
                CareerLine(p, lines[i], 150 - i * 34, 23, 520, style: i < 3 ? FontStyle.Bold : FontStyle.Normal);
            Action(p, "Haydi Bakalım", -210, CloseCareerPage, x: 20, w: 240, bg: Pine, h: 44, fontSize: 18);
        }

        internal static string CareerSportName(CareerTable t) => t.Game == RoomRules.Dart ? t.Variant == 1 ? "Dart 501" : "Dart 301" : RoomRules.PoolVariantNames[t.Variant];

        static string CareerStakes(int game, int variant) => game switch
        {
            RoomRules.Dart => $"2 kişi, {(variant == 1 ? 501 : 301)}'den geriye, çiftle biter\nPuanını önce sıfırlayan iki bahsi alır",
            RoomRules.Bilardo when variant == 1 => "2 kişi, deliksiz masa, 5 sayı\nBeş sayıya önce ulaşan iki bahsi alır",
            RoomRules.Bilardo => "2 kişi, takımını sok, sonra siyahı\nKazanan iki bahsi alır, siyahı erken sokan kaybeder",
            RoomRules.Okey => "4 kişi, 3 el\nBirinci bahsinin 3 katını, ikinci bahsini geri alır",
            RoomRules.Pisti => "4 kişi eşli, 101 sayı\nKazanan taraf bahsinin 2 katını alır",
            RoomRules.Batak => "4 kişi, ihaleli tekli, 5 el\nKazanan ortadaki dört bahsi alır",
            RoomRules.BuyukZar => "4 kişi, tek atış\nEn büyük atan ortadaki dört bahsi alır",
            RoomRules.Barbut => "4 kişi, 6-6 kazanır, 1-1 yanar\nKazanan ortadaki dört bahsi alır",
            RoomRules.Satranc => "2 kişi, kişi başı 10 dakika\nKazanan iki bahsi alır, berabere biterse bahsin geri gelir",
            RoomRules.Tombala => "6 kişi, 90 taş; çinkoda havuzun %15'i ve %25'i\nTombala yapan kalan %60'ı alır",
            RoomRules.KizmaBirader => "4 kişi, ikişer piyon\nPiyonlarını eve ilk sokan ortadaki dört bahsi alır",
            RoomRules.Blof => "4 kişi, kartını kapalı at, inandır\nElini ilk bitiren ortadaki dört bahsi alır",
            RoomRules.BilekGuresi => "2 kişi, iki raunt alan kazanır\nKazanan iki bahsi alır",
            RoomRules.AmiralBatti => "2 kişi, beşer gizli gemi\nRakibin filosunu ilk batıran iki bahsi alır",
            RoomRules.Dama => "2 kişi, Türk daması, tek oyun\nKazanan iki bahsi alır, berabere biterse bahsin geri gelir",
            _ => "2 kişi, tek oyun\nKazanan iki bahsi alır, mars bir bahis daha götürür"
        };

        static string CareerTime(int minutes) => minutes < 60 ? $"{minutes} dakika"
            : minutes % 60 == 0 ? $"{minutes / 60} saat" : $"{minutes / 60} saat {minutes % 60} dakika";

        /// <param name="choice">Boş masada seçilen oyun; -1 masanın kendi oyunu.</param>
        /// <param name="friendly">Beceri masasını arkadaşlarla kurmak için bahis seçimi; değilse rakip merdiveni açılır.</param>
        internal void CareerSitPanel(int table, int choice = -1, bool friendly = false)
        {
            var s = CareerMode.State;
            var spot = careerRunner.Tables[table];
            if (TownLife.On && TownLife.Current.At(s.Place, spot.At) is { } theirs) { TownJoin(theirs); return; }
            bool friends = TownLife.On && !TownLife.Current.Lost && spot.Regular < 0 && TownLife.Current.Friends.Any();
            int game = choice >= 0 ? choice : spot.Game, min = s.MinStakeAt(spot.Venue), asked = 0;
            if (RoomRules.IsCasinoGame(game)) { CareerCasinoPanel(table); return; }
            bool skilled = spot.Regular < 0 && Challengers.Row(game) >= 0 && spot.Venue != CareerVenue.Ev;
            if (skilled && !friendly) { LadderPage(table, game); return; }
            // Müdavim kendi oyununu ister; boş masada eğlence oyunlarından biri de açılabilir.
            var side = spot.Regular < 0 ? CareerState.SideGames(spot.Venue) : new int[0];
            float grow = side.Length > 0 ? 34 : 0;
            int max = (int)Math.Min(s.StakeCap(game), s.Money);
            bool regular = spot.Regular >= 0, rematch = regular && s.WantsRematch(spot.Regular, out asked);
            bool ok = s.CanPlay(game, min, out var why, spot.Venue);
            var p = CareerPaper(660, (regular ? 530 : 440) + grow * 2, RoomRules.IsSportGame(game) ? CareerSportName(spot) : RoomRules.GameNames[game] + " Masası", CloseCareerPage);
            float y = 104 - grow;
            if (side.Length > 0)
            {
                var all = new[] { spot.Game }.Concat(side).Distinct().ToArray();
                float w = 540f / all.Length;
                for (int i = 0; i < all.Length; i++)
                {
                    int pick = all[i];
                    Action(p, RoomRules.GameNames[pick], 98 + grow, () => CareerSitPanel(table, pick), x: 20 + (i - (all.Length - 1) * .5f) * w, w: w - 8, bg: pick == game ? Pine : Walnut, h: 38, fontSize: all.Length > 4 ? 14 : 16);
                }
            }
            if (regular)
            {
                var who = CareerRegulars.All[spot.Regular];
                int beaten = s.Data.beaten[spot.Regular];
                CareerLine(p, $"{who.Name}  ·  {who.Trait}", 148, 25, 540, NotebookRed, FontStyle.Bold);
                CareerLine(p, $"“{(rematch ? who.Rematch : who.Greeting)}”", 116, 20, 540, NotebookInk, FontStyle.Italic);
                CareerLine(p, rematch ? $"Rövanş istiyor: en az {Cash(asked)} koyarsan +{s.RivalFame(true)} ün"
                    : beaten > 0 ? $"Onu {beaten} kez yendin. Bir daha yenersen +{s.RivalFame(false)} ün" : $"Yenersen +{s.RivalFame(false)} ün, yarın da rövanş ister",
                    86, 20, 540, rematch ? NotebookRed : NotebookGreen, FontStyle.Bold);
                y = 48;
            }
            var stakes = CareerStakes(game, spot.Variant).Split('\n');
            int skill = s.OpponentSkill(game, spot.Regular, rematch);
            CareerLine(p, skill < 0 || skilled ? stakes[0] : $"{stakes[0]}  ·  rakip: {CareerState.SkillNames[skill].ToLower(Turkish)}", y, 23, 540, NotebookDeep, FontStyle.Bold);
            CareerLine(p, stakes[1], y - 32, 22, 540);
            CareerLine(p, s.InTown ? $"Saat {s.Clock}, sen oynarken de işler" : $"Saat {s.Clock}, yaklaşık {CareerTime(s.TableMinutes(game))} sürer", y - 64, 22, 520, NotebookGreen);
            if (!ok)
            {
                CareerLine(p, why, y - 128, 23, 520, NotebookRed, FontStyle.Bold);
                Action(p, "Kapat", (regular ? -194 : -150) - grow, CloseCareerPage, x: 20, w: 200, bg: Crimson, h: 42, fontSize: 17);
                return;
            }
            app.casinoChip = Mathf.Clamp(rematch ? asked : s.Data.lastStake > 0 ? s.Data.lastStake : min, min, max);
            AmountPicker(p, 20, y - 124, 520, min, max, "Bahis", max < s.Money ? "masa sınırı" : "cebin", Cash);
            CareerLine(p, CareerState.IsDice(game) ? $"Zar sınırı {Cash(s.StakeCap(game))}, ünle artar. Bugün {s.DiceLeft} zar maçın kaldı."
                : game == RoomRules.Tombala && s.TombalaNight ? $"Tombala gecesi: kazanana bahsi kadar ek ödül, en çok {Cash(CareerState.NightMost)}."
                : $"Maç bitmeden kalkarsan bahsin masada kalır, ünün {CareerState.FleePenalty} düşer.", y - 176, 19, 520, NotebookMuted);
            float foot = (regular ? -194 : -142) - grow;
            // Mutfak masasında yalnız oturulmaz.
            if (spot.Venue != CareerVenue.Ev && !skilled) Action(p, RoomRules.IsSportGame(game) ? "Oyna" : "Masaya Otur", foot, () =>
            {
                int stake = app.casinoChip;
                CloseCareerPage();
                careerRunner.Sit(table, stake, game);
            }, x: friends ? 14 : 130, w: friends ? 170 : 210, bg: Pine, h: 44, fontSize: friends ? 17 : 18);
            if (friends)
                Action(p, "Arkadaşlarla", foot, () =>
                {
                    int stake = app.casinoChip;
                    CloseCareerPage();
                    careerRunner.HostTable(table, stake, game);
                }, x: 198, w: 186, bg: "B8893E", h: 44, fontSize: 17);
            if (skilled) Action(p, "Rakiplere Dön", foot, () => CareerSitPanel(table, game), x: 14, w: 170, bg: Walnut, h: 44, fontSize: 17);
            Action(p, "Vazgeç", foot, CloseCareerPage, x: friends ? -156 : -96, w: friends ? 150 : 170, bg: Crimson, h: 44, fontSize: 17);
        }

        static readonly System.Globalization.CultureInfo Turkish = new("tr-TR");

        // ---------- Cemal Dayı'nın işleri ----------

        // Verilen işin defterdeki tek satırlık hâli.
        static string QuestLine(CareerState s) => s.QuestReady ? "Bitti, Cemal Dayı'ya uğra" : s.Quest switch
        {
            CareerQuest.Tea => $"Çay dağıt, {s.Data.questStep} / {CareerState.TeaCups}",
            CareerQuest.Parcel => "Paketi Hamdi'ye götür",
            CareerQuest.Beat => $"Yen: {CareerRegulars.All[s.Data.questTarget].Name}",
            _ => s.QuestOffered ? "Cemal Dayı'nın bir işi var" : "Yarın yeni iş var"
        };

        internal void CareerCemal()
        {
            var s = CareerMode.State;
            var p = CareerPaper(640, 420, "Cemal Dayı", CloseCareerPage);
            int target = s.Data.questTarget;
            var kind = s.QuestOffered ? s.TodaysQuest(out target) : s.Quest;
            var who = CareerRegulars.All[target];
            string[] lines = s.QuestReady ? new[] { "“Aferin sana, işi hallettin.", "Al bakalım, hak ettin.”" }
                : !s.QuestOffered && kind == CareerQuest.None ? new[] { "“Bugünlük işim yok evlat.", "Otur bir çay iç, yarın gel.”" }
                : kind switch
                {
                    CareerQuest.Tea => new[] { "“Belim tutuldu bugün. Şu tepsiyi al,", $"masadakilere {CareerState.TeaCups} çay dağıt.”" },
                    CareerQuest.Parcel => new[] { "“Beylerbeyi'ndeki Ocakçı Hamdi çay bekliyor.", "Şu paketi otobüsle götür, eline ver.”" },
                    _ => new[] { $"“Beylerbeyi'nde {who.Name} var,", $"{RoomRules.GameNames[who.Game]} oynar, burnu havada. Git bir yen şunu.”" }
                };
            for (int i = 0; i < lines.Length; i++) CareerLine(p, lines[i], 88 - i * 34, 23, 540, style: FontStyle.Italic);
            var (money, fame) = s.RewardOf(kind);
            if (kind != CareerQuest.None)
            {
                CareerLine(p, $"Karşılığı {Cash(money)} ve +{fame} ün", 2, 23, 520, NotebookGreen, FontStyle.Bold);
                if (!s.QuestOffered && !s.QuestReady) CareerLine(p, QuestLine(s), -40, 22, 520, NotebookDeep, FontStyle.Bold);
            }
            if (s.QuestReady)
                Action(p, "Hakkını Al", -132, () => { CloseCareerPage(); careerRunner.Errands.Finish(); }, x: 20, w: 220, bg: Pine, h: 44, fontSize: 18);
            else if (s.QuestOffered)
            {
                Action(p, "Tamam, Hallederim", -132, () => { CloseCareerPage(); careerRunner.Errands.Take(); }, x: 130, w: 220, bg: Pine, h: 44, fontSize: 18);
                Action(p, "Şimdi Olmaz", -132, CloseCareerPage, x: -96, w: 180, bg: Crimson, h: 44, fontSize: 17);
            }
            else Action(p, "Kapat", -132, CloseCareerPage, x: 20, w: 180, bg: Crimson, h: 44, fontSize: 17);
            Action(p, "Ocaktan bir şey al", -84, () => CounterPage("Cemal Dayı'nın Ocağı", "Ne içersin evlat?", Dishes.TeaHouse, CareerCemal), x: 20, w: 220, bg: Walnut, h: 32, fontSize: 15);
        }

        // ---------- Otobüs durağı ----------

        internal void CareerBusPanel()
        {
            var s = CareerMode.State;
            string title = s.OwnsCar ? "Nereye Sürüyorsun?" : s.BusRuns ? "Otobüs Durağı" : "Gece Taksisi";
            float lift = (CareerPlaces.Served.Length - 3) * 39; // her semt bir satır
            var p = CareerPaper(660, 460 + lift * 2, title, CloseCareerPage);
            CareerLine(p, s.OwnsCar ? $"Saat {s.Clock}. Araban kapıda, yol parası yok."
                : s.BusRuns ? $"Saat {s.Clock}. Otobüs gelmek üzere, {(s.BusPrice == 0 ? "şoför senden para almıyor" : $"bilet {Cash(s.BusPrice)}")}."
                : $"Saat {s.Clock}. Gece yarısından sonra otobüs yok, taksi {Cash(s.NightTaxi)}.", 118 + lift, 22, 520, NotebookDeep, FontStyle.Bold);
            float y = 56 + lift;
            foreach (var place in CareerPlaces.Served)
            {
                if (place == s.Place) continue;
                int minutes = CareerState.RideMinutes(s.Place, place, s.OwnsCar || !s.BusRuns);
                var to = place;
                NoteLabel(p, CareerState.PlaceNames[(int)place], -26, y + 10, 25, 380, NotebookInk, 34, FontStyle.Bold, TextAnchor.MiddleLeft);
                NoteLabel(p, $"{CareerTime(minutes)} yol" + (s.RideFare > 0 ? $"   ·   {Cash(s.RideFare)}" : "   ·   bedava"), -26, y - 20, 19, 380, NotebookMuted, 28, FontStyle.Normal, TextAnchor.MiddleLeft);
                Action(p, s.OwnsCar ? "Sür" : "Bin", y - 4, () => { CloseCareerPage(); careerRunner.Travel(to); }, x: 214, w: 120, bg: Pine, h: 42, fontSize: 18);
                NoteRule(p, y - 46, 520, "A8231B33");
                y -= 78;
            }
            if (!s.OwnsCar && s.Money < (s.BusRuns ? s.BusPrice : s.NightTaxi))
                CareerLine(p, "Paran eksik ama şoför yolda bırakmaz: cebinde ne varsa onu alır.", -112 - lift, 19, 520, NotebookRed);
            Action(p, "Vazgeç", -164 - lift, CloseCareerPage, x: 20, w: 180, bg: Crimson, h: 42, fontSize: 17);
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
            int shares = 0;
            for (int i = 0; i < CareerState.Shares.Length; i++) shares += s.Held(i);
            int rows = 9 + (s.Free ? 0 : 1) + (s.Loan > 0 ? 1 : 0) + (s.Credit > 0 ? 1 : 0) + (s.Mobile.Balance > 0 ? 1 : 0) + (shares > 0 ? 1 : 0);
            float gap = rows > 11 ? 31 : 34;
            var p = CareerPaper(720, 716, "Cep Defteri", CloseCareerPage);
            careerBook = true;
            BookTabs(p, 0, 240);
            string marks = "", waiting = "";
            for (int i = 0; i < CareerState.Weeks; i++) marks += i < s.Data.paidWeeks ? " ✓" : " ○";
            for (int i = 0; i < CareerRegulars.Count; i++)
                if (s.WantsRematch(i, out int asked)) waiting += (waiting == "" ? "" : ", ") + $"{CareerRegulars.All[i].Name} ({Cash(asked)})";
            float y = 230;
            void Row(string label, string value, string ink = NotebookDeep) => CareerRow(p, y -= gap, label, value, ink, 520);
            Row(s.Free ? $"{s.Data.day + 1}. gün, {s.DayName}" : $"{s.Week}. hafta, {s.DayName}", s.Clock);
            Row("Cebindeki para", Cash(s.Money), NotebookGreen);
            if (s.Free) Row("Borç", "Bitti", NotebookGreen);
            else
            {
                Row(s.DaysLeft == 1 ? "Kalan borç, yarın sabah" : $"Kalan borç, {s.DaysLeft} gün sonra", Cash(s.Owed), s.Owed > 0 ? NotebookRed : NotebookGreen);
                Row("Yapılan ödemeler", marks.Trim());
            }
            if (s.Loan > 0) Row(s.LoanDaysLeft <= 1 ? "Tefeciye borç, yarın sabah" : $"Tefeciye borç, {s.LoanDaysLeft} gün", Cash(s.Loan), NotebookRed);
            Row("Ün", s.NextTitleFame == 0 ? $"{s.TitleName}, {s.Fame}" : $"{s.TitleName}, {s.Fame} / {s.NextTitleFame}");
            Row("Zar hakkı", $"{s.DiceLeft} maç, en çok {Cash(s.StakeCap(RoomRules.Barbut))}");
            Row("Cemal'in işi", QuestLine(s), s.QuestReady ? NotebookGreen : NotebookDeep);
            Row("Yenilen müdavim", $"{s.RegularsBeaten} / {CareerRegulars.Count}");
            Row("Oynanan maç / kazanılan", $"{s.Data.games} / {s.Data.wins}");
            Row("Kazanılan / kaybedilen", $"{Cash(s.Data.won)} / {Cash(s.Data.lost)}");
            if (s.Credit > 0) Row(s.CreditDaysLeft <= 1 ? "Banka kredisi, yarın" : $"Banka kredisi, {s.CreditDaysLeft} gün", Cash(s.Credit), NotebookRed);
            if (s.Mobile.Balance > 0) Row(MobileCasino.AppName, Cash(s.Mobile.Balance));
            if (shares > 0) Row("Borsadaki kâğıtların", Cash(s.MarketWorth));
            if (waiting != "") CareerLine(p, "Rövanş bekleyen: " + waiting, y - 34, 18, 600, NotebookRed, FontStyle.Bold);
            if (s.Owed > 0) CareerLine(p, "Borcunu telefondaki bankadan ödersin (T).", -246, 20, 520, NotebookDeep, FontStyle.Bold);
            Action(p, "Kapat", -288, CloseCareerPage, x: 16, w: 180, bg: Crimson, h: 42, fontSize: 17);
        }

        internal void CareerMorning(MorningReport report, bool slept, Action close)
        {
            var s = CareerMode.State;
            void Done() { CloseCareerPage(); close(); }
            string caller = "";
            for (int i = 0; i < CareerRegulars.Count; i++)
                if (s.WantsRematch(i, out int asked) && s.Data.rematch[i] - 1 == s.Data.day) caller = $"{CareerRegulars.All[i].Name} haber yolladı: {Cash(asked)} bahisle rövanş istiyor.";
            bool lender = report.LoanPaid >= 0;
            // Haciz önce mekândaki eşyaya, sonra eve gelir.
            var taken = new System.Collections.Generic.List<string>(report.Taken);
            foreach (int id in report.Seized) taken.Add(CareerGoods.All[id].Name);
            // Dün kapısını açan her mekânın kârı bir satırdır.
            var shops = new System.Collections.Generic.List<Venue>();
            foreach (var v in s.Venues) if (v.D.last.guests + v.D.last.sales + v.D.last.wages + v.D.last.spent + v.D.last.fines > 0) shops.Add(v);
            float extra = (lender ? s.Loan > 0 ? 62 : 38 : 0) + shops.Count * 38;
            var p = CareerPaper(600, (report.DebtDay ? 440 + (taken.Count > 0 ? 76 : 0) : 400) + extra, slept ? "Günaydın" : "Sabahı Ettin", Done);
            float y = (report.DebtDay ? 104 + (taken.Count > 0 ? 38 : 0) : 84) + extra / 2;
            NoteLabel(p, (s.Free ? $"{s.Data.day + 1}. gün" : $"{s.Week}. hafta") + $"   ·   {s.DayName}   ·   {s.Clock}", 24, y, 23, 480, NotebookDeep, 34, FontStyle.Bold);
            y -= 46;
            CareerRow(p, y, report.Fame > 0 ? $"Günlük para, evden +{report.Fame} ün" : "Günlük para", "+" + Cash(report.Allowance), NotebookGreen, 420);
            foreach (var v in shops)
            {
                y -= 38;
                long net = v.D.last.sales - v.D.last.wages - v.D.last.spent - v.D.last.fines;
                CareerRow(p, y, $"{v.Name}, dün", net > 0 ? "+" + Cash(net) : net < 0 ? "-" + Cash(-net) : Cash(0), net >= 0 ? NotebookGreen : NotebookRed, 420);
            }
            if (report.DebtDay)
            {
                y -= 38;
                CareerRow(p, y, report.Paid > 0 ? "Haftalık borç kapıda alındı" : "Haftalık borç önceden ödenmişti", report.Paid > 0 ? "-" + Cash(report.Paid) : "✓", NotebookRed, 420);
                if (taken.Count > 0)
                {
                    y -= 42;
                    int more = taken.Count - 3;
                    if (more > 1) taken.RemoveRange(3, more);
                    CareerLine(p, "Paran yetmedi, haciz geldi", y + 8, 21, 460, NotebookRed, FontStyle.Bold);
                    CareerLine(p, string.Join(", ", taken) + (more > 1 ? $" ve {more} parça daha" : ""), y - 16, 17, 500, NotebookRed);
                }
                y -= 38;
                CareerRow(p, y, "Yapılan ödeme", $"{s.Data.paidWeeks} / {CareerState.Weeks}", NotebookGreen, 420);
            }
            if (lender)
            {
                y -= 38;
                CareerRow(p, y, "Tefeciye kapıda ödenen", "-" + Cash(report.LoanPaid), NotebookRed, 420);
                if (s.Loan > 0)
                {
                    y -= 24;
                    CareerLine(p, $"Yetmedi: {Cash(s.Loan)} oldu, yarın yine gelirler", y - 4, 18, 460, NotebookRed);
                }
            }
            y -= 38;
            CareerRow(p, y, "Cebindeki para", Cash(s.Money), NotebookGreen, 420);
            y -= 38;
            CareerRow(p, y, s.Free ? "Borç" : s.Owed == 0 ? "Bu haftanın borcu" : "Pazartesiye borç", s.Free ? "Yok" : s.Owed == 0 ? "Ödendi" : $"{Cash(s.Owed)}, {s.DaysLeft} gün", s.Owed == 0 ? NotebookGreen : NotebookRed, 420);
            if (caller != "") CareerLine(p, caller, y - 32, 17, 520, NotebookDeep, FontStyle.Bold);
            Action(p, "Güne Başla", (report.DebtDay ? taken.Count > 0 ? -198 : -160 : -138) - extra / 2, Done, x: 20, w: 220, bg: Pine, h: 44, fontSize: 18);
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
            CareerRow(p, -38, "Evin ve eşyaların", Cash(CareerGoods.Worth(s.Data.goods) + s.HomeDecorWorth));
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
            string why = null;
            if (!CareerMode.AtTable || s.Seated) yield break;
            HideCareerResult();
            var spot = careerRunner.Tables[careerRunner.Table];
            int min = s.MinStakeAt(spot.Venue), max = (int)Math.Min(s.StakeCap(spot.Game), s.Money), level = careerRunner.Level;
            bool again = !careerRunner.CupTable && (level >= 0 ? s.CanFace(careerRunner.Playing, level, out why, spot.Venue) : s.CanPlay(spot.Game, min, out why, spot.Venue));
            careerBar = Surface(careerRoot, 0, 0, 860, careerRunner.CupTable ? 54 : 108, "0C100EF4", radius: 14, rimHex: net > 0 ? "7CE6B8AA" : "F5C47866", shadow: true, gradient: .04f);
            careerBar.anchorMin = careerBar.anchorMax = careerBar.pivot = new Vector2(.5f, 0);
            careerBar.anchoredPosition = new Vector2(0, 12);
            careerBar.GetComponent<Image>().raycastTarget = true;
            var text = Label(careerBar, careerRunner.CupTable ? $"{careerRunner.CupLine}     Saat {s.Clock}" : (net > 0 ? $"Kazandın  +{Cash(net)}" : net < 0 ? $"Kaybettin  -{Cash(-net)}" : "Bahsini geri aldın") +
                (careerRunner.LastFame > 0 ? $"  ·  +{careerRunner.LastFame} ün" : "") + $"     Cebinde {Cash(s.Money)}     Saat {s.Clock}", careerRunner.CupTable ? -130 : 0, careerRunner.CupTable ? 0 : 29, 16, careerRunner.CupTable ? 570 : 820, net > 0 ? "9BE3B0" : net < 0 ? "FF9E94" : HudText, 40, FontStyle.Bold);
            text.alignment = careerRunner.CupTable ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            if (careerRunner.CupTable)
            {
                Action(careerBar, careerRunner.BoutExit, 0, () => app.Leave(), x: 300, w: 180, bg: Pine, h: 36, accentHex: null, fontSize: 15);
                yield break;
            }
            // Arkadaşlarla kurulan masada bahis aynı kalır, yeni maçı masayı kuran başlatır.
            if (careerRunner.Shared)
            {
                Label(careerBar, app.Host ? $"Bahis aynı: {Cash(s.Data.lastStake)}" : "Yeni maçı masayı kuran başlatır.", -190, -20, 15, 440, HudText, 40, FontStyle.Bold);
                if (app.Host && again && s.Money >= s.Data.lastStake) Action(careerBar, "Bir Maç Daha", -20, () => app.NewMatch(s.Data.lastStake), x: 144, w: 180, bg: Pine, h: 42, accentHex: null, fontSize: 16);
            }
            // Seviyeli rakibin bahsi sabittir, günde belli sayıda oynar.
            else if (level >= 0)
            {
                var who = Challengers.Of(careerRunner.Playing, level);
                Label(careerBar, again ? $"{who.Name}: bahis {Cash(s.Data.lastStake)}, bugün {s.FacesLeft(careerRunner.Playing, level)} maç daha" : why, -170, -20, 15, 500, again ? HudText : "FFC98A", 40, FontStyle.Bold);
                if (again) Action(careerBar, "Bir Maç Daha", -20, () => app.NewMatch(s.Data.lastStake), x: 144, w: 180, bg: Pine, h: 42, accentHex: null, fontSize: 16);
            }
            // Yeni maçın bahsi burada değişir; masadan kalkmaya gerek yok.
            else if (again)
            {
                app.casinoChip = Mathf.Clamp(s.Data.lastStake, min, max);
                AmountPicker(careerBar, -186, -20, 460, min, max, "Bahis", max < s.Money ? "masa sınırı" : "cebin", Cash);
                Action(careerBar, "Bir Maç Daha", -20, () => app.NewMatch(app.casinoChip), x: 144, w: 180, bg: Pine, h: 42, accentHex: null, fontSize: 16);
            }
            else Label(careerBar, why, -130, -20, 15, 560, "FFC98A", 40, FontStyle.Bold);
            Action(careerBar, "Masadan Kalk", -20, () => app.Leave(), x: 332, w: 170, bg: Crimson, h: 42, accentHex: null, fontSize: 16);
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
