using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Veysel Usta'nın yeri: Bizim Sokak'ın güneyinde, iki evin arasındaki arsada ikinci el motor, bisiklet, araba ve tamirhane.
    // Yerel çerçeve: köken kaldırımın kenarı, +Z sokağa bakar, arsa -Z yönünde on dört metre derindir.
    internal static class CityYard
    {
        internal const float North = -110, South = -126;   // arsanın sokak boyunca uçları, mahallenin uzayında
        const float Half = (North - South) / 2, Deep = 14;
        static readonly Vector3 At = new(RichCity.Home - 5.5f + 2.4f, 0, (North + South) / 2);
        internal static Bystander Veysel { get; private set; }
        static readonly Transform[] shown = new Transform[CityGallery.First];
        // Satılıkların yeri: üç motor sergide, bisiklet ve scooter arkasında, iki araba girişin yanında.
        static readonly (float x, float y, float z, float yaw)[] stands =
        {
            (-6.4f, .30f, -2.7f, 28), (-4.05f, .30f, -2.7f, 28), (-1.7f, .30f, -2.7f, 28),
            (-5.0f, .12f, -5.9f, 40), (-3.0f, .12f, -5.9f, 40), (3.55f, .12f, -3.2f, 0), (5.95f, .12f, -3.3f, 0)
        };

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        /// <summary>Satın alınan aracın teslim yeri: girişin önündeki kaldırım; iki tekerlekliler burnu sokağa dönük, arabalar kaldırım boyunca (ev kökünün yerelinde x, z, yön).</summary>
        internal static (float x, float z, float yaw) Handover(int model)
        {
            bool car = CareerState.RideModels[model].Car;
            System.Collections.Generic.IEnumerable<(float, float, float)> Places() { for (float z = At.z - (car ? -4 : 3); car ? z > At.z - 40 : z < At.z + 20; z += car ? -.5f : .65f) yield return (At.x + StreetBuilder.Offset.x + 1.0f, z, car ? 180 : 90); }
            return CityRides.Spot(model, null, Places());
        }

        internal static void Build(Transform root, Transform statik, Transform lamps, CareerRunner runner)
        {
            var g = Group(statik, "Veysel Usta", At, 90);
            var live = Group(root, "Veysel Usta canlı", At, 90);
            var night = Group(lamps, "Veysel Usta ışıkları", At, 90);
            var r = new System.Random(34);
            var concrete = Finish(0x8c8880, .16f);
            // Zemin ve yağ lekeleri.
            Slab(g, P(0, .06f, -Deep / 2), P(Half * 2, .12f, Deep), Lot, 3, true, "Beton zemin");
            foreach (var (x, z, w) in new[] { (3.2f, -5.4f, 1.1f), (4.6f, -8.6f, 1.5f), (1.4f, -9.4f, .8f), (-2.4f, -6.4f, .7f) })
            {
                Disc(g, P(x, .122f, z), w, .004f, 0x2e2c2a);
                Disc(g, P(x + w * .4f, .123f, z - w * .2f), w * .6f, .004f, 0x232220);
            }
            // Yan ve arka duvarlar.
            foreach (int s in new[] { -1, 1 })
            {
                Slab(g, P(s * (Half - .1f), 1.32f, -Deep / 2 - .2f), P(.2f, 2.4f, Deep - .4f), Brick, 1.5f, true, "Duvar");
                Box(g, P(s * (Half - .1f), 2.56f, -Deep / 2 - .2f), P(.28f, .08f, Deep - .4f), 0x9a958a);
            }
            Shop(g, night, concrete, r);
            Yard(g, night, r);
            Veysel = Stand(live, "Veysel Usta", P(1.0f, .12f, -5.6f), 0, 4, 2, 2);
            if (Veysel)
            {
                var act = Veysel.gameObject.AddComponent<HouseInteractable>();
                act.Prompt = "Veysel Usta'yla konuş";
                act.Use = () => { Veysel.Speak(3); runner.Ui.YardPanel(); };
            }
            // Satılıklar: her biri alınınca yerinden kalkar.
            for (int i = 0; i < shown.Length; i++)
            {
                int model = i;
                var m = CareerState.RideModels[i];
                var (sx, sy, sz, yaw) = stands[i];
                var stand = Group(live, "Satılık araç", P(sx, sy, sz), yaw);
                shown[i] = stand;
                var v = Vehicle.Make(stand, i);
                v.Down(true);
                if (v.Car)
                {
                    // Arabanın fiyatı tavanındaki levhada yazar; iki yüzünden de okunur.
                    float roof = 0;
                    foreach (var r1 in v.Root.GetComponentsInChildren<Renderer>()) roof = Mathf.Max(roof, r1.bounds.max.y - stand.position.y);
                    var top = Group(stand, "Fiyat", P(0, roof, -.25f));
                    foreach (int s in new[] { -1, 1 }) Box(top, P(s * .42f, .035f, 0), P(.05f, .07f, .20f), 0x2a2c30);
                    Soft(top, P(0, .27f, 0), P(1.16f, .42f, .05f), .015f, Finish(0xf2b81c, .4f));
                    foreach (int s in new[] { -1, 1 })
                    {
                        Sign(top, m.Name, P(0, .375f, s * .029f), .115f, new Color(.45f, .06f, .05f), s > 0 ? 180 : 0);
                        Sign(top, Interface.Cash(m.Price), P(0, .195f, s * .029f), .20f, new Color(.08f, .08f, .1f), s > 0 ? 180 : 0);
                    }
                }
                else
                {
                    // Fiyat levhası.
                    var card = Group(stand, "Fiyat", P(.62f, 0, .5f), -yaw);
                    Line(card, P(0, 0, 0), P(0, .62f, 0), .025f, 0x2a2c30);
                    Soft(card, P(0, .80f, 0), P(.62f, .42f, .025f), .012f, Finish(0xf6ecd0, .3f)).localEulerAngles = P(-8, 0, 0);
                    Sign(card, m.Name, P(0, .89f, .022f), .085f, new Color(.55f, .08f, .06f), 180);
                    Sign(card, Interface.Cash(m.Price), P(0, .74f, .022f), .12f, new Color(.08f, .08f, .1f), 180);
                }
                var hit = stand.gameObject.AddComponent<BoxCollider>();
                hit.isTrigger = !v.Car;
                if (v.Car) foreach (var c in v.Root.GetComponentsInChildren<Collider>()) c.enabled = false;
                hit.center = P(0, v.Car ? .72f : .6f, .05f);
                hit.size = v.Car ? P(v.Wide * 2, 1.4f, v.Nose * 2) : P(.9f, 1.3f, 2.1f);
                var act = stand.gameObject.AddComponent<HouseInteractable>();
                act.DynamicPrompt = () => $"{m.Name}  ·  {Interface.Cash(m.Price)}";
                act.Use = () => runner.Ui.YardPanel(model);
            }
            StreetBuilder.SetLayer(live, StreetBuilder.Outside);
            Refresh();
        }

        /// <summary>Oyuncunun aldığı araç satılıklar arasından kalkar.</summary>
        internal static void Refresh()
        {
            for (int i = 0; i < shown.Length; i++) if (shown[i]) shown[i].gameObject.SetActive(CareerMode.State.RideOf(i) == null);
        }

        static Material lot;
        // Fırçalanmış, yer yer çatlak beton.
        internal static Material Lot => lot ? lot : lot = Lit(Tex(256, (x, y) =>
        {
            float u = x / 256f, v = y / 256f;
            float g = .50f + .06f * Mathf.PerlinNoise(8 * u, 8 * v) + .03f * Mathf.PerlinNoise(60 * u, 6 * v);
            if (x < 2 || y < 2) g *= .62f;
            if (Mathf.Abs(Mathf.PerlinNoise(3.5f * u + 7, 3.5f * v + 2) - .5f) < .005f) g *= .6f;
            return new Color(g, g * .985f, g * .95f);
        }), .14f);

        // Arkadaki sundurmalı dükkân: iki göz, ortada kolon, içeride tezgâh, takım panosu ve lastik rafı.
        static void Shop(Transform g, Transform night, Material concrete, System.Random r)
        {
            const float Front = -7.6f, High = 3.7f;
            float w = Half - .2f;
            var wall = Plaster(0xd8d2c0);
            Slab(g, P(0, High / 2 + .1f, -Deep + .1f), P(2 * w, High, .2f), wall, 3, true, "Arka duvar");
            Box(g, P(0, .82f, -Deep + .215f), P(2 * w, 1.4f, .03f), 0x3c6a8a); // yağlıboya bel hizası
            Box(g, P(0, 1.54f, -Deep + .22f), P(2 * w, .05f, .035f), 0x24425a);
            foreach (int s in new[] { -1, 1 })
            {
                Slab(g, P(s * (w - .06f), High / 2 + .1f, (Front - Deep) / 2), P(.14f, High, Front + Deep), wall, 3, true, "Yan duvar");
                Block(g, P(s * (w - .2f), High / 2 + .1f, Front), P(.42f, High, .42f), concrete, 0);
            }
            Block(g, P(0, High / 2 + .1f, Front), P(.36f, High, .36f), concrete, 0);
            Blocker(g, P(0, 1.5f, Front), P(.36f, 3, .36f));
            // Dam ve alın.
            Slab(g, P(0, High + .2f, (Front - Deep) / 2 + .35f), P(2 * w + .2f, .22f, Front + Deep + 1.1f), concrete, 3, false, "Dam");
            Block(g, P(0, High + .62f, Front + .86f), P(2 * w + .2f, 1.15f, .12f), Finish(0x9a2418, .4f), 0);
            foreach (float y in new[] { High + .09f, High + 1.15f }) Block(g, P(0, y, Front + .90f), P(2 * w + .24f, .07f, .16f), Finish(0xf0e2b8, .4f), 0);
            Sign(g, "VEYSEL USTA", P(0, High + .74f, Front + .93f), .62f, new Color(1, .93f, .74f), 180);
            Sign(g, "İKİNCİ EL MOTOR  ·  ARABA  ·  BİSİKLET", P(0, High + .29f, Front + .93f), .20f, new Color(1, .86f, .52f), 180);
            // Yarı açık kepenk kutuları.
            foreach (int s in new[] { -1, 1 })
            {
                Slab(g, P(s * w / 2, High - .28f, Front + .02f), P(w - .5f, .55f, .06f), Shutter, 1.5f, false, "Kepenk");
                Block(g, P(s * w / 2, High - .58f, Front + .02f), P(w - .5f, .06f, .09f), Finish(0x3a3c40, .4f), 0);
            }
            // Tezgâh ve mengene.
            var top = Finish(0x6a4a2c, .25f);
            Block(g, P(-4.4f, .98f, -Deep + .62f), P(4.6f, .09f, .74f), top, 0);
            foreach (float x in new[] { -6.5f, -4.4f, -2.3f }) foreach (float z in new[] { .36f, .88f }) Box(g, P(x, .53f, -Deep + z), P(.10f, .82f, .10f), 0x3a3c40);
            Block(g, P(-4.4f, .38f, -Deep + .62f), P(4.4f, .05f, .66f), top, 0);
            Blocker(g, P(-4.4f, .6f, -Deep + .62f), P(4.6f, 1.2f, .8f));
            Soft(g, P(-2.7f, 1.10f, -Deep + .84f), P(.16f, .16f, .26f), .03f, Finish(0x2c5a8a, .4f));
            Soft(g, P(-2.7f, 1.16f, -Deep + 1.02f), P(.20f, .08f, .06f), .015f, Steel);
            Line(g, P(-2.86f, 1.09f, -Deep + 1.06f), P(-2.54f, 1.09f, -Deep + 1.06f), .016f, 0xb0b4b8);
            for (int i = 0; i < 9; i++)
            {
                int c = new[] { 0xb02a20, 0x2a5a8a, 0xd8a020, 0x3a3c40 }[r.Next(4)];
                Box(g, P(-6.3f + i * .38f, .53f + (i % 2) * .02f, -Deep + .55f), P(.28f, .24f + i % 3 * .05f, .34f), c);
            }
            // Takım panosu: anahtarlar boy sırasıyla, pense, çekiç, tornavidalar.
            Block(g, P(-4.4f, 2.0f, -Deep + .225f), P(4.2f, 1.1f, .04f), Finish(0xb08a50, .15f), 0);
            for (int i = 0; i < 11; i++)
            {
                float h = .20f + i * .022f, x = -6.2f + i * .19f;
                Box(g, P(x, 2.32f - h / 2, -Deep + .26f), P(.026f, h, .012f), 0xb4b8bc);
                Disc(g, P(x, 2.32f, -Deep + .26f), .062f, .012f, 0xb4b8bc).localEulerAngles = P(90, 0, 0);
                Disc(g, P(x, 2.32f - h, -Deep + .26f), .052f, .012f, 0xb4b8bc).localEulerAngles = P(90, 0, 0);
            }
            for (int i = 0; i < 6; i++)
            {
                Box(g, P(-3.9f + i * .15f, 2.30f, -Deep + .265f), P(.034f, .12f, .034f), i % 2 == 0 ? 0xc8301e : 0xe0b020);
                Box(g, P(-3.9f + i * .15f, 2.15f, -Deep + .265f), P(.012f, .18f, .012f), 0xb4b8bc);
            }
            Box(g, P(-2.75f, 2.10f, -Deep + .27f), P(.04f, .42f, .035f), 0x8a5a30);
            Box(g, P(-2.75f, 2.32f, -Deep + .275f), P(.20f, .08f, .07f), 0x4a4c50);
            Box(g, P(-5.2f, 1.72f, -Deep + .262f), P(1.9f, .03f, .06f), 0x4a4c50);
            for (int i = 0; i < 8; i++) Disc(g, P(-6.05f + i * .23f, 1.785f, -Deep + .29f), .09f, .10f, new[] { 0xc02a20, 0xe8e0d0, 0x2a6a3a, 0x2a4a8a }[i % 4]);
            // Lastik rafı ve yerde istif.
            foreach (float y in new[] { .55f, 1.45f, 2.35f }) Box(g, P(5.0f, y - .02f, -Deep + .55f), P(4.4f, .05f, .62f), 0x3a3c40);
            foreach (float x in new[] { 2.85f, 7.15f }) foreach (float z in new[] { .28f, .82f }) Box(g, P(x, 1.55f, -Deep + z), P(.06f, 3.0f, .06f), 0x3a3c40);
            Blocker(g, P(5.0f, 1.4f, -Deep + .55f), P(4.4f, 2.8f, .7f));
            tyre = tyre ? tyre : Tube(Ring(.255f), .055f, 8, true);
            var rubber = Finish(0x18181a, .22f);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 12 - row * 2; i++)
                {
                    var t = Put(g, "Lastik", tyre, rubber, P(3.15f + i * .34f, .90f + row * .9f, -Deep + .55f));
                    t.localEulerAngles = P(r.Next(5) - 2, 90 - 84, 90);
                }
            for (int i = 0; i < 5; i++) Put(g, "Lastik", tyre, rubber, P(6.7f + (i % 2) * .05f, .175f + i * .11f, -8.9f));
            Blocker(g, P(6.7f, .4f, -8.9f), P(.62f, .8f, .62f));
            // Sehpadaki yarım motor: tekeri sökük şasi.
            var lift = Group(g, "Sehpa", P(4.3f, .12f, -10.6f), 74);
            Block(lift, P(0, .42f, 0), P(.62f, .06f, 1.9f), Finish(0x2c5a8a, .35f), 0);
            foreach (int s in new[] { -1, 1 }) { Line(lift, P(s * .24f, 0, .7f), P(s * .24f, .4f, -.5f), .05f, 0x2c5a8a); Line(lift, P(s * .24f, 0, -.7f), P(s * .24f, .4f, .5f), .05f, 0x2c5a8a); }
            Blocker(lift, P(0, .7f, 0), P(.8f, 1.4f, 2.0f));
            var wreck = new Motor(lift, 0, bare: true);
            wreck.Root.localPosition = P(0, .45f, 0);
            // Floresanlar ve içerinin ışığı.
            foreach (int s in new[] { -1, 1 })
            {
                Box(g, P(s * 3.6f, High - .06f, -10.6f), P(1.5f, .06f, .16f), 0xd8dad8);
                Box(g, P(s * 3.6f, High - .10f, -10.6f), P(1.4f, .035f, .05f), 0xf4fbff, true);
                Lamp(night, P(s * 3.6f, High - .7f, -10.2f), 5.5f, new Color(.90f, .96f, 1), 9);
            }
            // Takvim ve çay ocağı köşesi.
            Block(g, P(1.1f, 2.1f, -Deep + .215f), P(.42f, .58f, .012f), Finish(0xf4f0e4, .3f), 0);
            Box(g, P(1.1f, 2.26f, -Deep + .224f), P(.38f, .22f, .006f), 0x3a7a9a);
            Sign(g, "VEYSEL USTA", P(1.1f, 2.10f, -Deep + .228f), .035f, new Color(.6f, .1f, .08f), 180);
            for (int i = 0; i < 28; i++) Box(g, P(.95f + i % 7 * .05f, 2.04f - i / 7 * .045f, -Deep + .224f), P(.026f, .02f, .004f), i % 7 == 6 ? 0xb02a20 : 0x3a3c40);
            Block(g, P(1.1f, .74f, -Deep + .5f), P(.8f, .05f, .5f), top, 0);
            foreach (int s in new[] { -1, 1 }) Box(g, P(1.1f + s * .34f, .42f, -Deep + .5f), P(.05f, .60f, .42f), 0x5a3c22);
            Blocker(g, P(1.1f, .5f, -Deep + .5f), P(.8f, 1, .5f));
            Put(g, "Demlik", Turned(new Vector2(0, 200), new Vector2(34, 196), new Vector2(60, 180), new Vector2(82, 120), new Vector2(76, 40), new Vector2(54, 0)), Steel, P(1.0f, .765f, -Deep + .5f));
            foreach (float x in new[] { 1.22f, 1.33f }) Disc(g, P(x, .80f, -Deep + .56f), .055f, .075f, 0x8a2a10);
        }
        static Mesh tyre;
        static System.Collections.Generic.List<Vector3> Ring(float radius)
        {
            var list = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < 24; i++) { float a = i * 15 * Mathf.Deg2Rad; list.Add(P(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius)); }
            return list;
        }

        // Ön avlu: ahşap sergi platformu, bayraklı ipler, varil, kompresör ve yol kenarındaki tabela.
        static void Yard(Transform g, Transform night, System.Random r)
        {
            var deck = Finish(0x8a6238, .2f);
            for (int i = 0; i < 14; i++) Block(g, P(-4.05f, .27f, -4.35f + i * .235f), P(7.3f, .06f, .222f), i % 3 == 0 ? Finish(0x7c5630, .2f) : deck, 0);
            foreach (float x in new[] { -7.6f, -4.05f, -.5f }) Box(g, P(x, .18f, -2.8f), P(.14f, .12f, 3.2f), 0x4a3420);
            var floor = Root(g, "Platform", P(-4.05f, .21f, -2.82f)).gameObject.AddComponent<BoxCollider>();
            floor.size = P(7.3f, .18f, 3.3f);
            // Bayraklı ipler: dükkânın alnından ön direklere.
            int[] flags = { 0xd0302a, 0xf0c020, 0x2a6ab0, 0xf0ead8, 0x2f8a48 };
            foreach (int s in new[] { -1, 1 })
            {
                Disc(g, P(s * 7.4f, 2.0f, -.5f), .09f, 4.0f, 0x6a6e72);
                Blocker(g, P(s * 7.4f, 1, -.5f), P(.16f, 2, .16f));
            }
            void Flags(Vector3 a, Vector3 b, float sag)
            {
                var line = new System.Collections.Generic.List<Vector3>();
                for (int i = 0; i <= 14; i++) { float t = i / 14f; line.Add(Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t))); }
                Put(g, "İp", Tube(line, .008f, 4), Finish(0xe0dccc, .1f));
                for (int i = 1; i < 14; i++)
                {
                    var c = line[i];
                    var turn = Quaternion.LookRotation(Vector3.Cross(line[i + 1 > 14 ? 14 : i + 1] - line[i - 1], Vector3.up));
                    for (int k = 0; k < 3; k++)
                    {
                        var f = Box(g, c + Vector3.down * (.05f + k * .075f), P(.20f - k * .065f, .076f, .006f), flags[i % 5]);
                        f.localRotation = turn;
                    }
                }
            }
            foreach (int s in new[] { -1, 1 }) Flags(P(s * 7.4f, 3.9f, -.5f), P(s * 7.1f, 4.87f, -6.66f), .5f); // tabelanın önünden geçmez
            Flags(P(-7.4f, 3.9f, -.5f), P(7.4f, 3.9f, -.5f), .7f);
            // Varil, kompresör, su bidonu.
            foreach (var (x, z, c) in new[] { (-7.1f, -5.6f, 0x2a5a8a), (-7.15f, -6.4f, 0xa83020) })
            {
                Disc(g, P(x, .56f, z), .58f, .88f, c);
                foreach (float y in new[] { .14f, .42f, .70f, .98f }) Disc(g, P(x, y, z), .61f, .035f, Darker(c, .8f));
            }
            Blocker(g, P(-7.1f, .6f, -6.0f), P(.7f, 1.2f, 1.5f));
            var air = Group(g, "Kompresör", P(6.9f, .12f, -6.7f), 80);
            var tank = Disc(air, P(0, .34f, 0), .42f, .95f, 0xc03a20);
            tank.localEulerAngles = P(0, 0, 90);
            foreach (int s in new[] { -1, 1 }) Ball(air, P(s * .475f, .34f, 0), P(.18f, .42f, .42f), 0xc03a20);
            Soft(air, P(-.12f, .66f, 0), P(.34f, .26f, .28f), .03f, Finish(0x3a3c40, .4f));
            Disc(air, P(.16f, .68f, .12f), .28f, .05f, 0x202224).localEulerAngles = P(90, 0, 0);
            foreach (int s in new[] { -1, 1 }) Disc(air, P(s * .3f, .08f, .16f), .16f, .05f, 0x18181a).localEulerAngles = P(90, 0, 0);
            Blocker(air, P(0, .5f, 0), P(1.3f, 1, .6f));
            // Yol kenarındaki ayaklı tabela.
            var post = Group(g, "Ayaklı tabela", P(1.0f, .12f, -.7f), 0);
            foreach (int s in new[] { -1, 1 }) { Line(post, P(s * .34f, 0, .20f), P(s * .30f, 1.12f, 0), .035f, 0x3a3c40); Line(post, P(s * .34f, 0, -.24f), P(s * .30f, 1.12f, -.02f), .035f, 0x3a3c40); }
            var face = Soft(post, P(0, .66f, .10f), P(.72f, .86f, .03f), .015f, Finish(0x1c2622, .2f));
            face.localEulerAngles = P(-10, 0, 0);
            var chalk = Sign(post, "ARAÇ\nALINIR\nSATILIR", P(0, .68f, .122f), .15f, new Color(.95f, .92f, .82f), 180);
            chalk.transform.localEulerAngles = P(10, 180, 0);
            Blocker(post, P(0, .5f, 0), P(.7f, 1.1f, .5f));
            Lamp(night, P(-4, 3.3f, -2.2f), 4.0f, new Color(1, .84f, .60f), 8);
        }
    }
}
