using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Şehre dağılmış otuz kayıp okey taşı: yanına yaklaşınca parlar ve çınlar, E ile alınır. Yerin yüksekliği ilk yaklaşmada
    /// altındaki yüzeyden bulunur; ipucunu Antikacı Yakup satar.
    /// </summary>
    internal sealed partial class CityStones : MonoBehaviour
    {
        const float Near = 45, Hear = 9;
        internal static CityStones Current { get; private set; }

        sealed class Stone { public Transform At, Tile, Star; public Renderer[] Shine; public bool Set, Gone; }
        readonly Stone[] stones = new Stone[CareerState.StoneCount];
        CareerRunner runner;
        AudioSource voice;
        float scan, ring;
        static CareerState S => CareerMode.State;

        internal static float Off(int i, Vector3 at) => new Vector2(Spots[i].x - at.x, Spots[i].z - at.z).magnitude;
        /// <summary>Takımdaki taşı: 7 ile 104 aralarında asal olduğundan otuzu da ayrıdır.</summary>
        internal static Okey.Core.Face Face(int i) => new Tile(i * 7 % 104).Printed.Value;
        static readonly string[] hues = { "Kırmızı", "Sarı", "Mavi", "Siyah" };
        internal static string Name(int i) { var t = Face(i); return $"{Lang.T(hues[(int)t.Color])} {t.Number}"; }

        internal static void Begin(Transform root, CareerRunner runner)
        {
            var me = Group(root, "Kayıp taşlar", new Vector3(-StreetBuilder.Offset.x, 0, 0)).gameObject.AddComponent<CityStones>();
            me.runner = runner;
            Current = me;
            for (int i = 0; i < Spots.Length; i++) me.stones[i] = me.Make(i);
            // Ses kendi nesnesinde gezer; taşların bağlı olduğu düğüm yerinden oynamaz.
            me.voice = CitySounds.Loop(Group(me.transform, "Çınlama", Vector3.zero).gameObject, null, Hear + 3);
            me.voice.loop = false;
            StreetBuilder.SetLayer(me.transform, StreetBuilder.Outside);
        }

        Stone Make(int i)
        {
            int k = i;
            var g = Group(transform, "Kayıp taş", new Vector3(Spots[i].x, Spots[i].y, Spots[i].z), i * 77 % 360);
            var tile = Tiles.Make(g, new Vector3(0, .115f, 0), i * 7 % 104, .16f);
            tile.localRotation = Quaternion.Euler(-12, 180, 0);
            // Işıltı: çaprazlama dört ince ışın, kameraya döner.
            var star = Shapes.Root(g, "Işıltı", new Vector3(0, .30f, 0));
            foreach (int a in new[] { 0, 45, 90, 135 })
            {
                var ray = Box(star, default, new Vector3(a % 90 == 0 ? .34f : .18f, .012f, .012f), 0xfff2b8);
                ray.GetComponent<Renderer>().sharedMaterial = Paint(0xffe9a0, true);
                ray.localEulerAngles = new Vector3(0, 0, a);
                if (ray.TryGetComponent<Collider>(out var c)) Destroy(c);
            }
            var box = g.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0, .16f, 0);
            box.size = new Vector3(.42f, .42f, .42f);
            var act = g.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = "Kayıp okey taşını al";
            act.Use = () => Take(k);
            g.gameObject.SetActive(false);
            return new Stone { At = g, Tile = tile, Star = star, Shine = star.GetComponentsInChildren<Renderer>() };
        }

        void Take(int i)
        {
            int pay = S.FindStone(i);
            if (pay == 0) return;
            stones[i].At.gameObject.SetActive(false);
            int n = S.Stones;
            ScreenSound.Play(n % 5 == 0 ? "kazan2" : "kazan1", .8f);
            if (CityMap.GoalName == "Kayıp taş") CityMap.Forget();
            runner.MoneyChanged();
            CareerMode.Save();
            runner.Ui.Toast(n == CareerState.StoneCount ? $"Takım tamam! Otuz taşın hepsi sende: {Interface.Cash(pay)}." : $"Kayıp taş {Name(i)}: {n}/{CareerState.StoneCount}  ·  {Interface.Cash(pay)}");
        }

        /// <summary>Taşın durduğu yer, evin yerelinde; bütün düzen açıkken (deneme) hemen oturtur.</summary>
        internal Vector3 Seat(int i)
        {
            var s = stones[i];
            if (!s.Set) Settle(i, s);
            return HouseMode.Root.InverseTransformPoint(s.At.position);
        }
        internal bool Shown(int i) => stones[i].At.gameObject.activeSelf;

        // Taş altındaki yüzeye oturur: bank, basamak, sandık ya da kaldırım.
        void Settle(int i, Stone s)
        {
            var from = transform.TransformPoint(new Vector3(Spots[i].x, Spots[i].y + .5f, Spots[i].z));
            if (Physics.Raycast(from, Vector3.down, out var hit, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) s.At.position = hit.point;
            s.Set = true;
        }

        void Update()
        {
            if (S == null || !HouseMode.Walker) return;
            var me = HouseMode.Root.InverseTransformPoint(HouseMode.Eye.transform.position);
            if (Time.time > scan)
            {
                scan = Time.time + .4f;
                for (int i = 0; i < Spots.Length; i++)
                {
                    var s = stones[i];
                    bool on = !S.HasStone(i) && Off(i, me) < Near && Mathf.Abs(me.y - Apartman.StreetY - Spots[i].y) < 14;
                    if (on && !s.Set) Settle(i, s);
                    if (s.At.gameObject.activeSelf != on) s.At.gameObject.SetActive(on);
                }
            }
            var eye = HouseMode.Eye.transform.position;
            int close = -1;
            float best = Hear;
            for (int i = 0; i < Spots.Length; i++)
            {
                var s = stones[i];
                if (!s.At.gameObject.activeSelf) continue;
                float far = (s.At.position - eye).magnitude, beat = Time.time * 2.1f + i * 1.7f;
                s.Star.rotation = Quaternion.LookRotation(s.Star.position - eye) * Quaternion.Euler(0, 0, Time.time * 40);
                s.Star.localScale = Vector3.one * (Mathf.Max(0, Mathf.Sin(beat)) * Mathf.Clamp(far / 6, .7f, 2.2f) + .001f);
                Tiles.Glow(s.Tile, .25f + .25f * Mathf.Sin(beat));
                if (far < best) (best, close) = (far, i);
            }
            if (close < 0 || Time.time < ring || KiraathanePeople.Quiet) return;
            ring = Time.time + Mathf.Lerp(1.1f, 2.8f, best / Hear);
            Ring(close);
        }

        internal void Ring(int i)
        {
            voice.transform.position = stones[i].At.position;
            voice.PlayOneShot(CitySounds.Glint, .5f * KiraathanePeople.Volume);
        }
    }

    /// <summary>
    /// Geri dönüşüm: her gün kaldırımlarda kırk boş şişe ve kutu. Çuvala girer, Depolar'daki Zeliha'ya satılır.
    /// Yerler günün sayısından üretilir; ilk yaklaşmada boş bir köşeye oturur.
    /// </summary>
    internal sealed class CityBottles : MonoBehaviour
    {
        internal static CityBottles Current { get; private set; }
        readonly Transform[] at = new Transform[CareerState.BottleSpots];
        readonly bool[] set = new bool[CareerState.BottleSpots];
        CareerRunner runner;
        int day = -1;
        float scan;
        static CareerState S => CareerMode.State;

        internal static void Begin(Transform root, CareerRunner runner)
        {
            var me = Group(root, "Boş şişeler", new Vector3(-StreetBuilder.Offset.x, 0, 0)).gameObject.AddComponent<CityBottles>();
            me.runner = runner;
            Current = me;
            for (int i = 0; i < me.at.Length; i++) me.at[i] = me.Make(i);
            StreetBuilder.SetLayer(me.transform, StreetBuilder.Outside);
        }

        Transform Make(int i)
        {
            int k = i;
            var g = Group(transform, "Boş şişe", default);
            switch (i % 4)
            {
                case 0: Bottle(0, 0, 0x2f7a46); Bottle(.13f, .05f, 0x7a4a20); break;
                case 1: Can(0, 0, 0xc8342c); Can(.12f, -.06f, 0x2c62b0); break;
                case 2: Bottle(0, 0, 0x8fc4d8); break;
                default: Can(0, 0, 0xe0a81c); Bottle(-.13f, .06f, 0x2f7a46); break;
            }
            foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
            var box = g.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0, .16f, 0);
            box.size = new Vector3(.5f, .4f, .4f);
            var act = g.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => $"Boş şişeyi al  ·  çuval {S.Bazaar.bottles}/{CareerState.BottleBag}";
            act.Blocked = () => S.Bazaar.bottles >= CareerState.BottleBag ? "Çuval doldu: Depolar'da Zeliha alır" : null;
            act.Use = () =>
            {
                if (!S.TakeBottle(k)) return;
                g.gameObject.SetActive(false);
                ScreenSound.Play("klik", .7f);
                if (S.Bazaar.bottles == 1) runner.Ui.Toast("Şişe çuvalda. Dolunca Depolar'daki Zeliha'ya götür.");
                else if (S.Bazaar.bottles == CareerState.BottleBag) { CareerMode.Save(); runner.Ui.Toast("Çuval doldu: Zeliha dolu çuvala fazlasını verir."); }
            };
            g.gameObject.SetActive(false);
            return g;

            void Bottle(float x, float z, int rgb)
            {
                Disc(g, new Vector3(x, .11f, z), .085f, .22f, rgb);
                Disc(g, new Vector3(x, .26f, z), .038f, .10f, rgb);
                Disc(g, new Vector3(x, .12f, z), .088f, .09f, 0xf0ead8);
            }
            void Can(float x, float z, int rgb)
            {
                Disc(g, new Vector3(x, .075f, z), .085f, .15f, rgb);
                Disc(g, new Vector3(x, .152f, z), .074f, .008f, 0xc8ccd0);
            }
        }

        // Bir yolun kaldırımında, duvara yakın bir yer. Yol ve uzaklık günün sayısından gelir.
        static Vector3 Pick(int i, int turn)
        {
            var dice = new System.Random(S.Data.day * 977 + i * 31 + turn * 7 + 5);
            var roads = RichCity.Roads;
            float all = 0;
            foreach (var r in roads) all += Long(r);
            // Şişeler yollara uzunluklarına göre eşit aralıkla dağılır.
            float d = (i + (float)dice.NextDouble()) * all / CareerState.BottleSpots % all;
            foreach (var r in roads)
            {
                float n = Long(r);
                if (d > n) { d -= n; continue; }
                var (a, b) = (RichCity.Nodes[r.A], RichCity.Nodes[r.B]);
                float t = d / n, dx = (b.x - a.x) / n, dz = (b.z - a.z) / n, side = (dice.Next(2) * 2 - 1) * (r.Half > 0 ? r.Half + 1.3f + .5f * (float)dice.NextDouble() : 1.5f);
                return new Vector3(Mathf.Lerp(a.x, b.x, t) - dz * side, 0, Mathf.Lerp(a.z, b.z, t) + dx * side);
            }
            return default;
            static float Long(RichCity.Road r) { var (a, b) = (RichCity.Nodes[r.A], RichCity.Nodes[r.B]); return new Vector2(a.x - b.x, a.z - b.z).magnitude; }
        }

        internal Vector3 Seat(int i) => HouseMode.Root.InverseTransformPoint(at[i].position);
        internal bool Shown(int i) => at[i].gameObject.activeSelf;

        void Update()
        {
            if (S == null || Time.time < scan || !HouseMode.Walker) return;
            scan = Time.time + .5f;
            if (day != S.Data.day)
            {
                day = S.Data.day;
                for (int i = 0; i < at.Length; i++)
                {
                    set[i] = false;
                    var p = Pick(i, 0);
                    at[i].localPosition = p;
                    at[i].gameObject.SetActive(false);
                }
            }
            var me = HouseMode.Root.InverseTransformPoint(HouseMode.Eye.transform.position);
            for (int i = 0; i < at.Length; i++)
            {
                var p = at[i].localPosition;
                bool on = S.BottleAt(i) && new Vector2(p.x - me.x, p.z - me.z).magnitude < 42 && me.y < Apartman.StreetY + 22;
                if (on && !set[i]) on = Settle(i);
                if (at[i].gameObject.activeSelf != on) at[i].gameObject.SetActive(on);
            }
        }

        // Üstü boş, düz ve yola yakın yükseklikte bir yer bulana dek on kez dener.
        bool Settle(int i)
        {
            for (int turn = 0; turn < 10; turn++)
            {
                var spot = Pick(i, turn);
                float high = CityHill.Over(spot + Vector3.up * Apartman.StreetY) ? CityHill.High(spot.x, spot.z) : 0; // yokuşun halkası ve meydanı
                var from = transform.TransformPoint(spot + new Vector3(0, high + 2.2f, 0));
                if (!Physics.Raycast(from, Vector3.down, out var hit, 3, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                float y = HouseMode.Root.InverseTransformPoint(hit.point).y - Apartman.StreetY - high;
                if (y < -.1f || y > .3f || hit.normal.y < .95f || Physics.CheckSphere(hit.point + Vector3.up * .45f, .3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                at[i].position = hit.point;
                at[i].localRotation = Quaternion.Euler(0, i * 53 % 360, 0);
                set[i] = true;
                return true;
            }
            return false;
        }
    }
}
