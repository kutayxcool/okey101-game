using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Bayrakçı Sami'nin defteri: rakip, pist, bahis. Yoldaki gösterge RaceHud'dur.
    public sealed partial class Interface
    {
        int raceWho = -1, raceTrack, raceTimes = 1;

        internal void RacePage()
        {
            var s = CareerMode.State;
            var race = s.Race;
            // İlk açılışta yenilmemiş ilk rakip seçili gelir.
            if (raceWho < 0) for (raceWho = 0; raceWho < CareerState.Racers.Length - 1 && race.wins[raceWho] > 0; raceWho++) { }
            const float High = 690, Top = High / 2;
            var p = CareerPaper(900, High, "RichCity Yarışı", CloseCareerPage);
            var rival = CareerState.Racers[raceWho];
            CareerLine(p, $"“{Lang.T(rival.Before)}”", Top - 100, 20, 760, NotebookInk, FontStyle.Italic);
            for (int i = 0; i < CareerState.Racers.Length; i++)
            {
                int who = i;
                var r = CareerState.Racers[i];
                bool open = s.RacerOpen(i), pick = i == raceWho;
                float y = Top - 154 - i * 64;
                var row = Surface(p, 14, y, 800, 58, pick ? "FFF3CF88" : "FFFFFF26", radius: 10, rimHex: pick ? "A8231BBB" : "6B513866", gradient: .02f);
                // Renk şeridi: kaporta ve şeridi.
                Surface(row, -379, 0, 14, 42, (CareerState.RidePaints[r.Paint - 1].Rgb).ToString("X6") + "FF", radius: 5, rimHex: "00000055", gradient: .1f);
                Left(row, r.Name, -238, 11, 21, 250, NotebookDeep, FontStyle.Bold);
                Left(row, open ? r.Note : $"Önce {CareerState.Racers[i - 1].Name} yenilecek", -128, -13, 15, 470, NotebookInk, FontStyle.Normal);
                Left(row, race.wins[i] + race.losses[i] == 0 ? "Daha yarışmadınız" : $"{race.wins[i]} galibiyet  ·  {race.losses[i]} yenilgi", 122, 11, 15, 230, NotebookGreen, FontStyle.Bold);
                var go = Action(row, open ? $"{Cash(r.Stake)}'dan başlar" : "Kapalı", 0, () => { raceWho = who; RacePage(); }, x: 306, w: 170, bg: pick ? Crimson : Walnut, h: 38, fontSize: 16);
                go.interactable = open;
            }
            float low = Top - 154 - 5 * 64;
            Chip("Pist", low + 4, CareerState.RaceTracks.Length, i => CareerState.RaceTracks[i], raceTrack, i => raceTrack = i);
            Chip("Bahis", low - 46, CareerState.RaceStakes.Length, i => Cash(rival.Stake * CareerState.RaceStakes[i]), System.Array.IndexOf(CareerState.RaceStakes, raceTimes), i => raceTimes = CareerState.RaceStakes[i]);
            float best = race.best[raceTrack];
            CareerLine(p, best > 0 ? $"Bu pistte en iyi derecen {RaceHud.Clock(best)}" : "Bu pistte henüz derecen yok", low - 88, 17, 700, NotebookGreen, FontStyle.Bold);
            var ride = CityRides.Riding;
            if (ride != null && CityRides.Current.Loan == ride) ride = null;
            bool can = s.CanRace(raceWho, raceTimes, ride, out string why);
            CareerLine(p, can ? $"Bir tur, önce geçen {Cash(2L * rival.Stake * raceTimes)} alır. Yol kapalı, polis karışmaz." : why, low - 116, 17, 780, can ? NotebookInk : NotebookRed, FontStyle.Normal);
            Action(p, "Çizgiye çık", 36 - Top, () =>
            {
                string no = CityRace.Current.Go(raceWho, raceTimes, raceTrack);
                if (no != null) { Toast(no); return; }
                CloseCareerPage();
            }, x: 14 - 130, w: 240, bg: Pine, h: 46, fontSize: 19).interactable = can;
            Action(p, "Kapat", 36 - Top, CloseCareerPage, x: 14 + 130, w: 200, bg: Crimson, h: 46, fontSize: 18);

            void Left(Transform row, string text, float x, float y, int size, float w, string color, FontStyle style)
            {
                var t = NoteLabel(row, text, x, y, size, w, color, 26, style);
                t.alignment = TextAnchor.MiddleLeft;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            void Chip(string name, float y, int n, System.Func<int, string> text, int at, System.Action<int> set)
            {
                var t = NoteLabel(p, name, 14 - 330, y, 20, 110, NotebookDeep, 30, FontStyle.Bold);
                t.alignment = TextAnchor.MiddleLeft;
                for (int i = 0; i < n; i++)
                {
                    int k = i;
                    Action(p, text(i), y, () => { set(k); RacePage(); }, x: 14 - 170 + i * 190, w: 178, bg: i == at ? Crimson : Walnut, h: 40, fontSize: 17);
                }
            }
        }
    }

    /// <summary>Yarışın göstergesi: üstte sıra, süre ve iki yarışçının turdaki yeri; ortada geri sayım; bitişte sonuç kartı.</summary>
    internal sealed class RaceHud : MonoBehaviour
    {
        const float W = 520, BarW = 470;
        Interface ui;
        RectTransform panel, mine, theirs, card;
        Text place, clock, gap, big, head, sum, extra;
        CanvasGroup bigFade;

        internal static string Clock(float s) => $"{(int)s / 60}:{s % 60:00.0}".Replace(',', '.');

        internal static RaceHud Create(Interface ui, Transform root)
        {
            var holder = Interface.CityRect(root, 0, 0, 0, 0);
            holder.gameObject.name = "Yarış göstergesi";
            holder.anchorMin = holder.anchorMax = new Vector2(.5f, 1);
            var hud = holder.gameObject.AddComponent<RaceHud>();
            hud.ui = ui;
            hud.Make(holder);
            holder.SetAsFirstSibling();
            return hud;
        }

        void Make(RectTransform holder)
        {
            Text Line(Transform p, float x, float y, int size, float w, string color, float h, TextAnchor side)
            {
                var t = ui.CityLabel(p, "", x, y, size, w, color, h, FontStyle.Bold);
                t.alignment = side;
                return t;
            }
            panel = Interface.CitySurface(holder, 0, -58, W, 88, "0A0E0CE6", 14, "FFFFFF30");
            place = Line(panel, -170, 16, 25, 160, "F2C84A", 34, TextAnchor.MiddleLeft);
            clock = Line(panel, 0, 16, 30, 180, "FFFFFF", 38, TextAnchor.MiddleCenter);
            gap = Line(panel, 160, 16, 19, 180, "D8D2C6", 34, TextAnchor.MiddleRight);
            Plain(panel, 0, -22, BarW, 6, "FFFFFF2E");
            theirs = Interface.CitySurface(panel, 0, -22, 18, 18, "E0523EFF", 9, "FFFFFFCC");
            mine = Interface.CitySurface(panel, 0, -22, 22, 22, "5BC46BFF", 11, "FFFFFFFF");
            big = Line(holder, 0, -250, 120, 700, "FFFFFF", 160, TextAnchor.MiddleCenter);
            big.raycastTarget = false;
            var dark = big.gameObject.AddComponent<Shadow>();
            dark.effectColor = new Color(0, 0, 0, .75f);
            dark.effectDistance = new Vector2(4, -4);
            bigFade = big.gameObject.AddComponent<CanvasGroup>();
            card = Interface.CitySurface(holder, 0, -330, 460, 170, "0A0E0CF0", 16, "F2C84A88");
            head = Line(card, 0, 48, 32, 430, "F2C84A", 44, TextAnchor.MiddleCenter);
            sum = Line(card, 0, 4, 22, 430, "FFFFFF", 32, TextAnchor.MiddleCenter);
            extra = Line(card, 0, -42, 17, 430, "D8D2C6", 52, TextAnchor.MiddleCenter);
            extra.horizontalOverflow = HorizontalWrapMode.Wrap;
            foreach (Transform t in holder) t.gameObject.SetActive(false);
        }

        static void Plain(Transform p, float x, float y, float w, float h, string color)
        {
            var im = Interface.CityRect(p, x, y, w, h).gameObject.AddComponent<Image>();
            im.color = Interface.CityColor(color);
            im.raycastTarget = false;
        }

        static void Set(Component c, bool on) { if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }

        void LateUpdate()
        {
            var r = CityRace.Current;
            bool clear = r && !(Phone.Current && Phone.Current.IsOpen), run = clear && r.Now == CityRace.Step.Run, count = clear && r.Now is CityRace.Step.Count or CityRace.Step.Line;
            Set(panel, run || count);
            Set(card, clear && r.Card);
            bool call = clear && (r.Now == CityRace.Step.Count && r.Beat > 0 || run && (r.Clock < 1.1f || r.Astray));
            Set(big, call);
            if (call)
            {
                bool lost = run && r.Clock >= 1.1f;
                string says = lost ? "Piste dön" : run ? "Başla!" : r.Beat.ToString();
                if (big.text != Lang.T(says)) { big.text = Lang.T(says); big.fontSize = lost ? 54 : 120; big.color = Interface.CityColor(lost ? "FF8A70" : run ? "7BE08A" : "FFFFFF"); }
                bigFade.alpha = lost ? .65f + .35f * Mathf.Sin(Time.time * 6) : run ? Mathf.Clamp01(2.2f - r.Clock * 2) : 1;
            }
            if (run || count)
            {
                bool first = r.Mine >= r.Theirs;
                place.text = first ? "1. sıra" : "2. sıra";
                place.color = Interface.CityColor(first ? "7BE08A" : "F2C84A");
                clock.text = Clock(r.Clock);
                int d = Mathf.RoundToInt(Mathf.Abs(r.Mine - r.Theirs));
                gap.text = !run ? Lang.T(CareerState.RaceTracks[r.Track]) : first ? $"{d} m önde" : $"{d} m geride";
                mine.anchoredPosition = new Vector2(-BarW / 2 + BarW * Mathf.Clamp01(r.Mine / r.Length), -22);
                theirs.anchoredPosition = new Vector2(-BarW / 2 + BarW * Mathf.Clamp01(r.Theirs / r.Length), -22);
            }
            if (card.gameObject.activeSelf)
            {
                var x = r.Result;
                var who = CareerState.Racers[r.Who];
                head.text = x.won ? "Kazandın!" : r.Quit ? "Yarışı bıraktın" : "Kaybettin";
                head.color = Interface.CityColor(x.won ? "7BE08A" : "FF8A70");
                sum.text = x.won ? $"{Interface.Cash(x.pay)}  ·  {Clock(x.time)}" + (x.fame > 0 ? "  ·  " + Lang.T($"+{x.fame} ün") : "") : $"{Interface.Cash(who.Stake * r.Times)} gitti";
                extra.text = (x.record ? Lang.T("Pist rekorun!") + "  " : "") + $"“{Lang.T(x.won ? who.Won : who.Lost)}”";
            }
        }
    }
}
