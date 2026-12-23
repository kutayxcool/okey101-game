using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Dükkânda ve önündeki kaldırımda yol bulma: 25 cm'lik ızgara, iki kat ve aradaki merdiven.
    internal sealed class ShopNav
    {
        const float Cell = .25f, X0 = -11.5f, Z0 = -12f;
        const int W = 92, H = 84;
        readonly OwnShop shop;
        readonly bool[][] free = { new bool[W * H], new bool[W * H] };
        readonly float[] cost = new float[W * H];
        readonly int[] from = new int[W * H];

        internal ShopNav(OwnShop s) => shop = s;

        internal Vector3 StairFoot => new(shop.R - .65f, 0, -1.95f);
        internal Vector3 StairHead => new(shop.R - .65f, OwnShop.Upper, shop.Cafe ? -8.92f : -8.7f);

        internal void Rebuild()
        {
            for (int l = 0; l < 2; l++)
                for (int j = 0; j < H; j++)
                    for (int i = 0; i < W; i++) free[l][j * W + i] = Open(l, X0 + (i + .5f) * Cell, Z0 + (j + .5f) * Cell);
            foreach (var body in shop.Bodies)
            {
                var good = DecorShop.Items[body.Item.id];
                if (good.Mount != DecorMount.Floor || body.Item.level > 1) continue; // gizli katta kimse yol aramaz
                bool table = DecorShop.IsTable(body.Item.id);
                float hw = table ? .64f : good.Wide / 2 + .14f, hd = table ? .64f : good.Deep / 2 + .14f, reach = Mathf.Max(hw, hd) * 1.5f + .4f;
                var back = Quaternion.Euler(0, -body.Item.yaw, 0);
                var grid = free[body.Item.level];
                for (int j = 0; j < H; j++)
                    for (int i = 0; i < W; i++)
                    {
                        var d = new Vector3(X0 + (i + .5f) * Cell - body.Item.x, 0, Z0 + (j + .5f) * Cell - body.Item.z);
                        if (Mathf.Abs(d.x) > reach || Mathf.Abs(d.z) > reach) continue;
                        d = back * d;
                        float ax = Mathf.Abs(d.x), az = Mathf.Abs(d.z);
                        if (ax < hw && az < hd || table && (ax < .34f && az < 1.06f || az < .34f && ax < 1.06f)) grid[j * W + i] = false;
                    }
            }
        }

        bool Open(int level, float x, float z)
        {
            float l = shop.L, s = shop.S, r = shop.R;
            if (shop.Cafe) return Cafe(level, x, z);
            if (level == 1)
            {
                if (!shop.Upstairs || x < s + .28f || x > r - .28f || z < OwnShop.Back + .38f || z > -.55f) return false;
                return !(x > r - DecorPlan.StairWide - .32f && z > DecorPlan.HallEnd - .05f && z < -1.95f);
            }
            if (z > .12f) return z < 1.75f;
            if (z > -.6f) return Mathf.Abs(x - shop.DoorX) < .45f;
            if (x < l + .28f || x > r - .28f || z < -10.85f) return false;
            if (x < s + .28f && z < DecorPlan.HallEnd + .28f) return false;
            if (z < OwnShop.BarFront + .24f && z > OwnShop.BarBack - .2f && x < r - 1.28f) return false;
            return !(x > r - DecorPlan.StairWide - .24f && z > -7.32f && z < -2.12f);
        }

        // Kahvehane: salon, bahçe, meydanın önü ve teras.
        bool Cafe(int level, float x, float z)
        {
            float s = shop.S, r = shop.R;
            if (level == 1)
            {
                if (!shop.Terrace || x < -6.95f || x > 7.0f || z < -11.2f || z > -.75f) return false;
                if (x < 5.0f || z > -1.85f || z < -9.95f) return true;
                if (x < 5.35f) return z is > -9.25f and < -8.55f;     // merdiven evinin kapısı
                return x < r - .2f && z is > -9.45f and < -8.35f;
            }
            if (z > .12f)
            {
                if (z > 8.95f) return false;
                if (!shop.Garden || z < 1.0f) return true;
                if (z is > 6.05f and < 7.05f && x is > -7.3f and < 7.5f) return Mathf.Abs(x - shop.DoorX) < .55f;
                return !(z < 7.05f && (x is > -7.3f and < -6.3f || x is > 6.5f and < 7.5f));
            }
            if (z > -.6f) return Mathf.Abs(x - shop.DoorX) < .45f;
            if (x < s + .28f || x > r - .28f || z < -10.72f) return false;
            if (x < s + .75f && z is < -5.95f and > -8.05f) return false; // kitaplık
            if (z < OwnShop.BarFront + .24f && z > OwnShop.BarBack - .2f && x < r - 1.28f) return false;
            if (x > 3.8f && x < 6 && z < -10.35f) return false;           // fırının önü
            return !(x > r - DecorPlan.StairWide - .24f && z > -7.32f && z < -2.12f);
        }

        static int Level(Vector3 p) => p.y > 1.7f ? 1 : 0;
        static int Index(Vector3 p) => Mathf.Clamp((int)((p.z - Z0) / Cell), 0, H - 1) * W + Mathf.Clamp((int)((p.x - X0) / Cell), 0, W - 1);
        static Vector3 Point(int i, int level) => new(X0 + (i % W + .5f) * Cell, level * OwnShop.Upper, Z0 + (i / W + .5f) * Cell);

        internal bool Free(Vector3 p) => free[Level(p)][Index(p)];

        /// <summary>Verilen noktaya en yakın boş yer.</summary>
        internal Vector3 Nearest(Vector3 p)
        {
            int l = Level(p), at = Index(p);
            if (free[l][at]) return p;
            int cx = at % W, cz = at / W, best = -1;
            float near = float.MaxValue;
            for (int r = 1; r < 14 && best < 0; r++)
                for (int j = Mathf.Max(0, cz - r); j <= Mathf.Min(H - 1, cz + r); j++)
                    for (int i = Mathf.Max(0, cx - r); i <= Mathf.Min(W - 1, cx + r); i++)
                    {
                        if (!free[l][j * W + i]) continue;
                        float d = (Point(j * W + i, l) - p).sqrMagnitude;
                        if (d < near) { near = d; best = j * W + i; }
                    }
            return best < 0 ? p : Point(best, l);
        }

        /// <summary>Başlangıçtan hedefe yürünecek noktalar (başlangıç hariç). Kat değişiyorsa merdivenden geçer.</summary>
        internal List<Vector3> Path(Vector3 a, Vector3 b)
        {
            var path = new List<Vector3>();
            int la = Level(a), lb = Level(b);
            if (la == lb) { Search(a, b, la, path); return path; }
            var enter = la == 0 ? StairFoot : StairHead;
            var leave = la == 0 ? StairHead : StairFoot;
            Search(a, enter, la, path);
            path.Add(new Vector3(enter.x, enter.y, la == 0 ? -2.3f : DecorPlan.HallEnd));
            path.Add(new Vector3(leave.x, leave.y, la == 0 ? DecorPlan.HallEnd : -2.3f));
            path.Add(leave);
            Search(leave, b, lb, path);
            return path;
        }

        readonly SortedSet<(float f, int i)> open = new();

        void Search(Vector3 a, Vector3 b, int level, List<Vector3> path)
        {
            var grid = free[level];
            Vector3 sa = Nearest(a), sb = Nearest(b);
            int start = Index(sa), goal = Index(sb);
            System.Array.Fill(cost, float.MaxValue);
            open.Clear();
            cost[start] = 0;
            from[start] = -1;
            open.Add((0, start));
            float Guess(int i) { float dx = i % W - goal % W, dz = i / W - goal / W; return Mathf.Sqrt(dx * dx + dz * dz); }
            bool found = false;
            while (open.Count > 0)
            {
                var top = open.Min;
                open.Remove(top);
                int c = top.i;
                if (c == goal) { found = true; break; }
                if (top.f > cost[c] + Guess(c) + .001f) continue;
                int cx = c % W, cz = c / W;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int x = cx + dx, z = cz + dz;
                        if (x < 0 || z < 0 || x >= W || z >= H || !grid[z * W + x]) continue;
                        if (dx != 0 && dz != 0 && (!grid[cz * W + x] || !grid[z * W + cx])) continue;
                        float next = cost[c] + (dx != 0 && dz != 0 ? 1.4142f : 1);
                        int n = z * W + x;
                        if (next >= cost[n] - .0001f) continue;
                        cost[n] = next;
                        from[n] = c;
                        open.Add((next + Guess(n), n));
                    }
            }
            if (!found) { path.Add(b); return; }
            var cells = new List<Vector3>();
            for (int i = goal; i >= 0; i = from[i]) cells.Add(Point(i, level));
            cells.Reverse();
            // Görüş çizgisi açık olan noktalar arasındaki köşeler atılır.
            var at = a;
            int k = 0;
            while (k < cells.Count - 1)
            {
                int far = k + 1;
                for (int j = cells.Count - 1; j > k + 1; j--) if (Clear(cells[k], cells[j], grid)) { far = j; break; }
                path.Add(cells[far]);
                k = far;
            }
            if (path.Count > 0 && grid[Index(b)]) path[path.Count - 1] = b; else path.Add(b);
        }

        static bool Clear(Vector3 a, Vector3 b, bool[] grid)
        {
            float d = Vector3.Distance(a, b);
            int n = Mathf.CeilToInt(d / .1f);
            for (int i = 1; i < n; i++) if (!grid[Index(Vector3.Lerp(a, b, (float)i / n))]) return false;
            return true;
        }

        internal static float Length(Vector3 from, List<Vector3> path)
        {
            float n = 0;
            foreach (var p in path) { n += Vector3.Distance(from, p); from = p; }
            return n;
        }
    }
}
