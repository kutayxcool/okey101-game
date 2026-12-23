using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Menü ve dekor görsellerini modellerden çeker: küçük bir stüdyoda bir kare, saydam zeminde.
    internal static class VenueIcons
    {
        const int Layer = 31;
        static readonly Dictionary<string, RenderTexture> shots = new();
        static int stall;

        internal static Texture Item(int item) => Shot("menü " + item, 160, g => VenueProps.Put(item, 2, g, Vector3.zero, 200),
            item == VenueMenu.Hookah ? 12 : 34, item == VenueMenu.Hookah ? 6 : 0);

        /// <summary>Eşyanın vitrin görüntüsü; renkleri değişmişse yenisi çekilir.</summary>
        internal static Texture Decor(int id, int style = 0, int hue = -1, int hue2 = -1)
        {
            var good = DecorShop.Items[id];
            bool wall = good.Mount == DecorMount.Wall;
            return Shot($"eşya {id} {style} {hue} {hue2}", 224, g => DecorBody.Make(g, new DecorItem { id = id, style = style, hue = hue, hue2 = hue2 }, true),
                wall ? 0 : good.Mount == DecorMount.Rug ? 58 : 22, wall ? 0 : good.Mount == DecorMount.Rug ? 24 : 30);
        }

        internal static Texture Shot(string key, int size, System.Action<Transform> build, float pitch, float yaw)
        {
            if (shots.TryGetValue(key, out var done) && done) return done;
            var root = new GameObject("Stüdyo").transform;
            root.position = new Vector3(400 + 12 * (stall++ % 8), -260, 0);
            build(root);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            var box = new Bounds(root.position, Vector3.zero);
            bool first = true;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r.GetComponent<TextMesh>() && r.bounds.size == Vector3.zero) continue;
                if (first) box = r.bounds; else box.Encapsulate(r.bounds);
                first = false;
            }
            Light Sun(float x, float y, float power, Color c)
            {
                var l = new GameObject("Işık").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.rotation = Quaternion.Euler(x, y, 0);
                l.type = LightType.Directional;
                l.intensity = power;
                l.color = c;
                l.cullingMask = 1 << Layer;
                return l;
            }
            Sun(44, 150, 1.5f, new Color(1, .95f, .86f));
            Sun(16, 235, .8f, new Color(.76f, .86f, 1));
            var cam = new GameObject("Kamera").AddComponent<Camera>();
            cam.transform.SetParent(root, false);
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.cullingMask = 1 << Layer;
            cam.fieldOfView = 18;
            cam.nearClipPlane = .02f;
            cam.farClipPlane = 60;
            cam.allowHDR = false;
            // Ön yüz +Z'dir; kamera oradan bakar.
            var look = Quaternion.Euler(pitch, 180 + yaw, 0);
            var inv = Quaternion.Inverse(look);
            // Kadraj, kutuya değil görünen noktalara göre daraltılır: masa takımı kareyi doldurur.
            var frame = new Bounds();
            bool any = false;
            void Fit(Vector3 p) { p = inv * (p - box.center); if (any) frame.Encapsulate(p); else { frame = new Bounds(p, Vector3.zero); any = true; } }
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                var mesh = r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;
                if (!mesh) continue;
                var to = r.transform.localToWorldMatrix;
                if (mesh.isReadable) { var points = mesh.vertices; for (int i = 0; i < points.Length; i += 1 + points.Length / 3000) Fit(to.MultiplyPoint3x4(points[i])); }
                else for (int i = 0; i < 8; i++) Fit(to.MultiplyPoint3x4(mesh.bounds.center + Vector3.Scale(mesh.bounds.extents, new((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
            }
            if (!any) frame = new Bounds(Vector3.zero, box.size);
            float half = Mathf.Max(frame.extents.x, frame.extents.y);
            float away = half * 1.06f / Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) - frame.min.z;
            cam.transform.SetPositionAndRotation(box.center + look * new Vector3(frame.center.x, frame.center.y, -away), look);
            var tex = new RenderTexture(size, size, 16, RenderTextureFormat.ARGB32) { name = key, antiAliasing = 4 };
            cam.targetTexture = tex;
            var ambient = RenderSettings.ambientLight;
            bool fog = RenderSettings.fog;
            RenderSettings.ambientLight = new Color(.62f, .60f, .58f);
            RenderSettings.fog = false;
            cam.Render();
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = fog;
            cam.targetTexture = null;
            Object.DestroyImmediate(root.gameObject);
            return shots[key] = tex;
        }
    }
}
