using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Okey.Game
{
    /// <summary>
    /// Tek tek açılıp kapanan görüntü ayarları. Sahnenin ortak profiline ve kayıtlı URP varlığına dokunulmaz: etkiler daha
    /// öncelikli ayrı bir Volume'dan, gölge ve çözünürlük varlığın çalışma anındaki kopyasından gelir.
    /// </summary>
    internal static class GraphicsLook
    {
        internal enum Item { Shadows, Warm, Glow, Corners, Edge, Scale, Relief, Leaves, Halo, Ripple }
        internal static readonly string[] Names = { "Gölge uzaklığı", "Sıcak ve canlı renkler", "Işık parıltısı", "Köşe gölgeleri", "Kenar kararması", "Çözünürlük ölçeği", "Ayrıntılı yüzeyler", "Yapraklı ağaç ve çimen", "Lamba haleleri", "Kıpırtılı deniz" };
        internal static readonly string[][] Choices =
        {
            new[] { "Yakın", "Normal", "Uzak" }, new[] { "Kapalı", "Açık" }, new[] { "Kapalı", "Açık" }, new[] { "Kapalı", "Açık" }, new[] { "Kapalı", "Açık" }, new[] { "%75", "%100", "%125" },
            new[] { "Kapalı", "Açık" }, new[] { "Kapalı", "Açık" }, new[] { "Kapalı", "Açık" }, new[] { "Kapalı", "Açık" }
        };
        static readonly string[] keys = { "gGolge", "gSicak", "gParilti", "gKose", "gKenar", "gOlcek", "gYuzey", "gYaprak", "gHale", "gDeniz" };
        internal static readonly string[] Sets = { "Hafif", "Dengeli", "Güzel" };
        static readonly int[][] sets = { new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, new[] { 1, 1, 1, 1, 0, 1, 1, 1, 1, 1 }, new[] { 2, 1, 1, 1, 1, 1, 1, 1, 1, 1 } };

        // Ekran yazıları hazır seçimlere karışmaz: kendi kaydı vardır.
        internal static readonly string[] HudSizes = { "Gizli", "Küçük", "Normal", "Büyük" };
        internal static int Hud { get; private set; } = Mathf.Clamp(PlayerPrefs.GetInt("gYazi", 2), 0, 3);
        internal static float HudScale => Hud switch { 0 => 0, 1 => .84f, 3 => 1.24f, _ => 1 };
        internal static void NextHud() { Hud = (Hud + 1) % HudSizes.Length; PlayerPrefs.SetInt("gYazi", Hud); PlayerPrefs.Save(); }

        static readonly int[] now = Load();
        static int[] Load()
        {
            var v = new int[keys.Length];
            for (int i = 0; i < v.Length; i++) v[i] = Mathf.Clamp(PlayerPrefs.GetInt(keys[i], sets[1][i]), 0, Choices[i].Length - 1);
            return v;
        }

        internal static int Get(Item i) => now[(int)i];
        internal static bool Is(Item i) => now[(int)i] > 0;
        internal static string Value(int i) => Choices[i][now[i]];
        /// <summary>Hazır seçimlerden biri birebir seçiliyse sırası, değilse −1.</summary>
        internal static int Set
        {
            get
            {
                for (int s = 0; s < sets.Length; s++) { bool same = true; for (int i = 0; i < now.Length; i++) same &= sets[s][i] == now[i]; if (same) return s; }
                return -1;
            }
        }

        internal static void Next(int i) { now[i] = (now[i] + 1) % Choices[i].Length; Save(); }
        internal static void Use(int set) { sets[set].CopyTo(now, 0); Save(); }

        static void Save()
        {
            for (int i = 0; i < now.Length; i++) PlayerPrefs.SetInt(keys[i], now[i]);
            PlayerPrefs.Save();
            Apply();
        }

        static UniversalRenderPipelineAsset pipe;
        static Volume volume;

        internal static void Apply()
        {
            if (Application.isBatchMode) return;
            Pipe();
            Effects();
            Scene();
        }

        // Sahnedeki malzeme ve örgüler yalnız kendi seçenekleri değişince elden geçer.
        static readonly int[] worn = { -1, -1, -1, -1 };
        static void Scene()
        {
            for (int i = 0; i < worn.Length; i++)
            {
                int want = now[(int)Item.Relief + i];
                if (worn[i] == want) continue;
                worn[i] = want;
                switch (Item.Relief + i)
                {
                    case Item.Relief: Relief.Apply(); break;
                    case Item.Leaves: Greenery.Apply(); break;
                    case Item.Halo: LampHalo.Apply(); break;
                    case Item.Ripple: Sea.Apply(); break;
                }
            }
        }

        static void Pipe()
        {
            if (!pipe)
            {
                if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset saved) return;
                pipe = Object.Instantiate(saved);
                pipe.name = "Oyunun URP kopyası";
                if (QualitySettings.renderPipeline) QualitySettings.renderPipeline = pipe; else GraphicsSettings.defaultRenderPipeline = pipe;
            }
            int far = Get(Item.Shadows);
            // Uzak gölge dört basamağa bölünür: yakındaki gölge bugünkü keskinliğinde kalır.
            pipe.shadowDistance = far == 0 ? 12 : far == 1 ? 38 : 75;
            pipe.shadowCascadeCount = far == 0 ? 1 : 4;
            pipe.cascade4Split = far == 1 ? new Vector3(.14f, .32f, .6f) : new Vector3(.08f, .2f, .46f);
            pipe.mainLightShadowmapResolution = far == 0 ? 2048 : 4096;
            pipe.renderScale = Get(Item.Scale) == 0 ? .75f : Get(Item.Scale) == 1 ? 1 : 1.25f;
        }

        static void Effects()
        {
            if (!volume)
            {
                var go = new GameObject("Görüntü ayarları");
                Object.DontDestroyOnLoad(go);
                volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 50;
                volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            }
            T Effect<T>() where T : VolumeComponent => volume.profile.TryGet<T>(out var e) ? e : volume.profile.Add<T>();
            bool warm = Is(Item.Warm), glow = Is(Item.Glow);
            // Eşik beyaz kâğıdın üstündedir: masadaki kart parlamaz, lamba ve neon parlar.
            var bloom = Effect<Bloom>();
            bloom.threshold.Override(1.12f);
            bloom.intensity.Override(glow ? .55f : 0);
            bloom.scatter.Override(.66f);
            var color = Effect<ColorAdjustments>();
            color.colorFilter.Override(warm ? new Color(1, .965f, .905f) : new Color(1, .985f, .96f));
            color.saturation.Override(warm ? 10 : 0);
            color.contrast.Override(warm ? 11 : 8);
            Effect<WhiteBalance>().temperature.Override(warm ? 6 : 0);
            var lift = Effect<ShadowsMidtonesHighlights>();
            lift.shadows.Override(warm ? new Vector4(.98f, .99f, 1.06f, .02f) : new Vector4(1, 1, 1, 0)); // gölgede hafif mavi, sıcak ışık öne çıkar
            Effect<Vignette>().intensity.Override(Is(Item.Edge) ? .3f : 0);
        }
    }
}
