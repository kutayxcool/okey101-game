using System.Linq;
using Okey.Core;
using Okey.Core.Party;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Tombala, Kızma Birader, Blöf, bilek güreşi ve Amiral Battı'nın göstergeleri ve düğmeleri.
    public sealed partial class Interface
    {
        sealed class PartyRow { public Image Fill; public Text Name, Value; }

        RectTransform partyPanel, armPanel;
        readonly PartyRow[] partyRows = new PartyRow[RoomRules.MaxSeats];
        Text ballNow, ballLeft;
        Text[] ballsBefore, prizeTexts;
        Image[] fleetOwn, fleetRival;
        RectTransform armZone, armCore, armNeedle, armLean, armPowerMine, armPowerRival;
        Text armClock, armFlash, armNames, armNamesRival;
        string partyKey;

        static readonly string[] PrizeNames = { "1. çinko", "2. çinko", "Tombala" };
        static string Hex(int rgb) => rgb.ToString("X6") + "FF";
        string Who(Snapshot v, int s) => (uint)s >= v.chairs.Length ? "—" : s == v.me ? "Sen" : v.chairs[s].name ?? "—";
        bool BlofWait => app.board?.Parlor?.BlofRevealing == true;

        // ---------- Yazılar ----------

        string PartySecondLine(Snapshot v)
        {
            var p = v.parlor;
            switch (v.game)
            {
                case RoomRules.Tombala: return $"Çekilen taş: {p.drawn.Length}/{TombalaGame.Numbers}" + (p.drawn.Length > 0 ? $"   •   Son: {p.drawn[^1]}" : "   •   Torba karıştırılıyor");
                case RoomRules.KizmaBirader:
                    return Rolling ? "Zar yuvarlanıyor…" : p.dice.Length > 0 && p.roller >= 0 ? $"Son atış: {Who(v, p.roller)} {p.dice[0]}" : "Henüz zar atılmadı";
                case RoomRules.Blof:
                    if (BlofWait) return "Kartlar açılıyor…";
                    return p.rank > 0 ? $"Söylenen: {p.lastCount} tane {BlofGame.RankNames[p.rank]} ({Who(v, p.lastSeat)})   •   Yığın: {p.stock}" : p.stock > 0 ? $"Yığın: {p.stock}" : "Yığın boş";
                case RoomRules.BilekGuresi: return $"Raunt {p.handNumber}   •   Durum: {Get(p.scores, v.me)} - {Get(p.scores, 1 - v.me)}";
                default:
                    return p.stage == 0 ? "Gemiler diziliyor" : $"Atış: {p.throwSeq}   •   Rakibin kalan gemisi: {Get(p.scores, 1 - v.me)}/{AmiralGame.Fleet.Length}";
            }
        }

        string PartyMine(Snapshot v)
        {
            var p = v.parlor;
            switch (v.game)
            {
                case RoomRules.Tombala: return $"Kartında kapanan: {Get(p.handCounts, v.me)}/15    •    Dolu satır: {Get(p.scores, v.me)}" + (p.muted > 0 ? $"    •    {p.muted} taş susacaksın" : "");
                case RoomRules.KizmaBirader: return $"Rengin: {new[] { "kırmızı", "mavi", "yeşil", "sarı" }[v.me % 4]}    •    Eve giren: {Get(p.scores, v.me)}/{p.variant}";
                case RoomRules.Blof: return $"Elinde {p.hand.Length} kart";
                case RoomRules.BilekGuresi: return $"Aldığın raunt: {Get(p.scores, v.me)}/{BilekGame.Rounds}";
                default: return $"Kalan gemin: {Get(p.scores, v.me)}/{AmiralGame.Fleet.Length}";
            }
        }

        string PartyValue(Snapshot v, int s)
        {
            var p = v.parlor;
            return v.game switch
            {
                RoomRules.Tombala => $"{Get(p.handCounts, s)}/15" + (Get(p.scores, s) > 0 ? $"  ·  {Get(p.scores, s)} satır" : ""),
                RoomRules.KizmaBirader => $"Evde {Get(p.scores, s)}/{p.variant}",
                RoomRules.Blof => $"{Get(p.handCounts, s)} kart",
                RoomRules.BilekGuresi => $"{Get(p.scores, s)} raunt",
                _ => $"{Get(p.scores, s)} gemi"
            };
        }

        string PartyContext(Snapshot v)
        {
            var p = v.parlor;
            bool mine = p.turnSeat == v.me;
            string other = p.turnSeat >= 0 ? Who(v, p.turnSeat) : "";
            switch (v.game)
            {
                case RoomRules.Tombala:
                    if (p.muted > 0) return $"Boşuna bağırdın: {p.muted} taş daha susacaksın";
                    return TombalaReady(v) ? "Satırın doldu, bağır!" : "Çıkan sayı kartında varsa üstüne tıkla";
                case RoomRules.KizmaBirader:
                    if (Rolling) return "Zar yuvarlanıyor…";
                    if (app.board?.Parlor?.PawnsMoving == true) return "Piyon yürüyor…";
                    if (!mine) return $"{other} {(p.stage == 0 ? "zar atıyor" : "oynuyor")}";
                    return p.stage == 0 ? "Zarı at (6 gelirse piyon çıkar)" : "Yürüteceğin piyona tıkla (sarı halkalı)";
                case RoomRules.Blof:
                    if (BlofWait) return p.honest ? $"Doğruydu: yığını {Who(v, p.caller)} aldı" : $"Yalandı: yığını {Who(v, p.lastSeat)} aldı";
                    if (!mine) return $"{other} düşünüyor";
                    if (p.emptied >= 0) return $"{Who(v, p.emptied)} elini bitirdi! İnanırsan kazanır";
                    if (p.rank == 0) return SelectedCards().Length == 0 ? "Turu sen açıyorsun: 1-4 kart seç" : "Hangi sayıyı söyleyeceksin? (doğru olmak zorunda değil)";
                    return SelectedCards().Length > 0 ? $"Attığın kartlar {BlofGame.RankNames[p.rank]} sayılacak" : $"{BlofGame.RankNames[p.rank]} diye kart at, pas geç ya da inanma";
                case RoomRules.BilekGuresi:
                    if (p.clocks.Length > 1 && p.clocks[1] > 0) return p.winner >= 0 && p.handNumber > 1 ? $"Raundu {Who(v, p.winner)} aldı. Hazırlan…" : "Hazırlan…";
                    return "İbre yeşildeyken bas: Space ya da sol tık";
                default:
                    if (p.stage == 0)
                        return Get(p.ready, v.me) ? "Hazırsın, rakip gemilerini diziyor" : app.board?.Parlor?.HeldShip >= 0 ? "Gemiyi koyacağın kareye tıkla  ·  R ya da sağ tık: çevir" : "Gemilerini diz: tıkla, taşı, bırak";
                    return mine ? "Sıra sende: dik kapaktan bir kare seç ve ateş et" : $"{other} nişan alıyor";
            }
        }

        static bool TombalaReady(Snapshot v)
        {
            var p = v.parlor;
            int next = p.prizes.Length < 3 ? 0 : p.prizes[0] < 0 ? 0 : p.prizes[1] < 0 ? 1 : 2;
            return p.muted == 0 && Get(p.scores, v.me) > next;
        }

        static string PartyHelp(int game) => "Masa  ·  " + game switch
        {
            RoomRules.Tombala => "Çıkan sayı kartında varsa üstüne tıkla  ·  satırın dolunca düğmeye bas ya da Enter",
            RoomRules.KizmaBirader => "Enter ya da sol tık: zar at  ·  sonra oynayacağın piyona tıkla",
            RoomRules.Blof => "Eldeki karta tıkla: seç ya da bırak  ·  alttan sayıyı söyle  ·  inanmadığında “Blöf!”",
            RoomRules.BilekGuresi => "Space ya da sol tık: ibre yeşildeyken bas",
            _ => "Dizerken gemiye tıkla, taşı, bırak  ·  R ya da sağ tık: çevir  ·  oyunda dik kapaktan kare seç"
        };

        // ---------- Alt çubuk ----------

        string PartyBarKey(Snapshot v)
        {
            if (!RoomRules.IsPartyGame(v.game)) return "";
            var p = v.parlor;
            var t = app.board?.Parlor;
            return $"{Rolling}/{t?.PawnsMoving}/{BlofWait}/{p.rank}/{p.emptied}/{p.muted > 0}/{TombalaReady(v)}/{Get(p.ready, v.me)}/{p.prizes.Count(x => x >= 0)}";
        }

        void BuildPartyBar(Snapshot v)
        {
            var p = v.parlor;
            var net = app.link;
            bool mine = p.turnSeat == v.me;
            const string Go = "175C36F0", Bg = "1B221FF0", Warn = "6E2A20F0";
            switch (v.game)
            {
                case RoomRules.Tombala:
                {
                    bool ready = TombalaReady(v);
                    int next = p.prizes.Length < 3 ? 0 : p.prizes[0] < 0 ? 0 : p.prizes[1] < 0 ? 1 : 2;
                    Action(parlorBar, next == 2 ? "Tombala!" : next == 1 ? "İkinci Çinko!" : "Çinko!", -16, () => app.link?.Send(Intent.PartyClaim), 0, 260, ready ? Go : p.muted > 0 ? Warn : Bg, 44, null, 20);
                    break;
                }
                case RoomRules.KizmaBirader:
                    if (mine && p.stage == 0 && !Rolling && app.board?.Parlor?.PawnsMoving != true)
                        Action(parlorBar, "⚄  Zar At", -16, () => app.link?.Send(Intent.DiceRoll), 0, 240, Go, 44, null, 19);
                    break;
                case RoomRules.Blof:
                {
                    if (!mine || BlofWait) break;
                    void Lay(int rank)
                    {
                        var ids = SelectedCards();
                        if (ids.Length < 1 || ids.Length > BlofGame.Most) { Toast("Önce elinden 1 ile 4 arası kart seç."); return; }
                        net.Send(Intent.PartyLay, rank, ids: ids);
                        ClearSelection();
                    }
                    if (p.emptied >= 0)
                    {
                        Action(parlorBar, "İnandım", -20, () => net.Send(Intent.PartyPass), -110, 200, Bg, 44, null, 18);
                        Action(parlorBar, "Blöf!", -20, () => { ClearSelection(); net.Send(Intent.PartyCall); }, 110, 200, Warn, 44, null, 20);
                        break;
                    }
                    int count = SelectedCards().Length;
                    if (p.rank == 0)
                    {
                        if (count == 0) break;
                        for (int r = 1; r <= 13; r++)
                        {
                            int rank = r;
                            Action(parlorBar, BlofGame.RankNames[r], -20, () => Lay(rank), -396 + (r - 1) * 66, 62, SelectedCards().Any(c => BlofGame.RankOf(c) == rank) ? Go : Bg, 42, null, r is 1 or > 10 ? 14 : 18);
                        }
                        break;
                    }
                    Action(parlorBar, count > 0 ? $"{count} tane {BlofGame.RankNames[p.rank]}: At" : "Kart seç ve at", -20, () => Lay(p.rank), -230, 260, count > 0 ? Go : Bg, 44, null, 18);
                    Action(parlorBar, "Pas", -20, () => { ClearSelection(); net.Send(Intent.PartyPass); }, 0, 160, Bg, 44, null, 18);
                    Action(parlorBar, "Blöf!", -20, () => { ClearSelection(); net.Send(Intent.PartyCall); }, 210, 220, Warn, 44, null, 20);
                    break;
                }
                case RoomRules.AmiralBatti:
                    if (p.stage != 0 || Get(p.ready, v.me)) break;
                    Action(parlorBar, "Karıştır", -16, () => app.board?.Parlor?.SeaShuffle(), -200, 170, Bg, 42, null, 17);
                    Action(parlorBar, "Çevir (R)", -16, () => app.board?.Parlor?.SeaTurn(-1), -10, 170, Bg, 42, null, 17);
                    Action(parlorBar, "Hazırım", -16, () =>
                    {
                        var t = app.board?.Parlor;
                        if (t == null || t.HeldShip >= 0) { Toast("Önce elindeki gemiyi yerine koy."); return; }
                        net.Send(Intent.PartyPlace, ids: t.SeaLayout);
                    }, 190, 190, Go, 42, null, 18);
                    break;
            }
        }

        // ---------- Yan pano ----------

        Text RightText(Transform p, string t, float x, float y, int size, float w, string color, float h)
        {
            var l = Label(p, t, x, y, size, w, color, h, FontStyle.Bold);
            l.alignment = TextAnchor.MiddleRight;
            return l;
        }

        void BuildPartyPanel(Snapshot v)
        {
            if (partyPanel) Object.Destroy(partyPanel.gameObject);
            if (armPanel) Object.Destroy(armPanel.gameObject);
            for (int s = 0; s < partyRows.Length; s++) partyRows[s] = null;
            ballNow = null;
            fleetOwn = fleetRival = null;
            if (v.game == RoomRules.BilekGuresi) { BuildArmPanel(v); return; }
            var seats = Enumerable.Range(0, v.chairs.Length).Where(s => v.chairs[s].name != null).ToArray();
            bool tombala = v.game == RoomRules.Tombala, sea = v.game == RoomRules.AmiralBatti;
            const float W = 268, RowH = 32;
            float head = tombala ? 222 : 14, h = head + seats.Length * (RowH + 4) + 8;
            if (sea) h = 178;
            partyPanel = Surface(page, 0, 0, W, h, "120C08EC", radius: 12, rimHex: "E9C47E44", shadow: true, gradient: .05f);
            partyPanel.anchorMin = partyPanel.anchorMax = partyPanel.pivot = new Vector2(1, 1);
            partyPanel.anchoredPosition = new Vector2(-14, -14);
            float top = h / 2;
            if (tombala)
            {
                var ball = Surface(partyPanel, -76, top - 62, 92, 92, "F3E3BEFF", radius: 46, rimHex: "8A5A2CFF", gradient: .12f);
                ballNow = Label(ball, "", 0, 0, 44, 90, "7A1410", 80, FontStyle.Bold);
                ballsBefore = new Text[4];
                for (int i = 0; i < 4; i++)
                {
                    var small = Surface(partyPanel, 8 + i % 2 * 58 + 8, top - 38 - i / 2 * 48, 42, 42, "D9C79CFF", radius: 21, rimHex: "8A5A2CFF", gradient: .12f);
                    ballsBefore[i] = Label(small, "", 0, 0, 19, 40, "3A2412", 38, FontStyle.Bold);
                }
                ballLeft = Label(partyPanel, "", 0, top - 124, 13, W - 20, HudAccent, 20, FontStyle.Bold);
                prizeTexts = new Text[3];
                for (int i = 0; i < 3; i++) prizeTexts[i] = Left(partyPanel, "", 0, top - 148 - i * 23, 14, W - 32, HudText, 22);
            }
            if (sea)
            {
                // İki filo: batan geminin çubuğu kızarır.
                for (int side = 0; side < 2; side++)
                {
                    float y = top - 24 - side * 82;
                    Left(partyPanel, side == 0 ? "RAKİBİN FİLOSU" : "SENİN FİLON", 0, y, 13, W - 32, HudAccent, 20);
                    var bars = new Image[AmiralGame.Fleet.Length];
                    float x = -W / 2 + 16;
                    for (int k = 0; k < bars.Length; k++)
                    {
                        // Üstte üç uzun, altta iki kısa gemi.
                        if (k == 3) { x = -W / 2 + 16; }
                        float w = AmiralGame.Fleet[k] * 18;
                        bars[k] = Surface(partyPanel, x + w / 2, y - 22 - k / 3 * 18, w - 4, 12, "8FA3ADFF", radius: 6, rimHex: "00000066", gradient: .2f).GetComponent<Image>();
                        x += w + 6;
                    }
                    if (side == 0) fleetRival = bars; else fleetOwn = bars;
                }
                return;
            }
            for (int i = 0; i < seats.Length; i++)
            {
                int s = seats[i];
                var box = Surface(partyPanel, 0, top - head - RowH / 2 - i * (RowH + 4) + 4, W - 16, RowH, RowIdle, radius: 8, rimHex: null, gradient: .05f);
                var row = partyRows[s] = new PartyRow { Fill = box.GetComponent<Image>() };
                bool colored = v.game is RoomRules.Tombala or RoomRules.KizmaBirader;
                if (colored) Surface(box, -W / 2 + 22, 0, 14, 14, Hex(ParlorTable.SeatColor(s)), radius: 7, rimHex: "00000088", gradient: 0);
                row.Name = Left(box, "", colored ? -34 : -44, 0, 15, 140, HudText, 24);
                row.Name.horizontalOverflow = HorizontalWrapMode.Wrap;
                row.Name.verticalOverflow = VerticalWrapMode.Truncate;
                row.Value = RightText(box, "", 62, 0, 14, 112, HudAccent, 24);
            }
        }

        void PartyHud(Snapshot v)
        {
            string key = $"{v.game}/{v.me}/{string.Join(",", v.chairs.Select(c => c.name ?? "-"))}";
            if (key != partyKey || !(partyPanel || armPanel)) { partyKey = key; BuildPartyPanel(v); }
            var p = v.parlor;
            for (int s = 0; s < v.chairs.Length && s < partyRows.Length; s++)
            {
                var row = partyRows[s];
                if (row == null) continue;
                row.Fill.color = ColorOf(p.turnSeat == s && p.winners.Length == 0 ? RowTurn : RowIdle);
                row.Name.text = Who(v, s) + (p.winners.Contains(s) ? "  ★" : "");
                row.Value.text = PartyValue(v, s);
            }
            if (ballNow)
            {
                int n = p.drawn.Length;
                ballNow.text = n > 0 ? p.drawn[^1].ToString() : "–";
                for (int i = 0; i < 4; i++) ballsBefore[i].text = n > i + 1 ? p.drawn[n - 2 - i].ToString() : "";
                ballLeft.text = $"Torbada {TombalaGame.Numbers - n} taş kaldı";
                int pot = p.stake * v.chairs.Count(c => c.name != null);
                var parts = TombalaGame.Split(pot);
                for (int i = 0; i < 3 && i < p.prizes.Length; i++)
                {
                    prizeTexts[i].text = $"{PrizeNames[i]}   " + (p.prizes[i] >= 0 ? $"{Who(v, p.prizes[i])}  ✓" : p.stake > 0 ? FormatMoney(parts[i]) : "açık");
                    prizeTexts[i].color = ColorOf(p.prizes[i] >= 0 ? "9BE0B4FF" : "F1E6D2FF");
                }
            }
            if (fleetOwn != null && p.fleet.Length == 5 && p.board.Length == 100)
                for (int k = 0; k < 5; k++)
                {
                    bool down = AmiralGame.CellsOf(k, p.fleet[k]).All(c => p.board[c] == 3);
                    bool hisDown = p.wrecks.Length == 5 && p.wrecks[k] >= 0 && p.enemy[p.wrecks[k] / 2] == 3;
                    fleetOwn[k].color = ColorOf(down ? "B5302AFF" : "8FA3ADFF");
                    fleetRival[k].color = ColorOf(hisDown ? "B5302AFF" : "8FA3ADFF");
                }
        }

        // ---------- Bilek güreşi göstergesi ----------

        const float ArmTrack = 560;

        void BuildArmPanel(Snapshot v)
        {
            armPanel = Surface(page, 0, 0, 640, 156, "120C08EC", radius: 16, rimHex: "E9C47E55", shadow: true, gradient: .05f);
            armPanel.anchorMin = armPanel.anchorMax = armPanel.pivot = new Vector2(.5f, 0);
            armPanel.anchoredPosition = new Vector2(0, 72);
            armNames = Left(armPanel, "", -170, 60, 16, 260, HudText, 24);
            armNamesRival = RightText(armPanel, "", 170, 60, 16, 260, HudText, 24);
            armClock = Label(armPanel, "", 0, 60, 20, 90, HudAccent, 26, FontStyle.Bold);
            // Bileğin yatışı: sola kazanç, sağa kayıp.
            var lean = Surface(armPanel, 0, 36, ArmTrack, 12, "2A1D14FF", radius: 6, rimHex: "00000088", gradient: 0);
            Surface(lean, -ArmTrack / 4, 0, ArmTrack / 2 - 2, 8, "2F7D4CFF", radius: 4, rimHex: null, gradient: .1f);
            Surface(lean, ArmTrack / 4, 0, ArmTrack / 2 - 2, 8, "9C332AFF", radius: 4, rimHex: null, gradient: .1f);
            armLean = Surface(lean, 0, 0, 12, 24, "FFE7B0FF", radius: 5, rimHex: "3A2412FF", gradient: .1f);
            // İbrenin gezdiği şerit.
            var track = Surface(armPanel, 0, -4, ArmTrack, 40, "05080CDD", radius: 10, rimHex: "E9C47E44", gradient: 0);
            for (int i = -9; i <= 9; i++) Box(track, i * ArmTrack / 20, 0, i == 0 ? 2 : 1, i % 5 == 0 ? 22 : 12, "FFFFFF26");
            armZone = Surface(track, 0, 0, 160, 34, "2E9F56E0", radius: 7, rimHex: "9BE0B4AA", gradient: .1f);
            armCore = Surface(track, 0, 0, 50, 34, "F2C230F0", radius: 6, rimHex: "FFF2B0CC", gradient: .1f);
            armNeedle = Surface(track, 0, 0, 7, 48, "FFFFFFFF", radius: 3, rimHex: "10100FFF", gradient: 0);
            armFlash = Label(armPanel, "", 0, -40, 18, 300, "9BE0B4", 26, FontStyle.Bold);
            RectTransform Power(float x, bool left)
            {
                var back = Surface(armPanel, x, -60, 262, 14, "05080CDD", radius: 7, rimHex: "E9C47E33", gradient: 0);
                var fill = Surface(back, 0, 0, 256, 8, "E9A53AFF", radius: 4, rimHex: null, gradient: .1f);
                fill.anchorMin = fill.anchorMax = fill.pivot = new Vector2(left ? 0 : 1, .5f);
                fill.anchoredPosition = new Vector2(left ? 3 : -3, 0);
                return fill;
            }
            armPowerMine = Power(-149, true);
            armPowerRival = Power(149, false);
            Left(armPanel, "Gücün", -149, -44, 12, 262, HudAccent, 18);
            RightText(armPanel, "Rakibin gücü", 149, -44, 12, 262, HudAccent, 18);
        }

        // Her kare: ibre, bilek ve güç çubukları; panoların görünürlüğü.
        void PartyFrame(Snapshot v)
        {
            if (!partyPanel && !armPanel) return;
            bool party = v.IsParlor && v.parlor != null && RoomRules.IsPartyGame(v.game);
            bool hidden = resume && resume.activeSelf || scores && scores.gameObject.activeSelf;
            foreach (var panel in new[] { partyPanel, armPanel })
                if (panel && panel.gameObject.activeSelf != (party && !hidden)) panel.gameObject.SetActive(party && !hidden);
            var t = app.board?.Parlor;
            if (!party || t == null) return;
            var p = v.parlor;
            // Zar durunca, piyon varınca, kartlar kapanınca yazı ve düğmeler hemen değişsin.
            string state = $"{Rolling}/{t.PawnsMoving}/{t.BlofRevealing}/{t.HeldShip}/{(p.clocks.Length > 1 && p.clocks[1] > 0)}/{t.Selected.Count}";
            if (state != partyState) { partyState = state; ParlorHud(v); }
            if (!armPanel || p.power.Length < 2) return;
            armNames.text = $"Sen   {Dots(Get(p.scores, v.me))}";
            armNamesRival.text = $"{Dots(Get(p.scores, 1 - v.me))}   {Who(v, 1 - v.me)}";
            float wait = t.ArmWait;
            armClock.text = p.winners.Length > 0 ? "" : wait > 0 ? Mathf.CeilToInt(wait).ToString() : Mathf.CeilToInt(t.ArmClock).ToString();
            armLean.anchoredPosition = new Vector2(-Mathf.Clamp(t.LeanMine, -1, 1) * (ArmTrack / 2 - 8), 0);
            float zone = (float)BilekGame.ZoneFor(Get(p.streaks, v.me));
            armZone.sizeDelta = new Vector2(zone * ArmTrack, 34);
            armCore.sizeDelta = new Vector2(zone * (float)BilekGame.Core * ArmTrack, 34);
            armNeedle.anchoredPosition = new Vector2(t.ArmNeedle * (ArmTrack / 2 - 6), 0);
            armNeedle.GetComponent<Image>().color = Mathf.Abs(t.ArmNeedle) <= zone ? ColorOf("FFFFFFFF") : ColorOf("D8CDBBFF");
            armPowerMine.sizeDelta = new Vector2(256 * p.power[v.me], 8);
            armPowerRival.sizeDelta = new Vector2(256 * p.power[1 - v.me], 8);
            armFlash.text = Time.time < t.ArmFlashUntil ? t.ArmFlash : "";
            armFlash.color = ColorOf(t.ArmFlash == "Kaçtı!" ? "FF9A86FF" : t.ArmFlash == "Tam orta!" ? "FFE08AFF" : "9BE0B4FF");
        }
        string partyState;
        static string Dots(int won) => (won > 0 ? "●" : "○") + (won > 1 ? "●" : "○");

        /// <summary>Kızma Birader'de zar durunca sayısı üstünde yazar.</summary>
        bool ShowsDie(Snapshot v) => RoomRules.IsDiceGame(v.game) || v.game == RoomRules.KizmaBirader;
    }
}
