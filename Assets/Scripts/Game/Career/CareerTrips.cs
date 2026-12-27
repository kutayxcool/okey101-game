using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Kendi malımızın üstümüzdeki hâli: on sekiz etkinin görüntüsü, sesi ve yürüyüşe katkısı. Hesap CareerState.Craft.cs'tedir;
    /// burası yalnız gösterir. Her hâl yumuşak girer, yumuşak çıkar.
    /// </summary>
    internal sealed class CareerTrips : MonoBehaviour
    {
        internal static CareerTrips Current { get; private set; }
        static CareerState S => CareerMode.State;
        static readonly int Kinds = CareerState.Trips.Length;

        readonly float[] level = new float[Kinds];
        float On(Trip t) => level[(int)t];
        Volume glass;
        ColorAdjustments colour;
        Vignette rim;
        LensDistortion bend;
        ChromaticAberration split;
        FilmGrain grain;
        Light lamp;
        AudioSource voice;
        AudioLowPassFilter muffle;
        float laugh = 3, hic = 2, meow = 4, snore = 3, rumour = 2, tickle = 2, puff, step, jolt, badge, fall, twinkle;
        Vector3 last;
        bool any;

        internal static CareerTrips Begin(Transform root)
        {
            var me = Root(root, "Hâller").gameObject.AddComponent<CareerTrips>();
            Current = me;
            me.glass = me.gameObject.AddComponent<Volume>();
            me.glass.isGlobal = true;
            me.glass.priority = 52;
            me.glass.enabled = false;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            me.glass.profile = p;
            me.colour = p.Add<ColorAdjustments>(false);
            me.rim = p.Add<Vignette>(false);
            me.bend = p.Add<LensDistortion>(false);
            me.split = p.Add<ChromaticAberration>(false);
            me.grain = p.Add<FilmGrain>(false);
            me.voice = HouseSounds.Source(me.transform);
            me.voice.spatialBlend = 0;
            RenderPipelineManager.beginCameraRendering += me.Tip;
            RenderPipelineManager.endCameraRendering += me.Untip;
            return me;
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= Tip;
            RenderPipelineManager.endCameraRendering -= Untip;
            if (glass && glass.profile) Destroy(glass.profile);
            if (muffle) Destroy(muffle);
            HouseWalker.Rise = 0;
            HouseWalker.Drag = 1;
            HouseWalker.Quick = 1;
            if (Current == this) Current = null;
        }

        /// <summary>Tur ve denemeler için: hâlleri beklemeden yerine oturtur.</summary>
        internal void Snap()
        {
            for (int i = 0; i < Kinds; i++) level[i] = S.Feels((Trip)i) ? 1 : 0;
            laugh = hic = meow = puff = snore = rumour = tickle = 0;
        }

        void Update()
        {
            if (S == null || !HouseMode.Eye) return;
            int mask = S.TripsNow;
            any = false;
            for (int i = 0; i < Kinds; i++)
            {
                level[i] = Mathf.MoveTowards(level[i], (mask >> i & 1) == 1 ? 1 : 0, Time.deltaTime * .7f);
                any |= level[i] > 0;
            }
            Bootstrap.Current.UI.PouchBar();
            if (Time.unscaledTime > badge) { badge = Time.unscaledTime + .5f; Bootstrap.Current.UI.TripBadge(); }
            Look();
            Walk();
            Fly();
            Beacons();
            Bootstrap.Current.UI.CatFace(On(Trip.Meow), speed);
            if (any) Voices();
        }

        // ---------- Görüntü ----------

        void Look()
        {
            if (glass.enabled != any) glass.enabled = any;
            float t = Time.time;
            if (On(Trip.Deep) > 0 && !muffle && HouseMode.Eye.GetComponent<AudioListener>()) muffle = HouseMode.Eye.gameObject.AddComponent<AudioLowPassFilter>();
            if (muffle)
            {
                muffle.cutoffFrequency = Mathf.Lerp(22000, 750, Mathf.Sqrt(On(Trip.Deep)));
                if (On(Trip.Deep) <= 0) { Destroy(muffle); muffle = null; }
            }
            bool disco = On(Trip.Disco) > 0;
            if (disco && !lamp)
            {
                lamp = Root(transform, "Disko ışığı").gameObject.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = 14;
                lamp.shadows = LightShadows.None;
            }
            if (lamp)
            {
                lamp.enabled = disco;
                lamp.transform.position = HouseMode.Eye.transform.position + new Vector3(Mathf.Sin(t * 2.1f), .4f, Mathf.Cos(t * 2.1f)) * 1.3f;
                lamp.color = Color.HSVToRGB(Mathf.Repeat(Mathf.Floor(t * 2.2f) * .37f, 1), .85f, 1);
                lamp.intensity = On(Trip.Disco) * (3.5f + 3 * Mathf.Abs(Mathf.Sin(t * 6.9f)));
            }
            if (!any) return;

            void Set(VolumeParameter<float> p, float v) { p.overrideState = true; p.value = v; }
            float rainbow = On(Trip.Rainbow), retro = On(Trip.Retro), frost = On(Trip.Frost), deep = On(Trip.Deep), dragon = On(Trip.Dragon);
            Set(colour.hueShift, rainbow * (Mathf.PingPong(t * 55, 340) - 170));
            Set(colour.saturation, 38 * rainbow + 24 * On(Trip.Disco) + 14 * On(Trip.Eagle) - 100 * retro);
            Set(colour.contrast, 24 * retro + 12 * On(Trip.Eagle));
            Set(colour.postExposure, .12f * On(Trip.Glitter) + (retro > 0 ? retro * .10f * (Mathf.PerlinNoise(t * 9, 0) - .5f) : 0));
            var tint = Color.white;
            tint = Color.Lerp(tint, new Color(.74f, .92f, 1.12f), frost);
            tint = Color.Lerp(tint, new Color(.46f, .82f, .98f), deep);
            tint = Color.Lerp(tint, new Color(1.12f, .90f, .78f), dragon * .6f);
            tint = Color.Lerp(tint, new Color(1.08f, 1.0f, .84f), retro * .7f);
            if (disco) tint = Color.Lerp(tint, Color.HSVToRGB(Mathf.Repeat(Mathf.Floor(t * 2.2f) * .37f, 1), .55f, 1.15f), .45f * On(Trip.Disco));
            colour.colorFilter.overrideState = true;
            colour.colorFilter.value = tint;
            rim.color.overrideState = true;
            rim.color.value = frost > .01f ? Color.Lerp(Color.black, new Color(.80f, .94f, 1), frost) : disco ? Color.HSVToRGB(Mathf.Repeat(t * .35f, 1), .8f, .7f) : Color.black;
            // Uyku bastıkça göz kapakları ağır ağır iner.
            float lids = On(Trip.Snore) * (.30f + .34f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * .9f)), 2));
            Set(rim.intensity, Mathf.Max(lids, Mathf.Max(Mathf.Max(.34f * retro, 0.56f * frost), Mathf.Max(.44f * On(Trip.Disco), .34f * On(Trip.Tiny)))));
            Set(rim.smoothness, Mathf.Lerp(.45f, .8f, On(Trip.Snore)));
            Set(bend.intensity, deep * (.18f * Mathf.Sin(t * .9f)) - .28f * On(Trip.Tiny) + .22f * On(Trip.Giant) + .10f * On(Trip.Slow) * Mathf.Sin(t * .5f));
            Set(bend.scale, 1 + .06f * deep + .08f * Mathf.Max(On(Trip.Tiny), On(Trip.Giant)));
            Set(split.intensity, Mathf.Clamp01(.5f * deep + .4f * rainbow + .35f * On(Trip.Slow)));
            grain.type.overrideState = true;
            grain.type.value = FilmGrainLookup.Medium4;
            Set(grain.intensity, .9f * retro);
        }

        Camera tipped;
        Quaternion straight;
        float field;

        // Kamera yalnız çizilirken döner: yürüyüş, nişan ve etkileşim düz bakışla hesaplanır.
        void Tip(ScriptableRenderContext _, Camera cam)
        {
            if (!any || cam != HouseMode.View || cam.targetTexture) return;
            float t = Time.time, up = On(Trip.Upside);
            tipped = cam;
            straight = cam.transform.rotation;
            field = cam.fieldOfView;
            float quake = On(Trip.Giant) * thud * Mathf.Sin(t * 46) * .7f;
            float roll = quake + 180 * Mathf.SmoothStep(0, 1, up) + 5 * On(Trip.Deep) * Mathf.Sin(t * .7f) + 2.2f * On(Trip.Giggle) * Mathf.Sin(t * 21) * Mathf.Clamp01(jolt);
            float nod = 5 * On(Trip.Hiccup) * Mathf.Clamp01(jolt * 2 - 1) + 1.5f * On(Trip.Slow) * Mathf.Sin(t * .45f) - 9 * On(Trip.Snore) * Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * .9f)), 3);
            roll += 1.6f * On(Trip.Tickle) * Mathf.Sin(t * 17) * Mathf.Clamp01(jolt * 2);
            cam.transform.rotation = straight * Quaternion.Euler(-nod, 0, roll);
            cam.fieldOfView = field + 9 * On(Trip.Feather) * Mathf.Clamp01(speed / 3) - 6 * On(Trip.Eagle) + 5 * On(Trip.Tiny);
        }

        void Untip(ScriptableRenderContext _, Camera cam)
        {
            if (cam != tipped) return;
            cam.transform.rotation = straight;
            cam.fieldOfView = field;
            tipped = null;
        }

        // ---------- Yürüyüş ----------

        float speed, hop, thud;
        int stepped;

        void Walk()
        {
            var at = HouseMode.Walker.transform.position;
            var d = at - last;
            last = at;
            d.y = 0;
            float now = Time.deltaTime > 0 && d.magnitude < 1 ? d.magnitude / Time.deltaTime : 0;
            speed = Mathf.Lerp(speed, now, 1 - Mathf.Exp(-8 * Time.deltaTime));
            hop = speed > .4f ? hop + Time.deltaTime * (4.5f + speed) : Mathf.MoveTowards(hop, Mathf.Ceil(hop / Mathf.PI) * Mathf.PI, Time.deltaTime * 6);
            float bounce = Mathf.Abs(Mathf.Sin(hop));
            thud = Mathf.Max(0, thud - Time.deltaTime * 4);
            // Devin her adımında yer sarsılır, toz kalkar.
            int foot = Mathf.FloorToInt(hop / Mathf.PI);
            if (foot != stepped)
            {
                stepped = foot;
                if (On(Trip.Giant) > .5f && speed > .6f)
                {
                    thud = 1;
                    var floor = HouseMode.Walker.transform.position + HouseMode.Walker.transform.forward * 1.1f;
                    for (int i = 0; i < 6; i++) Puff(floor + new Vector3(Random.Range(-.5f, .5f), .08f, Random.Range(-.5f, .5f)), Random.insideUnitSphere * .8f, Random.Range(.6f, 1), .15f, .55f, .3f, Draw(Art.Steam, 0xc8b8a0));
                    Say(CitySounds.Thud, .55f);
                }
            }
            float rise = -1.02f * Mathf.SmoothStep(0, 1, On(Trip.Tiny)) + .58f * Mathf.SmoothStep(0, 1, On(Trip.Giant)) + .34f * On(Trip.Bouncy) * bounce + .16f * On(Trip.Tickle) * bounce
                + On(Trip.Feather) * (.10f + .07f * Mathf.Sin(Time.time * 1.7f));
            // Tavanın içine girilmez.
            if (rise > .05f && Physics.Raycast(HouseMode.Walker.transform.position + Vector3.up * 1.4f, Vector3.up, out var roof, .4f + rise, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) rise = Mathf.Min(rise, Mathf.Max(0, roof.distance - .38f));
            HouseWalker.Rise = rise;
            HouseWalker.Drag = Mathf.Lerp(1, .28f, On(Trip.Slow));
            HouseWalker.Quick = (1 + .35f * On(Trip.Feather)) * (1 - .38f * On(Trip.Slow)) * (1 - .22f * On(Trip.Deep)) * (1 + .14f * On(Trip.Giant)) * (1 - .15f * On(Trip.Tiny)) * (1 - .25f * On(Trip.Snore)) * (1 + .18f * On(Trip.Tickle));
        }

        // ---------- Uçuşan parçalar: sim, alev, buhar, baloncuk ----------

        enum Art { Flame, Steam, Bubble, Star, Down }
        sealed class Speck { public Transform T; public Renderer R; public Vector3 V; public float Age, Life, From, To, Float, Spin, Turn; }
        static readonly Dictionary<int, Material> arts = new();

        // Küçük resimler koddan çizilir: yumuşak alev ve buhar, parlak kenarlı baloncuk, dört kollu yıldız, tüy.
        static Material Draw(Art art, int rgb)
        {
            int key = (int)art << 24 | rgb;
            if (arts.TryGetValue(key, out var m) && m) return m;
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var dots = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + .5f) / N * 2 - 1, v = (y + .5f) / N * 2 - 1, r = Mathf.Sqrt(u * u + v * v), a, light = 1;
                    switch (art)
                    {
                        case Art.Bubble:
                            float edge = Mathf.Exp(-Mathf.Pow((r - .86f) / .07f, 2)), shine = Mathf.Exp(-((u + .38f) * (u + .38f) + (v - .42f) * (v - .42f)) / .022f), low = Mathf.Exp(-((u - .36f) * (u - .36f) + (v + .46f) * (v + .46f)) / .010f);
                            a = r > .97f ? 0 : Mathf.Clamp01(.10f + .75f * edge + shine + .5f * low);
                            break;
                        case Art.Star:
                            a = Mathf.Clamp01(Mathf.Exp(-r * r / .02f) + Mathf.Clamp01(1 - r) * Mathf.Max(Mathf.Exp(-u * u / .0035f), Mathf.Exp(-v * v / .0035f)));
                            break;
                        case Art.Down:
                            float mid = .16f * v * v, wide = .30f * Mathf.Sqrt(Mathf.Clamp01(1 - v * v)) * (.75f + .25f * Mathf.Sin(v * 40));
                            float off = Mathf.Abs(u - mid);
                            a = Mathf.Clamp01((wide - off) * 14);
                            light = off < .03f ? .78f : 1;
                            break;
                        default:
                            a = Mathf.Pow(Mathf.Clamp01(1 - r), art == Art.Flame ? 1.1f : 1.6f);
                            break;
                    }
                    dots[y * N + x] = new Color(light, light, light, a);
                }
            tex.SetPixels(dots);
            tex.Apply(true, true);
            float clear = art switch { Art.Steam => .60f, Art.Flame => .85f, _ => 1 };
            m = Bootstrap.Transparent(Bootstrap.Current.unlit, new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, clear));
            m.SetTexture("_BaseMap", tex);
            // Alev ile yıldız ışık gibi üst üste biner.
            if (art is Art.Flame or Art.Star) m.SetFloat("_DstBlend", (float)BlendMode.One);
            return arts[key] = m;
        }
        readonly List<Speck> air = new();
        readonly Stack<Speck> spare = new();
        const int MostSpecks = 90;

        void Puff(Vector3 at, Vector3 v, float life, float from, float to, float rise, Material m, float spin = 0)
        {
            if (air.Count >= MostSpecks) return;
            Speck s;
            if (spare.Count > 0) s = spare.Pop();
            else
            {
                var t = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
                t.name = "Parça";
                t.SetParent(transform, false);
                DestroyImmediate(t.GetComponent<Collider>());
                s = new Speck { T = t, R = t.GetComponent<Renderer>() };
                s.R.shadowCastingMode = ShadowCastingMode.Off;
                StreetBuilder.SetLayer(t, StreetBuilder.Outside);
            }
            s.R.sharedMaterial = m;
            s.T.gameObject.SetActive(true);
            s.T.position = at;
            (s.V, s.Age, s.Life, s.From, s.To, s.Float, s.Spin, s.Turn) = (v, 0, life, from, to, rise, spin, spin == 0 ? 0 : Random.Range(0, 360));
            s.T.localScale = Vector3.one * from;
            Face(s);
            air.Add(s);
        }

        static void Face(Speck s) => s.T.rotation = HouseMode.Eye.transform.rotation * Quaternion.Euler(0, 0, s.Turn + s.Spin * s.Age);

        static readonly int[] sparkle = { 0xffe89a, 0xffc0e0, 0xa8f0ff, 0xd8ffb0 }, flame = { 0xffc850, 0xff8a22, 0xe83c14 }, tones = { 0xd8f4ff, 0xffd8f4, 0xe0ffe0 };

        void Fly()
        {
            float dt = Time.deltaTime;
            for (int i = air.Count - 1; i >= 0; i--)
            {
                var s = air[i];
                s.Age += dt;
                if (s.Age >= s.Life) { s.T.gameObject.SetActive(false); spare.Push(s); air.RemoveAt(i); continue; }
                float k = s.Age / s.Life;
                s.V += Vector3.up * (s.Float * dt);
                s.V *= 1 - dt * 1.2f;
                s.T.position += s.V * dt;
                // Büyüyerek açılır, son üçte birinde küçülüp söner.
                s.T.localScale = Vector3.one * (Mathf.Lerp(s.From, s.To, k) * Mathf.Clamp01((1 - k) * 3));
                Face(s);
            }
            if (!any || HouseHud.Frozen) return;
            var eye = HouseMode.Eye.transform;
            Vector3 mouth = eye.position + eye.forward * .30f - eye.up * .16f, ahead = eye.forward;
            puff -= dt;
            if (puff <= 0)
            {
                puff = .055f;
                float t = Time.time;
                // Alev soluğu: her üç saniyede bir uzun bir nefes.
                if (On(Trip.Dragon) > .4f && Mathf.Repeat(t, 3) < .8f)
                    for (int i = 0; i < 4; i++) Puff(mouth, ahead * Random.Range(2.4f, 4.4f) + Random.insideUnitSphere * .45f, Random.Range(.4f, .75f), .07f, .62f, 1.4f, Draw(Art.Flame, flame[Random.Range(0, 3)]), Random.Range(-90f, 90f));
                if (On(Trip.Frost) > .4f && Mathf.Repeat(t, 2.6f) < .9f)
                    Puff(mouth, ahead * Random.Range(.5f, .9f) + Random.insideUnitSphere * .12f, Random.Range(1.1f, 1.7f), .10f, .62f, .35f, Draw(Art.Steam, 0xe8f6ff), 20);
                if (On(Trip.Bubble) > .4f && Mathf.Repeat(t, 1.9f) < .7f && Random.value < .7f)
                    Puff(mouth, ahead * Random.Range(.5f, 1.1f) + Random.insideUnitSphere * .25f, Random.Range(1.8f, 3), .05f, Random.Range(.10f, .24f), .30f, Draw(Art.Bubble, tones[Random.Range(0, 3)]));
            }
            step += speed * dt;
            if (On(Trip.Feather) > .4f && (fall -= dt) <= 0)
            {
                fall = Random.Range(.25f, .5f);
                Puff(eye.position + ahead * Random.Range(1.2f, 2.6f) + eye.right * Random.Range(-1.2f, 1.2f) + Vector3.up * .9f, new Vector3(Random.Range(-.3f, .3f), -.35f, 0), Random.Range(2.4f, 3.4f), .13f, .15f, -.12f, Draw(Art.Down, 0xfaf6ec), Random.Range(-70f, 70f));
            }
            if (On(Trip.Glitter) > .3f && (step > .10f || (twinkle -= dt) <= 0))
            {
                (step, twinkle) = (0, .16f);
                var foot = HouseMode.Walker.transform.position;
                for (int i = 0; i < 3; i++) Puff(foot + new Vector3(Random.Range(-.45f, .45f), Random.Range(.1f, 1.5f), Random.Range(-.45f, .45f)) * 1.4f + new Vector3(ahead.x, 0, ahead.z).normalized * 1.3f, Random.insideUnitSphere * .3f, Random.Range(1.1f, 2), .07f, .20f, -.4f, Draw(Art.Star, sparkle[Random.Range(0, 4)]), Random.Range(-120f, 120f));
            }
        }

        // ---------- Malı tadan müşteri ----------

        /// <summary>Müşterinin ağzından ve üstünden çıkanlar; saniyede on dört kez çağrılır.</summary>
        internal void Breathe(Vector3 mouth, Vector3 ahead, Vector3 foot, int mask, float size, float age)
        {
            bool Has(Trip k) => (mask >> (int)k & 1) == 1;
            if (Has(Trip.Dragon) && Mathf.Repeat(age + 1.4f, 2.4f) < 1.2f)
                for (int i = 0; i < 4; i++) Puff(mouth, (ahead * Random.Range(1.6f, 3) + Random.insideUnitSphere * .4f + Vector3.up * .3f) * size, Random.Range(.4f, .7f), .06f * size, .5f * size, 1.4f, Draw(Art.Flame, flame[Random.Range(0, 3)]), Random.Range(-90f, 90f));
            if (Has(Trip.Frost) && Mathf.Repeat(age + 1.4f, 2.2f) < 1) Puff(mouth, (ahead * .7f + Random.insideUnitSphere * .15f) * size, Random.Range(.8f, 1.3f), .06f, .40f * size, .4f, Draw(Art.Steam, 0xe8f6ff), 20);
            if ((Has(Trip.Bubble) || Has(Trip.Deep)) && Random.value < .45f) Puff(mouth, ahead * Random.Range(.3f, .8f) + Random.insideUnitSphere * .3f, Random.Range(1.6f, 2.8f), .05f, Random.Range(.10f, .26f) * size, .35f, Draw(Art.Bubble, tones[Random.Range(0, 3)]));
            if (Has(Trip.Glitter) || Has(Trip.Rainbow))
                for (int i = 0; i < 2; i++) Puff(foot + new Vector3(Random.Range(-.5f, .5f), Random.Range(.2f, 1.9f), Random.Range(-.5f, .5f)) * size, Random.insideUnitSphere * .3f, Random.Range(.8f, 1.4f), .10f, .30f, -.3f, Draw(Art.Star, sparkle[Random.Range(0, 4)]), Random.Range(-120f, 120f));
            if (Has(Trip.Feather) && Random.value < .12f) Puff(foot + Vector3.up * 1.7f * size + Random.insideUnitSphere * .4f, new Vector3(Random.Range(-.3f, .3f), .1f, 0), 2.6f, .12f, .14f, -.2f, Draw(Art.Down, 0xfaf6ec), Random.Range(-70f, 70f));
        }

        /// <summary>Müşterinin hâlinin sesi ve ekrandaki sözü.</summary>
        internal void Speak(Vector3 at, int mask)
        {
            if (!HouseMode.Eye || HouseHud.Frozen) return;
            float far = (at - HouseMode.Eye.transform.position).magnitude, gain = Mathf.Clamp01(1.2f - far / 14) * .5f;
            if (gain <= 0) return;
            bool Has(Trip k) => (mask >> (int)k & 1) == 1;
            var ui = Bootstrap.Current.UI;
            if (Has(Trip.Giggle)) { Say(CitySounds.Giggle, gain); ui.Comic("Ha ha!", "FFD23A"); }
            else if (Has(Trip.Meow)) { Say(PetSounds.Clip(Voice.Meow), gain); ui.Comic("Miyav!", "FFA868"); }
            else if (Has(Trip.Hiccup)) { Say(CitySounds.Hiccup, gain); ui.Comic("Hık!", "8AE0A0"); }
            else if (Has(Trip.Snore)) { Say(CitySounds.Snore, gain); ui.Comic("Horrr…", "A8B4F0"); }
            else if (Has(Trip.Tickle)) { Say(CitySounds.Giggle, gain); ui.Comic("Gıdı gıdı!", "B8F07A"); }
            else if (Has(Trip.Gossip)) ui.Comic("Fıs fıs…", "E8A8F0");
            else if (Has(Trip.Giant)) Say(CitySounds.Thud, gain);
        }

        // ---------- Kartal Göz: kayıp taşların ve şişelerin üstünde ince bir ışık ----------

        readonly Transform[] beams = new Transform[10];
        float seek;

        void Beacons()
        {
            float k = On(Trip.Eagle);
            if (k <= 0 && !(beams[0] && beams[0].gameObject.activeSelf)) return;
            if (Time.time > seek)
            {
                seek = Time.time + .5f;
                var eye = HouseMode.Eye.transform.position;
                var found = new List<(float far, Vector3 at, bool stone)>();
                void Note(Vector3 local, bool stone)
                {
                    var at = HouseMode.Root.TransformPoint(local);
                    found.Add(((at - eye).sqrMagnitude, at, stone));
                }
                if (k > 0 && CityStones.Current) for (int i = 0; i < CareerState.StoneCount; i++) if (CityStones.Current.Shown(i)) Note(CityStones.Current.Seat(i), true);
                if (k > 0 && CityBottles.Current) for (int i = 0; i < CareerState.BottleSpots; i++) if (CityBottles.Current.Shown(i)) Note(CityBottles.Current.Seat(i), false);
                // Taşlar öne geçer.
                found.Sort((a, b) => a.stone != b.stone ? a.stone ? -1 : 1 : a.far.CompareTo(b.far));
                for (int i = 0; i < beams.Length; i++)
                {
                    bool on = i < found.Count;
                    if (!beams[i])
                    {
                        if (!on) continue;
                        beams[i] = Root(transform, "Kartal gözü ışığı");
                        Box(beams[i], new(0, 4.6f, 0), new(.10f, 8, .10f), 0xffffff, true);
                        Ball(beams[i], new(0, .95f, 0), new(.26f, .44f, .26f), 0xffffff, true);
                        foreach (var c in beams[i].GetComponentsInChildren<Collider>()) Destroy(c);
                        foreach (var r in beams[i].GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                        StreetBuilder.SetLayer(beams[i], StreetBuilder.Outside);
                    }
                    beams[i].gameObject.SetActive(on);
                    if (!on) continue;
                    beams[i].position = found[i].at;
                    var m = Paint(found[i].stone ? 0xffd24a : 0x7af0a0, true);
                    foreach (var r in beams[i].GetComponentsInChildren<Renderer>()) r.sharedMaterial = m;
                }
            }
            foreach (var b in beams)
            {
                if (!b || !b.gameObject.activeSelf) continue;
                b.localRotation = Quaternion.Euler(0, Time.time * 60, 0);
                b.localScale = new Vector3(k, k * (.96f + .04f * Mathf.Sin(Time.time * 3)), k);
            }
        }

        // ---------- Sesler ----------

        void Say(AudioClip c, float gain) { if (!KiraathanePeople.Quiet) voice.PlayOneShot(c, gain * Bootstrap.Current.settings.sfxVolume); }

        // Dedikodu hâli: kulağa gelen mahalle lafları.
        static readonly string[] Rumours =
        {
            "Fıs fıs… Selami dün bir müşterinin favorisini yarım bırakmış.", "Fıs fıs… Cafer simidin susamını sayarak koyuyormuş.", "Fıs fıs… Nermin'in çiçeklerine geceleri biri şarkı söylüyormuş.",
            "Fıs fıs… Kaptan Nejat'ı deniz tutuyormuş, kimseye söyleme.", "Fıs fıs… Şükran karpuza fısıldamadan kesmezmiş.", "Fıs fıs… Bekçi Ramazan en çok gündüz uyanıkmış.",
            "Fıs fıs… Vahit'in kendi ayakkabısı delikmiş.", "Fıs fıs… Siyah İnci'nin adamları çayı şekersiz içiyormuş.", "Fıs fıs… Erdal bahşişi çorabında saklıyormuş.", "Fıs fıs… Belkıs'ın en eski antikası geçen salı yapılmış."
        };

        void Voices()
        {
            jolt = Mathf.Max(0, jolt - Time.deltaTime * 1.4f);
            if (HouseHud.Frozen) return;
            if (On(Trip.Giggle) > .5f && (laugh -= Time.deltaTime) <= 0) { laugh = Random.Range(6f, 11f); jolt = 1; Say(CitySounds.Giggle, .5f); for (int i = 0; i < 3; i++) Bootstrap.Current.UI.Comic("Ha ha!", "FFD23A", i * .28f); }
            if (On(Trip.Hiccup) > .5f && (hic -= Time.deltaTime * (speed > .5f ? 1.6f : 1)) <= 0) { hic = Random.Range(3.5f, 6f); jolt = 1; Say(CitySounds.Hiccup, .5f); Bootstrap.Current.UI.Comic("Hık!", "8AE0A0"); }
            if (On(Trip.Meow) > .5f && (meow -= Time.deltaTime) <= 0) { meow = Random.Range(7f, 13f); Say(PetSounds.Clip(Voice.Meow), .4f); Bootstrap.Current.UI.Comic("Miyav!", "FFA868"); }
            if (On(Trip.Snore) > .5f && (snore -= Time.deltaTime) <= 0) { snore = Random.Range(5f, 8f); voice.pitch = 1; Say(CitySounds.Snore, .4f); Bootstrap.Current.UI.Comic("Horrr…", "A8B4F0"); }
            if (On(Trip.Tickle) > .5f && (tickle -= Time.deltaTime * (speed > .5f ? 1.8f : 1)) <= 0) { tickle = Random.Range(5f, 9f); jolt = .8f; Say(CitySounds.Giggle, .4f); Bootstrap.Current.UI.Comic("Gıdı gıdı!", "B8F07A"); }
            if (On(Trip.Gossip) > .5f && (rumour -= Time.deltaTime) <= 0) { rumour = Random.Range(9f, 14f); Bootstrap.Current.UI.Toast(Rumours[Random.Range(0, Rumours.Length)]); }
        }
    }
}
