using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>RichCity'nin yukarıdan çizilmiş haritası ve seçilen hedef. Köşe haritası ile telefon aynı resmi kullanır.</summary>
    internal static class CityMap
    {
        internal const float X0 = -172, Z0 = -242, Wide = 206, Tall = 274;     // ev kökünün yerelinde metre
        const int Scale = 5;
        static Texture2D picture;

        /// <summary>Noktanın resimdeki yeri, sol alttan 0–1.</summary>
        internal static Vector2 At(float x, float z) => new((x - X0) / Wide, (z - Z0) / Tall);

        internal static Texture2D Picture => picture ? picture : picture = Paint();

        static Texture2D Paint()
        {
            int w = (int)Wide * Scale, h = (int)Tall * Scale;
            var px = new Color32[w * h];
            Color32 C(int rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            var grass = C(0x26342e);
            for (int i = 0; i < px.Length; i++) px[i] = grass;
            // Dikdörtgen: mahallenin uzayında (street) ya da evinkinde.
            void Fill(float x0, float x1, float z0, float z1, int rgb, bool street = true)
            {
                float off = street ? StreetBuilder.Offset.x : 0;
                int a = Mathf.Clamp(Mathf.RoundToInt((x0 + off - X0) * Scale), 0, w), b = Mathf.Clamp(Mathf.RoundToInt((x1 + off - X0) * Scale), 0, w);
                int c = Mathf.Clamp(Mathf.RoundToInt((z0 - Z0) * Scale), 0, h), d = Mathf.Clamp(Mathf.RoundToInt((z1 - Z0) * Scale), 0, h);
                var k = C(rgb);
                for (int y = c; y < d; y++) for (int x = a; x < b; x++) px[y * w + x] = k;
            }
            void Dot(float x, float z, float r, int rgb, bool street = true)
            {
                float cx = (x + (street ? StreetBuilder.Offset.x : 0) - X0) * Scale, cy = (z - Z0) * Scale, rr = r * Scale;
                var k = C(rgb);
                for (int py = Mathf.Max(0, (int)(cy - rr)); py < Mathf.Min(h, cy + rr); py++)
                    for (int qx = Mathf.Max(0, (int)(cx - rr)); qx < Mathf.Min(w, cx + rr); qx++)
                        if ((qx - cx) * (qx - cx) + (py - cy) * (py - cy) < rr * rr) px[py * w + qx] = k;
            }
            // Bina sırası: aralarında ince boşluk olan kutular; tonları hafifçe değişir.
            var r = new System.Random(5);
            void Row(float x0, float x1, float z0, float z1, int n, bool along)
            {
                for (int i = 0; i < n; i++)
                {
                    int g = 0x46 + r.Next(14), rgb = g + 4 << 16 | g + 8 << 8 | g + 16;
                    if (along) Fill(Mathf.Lerp(x0, x1, i / (float)n) + .35f, Mathf.Lerp(x0, x1, (i + 1f) / n) - .35f, z0, z1, rgb);
                    else Fill(x0, x1, Mathf.Lerp(z0, z1, i / (float)n) + .35f, Mathf.Lerp(z0, z1, (i + 1f) / n) - .35f, rgb);
                }
            }
            float e = RichCity.Home - StreetBuilder.Offset.x, west = RichCity.West - StreetBuilder.Offset.x, no = RichCity.North, so = RichCity.South;
            float sx = RichCity.SquareX - StreetBuilder.Offset.x, sz = RichCity.SquareZ;
            const int Walk = 0x7c858c, Lane = 0xb4bcc2;
            // Kaldırımlar, sonra yollar.
            Fill(e - 5.5f, e + 5.4f, so - 5.7f, 22, Walk);
            Fill(west - 5.5f, west + 5.5f, so - 5.7f, no + 5, Walk);
            Fill(west - 5.5f, e, no - 5, no + 5, Walk);
            Fill(west - 5.5f, e + 24, so - 5.7f, so + 6.8f, Walk);
            Fill(sx - 26, sx + 26, sz, so, 0xc4b08a);
            Fill(sx - 45, sx + 45, sz, sz + 12, 0xc4b08a);
            Fill(e - 3.5f, e + 3.5f, so - 3.5f, 22, Lane);
            Fill(west - 3.5f, west + 3.5f, so - 3.5f, no + 3, Lane);
            Fill(west - 3.5f, e, no - 3, no + 3, Lane);
            Fill(west - 3.5f, e + 24, so - 3.5f, so + 3.5f, Lane);
            Fill(e + 8, e + 8.8f, so - 3.5f, so + 3.5f, 0xd0402c); // kapalı sahil yolu
            // Evler.
            Row(-6.1f, 4.5f, -82, 18, 9, false);
            Row(-27.5f, -17, -42, 18, 5, false);
            Row(-27.5f, -17, -82, -56, 2, false);
            Row(e + 5.4f, e + 15, so + 19, -82, 5, false);
            Row(e - 15.5f, e - 5.5f, CityYard.North, -82, 2, false);
            Row(e - 15.5f, e - 5.5f, so + 6.8f, CityYard.South, 3, false);
            Row(west + 5.5f, west + 15.5f, so + 6.8f, no - 5, 8, false);
            Row(west - 15.5f, west - 5.5f, so - 5.7f, no + 5, 9, false);
            Row(west - 5.5f, -28, no + 5, no + 15, 8, true);
            Row(west + 16, -28, no - 15, no - 5, 6, true);
            Row(-118, -28.5f, so + 6.8f, so + 16, 8, true);
            Row(sx + 36, e + 3.5f, so - 15, so - 5.7f, 2, true);
            Row(west - 5.5f, sx - 36, so - 15, so - 5.7f, 2, true);
            Row(sx - 36, sx - 26, sz + 12, so - 3.5f, 3, false);
            Row(sx + 26, sx + 36, sz + 12, so - 3.5f, 3, false);
            Row(sx - 26, sx + 26, sz - 12, sz, 5, true);
            // Veysel Usta'nın arsası, meydandaki şadırvan ve çınar.
            Fill(e - 19.5f, e - 5.5f, CityYard.South, CityYard.North, 0x8a7458);
            Fill(e - 19.5f, e - 13, CityYard.South, CityYard.North, 0xa04a34);
            Dot(sx + 4.55f, sz + 20, 4.4f, 0x8ec0d0);
            Dot(sx + 4.55f, sz + 20, 2.6f, 0xe8e2d0);
            Dot(sx - 11, sz + 12, 5.6f, 0x4e7a44);
            for (float z = -58; z > so + 14; z -= 11) Dot(west - 4.4f, z, 1.5f, 0x4e7a44);
            foreach (float x in new[] { -66f, -82f, -100f, -116f }) Dot(x, no + 4, 1.5f, 0x4e7a44);
            foreach (float z in new[] { -94f, -138f, -149f }) Dot(e + 4.3f, z, 1.5f, 0x4e7a44);
            foreach (float z in new[] { -90f, -104f, -133f, -145f }) Dot(e - 4.3f, z, 1.5f, 0x4e7a44);
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "RichCity haritası", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        // ---------- Hedef ----------

        internal static string GoalName { get; private set; }
        internal static Vector2 Goal { get; private set; }          // ev kökünün yerelinde (x, z)
        internal static List<(float x, float z)> Way { get; private set; } = new();
        internal static float Left { get; private set; }
        static float askAt;

        internal static void Aim(string name, float x, float z)
        {
            (GoalName, Goal, askAt) = (name, new Vector2(x, z), 0);
        }
        internal static void Forget()
        {
            GoalName = null;
            Way.Clear();
        }

        /// <summary>Yolu yarım saniyede bir yeniden çizer; hedefe varıldıysa true.</summary>
        internal static bool Track(Vector3 me)
        {
            if (GoalName == null || Time.unscaledTime < askAt) return false;
            askAt = Time.unscaledTime + .5f;
            Way = RichCity.Route(me.x, me.z, Goal.x, Goal.y);
            Left = RichCity.Length(Way);
            return new Vector2(me.x - Goal.x, me.z - Goal.y).magnitude < 7;
        }
    }

    /// <summary>Motorun küçük fotoğrafı: ayrı bir stüdyoda bir kez çekilir.</summary>
    internal static class MotorArt
    {
        const int Layer = 31;
        static readonly Texture2D[] shots = new Texture2D[CareerState.RideModels.Length];

        internal static Texture2D Of(int model)
        {
            if (shots[model]) return shots[model];
            const int W = 420, H = 280;
            var root = new GameObject("Motor stüdyosu").transform;
            root.position = new Vector3(400, -330, 60);
            var m = new Motor(root, model);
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
            Sun(42, 250, 1.8f, new Color(1, .97f, .92f));
            Sun(18, 330, .9f, new Color(.86f, .92f, 1));
            var cam = new GameObject("Kamera").AddComponent<Camera>();
            cam.transform.SetParent(root, false);
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.80f, .72f, .56f);
            cam.cullingMask = 1 << Layer;
            cam.fieldOfView = 24;
            cam.nearClipPlane = .05f;
            cam.farClipPlane = 20;
            cam.allowHDR = false;
            cam.aspect = (float)W / H;
            cam.transform.localPosition = new Vector3(4.3f, 1.55f, 1.9f);
            cam.transform.LookAt(root.position + new Vector3(0, .60f, 0));
            var target = RenderTexture.GetTemporary(W * 2, H * 2, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = target;
            var ambient = RenderSettings.ambientLight;
            bool fog = RenderSettings.fog;
            RenderSettings.ambientLight = new Color(.46f, .45f, .44f);
            RenderSettings.fog = false;
            cam.Render();
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = fog;
            cam.targetTexture = null;
            var small = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(target, small);
            var was = RenderTexture.active;
            RenderTexture.active = small;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = m.Root.name, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply(true, true);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(target);
            RenderTexture.ReleaseTemporary(small);
            Object.DestroyImmediate(root.gameObject);
            return shots[model] = tex;
        }
    }
}
