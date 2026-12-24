using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Halkayı saat yönünde dolaşan arabalar: köşede yavaşlar, öndeki arabada, yayada ve motorda durur, uzun beklerse korna çalar.
    internal sealed class CityTraffic : MonoBehaviour
    {
        const float Fast = 8.2f, Bend = 4.4f, Round = 4.5f;

        sealed class Car
        {
            public Transform T;
            public Transform[] Wheels;
            public GameObject Lamps;
            public AudioSource Hum;
            public float S, V, Waited, HonkAt, Length;
        }

        readonly List<Car> cars = new();
        readonly List<Vector3> path = new();
        readonly List<float> along = new();
        readonly List<bool> bends = new();
        readonly List<Vector3> stops = new();
        float length;

        internal IEnumerable<Vector3> Spots { get { foreach (var c in cars) yield return c.T.localPosition; } }
        internal float Slowest { get { float s = 99; foreach (var c in cars) s = Mathf.Min(s, c.V); return s; } }

        internal static CityTraffic Begin(Transform root)
        {
            var t = Shapes.Root(root, "Trafik").gameObject.AddComponent<CityTraffic>();
            t.Lay();
            var looks = new[] { (0xb8322a, CarStyle.Hatch, false), (0xf2b81c, CarStyle.Sedan, true), (0xdcdad2, CarStyle.Sedan, false), (0x2c4a6e, CarStyle.Hatch, false), (0x3a5a44, CarStyle.Sedan, false) };
            for (int i = 0; i < looks.Length; i++) t.Add(looks[i].Item1, looks[i].Item2, looks[i].Item3, t.length * (i + .35f) / looks.Length);
            return t;
        }

        // Yol: dört düz ve dört yuvarlak köşe, mahallenin uzayında.
        void Lay()
        {
            float east = RichCity.Home - StreetBuilder.Offset.x, west = RichCity.West - StreetBuilder.Offset.x + 1.75f, north = RichCity.North - 1.4f, south = RichCity.South;
            var corners = new[] { new Vector3(east, 0, north), new Vector3(east, 0, south), new Vector3(west, 0, south), new Vector3(west, 0, north) };
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = corners[(i + 3) % 4], c = corners[i], b = corners[(i + 1) % 4], into = (c - a).normalized, away = (b - c).normalized;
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
            for (int i = 0; i < path.Count; i++) { along.Add(length); length += Vector3.Distance(path[i], path[(i + 1) % path.Count]); }
        }

        Vector3 Sample(float s, out Vector3 dir, out bool bend)
        {
            s = Mathf.Repeat(s, length);
            int i = along.BinarySearch(s);
            if (i < 0) i = ~i - 1;
            int j = (i + 1) % path.Count;
            float len = (j == 0 ? length : along[j]) - along[i];
            dir = (path[j] - path[i]).normalized;
            bend = bends[i];
            return Vector3.Lerp(path[i], path[j], (s - along[i]) / Mathf.Max(.001f, len));
        }

        void Add(int paint, CarStyle style, bool taxi, float at)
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
            cars.Add(new Car { T = g, Wheels = wheels.ToArray(), Lamps = lamps.gameObject, Hum = hum, S = at, V = Fast, Length = hull.size.x });
            Place(cars[^1]);
        }

        void Place(Car c)
        {
            c.T.localPosition = Sample(c.S, out _, out _);
            // Ön ve arka tekerin yolu ayrı izlenir: gövde köşede savrulmaz.
            Vector3 front = Sample(c.S + 1.3f, out _, out _), back = Sample(c.S - 1.3f, out _, out _);
            var d = front - back;
            c.T.localRotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90, 0);
        }

        void Update()
        {
            if (CareerMode.AtTable) return;
            float dt = Mathf.Min(Time.deltaTime, .05f), hour = CareerMode.State.Data.minute / 60 % 24;
            bool dark = hour is < 7.4f or > 17.1f, quiet = KiraathanePeople.Quiet;
            stops.Clear();
            var me = HouseMode.Walker.transform.localPosition - StreetBuilder.Offset;
            if (Mathf.Abs(me.y) < 1.5f) stops.Add(me);
            if (TownLife.On) foreach (var (_, a) in TownLife.Current.Seen) stops.Add(a.Pose.At - StreetBuilder.Offset);
            int mine = stops.Count;
            if (CityRides.Current) foreach (var (_, at) in CityRides.Current.Parked) stops.Add(at);
            foreach (var c in cars)
            {
                float want = Fast;
                for (float d = 0; d < 9; d += 3) { Sample(c.S + 2 + d, out _, out bool bend); if (bend) want = Mathf.Min(want, Bend + d * .3f); }
                // Öndeki araba.
                foreach (var o in cars)
                {
                    if (o == c) continue;
                    float gap = Mathf.Repeat(o.S - c.S, length) - (o.Length + c.Length) / 2 - 1.6f;
                    if (gap < 40) want = Mathf.Min(want, gap <= 0 ? 0 : Mathf.Sqrt(2 * 3.2f * gap));
                }
                // Yolun üstünde duran biri ya da motor.
                int blocker = -1;
                for (int i = 0; i < stops.Count; i++)
                {
                    if ((stops[i] - c.T.localPosition).sqrMagnitude > 20 * 20) continue;
                    for (float d = c.Length / 2; d < 16; d += .8f)
                    {
                        var p = Sample(c.S + d, out _, out _) - stops[i];
                        p.y = 0;
                        if (p.sqrMagnitude > 1.45f * 1.45f) continue;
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
                if (c.Waited > 7 && blocker >= mine)
                {
                    int i = mine;
                    foreach (var (d, _) in CityRides.Current.Parked)
                        if (i++ == blocker) { Sample(c.S + 3, out var dir, out _); CityRides.Current.Tow(d, Quaternion.Euler(0, 90, 0) * dir * 3.4f); break; }
                    c.Waited = 0;
                }
                float step = c.V * dt;
                c.S = Mathf.Repeat(c.S + step, length);
                Place(c);
                foreach (var w in c.Wheels) w.Rotate(0, (w.localPosition.z > 0 ? -1 : 1) * step / .32f * Mathf.Rad2Deg, 0, Space.Self);
                if (c.Lamps.activeSelf != dark) c.Lamps.SetActive(dark);
                c.Hum.volume = quiet ? 0 : (.10f + .10f * c.V / Fast) * KiraathanePeople.Volume;
                c.Hum.pitch = .75f + .55f * c.V / Fast;
            }
        }
    }
}
