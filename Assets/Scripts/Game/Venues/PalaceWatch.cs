using System;
using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Okey.Game
{
    // Güvenlik kameraları: masaların tepesindeki gözler arasında gezilir, yenine kart saklayan bulunup suçlanır.
    internal sealed class PalaceWatch : MonoBehaviour
    {
        internal readonly struct View
        {
            public readonly string Name;
            public readonly Vector3 At, To;                  // sarayın yerelinde
            public readonly float Lens;
            public readonly DecorItem Table;
            public View(string name, Vector3 at, Vector3 to, float lens, DecorItem table = null) { Name = name; At = at; To = to; Lens = lens; Table = table; }
        }

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        const float W = 1408, H = 792;

        Palace palace;
        CareerRunner runner;
        Action closed;
        RectTransform canvas, screen, mark, ask, rows;
        RawImage picture, noise, lines;
        Text title, clock, say, hint;
        Image dot;
        Camera eye;
        RenderTexture film;
        List<View> views;
        int now;
        float static_, sayUntil;
        DecorItem pickTable;
        int pickSeat = -1;
        Vector3 pickHead;
        Venue V => palace.V;
        CareerState S => CareerMode.State;

        internal int Now => now;
        internal IReadOnlyList<View> All => views;

        /// <summary>Kameraların gördükleri: önce krupiyeli masalar, sonra salon, vezne, kapı.</summary>
        internal static List<View> Views(Palace p)
        {
            var list = new List<View>();
            var done = new HashSet<DecorItem>();
            foreach (var (table, _) in p.V.HouseSeats())
            {
                if (!done.Add(table)) continue;
                foreach (var b in p.Bodies)
                {
                    if (b.Item != table) continue;
                    var turn = b.transform.localRotation;
                    var at = b.transform.localPosition;
                    list.Add(new View($"{DecorShop.Items[table.id].Name}  {done.Count}", at + turn * P(.45f, 2.75f, 2.05f), at + turn * P(0, .86f, -.52f), 50, table));
                }
            }
            list.Add(new View("Ana salon", P(0, 4.25f, -4.3f), P(0, .3f, -16), 74));
            list.Add(new View("Vezne", P(9.6f, 3.6f, -9.6f), P(14.0f, .9f, -4.6f), 50));
            list.Add(new View("Giriş", P(2.6f, 3.9f, -5.4f), P(-.3f, .7f, -.4f), 62));
            if (p.Gallery) list.Add(new View("Asma kat", P(-16.4f, Palace.Up + 2.9f, -3.2f), P(-13.3f, Palace.Up + .5f, -15), 64));
            if (p.Vip) list.Add(new View("VIP salon", P(-18.6f, 3.35f, DecorPlan.VipFront - .7f), P(-23.6f, .5f, -15.8f), 74));
            return list;
        }

        internal static Camera Lens(Transform parent, RenderTexture film)
        {
            var c = new GameObject("Güvenlik kamerası").AddComponent<Camera>();
            c.transform.SetParent(parent, false);
            c.targetTexture = film;
            c.nearClipPlane = .12f;
            c.farClipPlane = 60;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(.02f, .03f, .05f);
            c.enabled = false;
            var data = c.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            return c;
        }

        internal static void Aim(Camera c, View v)
        {
            c.transform.localPosition = v.At;
            c.transform.localRotation = Quaternion.LookRotation(v.To - v.At);
            c.fieldOfView = v.Lens;
        }

        internal static PalaceWatch Open(Palace palace, CareerRunner runner, Action closed)
        {
            var root = BigScreen.Canvas("Güvenlik kameraları", 245);
            var w = root.gameObject.AddComponent<PalaceWatch>();
            w.palace = palace;
            w.runner = runner;
            w.closed = closed;
            w.canvas = root;
            w.Build();
            ScreenSound.Play("ac");
            return w;
        }

        void Build()
        {
            var dark = canvas.gameObject.AddComponent<Image>();
            dark.color = new Color(.012f, .016f, .024f, 1);
            views = Views(palace);
            film = new RenderTexture((int)W, (int)H, 24) { antiAliasing = 4, name = "Güvenlik kaydı" };
            eye = Lens(palace.Live, film);
            eye.enabled = true;
            palace.Life.Watching = eye.transform;

            var frame = ScreenKit.Plate(canvas, -206, 34, W + 28, H + 28, ScreenKit.Hex("0A0D13"), 18);
            ScreenKit.Rim(frame.transform, new Color(.5f, .62f, .78f, .28f), 18, 2);
            screen = ScreenKit.Node(frame.transform, 0, 0, W, H, "Görüntü");
            screen.gameObject.AddComponent<RectMask2D>();
            RawImage Sheet(string name, Texture t, Color c)
            {
                var r = ScreenKit.Node(screen, 0, 0, W, H, name);
                var i = r.gameObject.AddComponent<RawImage>();
                i.texture = t;
                i.color = c;
                i.raycastTarget = false;
                return i;
            }
            picture = Sheet("Film", film, new Color(.86f, .97f, .95f));
            lines = Sheet("Satırlar", Scan(), new Color(0, 0, 0, .20f));
            lines.uvRect = new Rect(0, 0, 1, H / 4);
            noise = Sheet("Karlanma", Snow(), Color.white);
            mark = ScreenKit.Node(screen, 0, 0, 110, 130, "Nişan");
            foreach (var (x, y, w, h) in new[] { (-1f, 1f, 1f, 0f), (-1f, 1f, 0f, 1f), (1f, 1f, 1f, 0f), (1f, 1f, 0f, 1f), (-1f, -1f, 1f, 0f), (-1f, -1f, 0f, 1f), (1f, -1f, 1f, 0f), (1f, -1f, 0f, 1f) })
                ScreenKit.Plate(mark, x * 53 - x * w * 13, y * 63 - y * h * 13, w > 0 ? 30 : 4, h > 0 ? 30 : 4, ScreenKit.Hex("FFD24A"), 1);
            mark.gameObject.SetActive(false);

            var bar = ScreenKit.Plate(screen, -W / 2 + 214, H / 2 - 38, 392, 46, new Color(0, 0, 0, .55f), 10);
            dot = ScreenKit.Plate(bar.transform, -174, 0, 15, 15, ScreenKit.Hex("FF4438"), 7);
            title = ScreenKit.Txt(bar.transform, "", 16, 0, 340, 40, 24, Color.white, TextAnchor.MiddleLeft, true);
            var time = ScreenKit.Plate(screen, W / 2 - 128, H / 2 - 38, 220, 46, new Color(0, 0, 0, .55f), 10);
            clock = ScreenKit.Txt(time.transform, "", 0, 0, 210, 40, 24, ScreenKit.Hex("BFE8D8"), TextAnchor.MiddleCenter, true);

            // Sağda kamera listesi.
            var side = ScreenKit.Plate(canvas, 740, 34, 380, H + 28, ScreenKit.Hex("121722"), 18);
            side.raycastTarget = true;
            ScreenKit.Rim(side.transform, new Color(.5f, .62f, .78f, .22f), 18, 1.5f);
            ScreenKit.Txt(side.transform, "Kameralar", 0, H / 2 - 26, 330, 40, 27, Color.white, TextAnchor.MiddleLeft, true);
            rows = ScreenKit.List(side.transform, 0, -28, 352, H - 62, views.Count * 58 + 8).content;
            hint = ScreenKit.Txt(canvas, "", -206, -424, W, 34, 22, ScreenKit.Hex("A9B7C9"));
            hint.text = "<color=#FFD24A><b>A  D</b></color> kamera değiştir      <color=#FFD24A><b>Sol tık</b></color> şüpheliyi işaretle      <color=#FFD24A><b>Esc</b></color> kalk";
            var line = ScreenKit.Plate(screen, 0, -H / 2 + 44, 1180, 52, new Color(.05f, .06f, .09f, .92f), 14);
            say = ScreenKit.Txt(line.transform, "", 0, 0, 1150, 46, 23, Color.white, heavy: true);
            line.gameObject.SetActive(false);
            int start = 0;
            if (V.CheatNoticed && V.CheatTable is { } hot) start = Mathf.Max(0, views.FindIndex(v => v.Table == hot));
            Go(start);
            if (V.CheatNoticed) Say("Kameraman bu masada bir gariplik sezdi. Ellerine bak.");
        }

        static Texture2D scan, snow;
        static Texture2D Scan()
        {
            if (scan) return scan;
            scan = new Texture2D(1, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            scan.SetPixel(0, 0, Color.white);
            scan.SetPixel(0, 1, Color.clear);
            scan.Apply();
            return scan;
        }
        static Texture2D Snow()
        {
            if (snow) return snow;
            const int N = 256;
            snow = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            var r = new System.Random(3);
            var p = new Color32[N * N];
            for (int i = 0; i < p.Length; i++) { byte g = (byte)(30 + r.Next(170)); p[i] = new Color32(g, g, (byte)Mathf.Min(255, g + 14), 255); }
            snow.SetPixels32(p);
            snow.Apply();
            return snow;
        }

        void List()
        {
            ScreenKit.Wipe(rows);
            for (int i = 0; i < views.Count; i++)
            {
                int to = i;
                bool hot = V.CheatNoticed && views[i].Table != null && views[i].Table == V.CheatTable;
                var b = ScreenKit.Btn(rows, 0, rows.rect.height / 2 - 34 - i * 58, 336, 50, "", i == now ? ScreenKit.Hex("2C5A7A") : hot ? ScreenKit.Hex("6A2A20") : ScreenKit.Hex("1E2635"), () => Go(to), 21, 12);
                b.Sound = "tik";
                ScreenKit.Txt(b.transform, views[i].Name, -16, 0, 280, 44, 21, Color.white, TextAnchor.MiddleLeft, i == now);
                if (hot) ScreenKit.Txt(b.transform, "!", 144, 0, 30, 44, 28, ScreenKit.Hex("FFD24A"), heavy: true);
            }
        }

        internal void Go(int to)
        {
            now = (to + views.Count) % views.Count;
            Aim(eye, views[now]);
            palace.Life.Jump();
            static_ = .34f;
            mark.gameObject.SetActive(false);
            title.text = $"KAM {now + 1:00}   {views[now].Name}";
            CloseAsk();
            List();
        }

        internal void Say(string text)
        {
            if (string.IsNullOrEmpty(text) || !say) return;
            say.text = text;
            sayUntil = Time.unscaledTime + 5;
        }

        void Update()
        {
            if (!palace || !palace.isActiveAndEnabled) { Close(); return; }
            float t = Time.unscaledTime;
            static_ = Mathf.MoveTowards(static_, 0, Time.unscaledDeltaTime);
            noise.uvRect = new Rect(UnityEngine.Random.value, UnityEngine.Random.value, 5.5f, 3.1f);
            noise.color = new Color(1, 1, 1, static_ > 0 ? Mathf.Clamp01(static_ * 6) : .035f);
            lines.uvRect = new Rect(0, t * 2 % 1, 1, H / 4);
            dot.enabled = t % 1.2f < .75f;
            clock.text = $"{S.DayName}  {S.Clock}";
            var line = say.transform.parent.gameObject;
            if (line.activeSelf != t < sayUntil) line.SetActive(t < sayUntil);
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (keys == null || mouse == null || Scripted) return;
            if (keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame) { Go(now - 1); return; }
            if (keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame) { Go(now + 1); return; }
            if (ask) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(screen, mouse.position.ReadValue(), null, out var at);
            bool inside = Mathf.Abs(at.x) < W / 2 && Mathf.Abs(at.y) < H / 2 && static_ <= 0;
            bool found = Hover(inside ? new Vector2(at.x / W + .5f, at.y / H + .5f) : null);
            if (found && mouse.leftButton.wasPressedThisFrame) Ask();
        }

        internal bool Scripted;
        /// <summary>Görüntüde bakılan noktadaki (0–1) masa misafirini işaretler.</summary>
        internal bool Hover(Vector2? at)
        {
            pickTable = null;
            bool found = at is { } p && palace.Life.Pointed(eye.ViewportPointToRay(p), out pickTable, out pickSeat, out pickHead);
            mark.gameObject.SetActive(found);
            if (!found) return false;
            var v = eye.WorldToViewportPoint(pickHead + Vector3.down * .16f);
            mark.anchoredPosition = new Vector2((v.x - .5f) * W, (v.y - .5f) * H);
            float size = Mathf.Clamp(3.4f / Mathf.Max(1, v.z), .45f, 1.5f);
            mark.localScale = Vector3.one * size;
            return true;
        }

        internal Vector2 Where(Vector3 world) { var v = eye.WorldToViewportPoint(world); return new Vector2(v.x, v.y); }

        internal void Ask()
        {
            if (pickTable == null) return;
            CloseAsk();
            var (table, seat) = (pickTable, pickSeat);
            var side = mark.anchoredPosition;
            var card = ScreenKit.Plate(screen, Mathf.Clamp(side.x + (side.x > 0 ? -290 : 290), -W / 2 + 230, W / 2 - 230), Mathf.Clamp(side.y, -H / 2 + 190, H / 2 - 190), 430, 216, ScreenKit.Hex("161B26F5"), 18);
            card.raycastTarget = true;
            ScreenKit.Rim(card.transform, ScreenKit.Hex("FFD24A88"), 18, 2);
            ask = card.rectTransform;
            ScreenKit.Txt(ask, "Bu misafir hile mi yapıyor?", 0, 72, 400, 36, 25, Color.white, heavy: true);
            ScreenKit.Txt(ask, "Haklıysan parası kasaya döner.\nMasumsa kalkıp gider, namın zedelenir.", 0, 20, 400, 62, 20, ScreenKit.Hex("BCC7D6"));
            ScreenKit.Btn(ask, -100, -62, 180, 54, "Suçla", ScreenKit.Hex("A8322A"), () => Accuse(table, seat), 23, 14);
            ScreenKit.Btn(ask, 100, -62, 180, 54, "Vazgeç", ScreenKit.Hex("33405A"), CloseAsk, 23, 14).Sound = "kapat";
        }

        internal bool Accuse(DecorItem table, int seat)
        {
            CloseAsk();
            bool right = V.Accuse(table, seat, out var text);
            palace.Life.Throw(table, seat);
            ScreenSound.Play(right ? "kazan1" : "hata", .8f);
            runner.MoneyChanged();
            Say(text);
            List();
            return right;
        }

        void CloseAsk()
        {
            if (ask) Destroy(ask.gameObject);
            ask = null;
        }

        internal void Close()
        {
            if (!this || closed == null) return;
            if (ask) { CloseAsk(); return; }
            var done = closed;
            closed = null;
            if (palace && palace.Life) { palace.Life.Watching = null; palace.Life.Jump(); }
            if (eye) Destroy(eye.gameObject);
            Destroy(gameObject);
            ScreenSound.Play("kapat", .6f);
            done();
        }

        void OnDestroy()
        {
            if (eye) Destroy(eye.gameObject);
            if (film) { film.Release(); Destroy(film); }
        }
    }
}
