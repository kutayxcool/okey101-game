using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Mekânların yol bulması: 25 cm'lik ızgara, iki kat ve aradaki merdivenler. Neresinin açık olduğunu mekân söyler.
    internal abstract class GridNav
    {
        protected const float Cell = .25f;
        readonly float X0, Z0, up;
        readonly int W, H;
        readonly bool[][] free;
        readonly float[] cost;
        readonly int[] from;

        protected GridNav(float x0, float z0, int w, int h, float upper)
        {
            (X0, Z0, W, H, up) = (x0, z0, w, h, upper);
            free = new[] { new bool[W * H], new bool[W * H] };
            cost = new float[W * H];
            from = new int[W * H];
        }

        /// <summary>Duvar ve sabit eşya bakımından geçilebilir mi?</summary>
        protected abstract bool Open(int level, float x, float z);
        /// <summary>Katlar arası geçiş: girilecek yer, merdiven boyunca noktalar, çıkılacak yer.</summary>
        protected abstract List<Vector3> Stairs(Vector3 a, Vector3 b);

        protected void Scan(IEnumerable<DecorBody> bodies)
        {
            for (int l = 0; l < 2; l++)
                for (int j = 0; j < H; j++)
                    for (int i = 0; i < W; i++) free[l][j * W + i] = Open(l, X0 + (i + .5f) * Cell, Z0 + (j + .5f) * Cell);
            foreach (var body in bodies)
            {
                var good = DecorShop.Items[body.Item.id];
                if (good.Mount != DecorMount.Floor || body.Item.level > 1) continue; // gizli katta kimse yol aramaz
                bool table = DecorShop.IsTable(body.Item.id);
                float hw = table ? .64f : good.Wide / 2 + .14f, hd = table ? .64f : good.Deep / 2 + .14f, reach = Mathf.Max(hw, hd) * 1.5f + .4f;
                var back = Quaternion.Euler(0, -body.Item.yaw, 0);
                var grid = free[body.Item.level];
                int cx = (int)((body.Item.x - X0) / Cell), cz = (int)((body.Item.z - Z0) / Cell), n = Mathf.CeilToInt(reach / Cell) + 1;
                for (int j = Mathf.Max(0, cz - n); j <= Mathf.Min(H - 1, cz + n); j++)
                    for (int i = Mathf.Max(0, cx - n); i <= Mathf.Min(W - 1, cx + n); i++)
                    {
                        var d = new Vector3(X0 + (i + .5f) * Cell - body.Item.x, 0, Z0 + (j + .5f) * Cell - body.Item.z);
                        if (Mathf.Abs(d.x) > reach || Mathf.Abs(d.z) > reach) continue;
                        d = back * d;
                        float ax = Mathf.Abs(d.x), az = Mathf.Abs(d.z);
                        if (ax < hw && az < hd || table && (ax < .34f && az < 1.06f || az < .34f && ax < 1.06f)) grid[j * W + i] = false;
                    }
            }
        }

        int Level(Vector3 p) => p.y > up * .5f ? 1 : 0;
        int Index(Vector3 p) => Mathf.Clamp((int)((p.z - Z0) / Cell), 0, H - 1) * W + Mathf.Clamp((int)((p.x - X0) / Cell), 0, W - 1);
        Vector3 Point(int i, int level) => new(X0 + (i % W + .5f) * Cell, level * up, Z0 + (i / W + .5f) * Cell);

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
            var way = Stairs(a, b);
            Search(a, way[0], la, path);
            path.AddRange(way);
            Search(way[^1], b, lb, path);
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

        bool Clear(Vector3 a, Vector3 b, bool[] grid)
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
