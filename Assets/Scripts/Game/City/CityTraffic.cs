using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // İki halkayı dolaşan arabalar: iç halka Çiçek Sokağı'ndan Çınaraltı'na, dış halka sahil yolundan Altın Cadde'ye döner; Bizim
    // Sokak'ta ikisi de güneye gider. Köşede yavaşlar, öndeki arabada, yayada ve motorda durur, uzun beklerse korna çalar;
    // iki halkanın birleştiği köşede dönen araba düz gidene yol verir.
    internal sealed class CityTraffic : MonoBehaviour
    {
        const float Fast = 8.2f, Bend = 4.4f, Round = 4.5f;

        sealed class Car
        {
            public Ring R;
            public bool Turning;
            public Transform T;
            public Transform[] Wheels;
            public GameObject Lamps;
            public AudioSource Hum;
            public float S, V, Waited, HonkAt, Length, Off;   // Off: kurucunun arabasından kaç metre gerideyiz
        }

        // Kapalı bir yol, mahallenin uzayında: köşeleri verilir, köşeler yayla yuvarlanır.
        internal sealed class Ring
        {
            readonly List<Vector3> path = new();
            readonly List<float> along = new();
            readonly List<bool> bends = new();
            internal readonly float Length;

            /// <summary>keep: o noktada arabanın yolun ortasından sağına ne kadar açılacağı.</summary>
            internal Ring(System.Func<Vector3, float> keep, params Vector3[] corners)
            {
                int m = corners.Length;
                for (int i = 0; i < m; i++)
                {
                    Vector3 a = corners[(i + m - 1) % m], c = corners[i], b = corners[(i + 1) % m], into = (c - a).normalized, away = (b - c).normalized;
                    for (int k = 0; k <= 8; k++)
                    {
                        // Köşede yay.
                        float t = k / 8f * 90 * Mathf.Deg2Rad;
                        path.Add(c - into * Round + away * Round + (into * Mathf.Sin(t) - away * Mathf.Cos(t)) * Round);
                        bends.Add(true);
                    }
                    Vector3 from = c + away * Round, to = b - away * Round;
                    int n = Mathf.CeilToInt((to - from).magnitude / 4);
                    for (int k = 1; k < n; k++) { path.Add(Vector3.Lerp(from, to, (float)k / n)); bends.Add(false); }
                }
                var line = path.ToArray();
                for (int i = 0; i < line.Length; i++)
                {
                    var ahead = (line[(i + 1) % line.Length] - line[(i + line.Length - 1) % line.Length]).normalized;
                    path[i] += Vector3.Cross(Vector3.up, ahead) * keep(line[i]);
                }
                for (int i = 0; i < path.Count; i++) { along.Add(Length); Length += Vector3.Distance(path[i], path[(i + 1) % path.Count]); }
            }

            internal Vector3 Sample(float s, out Vector3 dir, out bool bend)
            {
                s = Mathf.Repeat(s, Length);
                int i = along.BinarySearch(s);
                if (i < 0) i = ~i - 1;
                int j = (i + 1) % path.Count;
                float len = (j == 0 ? Length : along[j]) - along[i];
                dir = (path[j] - path[i]).normalized;
                bend = bends[i];
                return Vector3.Lerp(path[i], path[j], (s - along[i]) / Mathf.Max(.001f, len));
            }
        }

        readonly List<Car> cars = new();
        readonly List<(Vector3 at, float r)> stops = new();   // yolda durabilecek kişi ve araçlar, yarıçaplarıyla

        internal IEnumerable<Vector3> Spots { get { foreach (var c in cars) yield return c.T.localPosition; } }
        internal float Slowest { get { float s = 99; foreach (var c in cars) s = Mathf.Min(s, c.V); return s; } }

        internal static CityTraffic Current { get; private set; }
        /// <summary>Yarışta yol trafiğe kapanır; açılınca arabalar oyuncunun görmediği yerde döner.</summary>
        internal bool Open = true;
        void OnDestroy() { if (Current == this) Current = null; }

        internal static CityTraffic Begin(Transform root)
        {
            var t = Current = Shapes.Root(root, "Trafik").gameObject.AddComponent<CityTraffic>();
            float X(float x) => x - StreetBuilder.Offset.x;
            float home = X(RichCity.Home), west = X(RichCity.West) + 1.75f, east = X(RichCity.East), north = RichCity.North - 1.4f, south = RichCity.South, coast = RichCity.Coast;
            // Sağ şerit: park etmiş arabanın olduğu yerde yolun ortasına kayılır, karşıdan gelen motora yer kalır.
            static float Free(float v, float from, float to) => Mathf.SmoothStep(0, 1, (v - from) / 8) * Mathf.SmoothStep(0, 1, (to - v) / 8);
            float Keep(Vector3 p)
            {
                float own = 1 - Mathf.SmoothStep(0, 1, (Mathf.Abs(p.x - home) - 2) / 8), side = own * Mathf.Max(Free(p.z, 6, 200), Mathf.Max(Free(p.z, -71, -26), Free(p.z, -152, -82)));
                if (p.z > coast - 3) side = Mathf.Max(side, Mathf.Max(Free(p.x, X(-60), X(24)), Free(p.x, X(43), X(118))));
                if (p.z < south + 3 && p.x > home) side = Mathf.Max(side, Free(p.x, X(20), X(118)));
                return 1.3f * side;
            }
            t.Fill(new Ring(Keep, new(home, 0, north), new(home, 0, south), new(west, 0, south), new(west, 0, north)), .35f,
                (0xb8322a, CarStyle.Hatch, false), (0xf2b81c, CarStyle.Sedan, true), (0xdcdad2, CarStyle.Sedan, false), (0x2c4a6e, CarStyle.Hatch, false));
            t.Fill(new Ring(Keep, new(home, 0, coast), new(home, 0, south), new(east, 0, south), new(east, 0, coast)), .1f,
                (0x3a5a44, CarStyle.Sedan, false), (0x14161c, CarStyle.Sedan, false), (0xf2b81c, CarStyle.Sedan, true), (0xc87a2a, CarStyle.Hatch, false), (0xe9e4d8, CarStyle.Sport, false), (0x6a3a5a, CarStyle.Hatch, false));
            return t;
        }

        void Fill(Ring ring, float shift, params (int paint, CarStyle style, bool taxi)[] looks)
        {
            for (int i = 0; i < looks.Length; i++) Add(ring, looks[i].paint, looks[i].style, looks[i].taxi, ring.Length * (i + shift) / looks.Length);
        }

        void Add(Ring ring, int paint, CarStyle style, bool taxi, float at)
        {
            var g = Automobile(transform, default, 0, paint, style, taxi);
            var wheels = new List<Transform>();
            foreach (Transform t in g) if (t.name == "Tekerlek") wheels.Add(t);
            foreach (var c in g.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            StreetBuilder.SetLayer(g, StreetBuilder.Outside);
            // Sürücü: direksiyonda bir karaltı yeter, camlar koyudur.
            foreach (var w in wheels) Weld(w, 0);
            Weld(g, 0, wheels.ToArray());
            var hull = g.gameObject.AddComponent<BoxCollider>();
            hull.center = new Vector3(0, .72f, 0);
            hull.size = new Vector3(style == CarStyle.Sedan ? 4.6f : 3.8f, 1.35f, 1.8f);
            var rigid = g.gameObject.AddComponent<Rigidbody>();
            rigid.isKinematic = true;
            var lamps = Shapes.Root(g, "Farlar", new Vector3(2.0f, .68f, 0));
            lamps.localRotation = Quaternion.Euler(7, 90, 0);
            var l = lamps.gameObject.AddLight();
            l.type = LightType.Spot;
            l.intensity = 90;
            l.range = 22;
            l.spotAngle = 74;
            l.innerSpotAngle = 24;
            l.color = new Color(1, .95f, .84f);
            l.shadows = LightShadows.None;
            l.Only(1 << StreetBuilder.Outside | 1);
            lamps.gameObject.SetActive(false);
            var hum = CitySounds.Loop(g.gameObject, CitySounds.Engine(3), 34);
            hum.Play();
            cars.Add(new Car { R = ring, T = g, Wheels = wheels.ToArray(), Lamps = lamps.gameObject, Hum = hum, S = at, V = Fast, Length = hull.size.x });
            Place(cars[^1]);
        }

        bool Seen(Car c, Vector3 me)
        {
            bool on = c.T.gameObject.activeSelf;
            if (Open == on) return on;
            if (Open && (c.T.localPosition - me).sqrMagnitude < 60 * 60) return false;
            c.T.gameObject.SetActive(Open);
            if (Open) { c.V = 0; c.Hum.Play(); }
            return Open;
        }

        // ---------- Ortak dünya ----------

        internal string Where() { var t = ""; foreach (var c in cars) t += $"{c.S:F0}({c.Off:F1}) "; return t; }

        /// <summary>Kurucudan: her arabanın yoldaki yeri ve hızı.</summary>
        internal byte[] Pack()
        {
            var b = new byte[1 + cars.Count * 3];
            b[0] = (byte)TownTag.Cars;
            for (int i = 0; i < cars.Count; i++)
            {
                int s = Mathf.RoundToInt(cars[i].S * 20);
                (b[1 + i * 3], b[2 + i * 3], b[3 + i * 3]) = ((byte)s, (byte)(s >> 8), (byte)Mathf.Clamp(cars[i].V * 20, 0, 255));
            }
            return b;
        }

        internal void Follow(byte[] b)
        {
            if (b.Length != 1 + cars.Count * 3) return;
            for (int i = 0; i < cars.Count; i++)
            {
                var c = cars[i];
                float s = (b[1 + i * 3] | b[2 + i * 3] << 8) / 20f + b[3 + i * 3] / 20f * .05f, half = c.R.Length / 2;
                c.Off = Mathf.Repeat(s - c.S + half, c.R.Length) - half;
            }
        }

        // Aradaki fark hızla kapanır; çok açılmışsa araba görünmediği anda yerine geçer.
        float Pull(Car c, Vector3 me, float dt)
        {
            if (Mathf.Abs(c.Off) < .05f) return 0;
            if (Mathf.Abs(c.Off) > 25 && (c.T.localPosition - me).sqrMagnitude > 45 * 45 && (c.R.Sample(c.S + c.Off, out _, out _) - me).sqrMagnitude > 45 * 45)
            {
                c.S = Mathf.Repeat(c.S + c.Off, c.R.Length);
                c.Off = 0;
                return 0;
            }
            float by = Mathf.Clamp(c.Off * 1.5f, -6, 6) * dt;
            c.Off -= by;
            return by;
        }

        void Place(Car c)
        {
            c.T.localPosition = c.R.Sample(c.S, out _, out _);
            // Ön ve arka tekerin yolu ayrı izlenir: gövde köşede savrulmaz.
            Vector3 front = c.R.Sample(c.S + 1.3f, out _, out _), back = c.R.Sample(c.S - 1.3f, out _, out _);
            var d = front - back;
            c.T.localRotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90, 0);
        }

        // Öteki halkadan bir araba yolumuzun üstündeyse izin verilen hız: aynı yöne gidenin ardında durulur, dönen düz gidene yol verir.
        static float Beside(Car c, Car o)
        {
            var off = o.T.localPosition - c.T.localPosition;
            if (off.sqrMagnitude > 24 * 24) return Fast;
            bool same = Vector3.Dot(c.T.localRotation * Vector3.right, o.T.localRotation * Vector3.right) > .7f;
            if (!same && !(c.Turning && !o.Turning)) return Fast;
            for (float d = c.Length / 2; d < 18; d += .8f)
            {
                var p = c.R.Sample(c.S + d, out _, out _) - o.T.localPosition;
                p.y = 0;
                if (p.sqrMagnitude > 2.4f * 2.4f) continue;
                float gap = d - (c.Length + o.Length) / 2 - .6f;
                return gap <= 0 ? 0 : Mathf.Sqrt(2 * 3.2f * gap);
            }
            return Fast;
        }

        /// <summary>Verilen noktada, payıyla birlikte, yürüyen bir araba var mı?</summary>
        internal bool Near(Vector3 at, float room)
        {
            foreach (var c in cars)
            {
                if (!c.T.gameObject.activeSelf || (c.T.localPosition - at).sqrMagnitude > 200) continue;
                var p = c.T.InverseTransformPoint(transform.TransformPoint(at));
                if (Mathf.Abs(p.x) < c.Length / 2 + room && Mathf.Abs(p.z) < .4f + room) return true;
            }
            return false;
        }

        void Update()
        {
            if (CareerMode.AtTable) return;
            float dt = Mathf.Min(Time.deltaTime, .05f), hour = CareerMode.State.Data.minute / 60 % 24;
            bool dark = hour is < 7.4f or > 17.1f, quiet = KiraathanePeople.Quiet;
            stops.Clear();
            var me = HouseMode.Walker.transform.localPosition - StreetBuilder.Offset;
            const float Slim = 1.45f, Broad = 1.9f;
            if (Mathf.Abs(me.y) < 1.5f) stops.Add((me, Slim));
            if (CityRides.Current) foreach (var at in CityRides.Current.Mine) stops.Add((at, CityRides.Current.Machine.Car ? Broad : Slim));
            if (TownLife.On)
                foreach (var (_, a) in TownLife.Current.Seen)
                {
                    var at = a.Pose.At - StreetBuilder.Offset;
                    stops.Add((at, Slim));
                    if (a.Pose.Ride < 0 || !CareerState.RideModels[a.Pose.Ride].Car) continue;
                    var nose = Quaternion.Euler(0, a.Pose.Yaw, 0) * Vector3.forward * 1.8f;
                    foreach (int s in new[] { -1, 0, 1 }) stops.Add((at + nose * s, Broad));
                }
            if (CityWatch.Current) stops.AddRange(CityWatch.Current.Bodies); // devriye arabası ve barikatlar
            int mine = stops.Count;
            if (CityRides.Current) foreach (var (d, at) in CityRides.Current.Parked) stops.Add((at, CareerState.RideModels[d.model].Car ? 1.8f : Slim));
            foreach (var c in cars)
            {
                if (!Seen(c, me)) continue;
                float want = Fast;
                c.R.Sample(c.S + 3, out _, out c.Turning);
                for (float d = 0; d < 9; d += 3) { c.R.Sample(c.S + 2 + d, out _, out bool bend); if (bend) want = Mathf.Min(want, Bend + d * .3f); }
                // Öndeki araba.
                foreach (var o in cars)
                {
                    if (o == c || !o.T.gameObject.activeSelf) continue;
                    if (o.R != c.R) { want = Mathf.Min(want, Beside(c, o)); continue; }
                    float gap = Mathf.Repeat(o.S - c.S, c.R.Length) - (o.Length + c.Length) / 2 - 1.6f;
                    if (gap < 40) want = Mathf.Min(want, gap <= 0 ? 0 : Mathf.Sqrt(2 * 3.2f * gap));
                }
                // Yolun üstünde duran biri ya da araç.
                int blocker = -1;
                for (int i = 0; i < stops.Count; i++)
                {
                    if ((stops[i].at - c.T.localPosition).sqrMagnitude > 20 * 20) continue;
                    for (float d = c.Length / 2; d < 16; d += .8f)
                    {
                        var p = c.R.Sample(c.S + d, out _, out _) - stops[i].at;
                        p.y = 0;
                        if (p.sqrMagnitude > stops[i].r * stops[i].r) continue;
                        float gap = d - c.Length / 2 - 1.5f, limit = gap <= 0 ? 0 : Mathf.Sqrt(2 * 3.6f * gap);
                        if (limit < want) { want = limit; blocker = i; }
                        break;
                    }
                }
                c.V = Mathf.MoveTowards(c.V, want, dt * (want < c.V ? 8 : 2.6f));
                c.Waited = blocker >= 0 && c.V < .3f ? c.Waited + dt : 0;
                if (c.Waited > 2.2f && Time.time > c.HonkAt)
                {
                    c.HonkAt = Time.time + Random.Range(3.5f, 6);
                    if (!quiet) c.Hum.PlayOneShot(CitySounds.Horn(3), 2.2f);
                }
                if (c.Waited > 7 && blocker >= mine && !(TownLife.Shared && !TownLife.Current.Founder)) // ortak aracı yalnız kurucu çeker
                {
                    int i = mine;
                    foreach (var (d, _) in CityRides.Current.Parked)
                        if (i++ == blocker)
                        {
                            if (CityRides.Current.Idle(d) < 12) break; // sahibi daha yeni indi
                            c.R.Sample(c.S + 3, out var dir, out _);
                            CityRides.Current.Tow(d, Quaternion.Euler(0, 90, 0) * dir * 3.4f);
                            c.Waited = 0;
                            break;
                        }
                }
                float step = Mathf.Max(0, c.V * dt + Pull(c, me, dt));
                c.S = Mathf.Repeat(c.S + step, c.R.Length);
                Place(c);
                foreach (var w in c.Wheels) w.Rotate(0, (w.localPosition.z > 0 ? -1 : 1) * step / .32f * Mathf.Rad2Deg, 0, Space.Self);
                if (c.Lamps.activeSelf != dark) c.Lamps.SetActive(dark);
                c.Hum.volume = quiet ? 0 : (.10f + .10f * c.V / Fast) * KiraathanePeople.Volume;
                c.Hum.pitch = .75f + .55f * c.V / Fast;
            }
        }
    }
}
