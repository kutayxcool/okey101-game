using UnityEngine;

namespace Okey.Game
{
    // Duvara asılan imzalı fotoğraflar: karakter küçük bir stüdyoda çekilir, siyah beyaza çevrilir. Yüzler uydurmadır.
    internal static class PortraitStudio
    {
        const int Layer = 31;

        internal static Texture2D Shoot(int face, int w, int h)
        {
            var (style, look) = OwnLife.Looks(face);
            return Shoot(style, look, face, w, h, true);
        }

        /// <summary>sepia: duvardaki eski fotoğraf; değilse renkli vesikalık.</summary>
        internal static Texture2D Shoot(int style, int look, int seed, int w, int h, bool sepia)
        {
            var root = new GameObject("Portre stüdyosu").transform;
            root.position = new Vector3(400, -330, 60);
            var f = Folk.Create(root, style, look, seed);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Portre", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            if (f == null) { Object.DestroyImmediate(root.gameObject); return tex; }
            f.Frame.localRotation = Quaternion.Euler(0, 16, 0);
            for (int i = 0; i < 8; i++) f.Tick(.1f, 0);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.Layer(Layer);
            void Sun(float x, float y, float power, Color c)
            {
                var l = new GameObject("Işık").AddLight();
                l.transform.SetParent(root, false);
                l.transform.rotation = Quaternion.Euler(x, y, 0);
                l.type = LightType.Directional;
                l.intensity = power;
                l.color = c;
                l.Only(1 << Layer);
            }
            Sun(34, 212, 1.7f, Color.white);
            Sun(8, 120, .45f, Color.white);
            var cam = new GameObject("Kamera").AddComponent<Camera>();
            cam.transform.SetParent(root, false);
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = sepia ? new Color(.30f, .30f, .30f) : new Color(.46f, .54f, .52f);
            cam.cullingMask = 1 << Layer;
            cam.fieldOfView = 20;
            cam.nearClipPlane = .05f;
            cam.farClipPlane = 20;
            cam.allowHDR = false;
            cam.aspect = (float)w / h;
            var head = f.HeadTop - Vector3.up * .27f;
            cam.transform.position = head + new Vector3(0, .02f, 2.15f);
            cam.transform.LookAt(head + new Vector3(0, -.03f, 0));
            var target = RenderTexture.GetTemporary(w * 2, h * 2, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = target;
            var ambient = RenderSettings.ambientLight;
            bool fog = RenderSettings.fog;
            RenderSettings.ambientLight = new Color(.40f, .40f, .42f);
            RenderSettings.fog = false;
            cam.Render();
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = fog;
            cam.targetTexture = null;
            var small = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(target, small);
            var was = RenderTexture.active;
            RenderTexture.active = small;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(target);
            RenderTexture.ReleaseTemporary(small);
            Object.DestroyImmediate(root.gameObject);
            if (!sepia) { tex.Apply(true, true); return tex; }
            // Sıcak siyah beyaz, köşelere doğru hafif karanlık.
            var px = tex.GetPixels();
            for (int i = 0; i < px.Length; i++)
            {
                float x = (i % w + .5f) / w - .5f, y = (i / w + .5f) / h - .5f;
                float v = px[i].r * .34f + px[i].g * .5f + px[i].b * .16f;
                v = Mathf.SmoothStep(0, 1, Mathf.Clamp01(v * 1.12f + .02f)) * .55f + v * .45f;
                v *= 1 - 1.1f * Mathf.Pow(x * x + y * y, 1.3f);
                px[i] = new Color(v * 1.02f, v * .97f, v * .88f, 1);
            }
            tex.SetPixels(px);
            tex.Apply(true, true);
            return tex;
        }
    }
}
