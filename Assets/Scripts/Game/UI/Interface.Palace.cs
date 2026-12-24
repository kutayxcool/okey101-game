using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Kendi kumarhanemizin içindeki sayfalar: durum kartı, hatırlı misafirin isteği, denetçinin listesi.
    public sealed partial class Interface
    {
        RectTransform houseCard;
        Text houseTitle, houseState, houseMoney, houseFloor, houseNote;
        Image houseFill;
        string houseShown = "";

        // Salondayken sol üstteki kart: misafir, vezne, masalar ve gecenin olayı.
        void HouseHudCard(Venue v)
        {
            if (!houseCard)
            {
                houseCard = Surface(careerRoot, 0, 0, 286, 158, HudGlass, radius: 12, rimHex: HudRim, gradient: .04f);
                houseCard.SetSiblingIndex(careerCard.GetSiblingIndex() + 1);
                houseCard.anchorMin = houseCard.anchorMax = houseCard.pivot = new Vector2(0, 1);
                houseCard.anchoredPosition = new Vector2(14, TownLife.On ? -182 : -150);
                Surface(houseCard, -139, 0, 3, 126, HudAccent, radius: 1, rimHex: null, gradient: 0f);
                Text Line(float y, int size, string color, FontStyle style = FontStyle.Normal)
                {
                    var t = Label(houseCard, "", 4, y, size, 262, color, 22, style);
                    t.alignment = TextAnchor.MiddleLeft;
                    return t;
                }
                houseTitle = Line(62, 14, HudAccent, FontStyle.Bold);
                houseState = Line(39, 13, Cream, FontStyle.Bold);
                houseMoney = Line(16, 13, HudText);
                Box(houseCard, 4, 1, 262, 5, "FFFFFF22");
                houseFill = Box(houseCard, 4, 1, 262, 5, "E0B45AFF").GetComponent<Image>();
                houseFill.rectTransform.pivot = new Vector2(0, .5f);
                houseFill.rectTransform.anchoredPosition = new Vector2(-127, 1);
                houseFloor = Line(-19, 13, HudText);
                houseNote = Line(-48, 13, HudAccent, FontStyle.Bold);
                houseNote.rectTransform.sizeDelta = new Vector2(262, 40);
                houseShown = "";
            }
            houseCard.gameObject.SetActive(true);
            string note = HouseNote(v, out var tone);
            string text = $"{v.D.open}{v.Guests}{v.D.rating:0}{v.D.till}{v.HouseToday}{v.ServedTables}{v.GameTables}{v.WorkingMachines}{v.H.broken}{v.D.dirt > Venue.FoulDirt}{note}";
            if (text == houseShown) return;
            houseShown = text;
            houseTitle.text = v.Name;
            houseState.text = $"{(v.D.open ? "Açık" : "Kapalı")}  ·  {v.Guests} misafir  ·  Puan {v.Stars.ToString("0.0", Turkish)}";
            houseState.color = ColorOf(v.D.open ? "9BE3B0" : "FF9E94");
            houseMoney.text = $"Vezne {Cash(v.D.till)}  ·  Bugün {(v.HouseToday >= 0 ? "+" : "")}{Cash(v.HouseToday)}";
            houseFill.rectTransform.sizeDelta = new Vector2(262 * Mathf.Clamp01(v.Guests / (float)Mathf.Max(1, v.HouseRoom)), 5);
            houseFloor.text = $"Masa {v.ServedTables}/{v.GameTables}  ·  Makine {v.WorkingMachines}/{v.Machines}" + (v.D.dirt > Venue.FoulDirt ? "  ·  Yerler kirli" : "");
            houseFloor.color = ColorOf(v.ServedTables < v.GameTables || v.H.broken > 0 ? "FFC98A" : HudText);
            houseNote.text = note;
            houseNote.color = ColorOf(tone);
        }

        static string HouseNote(Venue v, out string tone)
        {
            tone = "FFD98A";
            if (v.Robbed) { tone = "FF8A7A"; return "Soygun! Kasa ve alarm veznede"; }
            if (v.RobberyComing) { tone = "FF8A7A"; return "Kapıda şüpheli bir araç var"; }
            if (v.CheatNoticed) { tone = "FF8A7A"; return "Kameraman hileci sezdi, kameralara bak"; }
            if (v.VipSays != null) return $"{v.Vip.Name} seni bekliyor";
            if (v.Audited) return "Denetçi salonu geziyor";
            if (v.ShowOn) return $"Sahnede {HouseAct.All[v.H.act].Name}";
            if (v.VipInside) return $"{v.Vip.Name} içeride";
            tone = HudMuted;
            if (!v.D.open) return v.ShutToday ? "Mühürlü, yarın açılır" : "Açmak için kapıdaki levhayı çevir";
            if (!v.HasJob(StaffJob.Dealer)) return "Krupiyen yok. Telefondan işe al.";
            if (v.ShowBooked) return $"21.00: {HouseAct.All[v.H.act].Name}";
            return "Salon sakin";
        }

        // ---------- Hatırlı misafir ----------

        internal void HouseVipPanel(Venue v)
        {
            if (v.VipSays == null) return;
            var who = v.Vip;
            var p = CareerPaper(700, 470, who.Name, CloseCareerPage);
            CareerLine(p, who.Job, 132, 20, 600, NotebookMuted, FontStyle.Italic);
            CareerLine(p, $"“{v.VipSays}”", 84, 25, 620, NotebookDeep, FontStyle.Bold);
            CareerLine(p, "Ne sunalım? Sözünden tahmin et; doğru bilirsen keyfi yerine gelir.", 38, 19, 620, NotebookInk);
            for (int i = 0; i < HouseVip.Offers.Length; i++)
            {
                int what = i;
                float x = 20 + (i % 3 - 1) * 204, y = -22 - i / 3 * 58;
                Action(p, HouseVip.Offers[i], y, () => { CloseCareerPage(); ScreenSound.Play(v.Offer(what) ? "kazan1" : "hata", .6f); }, x: x, w: 194, bg: Walnut, h: 48, fontSize: 18);
            }
            Action(p, "Az sonra", -164, CloseCareerPage, x: 20, w: 180, bg: Crimson, h: 42, fontSize: 17);
        }

        // ---------- Denetçi ----------

        internal void HouseAuditPanel(Venue v)
        {
            var list = v.AuditList();
            int bad = 0;
            foreach (var (_, ok, _) in list) if (!ok) bad++;
            var p = CareerPaper(720, 540, "Kumar Kurulu Denetimi", CloseCareerPage);
            CareerLine(p, bad == 0 ? "“Şimdilik her şey yolunda görünüyor.”" : "“Şu eksikleri çıkmadan görmüş olayım.”", 164, 21, 620, NotebookInk, FontStyle.Italic);
            float y = 116;
            foreach (var (what, ok, how) in list)
            {
                NoteLabel(p, ok ? "✓" : "✗", -262, y, 25, 40, ok ? NotebookGreen : NotebookRed, 34, FontStyle.Bold);
                NoteLabel(p, what, -122, y, 21, 220, NotebookDeep, 34, FontStyle.Bold, TextAnchor.MiddleLeft);
                NoteLabel(p, how, 146, y, 20, 330, ok ? NotebookInk : NotebookRed, 34, FontStyle.Normal, TextAnchor.MiddleRight);
                y -= 40;
            }
            CareerLine(p, bad == 0 ? "Temiz çıkarsan kapına bir altın yıldız asılır." : $"Her eksik {Cash(Venue.AuditFine)} ceza. Üç eksikte kapın bir gün mühürlenir.", y - 8, 19, 620, NotebookMuted);
            Action(p, "Tamam", -194, CloseCareerPage, x: 20, w: 200, bg: Pine, h: 44, fontSize: 18);
        }
    }
}
