using System.Linq;
using Okey.Core;
using Okey.Core.Sport;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Dart ve bilardonun göstergeleri: skor tahtası, atılan oklar, bitiriş önerisi; kalan toplar, güç ve falso.
    public sealed partial class Interface
    {
        sealed class SportRow
        {
            public RectTransform Box;
            public Image Fill;
            public Text Name, Main, Sub;
            public RawImage[] Icons;
        }

        RectTransform sportPanel, miniBoard, spinBox, powerFill, spinDot;
        readonly SportRow[] sportRows = new SportRow[RoomRules.MaxSeats];
        Text visitText, finishText, spinText;
        Text[] dartChips;
        RectTransform[] miniDots;
        Texture2D ballIcons;
        const string RowIdle = "0F0C0AC8", RowTurn = "1C5A3BE8";

        static string GroupName(int g) => g == (int)PoolGroup.Solids ? "düzler" : g == (int)PoolGroup.Stripes ? "çizgililer" : "takım belli değil";

        void BallIcon(RawImage r, int n)
        {
            ballIcons = ballIcons ? ballIcons : Resources.Load<Texture2D>("Spor/simge");
            r.texture = ballIcons;
            r.uvRect = new Rect(n % 8 / 8f, 1 - (n / 8 + 1) / 3f, 1 / 8f, 1 / 3f);
        }

        void BuildSport(Snapshot v)
        {
            if (sportPanel) Object.Destroy(sportPanel.gameObject);
            var seats = Enumerable.Range(0, v.chairs.Length).Where(s => v.chairs[s].name != null).ToArray();
            for (int s = 0; s < sportRows.Length; s++) sportRows[s] = null;
            miniBoard = spinBox = null;
            if (v.game == RoomRules.Dart) BuildDartPanel(v, seats);
            else BuildPoolPanel(v, seats);
        }

        Text Left(Transform p, string t, float x, float y, int size, float w, string color, float h, FontStyle style = FontStyle.Bold)
        {
            var l = Label(p, t, x, y, size, w, color, h, style);
            l.alignment = TextAnchor.MiddleLeft;
            return l;
        }

        void BuildDartPanel(Snapshot v, int[] seats)
        {
            float rows = seats.Length * 62, h = rows + 128;
            sportPanel = Surface(page, 0, 0, 286, h, "120C08F4", radius: 12, rimHex: "E9C47E44", shadow: true, gradient: .05f);
            sportPanel.anchorMin = sportPanel.anchorMax = sportPanel.pivot = new Vector2(1, 1);
            sportPanel.anchoredPosition = new Vector2(-14, -14);
            float y = h / 2 - 37;
            foreach (int s in seats)
            {
                var row = sportRows[s] = new SportRow { Box = Surface(sportPanel, 0, y, 268, 56, RowIdle, radius: 9, rimHex: null, gradient: .05f) };
                row.Fill = row.Box.GetComponent<Image>();
                row.Name = Left(row.Box, "", -38, 12, 14, 172, HudText, 22);
                row.Name.horizontalOverflow = HorizontalWrapMode.Wrap;
                row.Name.verticalOverflow = VerticalWrapMode.Truncate;
                row.Sub = Left(row.Box, "", -38, -12, 11, 172, HudAccent, 18, FontStyle.Normal);
                row.Main = Label(row.Box, "", 88, 0, 32, 86, Cream, 44, FontStyle.Bold);
                y -= 62;
            }
            // Bu turun üç oku.
            dartChips = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                var chip = Surface(sportPanel, -88 + i * 62, y + 6, 56, 34, "05080799", radius: 8, rimHex: "E9C47E33", gradient: 0);
                dartChips[i] = Label(chip, "—", 0, 0, 16, 54, HudText, 30, FontStyle.Bold);
            }
            visitText = Label(sportPanel, "", 104, y + 6, 20, 60, HudAccent, 34, FontStyle.Bold);
            finishText = Label(sportPanel, "", 0, y - 32, 14, 264, "9BE0B4", 40, FontStyle.Bold);

            // Rakip atarken tahta yakından: atılan oklar noktayla.
            miniBoard = Surface(sportPanel, 0, -h / 2 - 128, 236, 236, "120C08DE", radius: 14, rimHex: "E9C47E44", gradient: 0);
            var pic = Rect(miniBoard, 0, 0, 220, 220).gameObject.AddComponent<RawImage>();
            pic.texture = Resources.Load<Texture2D>("Spor/tahta");
            pic.raycastTarget = false;
            miniDots = new RectTransform[3];
            for (int i = 0; i < 3; i++)
            {
                miniDots[i] = Surface(miniBoard, 0, 0, 13, 13, "FFE14AFF", radius: 6, rimHex: "000000FF", gradient: 0);
                miniDots[i].gameObject.SetActive(false);
            }
        }

        void BuildPoolPanel(Snapshot v, int[] seats)
        {
            bool carom = v.parlor.variant == (int)PoolVariant.ThreeCushion;
            sportPanel = Rect(page, 0, 0, 640, 66);
            sportPanel.anchorMin = sportPanel.anchorMax = sportPanel.pivot = new Vector2(.5f, 1);
            sportPanel.anchoredPosition = new Vector2(86, -12); // sol üstteki masa bilgisinin sağında
            foreach (int s in seats)
            {
                float x = s == v.me ? -162 : 162;
                var row = sportRows[s] = new SportRow { Box = Surface(sportPanel, x, 0, 314, 62, RowIdle, radius: 11, rimHex: "E9C47E44", gradient: .05f) };
                row.Fill = row.Box.GetComponent<Image>();
                row.Name = Left(row.Box, "", -52, 14, 14, 190, HudText, 22);
                row.Name.verticalOverflow = VerticalWrapMode.Truncate;
                row.Sub = Label(row.Box, "", 96, 14, 11, 104, HudAccent, 20);
                row.Sub.alignment = TextAnchor.MiddleRight;
                row.Icons = new RawImage[8];
                for (int i = 0; i < 8; i++)
                {
                    row.Icons[i] = Rect(row.Box, -134 + i * 31, -13, 27, 27).gameObject.AddComponent<RawImage>();
                    row.Icons[i].raycastTarget = false;
                }
                row.Main = Label(row.Box, "", 128, -12, 24, 50, Cream, 34, FontStyle.Bold);
                row.Main.gameObject.SetActive(carom);
            }
            // Sağ altta: vuruş noktası ve güç.
            spinBox = Surface(page, 0, 0, 178, 142, "120C08DE", radius: 14, rimHex: "E9C47E44", shadow: true, gradient: .05f);
            spinBox.SetParent(sportPanel, false);
            spinBox.anchorMin = spinBox.anchorMax = new Vector2(.5f, 1);
            var face = Rect(spinBox, -26, 10, 96, 96).gameObject.AddComponent<RawImage>();
            face.raycastTarget = false;
            BallIcon(face, 0);
            Box(face.transform, 0, 0, 96, 1, "00000030");
            Box(face.transform, 0, 0, 1, 96, "00000030");
            spinDot = Surface(face.transform, 0, 0, 13, 13, "D2322AFF", radius: 6, rimHex: "FFFFFFFF", gradient: 0);
            var track = Surface(spinBox, 58, 10, 24, 98, "05080799", radius: 7, rimHex: "E9C47E33", gradient: 0);
            powerFill = Surface(track, 0, 0, 18, 92, "E9A53AFF", radius: 5, rimHex: null, gradient: 0);
            powerFill.pivot = new Vector2(.5f, 0);
            powerFill.anchorMin = powerFill.anchorMax = new Vector2(.5f, 0);
            powerFill.anchoredPosition = new Vector2(0, 3);
            spinText = Label(spinBox, "", 0, -56, 12, 168, HudAccent, 22, FontStyle.Bold);
        }

        string sportKey, sportState;
        void SportHud(Snapshot v)
        {
            string key = $"{v.game}/{v.poolVariant}/{string.Join(",", v.chairs.Select(c => c.name ?? "-"))}";
            if (key != sportKey || !sportPanel) { sportKey = key; BuildSport(v); }
            var p = v.parlor;
            for (int s = 0; s < v.chairs.Length && s < sportRows.Length; s++)
            {
                var row = sportRows[s];
                if (row == null) continue;
                row.Fill.color = ColorOf(p.turnSeat == s && p.winners.Length == 0 ? RowTurn : RowIdle);
                row.Name.text = (s == v.me ? "Sen" : v.chairs[s].name) + (p.winners.Contains(s) ? "  ★" : "");
                if (v.game == RoomRules.Dart)
                {
                    row.Main.text = Get(p.scores, s).ToString();
                    row.Sub.text = (p.legsToWin > 1 ? $"Leg {Get(p.legs, s)}/{p.legsToWin}   ·   " : "") + $"Ort. {Get(p.average, s) / 10f:0.0}   ·   En iyi {Get(p.best, s)}";
                }
                else PoolRow(v, s, row);
            }
            if (v.game == RoomRules.Dart) DartVisit(v);
        }

        void DartVisit(Snapshot v)
        {
            var p = v.parlor;
            int count = p.darts.Length / 4, sum = 0;
            for (int i = 0; i < 3; i++)
            {
                bool has = i < count;
                dartChips[i].text = has ? DartBoard.Short(p.darts[i * 4 + 2], p.darts[i * 4 + 3]) : "—";
                if (has) sum += p.darts[i * 4 + 2] * p.darts[i * 4 + 3];
                miniDots[i].gameObject.SetActive(has);
                if (has) miniDots[i].anchoredPosition = new Vector2(p.darts[i * 4] / 100f, p.darts[i * 4 + 1] / 100f) * (110f / 225.5f);
            }
            visitText.text = p.busted ? "✕" : count > 0 ? sum.ToString() : "";
            string finish = "";
            if (p.busted) finish = "Patladı: puan geri döndü";
            else if (p.legWon) finish = "Leg bitti!";
            else if (p.turnSeat >= 0 && p.stage == (int)DartStage.Throwing && count < 3)
            {
                int left = Get(p.scores, p.turnSeat);
                var way = DartBoard.Checkout(left, 3 - count);
                finish = way != null && way.Length > 0 ? "Bitiriş:  " + string.Join("  ", way.Select(w => DartBoard.Short(w.number, w.times)))
                    : left <= 170 ? "Bu turda bitmez: çift bırakmaya bak" : "En yükseği: T20 (60 puan)";
            }
            finishText.text = finish;
            bool mini = p.turnSeat != v.me && p.winners.Length == 0;
            if (miniBoard.gameObject.activeSelf != mini) miniBoard.gameObject.SetActive(mini);
        }

        void PoolRow(Snapshot v, int s, SportRow row)
        {
            var p = v.parlor;
            if (p.variant == (int)PoolVariant.ThreeCushion)
            {
                row.Main.text = $"{Get(p.scores, s)}/{PoolGame.PointsToWin}";
                row.Sub.text = "üç bant";
                for (int i = 0; i < 8; i++) row.Icons[i].gameObject.SetActive(i == 0);
                BallIcon(row.Icons[0], 16 + (s == p.starter ? 0 : 1));
                return;
            }
            int g = Get(p.groups, s);
            row.Sub.text = GroupName(g);
            // Grubun kalan topları; hepsi girdiyse sekiz.
            int[] mine = g == 0 ? new int[0] : Enumerable.Range(g == (int)PoolGroup.Solids ? 1 : 9, 7).Where(i => p.balls.Length > i * 2 && PoolTable.On(p.balls, i)).ToArray();
            if (g != 0) mine = mine.Append(8).ToArray();
            for (int i = 0; i < 8; i++)
            {
                row.Icons[i].gameObject.SetActive(i < mine.Length);
                if (i >= mine.Length) continue;
                BallIcon(row.Icons[i], mine[i]);
                row.Icons[i].color = mine[i] == 8 && mine.Length > 1 ? new Color(1, 1, 1, .45f) : Color.white;
            }
        }

        // Her kare: güç ve falso göstergesi, ekranın sağ altında.
        void SportFrame(Snapshot v)
        {
            if (!sportPanel) return;
            bool sport = v.IsParlor && v.parlor != null && RoomRules.IsSportGame(v.game);
            bool hidden = resume && resume.activeSelf || scores && scores.gameObject.activeSelf;
            if (sportPanel.gameObject.activeSelf != (sport && !hidden)) sportPanel.gameObject.SetActive(sport && !hidden);
            var t = app.board?.Sport;
            if (!sport || t == null) return;
            // Top durunca, beyaz konunca yazılar hemen değişsin; sunucudan yeni durum gelmesi beklenmez.
            string state = $"{t.Rolling}/{t.Aiming}/{t.Placing}";
            if (state != sportState) { sportState = state; ParlorHud(v); }
            if (!spinBox) return;
            if (spinBox.gameObject.activeSelf != t.Aiming) spinBox.gameObject.SetActive(t.Aiming);
            if (!t.Aiming) return;
            var size = ((RectTransform)page).rect.size;
            spinBox.anchoredPosition = new Vector2(size.x / 2 - 192, -size.y + 100);
            spinDot.anchoredPosition = new Vector2(t.Side, t.Top) * 36;
            powerFill.sizeDelta = new Vector2(18, Mathf.Max(2, 92 * t.Pull));
            powerFill.GetComponent<Image>().color = Color.Lerp(ColorOf("4FC47AFF"), ColorOf("E8452FFF"), t.Pull);
            string spin = Mathf.Abs(t.Side) < .06f && Mathf.Abs(t.Top) < .06f ? "Falso yok  (WASD)"
                : (t.Top > .06f ? "İleri " : t.Top < -.06f ? "Geri " : "") + (t.Side > .06f ? "sağ " : t.Side < -.06f ? "sol " : "") + "falso  (C: sıfırla)";
            spinText.text = t.Pull > .02f ? $"Güç %{Mathf.RoundToInt(t.Pull * 100)}" : spin;
        }

        string SportSecondLine(Snapshot v)
        {
            var p = v.parlor;
            if (v.game == RoomRules.Dart) return $"{v.dartStart} • Çiftle bitirilir" + (p.legsToWin > 1 ? $" • {p.handNumber}. leg, {p.legsToWin} leg alan kazanır" : "");
            string kind = p.variant == (int)PoolVariant.ThreeCushion ? $"Üç Bant • {PoolGame.PointsToWin} sayı alan kazanır" : "Sekiz Top";
            return kind + (p.foul.Length > 0 && p.stage == (int)PoolStage.Aiming ? $"   •   Faul: {p.foul}" : "");
        }

        string SportMine(Snapshot v)
        {
            var p = v.parlor;
            if (v.game == RoomRules.Dart) return $"Kalan: {Get(p.scores, v.me)}    •    Ortalaman: {Get(p.average, v.me) / 10f:0.0}";
            if (p.variant == (int)PoolVariant.ThreeCushion) return $"Sayın: {Get(p.scores, v.me)}/{PoolGame.PointsToWin}    •    Topun: {(v.me == p.starter ? "beyaz" : "sarı")}";
            if (p.winners.Length > 0) return "Maç bitti";
            int g = Get(p.groups, v.me), left = app.board?.Sport?.Left(v.me) ?? 7;
            return g == 0 ? "Topların: ilk giren top belirler" : left == 0 ? "Topların bitti: sıra siyah sekizde" : $"Topların: {GroupName(g)}    •    Kalan: {left}";
        }

        string SportValue(Snapshot v, int s)
        {
            var p = v.parlor;
            if (v.game == RoomRules.Dart) return $"Kalan {Get(p.scores, s)} · leg {Get(p.legs, s)} · ort. {Get(p.average, s) / 10f:0.0}";
            if (p.variant == (int)PoolVariant.ThreeCushion) return $"Sayı {Get(p.scores, s)}/{PoolGame.PointsToWin}";
            return $"{GroupName(Get(p.groups, s))} · kalan {app.board?.Sport?.Left(s) ?? 7}";
        }

        string SportContext(Snapshot v)
        {
            var p = v.parlor;
            bool mine = p.turnSeat == v.me;
            string who = p.turnSeat >= 0 ? v.chairs[p.turnSeat].name : "";
            if (v.game == RoomRules.Dart)
                return p.stage == (int)DartStage.VisitOver ? "Oklar toplanıyor…" : mine ? $"Sıra sende: {3 - p.darts.Length / 4} okun var" : $"{who} atıyor";
            if (app.board?.Sport?.Rolling == true) return "Toplar yuvarlanıyor…";
            if (!mine) return $"{who} {(p.inHand && !p.breaking ? "beyaz topu yerleştiriyor" : "nişan alıyor")}";
            if (p.breaking) return p.variant == (int)PoolVariant.ThreeCushion ? "Açılış senin: iki topa da değ, arada üç bant gör" : "Açılış senin: üçgeni sert dağıt";
            if (p.inHand) return "Rakip faul yaptı: beyaz topu istediğin yere koy";
            if (p.variant == (int)PoolVariant.ThreeCushion) return "İki topa da değ, ikinciden önce en az üç banda çarp";
            return app.board?.Sport?.Left(v.me) == 0 ? "Siyah sekizi sok, maç senin" : "Sıra sende: kendi topuna vur";
        }

        string SportBarKey(Snapshot v) => RoomRules.IsSportGame(v.game) ? $"{resignArmed}/{app.board?.Sport?.Steering}" : "";

        void BuildSportBar(Snapshot v)
        {
            // Dartta pes edilmez; bilardoda rakip oynarken (ya da Alt basılıyken) tıklanır.
            if (v.game == RoomRules.Dart) return;
            Action(parlorBar, resignArmed ? "Emin misin?" : "Pes Et", 0, () =>
            {
                if (resignArmed) app.link.Send(Intent.SportResign);
                resignArmed = !resignArmed;
                parlorKey = null;
            }, 240, 120, "6E2A20F0", 32, null, 14);
        }
    }
}
