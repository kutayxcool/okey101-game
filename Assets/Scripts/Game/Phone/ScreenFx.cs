using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>
    /// Oyunun havası: arka planın önünde süzülen parçacıklar, fareyle hafifçe kayan ve nefes alan resim, fırtınada şimşek.
    /// Kendi tuvalinde çizilir; her karede yenilense de oyunun geri kalanını yeniden kurdurmaz.
    /// </summary>
    internal sealed class ScreenAir : MonoBehaviour
    {
        // Bir katman: kaç parça, hangi kare (parca dokusu), boy, hız, salınım, saydamlık, dönme, renkler, ışık mı düz mü.
        sealed class Layer
        {
            public int Count, Cell; public float S0, S1, X0, X1, Y0, Y1, Sway, Alpha, Spin, Blink; public Color[] Tones; public bool Light = true;
            public Layer(int count, int cell, (float, float) size, (float, float) x, (float, float) y, float sway, float alpha, float spin, float blink, bool light, params string[] tones)
            {
                (Count, Cell, Sway, Alpha, Spin, Blink, Light) = (count, cell, sway, alpha, spin, blink, light);
                ((S0, S1), (X0, X1), (Y0, Y1)) = (size, x, y);
                Tones = Array.ConvertAll(tones, t => ScreenKit.Hex(t));
            }
        }
        struct Mote { public Vector2 At, Speed; public float Size, Phase, Turn; public int Layer, Tone; }

        static readonly Layer[] sugar = { new(26, 1, (18, 54), (-8, 8), (10, 34), 14, .75f, .4f, 1.6f, true, "FFFFFF", "FFD0F0", "FFF0B0"), new(12, 0, (60, 190), (-10, 10), (6, 22), 24, .22f, 0, .5f, true, "FF9AE0", "B48AFF", "8AE0FF") };
        static readonly Layer[] jelly = { new(22, 2, (16, 70), (-8, 8), (24, 70), 22, .40f, 0, .4f, true, "C89AFF", "FF8AD8", "8AC8FF"), new(14, 1, (16, 44), (-6, 6), (8, 26), 10, .7f, .4f, 1.8f, true, "FFFFFF") };
        static readonly Layer[] storm = { new(26, 0, (14, 36), (-30, -8), (16, 60), 16, .5f, 0, 1.3f, true, "FFD873", "9AB8FF"), new(7, 4, (420, 760), (-46, -18), (-3, 3), 0, .13f, .03f, .2f, false, "8A9AE0", "5A6AB8") };
        static readonly Layer[] sand = { new(44, 0, (6, 18), (60, 190), (-16, 26), 22, .55f, 0, 1.4f, true, "FFD48A", "FFB85A"), new(6, 4, (380, 700), (40, 90), (-4, 4), 0, .10f, .03f, .2f, false, "E8B870", "C88A4A"), new(10, 1, (16, 42), (4, 14), (6, 20), 8, .8f, .3f, 1.6f, true, "FFF0C0") };
        static readonly Layer[] sea = { new(30, 2, (10, 44), (-6, 6), (50, 130), 26, .55f, 0, .3f, true, "BDEBFF", "8AD8FF", "FFFFFF"), new(9, 3, (240, 420), (-10, 10), (0, 0), 40, .16f, 0, .5f, true, "8AE0FF") };
        static readonly Layer[] leaves = { new(12, 5, (12, 24), (20, 74), (-60, -24), 40, .85f, 1.6f, 0, false, "6AC84A", "A8D85A", "F2B84A"), new(16, 0, (12, 34), (-6, 14), (6, 26), 14, .5f, 0, 1.2f, true, "FFF6C0") };
        static readonly Layer[] mine = { new(22, 1, (14, 46), (-4, 4), (4, 18), 8, .85f, .3f, 1.9f, true, "8AF0FF", "FFFFFF", "C8A0FF"), new(6, 4, (360, 680), (-16, 16), (-3, 5), 0, .10f, .03f, .2f, false, "8A94A8") };
        static readonly Layer[] gold = { new(34, 0, (8, 26), (-10, 10), (14, 54), 18, .75f, 0, 1.6f, true, "FFD45A", "FFF0A8", "FF9A3A"), new(14, 1, (18, 48), (-6, 6), (6, 24), 10, .85f, .4f, 1.7f, true, "FFE8A0") };
        static readonly Layer[] west = { new(8, 4, (300, 620), (90, 200), (-5, 7), 0, .14f, .06f, .2f, false, "D8A070", "B8804A"), new(34, 0, (6, 16), (120, 320), (-20, 20), 14, .45f, 0, 1.2f, true, "FFC88A") };
        static readonly Layer[] fire = { new(52, 0, (8, 26), (-22, 22), (90, 260), 30, .9f, 0, 1.5f, true, "FF7A2A", "FFB84A", "FF4A1E"), new(10, 0, (190, 380), (-10, 10), (20, 60), 20, .16f, 0, .7f, true, "FF5A1E") };
        static readonly Layer[] petals = { new(16, 5, (12, 24), (-34, -8), (-64, -26), 44, .85f, 1.4f, 0, false, "FFB0D0", "FFE0EC", "FF8AB8"), new(16, 1, (14, 40), (-5, 5), (5, 20), 10, .75f, .4f, 1.7f, true, "FFFFFF", "FFE0A0") };
        static readonly Layer[] fresh = { new(24, 0, (12, 38), (-10, 10), (18, 56), 20, .5f, 0, 1.2f, true, "D8FF9A", "FFF0A0", "9AF0FF"), new(12, 1, (16, 44), (-5, 5), (6, 22), 10, .8f, .4f, 1.7f, true, "FFFFFF") };
        static readonly Layer[] bokeh = { new(13, 0, (120, 340), (-14, 14), (-10, 10), 22, .15f, 0, .6f, true, "FFB86A", "FF6A9A", "8A9AFF"), new(18, 1, (12, 34), (-5, 5), (4, 18), 8, .7f, .3f, 1.8f, true, "FFFFFF", "FFE8A0") };
        static readonly Layer[] cove = { new(26, 0, (8, 22), (10, 50), (-8, 18), 18, .55f, 0, 1.4f, true, "FFD48A", "FFB85A"), new(6, 4, (380, 700), (-60, -20), (-3, 3), 0, .10f, .03f, .2f, false, "C8D8E8", "8AA0B8") };
        static readonly Layer[] snow = { new(54, 0, (8, 28), (-46, 6), (-110, -40), 26, .8f, 0, .5f, true, "FFFFFF", "D8ECFF"), new(6, 4, (420, 760), (-50, -18), (-3, 3), 0, .12f, .03f, .2f, false, "C8DCF0", "9AB4D0") };
        static readonly Layer[] stars = { new(42, 1, (10, 42), (-14, -4), (-2, 2), 0, .9f, .2f, 2.2f, true, "FFFFFF", "B8C8FF", "FFD8F8"), new(10, 0, (140, 360), (-10, 10), (-4, 4), 20, .16f, 0, .4f, true, "8A5AFF", "4A8AFF", "FF6AC8") };
        static readonly Layer[] lotus = { new(14, 5, (12, 24), (-34, -8), (-58, -24), 44, .8f, 1.4f, 0, false, "FFB0D0", "FFE0EC"), new(26, 0, (8, 26), (-10, 10), (14, 50), 18, .75f, 0, 1.6f, true, "FFD45A", "9AF0C0") };
        static readonly Layer[] night = { new(30, 1, (8, 26), (-3, 3), (-2, 2), 0, .8f, .2f, 2.4f, true, "FFFFFF", "BFD8FF"), new(16, 0, (12, 30), (-22, 22), (-6, 18), 34, .8f, 0, 1.9f, true, "FFE08A", "D8FF9A"), new(7, 4, (420, 760), (-40, -14), (-3, 3), 0, .13f, .03f, .2f, false, "6A7AC8", "4A5AA0") };
        static readonly Layer[] dream = { new(30, 1, (18, 58), (-10, 10), (-46, -14), 20, .85f, .5f, 1.7f, true, "FFFFFF", "FFD8F8", "C8E8FF", "FFF0A8"), new(12, 0, (80, 220), (-10, 10), (4, 20), 24, .20f, 0, .5f, true, "FF9AE0", "A88AFF", "8AE8FF") };
        static readonly Layer[] haunt = { new(26, 0, (10, 30), (-14, 14), (12, 46), 28, .65f, 0, 1.2f, true, "FF4A5A", "B46AFF", "FF8A6A"), new(8, 4, (420, 760), (-36, -12), (-3, 3), 0, .15f, .04f, .2f, false, "8A3A5A", "4A3A78") };
        static readonly Layer[] none = Array.Empty<Layer>();
        static readonly Layer[][] airs = { sugar, jelly, storm, sand, sea, leaves, mine, gold, west, fire, petals, fresh, none, mine, bokeh, none, fire, bokeh, bokeh, none, gold, bokeh, bokeh, bokeh,
            sea, cove, snow, west, stars, stars, lotus, bokeh, bokeh, none, leaves, snow, sand, fire, jelly, gold, fire, leaves, fire, jelly, west, bokeh,
            night, fire, leaves, sand, dream, west, west, haunt, storm, petals, gold, sand,
            leaves, mine, petals, gold, sugar, stars,
            west, sea, dream, gold, sand, gold, petals };

        Layer[] layers;
        Mote[] motes;
        QuadSheet light, plain;
        Bolts bolts;
        Image back, veil;
        float w, h, next, flash;
        Vector2 lean;
        bool sways;
        /// <summary>Hava hızlanır: dönüş, bedava dönüş, büyük kazanç.</summary>
        internal float Drive = 1;
        float drive = 1;

        internal static ScreenAir On(Transform parent, Image back, int game, float w, float h)
        {
            var root = ScreenKit.Node(parent, 0, 0, w, h, "Hava");
            var c = root.gameObject.AddComponent<Canvas>();
            c.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;
            var a = root.gameObject.AddComponent<ScreenAir>();
            (a.w, a.h, a.back) = (w, h, back);
            a.sways = game is not (12 or 15 or 19 or 32 or 33);
            a.layers = airs[game % airs.Length];
            var tex = ScreenKit.Tex("parca");
            a.plain = QuadSheet.On(root, tex);
            a.light = QuadSheet.On(root, tex, true);
            var list = new List<Mote>();
            for (int l = 0; l < a.layers.Length; l++)
                for (int i = 0; i < a.layers[l].Count; i++)
                {
                    var m = new Mote { Layer = l, At = new Vector2(UnityEngine.Random.Range(-w, w) * .55f, UnityEngine.Random.Range(-h, h) * .55f) };
                    a.Make(ref m);
                    list.Add(m);
                }
            a.motes = list.ToArray();
            if (game == 2)
            {
                a.veil = ScreenKit.Plate(root, 0, 0, w + 40, h + 40, new Color(.75f, .82f, 1, 0), 0);
                a.bolts = Bolts.On(root);
                a.next = Time.unscaledTime + 2.5f;
            }
            return a;
        }

        void Make(ref Mote m)
        {
            var l = layers[m.Layer];
            m.Size = Mathf.Lerp(l.S0, l.S1, Mathf.Pow(UnityEngine.Random.value, 1.6f));
            // Büyük görünen yakındır, hızlı geçer.
            float near = .6f + .8f * Mathf.InverseLerp(l.S0, l.S1, m.Size);
            m.Speed = new Vector2(UnityEngine.Random.Range(l.X0, l.X1), UnityEngine.Random.Range(l.Y0, l.Y1)) * near;
            m.Phase = UnityEngine.Random.value * 6.283f;
            m.Turn = UnityEngine.Random.value * 6.283f;
            m.Tone = UnityEngine.Random.Range(0, l.Tones.Length);
        }

        /// <summary>Şimşek çakar (fırtınalı oyunda).</summary>
        internal void Strike(float power = 1)
        {
            if (!bolts) return;
            float x = UnityEngine.Random.Range(-w, w) * .46f;
            bolts.Strike(new Vector2(x, h * .56f), new Vector2(x + UnityEngine.Random.Range(-170f, 170f), UnityEngine.Random.Range(-h, 0) * .3f), ScreenKit.Hex("BFD0FF"), .38f, 9 * power, 3);
            flash = .26f * power;
        }

        void Update()
        {
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime), now = Time.unscaledTime;
            drive = Mathf.Lerp(drive, Drive, 1 - Mathf.Exp(-dt * 3));
            if (sways && back)
            {
                var m = Mouse.current;
                var to = Vector2.zero;
                if (m != null && Application.isFocused)
                {
                    var p = m.position.ReadValue();
                    to = new Vector2(Mathf.Clamp(p.x / Screen.width * 2 - 1, -1, 1), Mathf.Clamp(p.y / Screen.height * 2 - 1, -1, 1));
                }
                lean = Vector2.Lerp(lean, to, 1 - Mathf.Exp(-dt * 3));
                back.rectTransform.anchoredPosition = lean * -11;
                back.rectTransform.localScale = Vector3.one * (1.022f + .012f * Mathf.Sin(now * .35f));
            }
            if (bolts)
            {
                if (now > next) { next = now + UnityEngine.Random.Range(3.5f, 9f) / drive; Strike(.7f); }
                flash = Mathf.Max(0, flash - dt * .7f);
                veil.color = new Color(.75f, .82f, 1, flash);
            }
            if (motes.Length == 0) return;
            light.Begin();
            plain.Begin();
            for (int i = 0; i < motes.Length; i++)
            {
                ref var m = ref motes[i];
                var l = layers[m.Layer];
                m.At += m.Speed * (dt * drive);
                m.Turn += l.Spin * dt;
                float edge = m.Size * .5f, hx = w * .5f + edge, hy = h * .5f + edge;
                if (m.At.x > hx) m.At.x -= 2 * hx; else if (m.At.x < -hx) m.At.x += 2 * hx;
                if (m.At.y > hy) m.At.y -= 2 * hy; else if (m.At.y < -hy) m.At.y += 2 * hy;
                float x = m.At.x + l.Sway * Mathf.Sin(now * .8f + m.Phase) + lean.x * m.Size * .12f, y = m.At.y + lean.y * m.Size * .12f;
                float a = l.Alpha * (l.Blink > 0 ? .35f + .65f * Mathf.Pow(.5f + .5f * Mathf.Sin(now * l.Blink + m.Phase * 3), 2) : 1);
                var c = l.Tones[m.Tone];
                c.a = a;
                bool paper = l.Cell == 5;
                (l.Light ? light : plain).Add(x, y, paper ? m.Size * (Mathf.Abs(Mathf.Cos(now * 1.7f + m.Phase)) * .8f + .2f) : m.Size * (l.Cell == 3 ? .5f : 1), m.Size, QuadSheet.Cell(l.Cell, 4, 4), c, l.Spin != 0 ? m.Turn : 0);
            }
            light.End();
            plain.End();
        }
    }

    /// <summary>Elektrik: iki nokta arasında titreyen, dallanan ışık.</summary>
    internal sealed class Bolts : MonoBehaviour
    {
        sealed class Bolt { public Vector2 A, B; public Color Tint; public float Age, Life, Thick, Jag; public int Twigs; public readonly List<List<Vector2>> Paths = new(); }
        readonly List<Bolt> all = new();
        QuadSheet sheet;

        internal static Bolts On(Transform parent)
        {
            var q = QuadSheet.On(parent, ScreenKit.Tex("parca"), true, "Şimşek");
            var b = q.gameObject.AddComponent<Bolts>();
            b.sheet = q;
            return b;
        }

        internal void Strike(Vector2 a, Vector2 b, Color tint, float life = .3f, float thick = 9, int twigs = 2) =>
            all.Add(new Bolt { A = a, B = b, Tint = tint, Life = life, Thick = thick, Twigs = twigs });

        static List<Vector2> Path(Vector2 a, Vector2 b)
        {
            var list = new List<Vector2> { a, b };
            float off = (b - a).magnitude * .16f;
            for (int d = 0; d < 5 && off > 4; d++, off *= .55f)
                for (int i = list.Count - 1; i > 0; i--)
                {
                    var way = list[i] - list[i - 1];
                    list.Insert(i, (list[i] + list[i - 1]) / 2 + new Vector2(-way.y, way.x).normalized * UnityEngine.Random.Range(-off, off));
                }
            return list;
        }

        void Update()
        {
            if (all.Count == 0) { sheet.Clear(); return; }
            float dt = Time.unscaledDeltaTime;
            sheet.Begin();
            for (int k = all.Count - 1; k >= 0; k--)
            {
                var b = all[k];
                b.Age += dt;
                if (b.Age > b.Life) { all.RemoveAt(k); continue; }
                if ((b.Jag -= dt) <= 0)
                {
                    b.Jag = .055f;
                    b.Paths.Clear();
                    var main = Path(b.A, b.B);
                    b.Paths.Add(main);
                    for (int i = 0; i < b.Twigs; i++)
                    {
                        var from = main[UnityEngine.Random.Range(main.Count / 5, main.Count * 4 / 5)];
                        b.Paths.Add(Path(from, from + (Vector2)(Quaternion.Euler(0, 0, UnityEngine.Random.Range(-60f, 60f)) * (b.B - b.A)) * UnityEngine.Random.Range(.15f, .35f)));
                    }
                }
                float fade = Mathf.Clamp01((b.Life - b.Age) / b.Life * 1.6f) * (.75f + .25f * UnityEngine.Random.value);
                for (int p = 0; p < b.Paths.Count; p++)
                {
                    float t = b.Thick * (p == 0 ? 1 : .5f);
                    var path = b.Paths[p];
                    for (int i = 1; i < path.Count; i++)
                    {
                        sheet.Beam(path[i - 1], path[i], t * 3.4f, new Color(b.Tint.r, b.Tint.g, b.Tint.b, .34f * fade));
                        sheet.Beam(path[i - 1], path[i], t, new Color(1, 1, 1, fade));
                    }
                }
                sheet.Add(b.B.x, b.B.y, b.Thick * 16, b.Thick * 16, QuadSheet.Cell(0, 4, 4), new Color(b.Tint.r, b.Tint.g, b.Tint.b, fade * .8f));
            }
            sheet.End();
        }
    }

    /// <summary>Çerçevedeki ampuller: beklerken ağır ağır, dönerken hızla koşar; kazançta hep birlikte yanıp söner.</summary>
    internal sealed class LightRing : MonoBehaviour
    {
        internal enum Beat { Idle, Spin, Hot, Win, Free }
        Vector2[] spots;
        QuadSheet plain, light;
        Color tone;
        float size;
        internal Beat Now;

        internal static LightRing On(Transform parent, float w, float h, float radius, Color tone, float gap = 46, float size = 12)
        {
            var root = ScreenKit.Node(parent, 0, 0, w, h, "Ampuller");
            var r = Bare(root, tone, size);
            // Yuvarlatılmış dikdörtgenin çevresi eşit aralıklarla dolaşılır.
            float sx = w - 2 * radius, sy = h - 2 * radius, arc = Mathf.PI / 2 * radius, all = 2 * (sx + sy) + 4 * arc;
            int n = Mathf.Max(8, Mathf.RoundToInt(all / gap / 2) * 2);
            r.spots = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float d = all * i / n;
                Vector2 at = default;
                for (int side = 0; side < 4; side++)
                {
                    float len = side % 2 == 0 ? sx : sy;
                    var way = side switch { 0 => Vector2.right, 1 => Vector2.down, 2 => Vector2.left, _ => Vector2.up };
                    var from = side switch { 0 => new Vector2(-sx / 2, h / 2), 1 => new Vector2(w / 2, sy / 2), 2 => new Vector2(sx / 2, -h / 2), _ => new Vector2(-w / 2, -sy / 2) };
                    if (d <= len) { at = from + way * d; break; }
                    d -= len;
                    if (d <= arc)
                    {
                        float a = Mathf.PI / 2 * (1 - side) - d / radius;
                        var mid = new Vector2(side is 0 or 1 ? sx / 2 : -sx / 2, side is 0 or 3 ? sy / 2 : -sy / 2);
                        at = mid + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                        break;
                    }
                    d -= arc;
                }
                r.spots[i] = at;
            }
            return r;
        }

        internal static LightRing Round(Transform parent, float x, float y, float radius, int count, Color tone, float size = 12)
        {
            var r = Bare(ScreenKit.Node(parent, x, y, radius * 2, radius * 2, "Ampuller"), tone, size);
            r.spots = new Vector2[count];
            for (int i = 0; i < count; i++) { float a = Mathf.PI / 2 - i * 2 * Mathf.PI / count; r.spots[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius; }
            return r;
        }

        static LightRing Bare(RectTransform root, Color tone, float size)
        {
            root.gameObject.AddComponent<Canvas>();
            var r = root.gameObject.AddComponent<LightRing>();
            var tex = ScreenKit.Tex("parca");
            r.plain = QuadSheet.On(root, tex);
            r.light = QuadSheet.On(root, tex, true);
            (r.tone, r.size) = (tone, size);
            return r;
        }

        void Update()
        {
            float t = Time.unscaledTime;
            var warm = ScreenKit.Hex("FFE2A0");
            plain.Begin();
            light.Begin();
            for (int i = 0; i < spots.Length; i++)
            {
                float on = Now switch
                {
                    Beat.Spin => Mathf.Repeat(i - t * 26, 6) < 2 ? 1 : .12f,
                    Beat.Hot => .5f + .5f * Mathf.Sin(t * 20 + i * .4f),
                    Beat.Win => ((i + Mathf.FloorToInt(t * 9)) & 1) == 0 ? 1 : .15f,
                    Beat.Free => .25f + .75f * Mathf.Pow(.5f + .5f * Mathf.Sin(i * .5f - t * 6), 2),
                    _ => .12f + .88f * Mathf.Pow(.5f + .5f * Mathf.Sin(i * .42f - t * 2.4f), 6)
                };
                var hue = Now == Beat.Hot ? Color.Lerp(ScreenKit.Hex("FF5A2A"), warm, on) : Now == Beat.Free ? Color.Lerp(tone, warm, .5f + .5f * Mathf.Sin(i * .9f + t * 3)) : Color.Lerp(tone, warm, .55f);
                var at = spots[i];
                plain.Add(at.x, at.y, size * 1.5f, size * 1.5f, QuadSheet.Cell(6, 4, 4), new Color(.10f, .07f, .10f, 1));
                var face = Color.Lerp(hue * .42f, Color.white, on * .85f);
                face.a = 1;
                plain.Add(at.x, at.y, size, size, QuadSheet.Cell(6, 4, 4), face);
                hue.a = on * .85f;
                light.Add(at.x, at.y, size * 4.6f, size * 4.6f, QuadSheet.Cell(0, 4, 4), hue);
            }
            plain.End();
            light.End();
        }
    }

    /// <summary>Işık tüneli: ortadan dışa akan çizgiler ve büyüyerek geçen simgeler.</summary>
    internal sealed class Warp : MonoBehaviour
    {
        struct Ray { public float Turn, At, Speed, Thick; public int Face; }
        QuadSheet light, art;
        Ray[] rays, flying;
        Color tone;
        float far;
        int rows;
        internal float Power;

        /// <summary>symbols: içinden simge geçecek doku (yoksa yalnız ışık), faces: kaç farklı simge.</summary>
        internal static Warp On(Transform parent, Color tone, float far, Texture symbols = null, int faces = 0, int count = 84)
        {
            var root = ScreenKit.Node(parent, 0, 0, 10, 10, "Tünel");
            var w = root.gameObject.AddComponent<Warp>();
            w.light = QuadSheet.On(root, ScreenKit.Tex("parca"), true);
            if (symbols) { w.art = QuadSheet.Rich(root, symbols); w.rows = SlotScreen.AtlasRows(symbols); }
            (w.tone, w.far) = (tone, far);
            w.rays = new Ray[count];
            for (int i = 0; i < count; i++) w.rays[i] = new Ray { Turn = UnityEngine.Random.value * 6.283f, At = UnityEngine.Random.value, Speed = UnityEngine.Random.Range(.5f, 1.3f), Thick = UnityEngine.Random.Range(3f, 9f), Face = i % 3 };
            w.flying = new Ray[symbols ? 30 : 0];
            for (int i = 0; i < w.flying.Length; i++) w.flying[i] = new Ray { Turn = i * 2.4f, At = i / (float)w.flying.Length, Speed = UnityEngine.Random.Range(.55f, .8f), Face = i % Mathf.Max(1, faces) };
            return w;
        }

        void Update()
        {
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            light.Begin();
            if (Power > .01f)
                for (int i = 0; i < rays.Length; i++)
                {
                    ref var r = ref rays[i];
                    r.At += r.Speed * dt * (.5f + 1.3f * Power);
                    if (r.At > 1) { r.At -= 1; r.Turn = UnityEngine.Random.value * 6.283f; }
                    float d = Mathf.Lerp(.06f, 1, r.At * r.At) * far, len = far * (.05f + .34f * r.At) * Power;
                    var way = new Vector2(Mathf.Cos(r.Turn), Mathf.Sin(r.Turn));
                    var c = r.Face == 0 ? Color.white : tone;
                    c.a = Mathf.Clamp01(r.At * 3) * (r.Face == 0 ? .5f : .75f) * Power;
                    light.Beam(way * d, way * (d + len), r.Thick * (.4f + 1.4f * r.At), c);
                }
            light.End();
            if (!art) return;
            art.Begin();
            if (Power > .01f)
                for (int i = 0; i < flying.Length; i++)
                {
                    ref var r = ref flying[i];
                    r.At += r.Speed * dt * (.4f + Power);
                    if (r.At > 1) r.At -= 1;
                    float z = r.At * r.At, d = Mathf.Lerp(.02f, .95f, z) * far, s = Mathf.Lerp(.02f, .46f, z) * far * .8f;
                    art.Add(Mathf.Cos(r.Turn) * d, Mathf.Sin(r.Turn) * d, s, s, QuadSheet.Cell(r.Face, 4, rows), new Color(1, 1, 1, Mathf.Clamp01(r.At * 4) * Mathf.Clamp01(Power * 1.4f)), r.Turn + r.At * 3, new Vector4(0, 0, .25f * (1 - r.At), 0));
                }
            art.End();
        }
    }

    /// <summary>Düğmenin ve kartın üstünden ara ara geçen ışık.</summary>
    internal sealed class Gloss : MonoBehaviour
    {
        QuadSheet sheet;
        float w, h, at, wait, every, alpha;

        internal static Gloss On(Transform parent, float w, float h, float every = 3.6f, float alpha = .34f)
        {
            var view = ScreenKit.Node(parent, 0, 0, w - 8, h - 8, "Parıltı");
            view.gameObject.AddComponent<RectMask2D>();
            var g = view.gameObject.AddComponent<Gloss>();
            g.sheet = QuadSheet.On(view, ScreenKit.Tex("parca"), true);
            (g.w, g.h, g.every, g.alpha) = (w, h, every, alpha);
            g.wait = UnityEngine.Random.value * every;
            return g;
        }

        internal Gloss Hold(float seconds) { wait = seconds; return this; }

        void Update()
        {
            if (wait > 0) { wait -= Time.unscaledDeltaTime; if (wait > 0) return; at = 0; }
            at += Time.unscaledDeltaTime * 1.5f;
            if (at >= 1) { sheet.Clear(); wait = every; return; }
            float x = Mathf.Lerp(-w * .5f - h, w * .5f + h, ScreenKit.InOut(at));
            var lean = new Vector2(h * .32f, h * .8f);
            sheet.Begin();
            sheet.Beam(new Vector2(x, 0) - lean, new Vector2(x, 0) + lean, h * .42f, new Color(1, 1, 1, alpha));
            sheet.Beam(new Vector2(x + h * .30f, 0) - lean, new Vector2(x + h * .30f, 0) + lean, h * .12f, new Color(1, 1, 1, alpha * .8f));
            sheet.End();
        }
    }

    /// <summary>Çarkın kazanan diliminin üstünde yanıp sönen ışık; yukarı bakar, döndürülerek yerine konur.</summary>
    internal sealed class Wedge : MaskableGraphic
    {
        float outer, inner, wide;

        internal static Wedge On(Transform parent, float outer, float inner, float degrees)
        {
            var w = ScreenKit.Node(parent, 0, 0, outer * 2, outer * 2, "Dilim ışığı").gameObject.AddComponent<Wedge>();
            (w.outer, w.inner, w.wide) = (outer, inner, degrees * Mathf.Deg2Rad);
            w.raycastTarget = false;
            w.color = Color.clear;
            return w;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            const int n = 6;
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.PI / 2 + (i / (float)n - .5f) * wide;
                var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a));
                vh.AddVert(way * inner, color, Vector2.zero);
                vh.AddVert(way * outer, color, Vector2.zero);
                if (i == 0) continue;
                int k = i * 2;
                vh.AddTriangle(k - 2, k - 1, k + 1);
                vh.AddTriangle(k - 2, k + 1, k);
            }
        }
    }

    /// <summary>Lobideki kart: sırası gelince belirir, fare üstüne gelince ona doğru eğilir.</summary>
    internal sealed class Lift : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        CanvasGroup group;
        float wait = -1, lean;
        bool over;

        internal void Enter(float after)
        {
            if (after < 0) return;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            wait = after;
        }

        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => over = true;
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => over = false;

        void Update()
        {
            if (group)
            {
                wait -= Time.unscaledDeltaTime;
                float q = Mathf.Clamp01(-wait / .3f);
                group.alpha = q;
                transform.localScale = Vector3.one * (.7f + .3f * ScreenKit.Back(q));
                if (q >= 1) { transform.localScale = Vector3.one; Destroy(group); group = null; }
            }
            float to = over ? 1 : 0;
            if (lean == to) return;
            lean = Mathf.MoveTowards(lean, to, Time.unscaledDeltaTime * 6);
            transform.localRotation = Quaternion.Euler(0, 0, 1.8f * Mathf.Sin(lean * Mathf.PI) + .6f * lean);
        }
    }

    /// <summary>Vurulunca yaylanan öğe: kazanç kutusu, sayaç, düğme.</summary>
    internal sealed class Punch : MonoBehaviour
    {
        float at, speed;
        internal static void Hit(Component on, float power = .16f)
        {
            if (!on) return;
            var p = on.GetComponent<Punch>();
            if (!p) p = on.gameObject.AddComponent<Punch>();
            p.speed = Mathf.Min(p.speed + power * 22, 9);
            p.enabled = true;
        }

        void Update()
        {
            float dt = Mathf.Min(.03f, Time.unscaledDeltaTime);
            speed += (-at * 420 - speed * 17) * dt;
            at += speed * dt;
            if (Mathf.Abs(at) < .001f && Mathf.Abs(speed) < .02f) { at = speed = 0; enabled = false; }
            transform.localScale = Vector3.one * (1 + at);
        }
    }
}
