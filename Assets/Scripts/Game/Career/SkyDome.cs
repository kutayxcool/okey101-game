using UnityEngine;
using UnityEngine.Rendering;

namespace Okey.Game
{
    /// <summary>
    /// Gök kubbesi: oyuncunun gözüyle birlikte gider, yalnız onun kamerasında görünür. Renkleri CareerSky saate göre verir.
    /// </summary>
    internal sealed class SkyDome : MonoBehaviour
    {
        static readonly int Horizon = Shader.PropertyToID("_Ufuk"), Zenith = Shader.PropertyToID("_Tepe"), Cloud = Shader.PropertyToID("_BulutRengi"), Night = Shader.PropertyToID("_Gece"), Gap = Shader.PropertyToID("_Kapali");
        static Texture2D clouds;

        Camera eye;
        Material look;
        MeshRenderer body;

        internal static SkyDome Create(Transform parent, Camera camera)
        {
            var shader = Resources.Load<Shader>("Shaders/Gok");
            if (!shader || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            var o = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(o.GetComponent<Collider>());
            o.name = "Gök";
            o.transform.SetParent(parent, false);
            var d = o.AddComponent<SkyDome>();
            d.eye = camera;
            d.body = o.GetComponent<MeshRenderer>();
            d.look = new Material(shader) { name = "Gök" };
            d.look.SetTexture("_Bulut", clouds ? clouds : clouds = Clouds());
            d.body.sharedMaterial = d.look;
            d.body.shadowCastingMode = ShadowCastingMode.Off;
            d.body.receiveShadows = false;
            return d;
        }

        /// <summary>day: 0 gece, 1 öğle. shut: kapalı yerde (bodrum, kumarhane) gök çizilmez.</summary>
        internal void Paint(Color sky, Color light, float day, bool shut, float cover = 0)
        {
            if (body.enabled == shut) body.enabled = !shut;
            if (shut) return;
            transform.localScale = Vector3.one * (eye.farClipPlane * 1.8f);
            look.SetColor(Horizon, sky);
            look.SetColor(Zenith, new Color(sky.r * .56f, sky.g * .77f, sky.b * 1.12f));
            look.SetColor(Cloud, Color.Lerp(sky * 1.7f, light * .98f, Mathf.Clamp01(day * 1.3f)));
            look.SetFloat(Night, (1 - Mathf.Clamp01((sky.grayscale - .05f) / .13f)) * (1 - cover));
            look.SetFloat(Gap, Mathf.Lerp(.52f, .06f, cover));
        }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += Follow;
        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Follow;
        void OnDestroy() { if (look) Destroy(look); }

        void Follow(ScriptableRenderContext _, Camera cam)
        {
            if (!body) return;
            body.forceRenderingOff = cam != eye;
            if (cam == eye) transform.position = eye.transform.position;
        }

        // Kenarları birbirine bağlı bulut dokusu: beş kat değer gürültüsü.
        static Texture2D Clouds()
        {
            const int N = 256;
            var v = new float[N * N];
            float sum = 0;
            for (int o = 0, cells = 4; o < 5; o++, cells *= 2)
            {
                var r = new System.Random(71 + o);
                var g = new float[cells * cells];
                for (int i = 0; i < g.Length; i++) g[i] = (float)r.NextDouble();
                float amp = Mathf.Pow(.54f, o);
                sum += amp;
                for (int y = 0; y < N; y++)
                {
                    float fy = y * cells / (float)N;
                    int y0 = (int)fy, y1 = (y0 + 1) % cells;
                    fy -= y0; fy = fy * fy * (3 - 2 * fy);
                    for (int x = 0; x < N; x++)
                    {
                        float fx = x * cells / (float)N;
                        int x0 = (int)fx, x1 = (x0 + 1) % cells;
                        fx -= x0; fx = fx * fx * (3 - 2 * fx);
                        v[y * N + x] += amp * Mathf.Lerp(Mathf.Lerp(g[y0 * cells + x0], g[y0 * cells + x1], fx), Mathf.Lerp(g[y1 * cells + x0], g[y1 * cells + x1], fx), fy);
                    }
                }
            }
            var px = new Color32[N * N];
            for (int i = 0; i < px.Length; i++) { byte b = (byte)(Mathf.Clamp01((v[i] / sum - .5f) * 1.5f + .5f) * 255); px[i] = new Color32(b, b, b, 255); }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "Bulut", wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }
    }
}
