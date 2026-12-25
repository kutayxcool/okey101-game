using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>
    /// Yağmur ve sis. Damlalar göz çevresinde düşer; her damla düşeceği yeri önceden bulur, çatının altına yağmaz, değdiği yerde
    /// halka bırakır. Yağmurda yollar ıslanır, parlar, dinince kurur. Ne zaman yağacağı CitySkies'tadır.
    /// </summary>
    internal sealed class CityWeather : MonoBehaviour
    {
        internal static CityWeather Current { get; private set; }

        const int Drops = 900, Rings = 260;
        const float Fall = 15, Reach = 15, High = 11;

        struct Drop { public Vector3 At; public float Floor, Long; public bool Live; }
        struct Ring { public Vector3 At; public float Age; }

        readonly Drop[] drops = new Drop[Drops];
        readonly Ring[] rings = new Ring[Rings];
        readonly Vector3[] dv = new Vector3[Drops * 4], rv = new Vector3[Rings * 4];
        readonly Color32[] rc = new Color32[Rings * 4];
        Mesh rain, splash;
        Material rainInk, ringInk;
        AudioSource hiss;
        CareerRunner runner;
        Cubemap sky;                    // ıslak yolda görünen gök: varsayılan küp gece de mavidir
        ReflectionProbe mirror;
        Color toned = Color.clear;
        int ring;
        Vector3 eyeWas;

        /// <summary>Şu anki yağmur, sis, ıslaklık ve bulut; 0–1. Gökyüzü ve sürüş bunları okur.</summary>
        internal static float Rain { get; private set; }
        internal static float Fog { get; private set; }
        internal static float Wet { get; private set; }
        internal static float Cloud { get; private set; }
        /// <summary>Sınama: havayı elle verir (yağmur, sis); null: günün havası.</summary>
        internal static (float rain, float fog)? Force;

        internal static CityWeather Begin(Transform root, CareerRunner owner)
        {
            var me = Shapes.Root(root, "Hava").gameObject.AddComponent<CityWeather>();
            me.runner = owner;
            me.Make();
            return Current = me;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            Rain = Fog = Wet = Cloud = 0;
            Soak(0);
            Destroy(rain);
            Destroy(splash);
            Destroy(rainInk);
            Destroy(ringInk);
            Destroy(sky);
        }

        // ---------- Kurulum ----------

        void Make()
        {
            rain = Quads("Yağmur", Drops, dv);
            splash = Quads("Damla izi", Rings, rv);
            rainInk = Ink(StreakTex(), new Color(.80f, .88f, 1, .34f));
            ringInk = Ink(RingTex(), new Color(.86f, .92f, 1, .55f));
            for (int i = 0; i < Rings; i++) rings[i].Age = 9;
            hiss = CitySounds.Loop(gameObject, CitySounds.Shower, 400);
            hiss.spatialBlend = 0;
            sky = new Cubemap(16, TextureFormat.RGBA32, true) { name = "Yağmur göğü", wrapMode = TextureWrapMode.Clamp };
            mirror = Shapes.Root(transform, "Gök yansıması").gameObject.AddComponent<ReflectionProbe>();
            mirror.mode = UnityEngine.Rendering.ReflectionProbeMode.Custom;
            mirror.size = new Vector3(320, 120, 320);
            mirror.importance = 4;       // odaların ve denizin kendi yansıması önce gelir
            mirror.customBakedTexture = sky;
            mirror.gameObject.SetActive(false);

            static Mesh Quads(string name, int n, Vector3[] v)
            {
                var uv = new Vector2[n * 4];
                var t = new int[n * 6];
                for (int i = 0; i < n; i++)
                {
                    int a = i * 4, b = i * 6;
                    (uv[a], uv[a + 1], uv[a + 2], uv[a + 3]) = (new(0, 0), new(1, 0), new(0, 1), new(1, 1));
                    (t[b], t[b + 1], t[b + 2], t[b + 3], t[b + 4], t[b + 5]) = (a, a + 2, a + 1, a + 1, a + 2, a + 3);
                }
                var m = new Mesh { name = name };
                m.MarkDynamic();
                m.vertices = v;
                m.uv = uv;
                m.triangles = t;
                m.bounds = new Bounds(Vector3.zero, Vector3.one * 4000);
                return m;
            }
        }

        static Material Ink(Texture2D tex, Color tone)
        {
            var m = new Material(Resources.Load<Shader>("Shaders/Yagmur")) { name = "Yağmur", mainTexture = tex, color = tone, renderQueue = 3100 };
            return m;
        }

        static Texture2D StreakTex() => Draw(8, 64, (x, y) => Mathf.Pow(Mathf.Sin(Mathf.PI * (x + .5f) / 8), 2) * Mathf.Sin(Mathf.PI * (y + .5f) / 64));
        static Texture2D RingTex() => Draw(48, 48, (x, y) =>
        {
            float d = new Vector2(x - 23.5f, y - 23.5f).magnitude / 23.5f;
            return Mathf.Clamp01(1 - Mathf.Abs(d - .78f) / .16f);
        });

        static Texture2D Draw(int w, int h, System.Func<int, int, float> alpha)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var c = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) c[y * w + x] = new Color(1, 1, 1, alpha(x, y));
            t.SetPixels32(c);
            t.Apply(true, true);
            return t;
        }

        // ---------- Akış ----------

        internal void Read()
        {
            var d = CareerMode.State.Data;
            float hour = d.minute;
            (Rain, Fog) = Force ?? (CitySkies.Rain(d.day, hour), CitySkies.Fog(d.day, hour));
            Wet = Force?.rain ?? CitySkies.Wet(d.day, hour);
            Cloud = Force is { } f ? Mathf.Max(f.rain, f.fog * .5f) : Mathf.Max(CitySkies.Cloud(d.day, hour), Fog * .5f);
        }

        void LateUpdate()
        {
            var eye = HouseMode.Eye;
            if (!eye || CareerMode.State == null) return;
            Read();
            Soak(Wet);
            Mirror(eye);
            bool quiet = KiraathanePeople.Quiet || CareerMode.AtTable;
            hiss.volume = Mathf.MoveTowards(hiss.volume, quiet ? 0 : Rain * (runner.Sky.Outside ? .42f : .13f) * KiraathanePeople.Volume, Time.deltaTime * .6f);
            hiss.pitch = runner.Sky.Outside ? 1 : .72f;
            if (hiss.volume > 0 != hiss.isPlaying) { if (hiss.isPlaying) hiss.Stop(); else hiss.Play(); }
            if (Rain <= 0 || CareerMode.AtTable) return;
            Drip(eye.transform, Time.deltaTime);
        }

        // Yansıma sondası gözle gider; renginin tepesi koyu, ufku açıktır.
        void Mirror(Camera eye)
        {
            bool on = Wet > .02f;
            if (mirror.gameObject.activeSelf != on) mirror.gameObject.SetActive(on);
            if (!on) return;
            var p = eye.transform.position;
            if ((mirror.transform.position - p).sqrMagnitude > 20 * 20) mirror.transform.position = p;
            var c = eye.backgroundColor;
            if (Mathf.Abs(c.r - toned.r) + Mathf.Abs(c.g - toned.g) + Mathf.Abs(c.b - toned.b) < .012f) return;
            toned = c;
            PlaceKit.FillCube(sky, d => (c * (d.y < 0 ? .34f : Mathf.Lerp(.80f, .46f, Mathf.Sqrt(d.y)))).linear);
        }

        void Drip(Transform eye, float dt)
        {
            var here = eye.position;
            var going = dt > 0 ? Vector3.ClampMagnitude((here - eyeWas) / dt, 30) : Vector3.zero;
            eyeWas = here;
            going.y = 0;
            int live = Mathf.RoundToInt(Drops * Mathf.Lerp(.25f, 1, Rain));
            var wind = new Vector3(1.1f, -Fall, .5f);
            for (int i = 0; i < Drops; i++)
            {
                ref var d = ref drops[i];
                if (d.Live)
                {
                    d.At += wind * dt;
                    if (d.At.y <= d.Floor)
                    {
                        if (i % 2 == 0) { rings[ring] = new Ring { At = new Vector3(d.At.x, d.Floor + .012f, d.At.z) }; ring = (ring + 1) % Rings; }
                        d.Live = false;
                    }
                }
                if (!d.Live && i < live)
                {
                    // Yürürken ve sürerken yağmur gidilen yöne doğru kurulur.
                    float a = Random.value * Mathf.PI * 2, far = Mathf.Sqrt(Random.value) * Reach;
                    var p = here + going * .55f + new Vector3(Mathf.Cos(a) * far, 0, Mathf.Sin(a) * far);
                    d.Floor = Physics.Raycast(new Vector3(p.x, here.y + 34, p.z), Vector3.down, out var hit, 60, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : here.y - 1.7f;
                    float top = Mathf.Max(d.Floor + .5f, here.y - 1.7f) + High * (.35f + .65f * Random.value);
                    d.At = new Vector3(p.x, top, p.z);
                    d.Long = Random.Range(.30f, .62f);
                    // Yüksek çatıya düşecek olan görünmez: boşuna çizilmez.
                    d.Live = d.Floor < here.y + 9;
                }
                int v = i * 4;
                if (!d.Live) { dv[v] = dv[v + 1] = dv[v + 2] = dv[v + 3] = Vector3.zero; continue; }
                var to = d.At - here;
                var side = Vector3.Cross(to, Vector3.up).normalized * (.006f + .0009f * to.magnitude);
                var tail = d.At - wind.normalized * d.Long;
                (dv[v], dv[v + 1], dv[v + 2], dv[v + 3]) = (d.At - side, d.At + side, tail - side, tail + side);
            }
            for (int i = 0; i < Rings; i++)
            {
                ref var r = ref rings[i];
                int v = i * 4;
                r.Age += dt;
                const float Life = .34f;
                if (r.Age > Life) { rv[v] = rv[v + 1] = rv[v + 2] = rv[v + 3] = Vector3.zero; continue; }
                float t = r.Age / Life, s = Mathf.Lerp(.02f, .13f, t);
                (rv[v], rv[v + 1], rv[v + 2], rv[v + 3]) = (r.At + new Vector3(-s, 0, -s), r.At + new Vector3(s, 0, -s), r.At + new Vector3(-s, 0, s), r.At + new Vector3(s, 0, s));
                rc[v] = rc[v + 1] = rc[v + 2] = rc[v + 3] = new Color32(255, 255, 255, (byte)(255 * (1 - t)));
            }
            rain.vertices = dv;
            splash.vertices = rv;
            splash.colors32 = rc;
            rain.bounds = splash.bounds = new Bounds(here, Vector3.one * 80);
            Graphics.DrawMesh(rain, Matrix4x4.identity, rainInk, 0, HouseMode.Eye, 0, null, false, false);
            Graphics.DrawMesh(splash, Matrix4x4.identity, ringInk, 0, HouseMode.Eye, 0, null, false, false);
        }

        // ---------- Islak yollar ----------

        readonly struct Dry { public readonly Color Tone; public readonly float Shine; public Dry(Material m) => (Tone, Shine) = (m.GetColor(BaseColor), m.GetFloat(Smoothness)); }
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Smoothness = Shader.PropertyToID("_Smoothness");
        static readonly Dictionary<Material, Dry> dry = new();
        float soaked = -1;
        int known;

        void Soak(float wet)
        {
            if (known == StreetKit.Grounds.Count && Mathf.Abs(wet - soaked) < .01f && !(wet == 0 && soaked > 0)) return;
            (soaked, known) = (wet, StreetKit.Grounds.Count);
            foreach (var m in StreetKit.Grounds)
            {
                if (!m) continue;
                if (!dry.TryGetValue(m, out var was)) dry[m] = was = new Dry(m);
                m.SetColor(BaseColor, Color.Lerp(was.Tone, was.Tone * new Color(.84f, .85f, .90f, 1), wet));
                m.SetFloat(Smoothness, Mathf.Lerp(was.Shine, Mathf.Max(was.Shine, .80f), wet));
            }
        }
    }
}
