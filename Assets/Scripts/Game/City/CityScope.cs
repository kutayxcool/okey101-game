using Okey.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    /// <summary>Seyir dürbünü: E ile bakılır, görüş altı kat yaklaşır; yeniden E'ye basınca ya da yürüyünce bırakılır.</summary>
    internal sealed class CityScope : MonoBehaviour
    {
        const float Field = 13;
        static CityScope open;
        static float closed = -1;
        static Sprite lens;
        float was, began, near;
        Vector3 stood;
        internal static bool Looking => open;
        /// <summary>Bakarken fare dönüşü de o oranda yavaşlar.</summary>
        internal static float Slow => open ? .24f : 1;

        internal static void Attach(Transform live, Vector3 at)
        {
            var g = Group(live, "Dürbün bakışı", at);
            var box = g.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0, 1.35f, 0);
            box.size = new Vector3(.8f, .9f, .8f);
            var act = g.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = "Dürbünle bak";
            act.Available = () => !open && Time.time > closed + .3f;
            act.Use = Look;
            StreetBuilder.SetLayer(g, StreetBuilder.Outside);
        }

        internal static void Look()
        {
            if (open || !HouseMode.Eye) return;
            var o = new GameObject("Dürbün görüşü");
            var c = o.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 400;
            var scale = o.AddComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1920, 1080);
            scale.matchWidthOrHeight = 1;
            // Yuvarlak camın dışı siyahtır; yanlar geniş ekranda da kapanır.
            Panel(o.transform, lens ? lens : lens = Ring(), new Vector2(1090, 1090), 0);
            foreach (int k in new[] { -1, 1 }) Panel(o.transform, null, new Vector2(2000, 1090), k * (545 + 999)).color = Color.black;
            open = o.AddComponent<CityScope>();
            open.was = HouseMode.Eye.fieldOfView;
            // Dürbünün gövdesi ve korkuluk kadrajı kapatmaz, uzak da açılır: Boğaz tepeden seçilir.
            open.near = HouseMode.Eye.nearClipPlane;
            HouseMode.Eye.nearClipPlane = 2.6f;
            HouseMode.Eye.farClipPlane = HouseMode.Far * 2.6f;
            open.began = Time.time;
            open.stood = HouseMode.Walker.transform.position;
            ScreenSound.Play("klik", .5f);
            Bootstrap.Current.UI.Toast("E: dürbünü bırak");
        }

        static Image Panel(Transform p, Sprite s, Vector2 size, float x)
        {
            var i = new GameObject("Cam", typeof(RectTransform)).AddComponent<Image>();
            i.transform.SetParent(p, false);
            i.sprite = s;
            i.raycastTarget = false;
            i.rectTransform.sizeDelta = size;
            i.rectTransform.anchoredPosition = new Vector2(x, 0);
            return i;
        }

        static Sprite Ring()
        {
            const int n = 512;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = new Vector2(x - n / 2f + .5f, y - n / 2f + .5f).magnitude / (n / 2f);
                    float a = Mathf.Max(Mathf.Clamp01((r - .93f) * 60), .55f * Mathf.Clamp01((r - .72f) / .21f) * Mathf.Clamp01((r - .72f) / .21f));
                    // Ortada ince bir artı ve ölçü çizgileri.
                    int dx = Mathf.Abs(x - n / 2), dy = Mathf.Abs(y - n / 2);
                    if (r < .5f && (dy == 0 && dx > 14 || dx == 0 && dy > 14 || dx % 40 == 0 && dy < 6 && dx > 0)) a = Mathf.Max(a, .4f);
                    px[y * n + x] = new Color32(4, 6, 8, (byte)(255 * a));
                }
            t.SetPixels32(px);
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
        }

        void Update()
        {
            var keys = Keyboard.current;
            var eye = HouseMode.Eye;
            bool leave = Time.time > began + .25f && keys != null && (keys.eKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame || keys.tKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame);
            if (!eye || leave || (HouseMode.Walker.transform.position - stood).sqrMagnitude > .35f) { Destroy(gameObject); return; }
            eye.fieldOfView = Mathf.Lerp(eye.fieldOfView, Field, 1 - Mathf.Exp(-9 * Time.deltaTime));
        }

        internal static void Close() { if (open) DestroyImmediate(open.gameObject); }

        void OnDestroy()
        {
            if (HouseMode.Eye) (HouseMode.Eye.fieldOfView, HouseMode.Eye.nearClipPlane, HouseMode.Eye.farClipPlane) = (was, near, HouseMode.Far);
            closed = Time.time;
            if (open == this) open = null;
        }
    }
}
