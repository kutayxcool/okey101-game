using System.Collections.Generic;
using UnityEngine;

namespace Okey.Game
{
    internal static class Shapes
    {
        static readonly Dictionary<int, Material> materials = new();
        public static Transform Root(Transform parent, string name, Vector3 local = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = local;
            return t;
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
        public static Transform Ball(Transform p, Vector3 pos, Vector3 size, int c) =>
            Part(p, PrimitiveType.Sphere, pos, size, c);
        public static Transform Disc(Transform p, Vector3 pos, float diameter, float height, int c) =>
            Part(p, PrimitiveType.Cylinder, pos, new Vector3(diameter, height / 2, diameter), c);
        public static void Link(Transform bone, Vector3 a, Vector3 b, float width)
        {
            bone.position = (a + b) * .5f;
            bone.up = b - a;
            bone.localScale = new Vector3(width, Vector3.Distance(a, b) * .53f, width);
        }

        public static Hit Target(Transform parent, Vector3 pos, Vector3 size, Spot spot, int index = 0)
        {
            var obj = Root(parent, spot.ToString(), pos).gameObject;
            obj.AddComponent<BoxCollider>().size = size;
            var hit = obj.AddComponent<Hit>();
            hit.spot = spot;
            hit.index = index;
            return hit;
        }
    }
}
