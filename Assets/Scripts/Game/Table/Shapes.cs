using System.Collections.Generic;
using UnityEngine;

namespace Okey.Game
{
    internal static class Shapes
    {
        static readonly Dictionary<int, Material> materials = new();
        static readonly Dictionary<Font, Material> textMaterials = new();

        // Masaya/karta basılı yazı malzemesi: derinlik testli (Resources/Shaders/MasaYazisi.shader).
        // Yerleşik yazı malzemesi derinliğe bakmadığı için halıdaki sayılar fişlerin ve kartların üstüne çıkıyordu.
        public static Material TableText(Font font)
        {
            if (!font) return null;
            if (textMaterials.TryGetValue(font, out var m) && m) return m;
            var shader = Resources.Load<Shader>("Shaders/MasaYazisi");
            if (!shader || !shader.isSupported) return textMaterials[font] = font.material;
            m = new Material(shader) { name = "MasaYazısı", mainTexture = font.material.mainTexture };
            return textMaterials[font] = m;
        }
        public static Transform Root(Transform parent, string name, Vector3 local = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = local;
            return t;
        }

        static Shader print;
        /// <summary>Baskılı yüzlerin (taş, kâğıt) malzemesi: lambanın altında parlamaz, mürekkep rengini korur.</summary>
        internal static Material Print(string name = null)
        {
            if (!print) print = Resources.Load<Shader>("Shaders/Baski");
            var m = new Material(print && print.isSupported ? print : Bootstrap.Current.lit);
            if (name != null) m.name = name;
            return m;
        }

        public static Material Paint(int rgb, bool glow = false)
        {
            int key = glow ? rgb | 1 << 24 : rgb;
            if (materials.TryGetValue(key, out var material) && material) return material;
            material = new Material(glow ? Bootstrap.Current.unlit : Bootstrap.Current.lit);
            material.SetColor("_BaseColor", (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
            if (!glow) material.SetFloat("_Smoothness", .19f);
            return materials[key] = material;
        }

        public static Transform Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 size, int color, bool glow = false)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.GetComponent<Collider>().enabled = false;
            var t = obj.transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = Paint(color, glow);
            return t;
        }

        public static Transform Box(Transform p, Vector3 pos, Vector3 size, int c, bool glow = false) =>
            Part(p, PrimitiveType.Cube, pos, size, c, glow);
        public static Transform Block(Transform p, Vector3 pos, Vector3 size, Material finish, int fallback)
        {
            var t = Box(p, pos, size, fallback);
            if (finish) t.GetComponent<Renderer>().sharedMaterial = finish;
            return t;
        }
        public static Transform Ball(Transform p, Vector3 pos, Vector3 size, int c, bool glow = false) =>
            Part(p, PrimitiveType.Sphere, pos, size, c, glow);
        public static Transform Disc(Transform p, Vector3 pos, float diameter, float height, int c, bool glow = false) =>
            Part(p, PrimitiveType.Cylinder, pos, new Vector3(diameter, height / 2, diameter), c, glow);

        // Revolve a (radius, height) profile in millimetres around the vertical axis.
        public static Mesh Lathe(params Vector2[] profile)
        {
            const int sides = 32;
            var points = new Vector3[profile.Length * sides];
            var triangles = new int[(profile.Length - 1) * sides * 6];
            int index = 0;
            for (int j = 0; j < sides; j++)
            {
                float angle = j * (2 * Mathf.PI / sides);
                var radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                for (int i = 0; i < profile.Length; i++)
                {
                    int a = i * sides + j;
                    points[a] = .001f * (radial * profile[i].x + Vector3.up * profile[i].y);
                    if (i == 0) continue;
                    int b = i * sides + (j + 1) % sides;
                    triangles[index++] = a - sides;
                    triangles[index++] = b - sides;
                    triangles[index++] = a;
                    triangles[index++] = a;
                    triangles[index++] = b - sides;
                    triangles[index++] = b;
                }
            }
            var mesh = new Mesh { vertices = points, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.UploadMeshData(false); // PlaceKit.Weld ve Twinkle okuyup birleştirir
            return mesh;
        }

        public static MeshFilter Vessel(Transform parent, string name, Mesh mesh, Material material)
        {
            var obj = Root(parent, name).gameObject;
            var filter = obj.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
            return filter;
        }
        public static void Link(Transform bone, Vector3 a, Vector3 b, float width)
        {
            bone.position = (a + b) * .5f;
            bone.up = b - a;
            bone.localScale = new Vector3(width, Vector3.Distance(a, b) * .53f, width);
        }

        public static Hit Target(Transform parent, Vector3 pos, Vector3 size, Spot spot, int index = 0, int subIndex = -1)
        {
            var obj = Root(parent, spot.ToString(), pos).gameObject;
            obj.AddComponent<BoxCollider>().size = size;
            var hit = obj.AddComponent<Hit>();
            hit.spot = spot;
            hit.index = index;
            hit.subIndex = subIndex;
            return hit;
        }
    }
}
