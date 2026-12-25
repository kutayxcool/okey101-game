using System;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>Konuşma kutusundaki cevaplardan biri.</summary>
    internal readonly struct TalkOption
    {
        internal readonly string Label, Note, Hue;
        internal readonly bool Off;                        // parası yetmiyor: görünür ama seçilmez
        internal readonly Action Pick;
        internal TalkOption(string label, Action pick, string hue = null, string note = null, bool off = false) { Label = label; Pick = pick; Hue = hue; Note = note; Off = off; }
    }

    // Karşısındakiyle konuşma: kişi görünür kalır, sözü ekranın altındaki kutuda harf harf yazılır.
    public sealed partial class Interface
    {
        /// <summary>Satırları sırayla söyletir; son satırda cevaplar çıkar. Cevaba basılınca kutu kapanır.</summary>
        internal void Talk(string who, string role, IReadOnlyList<string> lines, Func<Vector3> face, params TalkOption[] options)
        {
            Okey.Game.Phone.Current?.Close(true);
            CloseCareerPage();
            toast.transform.parent.gameObject.SetActive(false);
            careerPage = Box(careerRoot, 0, 0, 0, 0, "00000000");
            Stretch(careerPage);
            careerPage.GetComponent<Image>().raycastTarget = true;
            var shade = Box(careerPage, 0, 0, 0, 300, "0A060466");
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = new Vector2(1, 0);
            shade.pivot = new Vector2(.5f, 0);
            shade.anchoredPosition = Vector2.zero;
            shade.GetComponent<Image>().sprite = MenuVisuals.SoftShadow();
            shade.GetComponent<Image>().type = Image.Type.Sliced;
            var bar = Surface(careerPage, 0, 0, 940, 206, "22150DF5", radius: 18, rimHex: "C8985588", shadow: true, gradient: .16f);
            bar.anchorMin = bar.anchorMax = new Vector2(.5f, 0);
            bar.pivot = new Vector2(.5f, 0);
            bar.anchoredPosition = new Vector2(0, 26);
            bar.GetComponent<Image>().raycastTarget = true;
            float nameWide = Mathf.Max(190, 40 + Lang.T(who).Length * 13);
            var plate = Surface(bar, -470 + 34 + nameWide / 2, 103, nameWide, 40, "7A2A1EFF", radius: 10, rimHex: "FFD79A99", shadow: false, gradient: .2f);
            Label(plate, who, 0, 1, 21, nameWide - 16, Cream, 36, FontStyle.Bold);
            if (!string.IsNullOrEmpty(role)) { var r = Label(bar, role, -470 + 34 + nameWide + 14 + 200, 84, 16, 400, "D8BE94", 26, FontStyle.Italic); r.alignment = TextAnchor.MiddleLeft; }
            var body = NoteLabel(bar, "", 0, 24, 27, 860, "F6E9CF", 104, FontStyle.Normal, TextAnchor.UpperLeft);
            body.lineSpacing = 1.02f;
            var more = Label(bar, "Devam  ›", 374, -74, 18, 150, "FFD79A", 34, FontStyle.Bold);
            more.alignment = TextAnchor.MiddleRight;
            more.gameObject.SetActive(false);
            var answers = new List<Button>();
            // Sık kelimeli cevaplar da sığsın diye düğmeler eldeki yeri paylaşır.
            float room = 876f, total = 0;
            foreach (var o in options) total += Mathf.Max(9, o.Label.Length);
            float at = -room / 2;
            for (int i = 0; i < options.Length; i++)
            {
                var o = options[i];
                float w = Mathf.Min(options.Length == 1 ? 300 : 420, room * Mathf.Max(9, o.Label.Length) / total) - 10;
                string text = o.Label + (o.Note == null ? "" : "  " + o.Note);
                var b = Action(bar, text, -68, () => Choose(o), x: at + w / 2 + 5, w: w, bg: o.Off ? "4A4038" : o.Hue ?? (i == 0 ? Pine : "5A4430"), h: 44, fontSize: 17);
                var t = b.GetComponentInChildren<Text>();
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 12;
                t.resizeTextMaxSize = 17;
                at += w + 10;
                answers.Add(b);
                b.gameObject.SetActive(false);
            }
            var box = careerPage.gameObject.AddComponent<TalkBox>();
            HouseHud.OpenModal(box.Skip);
            box.Begin(bar, body, more, answers, lines, face, who, n => { if (n < options.Length) Choose(options[n]); });
            var hit = careerPage.gameObject.AddComponent<Button>();
            hit.transition = Selectable.Transition.None;
            hit.onClick.AddListener(box.Next);

            void Choose(TalkOption o)
            {
                if (o.Off) { ScreenSound.Play("tik"); return; }
                ScreenSound.Play("tik");
                CloseCareerPage();
                o.Pick?.Invoke();
            }
        }

        // ---------- Hikâye sayfaları ----------

        static readonly Dictionary<string, Texture2D> storyArt = new();
        internal static Texture2D StoryArt(string name)
        {
            if (!storyArt.TryGetValue(name, out var t) || !t) storyArt[name] = t = Resources.Load<Texture2D>("Hikaye/" + name);
            return t;
        }

        // Kâğıda yapıştırılmış fotoğraf: beyaz kenar, hafif eğik.
        RectTransform Photo(Transform p, string art, float x, float y, float w, float h, float turn = 0, float alpha = 1)
        {
            var frame = Surface(p, x, y, w + 14, h + 14, "F8F1E0FF", radius: 4, rimHex: "6B4A2A66", shadow: w > 200, gradient: 0f);
            frame.localRotation = Quaternion.Euler(0, 0, turn);
            var tex = StoryArt(art);
            var pic = Rect(frame, 0, 0, w, h).gameObject.AddComponent<RawImage>();
            pic.texture = tex;
            pic.raycastTarget = false;
            pic.color = tex ? new Color(1, 1, 1, alpha) : ColorOf("8A7A62");
            if (tex)
            {
                // Resim kutuyu doldurur, fazlası kırpılır.
                float have = tex.width / (float)tex.height, want = w / h;
                pic.uvRect = have > want ? new Rect((1 - want / have) / 2, 0, want / have, 1) : new Rect(0, (1 - have / want) / 2, 1, have / want);
            }
            return frame;
        }

        /// <summary>Biten bölümün kartı: resmi, ne olduğu ve karşılığı.</summary>
        internal void StoryCard(int chapter, long money, int fame)
        {
            var c = StoryChapter.All[chapter];
            var p = CareerPaper(820, 660, c.Title, CloseCareerPage);
            CareerLine(p, $"Cemal Dayı'nın hikâyesi  ·  {chapter + 1}. bölüm bitti", 226, 19, 600, NotebookMuted, FontStyle.Italic);
            Photo(p, $"h{chapter + 1}", 16, 66, 460, 258, chapter % 2 == 0 ? -1.4f : 1.2f);
            NoteLabel(p, c.Memory, 22, -142, 21, 660, NotebookInk, 104, FontStyle.Normal, TextAnchor.UpperCenter);
            CareerLine(p, (money > 0 ? Cash(money) + "  ve  " : "") + $"+{fame} ün" + (chapter == StoryChapter.All.Length - 1 ? "  ·  Cemal Dayı'nın işleri artık iki kat öder" : ""), -214, 23, 660, NotebookGreen, FontStyle.Bold);
            Action(p, chapter == StoryChapter.All.Length - 1 ? "Sağ ol Dayı" : "Tamam", -268, CloseCareerPage, x: 20, w: 200, bg: Pine, h: 44, fontSize: 18);
        }

        /// <summary>Çınarın kovuğundan çıkan mektup.</summary>
        internal void StoryLetter(Action done)
        {
            var p = CareerPaper(700, 700, "Cemal'e", null);
            string[] lines =
            {
                "Bunu okuyorsan kızgınlığın geçmiş demektir.",
                "Kasayı ben boşalttım, doğru. Ama cebime değil.",
                "Tefeci o gece kapıya geldi. Senette senin adın",
                "vardı. “Ya para ya Cemal” dedi. Parayı verdim,",
                "yetmedi, kalanına da kendi adımı yazdım.",
                "",
                "Söylesem adamın peşine düşerdin, bilirim seni.",
                "Hırsız sansınlar, sağ kal dedim. Nazmi'ye de",
                "sen sormadan konuşmamasını tembihledim.",
                "",
                "Feneri gördüğüm yerdeyim. Belki bir gün",
                "bir çay koyarsın."
            };
            for (int i = 0; i < lines.Length; i++) NoteLabel(p, lines[i], 40, 206 - i * 33, 23, 590, "23405E", 34, FontStyle.Italic, TextAnchor.MiddleLeft).horizontalOverflow = HorizontalWrapMode.Overflow;
            NoteLabel(p, "Halit", 200, -200, 34, 200, "23405E", 44, FontStyle.BoldAndItalic);
            Action(p, "Katla, cebine koy", -276, () => { CloseCareerPage(); done?.Invoke(); }, x: 20, w: 240, bg: Pine, h: 46, fontSize: 18);
        }

        // Cep Defteri'nin dördüncü sayfası: solda hikâyenin bölümleri, sağda komşular.
        void StoryPage()
        {
            var s = CareerMode.State;
            var p = CareerPaper(1040, 716, "Hikâye ve Komşular", CloseCareerPage);
            careerBook = true;
            BookTabs(p, 3, 240);
            const float left = -166;
            for (int i = 0; i < StoryChapter.All.Length; i++)
            {
                var c = StoryChapter.All[i];
                bool done = i < s.Story.chapter, now = i == s.Story.chapter && (s.Story.step > 0 || s.StoryOffered), open = done || now && s.Story.step > 0;
                float y = 166 - i * 96;
                var row = Surface(p, left, y, 600, 90, done ? "E9DFC6CC" : now ? "F3EAD2FF" : "D8CDB466", radius: 10, rimHex: now ? "A8231B99" : "8A6A4440", gradient: 0f);
                if (open) Photo(row, $"h{i + 1}", -234, 0, 112, 66, i % 2 == 0 ? -2 : 2, done ? 1 : .55f);
                else NoteLabel(row, "?", -234, 0, 46, 100, "8A7A62", 60, FontStyle.Bold);
                NoteLabel(row, open ? $"{i + 1}. {c.Title}" : $"{i + 1}. bölüm", 62, 28, 21, 450, done ? NotebookGreen : NotebookInk, 28, FontStyle.Bold, TextAnchor.MiddleLeft);
                string text = done ? c.Brief : !now ? "" : s.Story.step == 0 ? "Cemal Dayı sana bir şey anlatmak istiyor." : s.Story.step == 2 ? "Oldu. Cemal Dayı seni bekliyor." : $"{c.Goal}.  Yeri: {c.Place}";
                if (!done && !now && i == s.Story.chapter) text = s.Data.questsDone == 0 ? "Önce Cemal Dayı'nın bir işini bitir." : "Cemal Dayı yarın devam edecek.";
                var note = NoteLabel(row, text, 62, -17, 18, 450, now ? NotebookRed : NotebookInk, 56, FontStyle.Normal, TextAnchor.UpperLeft);
                note.resizeTextForBestFit = true;
                note.resizeTextMinSize = 13;
                note.resizeTextMaxSize = 18;
            }
            for (int i = 0; i < Neighbours.Count; i++)
            {
                var n = Neighbours.All[i];
                float y = 153 - i * 120;
                var card = Surface(p, 312, y, 330, 114, "E9DFC6CC", radius: 10, rimHex: s.GoodNeighbour(i) ? "175C3699" : "8A6A4440", gradient: 0f);
                NoteLabel(card, n.Name, 0, 38, 20, 300, NotebookInk, 28, FontStyle.Bold, TextAnchor.MiddleLeft);
                NoteLabel(card, n.Flat, 0, 38, 15, 300, NotebookMuted, 26, FontStyle.Normal, TextAnchor.MiddleRight);
                NoteLabel(card, s.Door.lent[i] > 0 ? $"Sende {Cash(s.Door.lent[i])} borcu var" : n.Trait, 0, 15, 15, 300, s.Door.lent[i] > 0 ? NotebookRed : NotebookMuted, 24, FontStyle.Normal, TextAnchor.MiddleLeft);
                for (int k = 0; k < CareerState.MostFavour; k++)
                    Surface(card, -143 + k * 21, -10, 17, 13, k < s.Favour(i) ? k >= CareerState.GoodTerms - 1 && s.GoodNeighbour(i) ? "1F7A48FF" : "B8893EFF" : "8A7A6240", radius: 5, rimHex: "5A402044", gradient: 0f);
                NoteLabel(card, "hatır", 112, -10, 14, 70, NotebookMuted, 22, FontStyle.Italic, TextAnchor.MiddleRight);
                var perk = NoteLabel(card, n.Perk, 0, -36, 15, 300, s.GoodNeighbour(i) ? NotebookGreen : NotebookMuted, 26, s.GoodNeighbour(i) ? FontStyle.Bold : FontStyle.Normal, TextAnchor.MiddleLeft);
                perk.resizeTextForBestFit = true;
                perk.resizeTextMinSize = 11;
                perk.resizeTextMaxSize = 15;
            }
            CareerLine(p, "Hatırı yerinde olan komşu, borcun yetmediği sabah bir kez senin için para koyar.", -308, 18, 900, NotebookMuted, FontStyle.Italic, x: 10);
        }
    }

    // Kutunun akışı: harfler, sıradaki satır, cevaplar; bu sırada göz konuşana döner.
    internal sealed class TalkBox : MonoBehaviour
    {
        const float Pace = 52;                             // saniyede harf
        RectTransform bar;
        Text body, more;
        List<Button> answers;
        IReadOnlyList<string> lines;
        Func<Vector3> face;
        Action<int> choose;
        AudioSource voice;
        int line, heard;
        float shown, age;
        bool full;
        static AudioClip blip;

        internal bool Asking => full && line == lines.Count - 1;
        internal void Pick(int answer) => choose(answer);

        internal void Begin(RectTransform frame, Text text, Text next, List<Button> buttons, IReadOnlyList<string> says, Func<Vector3> speaker, string who, Action<int> pick)
        {
            (bar, body, more, answers, lines, face, choose) = (frame, text, next, buttons, says, speaker, pick);
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            int seed = 0;
            foreach (char c in who) seed = seed * 31 + c;
            voice.pitch = .84f + Mathf.Abs(seed % 9) * .04f;
            bar.anchoredPosition = new Vector2(0, -230);
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(age / .24f);
            bar.anchoredPosition = new Vector2(0, Mathf.Lerp(-230, 26, 1 - (1 - k) * (1 - k)));
            Turn();
            if (!full && k >= 1)
            {
                shown += Time.unscaledDeltaTime * Pace;
                int n = Mathf.Min(lines[line].Length, (int)shown);
                if (n != body.text.Length) body.text = lines[line].Substring(0, n);
                if (n / 3 > heard) { heard = n / 3; if (n > 0 && char.IsLetter(lines[line][n - 1])) voice.PlayOneShot(Blip(), .10f * Bootstrap.Current.settings.sfxVolume); }
                if (n == lines[line].Length) Full();
            }
            more.gameObject.SetActive(full && !Asking && Time.unscaledTime % 1 < .7f);
            var keys = Keyboard.current;
            if (keys == null || age < .3f) return;
            if (Asking)
            {
                for (int i = 0; i < answers.Count && i < 4; i++) if (keys[Key.Digit1 + i].wasPressedThisFrame) { choose(i); return; }
                if (answers.Count == 1 && (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame)) choose(0);
            }
            else if (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) Next();
        }

        void Full()
        {
            full = true;
            body.text = lines[line];
            if (line == lines.Count - 1) foreach (var b in answers) b.gameObject.SetActive(true);
        }

        internal void Next()
        {
            if (!full) { Full(); return; }
            if (line == lines.Count - 1) return;
            line++;
            shown = heard = 0;
            full = false;
            body.text = "";
        }

        /// <summary>Esc: yazıyı tamamlar, satırı geçer; tek cevap varsa onu verir. Seçim gereken yerde kendiliğinden seçmez.</summary>
        internal void Skip()
        {
            if (Asking) { if (answers.Count == 1) choose(0); }
            else Next();
        }

        /// <summary>Denemeler için: bütün satırları geçip cevapları açar.</summary>
        internal void Rush() { while (!Asking) { Full(); Next(); if (!Asking && line == lines.Count - 1) Full(); } bar.anchoredPosition = new Vector2(0, 26); age = 1; }

        // Yüz, kutunun üstünde kalacak şekilde ortalanır.
        void Turn()
        {
            if (face == null || age > 1.1f || !HouseMode.Walker) return;
            var eye = HouseMode.Eye.transform;
            var want = Quaternion.LookRotation(face() - Vector3.up * .22f - eye.position).eulerAngles;
            var now = eye.rotation.eulerAngles;
            float part = 1 - Mathf.Exp(-9 * Time.unscaledDeltaTime);
            HouseMode.Walker.Turn(Mathf.DeltaAngle(now.y, want.y) * part, -Mathf.DeltaAngle(now.x, want.x) * part);
        }

        // Konuşma sesi yerine geçen kısa, yumuşak tık.
        static AudioClip Blip()
        {
            if (blip) return blip;
            const int rate = 22050;
            var data = new float[rate / 18];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate, u = i / (float)data.Length;
                data[i] = (.6f * Mathf.Sin(2 * Mathf.PI * 210 * t) + .25f * Mathf.Sin(2 * Mathf.PI * 420 * t) + .1f * Mathf.Sin(2 * Mathf.PI * 1050 * t)) * Mathf.Sin(Mathf.PI * u) * (1 - u * .6f);
            }
            blip = AudioClip.Create("Konuşma", data.Length, 1, rate, false);
            blip.SetData(data, 0);
            return blip;
        }
    }
}
