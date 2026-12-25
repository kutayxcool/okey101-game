using System;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Yan işlerin sayfaları: kâhyanın defteri ve kapıdaki zil panosu. Yoldaki gösterge JobHud'dur.
    public sealed partial class Interface
    {
        /// <summary>Kâhya Rıza'nın defteri: kendi araban ya da durağın sarı taksisiyle mesai.</summary>
        internal void CabPage()
        {
            var s = CareerMode.State;
            var jobs = CityJobs.Current;
            var cars = s.Rides.FindAll(r => CareerState.RideModels[r.model].Car);
            bool on = jobs.OnShift;
            int rows = on ? 1 : cars.Count + 1;
            float high = 372 + rows * 58, top = high / 2;
            var p = CareerPaper(680, high, "Fener Taksi", CloseCareerPage);
            CareerLine(p, on ? "“Kolay gelsin kaptan. Yoruldun mu?”" : s.JobRank(JobKind.Taxi) == 0 ? "“Direksiyon burada, yolcu orada. Sarsma, güler yüz göster, gerisi gelir.”" : "“Hoş geldin kaptan, müşteri seni soruyor.”", top - 108, 19, 560, NotebookInk, FontStyle.Italic);
            CareerLine(p, RankLine(s, JobKind.Taxi), top - 140, 18, 560, NotebookGreen, FontStyle.Bold);
            float y = top - 196;
            if (on)
            {
                CareerLine(p, jobs.Trips == 0 ? "Daha yolcu taşımadın" : $"{jobs.Trips} yolcu  ·  {Cash(jobs.Made)}  ·  yıldız {jobs.Stars:0.0}", y, 24, 560, NotebookDeep, FontStyle.Bold);
                Action(p, "Mesaiyi bitir", y - 62, () => { CloseCareerPage(); jobs.EndShift(); }, x: 14, w: 300, bg: Pine, h: 48, fontSize: 19);
            }
            else
            {
                void Row(string text, RideData car)
                {
                    Action(p, text, y, () =>
                    {
                        string no = jobs.StartShift(car);
                        if (no != null) { Toast(no); return; }
                        CloseCareerPage();
                        Toast(car == null ? "Durağın sarı taksisi senin. Bin, yolcu telsizden düşer." : "Levha takıldı. Arabana bin, yolcu telsizden düşer.");
                    }, x: 14, w: 520, bg: car == null ? Walnut : Pine, h: 46, fontSize: 18);
                    y -= 58;
                }
                foreach (var c in cars) Row($"{CareerState.RideModels[c.model].Name} ile çalış, kazancın hepsi senin", c);
                Row(s.CabShare == 0 ? "Durağın taksisiyle çalış, durak senin: pay kesilmez" : $"Durağın taksisiyle çalış, ücretin %{Mathf.RoundToInt(s.CabShare * 100)}'i durağın", null);
                CareerLine(p, "Yolcu teklifini 1 ile al, 2 ile geç. Sorularına 1, 2, 3 ile cevap ver.", y + 4, 16, 560, NotebookInk, FontStyle.Normal);
            }
            Action(p, "Kapat", 37 - top, CloseCareerPage, x: 14, w: 180, bg: Crimson, h: 40, fontSize: 17);
        }

        internal static string RankLine(CareerState s, JobKind kind)
        {
            int left = s.JobsToRank(kind);
            string rank = Lang.T(CareerState.JobRanks[s.JobRank(kind)]);
            return left == 0 ? $"Ustalık: {rank}" : $"Ustalık: {rank}  ·  sonrakine {left} iş";
        }

        /// <summary>Apartmanın zil panosu: pakette yazan ada basılır. said: yanlış zilden gelen söz.</summary>
        internal void BellPage(string said)
        {
            var jobs = CityJobs.Current;
            if (jobs.Parcel == null) return;
            string name = jobs.Parcel.Names[jobs.Stop];
            var names = CourierJob.Bells(name, jobs.BellSeed);
            var p = CareerPaper(620, 640, "Zil panosu", CloseCareerPage);
            CareerLine(p, $"Pakette yazan ad: {name}", 214, 25, 520, NotebookDeep, FontStyle.Bold);
            // Pirinç levha: solda isim kartı, sağda yuvarlak zil.
            var plate = Surface(p, 14, -10, 500, 372, "B08A4AFF", radius: 16, rimHex: "F6DDA0AA", shadow: true, gradient: .22f);
            foreach (var (x, y) in new[] { (-234f, 170f), (234f, 170f), (-234f, -170f), (234f, -170f) }) Surface(plate, x, y, 13, 13, "6E5426FF", radius: 6, rimHex: "F6DDA088", gradient: .3f);
            for (int i = 0; i < names.Length; i++)
            {
                string n = names[i];
                float x = i % 2 == 0 ? -119 : 119, y = 128 - i / 2 * 85;
                var card = Surface(plate, x - 26, y, 158, 52, "F4EEDCFF", radius: 5, rimHex: "5A431C99", gradient: .05f);
                NoteLabel(card, n, 0, 0, 25, 150, NotebookInk, 44, FontStyle.Bold);
                var ring = Surface(plate, x + 84, y, 52, 52, "3A2C14FF", radius: 26, rimHex: "F6DDA0AA", gradient: .2f);
                var knob = Action(ring, "", 0, () => jobs.Ring(n), x: 0, w: 38, bg: "E8E2D2FF", h: 38, fontSize: 12);
                knob.name = "Zil " + n;
            }
            CareerLine(p, said ?? "Doğru zile bir kerede basarsan bahşiş tam gelir.", -222, 18, 540, said != null ? NotebookRed : NotebookInk, FontStyle.Italic);
            Action(p, "Kapat", -272, CloseCareerPage, x: 14, w: 180, bg: Crimson, h: 40, fontSize: 17);
        }
    }

    /// <summary>Sağ üstteki iş kartı: ne taşınıyor, nereye, kalan süre, sağlamlık ya da memnuniyet; yolcunun sorusu ve cevapları.</summary>
    internal sealed class JobHud : MonoBehaviour
    {
        const float W = 344;
        Interface ui;
        RectTransform panel;
        Text title, main, note, side;
        readonly Text[] picks = new Text[3], names = new Text[2], values = new Text[2];
        readonly RectTransform[] rows = new RectTransform[3], bars = new RectTransform[2], backs = new RectTransform[2];
        readonly CanvasGroup[] keep = new CanvasGroup[1];
        float at;

        internal static JobHud Create(Interface ui, Transform root)
        {
            var holder = Interface.CityRect(root, 0, 0, 0, 0);
            holder.gameObject.name = "İş kartı";
            holder.anchorMin = holder.anchorMax = Vector2.one;
            var hud = holder.gameObject.AddComponent<JobHud>();
            hud.ui = ui;
            hud.Make(holder);
            holder.SetAsFirstSibling();
            return hud;
        }

        internal bool Shown => panel.gameObject.activeSelf;

        void Make(RectTransform holder)
        {
            panel = Interface.CitySurface(holder, -14 - W / 2, -100, W, 160, "0A0E0CE6", 14, "FFFFFF30");
            Text Line(int size, string color, float h, TextAnchor side, FontStyle style = FontStyle.Bold, Transform p = null)
            {
                var t = ui.CityLabel(p ? p : panel, "", 0, 0, size, W - 32, color, h, style);
                t.alignment = side;
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                return t;
            }
            title = Line(13, "F2C84A", 20, TextAnchor.MiddleLeft);
            side = Line(13, "D8D2C6", 20, TextAnchor.MiddleRight);
            main = Line(22, "FFFFFF", 30, TextAnchor.MiddleLeft);
            note = Line(15, "D8D2C6", 40, TextAnchor.UpperLeft, FontStyle.Normal);
            for (int i = 0; i < 2; i++)
            {
                names[i] = Line(13, "D8D2C6", 18, TextAnchor.MiddleLeft);
                values[i] = Line(13, "FFFFFF", 18, TextAnchor.MiddleRight);
                foreach (var (list, color) in new[] { (backs, "FFFFFF26"), (bars, "5BC46B") })
                {
                    var r = Interface.CityRect(panel, 0, 0, 100, 7);
                    var im = r.gameObject.AddComponent<Image>();
                    im.color = Interface.CityColor(color);
                    im.raycastTarget = false;
                    list[i] = r;
                }
            }
            for (int i = 0; i < 3; i++)
            {
                rows[i] = Interface.CitySurface(panel, 0, 0, W - 28, 30, "FFFFFF16", 8, "FFFFFF22");
                var key = Interface.CitySurface(rows[i], -(W - 28) / 2 + 17, 0, 22, 22, "F2C84AFF", 6, null);
                var k = ui.CityLabel(key, (i + 1).ToString(), 0, 0, 15, 22, "1A1408", 22, FontStyle.Bold);
                k.alignment = TextAnchor.MiddleCenter;
                picks[i] = ui.CityLabel(rows[i], "", 16, 0, 16, W - 74, "FFFFFF", 28, FontStyle.Bold);
                picks[i].alignment = TextAnchor.MiddleLeft;
            }
            panel.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (Time.unscaledTime < at) return;
            at = Time.unscaledTime + .08f;
            var j = CityJobs.Current;
            bool on = j && !ui.CityHidden && !(Phone.Current && Phone.Current.IsOpen) && Fill(j);
            if (panel.gameObject.activeSelf != on) panel.gameObject.SetActive(on);
        }

        static string Time1(float s) { int n = Mathf.Max(0, Mathf.CeilToInt(s)); return $"{n / 60}:{n % 60:00}"; }

        bool Fill(CityJobs j)
        {
            if (j.Parcel is { } parcel)
            {
                bool have = j.Stop >= 0;
                Set("PAKET SERVİS", parcel.Doors.Length > 1 ? $"{Mathf.Max(0, j.Stop) + 1} / {parcel.Doors.Length}" : "",
                    have ? parcel.Names[j.Stop] : Lang.T(parcel.Cargo.Name),
                    have ? "Kapıya git, zil panosunda bu ada bas." : $"{Lang.T(RichCity.Spots[(int)parcel.Cargo.From].Name)} önünden al.",
                    have ? ("Paket", $"%{Mathf.RoundToInt(j.State)}", j.State / 100) : null,
                    have ? ("Kalan süre", j.Late ? "geç kaldın" : Time1(j.Left), j.Left / parcel.Seconds) : null, null);
                return true;
            }
            if (j.Last is { } r && Time.time < r.Until)
            {
                Set(r.Title, r.Stars > 0 ? new string('★', r.Stars) + new string('☆', 5 - r.Stars) : "", r.Tip > 0 ? $"{Interface.Cash(r.Pay)}  +  bahşiş {Interface.Cash(r.Tip)}" : Interface.Cash(r.Pay), Lang.T(r.Line), null, null, null);
                return true;
            }
            if (!j.OnShift) return false;
            string sum = j.Trips == 0 ? "" : $"{j.Trips} yolcu  ·  {Interface.Cash(j.Made)}";
            if (j.Fare is { } fare)
            {
                string kind = Lang.T(CabRide.Kinds[(int)fare.Kind]);
                if (j.phase != CityJobs.Phase.Drive)
                {
                    Set("YOLCUYA GİT", sum, kind, j.phase == CityJobs.Phase.Board ? "Yolcu biniyor." : "Kaldırımda el sallıyor. Yanında dur, binsin.", ("Sabrı", Time1(j.Clock), Mathf.Clamp01(j.Clock / 90)), null, null);
                    return true;
                }
                var ask = j.Asking >= 0 ? fare.Asks[j.Asking] : default;
                Set(fare.Where, sum, kind, j.Asking >= 0 ? Lang.T(ask.Line) : j.Said != null ? Lang.T(j.Said) : "Sert fren yapma, savurma, bir yere çarpma.",
                    ("Memnuniyet", $"%{Mathf.RoundToInt(fare.Joy)}", fare.Joy / 100), ("Kalan süre", j.Clock <= 0 ? "geç kaldın" : Time1(j.Clock), j.Clock / fare.Seconds), j.Asking >= 0 ? ask.Answers : null);
                return true;
            }
            if (j.Call is { } call)
            {
                Set("YENİ YOLCU", sum, Lang.T(call.Where), $"{Lang.T(CabRide.Kinds[(int)call.Kind])}  ·  {Mathf.RoundToInt(call.Metres / 10) * 10} m  ·  {Interface.Cash(CareerMode.State.JobPay(JobKind.Taxi, call.Fare * (j.OnLoan ? 1 - CareerState.CabCut : 1)))}",
                    null, null, new[] { "Yolcuyu al", "Sıradakini bekle" });
                return true;
            }
            Set("MESAİDESİN", sum, j.Driving ? "Yolcu bekleniyor" : "Taksine bin", j.Driving ? "Dolaşmaya devam et, telsiz çalınca bak." : "Mesaiyi durakta ya da telefondan bitirirsin.", null, null, null);
            return true;
        }

        // Kartın boyu içindekine göre uzar.
        void Set(string head, string right, string big, string small, (string name, string value, float part)? a, (string name, string value, float part)? b, string[] options)
        {
            title.text = head;
            side.text = right;
            main.text = big;
            note.text = small;
            bool two = small != null && small.Length > 42;
            int n = options?.Length ?? 0;
            float h = 20 + 20 + 32 + (two ? 40 : 22) + (a != null ? 26 : 0) + (b != null ? 26 : 0) + (n > 0 ? 6 + n * 35 : 0) + 8;
            panel.sizeDelta = new Vector2(W, h);
            panel.anchoredPosition = new Vector2(-14 - W / 2, -14 - h / 2);
            float y = h / 2 - 20;
            Put(title.rectTransform, y);
            Put(side.rectTransform, y);
            Put(main.rectTransform, y -= 26);
            Put(note.rectTransform, y - (two ? 38 : 38));
            y -= two ? 60 : 42;
            Bar(0, a, ref y);
            Bar(1, b, ref y);
            y -= 10;
            for (int i = 0; i < 3; i++)
            {
                if (rows[i].gameObject.activeSelf != i < n) rows[i].gameObject.SetActive(i < n);
                if (i >= n) continue;
                Put(rows[i], y - 12);
                picks[i].text = Lang.T(options[i]);
                y -= 35;
            }
        }

        static void Put(RectTransform r, float y) => r.anchoredPosition = new Vector2(0, y);

        void Bar(int i, (string name, string value, float part)? row, ref float y)
        {
            foreach (var c in new Component[] { names[i], values[i], bars[i], backs[i] }) if (c.gameObject.activeSelf != row.HasValue) c.gameObject.SetActive(row.HasValue);
            if (row is not { } r) return;
            names[i].text = r.name;
            values[i].text = r.value;
            Put(names[i].rectTransform, y);
            Put(values[i].rectTransform, y);
            const float Long = 136, X = 12;
            float part = Mathf.Clamp01(r.part);
            backs[i].sizeDelta = new Vector2(Long, 7);
            backs[i].anchoredPosition = new Vector2(X, y);
            bars[i].sizeDelta = new Vector2(Long * part, 7);
            bars[i].anchoredPosition = new Vector2(X - Long / 2 + Long * part / 2, y);
            bars[i].GetComponent<Image>().color = Interface.CityColor(part > .6f ? "5BC46B" : part > .3f ? "E8B23A" : "E0523E");
            y -= 26;
        }
    }
}
