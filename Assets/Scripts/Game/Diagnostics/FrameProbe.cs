using System.Diagnostics;
using System.Text;
using UnityEngine;

namespace Okey.Game
{
    // Geliştirici ölçümü (-okeyFrameLog): uzun süren karelerde zamanın hangi işe gittiğini ve çöp toplamayı yazar.
    internal static class FrameProbe
    {
        public static bool On;
        static readonly string[] names = { "sunucu", "paket", "tahta", "arayuz", "kontrol" };
        static readonly double[] ms = new double[names.Length];
        static readonly Stopwatch watch = Stopwatch.StartNew();
        static int gcSeen, frames, slow;
        static double worst;

        public static long Start() => On ? watch.ElapsedTicks : 0;
        public static void Stop(int section, long started)
        {
            if (On) ms[section] += (watch.ElapsedTicks - started) * 1000.0 / Stopwatch.Frequency;
        }

        // Her karenin sonunda çağrılır.
        public static void EndFrame()
        {
            if (!On) return;
            frames++;
            float dt = Time.unscaledDeltaTime * 1000f;
            int gc = System.GC.CollectionCount(0);
            bool collected = gc != gcSeen;
            gcSeen = gc;
            if (dt > 33f && frames > 120)
            {
                slow++;
                worst = Mathf.Max((float)worst, dt);
                var sb = new StringBuilder($"OKEY kare {dt:0} ms{(collected ? " (GC)" : "")}:");
                for (int i = 0; i < names.Length; i++) if (ms[i] > .5) sb.Append($" {names[i]} {ms[i]:0.0}");
                UnityEngine.Debug.Log(sb.ToString());
            }
            if (frames % 600 == 0)
            {
                var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                int active = 0;
                var roots = new System.Collections.Generic.Dictionary<string, int>();
                foreach (var t in all)
                {
                    if (t.gameObject.activeInHierarchy) active++;
                    var r = t.root.name;
                    roots[r] = roots.TryGetValue(r, out int n) ? n + 1 : 1;
                }
                var top = new StringBuilder();
                foreach (var kv in System.Linq.Enumerable.Take(System.Linq.Enumerable.OrderByDescending(roots, k => k.Value), 4)) top.Append($" {kv.Key}={kv.Value}");
                UnityEngine.Debug.Log($"OKEY kare özeti: {frames} kare, {slow} yavaş, en kötü {worst:0} ms, GC {gc}, nesne {all.Length} (etkin {active}),{top} " +
                    $"bellek {UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / 1048576}MB");
                worst = 0; slow = 0;
            }
            System.Array.Clear(ms, 0, ms.Length);
        }
    }
}
