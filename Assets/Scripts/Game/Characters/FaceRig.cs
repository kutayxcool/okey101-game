using System.Collections.Generic;
using UnityEngine;

namespace Okey.Game
{
    // Göz kırpma ve sese göre açılan çene. Modellerde kapak ve çene kemiği yok; yüz ağının (_Portrait) kopyasına
    // açılışta iki şekil (blend shape) eklenir. Parçalar malzeme adından tanınır: Ivory/Iris/Pupil göz, Lips/Line ağız.
    internal sealed class FaceRig
    {
        const int Blink = 0, Jaw = 1;
        // Hareket kaydı: bütün yüzlere aynı çene ve göz kapağı konumu (0-1).
        internal static (float jaw, float blink)? Force;
        static readonly Dictionary<Mesh, Mesh> cache = new();
        readonly SkinnedMeshRenderer face;
        float nextBlink, blinkAt = -1, jaw, jawTarget, shownBlink, shownJaw;

        FaceRig(SkinnedMeshRenderer face)
        {
            this.face = face;
            nextBlink = Time.time + Random.Range(.4f, 4f);
        }

        // Model dik ve pozlanmamışken çağrılır.
        public static FaceRig Attach(Transform model, Transform head)
        {
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = skin.sharedMesh;
                if (!mesh || !(skin.name.Contains("_Portrait") || mesh.name.Contains("_Portrait"))) continue;
                if (!cache.TryGetValue(mesh, out var shaped) || !shaped)
                    cache[mesh] = shaped = Shape(skin, head);
                if (!shaped) return null;
                skin.sharedMesh = shaped;
                return new FaceRig(skin);
            }
            return null;
        }

