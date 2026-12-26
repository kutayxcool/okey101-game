using System;
using System.Linq;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Ortak dünyanın ekranları: kendi dünyanı arkadaşlarına açmak, kodla katılmak, ortak hesap ve arkadaşların nerede olduğu.
    public sealed partial class Interface
    {
        // ---------- Menü ----------

        /// <summary>Menüdeki “Arkadaşlarla Oyna”: kendi dünyanı açarsın ya da arkadaşınınkine girersin.</summary>
        internal void WorldPage()
        {
            NotebookPanel("Arkadaşlarla Oyna", "EN ÇOK 4 KİŞİ  ·  TEK DÜNYA", CareerPage);
            string[] rules =
            {
                "Ev, dükkânlar, araçlar ve haftalık borç ortaktır.",
                "Cebindeki para senin, bankadaki ortak hesap hepinizin.",
                "Üretim, satış, servis, yolculuk: her işi birlikte yaparsınız.",
                "Herkes yatınca sabah olur."
            };
            for (int i = 0; i < rules.Length; i++) CareerLine(card, "•  " + Lang.T(rules[i]), 252 - i * 31, 20, 560, align: TextAnchor.MiddleLeft, x: 0);
            NoteLabel(card, "Oyuncu adı:", -186, 112, 22, 180, NotebookInk, 34, FontStyle.Bold, TextAnchor.MiddleLeft);
            var name = NoteField(prefs.name, 112, 360, 96, height: 46);

            var mine = CareerMode.Peek();
            bool playing = mine != null && mine.Phase != CareerPhase.Lost;
            CareerLine(card, !playing ? "Kayıtlı kariyerin yok, açınca yenisi başlar." : mine.Free ? $"Senin dünyan: {mine.Data.day + 1}. gün, {mine.TitleName}"
                : $"Senin dünyan: {mine.Week}. hafta, {mine.DayName}   ·   {mine.TitleName}", 66, 21, 560, NotebookGreen, FontStyle.Bold, x: 0);
            void Open(bool online) { if (SaveName(name.text)) Soon(() => { EnterCareer(!playing); TownLife.Share(app, online); }); }
            NoteButton(card, "Dünyamı İnternette Aç", 14, () => Open(true), x: -140, w: 270, h: 56, inkHex: NotebookGreen, fontSize: 21, stamped: true, rimHex: "175C3699");
            NoteButton(card, "Aynı Ağda Aç", 14, () => Open(false), x: 140, w: 270, h: 56, inkHex: NotebookGreen, fontSize: 21, stamped: true, rimHex: "175C3699");
            CareerLine(card, "Açınca sana bir kod verilir, arkadaşın onunla girer.", -30, 18, 560, NotebookMuted, x: 0);
            NoteRule(card, -60, 540, "A8231B44");
            NoteLabel(card, "Arkadaşının dünyasına katıl", 0, -90, 21, 440, NotebookRed, 28, FontStyle.Bold);
            var where = NoteField(PlayerPrefs.GetString(TownAddress, ""), -142, 460, 0, charLimit: 21, height: 52, placeholderText: "Arkadaşının kodu ya da aynı ağdaki IP adresi");
            where.textComponent.fontSize = 26;
            NoteButton(card, "❂   Dünyasına Katıl", -212, () => { if (SaveName(name.text)) JoinTown(where.text); },
                w: 500, h: 56, inkHex: NotebookDeep, fontSize: 25, stamped: true, rimHex: "1B335C99");
            // Eski sürümün herkesin evi ayrı olan mahallesi kaybolmaz.
            if (TownRoom.Saved() is { } old && old.members.Count > 0)
                NoteButton(card, "Eski ayrı evli mahallemi aç", -272, TownPage, w: 340, h: 34, inkHex: NotebookMuted, fontSize: 17);
        }

        internal void EnterWorld(string[] world)
        {
            if (HouseMode.Active) return;
            EnterHouse(true);
            CareerMode.BeginWorld(this, TownLife.Current, world);
            TownChanged();
        }

        /// <summary>Kurucunun dünyası oyun sürerken açıldı.</summary>
        internal void WorldOpened()
        {
            careerRunner.Home.Guests();
            BuildTown();
            if (worldOpen) WorldPanel();
        }

        // ---------- Y: arkadaşlar ----------

        bool worldOpen;

        // Dünya kapalıyken: açma kâğıdı.
        void OpenWorldPanel()
        {
            var p = CareerPaper(660, 430, "Arkadaşlarla Oyna", CloseCareerPage);
            worldOpen = true;
            bool busy = TownLife.Current;
            CareerLine(p, "Dünyanı aç, arkadaşların senin evine gelsin.", 112, 23, 560, NotebookDeep, FontStyle.Bold, x: 20);
            CareerLine(p, "Ev, dükkân, araç ve borç ortak olur; cebiniz ayrı kalır.", 76, 20, 560, x: 20);
            CareerLine(p, "Kapatınca dünyan sende kalır, tek başına sürdürürsün.", 46, 20, 560, x: 20);
            if (busy) CareerLine(p, "Açılıyor…", -24, 26, 500, NotebookGreen, FontStyle.Bold, x: 20);
            else
            {
                Action(p, "İnternette Aç (kodla)", -10, () => { TownLife.Share(app, true); WorldPanelAgain(); }, x: 20, w: 380, bg: Pine, h: 50, fontSize: 20);
                Action(p, "Aynı Ağda Aç", -70, () => { TownLife.Share(app, false); WorldPanelAgain(); }, x: 20, w: 380, bg: Walnut, h: 50, fontSize: 20);
            }
            Action(p, "Kapat", -150, CloseCareerPage, x: 20, w: 180, bg: Crimson, h: 42, fontSize: 17);
        }

        void WorldPanelAgain() { if (worldOpen) { if (TownLife.On) WorldPanel(); else OpenWorldPanel(); } }

        void WorldPanel()
        {
            var t = TownLife.Current;
            var s = CareerMode.State;
            var folk = Enumerable.Range(0, t.Folk.Length).Where(m => t.Folk[m].here || m == t.Me).OrderBy(m => m != t.Me).ToList();
            var book = (s.Data.kasaBook ?? new System.Collections.Generic.List<KasaLine>()).Take(3).ToList();
            bool debt = !s.Free && s.Owed > 0;
            float h = 424 + folk.Count * 62 + book.Count * 26;
            var p = CareerPaper(840, h, "Dünyamız", CloseCareerPage);
            townOpen = worldOpen = true;
            float y = (h - 40) / 2 - 92;
            if (t.Online)
            {
                CareerLine(p, $"Dünya kodu   {t.Code}", y, 26, 420, NotebookRed, FontStyle.Bold, x: -60);
                Action(p, "Kodu Kopyala", y, () => { GUIUtility.systemCopyBuffer = t.Code; Toast("Dünya kodu kopyalandı."); }, x: 220, w: 150, bg: Walnut, h: 36, fontSize: 15);
            }
            else CareerLine(p, t.Founder ? $"Aynı ağdaki arkadaşın şu adresi yazar:  {LocalAddresses("  ·  ")}{(t.Port == TownWire.DefaultPort ? "" : ":" + t.Port)}" : "Aynı ağdaki dünyadasın", y, 19, 720, NotebookDeep, FontStyle.Bold);
            y -= 34;
            NoteRule(p, y, 720, "A8231B33");
            y -= 32;
            foreach (int m in folk)
            {
                bool me = m == t.Me;
                NoteLabel(p, me ? t.NameOf(m) + "  (sen)" : t.NameOf(m), -210, y + 11, 24, 280, NotebookInk, 34, FontStyle.Bold, TextAnchor.MiddleLeft);
                NoteLabel(p, me ? t.InBed ? "Uyuyor" : "Ayakta" : t.WhereIs(m), -210, y - 13, 17, 280, NotebookMuted, 26, FontStyle.Normal, TextAnchor.MiddleLeft);
                if (!me)
                {
                    int who = m;
                    if (t.TableOf(m) is { started: false } table) Action(p, "Masasına Katıl", y, () => TownJoin(table), x: 6, w: 160, bg: "B8893E", h: 40, fontSize: 16);
                    Action(p, "Para Ver", y, () => TownMoney(who), x: 172, w: 150, bg: Pine, h: 40, fontSize: 16);
                    Action(p, "Yanına Git", y, () => { CloseCareerPage(); t.GoNear(who); }, x: 314, w: 116, bg: Walnut, h: 40, fontSize: 16);
                }
                else Action(p, "Ses Ayarı", y, () =>
                {
                    CloseCareerPage();
                    HouseHud.OpenModal(CloseTownVoice);
                    OpenVoiceCard(careerRoot);
                }, x: 314, w: 116, bg: Walnut, h: 40, fontSize: 16);
                y -= 62;
            }
            if (folk.Count == 1) CareerLine(p, "Henüz gelen yok. Arkadaşın menüden “Arkadaşlarla Oyna” deyip kodunu yazar.", y + 24, 18, 720, NotebookMuted);
            NoteRule(p, y + 8, 720, "A8231B33");
            y -= 20;
            CareerLine(p, $"Ortak hesap   {Cash(s.Data.kasa)}", y, 27, 330, NotebookGreen, FontStyle.Bold, TextAnchor.MiddleLeft, x: -184);
            Action(p, "Yatır", y, () => KasaPage(true), x: 84, w: 104, bg: Pine, h: 40, fontSize: 16);
            Action(p, "Çek", y, () => KasaPage(false), x: 194, w: 104, bg: Walnut, h: 40, fontSize: 16);
            if (debt) Action(p, "Borcu Öde", y, () =>
            {
                int paid = s.PayFromKasa(t.NameOf(t.Me));
                careerRunner.MoneyChanged();
                Toast(paid == 0 ? "Ortak hesapta para yok." : s.Owed == 0 ? "Bu haftanın borcu ortak hesaptan kapandı!" : $"{Cash(paid)} ödendi, {Cash(s.Owed)} kaldı.");
                if (worldOpen) WorldPanel();
            }, x: 313, w: 118, bg: "B8893E", h: 40, fontSize: 16);
            y -= 36;
            CareerLine(p, "Dükkânların, satıcıların ve işyerlerinin parası burada döner. Haftalık borç önce buradan alınır.", y, 16, 700, NotebookMuted);
            y -= 28;
            foreach (var l in book)
            {
                CareerLine(p, $"{Lang.T(CareerState.DayNames[l.day % 7])} {l.minute / 60 % 24:00}:{l.minute % 60:00}   {(l.who == "" ? "" : l.who + " ")}{Lang.T(l.what)}", y, 17, 460, align: TextAnchor.MiddleLeft, x: -120);
                CareerLine(p, (l.amount > 0 ? "+" : "-") + Cash(Math.Abs(l.amount)), y, 17, 200, l.amount > 0 ? NotebookGreen : NotebookRed, FontStyle.Bold, TextAnchor.MiddleRight, 260);
                y -= 26;
            }
            float foot = -(h - 40) / 2 + 44;
            Action(p, "Kapat", foot, CloseCareerPage, x: 130, w: 180, bg: Pine, h: 42, fontSize: 17);
            bool armed = false;
            Button end = null;
            end = Action(p, t.Founder ? "Dünyayı Kapat" : "Dünyadan Ayrıl", foot, () =>
            {
                if (!armed)
                {
                    armed = true;
                    end.GetComponentInChildren<Text>().text = Lang.T("Emin misin?");
                    return;
                }
                CloseCareerPage();
                if (!t.Founder) { LeaveHouse(); return; }
                t.Close();
                CareerMode.Save();
                Toast("Dünyan kapandı, tek başına sürdürüyorsun.");
            }, x: -90, w: 200, bg: Crimson, h: 42, fontSize: 17);
        }

        /// <summary>Ortak hesaba para yatırma ya da çekme.</summary>
        void KasaPage(bool put)
        {
            var s = CareerMode.State;
            long most = put ? s.Money : s.Data.kasa;
            var p = CareerPaper(620, 360, put ? "Ortak Hesaba Yatır" : "Ortak Hesaptan Çek", CloseCareerPage);
            if (most <= 0)
            {
                CareerLine(p, put ? "Cebinde para yok." : "Ortak hesapta para yok.", 20, 23, 500, NotebookRed, FontStyle.Bold);
                Action(p, "Kapat", -100, CloseCareerPage, x: 20, w: 180, bg: Crimson, h: 42, fontSize: 17);
                return;
            }
            CareerLine(p, $"Cebinde {Cash(s.Money)}   ·   Ortak hesapta {Cash(s.Data.kasa)}", 60, 21, 500, NotebookDeep, FontStyle.Bold);
            int max = (int)Math.Min(999999999, most);
            app.casinoChip = Mathf.Clamp(put ? 1000 : max, 1, max);
            AmountPicker(p, 20, -4, 520, 1, max, "Tutar", put ? "cebin" : "hesap", Cash);
            Action(p, put ? "Yatır" : "Çek", -112, () =>
            {
                int sum = app.casinoChip;
                string who = TownLife.On ? TownLife.Current.NameOf(TownLife.Current.Me) : prefs.name;
                bool ok = put ? s.Deposit(sum, who) : s.Withdraw(sum, who);
                careerRunner.MoneyChanged();
                CloseCareerPage();
                Toast(!ok ? "Olmadı, ortak hesap az önce değişti." : put ? $"Ortak hesaba {Cash(sum)} yatırdın." : $"Ortak hesaptan {Cash(sum)} çektin.");
                if (ok) ScreenSound.Play("para", .6f);
            }, x: 126, w: 200, bg: Pine, h: 44, fontSize: 18);
            Action(p, "Vazgeç", -112, CloseCareerPage, x: -94, w: 170, bg: Crimson, h: 44, fontSize: 17);
        }

        // ---------- Uzaktaki arkadaşın işareti ----------

        // Görünmeyen ya da uzaktaki arkadaşın yönü ve uzaklığı; ekranın dışındaysa kenarda bekler.
        void FarTag(Text tag, string name, Vector3 head, Camera eye, float far)
        {
            var at = eye.WorldToScreenPoint(head);
            if (at.z < 0) at = new Vector3(Screen.width - at.x, 0, 0);
            float edge = 60 * Screen.height / 1080f;
            at.x = Mathf.Clamp(at.x, edge * 1.6f, Screen.width - edge * 1.6f);
            at.y = Mathf.Clamp(at.y, edge * 1.6f, Screen.height - edge * 2);
            tag.text = $"{name}\n<size=13>{Mathf.RoundToInt(far)} m</size>";
            tag.color = new Color(.62f, .84f, 1, .86f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(careerRoot, at, null, out var local);
            tag.rectTransform.anchoredPosition = local;
        }
    }
}
