using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>
    /// Makine ekranı: dünyada duran bir uGUI tuvali. Düğmelerine ekranın ortasındaki noktayla bakılıp tıklanır.
    /// Köken ortadadır, birim pikseldir; -Z tarafından okunur.
    /// </summary>
    internal sealed class MachineScreen
    {
        internal readonly RectTransform Root;
        readonly Canvas canvas;
        static Font font;
        static Texture2D gems;

        sealed class Key
        {
            public Rect Area;
            public Image Face;
            public Color Rest;
            public Action Use;
            public Func<bool> Live;
        }
        readonly List<Key> keys = new();
        Key hot;

        internal MachineScreen(Transform p, Vector3 at, Vector3 euler, float width, int w, int h, int rgb)
        {
            font = font ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var g = new GameObject("Ekran", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            Root = (RectTransform)g.transform;
            Root.SetParent(p, false);
            canvas = g.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            g.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 1.6f;
            Root.sizeDelta = new Vector2(w, h);
            Root.localPosition = at;
            Root.localEulerAngles = euler;
            Root.localScale = Vector3.one * (width / w);
            Box(Root, 0, 0, w, h, rgb);
        }

        internal bool On { set { if (canvas.enabled != value) canvas.enabled = value; } }

        static Color Tone(int rgb, float a = 1) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)(a * 255));

        internal RectTransform Rect(Transform p, float x, float y, float w, float h, string name = "Öğe")
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(p, false);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x, y);
            return r;
        }

        internal Image Box(Transform p, float x, float y, float w, float h, int rgb, int radius = 0, float alpha = 1)
        {
            var i = Rect(p, x, y, w, h).gameObject.AddComponent<Image>();
            i.color = Tone(rgb, alpha);
            i.raycastTarget = false;
            if (radius == 0) return i;
            i.sprite = MenuVisuals.RoundedFill(radius, .14f);
            i.type = Image.Type.Sliced;
            return i;
        }

        internal Image Rim(Transform p, float x, float y, float w, float h, int rgb, int radius, float thick = 2)
        {
            var i = Rect(p, x, y, w, h).gameObject.AddComponent<Image>();
            i.color = Tone(rgb);
            i.raycastTarget = false;
            i.sprite = MenuVisuals.RoundedRim(radius, thick);
            i.type = Image.Type.Sliced;
            return i;
        }

        internal Text Text(Transform p, string s, float x, float y, int size, float w, int rgb, TextAnchor anchor = TextAnchor.MiddleCenter, bool bold = true)
        {
            var t = Rect(p, x, y, w, size * 1.5f + 4).gameObject.AddComponent<Text>();
            t.font = font;
            t.text = s;
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = anchor;
            t.color = Tone(rgb);
            t.raycastTarget = false;
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        internal RawImage Picture(Transform p, Texture art, float x, float y, float w, float h)
        {
            var i = Rect(p, x, y, w, h).gameObject.AddComponent<RawImage>();
            i.texture = art;
            i.raycastTarget = false;
            return i;
        }

        internal static Rect Cell(int cell) => new(cell % 4 * .25f, .75f - cell / 4 * .25f, .25f, .25f);
        /// <summary>Boğaz simge tablosundan bir hücre.</summary>
        internal RawImage Gem(Transform p, int cell, float x, float y, float size)
        {
            gems = gems ? gems : Resources.Load<Texture2D>("Makine/bogaz");
            var i = Picture(p, gems, x, y, size, size);
            i.uvRect = Cell(cell);
            return i;
        }

        // ---------- Bakıp tıklama ----------

        /// <summary>Kökün doğrudan çocuğu olan bir düğme; koordinatlar ekranın ortasına göredir.</summary>
        internal Image Button(string label, float x, float y, float w, float h, int rgb, Action use, int size = 24, int ink = 0xffffff, Func<bool> live = null)
        {
            var face = Box(Root, x, y, w, h, rgb, 10);
            if (!string.IsNullOrEmpty(label)) Text(face.transform, label, 0, 0, size, w, ink);
            keys.Add(new Key { Area = new Rect(x - w / 2, y - h / 2, w, h), Face = face, Rest = face.color, Use = use, Live = live });
            return face;
        }

        /// <summary>Düğmenin durgun rengi (seçili olan başka renkte durur).</summary>
        internal void Tint(Image face, int rgb)
        {
            foreach (var k in keys)
                if (k.Face == face)
                {
                    k.Rest = Tone(rgb);
                    face.color = hot == k ? Color.Lerp(k.Rest, Color.white, .28f) : k.Rest;
                }
        }

        /// <summary>Bakılan nokta, ekranın pikselinde; ekrana bakılmıyorsa null.</summary>
        internal Vector2? Gaze(Transform eye)
        {
            var ray = new Ray(Root.InverseTransformPoint(eye.position), Root.InverseTransformDirection(eye.forward));
            if (ray.direction.z < 1e-4f) return null;
            var at = ray.GetPoint(-ray.origin.z / ray.direction.z);
            return Root.rect.Contains((Vector2)at) ? (Vector2)at : null;
        }

        internal void Look(Transform eye)
        {
            var at = eye ? Gaze(eye) : null;
            Key next = null;
            if (at is { } p)
                foreach (var k in keys)
                    if (k.Face.isActiveAndEnabled && k.Area.Contains(p) && (k.Live == null || k.Live())) next = k;
            if (next == hot) return;
            if (hot != null) hot.Face.color = hot.Rest;
            hot = next;
            if (hot != null) hot.Face.color = Color.Lerp(hot.Rest, Color.white, .28f);
        }

        internal bool Press()
        {
            if (hot == null) return false;
            hot.Use();
            return true;
        }
    }
}