        static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static Mesh Shape(SkinnedMeshRenderer skin, Transform head)
        {
            var source = skin.sharedMesh;
            int bone = System.Array.IndexOf(skin.bones, head);
            if (!source.isReadable || bone < 0) return null;
            var toWorld = head.localToWorldMatrix * source.bindposes[bone];
            var back = toWorld.inverse;
            var points = source.vertices;
            for (int i = 0; i < points.Length; i++) points[i] = toWorld.MultiplyPoint3x4(points[i]);

            var part = new string[points.Length];
            var materials = skin.sharedMaterials;
            for (int m = 0; m < source.subMeshCount && m < materials.Length; m++)
            {
                if (!materials[m]) continue;
                string name = materials[m].name;
                name = name.Substring(name.IndexOf('_') + 1);
                foreach (int i in source.GetIndices(m)) part[i] = name;
            }

            Vector3 center = default, lips = default;
            int lipCount = 0;
            for (int i = 0; i < points.Length; i++)
            {
                center += points[i] / points.Length;
                if (part[i] == "Lips") { lips += points[i]; lipCount++; }
            }
            if (lipCount == 0) return null;
            lips /= lipCount;
            var forward = Vector3.ProjectOnPlane(lips - center, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, forward);
            float eyeLow = float.MaxValue, eyeHigh = float.MinValue, eyeLeft = float.MaxValue, eyeRight = float.MinValue;
            for (int i = 0; i < points.Length; i++)
            {
                if (part[i] != "Ivory") continue;
                float up = points[i].y, side = Vector3.Dot(points[i] - center, right);
                eyeLow = Mathf.Min(eyeLow, up); eyeHigh = Mathf.Max(eyeHigh, up);
                eyeLeft = Mathf.Min(eyeLeft, side); eyeRight = Mathf.Max(eyeRight, side);
            }
            if (eyeRight <= eyeLeft) return null;
            // Ölçü birimi: iki gözün dış kenarları arası modelde 9,8 cm.
            float unit = (eyeRight - eyeLeft) / .098f;
            float lid = Mathf.Lerp(eyeLow, eyeHigh, .22f), eyeCenter = (eyeRight - eyeLeft) * .5f * .72f;

            // Alt dudak ayrı bir ağ parçasıdır: yalnızca o iner, köşeleri yerinde kalır.
            var lower = LowerLip(source, materials, points);
            float mouth = 0f;
            for (int i = 0; i < points.Length; i++)
                if (part[i] == "Lips") mouth = Mathf.Max(mouth, Mathf.Abs(Vector3.Dot(points[i] - lips, right)));
            // Ağız çizgisi ince bir borudur; her sütununun kendi ortası alt ve üst yarıyı ayırır.
            float LineMiddle(Vector3 p)
            {
                float sum = 0f;
                int count = 0;
                for (int i = 0; i < points.Length; i++)
                    if (part[i] == "Line" && Mathf.Abs(points[i].y - lips.y) < .0065f * unit && Mathf.Abs(Vector3.Dot(points[i] - p, right)) < .003f * unit)
                    {
                        sum += points[i].y;
                        count++;
                    }
                return sum / Mathf.Max(1, count);
            }
            float Curve(float side) { float x = Mathf.Clamp01(Mathf.Abs(side) / mouth); return 1f - .85f * x * x; }

            var blink = new Vector3[points.Length];
            var open = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                var p = points[i];
                float side = Vector3.Dot(p - center, right), front = Vector3.Dot(p - center, forward);
                Vector3 shut = default, down = default;
                switch (part[i])
                {
                    case "Ivory": // akı yüzün içine çekilir, yerini göz çukurundaki ten alır
                        shut = Vector3.up * ((lid - p.y) * .9f) - forward * (.013f * unit);
                        break;
                    case "Iris": // iris ince ve geniş bir kirpik çizgisine yassılır
                    case "Pupil":
                        float middle = Mathf.Sign(side) * eyeCenter;
                        shut = Vector3.up * ((lid - p.y) * .9f) + right * ((side - middle) * .9f);
                        break;
                    case "Lips":
                        if (lower[i]) down = Vector3.down * (.0125f * unit * Curve(Vector3.Dot(p - lips, right)));
                        break;
                    case "Line": // ağız çizgisinin alt yarısı iner; koyu şerit açılan ağzın içi olur
                        if (Mathf.Abs(p.y - lips.y) < .0065f * unit && p.y < LineMiddle(p))
                            down = Vector3.down * (.0105f * unit * Curve(Vector3.Dot(p - lips, right))) - forward * (.004f * unit);
                        break;
                    default:
                        float w = (1f - Smooth(lips.y - .011f * unit, lips.y + .001f * unit, p.y)) * Smooth(.015f * unit, .06f * unit, front);
                        down = Vector3.down * (.0125f * unit * w);
                        break;
                }
                blink[i] = back.MultiplyVector(shut);
                open[i] = back.MultiplyVector(down);
            }
            var mesh = Object.Instantiate(source);
            mesh.name = source.name;
            mesh.AddBlendShapeFrame("Kırp", 100, blink, null, null);
            mesh.AddBlendShapeFrame("Çene", 100, open, null, null);
            mesh.UploadMeshData(true);
            return mesh;
        }

        static bool[] LowerLip(Mesh mesh, Material[] materials, Vector3[] points)
        {
            var result = new bool[points.Length];
            for (int m = 0; m < mesh.subMeshCount && m < materials.Length; m++)
            {
                if (!materials[m] || !materials[m].name.EndsWith("_Lips")) continue;
                // Aynı yerdeki köşeler tek sayılır; üçgenlerle bağlı olanlar tek parçadır.
                var weld = new Dictionary<Vector3Int, int>();
                var root = new Dictionary<int, int>();
                int Find(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
                var indices = mesh.GetIndices(m);
                foreach (int i in indices)
                {
                    if (root.ContainsKey(i)) continue;
                    var key = Vector3Int.RoundToInt(points[i] * 20000f);
                    if (weld.TryGetValue(key, out int same)) root[i] = same; else weld[key] = root[i] = i;
                }
                for (int k = 0; k < indices.Length; k += 3)
                {
                    root[Find(indices[k + 1])] = Find(indices[k]);
                    root[Find(indices[k + 2])] = Find(indices[k]);
                }
                var height = new Dictionary<int, (float sum, int count)>();
                foreach (int i in new List<int>(root.Keys))
                {
                    int r = Find(i);
                    height.TryGetValue(r, out var h);
                    height[r] = (h.sum + points[i].y, h.count + 1);
                }
                float all = 0f;
                foreach (var h in height.Values) all += h.sum / h.count / height.Count;
                foreach (int i in new List<int>(root.Keys))
                {
                    var h = height[Find(i)];
                    result[i] = height.Count > 1 ? h.sum / h.count < all : points[i].y < all;
                }
            }
            return result;
        }

        // 0 kapalı, 1 tam açık.
        public void Talk(float level) => jawTarget = level;

        public void Tick()
        {
            if (!face) return;
            if (Force is { } f)
            {
                Set(Blink, f.blink * 100f, ref shownBlink);
                Set(Jaw, f.jaw * 100f, ref shownJaw);
                return;
            }
            float now = Time.time;
            if (now >= nextBlink)
            {
                blinkAt = now;
                nextBlink = now + (Random.value < .18f ? .28f : Random.Range(2.2f, 6.5f)); // arada bir çift kırpma
            }
            float u = (now - blinkAt) / .17f;
            Set(Blink, u is >= 0 and < 1 ? Mathf.Sin(u * Mathf.PI) * 100f : 0f, ref shownBlink);
            jaw = Mathf.Lerp(jaw, jawTarget, 1f - Mathf.Exp(-Time.deltaTime * 22f));
            Set(Jaw, jaw < .01f ? 0f : jaw * 100f, ref shownJaw);
        }

        void Set(int shape, float weight, ref float shown)
        {
            if (Mathf.Approximately(weight, shown)) return;
            face.SetBlendShapeWeight(shape, shown = weight);
        }
    }
}
