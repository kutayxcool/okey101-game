using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Büyük sahnenin gösterileri. Kadife perde kapanır, arkasında dekor ve sanatçılar kurulur, projektörler yanar, perde açılır.
    internal sealed class PalaceShow : MonoBehaviour
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        const float Half = DecorPlan.StageHalf, Floor = Palace.Boards, Front = Palace.Back + .35f;

        sealed class Player
        {
            public Folk Folk;
            public FolkWalker Mover;
            public Vector3 Home;
            public float Phase;
            public readonly List<Transform> Things = new();
        }

        Palace palace;
        Transform set;                                   // perdenin arkasındaki dekor
        Transform[] drapes;
        readonly List<Player> cast = new();
        readonly List<(Transform t, Material m, Vector3 from)> beams = new();
        readonly List<Transform> cards = new(), doves = new(), flames = new();
        Player lead, helper;
        Light spot, front;
        AudioSource music, claps;
        ParticleSystem confetti;
        int act = -1;
        float shut, began, waited;
        bool snap = true;

        /// <summary>Sahnede bir gösteri var (perdenin arkasında hazırlananlar dahil).</summary>
        internal bool Playing => act >= 0;
        internal int Act => act;
        internal bool Raised => act >= 0 && shut < .1f;

        internal static PalaceShow Begin(Palace p)
        {
            var s = p.gameObject.AddComponent<PalaceShow>();
            s.palace = p;
            return s;
        }

        void OnEnable() => snap = true;
        void OnDisable() { Strike(); act = -1; }

        static readonly int[][] tones =
        {
            new[] { 0xffd9a0, 0xffb878, 0xffe6c4 }, new[] { 0x8a6aff, 0x4ad0ff, 0xc060ff }, new[] { 0xffb060, 0x6a8cff, 0xff7a50 },
            new[] { 0xff5a9a, 0x3ad8ff, 0xffd04a }, new[] { 0xfff0d8, 0x9ab8ff, 0xff9ac8 },
        };

        void Update()
        {
            if (!palace || !palace.Stage) return;
            if (HouseHud.Frozen && !palace.Life.Watching) { Music(false); return; }
            if (drapes == null || !drapes[0]) Curtain();
            var v = palace.V;
            int want = v.ShowOn ? v.H.act : -1;
            if (v.ShowBooked) PalaceTunes.Compose(v.H.act);
            float dt = Time.deltaTime;
            if (want != act)
            {
                if (act >= 0 && shut < .02f && !snap) Applaud(1);
                shut = snap ? 1 : Mathf.MoveTowards(shut, 1, dt * .55f);
                if (shut >= 1)
                {
                    Strike();
                    act = want;
                    if (act >= 0) Raise();
                    waited = snap ? 0 : 1.4f;
                    snap = false;
                }
            }
            else if (waited > 0) waited -= dt;
            else
            {
                if (act >= 0 && shut >= 1) { Applaud(.8f); began = Time.time; }
                shut = Mathf.MoveTowards(shut, 0, dt * .5f);
            }
            snap = false;
            for (int s = 0; s < 2; s++) drapes[s].localScale = P(Mathf.Lerp(.13f, 1, Mathf.SmoothStep(0, 1, shut)), 1, 1);
            Music(act >= 0 && shut < .6f);
            if (palace.Moon) palace.Moon.SetColor("_BaseColor", Palace.MoonTone * Mathf.Lerp(.30f, 1, act < 0 ? 1 : shut));
            if (act < 0) return;
            Perform(dt);
            Light(dt);
        }

        // ---------- Perde, ışık, ses ----------

        void Curtain()
        {
            var g = Root(palace.Live, "Sahne perdesi");
            var velvet = Finish(0x7c1226, .22f);
            drapes = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                int side = s * 2 - 1;
                drapes[s] = Root(g, "Perde", P(side * (Half + .02f), 0, Front));
                Put(drapes[s], "Kadife", Beylerbeyi.Drape(Half + .12f, 6.05f, 26, .10f, false), velvet, P(-side * (Half / 2 + .04f), 7.0f, 0));
                for (int i = 0; i < 24; i++) Ball(drapes[s], P(-side * (.15f + i * .305f), .99f, .06f), P(.05f, .09f, .05f), 0xd8a84a);
                Weld(drapes[s], 0);
            }
            Put(g, "Perde başı", Beylerbeyi.Drape(Half * 2 + .3f, .95f, 22, .10f, true), Finish(0x94182e, .24f), P(0, 7.05f, Front + .16f));
        }

        void Light(float dt)
        {
            var c = tones[act];
            float t = Time.time - began, up = 1 - shut;
            for (int i = 0; i < beams.Count; i++)
            {
                var (b, m, from) = beams[i];
                var to = i == 3 || act != 3 && i is 1 or 5 && lead != null ? Focus(i) : P(Mathf.Sin(t * (act == 3 ? 1.1f : .42f) + i * 1.3f) * 5.4f, Floor, -30.2f + 1.8f * Mathf.Cos(t * (act == 3 ? .9f : .31f) + i * 2.1f));
                b.localRotation = Quaternion.Slerp(b.localRotation, Quaternion.LookRotation(to - from), 1 - Mathf.Exp(-dt * 4));
                var tone = Paint(c[i % 3], true).GetColor("_BaseColor");
                float beat = act == 3 ? .65f + .35f * Mathf.Abs(Mathf.Sin(t * Mathf.PI / .936f + i)) : 1;
                m.color = new Color(tone.r, tone.g, tone.b, up * beat);
            }
            if (!spot) return;
            var aim = Focus(3) + Vector3.up;
            spot.transform.localRotation = Quaternion.Slerp(spot.transform.localRotation, Quaternion.LookRotation(aim - spot.transform.localPosition), 1 - Mathf.Exp(-dt * 5));
            spot.intensity = 46 * up;
            front.intensity = (act == 0 ? 26 : 52) * up;
        }

        Vector3 Focus(int i) => (lead != null ? lead.Folk.Frame.localPosition : Palace.Spotlit) + P(i == 1 ? -.3f : i == 5 ? .3f : 0, 0, 0);

        void Music(bool on)
        {
            if (!music)
            {
                if (!on) return;
                music = KiraathanePeople.Source(Root(palace.Live, "Sahne müziği", P(0, 3, -28)).gameObject, 46);
                music.minDistance = 8;
                music.loop = true;
                music.volume = 0;
            }
            if (on && act >= 0)
            {
                var clip = PalaceTunes.Clip(act);
                if (clip && music.clip != clip) { music.Stop(); music.clip = clip; music.volume = 0; }
                if (music.clip == clip && clip && !music.isPlaying) music.Play();
            }
            float level = on && !CareerMode.AtTable && Bootstrap.Current ? .55f * Bootstrap.Current.settings.musicVolume : 0;
            music.volume = Mathf.MoveTowards(music.volume, level, Time.unscaledDeltaTime * .45f);
            if (level <= 0 && music.volume <= 0 && music.isPlaying) music.Pause();
        }

        // Salonun alkışı: yüzlerce küçük el vuruşu.
        static AudioClip hands;
        /// <summary>Beş saniyelik salon alkışı; şampiyona sahnesinde de çalar.</summary>
        internal static AudioClip Clapping => hands ? hands : hands = Clap();
        static AudioClip Clap()
        {
            const int Rate = 22050;
            var data = new float[Rate * 5];
            var r = new System.Random(5);
            for (int k = 0; k < 1500; k++)
            {
                float at = Mathf.Pow((float)r.NextDouble(), 1.25f) * 4.6f, hz = 900 + (float)r.NextDouble() * 1500, gain = .3f + .7f * (float)r.NextDouble();
                gain *= Mathf.Clamp01(at * 3) * Mathf.Clamp01((4.7f - at) * .6f);
                int from = (int)(at * Rate);
                float held = 0;
                for (int i = 0; i < 520 && from + i < data.Length; i++)
                {
                    float x = (float)r.NextDouble() * 2 - 1;
                    held += (x - held) * (hz / 2600);
                    data[from + i] += gain * held * Mathf.Exp(-i * .011f);
                }
            }
            float peak = 0;
            foreach (float s in data) peak = Mathf.Max(peak, Mathf.Abs(s));
            for (int i = 0; i < data.Length; i++) data[i] *= .8f / peak;
            var clip = AudioClip.Create("Alkış", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void Applaud(float power)
        {
            if (KiraathanePeople.Quiet) return;
            if (!claps) { claps = KiraathanePeople.Source(Root(palace.Live, "Alkış", P(0, 2, -21)).gameObject, 40); claps.minDistance = 7; }
            claps.PlayOneShot(Clapping, power * .5f * KiraathanePeople.Volume);
        }

        // ---------- Kuruluş ----------

        void Raise()
        {
            set = Root(palace.Live, "Gösteri");
            began = Time.time;
            for (int i = 0; i < 7; i++)
            {
                var from = P(-5.4f + i * 1.8f, 6.05f, Palace.Back + .42f);
                var m = new Material(Fener.Beam);
                var cone = Put(set, "Işık demeti", Fener.Cone(8.2f, .10f, 1.05f, .34f), m, from);
                cone.localRotation = Quaternion.LookRotation(P(from.x * .4f, Floor, -30) - from);
                beams.Add((cone, m, from));
            }
            var lamp = Root(set, "Takip ışığı", P(0, 5.6f, -23.5f)).gameObject;
            spot = lamp.AddLight();
            spot.type = LightType.Spot;
            spot.range = 14;
            spot.spotAngle = act == 3 ? 60 : 34;
            spot.innerSpotAngle = 18;
            spot.color = act == 1 ? new Color(.82f, .80f, 1) : new Color(1, .93f, .82f);
            spot.shadows = LightShadows.None;
            lamp.transform.localRotation = Quaternion.LookRotation(P(0, 1.5f, -29.6f) - P(0, 5.6f, -23.5f));
            // Salondan vuran geniş ön ışık: arkadaki çalgıcılar da görünsün.
            front = Root(set, "Ön ışık", P(0, 7.4f, -20.5f)).gameObject.AddLight();
            front.type = LightType.Spot;
            front.range = 20;
            front.spotAngle = 74;
            front.innerSpotAngle = 46;
            front.color = act == 1 ? new Color(.80f, .78f, 1) : new Color(1, .90f, .78f);
            front.shadows = LightShadows.None;
            front.intensity = 0;
            front.transform.localRotation = Quaternion.LookRotation(P(0, 2.0f, -30.8f) - P(0, 7.4f, -20.5f));
            switch (act)
            {
                case 0: Recital(); break;
                case 1: Magic(); break;
                case 2: Jazz(); break;
                case 3: Dance(); break;
                default: Star(); break;
            }
        }

        void Strike()
        {
            foreach (var p in cast) p.Folk.Free();
            cast.Clear();
            foreach (var b in beams) if (b.m) Destroy(b.m);
            beams.Clear();
            cards.Clear();
            doves.Clear();
            flames.Clear();
            lead = helper = null;
            spot = front = null;
            confetti = null;
            if (set) Destroy(set.gameObject);
            set = null;
        }

        Player Cast(int style, int outfit, int hair, int seed, Vector3 at, float yaw, FolkHands hands, int legs = 0x17171c, int shoes = 0x0b0a0a)
        {
            var f = Folk.Create(set, style, Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit), Cosmetics.Slot.Hair, hair), seed);
            if (f == null) return null;
            f.Frame.localPosition = at;
            f.Frame.localRotation = Quaternion.Euler(0, yaw, 0);
            f.Hands = hands;
            SalonDress.Formal(f.Frame, legs, shoes);
            var p = new Player { Folk = f, Home = at, Phase = seed * .7f };
            cast.Add(p);
            return p;
        }

        // Belden yere inen etek; bacaklar altında kalır.
        static readonly Dictionary<int, Mesh> gowns = new();
        void Gown(Player p, int tone, int trim, float hem, float wide)
        {
            if (p == null) return;
            hem *= .88f; // etek kişinin beline göre
            const float top = .97f, slim = .164f, hips = .206f;
            int key = Mathf.RoundToInt(hem * 100) * 1000 + Mathf.RoundToInt(wide * 100);
            if (!gowns.TryGetValue(key, out var mesh) || !mesh)
            {
                var pts = new List<Vector2>();
                for (int i = 0; i <= 10; i++)
                {
                    float u = i / 10f, y = Mathf.Lerp(top, hem, u);
                    pts.Add(new Vector2(1000 * (slim + (hips - slim) * Mathf.Sin(Mathf.Min(1, u * 3) * Mathf.PI / 2) + (wide - hips) * u * u), 1000 * y));
                }
                for (int i = 10; i >= 0; i--) pts.Add(pts[i] - new Vector2(9, 0));
                gowns[key] = mesh = Turned(pts.ToArray());
            }
            var cloth = Finish(tone, .72f, .35f);
            SalonDress.Top(p.Folk.Frame, cloth);
            var skirt = Put(p.Folk.Frame, "Etek", mesh, cloth);
            foreach (var (y, r) in new[] { (top - .01f, slim + .010f), (hem + .01f, wide) }) Put(skirt, "Biye", Tube(RiskRich.Hoop(P(0, y, 0), r, 30), .011f, 6, true), Finish(trim, .8f, .5f));
            // Işığı tutan pullar.
            var rng = new System.Random(tone);
            for (int i = 0; i < 46; i++)
            {
                float u = (float)rng.NextDouble(), a = (float)rng.NextDouble() * 360, y = Mathf.Lerp(top - .05f, hem + .04f, u);
                float r = slim + (hips - slim) * Mathf.Sin(Mathf.Min(1, u * 3) * Mathf.PI / 2) + (wide - hips) * u * u + .004f;
                Ball(skirt, Quaternion.Euler(0, a, 0) * P(0, y, r), Vector3.one * .014f, trim, i % 3 == 0);
            }
            Weld(skirt, 0);
            skirt.SetParent(p.Folk.Bone("Hips"), true);
        }

        // Tüylü yelpaze: elden yukarı açılan dokuz tüy.
        static Mesh plume;
        Transform Plumes(Transform bone, Transform frame, Vector3 off, int count, float spread, float length, int tone, int tip)
        {
            plume = plume ? plume : Prism(Smooth(5, P(0, 0, 0), P(.028f, 0, .22f), P(.060f, 0, .55f), P(.045f, 0, .85f), P(0, 0, 1), P(-.045f, 0, .85f), P(-.060f, 0, .55f), P(-.028f, 0, .22f)).ConvertAll(q => new Vector2(q.x, q.z)), .006f);
            var g = Root(set, "Tüyler");
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.Lerp(-spread, spread, count == 1 ? .5f : (float)i / (count - 1));
                var f = Put(g, "Tüy", plume, Finish(i % 2 == 0 ? tone : tip, .25f), P(0, 0, i * .004f));
                f.localRotation = Quaternion.Euler(0, 0, -a) * Quaternion.Euler(-90, 0, 0);
                f.localScale = P(length * 1.1f, 1, length);
                Ball(g, Quaternion.Euler(0, 0, -a) * P(0, length * .97f, 0) + P(0, 0, i * .004f), P(.05f, .07f, .03f), tip);
            }
            Weld(g, 0);
            g.SetPositionAndRotation(bone.position + frame.rotation * off, frame.rotation);
            g.SetParent(bone, true);
            return g;
        }

        Transform Microphone(Transform parent, Vector3 at, float yaw)
        {
            var g = HouseRoom.Group(parent, "Ayaklı mikrofon", at, yaw);
            Disc(g, P(0, .015f, 0), .30f, .03f, 0x1a1c22);
            Disc(g, P(0, .75f, 0), .018f, 1.45f, 0xc8ccd2);
            Put(g, "Kol", Tube(new[] { P(0, 1.46f, 0), P(0, 1.52f, -.12f) }, .008f, 6), Finish(0xc8ccd2, .8f, .5f));
            Ball(g, P(0, 1.53f, -.15f), P(.055f, .055f, .07f), 0x26282e);
            return g;
        }

        void Candles(Vector3 at, float high)
        {
            var g = Root(set, "Şamdan", at);
            Put(g, "Ayak", Turned(new Vector2(0, 1000 * high), new Vector2(14, 1000 * high), new Vector2(16, 300), new Vector2(40, 260), new Vector2(18, 220), new Vector2(22, 60), new Vector2(150, 20), new Vector2(150, 0), new Vector2(0, 0)), Gold);
            for (int i = -2; i <= 2; i++)
            {
                float y = high + .10f - Mathf.Abs(i) * .05f;
                if (i != 0) Put(g, "Kol", Tube(Smooth(5, P(0, high - .18f, 0), P(i * .09f, high - .22f, 0), P(i * .13f, y, 0)), .010f, 6), Gold);
                Disc(g, P(i * .13f, y + .01f, 0), .06f, .012f, 0xd2a142);
                Disc(g, P(i * .13f, y + .10f, 0), .028f, .17f, 0xf6efe0);
                var flame = Ball(g, P(i * .13f, y + .215f, 0), P(.020f, .058f, .020f), 0xffc860, true);
                flames.Add(flame);
            }
        }

        // ---------- Piyano resitali ----------

        void Recital()
        {
            RiskRich.GrandPiano(set, P(.4f, Floor, -29.8f), -90);
            Stool(P(1.15f, Floor, -29.8f), 0x24367a);
            lead = Cast(5, Cosmetics.BlackSuit, 0, 21, P(1.15f, Floor, -29.8f), -90, FolkHands.Work);
            if (lead != null) lead.Folk.Sitting = true;
            foreach (var (x, z, h) in new[] { (-5.6f, -29.0f, 1.5f), (-4.2f, -31.2f, 1.7f), (-2.4f, -32.4f, 1.5f), (2.8f, -32.4f, 1.5f), (4.4f, -31.2f, 1.7f), (5.6f, -29.0f, 1.5f), (-3.2f, -28.0f, 1.2f), (3.6f, -28.0f, 1.2f) }) Candles(P(x, Floor, z), h);
            // Yerde gül yaprakları.
            var r = new System.Random(4);
            var petals = Root(set, "Yapraklar");
            for (int i = 0; i < 90; i++) DecorKit.Leaf(petals, P(-6 + 12 * (float)r.NextDouble(), Floor + .02f, -32.5f + 5 * (float)r.NextDouble()), r.Next(360), 0, .07f, .05f, i % 3 == 0 ? 0xd84a5a : 0xb01c30);
            Weld(petals, 0);
        }

        void Stool(Vector3 at, int tone)
        {
            Disc(set, at + P(0, .22f, 0), .34f, .44f, 0x101014);
            Soft(set, at + P(0, .455f, 0), P(.42f, .08f, .42f), .035f, Finish(tone, .4f), "Tabure");
        }

        // ---------- Sihirbaz ----------

        Transform hat, hoop;
        void Magic()
        {
            lead = Cast(3, Cosmetics.BlackSuit, 0, 33, P(0, Floor, -29.2f), 0, FolkHands.Wand);
            if (lead != null)
            {
                // Silindir şapka ve astarı kırmızı pelerin.
                var head = lead.Folk.Bone("Head");
                var top = Put(set, "Silindir şapka", Tall(), Finish(0x101014, .7f), head.position - set.position + P(0, .315f, 0));
                top.localScale = Vector3.one * 1.5f;
                Put(top, "Kuşak", Tube(RiskRich.Hoop(P(0, .035f, 0), .101f, 24), .011f, 6, true), Finish(0xb01c30, .5f));
                top.SetParent(head, true);
                var cape = new List<Vector3>();
                for (int i = 0; i <= 22; i++) { float a = Mathf.Lerp(112, 248, i / 22f) * Mathf.Deg2Rad, r = .25f + .018f * Mathf.Sin(i * 1.9f); cape.Add(P(Mathf.Sin(a) * r * 1.15f, 1.46f, Mathf.Cos(a) * r)); }
                for (int i = 0; i < cape.Count; i++) cape[i] = P(cape[i].x, 1.23f, cape[i].z);
                var cloak = Root(lead.Folk.Frame, "Pelerin");
                for (int side = 0; side < 2; side++)
                {
                    var mesh = new Mesh { name = "Pelerin" };
                    var v = new List<Vector3>();
                    var tri = new List<int>();
                    const int Rows = 8;
                    for (int j = 0; j <= Rows; j++)
                        foreach (var q in cape)
                        {
                            float u = (float)j / Rows, k = 1 + u * .75f;
                            v.Add(P(q.x * k, Mathf.Lerp(1.23f, .14f, u), q.z * k) * 1f + (side == 0 ? default : P(-q.x, 0, -q.z).normalized * .012f));
                        }
                    int n = cape.Count;
                    for (int j = 0; j < Rows; j++) for (int i = 0; i + 1 < n; i++)
                    {
                        int a = j * n + i, b = a + 1, c = a + n, d = c + 1;
                        tri.AddRange(side == 0 ? new[] { a, b, c, b, d, c } : new[] { a, c, b, b, c, d });
                    }
                    mesh.SetVertices(v); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                    Put(cloak, "Kumaş", mesh, Finish(side == 0 ? 0x15151c : 0xa01426, side == 0 ? .5f : .35f));
                }
                Put(cloak, "Yaka", Tube(cape, .028f, 6), Finish(0xa01426, .35f));
                cloak.SetParent(lead.Folk.Bone("Spine"), true);
                var wand = Root(set, "Asa");
                Put(wand, "Değnek", Tube(new[] { P(0, 0, -.06f), P(0, .02f, .30f) }, .007f, 8), Finish(0x101014, .8f));
                Put(wand, "Ucu", Tube(new[] { P(0, .02f, .30f), P(0, .023f, .345f) }, .008f, 8), Finish(0xf6f2ea, .8f));
                var hand = lead.Folk.Bone("RightHand");
                wand.SetPositionAndRotation(hand.position + set.rotation * P(0, -.05f, .05f), set.rotation);
                wand.SetParent(hand, true);
            }
            helper = Cast(2, 6, 4, 35, P(-3.2f, Floor, -30.4f), 0, FolkHands.Wide);
            Gown(helper, 0x5a2aa0, 0xd8b8ff, .36f, .34f);
            // Yıldızlı örtülü sehpa ve ters duran şapka.
            var stand = Root(set, "Sehpa", P(1.5f, Floor, -29.0f));
            Disc(stand, P(0, .42f, 0), .62f, .84f, 0x2a1a5a);
            Disc(stand, P(0, .85f, 0), .70f, .025f, 0xd2a142);
            for (int i = 0; i < 18; i++) Ball(stand, Quaternion.Euler(0, i * 53, 0) * P(0, .14f + i * 37 % 60 * .01f, .312f), Vector3.one * .03f, 0xffe08a, true);
            hat = Root(stand, "Ters şapka", P(0, .87f, 0));
            var over = Put(hat, "Şapka", Tall(), Finish(0x101014, .7f), P(0, .26f, 0));
            over.localRotation = Quaternion.Euler(180, 0, 0);
            over.localScale = Vector3.one * 1.35f;
            hoop = Put(set, "Halka", Tube(RiskRich.Hoop(default, .62f, 40), .018f, 8, true), Finish(0xe8ecf0, .95f, .7f), P(-3.2f, -5, -30.4f));
            for (int i = 0; i < 26; i++)
            {
                var card = CardTable.NewCard(set, i * 2 % 52, (P(0, -5, 0), Quaternion.identity));
                card.enabled = false;
                card.transform.localScale = Vector3.one * 2.1f;
                cards.Add(card.transform);
            }
            for (int i = 0; i < 6; i++) doves.Add(Dove());
        }

        static Mesh tall;
        static Mesh Tall() => tall = tall ? tall : Turned(new Vector2(0, 190), new Vector2(104, 190), new Vector2(108, 180), new Vector2(96, 100), new Vector2(98, 10), new Vector2(165, 14), new Vector2(170, 4), new Vector2(98, -6), new Vector2(0, -6));

        static Mesh wing;
        Transform Dove()
        {
            var d = Root(set, "Güvercin", P(0, -5, 0));
            var white = Finish(0xf8f6f0, .3f);
            Ball(d, default, P(.11f, .10f, .20f), 0xf8f6f0);
            Ball(d, P(0, .055f, .105f), P(.066f, .066f, .07f), 0xf8f6f0);
            Ball(d, P(0, .050f, .145f), P(.016f, .014f, .03f), 0xe09a50);
            Soft(d, P(0, .0f, -.14f), P(.09f, .010f, .14f), .004f, white);
            wing = wing ? wing : Prism(Smooth(4, P(0, 0, .07f), P(.12f, 0, .09f), P(.25f, 0, .02f), P(.27f, 0, -.06f), P(.13f, 0, -.09f), P(0, 0, -.07f)).ConvertAll(q => new Vector2(q.x, q.z)), .008f);
            foreach (int s in new[] { 1, -1 })
            {
                var w = Put(Root(d, s > 0 ? "Sağ" : "Sol", P(s * .03f, .02f, 0)), "Kanat", wing, white);
                if (s < 0) w.localRotation = Quaternion.Euler(0, 0, 180);
            }
            return d;
        }

        // ---------- Caz ----------

        void Jazz()
        {
            RiskRich.GrandPiano(set, P(-4.7f, Floor, -30.6f), 0);
            Stool(P(-4.7f, Floor, -31.35f), 0x6a1020);
            var pianist = Cast(6, Cosmetics.WhiteJacket, 0, 41, P(-4.7f, Floor, -31.35f), 0, FolkHands.Work);
            if (pianist != null) pianist.Folk.Sitting = true;
            var bass = Stand(set, "Kontrbasçı", P(-1.9f, Floor, -31.2f), 8, 0, Cosmetics.WhiteJacket, 0);
            Musician.Add(bass, Musician.Kind.Bass);
            // Davul takımı.
            var kit = Root(set, "Davul", P(3.7f, Floor, -31.2f));
            Soft(kit, P(0, .04f, .1f), P(2.4f, .10f, 2.0f), .02f, Finish(0x14162a, .5f));
            void Drum(Vector3 at, float r, float h, bool lying)
            {
                var d = Disc(kit, at, r * 2, h, 0xb01c30);
                d.GetComponent<Renderer>().sharedMaterial = Finish(0xb01c30, .85f, .2f);
                if (lying) d.localRotation = Quaternion.Euler(90, 0, 0);
                var up = lying ? Vector3.forward : Vector3.up;
                var skin = Disc(kit, at + up * (h / 2 + .003f), r * 1.94f, .006f, 0xf4efe2);
                if (lying) skin.localRotation = Quaternion.Euler(90, 0, 0);
                foreach (float e in new[] { -.5f, .5f }) Put(kit, "Kasnak", Tube(RiskRich.Hoop(default, r + .006f, 30), .010f, 6, true), Finish(0xd8dce0, .9f, .6f), at + up * h * e).localRotation = lying ? Quaternion.Euler(90, 0, 0) : Quaternion.identity;
            }
            Drum(P(0, .40f, .42f), .30f, .40f, true);
            Drum(P(-.22f, .88f, .30f), .15f, .20f, false);
            Drum(P(.20f, .88f, .30f), .16f, .22f, false);
            Drum(P(.56f, .55f, -.05f), .21f, .38f, false);
            Drum(P(-.42f, .70f, -.12f), .18f, .14f, false);
            foreach (var (x, y, z, r) in new[] { (-.75f, 1.22f, .22f, .24f), (.78f, 1.28f, .24f, .27f), (-.85f, .92f, -.25f, .18f) })
            {
                Disc(kit, P(x, y / 2, z), .016f, y, 0xd8dce0);
                var cym = Disc(kit, P(x, y, z), r * 2, .008f, 0xd8a840);
                cym.GetComponent<Renderer>().sharedMaterial = Finish(0xd8a840, .85f, .7f);
                cym.localRotation = Quaternion.Euler(9, 0, x > 0 ? 8 : -8);
            }
            StreetKit.Sign(kit, "GECE", P(0, .44f, .632f), .15f, new Color(.1f, .1f, .16f), 180);
            StreetKit.Sign(kit, "CAZ", P(0, .30f, .632f), .13f, new Color(.7f, .08f, .14f), 180);
            Stool(P(3.7f, Floor + .09f, -31.75f), 0x101014);
            var drummer = Cast(1, Cosmetics.WhiteJacket, 0, 43, P(3.7f, Floor + .09f, -31.75f), 0, FolkHands.Drum);
            if (drummer != null) { drummer.Folk.Sitting = true; foreach (string h in new[] { "LeftHand", "RightHand" }) Stick(drummer.Folk, h); }
            var sax = Cast(7, Cosmetics.WhiteJacket, 0, 44, P(1.6f, Floor, -29.4f), -12, FolkHands.Sax);
            if (sax != null) Saxophone(sax.Folk);
            lead = Cast(2, 6, 2, 45, P(-.5f, Floor, -28.6f), 0, FolkHands.Fold);
            Gown(lead, 0x9a1020, 0xffc0a0, .10f, .40f);
            if (lead != null) lead.Folk.Hands = FolkHands.Mic;
            Microphone(set, P(-.47f, Floor, -28.17f), 0).localScale = P(1, .885f, 1);
            // Nota sehpaları ve neon yazı.
            foreach (float x in new[] { -1.1f, 1.0f })
            {
                Disc(set, P(x, Floor + .52f, -30.3f), .02f, 1.04f, 0xb98d45);
                Block(set, P(x, Floor + 1.08f, -30.28f), P(.46f, .32f, .012f), Finish(0x14162a, .8f), 0x14162a).localEulerAngles = P(-24, 0, 0);
            }
            StreetKit.Sign(set, "GECE CAZ", P(0, Floor + 4.55f, -33.3f), .95f, new Color(1, .55f, .35f), 180);
        }

        void Stick(Folk f, string bone)
        {
            var hand = f.Bone(bone);
            var s = Put(set, "Baget", Tube(new[] { P(0, 0, -.08f), P(0, .03f, .30f) }, .006f, 6), Finish(0xe0c090, .5f));
            s.SetPositionAndRotation(hand.position + f.Frame.rotation * P(0, -.03f, .05f), f.Frame.rotation);
            s.SetParent(hand, true);
        }

        void Saxophone(Folk f)
        {
            var brass = Finish(0xd8a840, .9f, .75f);
            var g = Root(f.Frame, "Saksafon", f.Frame.InverseTransformPoint(f.Mouth) - P(.01f, 1.50f, .14f));
            Put(g, "Ağızlık", Tube(new[] { P(.01f, 1.50f, .13f), P(.02f, 1.49f, .22f) }, .011f, 10), Finish(0x101014, .8f));
            Put(g, "Boyun", Tube(Smooth(5, P(.02f, 1.49f, .22f), P(.03f, 1.47f, .30f), P(.05f, 1.38f, .33f)), .013f, 10), brass);
            // Aşağı doğru genişleyen gövde, dipte kıvrılıp yukarı açılan kalak.
            var path = Smooth(6, P(.05f, 1.38f, .33f), P(.08f, 1.10f, .31f), P(.11f, .82f, .29f), P(.12f, .70f, .33f), P(.12f, .71f, .42f), P(.10f, .84f, .46f), P(.09f, .98f, .49f));
            for (int i = 0; i + 1 < path.Count; i++) Put(g, "Gövde", Tube(new[] { path[i], path[i + 1] }, Mathf.Lerp(.016f, .046f, (float)i / path.Count), 12), brass);
            var bell = Put(g, "Kalak", Turned(new Vector2(92, 90), new Vector2(66, 40), new Vector2(48, 0), new Vector2(44, 0), new Vector2(60, 38), new Vector2(84, 88)), brass, P(.09f, .97f, .487f));
            bell.localRotation = Quaternion.Euler(12, 0, 0);
            for (int i = 0; i < 9; i++) Disc(g, Vector3.Lerp(P(.06f, 1.32f, .355f), P(.115f, .84f, .325f), i / 8f), .022f, .008f, 0xf0dca0).localRotation = Quaternion.Euler(85, 0, 0);
            Weld(g, 0);
            g.SetParent(f.Bone("Spine"), true);
        }

        // ---------- Dans ----------

        void Dance()
        {
            int[] tones = { 0xe03a78, 0x2a9ad0, 0xe8a828, 0xe03a78, 0x2a9ad0, 0xe8a828 };
            for (int i = 0; i < 6; i++)
            {
                var d = Cast(2, 6, 1 + i % 5, 51 + i, Slot(0, i), 0, FolkHands.Wide, 0xe6cfba, tones[i]);
                if (d == null) break;
                int tone = tones[i];
                Gown(d, tone, 0xfff0c0, .56f, .36f);
                foreach (string h in new[] { "LeftHand", "RightHand" }) d.Things.Add(Plumes(d.Folk.Bone(h), d.Folk.Frame, P(0, .02f, .05f), 9, 72, .62f, tone, 0xfff4e4));
                Plumes(d.Folk.Bone("Head"), d.Folk.Frame, P(0, .37f, -.03f), 7, 48, .50f, tone, 0xfff4e4);
                if (i == 1) lead = d;
            }
            // Arkada parlayan büyük deniz yıldızları ve inci dizileri.
            for (int k = 0; k < 9; k++)
                for (int i = 0; i < 14; i++) Ball(set, P(-6.4f + k * 1.6f, Floor + 5.6f - i * .34f, -32.8f + .14f * Mathf.Sin(i + k)), Vector3.one * (.07f + .03f * (i % 2)), new[] { 0xffd0e4, 0xd0f0ff, 0xfff0c8 }[(k + i) % 3], true);
        }

        // Altı dansçının dört düzeni: sıra, halka, iki dizi, martı kanadı.
        static Vector3 Slot(int form, int i)
        {
            switch (form)
            {
                case 0: return P(-4.6f + i * 1.84f, Floor, -29.4f);
                case 1: { float a = i * 60 * Mathf.Deg2Rad; return P(Mathf.Sin(a) * 3.0f, Floor, -30.2f + Mathf.Cos(a) * 1.7f); }
                case 2: return P(-2.6f + i % 3 * 2.6f + (i > 2 ? .9f : -.4f), Floor, i > 2 ? -31.4f : -28.9f);
                default: return P((i - 2.5f) * 1.75f, Floor, -28.5f - Mathf.Abs(i - 2.5f) * .95f);
            }
        }

        // ---------- Yıldız şarkıcı ----------

        void Star()
        {
            lead = Cast(2, 6, 3, 61, P(0, Floor, -28.8f), 0, FolkHands.Mic);
            Gown(lead, 0xe8e2f4, 0xffffff, .06f, .46f);
            if (lead != null)
            {
                var hand = lead.Folk.Bone("RightHand");
                var mic = Root(set, "Mikrofon");
                Put(mic, "Sap", Tube(new[] { P(0, -.10f, .02f), P(0, .06f, 0) }, .013f, 10), Finish(0xe8ecf4, .9f, .6f));
                Ball(mic, P(0, .085f, -.005f), P(.05f, .06f, .05f), 0x2a2c34);
                mic.SetPositionAndRotation(hand.position + lead.Folk.Frame.rotation * P(0, .02f, .035f), lead.Folk.Frame.rotation);
                mic.SetParent(hand, true);
                Plumes(lead.Folk.Bone("Head"), lead.Folk.Frame, P(0, .36f, -.04f), 9, 62, .42f, 0xf4f0ff, 0xc8d8ff);
            }
            RiskRich.GrandPiano(set, P(5.2f, Floor, -31.2f), 200);
            var seat = P(5.2f, Floor, -31.2f) + Quaternion.Euler(0, 200, 0) * P(0, 0, -.75f);
            Stool(seat, 0x24367a);
            var pianist = Cast(5, Cosmetics.WhiteJacket, 0, 62, seat, 200, FolkHands.Work);
            if (pianist != null) pianist.Folk.Sitting = true;
            int n = 0;
            foreach (var (x, z, kind) in new[] { (-5.6f, -31.4f, Musician.Kind.Violin), (-4.3f, -31.9f, Musician.Kind.Violin), (-3.0f, -32.2f, Musician.Kind.Violin), (2.9f, -32.1f, Musician.Kind.Bass) })
                Musician.Add(Stand(set, "Çalgıcı", P(x, Floor, z), -x * 3, new[] { 0, 7, 4, 1 }[n++], Cosmetics.WhiteJacket, 0), kind);
            for (int i = 0; i < 2; i++)
            {
                var d = Cast(2, 6, 1 + i * 4, 64 + i, P(i * 4.4f - 2.2f, Floor, -30.3f), 0, FolkHands.Wide, 0xd8d2e4, 0x24367a);
                if (d == null) continue;
                Gown(d, 0x24367a, 0x9ac0ff, .50f, .34f);
                foreach (string h in new[] { "LeftHand", "RightHand" }) d.Things.Add(Plumes(d.Folk.Bone(h), d.Folk.Frame, P(0, .02f, .05f), 7, 60, .5f, 0xdfe8ff, 0x9ac0ff));
            }
            // Işıklı dev yıldız ve basamaklar.
            var star = Root(set, "Yıldız", P(0, Floor + 3.5f, -33.1f));
            for (int ring = 0; ring < 3; ring++)
            {
                var pts = new List<Vector3>();
                for (int i = 0; i < 10; i++) { float r = (i % 2 == 0 ? 1 : .42f) * (2.5f - ring * .45f), a = i * 36 * Mathf.Deg2Rad; pts.Add(P(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0)); }
                Put(star, "Neon", Tube(pts, .035f, 6, true), Shapes.Paint(new[] { 0xfff2d0, 0xffb0d8, 0xa8c8ff }[ring], true));
            }
            StreetKit.Sign(set, "DENİZ ILGAZ", P(0, Floor + .95f, -33.0f), .62f, new Color(1, .92f, .80f), 180);
            Shower();
        }

        void Shower()
        {
            confetti = Root(set, "Konfeti", P(0, 7.0f, -28.6f)).gameObject.AddComponent<ParticleSystem>();
            confetti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = confetti.main;
            main.duration = 5;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 6;
            main.startSpeed = .4f;
            main.startSize = new ParticleSystem.MinMaxCurve(.03f, .06f);
            main.gravityModifier = .055f;
            main.maxParticles = 500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0, 6.28f);
            var emit = confetti.emission;
            emit.rateOverTime = 85;
            var shape = confetti.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = P(13, .1f, 5);
            var turn = confetti.rotationOverLifetime;
            turn.enabled = true;
            turn.separateAxes = true;
            turn.x = 4; turn.y = 3; turn.z = 5;
            var draw = confetti.GetComponent<ParticleSystemRenderer>();
            draw.renderMode = ParticleSystemRenderMode.Mesh;
            draw.mesh = Rounded(P(1, .04f, .6f), .02f);
            draw.sharedMaterial = Finish(0xf0c860, .9f, .6f);
        }

        // ---------- Oyun ----------

        void Perform(float dt)
        {
            float t = Time.time - began;
            var eye = HouseMode.Eye.transform.position;
            var local = palace.transform.InverseTransformPoint(eye);
            // Uzaktan duruşlar seyrek hesaplanır; sahne görüş dışındaysa hiç hesaplanmaz.
            int every = local.z > -8 || local.y > 5.5f && local.z > -14 ? 2 : 1;
            var cam = HouseMode.Eye.transform;
            if (Vector3.Angle(cam.forward, palace.transform.TransformPoint(P(0, 2.4f, -30)) - eye) > 78 && !palace.Life.Watching) every = 6;
            for (int i = 0; i < flames.Count; i++) if (flames[i]) flames[i].localScale = P(.020f, .058f + .010f * Mathf.Sin(t * 11 + i * 2.3f), .020f);
            if (act == 1) Trick(t);
            if (act == 3) Steps(t, dt);
            if (act == 4) Sing(t, dt);
            if (act == 2 && lead != null)
            {
                lead.Folk.Talking = Mathf.Repeat(t, 37) > 18.5f;
                lead.Folk.Frame.localRotation = Quaternion.Euler(0, 14 * Mathf.Sin(t * .7f), 0);
            }
            if (Time.frameCount % every != 0) return;
            foreach (var p in cast)
            {
                bool sits = p.Folk.Sitting;
                p.Folk.Bend = sits ? 8 + 4 * Mathf.Sin(t * 1.6f + p.Phase) : act == 1 && p == helper ? 0 : 3 * Mathf.Sin(t * 1.9f + p.Phase);
                if (p != helper || act != 1 || !levitating) p.Folk.Look = p.Folk.Frame.TransformPoint(P(Mathf.Sin(t * .5f + p.Phase) * (sits ? .2f : 1.6f), sits ? .9f : 1.3f, sits ? .6f : 4));
                else p.Folk.Look = null;
                p.Folk.Tick(dt * every, act == 3 || act == 4 && p != lead ? p.Mover?.Speed ?? 0 : p.Mover?.Speed ?? 0);
            }
        }

        bool levitating;
        // Otuz saniyelik numara: kartlar havalanır ve kaybolur, şapkadan güvercinler çıkar, yardımcı havada asılı kalır.
        void Trick(float t)
        {
            float k = Mathf.Repeat(t, 34);
            for (int i = 0; i < cards.Count; i++)
            {
                float a = i * 360f / cards.Count + t * 62, u = Mathf.Clamp01((k - 1 - i * .11f) / 1.6f), gone = Mathf.Clamp01((k - 10 - i * .02f) / .3f);
                float high = Floor + 1.45f + .75f * Mathf.Sin(a * Mathf.Deg2Rad * 2 + t) * u;
                var orbit = P(Mathf.Sin(a * Mathf.Deg2Rad) * 1.75f, high, -29.2f + Mathf.Cos(a * Mathf.Deg2Rad) * 1.15f);
                var from = P(1.5f, Floor + .9f, -29.0f);
                cards[i].localPosition = u <= 0 ? P(0, -5, 0) : Vector3.Lerp(from, orbit, Mathf.SmoothStep(0, 1, u));
                cards[i].localRotation = Quaternion.Euler(0, a, 0) * Quaternion.Euler(90 + 20 * Mathf.Sin(t * 3 + i), 0, t * 90 + i * 30);
                cards[i].localScale = Vector3.one * (2.1f * (1 - gone) + .0001f);
            }
            for (int i = 0; i < doves.Count; i++)
            {
                float s = k - 11.5f - i * .7f, u = Mathf.Clamp01(s / 1.4f), back = Mathf.Clamp01((k - 21.5f - i * .25f) / 1.5f);
                var d = doves[i];
                if (s < 0 || back >= 1) { d.localPosition = P(0, -5, 0); continue; }
                // Seyircinin üstünden geniş bir tur atıp sahneye dönerler.
                float a = (s * 47 + i * 24) * Mathf.Deg2Rad;
                Vector3 Ring(float x) => P(Mathf.Sin(x) * (4.8f + i * .3f), Floor + 3.0f + .5f * Mathf.Sin(x * 1.7f + i), -26.0f + Mathf.Cos(x) * 4.4f);
                var home = P(1.5f, Floor + 1.15f, -29.0f);
                var at = Vector3.Lerp(Vector3.Lerp(home, Ring(a), Mathf.SmoothStep(0, 1, u)), home, Mathf.SmoothStep(0, 1, back));
                var to = at - d.localPosition;
                if (to.sqrMagnitude is > .000001f and < 4) d.localRotation = Quaternion.Slerp(d.localRotation, Quaternion.LookRotation(to), 1 - Mathf.Exp(-Time.deltaTime * 6));
                d.localPosition = at;
                float flap = 44 * Mathf.Sin(t * 17 + i * 1.3f) + 8;
                d.Find("Sağ").localRotation = Quaternion.Euler(0, 0, flap);
                d.Find("Sol").localRotation = Quaternion.Euler(0, 0, -flap);
            }
            if (helper == null) return;
            // Havada yatan yardımcı ve üstünden geçen halka.
            float lift = Mathf.SmoothStep(0, 1, (k - 24) / 2) * (1 - Mathf.SmoothStep(0, 1, (k - 31.5f) / 2));
            levitating = lift > .01f;
            var f = helper.Folk;
            f.Hands = levitating ? FolkHands.Swing : FolkHands.Wide;
            f.Frame.localRotation = Quaternion.Euler(0, 90 * lift, 0) * Quaternion.Euler(-88 * lift, 0, 0);
            f.Frame.localPosition = Vector3.Lerp(helper.Home, P(-3.9f, Floor + 1.45f + .05f * Mathf.Sin(t * 1.4f), -30.4f), lift);
            float pass = Mathf.Clamp01((k - 26.6f) / 4);
            hoop.localPosition = pass is > 0 and < 1 ? P(Mathf.Lerp(-4.6f, -1.6f, Mathf.PingPong(pass * 2, 1)), Floor + 1.52f, -30.4f) : P(0, -5, 0);
            hoop.localRotation = Quaternion.Euler(0, 0, 90) * Quaternion.Euler(0, t * 60, 0);
            if (lead != null) lead.Folk.Frame.localRotation = Quaternion.RotateTowards(lead.Folk.Frame.localRotation, Quaternion.Euler(0, levitating ? -65 : k is > 11 and < 20 ? 45 : 0, 0), Time.deltaTime * 90);
        }

        // Her sekiz vuruşta düzen değişir; adımlar kısa, dönüşler ezgiyle birliktedir.
        void Steps(float t, float dt)
        {
            const float Bar = 7.488f;
            int form = (int)(t / Bar) % 4;
            float in01 = Mathf.Repeat(t, Bar) / Bar;
            for (int i = 0; i < cast.Count; i++)
            {
                var p = cast[i];
                var from = Slot((form + 3) % 4, i);
                var to = Slot(form, i);
                if (form == 1) { var c = P(0, Floor, -30.2f); var d = to - c; d.z *= 3.0f / 1.7f; d = Quaternion.Euler(0, Mathf.Max(0, in01 - .3f) * 260, 0) * d; d.z *= 1.7f / 3.0f; to = c + d; }
                if (form == 2) from = Rotated(from, i);
                var at = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, in01 / .3f));
                at.x += .16f * Mathf.Sin(t * Mathf.PI / .936f);
                at.y = Floor + .035f * Mathf.Abs(Mathf.Sin(t * Mathf.PI / .468f));
                var frame = p.Folk.Frame;
                float speed = (at - frame.localPosition).magnitude / Mathf.Max(.001f, dt);
                p.Mover ??= new FolkWalker { Folk = p.Folk };
                p.Mover.Speed = Mathf.Lerp(p.Mover.Speed, Mathf.Min(1.3f, speed), 1 - Mathf.Exp(-dt * 6));
                frame.localPosition = at;
                float spin = in01 > .62f && form != 1 ? Mathf.SmoothStep(0, 1, (in01 - .62f - i * .02f) / .2f) * 360 : 0;
                frame.localRotation = Quaternion.Euler(0, spin + 12 * Mathf.Sin(t * Mathf.PI / .936f + i), 0);
            }
        }
        static Vector3 Rotated(Vector3 at, int i)
        {
            var c = P(0, Floor, -30.2f);
            var d = at - c; d.z *= 3.0f / 1.7f;
            d = Quaternion.Euler(0, .7f * 260, 0) * d; d.z *= 1.7f / 3.0f;
            return c + d;
        }

        void Sing(float t, float dt)
        {
            if (lead == null) return;
            float song = Mathf.Repeat(t, 47.36f);
            lead.Folk.Talking = song % 11.84f < 10.2f;
            lead.Folk.Hands = FolkHands.Mic;
            // Sahnenin önünde ağır ağır gezinir.
            var to = P(2.6f * Mathf.Sin(t * .21f), Floor, -28.5f + .5f * Mathf.Sin(t * .17f));
            var frame = lead.Folk.Frame;
            lead.Mover ??= new FolkWalker { Folk = lead.Folk };
            lead.Mover.Speed = Mathf.Min(.7f, (to - frame.localPosition).magnitude / Mathf.Max(.001f, dt));
            frame.localPosition = to;
            frame.localRotation = Quaternion.Euler(0, 34 * Mathf.Cos(t * .21f), 0);
            foreach (var p in cast)
            {
                if (p == lead || p.Folk.Sitting) continue;
                p.Folk.Frame.localPosition = p.Home + P(.35f * Mathf.Sin(t * 1.06f), 0, 0);
                p.Folk.Frame.localRotation = Quaternion.Euler(0, 16 * Mathf.Sin(t * 1.06f + 1), 0);
            }
            if (confetti && song > 23.7f && song < 24.4f && !confetti.isPlaying) confetti.Play();
        }

        // ---------- Denemeler ----------

        /// <summary>Resim çekerken perdeyi hemen açar.</summary>
        internal void Snap() { snap = true; }
    }
}
