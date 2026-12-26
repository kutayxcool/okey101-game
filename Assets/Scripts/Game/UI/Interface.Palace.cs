using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Kendi kumarhanemizin içindeki sayfalar: durum kartı, hatırlı misafirin isteği, denetçinin listesi.
    public sealed partial class Interface
    {
        RectTransform houseCard;
        Text houseTitle, houseState, houseGuests, houseMoney, houseFloor, houseNote;
        Image houseFill;
        string houseShown = "";

        // Salondayken sol üstteki kart: misafir, vezne, masalar ve gecenin olayı.
        void HouseHudCard(Venue v)
        {
            if (!houseCard)
            {
                houseCard = HudCard("Salon", 84);
                houseTitle = HudLine(houseCard, 13, 12, HudAccent, 124, false, FontStyle.Bold);
                houseState = HudLine(houseCard, 13, 11, Cream, 56, true, FontStyle.Bold);
                houseGuests = HudLine(houseCard, 29, 11, HudText, 100);
                houseMoney = HudLine(houseCard, 29, 11, HudText, 80, true);
                houseFill = HudBar(houseCard, 41, -HudW / 2 + 12, HudW - 24);
                houseFill.color = ColorOf("E0B45AFF");
                houseFloor = HudLine(houseCard, 53, 11, HudText, HudW - 24);
                houseNote = HudLine(houseCard, 70, 11, HudAccent, HudW - 24, false, FontStyle.Bold);
                houseNote.resizeTextForBestFit = true;
                (houseNote.resizeTextMinSize, houseNote.resizeTextMaxSize) = (8, 11);
                houseShown = "";
            }
            houseCard.gameObject.SetActive(true);
            string note = HouseNote(v, out var tone);
            string text = $"{v.D.open}{v.Guests}{v.D.rating:0}{v.D.till}{v.HouseToday}{v.ServedTables}{v.GameTables}{v.WorkingMachines}{v.H.broken}{v.D.dirt > Venue.FoulDirt}{note}";
            if (text == houseShown) return;
            houseShown = text;
            houseTitle.text = v.Name;
            houseState.text = v.D.open ? "Açık" : "Kapalı";
            houseState.color = ColorOf(v.D.open ? "9BE3B0" : "FF9E94");
            houseGuests.text = $"{v.Guests} misafir  ·  ★ {v.Stars.ToString("0.0", Turkish)}";
            houseMoney.text = $"Vezne {Cash(v.D.till)}";
            houseFill.rectTransform.sizeDelta = new Vector2((HudW - 24) * Mathf.Clamp01(v.Guests / (float)Mathf.Max(1, v.HouseRoom)), 3);
            houseFloor.text = $"Masa {v.ServedTables}/{v.GameTables}  ·  Makine {v.WorkingMachines}/{v.Machines}" + (v.D.dirt > Venue.FoulDirt ? "  ·  Kirli" : "");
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
