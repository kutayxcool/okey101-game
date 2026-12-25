using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    // Tuşlu telefon: yeşil ekran, rehber, mesajlar, banka ve yılan oyunu. Tuşlara fareyle ya da klavyeden basılır.
    internal sealed partial class Phone
    {
        const float KeySide = 1290, LcdW = 243 * KeySide / 1000, LcdH = 190 * KeySide / 1000;
        static readonly Color lcdInk = ScreenKit.Hex("1B2A12"), lcdBack = ScreenKit.Hex("D9F7A8");
        static Font lcdFont;
        RectTransform lcd;
        readonly List<(string label, Action pick)> rows = new();
        string lcdHead, lcdBody;
        int sel;
        Snake snake;
        bool ringing;

        void Buttons()
        {
            W = LcdW;
            H = LcdH;
            Vector2 At(float px, float py) => new((px - 500) * KeySide / 1000, (500 - py) * KeySide / 1000);
            ScreenKit.Pic(rig, "t_tuslu", 0, 0, KeySide, KeySide);
            var c = At(498.5f, 298);
            screen = ScreenKit.Node(rig, c.x, c.y, W, H, "Yeşil ekran");
            screen.gameObject.AddComponent<RectMask2D>();
            screen.gameObject.AddComponent<Image>().color = lcdBack;
            void Key(float px, float py, float w, float h, Action press)
            {
                var at = At(px, py);
                var hit = ScreenKit.Node(rig, at.x, at.y, w * KeySide / 1000, h * KeySide / 1000, "Tuş").gameObject.AddComponent<Image>();
                hit.sprite = MenuVisuals.RoundedFill(16, 0);
                hit.type = Image.Type.Sliced;
                hit.color = new Color(1, 1, 1, .004f);
                var tap = Tap.On(hit, press, null);
                tap.Hover = 1;
                tap.Sound = "tuszil";
                hit.gameObject.AddComponent<KeyGlow>().Face = hit;
            }
            Key(396, 469, 66, 38, Ok);
            Key(500, 469, 116, 44, Ok);
            Key(604, 469, 66, 38, Back);
            for (int i = 0; i < 12; i++)
            {
                int k = i;
                Key(396 + i % 3 * 104, 538.5f + i / 3 * 75, 86, 52, () => Pad(k));
            }
            Hand("t_el0", KeySide);
            bar = null;
        }

        // Tuş takımı: 2 yukarı, 8 aşağı, 4 sola, 6 sağa, 5 seç.
        void Pad(int k)
        {
            switch (k)
            {
                case 1: Step(0, 1); break;
                case 7: Step(0, -1); break;
                case 3: Step(-1, 0); break;
                case 5: Step(1, 0); break;
                case 4: Ok(); break;
            }
        }

        void Step(int x, int y)
        {
            if (snake) { snake.Turn(x, y); return; }
            if (rows.Count == 0 || y == 0 && x == 0) return;
            sel = (sel - (y != 0 ? y : -x) + rows.Count) % rows.Count;
            Paint();
        }

        void Ok()
        {
            if (snake) { if (snake.Over) Snaking(); return; }
            if (rows.Count > 0 && sel < rows.Count) rows[sel].pick();
        }

        void ButtonKeys()
        {
            if (Model.Smart || !page) return;
            var k = Keyboard.current;
            if (k == null) return;
            bool Hit(params UnityEngine.InputSystem.Controls.KeyControl[] keys) { foreach (var x in keys) if (x.wasPressedThisFrame) { ScreenSound.Play("tus", .5f); return true; } return false; }
            if (Hit(k.upArrowKey, k.wKey, k.digit2Key, k.numpad8Key)) Step(0, 1);
            else if (Hit(k.downArrowKey, k.sKey, k.digit8Key, k.numpad2Key)) Step(0, -1);
            else if (Hit(k.leftArrowKey, k.aKey, k.digit4Key, k.numpad4Key)) Step(-1, 0);
            else if (Hit(k.rightArrowKey, k.dKey, k.digit6Key, k.numpad6Key)) Step(1, 0);
            else if (Hit(k.enterKey, k.numpadEnterKey, k.digit5Key, k.numpad5Key, k.eKey)) Ok();
            else if (Hit(k.backspaceKey)) Back();
            float wheel = Mouse.current?.scroll.ReadValue().y ?? 0;
            if (wheel != 0 && !snake) Step(0, wheel > 0 ? 1 : -1);
        }

        // ---------- Yeşil ekran ----------

        static Text Ink(Transform p, string text, float x, float y, float w, float h, int size, TextAnchor align = TextAnchor.MiddleLeft, bool bright = false)
        {
            if (!lcdFont) lcdFont = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Courier New" }, 24);
            var t = ScreenKit.Txt(p, text, x, y, w, h, size, bright ? lcdBack : lcdInk, align);
            t.font = lcdFont;
            t.fontStyle = FontStyle.Bold;
            return t;
        }

        void Lcd(Action back, string head, string body = null)
        {
            if (page) { page.gameObject.SetActive(false); Destroy(page.gameObject); }
            snake = null;
            tick = null;
            ringing = false;
            goBack = back;
            page = ScreenKit.Node(screen, 0, 0, W, H, "Yeşil sayfa");
            lcd = page;
            lcdHead = head;
            lcdBody = body;
            rows.Clear();
            sel = 0;
        }

        void Paint()
        {
            ScreenKit.Wipe(lcd);
            float y = H / 2 - 4;
            if (lcdHead != null)
            {
                ScreenKit.Plate(lcd, 0, y - 13, W - 6, 27, lcdInk, 0);
                Ink(lcd, lcdHead, 0, y - 13, W - 18, 26, 20, TextAnchor.MiddleCenter, true);
                y -= 31;
            }
            const float line = 27;
            if (lcdBody != null)
            {
                float room = rows.Count == 0 ? y + H / 2 - 8 : Mathf.Min(24 + 23 * Mathf.Ceil(lcdBody.Length / 26f), y + H / 2 - 8 - line * Mathf.Min(rows.Count, 3));
                Ink(lcd, lcdBody, 0, y - room / 2, W - 16, room, 19, TextAnchor.UpperLeft);
                y -= room;
            }
            int fit = Mathf.Max(1, Mathf.FloorToInt((y + H / 2 - 4) / line)), from = Mathf.Clamp(sel - fit + 1, 0, Mathf.Max(0, rows.Count - fit));
            if (sel < from) from = sel;
            for (int i = from; i < rows.Count && i < from + fit; i++)
            {
                int n = i;
                float ry = y - (i - from + .5f) * line;
                var strip = ScreenKit.Plate(lcd, 0, ry, W - 8, line - 2, i == sel ? lcdInk : new Color(0, 0, 0, .002f), 0);
                strip.raycastTarget = true;
                var tap = Tap.On(strip, () => { sel = n; Ok(); }, null);
                tap.Hover = 1;
                tap.Sound = "tus";
                Ink(lcd, rows[i].label, 0, ry, W - 24, line, 19, bright: i == sel);
            }
            if (rows.Count > fit)
            {
                // Kaydırma çubuğu
                float track = fit * line - 6, k = track * fit / rows.Count;
                ScreenKit.Plate(lcd, W / 2 - 4, y - 3 - k / 2 - (track - k) * from / (rows.Count - fit), 4, k, lcdInk, 0);
            }
        }

        void Row(string label, Action pick) => rows.Add((label, pick));

        void Idle()
        {
            Lcd(null, null);
            Ink(lcd, "Mahalle Hat", 0, H / 2 - 20, W - 20, 28, 20, TextAnchor.MiddleCenter);
            // Çekim gücü ve pil
            for (int i = 0; i < 4; i++) ScreenKit.Plate(lcd, -W / 2 + 14 + i * 8, H / 2 - 26 + (6 + i * 4) / 2f, 5, 6 + i * 4, lcdInk, 0);
            for (int i = 0; i < 4; i++) ScreenKit.Plate(lcd, W / 2 - 14 - i * 8, H / 2 - 19, 5, 14, Battery > i * 25 ? lcdInk : new Color(lcdInk.r, lcdInk.g, lcdInk.b, .2f), 0);
            var big = Ink(lcd, S.Clock, 0, 26, W - 20, 80, 66, TextAnchor.MiddleCenter);
            Ink(lcd, DayLine, 0, -26, W - 20, 28, 20, TextAnchor.MiddleCenter);
            Ink(lcd, S.Unread > 0 ? $"{S.Unread} yeni mesaj" : $"Hesap {ScreenKit.Cash(S.Money)}", 0, -58, W - 20, 28, 20, TextAnchor.MiddleCenter);
            Ink(lcd, "Menü", 0, -H / 2 + 18, W - 24, 28, 21, TextAnchor.MiddleCenter);
            Row("Menü", S.Unread > 0 ? Mail : Menu);
            // Ekranın her yeri menüyü açar.
            var all = ScreenKit.Plate(lcd, 0, 0, W, H, new Color(0, 0, 0, .002f), 0);
            all.raycastTarget = true;
            var tap = Tap.On(all, Ok, null);
            tap.Hover = 1;
            tap.Sound = "tus";
            tick = () => { if (big) big.text = S.Clock; };
        }

        void Menu()
        {
            Lcd(Idle, "MENÜ");
            Row("Rehber", Numbers);
            Row(S.Unread > 0 ? $"Mesajlar ({S.Unread})" : "Mesajlar", Mail);
            Row("Banka", () => Dial("Banka", PhoneTalk.Bank));
            Row("Yemek söyle", () => Dial("Kapıda", PhoneTalk.Courier));
            Row("Taksi çağır", () => Dial("Taksi", PhoneTalk.Taxi));
            Row("Yılan oyunu", Snaking);
            Row("Akıllı telefon al", () => Dial("Telefoncu", PhoneTalk.Contacts().Find(c => c.Name == "Telefoncu").Call));
            Paint();
        }

        void Numbers()
        {
            Lcd(Menu, "REHBER");
            foreach (var who in PhoneTalk.Contacts()) { var it = who; Row(it.Name, () => Dial(it.Name, it.Call)); }
            Paint();
        }

        void Mail()
        {
            Lcd(Menu, "MESAJLAR", S.Phone.messages.Count == 0 ? "Mesajın yok." : null);
            foreach (var m in S.Phone.messages)
            {
                var it = m;
                Row((it.read ? " " : "*") + it.from, () =>
                {
                    it.read = true;
                    Lcd(Mail, it.from, $"{When(it.day, it.minute)}\n{it.text}");
                    Row("Geri", Mail);
                    Paint();
                });
            }
            Paint();
        }

        void Dial(string name, Func<PhoneTalk> call)
        {
            Lcd(Menu, name, "Aranıyor...");
            Paint();
            ringing = true;
            var mine = page;
            StartCoroutine(Ring());
            IEnumerator Ring()
            {
                for (int i = 0; i < 2 && ringing && page == mine; i++) { ScreenSound.Play("cal", .7f); yield return new WaitForSecondsRealtime(.95f); }
                if (page == mine && ringing) Speak(name, call());
            }
        }

        void Speak(string name, PhoneTalk t)
        {
            if (!IsOpen) return;
            if (t == null) { Idle(); return; }
            Lcd(Menu, name, t.Text);
            foreach (var (label, pick) in t.Answers) { var go = pick; Row(label, () => Speak(name, go())); }
            Paint();
        }

        // ---------- Yılan ----------

        void Snaking()
        {
            Lcd(Menu, null);
            snake = lcd.gameObject.AddComponent<Snake>();
            snake.Begin(W, H, lcdInk, S.Phone.snakeBest, best => { S.Phone.snakeBest = best; CareerMode.Save(); });
        }

        /// <summary>Yeşil ekranın yılanı: 22×14 kare, yedikçe uzar ve hızlanır.</summary>
        sealed class Snake : MonoBehaviour
        {
            const int Columns = 22, Rows = 14;
            readonly List<Vector2Int> body = new();
            Vector2Int way = Vector2Int.right, next = Vector2Int.right, food;
            QuadSheet sheet;
            Text score;
            float cell, wait;
            int best, eaten;
            Color32 ink;
            Action<int> record;
            internal bool Over { get; private set; }

            internal void Begin(float w, float h, Color tint, int top, Action<int> save)
            {
                best = top;
                record = save;
                ink = tint;
                cell = Mathf.Floor(Mathf.Min((w - 8) / Columns, (h - 38) / Rows));
                float fw = cell * Columns, fh = cell * Rows;
                score = Ink(transform, "", 0, h / 2 - 15, w - 20, 26, 19);
                var field = ScreenKit.Node(transform, 0, -h / 2 + fh / 2 + 5, fw, fh, "Alan");
                foreach (int k in new[] { -1, 1 })
                {
                    ScreenKit.Plate(field, 0, k * (fh / 2 + 1), fw + 4, 2, tint, 0);
                    ScreenKit.Plate(field, k * (fw / 2 + 1), 0, 2, fh + 4, tint, 0);
                }
                sheet = QuadSheet.On(field, null);
                for (int i = 0; i < 4; i++) body.Add(new Vector2Int(8 - i, Rows / 2));
                Feed();
                Draw();
            }

            internal void Turn(int x, int y)
            {
                var to = new Vector2Int(x, y);
                if (to + way != Vector2Int.zero) next = to;
            }

            void Feed()
            {
                do food = new Vector2Int(UnityEngine.Random.Range(0, Columns), UnityEngine.Random.Range(0, Rows)); while (body.Contains(food));
            }

            void Update()
            {
                if (Over || (wait += Time.unscaledDeltaTime) < Mathf.Max(.075f, .17f - eaten * .003f)) return;
                wait = 0;
                way = next;
                var head = body[0] + way;
                // Kenardan çıkan karşıdan girer; yalnızca kendini ısırınca biter.
                head = new Vector2Int((head.x + Columns) % Columns, (head.y + Rows) % Rows);
                if (body.IndexOf(head) is int at && at >= 0 && at < body.Count - 1)
                {
                    Over = true;
                    ScreenSound.Play("kaybet", .5f);
                    if (eaten > best) { best = eaten; record(best); }
                    score.text = $"Bitti: {eaten}  Rekor: {best}  OK: yeni";
                    return;
                }
                body.Insert(0, head);
                if (head == food)
                {
                    eaten++;
                    ScreenSound.Play("tus", .8f, 1.3f);
                    Feed();
                }
                else body.RemoveAt(body.Count - 1);
                Draw();
            }

            void Draw()
            {
                score.text = $"Puan {eaten}   Rekor {Mathf.Max(best, eaten)}";
                sheet.Begin();
                void Dot(Vector2Int c, float size) => sheet.Add((c.x - Columns / 2f + .5f) * cell, (c.y - Rows / 2f + .5f) * cell, size, size, new Vector4(0, 0, 1, 1), ink);
                foreach (var c in body) Dot(c, cell - 2);
                Dot(food, cell * .62f);
                sheet.End();
            }
        }
    }

    /// <summary>Basılan tuş bir an aydınlanır.</summary>
    internal sealed class KeyGlow : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler
    {
        internal Image Face;
        float glow;
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) => glow = .38f;
        void Update()
        {
            if (glow <= 0) return;
            glow = Mathf.Max(.004f, glow - Time.unscaledDeltaTime * 2);
            Face.color = new Color(.7f, .95f, 1, glow);
            if (glow <= .004f) glow = 0;
        }
    }
}
