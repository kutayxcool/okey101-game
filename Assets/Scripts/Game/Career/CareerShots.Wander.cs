using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Yürünebilirlik (-okeyCareerPart sehir:17): bütün semtler açıkken sokaktan başlayıp yarım metrelik adımlarla her yere yayılır.
    // Haritadaki yerlere, geçitlere, esnafa ve otuz taşa yürünerek varıldığını denetler; kuytu köşeleri dosyaya yazar.
    internal static partial class CareerShots
    {
        static readonly Dictionary<Vector2Int, float> ground = new();
        const float Pace = .5f;
        static Vector2Int Grid(float x, float z) => new(Mathf.RoundToInt(x / Pace), Mathf.RoundToInt(z / Pace));

        static IEnumerator Wander()
        {
            var opened = new List<GameObject>();
            foreach (Transform t in HouseMode.Root) if (!t.gameObject.activeSelf && t.name is "Çınaraltı Meydanı" or "Beylerbeyi" or "Risk - Rich" or "Fener Burnu" or "Meydan") { opened.Add(t.gameObject); t.gameObject.SetActive(true); }
            if (!CityCoast.Root.gameObject.activeSelf) { opened.Add(CityCoast.Root.gameObject); CityCoast.Root.gameObject.SetActive(true); }
            var body = HouseMode.Walker.GetComponent<CharacterController>();
            CityTraffic.Current.Open = false;
            yield return null;
            Physics.SyncTransforms();
            body.enabled = false;

            float street = Apartman.StreetY;
            var queue = new Queue<Vector2Int>();
            ground.Clear();
            var ramp = new HashSet<Vector2Int>();
            var first = Grid(RichCity.Home + 1, -70);
            ground[first] = 0;
            queue.Enqueue(first);
            Vector3 World(float x, float y, float z) => HouseMode.Root.TransformPoint(new Vector3(x, street + y, z));
            var began = Time.realtimeSinceStartup;
            int asked = 0;
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                float y = ground[c];
                foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                {
                    var n = c + d;
                    if (ground.ContainsKey(n)) continue;
                    float x = n.x * Pace, z = n.y * Pace;
                    if (x < -180 || x > 175 || z < -250 || z > 140) continue;
                    if (++asked % 20000 == 0) yield return null;
                    if (!Physics.Raycast(World(x, y + .75f, z), Vector3.down, out var hit, 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    float at = HouseMode.Root.InverseTransformPoint(hit.point).y - street;
                    // Düz yerde en çok bir basamak çıkılır; eğimde (merdivenin altı rampadır) daha çok.
                    bool slope = hit.normal.y < .995f;
                    if (hit.normal.y < .7f || Mathf.Abs(at - y) > (slope || ramp.Contains(c) ? .42f : .17f)) continue;
                    if (Physics.CheckCapsule(World(x, at + .46f, z), World(x, at + 1.5f, z), .27f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    ground[n] = at;
                    if (slope) ramp.Add(n);
                    queue.Enqueue(n);
                }
            }
            Debug.Log($"OKEY yürüyüş: {ground.Count} adım, {ground.Count * Pace * Pace:F0} m², {Time.realtimeSinceStartup - began:F1} sn");

            // Bir noktaya en yakın yürünen yer.
            (float far, Vector2Int cell) Closest(float x, float z, float reach)
            {
                var c = Grid(x, z);
                int n = Mathf.CeilToInt(reach / Pace);
                float best = float.MaxValue;
                Vector2Int spot = default;
                for (int i = -n; i <= n; i++) for (int j = -n; j <= n; j++)
                {
                    var k = c + new Vector2Int(i, j);
                    float d = new Vector2(k.x * Pace - x, k.y * Pace - z).magnitude;
                    if (d < best && ground.ContainsKey(k)) (best, spot) = (d, k);
                }
                return (best, spot);
            }
            foreach (var spot in RichCity.Spots) Check(Closest(spot.X, spot.Z, 6).far < 5, $"{spot.Name} yürüyerek varılıyor ({Closest(spot.X, spot.Z, 9).far:F1} m)");
            foreach (var r in RichCity.Roads)
            {
                var (a, b) = (RichCity.Nodes[r.A], RichCity.Nodes[r.B]);
                int n = Mathf.CeilToInt(new Vector2(a.x - b.x, a.z - b.z).magnitude / 3), bad = 0;
                string where = "";
                for (int i = 0; i <= n; i++)
                {
                    float x = Mathf.Lerp(a.x, b.x, i / (float)n), z = Mathf.Lerp(a.z, b.z, i / (float)n);
                    if (Closest(x, z, 3).far > 2.4f) { bad++; where += $" ({x:F0},{z:F0})"; }
                }
                Check(bad == 0, $"{r.Name} {r.A}-{r.B} yürünüyor{where}");
            }
            foreach (var p in CityPets.List) Check(Closest(p.x, p.z, 3).far < 1, $"{p.name} yanına varılıyor ({Closest(p.x, p.z, 5).far:F1} m)");
            foreach (string who in new[] { "Kuyumcu Narin", "Halıcı Şevket", "Aktar Safiye", "Lokumcu Hamdi", "Antikacı Yakup", "Hurdacı Zeliha", "Bekçi Halit", "Fırıncı Emine", "Berber Rıfat", "Turşucu Nuri", "Sahaf Münir", "Simitçi Hasan", "Reis İdris", "Midyeci Cabbar", "Dondurmacı Ferit", "Çaycı Nazlı" })
            {
                var g = HouseMode.Root.GetComponentsInChildren<HouseInteractable>(true).FirstOrDefault(o => o.name == who);
                Check(g, who + " yerinde");
                if (!g) continue;
                var p = HouseMode.Root.InverseTransformPoint(g.transform.position);
                Check(Closest(p.x, p.z, 4).far < (who == "Reis İdris" ? 2.9f : 2.1f), $"{who} yanına varılıyor ({Closest(p.x, p.z, 5).far:F1} m)");
            }
            for (int i = 0; i < CareerState.StoneCount; i++)
            {
                var p = CityStones.Current.Seat(i);
                bool seen = false;
                for (int a = -4; a <= 4 && !seen; a++) for (int b = -4; b <= 4 && !seen; b++)
                {
                    var c = Grid(p.x, p.z) + new Vector2Int(a, b);
                    if (!ground.TryGetValue(c, out float y)) continue;
                    var eye = World(c.x * Pace, y + 1.65f, c.y * Pace);
                    var goal = HouseMode.Root.TransformPoint(p) + Vector3.up * .18f;
                    seen = (goal - eye).magnitude < 2.2f && !Physics.Raycast(eye, goal - eye, (goal - eye).magnitude - .1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                }
                // 17 numara villanın kapısının ardındadır, kapılar taramada açılmaz; 14 kulenin tepesindedir, tarama üst üste iki kat göremez (sehir:18 çıkar).
                if (i != 17 && i != 14) Check(seen, $"taş {i} ({CityStones.Spots[i].Hint}) alınabiliyor {p.x:F1} {p.y - street:F2} {p.z:F1}");
            }
            // Kuytular: çevresinin çoğu kapalı, yolun ortasından uzak yürünen köşeler; bölge bölge en iyileri.
            var nooks = new List<(float score, Vector2Int c)>();
            foreach (var (c, y) in ground)
            {
                int wall = 0;
                for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) if (!ground.ContainsKey(c + new Vector2Int(i, j))) wall++;
                RichCity.Nearest(c.x * Pace, c.y * Pace, out float x, out float z);
                float off = new Vector2(x - c.x * Pace, z - c.y * Pace).magnitude;
                if (wall >= 11 && wall <= 20) nooks.Add((wall + Mathf.Min(off, 25) * .5f + y * 2, c));
            }
            var taken = new List<Vector2Int>();
            var lines = new List<string>();
            foreach (var (score, c) in nooks.OrderByDescending(o => o.score))
            {
                if (taken.Any(t => (t - c).magnitude * Pace < 14)) continue;
                taken.Add(c);
                lines.Add($"{score:F1}\t{c.x * Pace:F1}\t{ground[c]:F2}\t{c.y * Pace:F1}\t{RichCity.NameAt(c.x * Pace, c.y * Pace)}");
                if (taken.Count >= 160) break;
            }
            File.WriteAllLines(Path.Combine(folder, "kuytu.txt"), lines);
            // Yürünen yerin haritası: her hücre bir nokta.
            var map = new Texture2D(710, 780, TextureFormat.RGB24, false);
            var ink = new Color32[710 * 780];
            for (int i = 0; i < ink.Length; i++) ink[i] = new Color32(20, 24, 30, 255);
            foreach (var (c, y) in ground)
            {
                int px = c.x + 360, py = c.y + 500;
                if (px >= 0 && px < 710 && py >= 0 && py < 780) ink[py * 710 + px] = Color.Lerp(new Color(.45f, .6f, .75f), new Color(1, .75f, .2f), Mathf.Clamp01((y + .2f) / 3));
            }
            foreach (var c in taken) for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { int px = c.x + 360 + i, py = c.y + 500 + j; if (px >= 0 && px < 710 && py >= 0 && py < 780) ink[py * 710 + px] = new Color32(255, 60, 60, 255); }
            map.SetPixels32(ink);
            File.WriteAllBytes(Path.Combine(folder, "yuruyus.png"), map.EncodeToPNG());
            body.enabled = true;
            CityTraffic.Current.Open = true;
            foreach (var g in opened) g.SetActive(false);
        }
    }
}
