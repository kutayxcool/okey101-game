using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Sarayda ve kapısının önünde yürünen yerler: salon, VIP kanadı, ikiz merdivenler ve asma kat.
    internal sealed class PalaceNav : GridNav
    {
        const float StairX = 8.78f, Foot = -13.2f;
        readonly Palace palace;
        internal PalaceNav(Palace p) : base(-29, -28, 188, 158, Palace.Up) => palace = p;

        internal void Rebuild() => Scan(palace.Bodies);

        protected override List<Vector3> Stairs(Vector3 a, Vector3 b)
        {
            // Hangi kol daha kısaysa.
            float s = Mathf.Abs(a.x - StairX) + Mathf.Abs(b.x - StairX) < Mathf.Abs(a.x + StairX) + Mathf.Abs(b.x + StairX) ? StairX : -StairX;
            var way = new List<Vector3> { new(s, 0, Foot - .45f), new(s, 0, Foot), new(s, Palace.Up, Palace.Bridge), new(s, Palace.Up, Palace.Bridge + .5f) };
            if (a.y > b.y) way.Reverse();
            return way;
        }

        protected override bool Open(int level, float x, float z)
        {
            float off = Mathf.Abs(x);
            if (level == 1)
            {
                if (!palace.Gallery || off > Palace.Side - .32f || z > -.65f || z < Palace.Back + .35f) return false;
                if (z > Palace.Bridge + .30f) return true;
                if (off < Palace.Edge + .36f) return false;
                foreach (float p in DecorPlan.HousePillars) if (Near(off, z, Palace.Edge, p, .72f)) return false;
                return true;
            }
            if (z > .15f)
            {
                if (z > 10.3f || off > 19.2f) return false;
                foreach (float p in new[] { 1.1f, 7.3f }) if (Near(off, z, 5.6f, p, .75f)) return false;
                return z > 1.7f || off < 2.4f;                          // kapının iki yanında saksılar
            }
            if (z > -.6f) return off < .92f;
            if (x < -Palace.Side - .02f) return palace.Vip && Wing(x, z);
            if (off > Palace.Side - .32f) return palace.Vip && x < 0 && Mathf.Abs(z - DecorPlan.VipDoor) < .95f;
            if (z < Palace.Back + .35f) return false;
            // Köşe odaları: vezne ve kamera odası.
            if (off > Palace.RoomEdge - .36f && z > Palace.RoomFront - .72f)
            {
                if (Mathf.Abs(z + 2.05f) < .36f) return off < 16.4f;
                if (off < Palace.RoomEdge + .38f || z > -.7f) return false;
                if (z < Palace.RoomFront + .62f) return false;
                return x > 0 ? !(x is > 10.95f and < 13.85f && z > -1.68f) && x < 16.3f : !(x is > -16.4f and < -12.4f && z > -2.72f);
            }
            foreach (float p in DecorPlan.HousePillars) if (Near(off, z, Palace.Edge, p, .74f)) return false;
            if (Near(x, z, Palace.Heart.x, Palace.Heart.z, 2.36f)) return false;
            if (palace.Gallery && z > Foot - .3f && z < Palace.Bridge + .05f && off is > 7.32f and < 10.25f) return false;
            if (x > 13.02f && z is > -19.3f and < -8.5f) return false;
            return !(palace.Stage && z < Palace.Back + 2.5f && off < DecorPlan.StageHalf + .3f);
        }

        static bool Wing(float x, float z)
        {
            if (x > -Palace.Side - .62f) return Mathf.Abs(z - DecorPlan.VipDoor) < .95f;
            if (x < DecorPlan.VipLeft + .35f || z < DecorPlan.VipBack + .35f || z > DecorPlan.VipFront - .35f) return false;
            return !(z < DecorPlan.VipBack + 1.3f && x is > -26.7f and < -23.1f);
        }

        static bool Near(float x, float z, float cx, float cz, float r) => (x - cx) * (x - cx) + (z - cz) * (z - cz) < r * r;
    }
}
