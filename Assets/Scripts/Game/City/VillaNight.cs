using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    /// <summary>
    /// Villanın iki eğlencesi: salondaki kuyruklu piyano (Türk Marşı ile Für Elise, notalar burada çalınır) ve havuz başındaki davet.
    /// Davette ekran kararmaz: konuklar terasa gelir, sohbet eder, dans eder; ev sahibi gidince dağılırlar.
    /// </summary>
    internal sealed class VillaNight : MonoBehaviour
    {
        const float Stay = 150;             // davet kaç saniye sürer
        CareerRunner runner;
        Transform live, lights;
        AudioSource piano, crowd;
        readonly List<Guest> guests = new();
        float until, hushAt;
        int tune;
        CareerState S => CareerMode.State;
        internal bool On => guests.Count > 0;
        internal int Guests => guests.Count;
        internal bool Playing => piano.isPlaying;

        sealed class Guest { public Folk F; public Vector3 At; public float Yaw, Beat, Delay; public bool Dances; public Transform Cup; }

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal void Begin(CareerRunner owner, Transform root)
        {
            (runner, live) = (owner, root);
            piano = KiraathanePeople.Source(Root(live, "Piyano sesi", P(4.6f, 1, -21.6f)).gameObject, 26);
            crowd = HouseSounds.Source(Root(live, "Davet sesi", P(9, 1.2f, -19)));
            HouseInteractable Touch(string name, Vector3 at, Vector3 size)
            {
                var t = Root(live, name, at).gameObject;
                var hit = t.AddComponent<BoxCollider>();
                hit.isTrigger = true;
                hit.size = size;
                return t.AddComponent<HouseInteractable>();
            }
            var keys = Touch("Piyano", P(4.6f, 1.05f, -20.86f), P(1.6f, .6f, .5f));
            keys.DynamicPrompt = () => piano.isPlaying ? "Çalmayı bırak" : tune == 0 ? "Piyanoda Türk Marşı'nı çal" : "Piyanoda Für Elise'yi çal";
            keys.Blocked = () => S.OwnsHome(HomeKind.Villa) ? null : "Piyano akortlu. Villayı alan çalar";
            keys.Use = Play;
            var call = Touch("Davet", P(-10.2f, 1.2f, -20.59f), P(.5f, .7f, 3));
            call.DynamicPrompt = () => $"Havuz başında davet ver  ·  {Interface.Cash(CareerState.PartyPrice)}";
            call.Blocked = () => On ? "Konuklar terasta" : S.CanParty(out var why) ? null : why;
            call.Hold = () => .8f;
            call.Use = Party;
            lights = Group(live, "Davet ışıkları", default);
            // Terasın üstünde iki sıra ampul; yalnız davette yanar.
            int[] hues = { 0xffd27a, 0xff8a6a, 0x8ad8ff, 0xb8f08a };
            foreach (float z in new[] { -11.6f, -22.6f })
                for (int i = 0; i < 17; i++)
                {
                    float u = i / 16f, x = 7.4f + 8.8f * u, y = 3.25f - .55f * 4 * u * (1 - u);
                    if (i > 0)
                    {
                        float v = (i - 1) / 16f;
                        Line(lights, P(7.4f + 8.8f * v, 3.31f - 2.2f * v * (1 - v), z), P(x, y + .06f, z), .018f, 0x20252b);
                    }
                    Ball(lights, P(x, y, z), Vector3.one * .10f, hues[i % 4], true);
                }
            Lamp(lights, P(12, 2.4f, -11.4f), 6, Rgb(0xffc98a), 9);
            Lamp(lights, P(12, 2.4f, -23), 6, Rgb(0x9fdcff), 9);
            lights.gameObject.SetActive(false);
        }

        void OnDestroy() => Clear();

        // ---------- Piyano ----------

        static readonly AudioClip[] tunes = new AudioClip[2];
        bool tuning;

        void Play()
        {
            if (piano.isPlaying) { piano.Stop(); return; }
            if (!tuning) StartCoroutine(Go());

            IEnumerator Go()
            {
                int n = tune;
                tuning = true;
                if (!tunes[n])
                {
                    // Notalar arkada çalınır, oyun takılmaz.
                    var work = Task.Run(() => PianoRoll.Render(n));
                    while (!work.IsCompleted) yield return null;
                    var c = AudioClip.Create(n == 0 ? "Türk Marşı" : "Für Elise", work.Result.Length, 1, PianoRoll.Rate, false);
                    c.SetData(work.Result, 0);
                    tunes[n] = c;
                }
                tuning = false;
                tune = 1 - n;
                piano.clip = tunes[n];
                piano.volume = .85f;
                piano.Play();
            }
        }

        // ---------- Davet ----------

        void Party()
        {
            if (!S.Party(out var why)) { runner.Ui.Toast(why); return; }
            runner.MoneyChanged();
            runner.Sky.Snap(S.Data.minute);
            CareerMode.Save();
            runner.Ui.Toast($"Konuklar geliyor. Komşular pencereden bakıyor: +{CareerState.PartyFame} ün.");
            Gather();
        }

        /// <summary>Konuklar terasa çıkar; üçü havuz başında dans eder.</summary>
        internal void Gather()
        {
            Clear();
            until = Time.time + Stay;
            lights.gameObject.SetActive(true);
            var places = new (float x, float z, float yaw, bool dance)[]
            {
                (8.1f, -14.2f, 40, false), (8.9f, -13.3f, 215, false), (8.0f, -20.4f, 100, false), (9.0f, -20.7f, -70, false),
                (10.4f, -23.4f, 20, true), (11.7f, -22.9f, -60, true), (12.9f, -23.6f, -20, true), (15.8f, -15.4f, -90, false), (15.8f, -18.4f, -70, false), (11.0f, -11.4f, 170, false)
            };
            for (int i = 0; i < places.Length; i++)
            {
                var (x, z, yaw, dance) = places[i];
                int seed = 311 + i * 37 + S.Data.day;
                var f = CityJobs.Resident(live, seed);
                if (f == null) continue;
                f.Frame.localPosition = P(x, .24f, z);
                f.Frame.localRotation = Quaternion.Euler(0, yaw, 0);
                f.Mood = 1;
                if (seed % 5 < 2) f.Evening(new[] { 0x23283a, 0x7a2438, 0x1f4a3c, 0x3a2f52 }[i % 4]);
                guests.Add(new Guest { F = f, At = P(x, .24f, z), Yaw = yaw, Beat = i * .7f, Delay = i * .35f, Dances = dance });
            }
            HouseSounds.Loop(crowd, HouseSounds.Cue.Murmur, .5f);
            hushAt = 0;
        }

        internal void Clear()
        {
            foreach (var g in guests) g.F.Free();
            guests.Clear();
            if (lights) lights.gameObject.SetActive(false);
            if (crowd) crowd.Stop();
        }

        void Update()
        {
            if (guests.Count == 0) return;
            var eye = HouseMode.Eye;
            if (Time.time > until || !eye || (eye.transform.position - live.position).sqrMagnitude > 50 * 50)
            {
                if (Time.time > until) runner.Ui.Toast("Konuklar teşekkür edip dağıldı.");
                Clear();
                return;
            }
            if (!piano.isPlaying && !tuning && !HouseHud.Paused && Time.time > hushAt) { hushAt = Time.time + 4; Play(); }
            float dt = Mathf.Min(Time.deltaTime, .05f);
            for (int i = 0; i < guests.Count; i++)
            {
                var g = guests[i];
                float t = Time.time * (g.Dances ? 2.6f : .7f) + g.Beat;
                if (g.Dances)
                {
                    // Yerinde salınan, kollarını kaldıran dans.
                    g.F.Frame.localPosition = g.At + P(.10f * Mathf.Sin(t), .035f * Mathf.Abs(Mathf.Sin(t)), 0);
                    g.F.Frame.localRotation = Quaternion.Euler(0, g.Yaw + 26 * Mathf.Sin(t * .5f), 0);
                    g.F.RightGoal = P(.42f, 1.42f + .22f * Mathf.Sin(t), .26f);
                    g.F.LeftGoal = P(-.42f, 1.42f - .22f * Mathf.Sin(t), .26f);
                }
                else
                {
                    g.F.Talking = Mathf.PerlinNoise(t * .35f, i * 3.1f) > .52f;
                    bool close = (eye.transform.position - g.F.Frame.position).sqrMagnitude < 2.6f * 2.6f;
                    g.F.Look = close ? eye.transform.position : guests[(i ^ 1) < guests.Count ? i ^ 1 : i].F.HeadTop;
                }
                g.F.Tick(dt, 0);
            }
        }
    }

    /// <summary>İki parçanın notaları ve piyano sesi. Mozart (1783) ve Beethoven (1810); telif süresi çoktan doldu.</summary>
    internal static class PianoRoll
    {
        internal const int Rate = 22050;

        // Nota adı, vuruş uzunluğu: "e5:1" gibi; "-" susar, "+" birlikte basar.
        const string MarchRight =
            "b4:1 a4:1 g#4:1 a4:1 c5:2 -:2 d5:1 c5:1 b4:1 c5:1 e5:2 -:2 f5:1 e5:1 d#5:1 e5:1 b5:1 a5:1 g#5:1 a5:1 b5:1 a5:1 g#5:1 a5:1 c6:4 " +
            "a5:2 c6:2 b5:2 f#5+a5:2 e5+g5:2 f#5+a5:2 b5:2 f#5+a5:2 e5+g5:2 f#5+a5:2 b5:2 f#5+a5:2 e5+g5:2 d#5+f#5:2 e5:4";
        const string MarchLeft =
            "-:4 a3:2 c4+e4:2 c4+e4:2 c4+e4:2 a3:2 c4+e4:2 c4+e4:2 c4+e4:2 a3:2 c4+e4:2 a3:2 c4+e4:2 a3:2 c4+e4:2 c4+e4:2 c4+e4:2 " +
            "e3:2 b3+e4:2 b3+e4:2 b3+e4:2 e3:2 b3+e4:2 b3+e4:2 b3+e4:2 e3:2 b3+e4:2 b2:2 b3:2 e3:4";
        const string EliseRight =
            "e5:1 d#5:1 e5:1 d#5:1 e5:1 b4:1 d5:1 c5:1 a4:2 -:1 c4:1 e4:1 a4:1 b4:2 -:1 e4:1 g#4:1 b4:1 c5:2 -:1 e4:1 e5:1 d#5:1 e5:1 d#5:1 e5:1 b4:1 d5:1 c5:1 " +
            "a4:2 -:1 c4:1 e4:1 a4:1 b4:2 -:1 e4:1 c5:1 b4:1 a4:4";
        const string EliseLeft =
            "-:8 a2:1 e3:1 a3:1 -:3 e2:1 e3:1 g#3:1 -:3 a2:1 e3:1 a3:1 -:3 -:6 a2:1 e3:1 a3:1 -:3 e2:1 e3:1 g#3:1 -:3 a2:1 e3:1 a3:2";

        /// <summary>0: Türk Marşı, 1: Für Elise. İkişer kez çalınır.</summary>
        internal static float[] Render(int tune)
        {
            var (right, left, step) = tune == 0 ? (MarchRight, MarchLeft, .122f) : (EliseRight, EliseLeft, .20f);
            float once = Mathf.Max(Length(right), Length(left)) * step;
            var data = new float[(int)(Rate * (once * 2 + 2.4f))];
            for (int k = 0; k < 2; k++)
            {
                Hand(data, right, k * once, step, .34f);
                Hand(data, left, k * once, step, .20f);
            }
            float peak = .01f;
            foreach (float v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int i = 0; i < data.Length; i++) data[i] *= .82f / peak;
            return data;
        }

        internal static float Length(string hand)
        {
            float n = 0;
            foreach (var w in hand.Split(' ')) n += w[^1] - '0';
            return n;
        }

        static void Hand(float[] data, string hand, float at, float step, float loud)
        {
            foreach (var w in hand.Split(' '))
            {
                int cut = w.IndexOf(':');
                float len = (w[cut + 1] - '0') * step;
                if (w[0] != '-') foreach (var name in w.Substring(0, cut).Split('+')) Strike(data, Pitch(name), at, len, loud);
                at += len;
            }
        }

        internal static float Pitch(string name)
        {
            int n = "c d ef g a b".IndexOf(name[0]);
            if (name[1] == '#') n++;
            int octave = name[^1] - '0';
            return 440 * Mathf.Pow(2, (n - 9) / 12f + octave - 4);
        }

        // Tel: üst sesler çabuk söner; tuş bırakılınca keçe susturur.
        static void Strike(float[] data, float hz, float at, float len, float loud)
        {
            int from = (int)(at * Rate), n = (int)(Mathf.Min(len + .28f, 1.6f) * Rate);
            float decay = 2.2f + hz / 420;
            for (int h = 1; h <= 5; h++)
            {
                float f = hz * h * Mathf.Sqrt(1 + .0004f * h * h);
                if (f > Rate * .45f) break;
                float amp = loud * (h == 1 ? 1 : .52f / h), fade = Mathf.Exp(-decay * (.6f + .4f * h) / Rate), env = amp;
                // Sinüs özyinelemeyle: her örnekte tek çarpma.
                float w = 2 * Mathf.PI * f / Rate, c = 2 * Mathf.Cos(w), a = 0, b = Mathf.Sin(w);
                int release = (int)(len * Rate);
                for (int i = 0; i < n && from + i < data.Length; i++)
                {
                    float soft = i < 90 ? i / 90f : 1;
                    if (i > release) soft *= Mathf.Exp(-(i - release) / (Rate * .07f));
                    data[from + i] += a * env * soft;
                    env *= fade;
                    float next = c * b - a;
                    (a, b) = (b, next);
                }
            }
        }
    }
}
