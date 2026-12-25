using System.Collections;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    internal sealed class Cigarette
    {
        static readonly Vector3 tray = new(-.828f, .7835f, -1.565f);
        static readonly Vector3 packPos = new(-.922f, .7835f, -1.696f);
        public static readonly Vector3 LighterRest = new(-.668f, .7835f, -1.555f);
        public static readonly Quaternion LighterRestRotation = Quaternion.Euler(0, -24, 0);

        public static readonly Bounds Target = new(tray + Vector3.up * .025f, new(.16f, .086f, .15f));
        public static readonly Bounds PackTarget = new(packPos + Vector3.up * .055f, new(.13f, .12f, .13f));
        public static readonly Bounds LighterTarget = new(LighterRest + Vector3.up * .04f, new(.12f, .10f, .12f));

        public static readonly Vector3 Rest = tray + new Vector3(.072f, .037f, -.032f);
        public static readonly Quaternion RestRotation = Quaternion.Euler(6, -66, 0);

        public readonly Transform Body;
        public readonly Transform Lighter;
        readonly Transform paper, ash, tip, flame, flameInner;
        readonly Renderer ember;
        readonly MaterialPropertyBlock tint = new();
        readonly ParticleSystem smoke, ring;
        readonly AudioSource sfx;
        static Material haze, metal, sparkMat;
        static Mesh dish;
        static AudioClip flickClip, inhaleClip, exhaleClip, sparkClip;

        float burned, syncedAt;
        readonly Transform butts;
        Transform ashBed;
        int buttCount;
        bool lit = true;
        float currentLen = .072f;
        const float FullPaper = .072f, MinPaper = .012f, FilterLen = .026f, Dia = .0108f;

        public Vector3 TipLocal => new(0, 0, FilterLen + currentLen);

        public Cigarette(Transform seat)
        {
            if (!dish) dish = Lathe(new(0, 0), new(51, 0), new(58, 4), new(65, 28), new(64, 31),
                new(58, 31), new(55, 28), new(49, 10), new(45, 8), new(0, 8));
            if (!metal)
            {
                metal = new Material(Paint(0xb4b4af));
                metal.SetFloat("_Metallic", .54f);
                metal.SetFloat("_Smoothness", .73f);
            }
            Vessel(seat, "Küllük", dish, metal).transform.localPosition = tray;
            butts = Root(seat, "İzmaritler", tray);
            Disc(seat, tray + Vector3.up * .009f, .084f, .002f, 0x585451);

            // Cigarette body: scaled cleanly for 1.18x character hands so filter, paper, ash & ember stay clearly visible.
            Body = Root(seat, "Sigara", Rest);
            Body.localRotation = RestRotation;
            Disc(Body, new(0, 0, FilterLen * .5f), Dia * 1.02f, FilterLen, 0xd48137).localRotation = Quaternion.Euler(90, 0, 0);
            paper = Disc(Body, new(0, 0, FilterLen + FullPaper * .5f), Dia, FullPaper, 0xfff9ed);
            paper.localRotation = Quaternion.Euler(90, 0, 0);
            ash = Disc(Body, new(0, 0, FilterLen + FullPaper), Dia * .96f, .007f, 0x5c5855);
            ash.localRotation = Quaternion.Euler(90, 0, 0);
            tip = Part(Body, PrimitiveType.Sphere, new(0, 0, FilterLen + FullPaper), Vector3.one * (Dia * 1.04f), 0xff5916, true);
            ember = tip.GetComponent<Renderer>();

            // Pocket lighter resting on the side table.
            Lighter = Root(seat, "Çakmak", LighterRest);
            Lighter.localRotation = LighterRestRotation;
            Box(Lighter, new(0, .031f, 0), new(.024f, .062f, .013f), 0xb82626);
            var hood = Box(Lighter, new(0, .068f, 0), new(.0235f, .016f, .0128f), 0xcacbc8);
            hood.GetComponent<Renderer>().sharedMaterial = metal;
            Disc(Lighter, new(.005f, .077f, 0), .0085f, .006f, 0x3a3a3a).localRotation = Quaternion.Euler(90, 0, 0);
            flame = Part(Lighter, PrimitiveType.Sphere, new(-.003f, .095f, 0), new(.011f, .026f, .011f), 0xff8b1e, true);
            flameInner = Part(Lighter, PrimitiveType.Sphere, new(-.003f, .091f, 0), new(.006f, .015f, .006f), 0xfff4b8, true);
            flame.gameObject.SetActive(false);
            flameInner.gameObject.SetActive(false);

            sfx = Lighter.gameObject.AddComponent<AudioSource>();
            sfx.spatialBlend = 1f;
            sfx.minDistance = .6f;
            sfx.maxDistance = 4f;
            if (!flickClip)
            {
                float[] s = new float[5200];
                var r = new System.Random(42);
                for (int i = 0; i < s.Length; i++)
                {
                    float t = i / 44100f;
                    float click = i < 900 ? Mathf.Sin(18000f * t) * Mathf.Exp(-140f * t) * .55f : 0f;
                    float whoosh = i >= 700 ? (float)(r.NextDouble() - .5) * .35f * Mathf.Exp(-24f * (t - .016f)) : 0f;
                    s[i] = click + whoosh;
                }
                flickClip = AudioClip.Create("Çakmak", s.Length, 1, 44100, false);
                flickClip.SetData(s, 0);
            }
            if (!inhaleClip)
            {
                float[] s = new float[24000];
                var r = new System.Random(55);
                float lp = 0f;
                for (int i = 0; i < s.Length; i++)
                {
                    float env = Mathf.Sin(Mathf.PI * i / s.Length);
                    float n = (float)(r.NextDouble() * 2 - 1);
                    lp = lp * .68f + n * .32f;
                    float crackle = r.NextDouble() < .004 ? (float)(r.NextDouble() * .6) : 0f;
                    s[i] = (lp * .24f + crackle) * env * .42f;
                }
                inhaleClip = AudioClip.Create("NefesÇekme", s.Length, 1, 44100, false);
                inhaleClip.SetData(s, 0);
            }
            if (!exhaleClip)
            {
                float[] s = new float[32000];
                var r = new System.Random(66);
                float lp = 0f;
                for (int i = 0; i < s.Length; i++)
                {
                    float u = (float)i / s.Length;
                    float env = Mathf.Pow(Mathf.Sin(Mathf.PI * u), .7f) * (1f - .35f * u);
                    float n = (float)(r.NextDouble() * 2 - 1);
                    lp = lp * .84f + n * .16f;
                    s[i] = lp * env * .36f;
                }
                exhaleClip = AudioClip.Create("DumanÜfleme", s.Length, 1, 44100, false);
                exhaleClip.SetData(s, 0);
            }
            if (!sparkClip)
            {
                float[] s = new float[8000];
                var r = new System.Random(99);
                for (int i = 0; i < s.Length; i++)
                {
                    float t = i / 44100f;
                    float crack = (r.NextDouble() < .03 ? (float)(r.NextDouble() * 2 - 1) : (float)(r.NextDouble() * .35 - .175))
                        * Mathf.Exp(-34f * t);
                    s[i] = crack * .65f;
                }
                sparkClip = AudioClip.Create("Kıvılcım", s.Length, 1, 44100, false);
                sparkClip.SetData(s, 0);
            }

            smoke = Root(Body, "Duman", tip.localPosition).gameObject.AddComponent<ParticleSystem>();
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = smoke.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            // Tüm dumanlar evdeki sigaranın dumanıyla aynı: ince, yavaş yükselen, kıvrılarak açılan beyazımsı tül.
            main.maxParticles = 400;
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(.02f, .045f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            main.startColor = new Color(.86f, .88f, .9f, .5f);
            var shape = smoke.shape;
            shape.enabled = false;
            var emission = smoke.emission;
            emission.rateOverTime = 10;
            var velocity = smoke.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-.025f, .03f);
            velocity.y = new ParticleSystem.MinMaxCurve(.06f, .14f);
            velocity.z = new ParticleSystem.MinMaxCurve(-.025f, .025f);
            var size = smoke.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(
                new Keyframe(0, .3f), new Keyframe(.5f, 1.4f), new Keyframe(1, 2.6f)));
            var col = smoke.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(.8f, .82f, .85f), 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.55f, .12f), new GradientAlphaKey(.25f, .6f), new GradientAlphaKey(0, 1) });
            col.color = grad;
            var noise = smoke.noise;
            noise.enabled = true;
            noise.strength = .05f;
            noise.frequency = .8f;
            var smokeRenderer = smoke.GetComponent<ParticleSystemRenderer>();
            smokeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            smokeRenderer.receiveShadows = false;
            if (!haze)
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
            smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial = haze;
            smoke.Play();

            // Halka için ayrı sistem: rastgele savrulma yok, böylece "O" şekli bozulmadan ilerler.
            ring = Root(Body, "DumanHalkasi", tip.localPosition).gameObject.AddComponent<ParticleSystem>();
            ring.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var ringMain = ring.main;
            ringMain.simulationSpace = ParticleSystemSimulationSpace.World;
            ringMain.maxParticles = 120;
            ringMain.startSpeed = 0;
            var ringEmission = ring.emission;
            ringEmission.rateOverTime = 0;
            var ringShape = ring.shape;
            ringShape.enabled = false;
            var ringVelocity = ring.velocityOverLifetime;
            ringVelocity.enabled = true;
            ringVelocity.space = ParticleSystemSimulationSpace.World;
            ringVelocity.x = new ParticleSystem.MinMaxCurve(0f);
            ringVelocity.y = new ParticleSystem.MinMaxCurve(.04f);
            ringVelocity.z = new ParticleSystem.MinMaxCurve(0f);
            var ringSize = ring.sizeOverLifetime;
            ringSize.enabled = true;
            ringSize.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .7f), new Keyframe(1, 1.9f)));
            var ringColor = ring.colorOverLifetime;
            ringColor.enabled = true;
            ringColor.color = grad;
            ring.GetComponent<ParticleSystemRenderer>().sharedMaterial = haze;
            ring.Play();
        }

        public void Sync(byte cig, bool isLit)
        {
            burned = cig;
            lit = isLit;
            syncedAt = Time.time;
        }

        // Küllük izmaritlerle yavaş yavaş dolar; kül tabakası da kalınlaşır.
        public void SetButts(int count)
        {
            count = Mathf.Clamp(count, 0, Chair.ButtMax);
            if (count == buttCount || !butts) return;
            for (int i = butts.childCount - 1; i >= 0; i--) Object.Destroy(butts.GetChild(i).gameObject);
            buttCount = count;
            if (count == 0) return;
            float fill = count / (float)Chair.ButtMax;
            ashBed = Disc(butts, new(0, .010f + fill * .006f, 0), .040f + fill * .036f, .002f + fill * .009f, 0x6a6560);
            var r = new System.Random(911);
            for (int i = 0; i < count; i++)
            {
                // Halka halka dizilir; üst sıralar biraz yükselir.
                float ang = (float)(r.NextDouble() * Mathf.PI * 2);
                float rad = .006f + (float)r.NextDouble() * .02f;
                float h = .013f + (i / 6) * .0065f + fill * .006f;
                var butt = Root(butts, "İzmarit", new(Mathf.Cos(ang) * rad, h, Mathf.Sin(ang) * rad));
                butt.localRotation = Quaternion.Euler((float)r.NextDouble() * 18f - 9f, (float)r.NextDouble() * 360f, 0);
                Disc(butt, new(0, 0, 0), Dia * 1.02f, FilterLen, 0xd48137).localRotation = Quaternion.Euler(90, 0, 0);
                float paperLen = .006f + (float)r.NextDouble() * .01f;
                var p = Disc(butt, new(0, 0, (FilterLen + paperLen) * .5f), Dia * .98f, paperLen, 0xe9e2d4);
                p.localRotation = Quaternion.Euler(90, 0, 0);
                var tipAsh = Disc(butt, new(0, 0, FilterLen * .5f + paperLen + .001f), Dia * .9f, .002f, 0x3d3a37);
                tipAsh.localRotation = Quaternion.Euler(90, 0, 0);
            }
        }

        public void PlayLighter()
        {
            if (sfx && flickClip) sfx.PlayOneShot(flickClip, .40f);
        }

        public void PlayInhale()
        {
            if (sfx && inhaleClip) { sfx.pitch = Random.Range(.94f, 1.08f); sfx.PlayOneShot(inhaleClip, .18f); }
        }

        public void TickVisual(PropState state)
        {
            bool inhaling = state == PropState.CigaretteMouth && lit;
            bool lighting = state == PropState.CigaretteLighting;
            bool burning = lit || lighting;
            float elapsed = burned + (inhaling ? (Time.time - syncedAt) * 10f : 0f);
            float progress = Mathf.Clamp01(elapsed / Chair.CigEmpty);
            if (state == PropState.CigaretteUnlit || lighting) progress = 0f;

            currentLen = Mathf.Lerp(FullPaper, MinPaper, progress);
            paper.localPosition = new Vector3(0, 0, FilterLen + currentLen * .5f);
            paper.localScale = new Vector3(Dia, currentLen * .5f, Dia);

            bool hasAsh = burning || progress > .05f;
            ash.gameObject.SetActive(hasAsh);
            ash.localPosition = new Vector3(0, 0, FilterLen + currentLen - .001f);

            tip.gameObject.SetActive(burning);
            tip.localPosition = new Vector3(0, 0, FilterLen + currentLen + .0015f);
            smoke.transform.localPosition = tip.localPosition;

            var emission = smoke.emission;
            emission.rateOverTime = burning ? (inhaling ? 16f : 9f) : 0f;

            if (burning)
            {
                float pulse = .5f + .5f * Mathf.Sin(Time.time * (inhaling ? 14f : 7f));
                float heat = (inhaling || lighting) ? .78f + .22f * pulse : .22f + .10f * pulse;
                tint.SetColor("_BaseColor", Color.Lerp(new Color(.45f, .04f, .01f), new Color(2.4f, .72f, .09f), heat));
                ember.SetPropertyBlock(tint);
            }

            flame.gameObject.SetActive(lighting);
            flameInner.gameObject.SetActive(lighting);
            if (lighting)
            {
                float flick = .85f + .28f * Mathf.Sin(Time.time * 38f) * Mathf.Cos(Time.time * 23f);
                flame.localScale = new Vector3(.011f, .026f * flick, .011f);
                flameInner.localScale = new Vector3(.006f, .015f * flick, .006f);
            }
        }

        // intensity 0..1: kısa çekiş ince bir tutam, uzun çekiş büyük bir bulut.
        public void Puff(Vector3 origin, Vector3 forward, float intensity = .5f)
        {
            float k = Mathf.Clamp01(intensity);
            if (sfx && exhaleClip) { sfx.pitch = Random.Range(.92f, 1.06f); sfx.PlayOneShot(exhaleClip, Mathf.Lerp(.10f, .22f, k)); }
            // Evdeki nefes gibi: ağızdan süzülen ince bir akış (bir anda büyük bulut değil).
            var f = forward.sqrMagnitude > 1e-4f ? forward.normalized : Vector3.forward;
            var right = Vector3.Cross(Vector3.up, f);
            right = right.sqrMagnitude < 1e-4f ? Vector3.right : right.normalized;
            float seconds = .8f + Mathf.Lerp(.25f, 2.6f, k) * .45f;
            int count = Mathf.RoundToInt(seconds * 45);
            for (int i = 0; i < count; i++)
            {
                float frac = i / (float)Mathf.Max(1, count - 1);
                float speed = Random.Range(.28f, .55f);
                var dir = f * speed + Vector3.up * Random.Range(-.02f, .08f) + right * Random.Range(-.08f, .08f);
                float delay = frac * seconds; // akış süresince çıkmış gibi: geç çıkanlar yolun gerisinde
                smoke.Emit(new ParticleSystem.EmitParams
                {
                    position = origin + right * Random.Range(-.01f, .01f) + dir * (seconds - delay) * .25f,
                    velocity = dir,
                    startSize = Random.Range(.03f, .055f),
                    startLifetime = Random.Range(1.8f, 2.8f) - (seconds - delay) * .25f,
                    startColor = new Color(.86f, .87f, .88f, .28f),
                }, 1);
            }
        }

        // Ağızdan ileri giden, yavaşça genişleyip sönen "O" halkası.
        public int SmokeShape; // Karakterim duman şekli (Cosmetics.SmokeShape).

        public void Ring(Vector3 origin, Vector3 forward, bool sound = true)
        {
            if (sound && sfx && exhaleClip) { sfx.pitch = 1.3f; sfx.PlayOneShot(exhaleClip, .11f); }
            var f = forward.normalized;
            var right = Vector3.Cross(Vector3.up, f);
            right = right.sqrMagnitude < 1e-4f ? Vector3.right : right.normalized;
            var up = Vector3.Cross(f, right);
            int n = SmokeShape == 0 ? 32 : 44;
            float size = SmokeShape == 0 ? .024f : .03f;
            var shape = Cosmetics.SmokeShape(SmokeShape, n);
            for (int i = 0; i < n; i++)
            {
                var radial = right * shape[i].x + up * shape[i].y;
                ring.Emit(new ParticleSystem.EmitParams
                {
                    position = origin + f * .03f + radial * size,
                    velocity = f * .46f + radial * .065f,
                    startLifetime = 2.6f,
                    startSize = SmokeShape == 0 ? .042f : .034f
                }, 1);
            }
        }

        // Launches a spinning thrown cigarette along a ballistic arc and bursts bright sparks on impact!
        public static void LaunchFlick(MonoBehaviour host, Transform roomRoot, Vector3 startWorld, Vector3 targetWorld,
            bool wasLit, Vector3[] otherPlayerCenters)
        {
            if (!host) return;
            host.StartCoroutine(FlickRoutine(roomRoot, startWorld, targetWorld, wasLit, otherPlayerCenters));
        }

        static IEnumerator FlickRoutine(Transform roomRoot, Vector3 startWorld, Vector3 targetWorld,
            bool wasLit, Vector3[] otherPlayerCenters)
        {
            var proj = Root(roomRoot, "FırlatılanSigara");
            proj.position = startWorld;
            Disc(proj, new(0, 0, .012f), .0105f, .024f, 0xd48137).localRotation = Quaternion.Euler(90, 0, 0);
            Disc(proj, new(0, 0, .038f), .010f, .032f, 0xfff9ed).localRotation = Quaternion.Euler(90, 0, 0);
            if (wasLit) Part(proj, PrimitiveType.Sphere, new(0, 0, .055f), Vector3.one * .0115f, 0xff6e18, true);

            Vector3 delta = targetWorld - startWorld;
            float dist = Mathf.Max(.4f, delta.magnitude);
            float flightTime = Mathf.Clamp(dist / 4.2f, .16f, .72f);
            Vector3 vel = (delta - .5f * Physics.gravity * flightTime * flightTime) / flightTime;

            float elapsed = 0f;
            Vector3 prev = startWorld;
            bool impacted = false;
            Vector3 impactPos = targetWorld;

            while (elapsed < flightTime + .35f && proj)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                Vector3 next = startWorld + vel * elapsed + .5f * Physics.gravity * (elapsed * elapsed);
                proj.position = next;
                proj.Rotate(540f * dt, 310f * dt, 220f * dt, Space.Self);

                // Check hit against other players' torsos/heads first!
                if (otherPlayerCenters != null)
                {
                    for (int i = 0; i < otherPlayerCenters.Length; i++)
                    {
                        if (Vector3.Distance(next, otherPlayerCenters[i]) < .34f)
                        {
                            impacted = true;
                            impactPos = next;
                            break;
                        }
                    }
                }
                if (!impacted && elapsed >= flightTime)
                {
                    impacted = true;
                    impactPos = next;
                }
                else if (!impacted && next.y <= .768f && Mathf.Abs(next.x) < 1.38f && Mathf.Abs(next.z) < 1.38f)
                {
                    impacted = true;
                    impactPos = new Vector3(next.x, .768f, next.z);
                }
                else if (!impacted && next.y <= .04f)
                {
                    impacted = true;
                    impactPos = new Vector3(next.x, .04f, next.z);
                }
                if (impacted) break;
                prev = next;
                yield return null;
            }

            if (proj)
            {
                proj.position = impactPos;
                if (wasLit) SpawnSparks(roomRoot, impactPos);
                // Short little bounce & settle before disappearing.
                Vector3 bounceVel = (prev - impactPos).normalized * .35f + Vector3.up * .45f;
                float bTime = 0f;
                while (bTime < .35f && proj)
                {
                    bTime += Time.deltaTime;
                    proj.position = impactPos + bounceVel * bTime + .5f * Physics.gravity * (bTime * bTime);
                    if (proj.position.y < .03f) proj.position = new Vector3(proj.position.x, .03f, proj.position.z);
                    proj.Rotate(220f * Time.deltaTime, 120f * Time.deltaTime, 0, Space.Self);
                    yield return null;
                }
                yield return new WaitForSeconds(2.5f);
                if (proj) Object.Destroy(proj.gameObject);
            }
        }

        static void SpawnSparks(Transform roomRoot, Vector3 worldPos)
        {
            var holder = Root(roomRoot, "Kıvılcım");
            holder.position = worldPos;
            var audio = holder.gameObject.AddComponent<AudioSource>();
            audio.spatialBlend = 1f;
            audio.minDistance = .8f;
            audio.maxDistance = 6f;
            if (sparkClip) { audio.pitch = Random.Range(.92f, 1.15f); audio.PlayOneShot(sparkClip, .8f); }

            var ps = holder.gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.18f, .46f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.45f, 1.55f);
            main.startSize = new ParticleSystem.MinMaxCurve(.014f, .028f);
            main.gravityModifier = .65f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .88f, .28f), new Color(1f, .32f, .05f));
            var emission = ps.emission;
            emission.rateOverTime = 0;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .018f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0)));
            if (!sparkMat)
            {
                sparkMat = new Material(Bootstrap.Current.unlit);
                sparkMat.SetColor("_BaseColor", new Color(2.4f, 1.15f, .25f, 1f));
            }
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = sparkMat;
            ps.Emit(16);
            Object.Destroy(holder.gameObject, 1.2f);
        }
    }
}
