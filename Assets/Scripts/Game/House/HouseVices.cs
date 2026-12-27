using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Harap Ev'deki keyif nesneleri: sehpada sigara paketi, küllük ve çakmak (yak, sol tıkla fırt çek,
    // küllükte söndür ya da G ile izmariti at); buzdolabında biralar (al, sağ tıkla iç, Q ile şişeyi bırak).
    // Eldeki nesneler kameranın çocuğudur; ev kapanınca (kök yok edilince) OnDestroy hepsini temizler.
    internal sealed class HouseVices : MonoBehaviour
    {
        const int Skin = 0x9c6d55, FilterCol = 0xd48137, PaperCol = 0xfff8ec, AshCol = 0x8e8a85,
            EmberDim = 0xa83a14, EmberHot = 0xffa64a, Gold = 0xc9a640, Label = 0xe6d9b4, LabelRed = 0xa33224;
        const float FullPaper = .07f, MinPaper = .012f, FilterLen = .026f, Dia = .0105f;

        static readonly Vector3 CigRestPos = new(.12f, -.13f, .29f), CigMouthPos = new(.004f, -.052f, .05f);
        static readonly Quaternion CigRestRot = Quaternion.Euler(-12, -38, 0);
        static readonly Quaternion CigMouthRot = Quaternion.LookRotation(new Vector3(.36f, -.16f, .92f));
        static readonly Vector3 BeerRestPos = new(-.2f, -.27f, .45f);
        static readonly Quaternion BeerRestRot = Quaternion.Euler(-4, 14, 5);

        static Material haze, brownGlass, steel;
        static AudioClip flick, inhaleClip, exhaleClip, hiss, pop, gulp, clink;

        HouseLayout layout;
        Transform view, home;
        AudioSource mouth;

        // Sigara
        Transform ashtray, butts;
        Transform cigRoot, paper, ash, ember, flame;
        Light emberLight, flameLight;
        Renderer emberRenderer;
        ParticleSystem tipSmoke, breath, ring;
        float nextRing;
        bool holdingCig, cigLit, inhaling;
        float paperLen, ashLen, inhaled, cigBlend, flameUntil, exhaleAt, exhaleAmount, exhaleLeft;
        int buttCount;

        // Bira
        Transform beerRoot;
        bool holdingBeer;
        float beerLeft, beerBlend, nextGulp;
        string lastHint;

        internal static HouseVices Current { get; private set; }
        internal bool HasBeer => holdingBeer;
        internal bool HasCigarette => holdingCig;
        internal void Gulp() => Play(gulp, .5f, Random.Range(.9f, 1.08f));

        public static void Setup(HouseLayout d, Camera cam, Transform root)
        {
            var vices = root.gameObject.AddComponent<HouseVices>();
            vices.layout = d;
            Current = vices;
            vices.view = cam.transform;
            vices.home = root;
            vices.Build();
        }

        void Build()
        {
            Materials();
            Sounds();
            mouth = view.gameObject.AddComponent<AudioSource>();
            mouth.playOnAwake = false;
            mouth.spatialBlend = 0;

            // Sehpa: lokum kutusunun yerine sigara paketi; tabağın yanına küllük ve çakmak.
            var top = layout.SnackBox ? layout.SnackBox.parent : null;
            if (top)
            {
                var packAt = layout.SnackBox.localPosition;
                layout.SnackBox.gameObject.SetActive(false);
                Pack(top, packAt);
                Lighter(top, new Vector3(.14f, 0, -.02f));
                Ashtray(top, new Vector3(.08f, 0, .17f));
            }

            // Buzdolabındaki şişeler kahverengi bira şişesi olur (tetik çarpıştırıcısı kökte kalır).
            foreach (var slot in layout.FridgeBeers)
            {
                if (!slot) continue;
                for (int i = slot.childCount - 1; i >= 0; i--) Destroy(slot.GetChild(i).gameObject);
                slot.name = "Bira";
                Beer(slot, true);
                var shelfBottle = slot;
                Interactable(slot, "Bira al", () => TakeBeer(shelfBottle), () => !holdingBeer && FridgeOpen());
            }

            breath = Smoke(view, new Vector3(0, -.05f, .07f), 0);
            ring = RingSmoke(view);
            HouseMode.BeforeShot = PrepareShot;
        }

        void OnDestroy()
        {
            if (cigRoot) Destroy(cigRoot.gameObject);
            if (beerRoot) Destroy(beerRoot.gameObject);
            if (breath) Destroy(breath.gameObject);
            if (ring) Destroy(ring.gameObject);
            if (mouth) Destroy(mouth);
            HouseHud.SetHint("");
            if (HouseMode.BeforeShot == (System.Action<string>)PrepareShot) HouseMode.BeforeShot = null;
        }

        bool FridgeOpen() => layout.FridgeDoor && Mathf.Abs(Mathf.DeltaAngle(0, layout.FridgeDoor.localEulerAngles.y)) > 35;

        static HouseInteractable Interactable(Transform t, string prompt, System.Action use, System.Func<bool> available)
        {
            var it = t.gameObject.AddComponent<HouseInteractable>();
            it.Prompt = prompt;
            it.Use = use;
            it.Available = available;
            return it;
        }

        static Transform Item(Transform p, string name, Vector3 pos, Vector3 size, float yaw = 0)
        {
            var t = Root(p, name, pos);
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.size = size;
            box.center = Vector3.up * size.y / 2;
            box.isTrigger = true;
            return t;
        }

        // ---------- Sehpa nesneleri ----------

        void Pack(Transform top, Vector3 at)
        {
            var pack = Item(top, "Sigara paketi", at, new(.07f, .05f, .11f), -18);
            Box(pack, new(0, .011f, 0), new(.056f, .022f, .088f), 0xf1ede4);
            Box(pack, new(0, .0225f, .018f), new(.057f, .002f, .05f), 0xb3261e);
            Box(pack, new(0, .011f, .0445f), new(.057f, .0225f, .002f), 0xb3261e);
            // Açık kapak ve dışarı uzanan iki sigara.
            Box(pack, new(0, .03f, -.052f), new(.056f, .002f, .024f), 0xf1ede4).localEulerAngles = new(-62, 0, 0);
            for (int i = 0; i < 2; i++)
            {
                var c = Root(pack, "Dal", new(-.01f + i * .02f, .012f, -.03f - i * .012f));
                Disc(c, new(0, 0, -.005f), Dia, .028f, FilterCol).localEulerAngles = new(90, 0, 0);
                Disc(c, new(0, 0, .03f), Dia, .045f, PaperCol).localEulerAngles = new(90, 0, 0);
            }
            Interactable(pack, "Sigara yak", LightCigarette, () => !holdingCig);
        }

        static void Lighter(Transform top, Vector3 at)
        {
            var l = Root(top, "Çakmak", at);
            l.localRotation = Quaternion.Euler(0, 63, 0);
            Box(l, new(0, .0065f, 0), new(.024f, .013f, .062f), 0x2f6fb4);
            var head = Box(l, new(0, .0065f, .037f), new(.022f, .012f, .014f), 0x9c9c98);
            head.GetComponent<Renderer>().sharedMaterial = steel;
        }

        void Ashtray(Transform top, Vector3 at)
        {
            ashtray = Item(top, "Küllük", at, new(.14f, .05f, .14f));
            var dish = Lathe(new(0, 0), new(58, 0), new(66, 4), new(70, 26), new(66, 29), new(60, 27), new(54, 10), new(0, 8));
            Vessel(ashtray, "Kase", dish, steel);
            Disc(ashtray, new(0, .009f, 0), .1f, .004f, 0x5d5955);
            butts = Root(ashtray, "İzmaritler");
            var rnd = new System.Random(5150);
            for (int i = 0; i < 9; i++) AddButt(rnd);
            Interactable(ashtray, "Sigarayı küllükte söndür", StubOut, () => holdingCig);
        }

        void AddButt(System.Random rnd = null)
        {
            float R() => rnd != null ? (float)rnd.NextDouble() : Random.value;
            float ang = R() * Mathf.PI * 2, rad = .012f + R() * .03f;
            var b = Root(butts, "İzmarit", new(Mathf.Cos(ang) * rad, .014f + (buttCount % 4) * .004f, Mathf.Sin(ang) * rad));
            b.localRotation = Quaternion.Euler(R() * 18 - 9, R() * 360, 0);
            Disc(b, new(0, 0, 0), Dia, .026f, FilterCol).localEulerAngles = new(90, 0, 0);
            Disc(b, new(0, 0, .02f), Dia * .95f, .014f, 0xe7e0d2).localEulerAngles = new(90, 0, 0);
            Disc(b, new(0, 0, .028f), Dia * .9f, .003f, 0x3c3a38).localEulerAngles = new(90, 0, 0);
            buttCount++;
        }

        // ---------- Sigara ----------

        internal void LightCigarette()
        {
            if (holdingCig) return;
            cigRoot = Root(view, "Eldeki sigara", CigRestPos);
            cigRoot.localRotation = CigRestRot;
            Disc(cigRoot, new(0, 0, FilterLen * .5f), Dia * 1.03f, FilterLen, FilterCol).localEulerAngles = new(90, 0, 0);
            paper = Disc(cigRoot, Vector3.zero, Dia, FullPaper, PaperCol);
            paper.localEulerAngles = new(90, 0, 0);
            ash = Disc(cigRoot, Vector3.zero, Dia * .97f, .001f, AshCol);
            ash.localEulerAngles = new(90, 0, 0);
            ember = Ball(cigRoot, Vector3.zero, Vector3.one * Dia * .95f, EmberDim, true);
            emberRenderer = ember.GetComponent<Renderer>();
            emberLight = ember.gameObject.AddLight();
            emberLight.type = LightType.Point;
            emberLight.color = new Color(1, .45f, .15f);
            emberLight.range = .28f;
            emberLight.intensity = .05f;
            flame = Ball(cigRoot, Vector3.zero, new(.012f, .03f, .012f), 0xffd36a, true);
            flameLight = flame.gameObject.AddLight();
            flameLight.type = LightType.Point;
            flameLight.color = new Color(1, .75f, .35f);
            flameLight.range = 1.6f;
            flameLight.intensity = .9f;
            tipSmoke = Smoke(cigRoot, Vector3.zero, 9);

            holdingCig = cigLit = true;
            paperLen = FullPaper;
            ashLen = 0;
            cigBlend = 0;
            flameUntil = Time.time + .55f;
            Play(flick, .42f);
            ShapeCigarette();
        }

        void ShapeCigarette()
        {
            float start = FilterLen;
            paper.localPosition = new(0, 0, start + paperLen * .5f);
            paper.localScale = new(Dia, paperLen * .5f, Dia);
            float a = Mathf.Max(.0008f, ashLen);
            ash.localPosition = new(0, 0, start + paperLen + a * .5f);
            ash.localScale = new(Dia * .97f, a * .5f, Dia * .97f);
            float tip = start + paperLen + ashLen;
            ember.localPosition = new(0, 0, start + paperLen + .0015f);
            flame.localPosition = new(0, .004f, tip + .012f);
            tipSmoke.transform.localPosition = new(0, 0, tip + .002f);
        }

        void StubOut()
        {
            if (!holdingCig) return;
            AddButt();
            if (ashtray) AudioSource.PlayClipAtPoint(hiss, ashtray.position, Volume(.6f));
            DropCigModel();
        }

        void ThrowButt()
        {
            if (!holdingCig) return;
            var from = view.position + Flat(view.forward) * .55f;
            var ground = Physics.Raycast(from + Vector3.up * .2f, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point : new Vector3(from.x, 0, from.z);
            var b = Root(home, "Yerde izmarit", ground + Vector3.up * .006f);
            b.rotation = Quaternion.Euler(0, Random.value * 360, 0);
            Disc(b, Vector3.zero, Dia, FilterLen, FilterCol).localEulerAngles = new(90, 0, 0);
            float len = Mathf.Max(.006f, paperLen - .02f);
            Disc(b, new(0, 0, FilterLen * .5f + len * .5f), Dia * .95f, len, 0xeee7da).localEulerAngles = new(90, 0, 0);
            if (cigLit)
            {
                Ball(b, new(0, 0, FilterLen * .5f + len), Vector3.one * Dia * .8f, EmberDim, true);
                var s = Smoke(b, new(0, 0, FilterLen * .5f + len), 6);
                Destroy(s.gameObject, 5f);
            }
            DropCigModel();
        }

        // Masaya otururken eldekiler bırakılır (kıraathane masasının kendi çayı ve sigarası vardır).
        internal void PutAway()
        {
            DropCigModel();
            if (beerRoot) Destroy(beerRoot.gameObject);
            beerRoot = null;
            holdingBeer = false;
            lastHint = null;
            HouseHud.SetHint("");
        }

        void DropCigModel()
        {
            if (cigRoot) Destroy(cigRoot.gameObject);
            cigRoot = null;
            holdingCig = cigLit = inhaling = false;
            inhaled = 0;
        }

        void UpdateCigarette(bool wantDrag, float dt)
        {
            if (!holdingCig || !cigRoot) return;
            bool drag = wantDrag && cigLit;
            cigBlend = Mathf.MoveTowards(cigBlend, drag ? 1 : 0, dt * (drag ? 3.2f : 2.6f));
            float e = Mathf.SmoothStep(0, 1, cigBlend);
            cigRoot.localPosition = Vector3.Lerp(CigRestPos, CigMouthPos, e) + Vector3.up * Mathf.Sin(Time.time * 1.3f) * .002f * (1 - e);
            cigRoot.localRotation = Quaternion.Slerp(CigRestRot, CigMouthRot, e);

            bool atMouth = drag && cigBlend > .86f && inhaled < 3.2f;
            if (atMouth)
            {
                if (!inhaling) { inhaling = true; Play(inhaleClip, .15f); }
                inhaled += dt;
            }
            else if (inhaling && !drag)
            {
                inhaling = false;
                if (inhaled > .25f)
                {
                    exhaleAt = Time.time + .45f;
                    exhaleAmount = Mathf.Min(inhaled, 2.6f);
                }
                inhaled = 0;
            }
            if (exhaleAt > 0 && Time.time >= exhaleAt)
            {
                exhaleAt = 0;
                exhaleLeft = .8f + exhaleAmount * .45f;
                Play(exhaleClip, .13f);
            }

            if (cigLit)
            {
                float burn = atMouth ? .0024f : .00016f; // yavaş yanar: ~25 sn fırt ya da ~6 dk kendi kendine
                paperLen -= burn * dt;
                ashLen += burn * dt * .8f;
                if (ashLen > .013f && !atMouth && Random.value < dt * .6f) DropAsh();
                if (paperLen <= MinPaper)
                {
                    paperLen = MinPaper;
                    cigLit = inhaling = false;
                    if (exhaleAt <= 0 && exhaleLeft <= 0 && inhaled > .25f) exhaleLeft = 1;
                    var em = tipSmoke.emission;
                    em.rateOverTime = 0;
                }
                float hot = atMouth ? 1 : .2f + .08f * Mathf.PerlinNoise(Time.time * 3, 0);
                emberRenderer.sharedMaterial = Paint(hot > .5f ? EmberHot : EmberDim, true);
                emberLight.intensity = Mathf.Lerp(emberLight.intensity, cigLit ? .03f + hot * .3f : 0, dt * 8);
                if (cigLit)
                {
                    var em = tipSmoke.emission;
                    em.rateOverTime = atMouth ? 3 : 10;
                }
            }
            else
            {
                emberLight.intensity = Mathf.Lerp(emberLight.intensity, 0, dt * 4);
                emberRenderer.sharedMaterial = Paint(0x3a3633);
            }
            bool flameOn = Time.time < flameUntil;
            if (flame.gameObject.activeSelf != flameOn) flame.gameObject.SetActive(flameOn);
            if (flameOn) flame.localScale = new(.012f, .026f + .008f * Mathf.Sin(Time.time * 47), .012f);
            ShapeCigarette();
        }

        void DropAsh()
        {
            var p = ash.position;
            var crumb = Box(home, home.InverseTransformPoint(p), new(.009f, .006f, .009f), AshCol);
            crumb.GetComponent<Collider>().enabled = true;
            var body = crumb.gameObject.AddComponent<Rigidbody>();
            body.mass = .005f;
            body.linearVelocity = Vector3.down * .2f;
            Destroy(crumb.gameObject, 8f);
            ashLen = 0;
        }

        void UpdateBreath(float dt)
        {
            if (exhaleLeft <= 0) return;
            exhaleLeft -= dt;
            int count = Mathf.Max(1, Mathf.RoundToInt(dt * 45));
            for (int i = 0; i < count; i++)
            {
                var dir = view.forward * Random.Range(.28f, .55f) + view.up * Random.Range(-.02f, .08f) + view.right * Random.Range(-.08f, .08f);
                breath.Emit(new ParticleSystem.EmitParams
                {
                    position = view.TransformPoint(new Vector3(Random.Range(-.01f, .01f), -.055f, .07f)),
                    velocity = dir,
                    startSize = Random.Range(.03f, .055f),
                    startLifetime = Random.Range(1.8f, 2.8f),
                    startColor = new Color(.86f, .87f, .88f, .28f),
                }, 1);
            }
        }

        // ---------- Bira ----------

        static void Beer(Transform t, bool capped)
        {
            void Glass(Transform part) => part.GetComponent<Renderer>().sharedMaterial = brownGlass;
            Glass(Disc(t, new(0, .08f, 0), .066f, .16f, 0x3a1c08));
            Glass(Ball(t, new(0, .163f, 0), new(.066f, .052f, .066f), 0x3a1c08));
            Glass(Disc(t, new(0, .212f, 0), .028f, .074f, 0x3a1c08));
            Glass(Disc(t, new(0, .249f, 0), .031f, .007f, 0x3a1c08));
            Disc(t, new(0, .082f, 0), .0675f, .068f, Label);
            Disc(t, new(0, .082f, 0), .068f, .016f, LabelRed);
            Disc(t, new(0, .222f, 0), .0295f, .018f, LabelRed);
            if (capped) Disc(t, new(0, .255f, 0), .032f, .01f, Gold).name = "Kapak";
        }

        void TakeBeer(Transform shelfBottle)
        {
            if (holdingBeer) return;
            shelfBottle.gameObject.SetActive(false);
            OpenBeer();
        }

        /// <summary>Çantadan çıkan ya da dolaptan alınan şişe açılır, ele gelir.</summary>
        internal void OpenBeer()
        {
            if (holdingBeer) return;
            GiveBeer();
            Play(pop, .7f);
            // Kapak fırlar ve yerde kalır.
            var cap = Disc(home, home.InverseTransformPoint(beerRoot.TransformPoint(0, .26f, 0)), .032f, .006f, Gold);
            cap.GetComponent<Collider>().enabled = true;
            var body = cap.gameObject.AddComponent<Rigidbody>();
            body.mass = .01f;
            body.linearVelocity = view.forward * .6f + Vector3.up * 1.4f + view.right * Random.Range(-.3f, .3f);
            body.angularVelocity = Random.insideUnitSphere * 18;
        }

        void GiveBeer()
        {
            beerRoot = Root(view, "Eldeki bira", BeerRestPos);
            beerRoot.localRotation = BeerRestRot;
            Beer(beerRoot, false);
            // Şişeyi saran dört parmak ve başparmak.
            for (int i = 0; i < 4; i++)
                Ball(beerRoot, new(.004f, .05f + i * .022f, -.031f), new(.07f, .017f, .019f), Skin).name = "Parmak";
            Ball(beerRoot, new(.03f, .11f, -.012f), new(.017f, .045f, .017f), Skin).name = "Parmak";
            holdingBeer = true;
            beerLeft = 1;
            beerBlend = 0;
        }

        void UpdateBeer(bool wantDrink, float dt)
        {
            if (!holdingBeer || !beerRoot) return;
            bool drink = wantDrink && beerLeft > 0;
            beerBlend = Mathf.MoveTowards(beerBlend, drink ? 1 : 0, dt * (drink ? 2.6f : 2.2f));
            float e = Mathf.SmoothStep(0, 1, beerBlend);
            // Şişe boşaldıkça daha dik kaldırılır; boyun ağıza gelir.
            var dir = Vector3.Lerp(new Vector3(0, -.45f, -.89f), new Vector3(0, -.12f, -.99f), 1 - beerLeft).normalized;
            var mouthPos = new Vector3(0, -.05f, .06f) - dir * .255f;
            var mouthRot = Quaternion.FromToRotation(Vector3.up, dir);
            beerRoot.localPosition = Vector3.Lerp(BeerRestPos, mouthPos, e) + Vector3.up * Mathf.Sin(Time.time * 1.1f + 1) * .002f * (1 - e);
            beerRoot.localRotation = Quaternion.Slerp(BeerRestRot, mouthRot, e);
            if (drink && beerBlend > .88f)
            {
                float sip = Mathf.Min(beerLeft, dt / 6f);
                beerLeft -= sip;
                if (beerLeft < .0001f) beerLeft = 0;
                if (CareerMode.Active)
                {
                    CareerMode.State.DrinkBeer(sip);
                    if (beerLeft == 0) CareerMode.State.BeerDone();
                }
                if (Time.time >= nextGulp)
                {
                    nextGulp = Time.time + .55f;
                    Play(gulp, .75f, Random.Range(.9f, 1.08f));
                }
            }
        }

        void DropBeer()
        {
            if (!holdingBeer || !beerRoot) return;
            var bottle = beerRoot;
            beerRoot = null;
            holdingBeer = false;
            bottle.SetParent(home, true);
            bottle.position = view.position + view.forward * .42f - Vector3.up * .25f;
            bottle.rotation = Quaternion.LookRotation(Flat(view.forward)) * Quaternion.Euler(-15, 0, 0);
            for (int i = bottle.childCount - 1; i >= 0; i--)
            {
                var child = bottle.GetChild(i);
                if (child.name == "Parmak") Destroy(child.gameObject);
            }
            var col = bottle.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, .127f, 0);
            col.height = .255f;
            col.radius = .034f;
            var body = bottle.gameObject.AddComponent<Rigidbody>();
            body.mass = .35f;
            body.linearVelocity = view.forward * 1.1f + Vector3.up * .4f;
            body.angularVelocity = view.right * 4;
            bottle.gameObject.AddComponent<HouseClink>().Clip = clink;
        }

        // ---------- Döngü ----------

        void Update()
        {
            if (!view) return;
            float dt = Time.deltaTime;
            bool paused = HouseHud.Paused;
            var mouse = Mouse.current;
            var keys = Keyboard.current;
            // Okey masasındaki gibi: B basılı tutunca fırt çekilir (sol tık da olur), O bırakınca duman halkası.
            paused |= CityFight.On;
            bool lmb = !paused && (keys != null && keys.bKey.isPressed || mouse != null && mouse.leftButton.isPressed);
            bool rmb = !paused && mouse != null && mouse.rightButton.isPressed;
            if (!paused && keys != null)
            {
                if (keys.gKey.wasPressedThisFrame) ThrowButt();
                if (keys.qKey.wasPressedThisFrame) DropBeer();
                if (keys.oKey.wasReleasedThisFrame) BlowRing();
            }
            // Aynı anda hem fırt çekip hem bira içilmez: ağızda ne varsa (ya da duman veriliyorsa) o bitmeden öteki başlamaz.
            bool smoking = holdingCig && (cigBlend > .04f || inhaling || exhaleAt > 0 || exhaleLeft > 0);
            bool drinking = holdingBeer && beerBlend > .04f;
            UpdateCigarette(lmb && !drinking, dt);
            UpdateBeer(rmb && !smoking, dt);
            UpdateBreath(dt);
            Hint();
        }

        void Hint()
        {
            string h = "";
            if (holdingCig) h = cigLit ? "B basılı: Fırt çek  ·  O: Halka üfle  ·  G: İzmariti at" : "Sigara bitti  ·  G: İzmariti at";
            if (holdingBeer)
            {
                string b = beerLeft > 0 ? "Sağ tık: İç  ·  Q: Şişeyi bırak" : "Şişe boş  ·  Q: Şişeyi bırak";
                h = h.Length > 0 ? h + "     " + b : b;
            }
            if (h == lastHint) return;
            lastHint = h;
            HouseHud.SetHint(h);
        }

        // Ekran görüntüsü: koltukta otururken elde yanan sigara ve açılmış bira, önünde biraz duman.
        void PrepareShot(string shot)
        {
            if (shot != "salon_oturma")
            {
                // Diğer odaların görüntülerinde eller boş olsun.
                DropCigModel();
                if (beerRoot) Destroy(beerRoot.gameObject);
                beerRoot = null;
                holdingBeer = false;
                return;
            }
            if (!holdingCig) LightCigarette();
            flameUntil = 0;
            flame.gameObject.SetActive(false);
            paperLen = FullPaper * .7f;
            ashLen = .006f;
            if (!holdingBeer)
            {
                foreach (var slot in layout.FridgeBeers)
                    if (slot && slot.gameObject.activeSelf) { slot.gameObject.SetActive(false); break; }
                GiveBeer();
                beerLeft = .6f;
            }
            if (tipSmoke) tipSmoke.Simulate(1.5f, true, false);
            exhaleLeft = 0;
            for (int i = 0; i < 18; i++)
            {
                float t = Random.Range(.4f, 1.8f);
                var vel = view.forward * Random.Range(.28f, .5f) + view.up * .05f + view.right * Random.Range(-.08f, .08f);
                breath.Emit(new ParticleSystem.EmitParams
                {
                    position = view.TransformPoint(new Vector3(0, -.055f, .07f)) + vel * t,
                    velocity = vel,
                    startSize = Random.Range(.04f, .07f) * (1 + t),
                    startLifetime = 3f,
                    startColor = new Color(.86f, .87f, .88f, .2f),
                }, 1);
            }
            ShapeCigarette();
        }

        // ---------- Yardımcılar ----------

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0;
            return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward;
        }

        static float Volume(float v) => v * (Bootstrap.Current ? Bootstrap.Current.settings.sfxVolume : 1f);

        void Play(AudioClip clip, float volume, float pitch = 1)
        {
            if (!clip || !mouth) return;
            mouth.pitch = pitch;
            mouth.PlayOneShot(clip, Volume(volume));
        }

        // Masadaki gibi "O" halkası: savrulmasız ayrı sistem, Karakterim'deki duman şekliyle.
        void BlowRing()
        {
            if (!holdingCig || !cigLit || inhaling || cigBlend > .3f || beerBlend > .04f || Time.time < nextRing || !ring) return;
            nextRing = Time.time + Match.RingLock;
            Play(exhaleClip, .10f, 1.3f);
            var app = Bootstrap.Current;
            int shapeId = app && app.settings != null ? Cosmetics.Get(Cosmetics.Sanitize(app.settings.look), Cosmetics.Slot.Smoke) : 0;
            var f = view.forward;
            var right = view.right;
            var up = Vector3.Cross(f, right);
            int n = shapeId == 0 ? 32 : 44;
            float size = shapeId == 0 ? .024f : .03f;
            var shape = Cosmetics.SmokeShape(shapeId, n);
            var origin = view.TransformPoint(new Vector3(0, -.05f, .09f));
            for (int i = 0; i < n; i++)
            {
                var radial = right * shape[i].x + up * shape[i].y;
                ring.Emit(new ParticleSystem.EmitParams
                {
                    position = origin + f * .03f + radial * size,
                    velocity = f * .46f + radial * .065f,
                    startLifetime = 2.6f,
                    startSize = shapeId == 0 ? .042f : .034f,
                    startColor = new Color(.88f, .9f, .92f, .6f),
                }, 1);
            }
        }

        static ParticleSystem RingSmoke(Transform parent)
        {
            var ps = Smoke(parent, Vector3.zero, 0);
            ps.gameObject.name = "DumanHalkası";
            var noise = ps.noise;
            noise.enabled = false;
            var v = ps.velocityOverLifetime;
            v.x = new ParticleSystem.MinMaxCurve(0f);
            v.y = new ParticleSystem.MinMaxCurve(.04f);
            v.z = new ParticleSystem.MinMaxCurve(0f);
            var size = ps.sizeOverLifetime;
            size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .7f), new Keyframe(1, 1.9f)));
            return ps;
        }

        internal static ParticleSystem Smoke(Transform parent, Vector3 pos, float rate)
        {
            var ps = Root(parent, "Duman", pos).gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(.02f, .045f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            main.startColor = new Color(.86f, .88f, .9f, .5f);
            var shape = ps.shape;
            shape.enabled = false;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-.025f, .03f);
            velocity.y = new ParticleSystem.MinMaxCurve(.06f, .14f);
            velocity.z = new ParticleSystem.MinMaxCurve(-.025f, .025f);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .3f), new Keyframe(.5f, 1.4f), new Keyframe(1, 2.6f)));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(.8f, .82f, .85f), 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.55f, .12f), new GradientAlphaKey(.25f, .6f), new GradientAlphaKey(0, 1) });
            col.color = grad;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = .05f;
            noise.frequency = .8f;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = haze;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ps.Play();
            return ps;
        }

        static void Materials()
        {
            if (!haze && Bootstrap.Current && Bootstrap.Current.smokeBillboard)
            {
                var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float a = Mathf.Clamp01(1 - new Vector2(x - 15.5f, y - 15.5f).sqrMagnitude / 240);
                    texture.SetPixel(x, y, new Color(1, 1, 1, a * a));
                }
                texture.Apply(false, true);
                haze = new Material(Bootstrap.Current.smokeBillboard);
                haze.SetTexture("_BaseMap", texture);
            }
            if (!brownGlass)
            {
                brownGlass = new Material(Paint(0x3a1c08));
                brownGlass.SetFloat("_Smoothness", .88f);
            }
            if (!steel)
            {
                steel = new Material(Paint(0xa9a9a4));
                steel.SetFloat("_Metallic", .6f);
                steel.SetFloat("_Smoothness", .7f);
            }
        }

        // ---------- Kodla üretilen sesler ----------

        static void Sounds()
        {
            if (flick) return;
            const int rate = 44100;
            var rnd = new System.Random(77);
            float Noise() => (float)rnd.NextDouble() * 2 - 1;

            AudioClip Make(string name, float seconds, System.Func<float, float> sample)
            {
                var data = new float[Mathf.CeilToInt(seconds * rate)];
                for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(sample(i / (float)rate), -1, 1);
                var clip = AudioClip.Create(name, data.Length, 1, rate, false);
                clip.SetData(data, 0);
                return clip;
            }

            float lp = 0, lp2 = 0;
            flick = Make("Çakmak", .32f, t =>
            {
                float click = t < .006f ? Noise() * (1 - t / .006f) : 0;
                float strike = t > .02f && t < .05f ? Noise() * .5f * (1 - (t - .02f) / .03f) : 0;
                lp += (Noise() - lp) * .18f;
                float fire = t > .05f ? lp * .7f * Mathf.Exp(-(t - .05f) * 9) : 0;
                return click * .8f + strike + fire;
            });
            lp = 0;
            inhaleClip = Make("Nefes çekme", 1.5f, t =>
            {
                float cut = .03f + .08f * Mathf.Clamp01(t / 1.2f);
                lp += (Noise() - lp) * cut;
                float env = Mathf.Clamp01(t / .25f) * Mathf.Clamp01((1.5f - t) / .3f);
                return lp * env * 1.6f;
            });
            lp = 0;
            exhaleClip = Make("Nefes verme", 1.7f, t =>
            {
                float cut = .12f - .07f * Mathf.Clamp01(t / 1.7f);
                lp += (Noise() - lp) * cut;
                float env = Mathf.Clamp01(t / .08f) * Mathf.Exp(-t * 1.6f);
                return lp * env * 1.5f;
            });
            lp = 0;
            hiss = Make("Söndürme", .55f, t =>
            {
                float n = Noise();
                lp += (n - lp) * .5f;
                return (n - lp) * .6f * Mathf.Exp(-t * 6);
            });
            lp = 0;
            pop = Make("Şişe açma", .45f, t =>
            {
                float click = t < .008f ? Noise() * (1 - t / .008f) : 0;
                float n = Noise();
                lp += (n - lp) * .35f;
                float fizz = t > .01f ? (n - lp) * .55f * Mathf.Exp(-(t - .01f) * 7) : 0;
                return click + fizz;
            });
            gulp = Make("Yudum", .24f, t =>
            {
                float f = 190 - 110 * (t / .24f);
                lp2 += (Noise() - lp2) * .04f;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .24f));
                return (Mathf.Sin(2 * Mathf.PI * f * t) * .55f + lp2 * .5f) * env;
            });
            clink = Make("Şişe şıngırtısı", .4f, t =>
                (Mathf.Sin(2 * Mathf.PI * 2210 * t) * .45f + Mathf.Sin(2 * Mathf.PI * 3170 * t) * .3f +
                 Mathf.Sin(2 * Mathf.PI * 4730 * t) * .15f) * Mathf.Exp(-t * 16));
        }
    }

    // Bırakılan şişe yere çarpınca cam sesi çıkarır.
    internal sealed class HouseClink : MonoBehaviour
    {
        internal AudioClip Clip;
        float next;

        void OnCollisionEnter(Collision c)
        {
            if (!Clip || Time.time < next || c.relativeVelocity.magnitude < .6f) return;
            next = Time.time + .12f;
            float vol = Mathf.Clamp01(c.relativeVelocity.magnitude / 4f) * (Bootstrap.Current ? Bootstrap.Current.settings.sfxVolume : 1f);
            AudioSource.PlayClipAtPoint(Clip, transform.position, vol);
        }
    }
}
