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
    /// Sahil kordonu: iskeleyle Boğaz Caddesi'nin ucu arasındaki yürüyüş yolu. Simitçi, balık ekmek teknesi, midyeci, dondurmacı ve çay bahçesi;
    /// parkta büyük harfler, dürbün, uçurtmacı, kedi evi ve martılar. Yerel uzay R'nin x ile z'sidir, zemin sıfırdır.
    /// </summary>
    internal static partial class CityQuay
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        internal static Vector3 There(float x, float y, float z) => new(x, Apartman.StreetY + y, z);
        const float Edge = RichCity.Coast + 9, Walk = .12f;

        internal static void Build(Transform root, Transform statik, Transform lamps, CareerRunner runner)
        {
            var at = P(-StreetBuilder.Offset.x, 0, 0);
            var s = Group(statik, "Sahil kordonu", at);
            var night = Group(lamps, "Kordon ışıkları", at);
            var live = Group(root, "Sahil kordonu canlı", at);
            var ui = runner.Ui;
            var r = new System.Random(2207);

            // Satıcı tezgâhın arkasında durur; tezgâhın önü de konuşmaya yarar (teknede arada korkuluk vardır).
            void Seller(string name, Vector3 spot, float yaw, Vector3 stand, Vector3 reach, int style, int outfit, int hair, string prompt, string title, string hello, int[] menu)
            {
                var g = Group(live, name + " yeri", spot, yaw);
                var who = Stand(g, name, stand, 0, style, outfit, 2, hair);
                void Talk() { if (who) who.Speak(3.5f); ui.CounterPage(title, hello, menu, pack: true); }
                if (who)
                {
                    var act = who.gameObject.AddComponent<HouseInteractable>();
                    (act.Prompt, act.Use) = (prompt, Talk);
                }
                var front = Group(g, name, reach);
                var box = front.gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = P(1.5f, 1.3f, .3f);
                var also = front.gameObject.AddComponent<HouseInteractable>();
                (also.Prompt, also.Use) = (prompt, Talk);
            }
            SimitCart(s, night, P(8.4f, Walk, 107.0f), 180);
            Seller("Simitçi Hasan", P(8.4f, Walk, 107.0f), 180, P(0, 0, -.95f), P(0, 1.2f, .5f), 0, 3, 0, "Simitçi Hasan'la konuş", "Simitçi Hasan", "Taze simit, martılar da sever! Aldığın çantana girer.", Dishes.SimitCart);
            FishBoat(s, night, P(14, Walk, Edge), 180);
            Seller("Reis İdris", P(14, Walk, Edge), 180, P(0, -.1f, -1.6f), P(0, 1.2f, .45f), 3, 1, 0, "Reis İdris'ten balık ekmek al", "Reis İdris'in Teknesi", "Balık bu sabahtan, ekmek yokuşun fırınından. Aldığın çantana girer.", Dishes.FishBread);
            MusselStand(s, night, P(20.6f, Walk, 107.0f), 180);
            Seller("Midyeci Cabbar", P(20.6f, Walk, 107.0f), 180, P(0, 0, -.9f), P(0, 1.2f, .5f), 1, 2, 0, "Midyeci Cabbar'la konuş", "Midyeci Cabbar", "Limonu bol sık, saymayı bana bırak. Aldığın çantana girer.", Dishes.Mussels);
            IceCream(s, night, P(85.5f, Walk, 106.7f), 180);
            Seller("Dondurmacı Ferit", P(85.5f, Walk, 106.7f), 180, P(0, 0, -1.0f), P(0, 1.2f, .6f), 0, 5, 0, "Dondurmacı Ferit'le konuş", "Dondurmacı Ferit", "Külahı tutabilirsen senin! Şaka, buyur al. Aldığın çantana girer.", Dishes.IceCream);
            TeaGarden(s, night, P(117, Walk, 106.2f), 0, r);
            Seller("Çaycı Nazlı", P(113.4f, Walk, 104.3f), 0, P(1.25f, 0, 0), P(1.25f, 1.2f, .7f), 2, 4, 2, "Çaycı Nazlı'yla konuş", "Kordon Çay Bahçesi", "Çayını al, martıya karşı iç. Aldığın çantana girer.", Dishes.QuayTea);

            // Park: şehrin adı, arkasında Boğaz.
            BigLetters(s, night, P(-30.05f, .10f, 113.4f), 180);
            Telescope(s, P(-30.05f, .13f, 117.4f), 180);
            CityScope.Attach(live, P(-30.05f, .13f, 117.4f));
            Telescope(s, P(109.6f, Walk, 108.1f), 180);
            CityScope.Attach(live, P(109.6f, Walk, 108.1f));
            KiteStand(s, P(125.6f, Walk, 106.9f), 180);
            CatHouse(s, P(105.2f, Walk, 107.9f), 180);
            Group(live, "Martılar", default).gameObject.AddComponent<CityGulls>().Make();
            Group(live, "Uçurtma ipi", P(125.6f, Walk + 1.2f, 107.4f)).gameObject.AddComponent<CityKite>().Make();
            StreetBuilder.SetLayer(live, StreetBuilder.Outside);
        }

        // Korkuluğa konan ve suyun üstünde dönen martılar. Yaklaşınca konanlar havalanır, bir süre sonra döner.
        sealed class CityGulls : MonoBehaviour
        {
            sealed class Bird { public Transform Root, Left, Right, Still; public Vector3 Home, From; public float Phase, Ring, Pace, Fled = -1; }
            readonly List<Bird> birds = new();

            internal void Make()
            {
                // Fener korkuluğunun babaları dört metrede bir; bazılarında martı vardır.
                foreach (float x in new[] { 8f, 24, 36, 44, 72, 88, 104, 112 })
                {
                    var b = new Bird { Home = P(x, Walk + 1.38f + .165f, Edge - .1f), Phase = x };
                    (b.Root, b.Left, b.Right) = Gull(transform, b.Home, false);
                    b.Still = Gull(transform, b.Home, true).root;
                    b.Still.localRotation = Quaternion.Euler(0, x * 47 % 360, 0);
                    b.Root.gameObject.SetActive(false);
                    birds.Add(b);
                }
                foreach (var (x, z, ring) in new[] { (-14f, 128f, 9f), (2f, 122f, 7f), (20f, 126f, 11f), (74f, 124f, 9f), (98f, 122f, 8f), (122f, 126f, 12f), (-34f, 130f, 8f) })
                {
                    var b = new Bird { Home = P(x, 6.5f + ring * .35f, z), Ring = ring, Phase = x, Pace = (x % 4 == 0 ? 1 : -1) * 4.6f / ring };
                    (b.Root, b.Left, b.Right) = Gull(transform, b.Home, false);
                    birds.Add(b);
                }
            }

            void Update()
            {
                if (!HouseMode.Eye) return;
                var me = transform.InverseTransformPoint(HouseMode.Eye.transform.position);
                bool near = me.z > RichCity.Coast - 90;
                if (transform.childCount > 0 && near != transform.GetChild(transform.childCount - 1).gameObject.activeSelf)
                    foreach (var b in birds) { b.Root.gameObject.SetActive(near && (b.Ring > 0 || b.Fled >= 0)); if (b.Still) b.Still.gameObject.SetActive(near && b.Fled < 0); }
                if (!near) return;
                float t = Time.time;
                foreach (var b in birds)
                {
                    if (b.Ring > 0)
                    {
                        float a = t * b.Pace + b.Phase;
                        Fly(b, b.Home + P(Mathf.Cos(a) * b.Ring, Mathf.Sin(t * .5f + b.Phase) * 1.1f, Mathf.Sin(a) * b.Ring * .7f), Mathf.Repeat(t * .12f + b.Phase, 1) < .45f);
                        continue;
                    }
                    if (b.Fled < 0)
                    {
                        if ((me - b.Home).sqrMagnitude > 9) continue;
                        b.Fled = 0;
                        b.Still.gameObject.SetActive(false);
                        b.Root.gameObject.SetActive(true);
                        b.Root.localPosition = b.From = b.Home;
                        continue;
                    }
                    // Denize doğru yükselir, bir tur atar, ortalık sakinse yerine döner.
                    b.Fled += Time.deltaTime;
                    float k = Mathf.Clamp01(b.Fled / 4), w = b.Fled * .7f;
                    var away = b.Home + P(Mathf.Sin(w) * 6, 4.5f, 8 + Mathf.Cos(w) * 5);
                    bool back = b.Fled > 16 && (me - b.Home).sqrMagnitude > 49;
                    b.From = Vector3.MoveTowards(b.From, back ? b.Home : Vector3.Lerp(b.Home, away, k), Time.deltaTime * (back ? 4 : 7));
                    Fly(b, b.From, true);
                    if (!back || (b.From - b.Home).sqrMagnitude > .01f) continue;
                    b.Fled = -1;
                    b.Root.gameObject.SetActive(false);
                    b.Still.gameObject.SetActive(true);
                }
            }

            static void Fly(Bird b, Vector3 to, bool flap)
            {
                var step = to - b.Root.localPosition;
                b.Root.localPosition = to;
                if (step.sqrMagnitude > 1e-6f) b.Root.localRotation = Quaternion.Slerp(b.Root.localRotation, Quaternion.LookRotation(new Vector3(step.x, step.y * .4f, step.z)), 1 - Mathf.Exp(-6 * Time.deltaTime));
                float a = flap ? Mathf.Sin(Time.time * 11 + b.Phase) * 34 : 9 + 3 * Mathf.Sin(Time.time * 1.6f + b.Phase);
                b.Left.localRotation = Quaternion.Slerp(b.Left.localRotation, Quaternion.Euler(0, 0, -a), 1 - Mathf.Exp(-18 * Time.deltaTime));
                b.Right.localRotation = Quaternion.Slerp(b.Right.localRotation, Quaternion.Euler(0, 0, a), 1 - Mathf.Exp(-18 * Time.deltaTime));
            }
        }

        // Uçurtmacının göğe saldığı uçurtma: ipi tezgâha bağlı, rüzgârda salınır.
        sealed class CityKite : MonoBehaviour
        {
            Transform kite, line;
            readonly Transform[] tail = new Transform[7];

            internal void Make()
            {
                kite = Group(transform, "Uçurtma", P(6, 15, 9));
                var red = Put(kite, "Kanat", Prism(new Vector2[] { new(0, 1.1f), new(-.75f, .25f), new(0, -.9f), new(.75f, .25f) }, .02f), Finish(0xd8402c, .2f));
                red.localRotation = Quaternion.Euler(90, 0, 0);
                var heart = Put(kite, "Göbek", Prism(new Vector2[] { new(0, .55f), new(-.38f, .12f), new(0, -.45f), new(.38f, .12f) }, .05f), Finish(0xf2c23a, .2f));
                heart.localRotation = Quaternion.Euler(90, 0, 0);
                heart.localPosition = P(0, 0, .015f);
                line = Box(transform, default, Vector3.one, 0xf0ead8);
                for (int i = 0; i < tail.Length; i++) tail[i] = Box(transform, default, P(.26f, .10f, .02f), i % 2 == 0 ? 0x2f78b8 : 0xf2c23a);
            }

            void Update()
            {
                if (!HouseMode.Eye || transform.InverseTransformPoint(HouseMode.Eye.transform.position).sqrMagnitude > 140 * 140) return;
                float t = Time.time;
                var at = P(6 + 2.6f * Mathf.Sin(t * .43f) + .8f * Mathf.Sin(t * 1.3f), 15 + 1.4f * Mathf.Sin(t * .61f + 1), 9 + 1.6f * Mathf.Sin(t * .37f + 2));
                kite.localPosition = at;
                kite.localRotation = Quaternion.Euler(-28 + 7 * Mathf.Sin(t * 1.1f), 215, 16 * Mathf.Sin(t * .43f + .6f));
                line.localPosition = at / 2;
                line.localRotation = Quaternion.FromToRotation(Vector3.up, at);
                line.localScale = P(.014f, at.magnitude, .014f);
                var p = at + kite.localRotation * P(0, -.95f, 0);
                for (int i = 0; i < tail.Length; i++)
                {
                    p += P(.10f * Mathf.Sin(t * 3.2f - i * .8f), -.34f, .08f * Mathf.Cos(t * 2.7f - i * .7f));
                    tail[i].localPosition = p;
                    tail[i].localRotation = Quaternion.Euler(0, t * 40 + i * 50, 30 * Mathf.Sin(t * 3.2f - i));
                }
            }
        }
    }
}
