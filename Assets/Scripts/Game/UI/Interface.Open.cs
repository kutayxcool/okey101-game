using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Salonun hafta sonu turnuvası: sekiz kişilik tablo, kayıt ve sıradaki maç.
    public sealed partial class Interface
    {
        internal void OpenPage()
        {
            var s = CareerMode.State;
            var c = s.Cup;
            if (!s.OpenToday)
            {
                int d = s.Data.day % 7;
                var q = CareerPaper(640, 380, "Hafta Sonu Turnuvaları", CloseCareerPage);
                CareerLine(q, "Cumartesi bilardo, pazar dart", 66, 25, 540, NotebookRed, FontStyle.Bold);
                CareerLine(q, $"Sıradaki {5 - d} gün sonra. Sekiz kişi, üç tur, birinciye {Cash(CareerState.OpenMoney[0])}.", 28, 21, 540);
                CareerLine(q, $"Kayıt {Cash(CareerState.OpenFee)}; o gün bu tahtadan yapılır.", -4, 21, 540);
                CareerLine(q, c.poolCups + c.dartCups == 0 ? "Duvarda daha senin adın yok." : $"Kupaların: {c.poolCups} bilardo, {c.dartCups} dart", -40, 21, 540, NotebookGreen, FontStyle.Bold);
                Action(q, "Kapat", -112, CloseCareerPage, x: 14, w: 180, bg: Crimson, h: 44, fontSize: 17);
                return;
            }
            bool can = s.CanJoinOpen(out var why), ready = s.CanSitBout(Bout.Open, out var wait);
            var p = CareerPaper(1080, 640, s.OpenTitle, CloseCareerPage);
            string when = c.over ? $"Kupayı {(c.wins[6] == 0 && c.joined ? "sen aldın" : s.OpenChampion + " aldı")}" : c.joined ? $"{CareerState.OpenRounds[c.round]}: rakibin {s.OpenRival}" : $"Kayıt {Cash(CareerState.OpenFee)}, bugün gece yarısına kadar";
            CareerLine(p, $"{(s.OpenGame == RoomRules.Dart ? "Dart 301" : "Sekiz top")}  ·  {when}", 218, 22, 900, NotebookRed, FontStyle.Bold);

            const float Wide = 214, Tall = 74;
            float X(int m) => 14 + (m < 4 ? m < 2 ? -376 : 376 : m < 6 ? m == 4 ? -150 : 150 : 0);
            float Y(int m) => m < 4 ? 104 - m % 2 * 172 : m < 6 ? 18 : -106;
            var rule = new Color(.36f, .26f, .16f, .5f);
            void Bar(float x0, float y0, float x1, float y1)
            {
                var i = Rect(p, (x0 + x1) / 2, (y0 + y1) / 2, Mathf.Max(2.5f, Mathf.Abs(x1 - x0)), Mathf.Max(2.5f, Mathf.Abs(y1 - y0))).gameObject.AddComponent<Image>();
                i.color = rule;
                i.raycastTarget = false;
            }
            for (int m = 0; m < 4; m++)
            {
                float side = m < 2 ? 1 : -1, a = X(m) + side * Wide / 2, b = X(4 + m / 2);
                Bar(a, Y(m), b, Y(m));
                Bar(b, Y(m), b, Y(4));
            }
            foreach (int m in new[] { 4, 5 }) Bar(X(m), Y(m), X(m), Y(6));
            Bar(X(4), Y(6), X(5), Y(6));
            for (int m = 0; m < CareerState.OpenMatches; m++)
            {
                var (a, b) = s.OpenPair(m);
                int won = c.wins[m], round = m < 4 ? 0 : m < 6 ? 1 : 2;
                bool final = m == 6, now = !c.over && round == c.round;
                float w = final ? 236 : Wide, h = final ? 88 : Tall;
                var cell = Surface(p, X(m), Y(m), w, h, final ? "E8CF8CFF" : "F1E4C6FF", radius: 10, rimHex: now ? "B3261EFF" : final ? "9A6A08FF" : "8A6A4488", gradient: 0f);
                foreach (var (who, up) in new[] { (a, 1), (b, -1) })
                {
                    float y = up * (final ? 20 : 17f);
                    bool me = c.joined && who == 0, through = won >= 0 && won == who, gone = won >= 0 && who >= 0 && won != who;
                    if (through) Surface(cell, 0, y, w - 8, final ? 38 : 31, "4F8A4A55", radius: 7, rimHex: null, gradient: 0f);
                    var name = NoteLabel(cell, who < 0 ? "?" : c.names[who], 0, y + 4, final ? 22 : 19, w - 18, me ? NotebookRed : gone || who < 0 ? NotebookMuted : NotebookInk, 30, me || through ? FontStyle.Bold : FontStyle.Normal);
                    name.resizeTextForBestFit = true;
                    name.resizeTextMinSize = 12;
                    name.resizeTextMaxSize = final ? 22 : 19;
                }
                Box(cell, 0, 0, w - 22, 1.5f, "8A6A4466");
            }
            NoteLabel(p, "FİNAL", 14, -46, 18, 200, NotebookRed, 26, FontStyle.Bold);
            CareerLine(p, $"Birinci {Cash(CareerState.OpenMoney[0])}  ·  ikinci {Cash(CareerState.OpenMoney[1])}  ·  yarı finalistler {Cash(CareerState.OpenMoney[2])}", -174, 20, 900, NotebookGreen, FontStyle.Bold);
            CareerLine(p, c.over ? "Haftaya yine buradayız." : c.joined ? ready ? $"Üç maç arka arkaya oynanabilir; rakibin bu gece kapanışa kadar bekler. Rakip {CareerState.SkillNames[s.OpenSkill].ToLower(Turkish)}." : wait : can ? "Kazanan tur atlar. Rakipler her turda güçlenir." : why,
                -204, 19, 920, c.over || c.joined && ready || !c.joined && can ? NotebookMuted : NotebookRed);
            bool go = !c.over && (c.joined ? ready : can);
            if (go) Action(p, c.joined ? "Maça Çık" : "Kayıt Ol", -254, () =>
            {
                if (c.joined) { CloseCareerPage(); careerRunner.SitBout(Bout.Open); return; }
                if (!s.JoinOpen()) return;
                ScreenSound.Play("para", .6f);
                careerRunner.MoneyChanged();
                OpenPage();
            }, x: 124, w: 210, bg: Pine, h: 44, fontSize: 18);
            Action(p, "Kapat", -254, CloseCareerPage, x: go ? -96 : 14, w: 180, bg: Crimson, h: 44, fontSize: 17);
        }

        // ---------- Müzik dolabı ----------

        internal void JukeboxPage()
        {
            var p = CareerPaper(640, 610, "Müzik Dolabı", CloseCareerPage);
            float y = 178;
            for (int i = 0; i < Jukebox.Songs.Length; i++)
            {
                int n = i;
                bool on = Jukebox.Song == i;
                var (name, note) = Jukebox.Songs[i];
                NoteLabel(p, $"{(char)('A' + i)}{i + 1}", -238, y, 22, 60, on ? NotebookRed : NotebookMuted, 32, FontStyle.Bold);
                NoteLabel(p, name, -36, y + 11, 23, 330, on ? NotebookRed : NotebookInk, 32, FontStyle.Bold, TextAnchor.MiddleLeft);
                NoteLabel(p, note, -36, y - 15, 17, 330, NotebookMuted, 24, FontStyle.Normal, TextAnchor.MiddleLeft);
                Action(p, on ? "Çalıyor" : "Çal", y, () => { Jukebox.Pick(n); ScreenSound.Play("jeton", .5f); JukeboxPage(); }, x: 208, w: 120, bg: on ? Teal : Pine, h: 40, fontSize: 17);
                NoteRule(p, y - 32, 520, "A8231B33");
                y -= 62;
            }
            Action(p, "Müziği Kapat", -238, () => { Jukebox.Pick(-1); JukeboxPage(); }, x: 110, w: 190, bg: Walnut, h: 42, fontSize: 17);
            Action(p, "Kapat", -238, CloseCareerPage, x: -100, w: 170, bg: Crimson, h: 42, fontSize: 17);
        }
    }
}
