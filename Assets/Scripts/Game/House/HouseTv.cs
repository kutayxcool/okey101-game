using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Cue = Okey.Game.HouseSounds.Cue;

namespace Okey.Game
{
    // Evin televizyonu: E ile açılır kapanır, K ile kanal değişir. Kanal 55 haberleri HouseBroadcast'te, öbür kanallar TvShows'tadır.
    internal sealed class HouseTv : MonoBehaviour
    {
        public bool On { get; private set; }
        static readonly string[] names = { "KANAL 55  HABER", "KANAL 7  DİZİ", "SPOR 3  MAÇ", "KANAL 12  YARIŞMA" };
        static int last; // kariyer dışında son izlenen kanal
        Camera viewer, studio;
        RenderTexture output;
        Material display;
        Transform screen, canvas;
        Vector3 size;
        Light spill;
        AudioSource effects, speech;
        HouseBroadcast programme;
        readonly TvShow[] shows = new TvShow[4]; // sıfırıncı boş: haberler
        Texture2D noise;
        Text badge;
        float power, elapsed, nextFrame, drawn, noisy, badgeUntil;
        int segment = -1, channel = -1;
        bool paused;

        internal void Setup(HouseLayout layout, Camera main)
        {
            viewer = main;
            output = new RenderTexture(512, 384, 16, RenderTextureFormat.ARGB32) { name = "Televizyon", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            output.Create();
            var rig = Shapes.Root(transform, "Yayın kamerası");
            rig.SetPositionAndRotation(new Vector3(0, -200, 0), Quaternion.identity);
            studio = rig.gameObject.AddComponent<Camera>();
            studio.enabled = false;
            studio.orthographic = true;
            studio.orthographicSize = 192;
            studio.nearClipPlane = .1f;
            studio.farClipPlane = 5;
            studio.clearFlags = CameraClearFlags.SolidColor;
            studio.backgroundColor = Color.black;
            studio.targetTexture = output;
            studio.allowHDR = false;
            studio.allowMSAA = false;
            var c = new GameObject("Yayın", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas = c.transform;
            canvas.SetParent(rig, false);
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = studio;
            c.planeDistance = 1;
            programme = new HouseBroadcast(canvas);
            shows[1] = new TvSerial(canvas);
            shows[2] = new TvMatch(canvas);
            shows[3] = new TvQuiz(canvas);
            badge = ScreenKit.Txt(canvas, "", 0, 118, 470, 44, 30, new Color(.45f, 1, .5f), TextAnchor.MiddleRight, true);
            size = new Vector3(layout.TvScreenSize.x, layout.TvScreenSize.y, 1);
            screen = Shapes.Part(transform, PrimitiveType.Quad, new Vector3(0, 0, .002f), size, 0xffffff, true);
            // Unity'nin hazır dörtgeni -Z'ye bakar.
            screen.localRotation = Quaternion.Euler(0, 180, 0);
            display = new Material(Bootstrap.Current.unlit);
            display.SetColor("_BaseColor", Color.white);
            screen.GetComponent<Renderer>().sharedMaterial = display;
            spill = HouseRoom.Lamp(transform, new Vector3(0, 0, .29f), 0, Color.cyan, 4);
            effects = HouseSounds.Source(transform);
            speech = HouseSounds.Source(transform);
            noise = new Texture2D(128, 96, TextureFormat.RGBA32, false) { name = "Karlanma", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var r = new System.Random(4);
            for (int y = 0; y < 96; y++) for (int x = 0; x < 128; x++) { float v = (float)r.NextDouble(); noise.SetPixel(x, y, new Color(v, v, v * 1.05f)); }
            noise.Apply(false, true);
            Toggle();
        }

        /// <summary>Görüntüyü başka bir televizyonun camına taşır; at boşsa eski televizyona döner. Yenisi karlanmaz.</summary>
        internal void Fit(Vector3? at, Vector2 glass)
        {
            place ??= transform.localPosition;
            if (at is { } spot) transform.position = HouseMode.Root.TransformPoint(spot);
            else transform.localPosition = place.Value;
            size = new Vector3(glass.x, glass.y, 1);
            screen.localScale = size;
            programme.Clear = at != null;
        }
        Vector3? place;

        internal void Toggle()
        {
            On = !On;
            screen.gameObject.SetActive(true);
            if (On && power == 0) screen.localScale = new Vector3(size.x * .012f, size.y * .009f, 1);
            Picture(Texture2D.whiteTexture);
            spill.enabled = On;
            HouseSounds.Play(effects, Cue.Static, .21f);
            Hush();
            segment = -1;
            if (On) elapsed = 0;
            else Leave();
        }

        // ---------- Kanallar ----------

        TvShow Show => channel > 0 ? shows[channel] : null;
        bool open; // kanalın sahnesi kurulu

        /// <summary>Ekrana bakılıyor mu: kumandanın tuşları yalnız o zaman çalışır.</summary>
        bool Watched
        {
            get
            {
                if (!On || power < 1 || channel < 0 || paused || HouseInteraction.Idle || !HouseInteraction.Instance || !viewer || !viewer.isActiveAndEnabled) return false;
                var to = transform.position - viewer.transform.position;
                float far = to.magnitude;
                if (far > 6 || Vector3.Dot(to / far, viewer.transform.forward) < .88f || Vector3.Dot(to, transform.forward) > 0) return false;
                // Arada duvar varsa izlenmiyordur; televizyonun kendi gövdesi sayılmaz.
                return !Physics.Raycast(viewer.transform.position, to / far, out var hit, far, ~0, QueryTriggerInteraction.Ignore) || hit.distance > far - .7f;
            }
        }

        /// <summary>Televizyona bakana gösterilen tuşlar; bakmıyorsa null.</summary>
        internal string Hint => !Watched ? null : Show?.Hint is { } more ? "[K] Kanal   ·   " + more : "[K] Kanal değiştir";

        void Update()
        {
            var k = Keyboard.current;
            if (k == null || !Watched) return;
            if (k.kKey.wasPressedThisFrame) { Tune((channel + 1) % shows.Length); return; }
            if (Show is not { } show) return;
            int digit = k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame ? 1 : k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame ? 2
                : k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame ? 3 : k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame ? 4
                : k.digit5Key.wasPressedThisFrame || k.numpad5Key.wasPressedThisFrame ? 5 : 0;
            if (digit > 0) show.Press(digit);
        }

        /// <summary>Kanalı değiştirir; at verilirse yayın o saniyeden başlar.</summary>
        internal void Tune(int to, float at = 0)
        {
            Leave();
            channel = to;
            if (CareerMode.Active) CareerMode.State.Tv.channel = to; else last = to;
            elapsed = at;
            segment = -1;
            noisy = Time.time + .28f;
            badge.text = names[to];
            badgeUntil = Time.time + 2.6f;
            Hush();
            HouseSounds.Play(effects, Cue.Static, .19f);
        }
        internal TvShow Now => Show;

        void Leave()
        {
            if (open) { Show?.Close(); Show?.Page.gameObject.SetActive(false); }
            open = false;
        }

        void Hush()
        {
            speech.Stop();
            speech.pitch = 1;
            speech.mute = false;
        }

        void Picture(Texture t)
        {
            display.SetTexture("_BaseMap", t);
            display.SetTextureOffset("_BaseMap", t == noise ? new Vector2(Random.value, Random.value) : Vector2.zero);
        }

        void LateUpdate()
        {
            if (paused != HouseHud.Frozen)
            {
                paused = HouseHud.Frozen;
                if (paused) { effects.Pause(); speech.Pause(); }
                else { effects.UnPause(); speech.UnPause(); }
            }
            if (paused) return;
            if (!On && power <= 0)
            {
                screen.gameObject.SetActive(false);
                return;
            }
            power = Mathf.MoveTowards(power, On ? 1 : 0, Time.deltaTime / .3f);
            if (power < 1)
            {
                float w = Mathf.SmoothStep(.012f, 1, power * 3);
                float h = Mathf.SmoothStep(.009f, 1, (power - .32f) / .68f);
                screen.localScale = new Vector3(size.x * w, size.y * h, 1);
                if (power == 0) screen.gameObject.SetActive(false);
                return;
            }
            if (channel < 0) channel = Mathf.Clamp(CareerMode.Active ? CareerMode.State.Tv.channel : last, 0, shows.Length - 1);
            bool near = (viewer.transform.position - transform.position).sqrMagnitude <= 81;
            if (!near)
            {
                if (speech.isPlaying) Hush();
                segment = -1;
                // Evden çıkınca kanalın sahnesi bellekte beklemesin.
                if (open && (viewer.transform.position - transform.position).sqrMagnitude > 900) Leave();
                return;
            }
            elapsed += Time.deltaTime;
            if (Time.time < nextFrame) return;
            nextFrame = Time.time + 1f / 30;
            screen.localScale = size;
            if (Time.time < noisy)
            {
                Picture(noise);
                spill.color = Color.white;
                spill.intensity = .5f + .5f * Random.value;
                return;
            }
            float dt = Mathf.Min(.1f, Time.time - drawn);
            drawn = Time.time;
            badge.enabled = Time.time < badgeUntil;
            if (!open)
            {
                open = true;
                for (int i = 1; i < shows.Length; i++) shows[i].Page.gameObject.SetActive(i == channel);
                programme.Shown = channel == 0;
                badge.transform.SetAsLastSibling();
                Show?.Open();
                drawn = Time.time;
            }
            var glow = Show is { } show ? Air(show, dt) : News();
            Canvas.ForceUpdateCanvases();
            studio.Render();
            Picture(output);
            spill.color = glow;
            spill.intensity = .8f + .055f * Mathf.Sin(31 * elapsed) + .04f * Mathf.Sin(13 * elapsed);
        }

        Color Air(TvShow show, float dt)
        {
            show.Draw(elapsed, dt);
            // Konuşmalar mırıltıdır: konuşanın sesine göre kalınlaşır, susunca kesilir.
            float voice = show.Voice;
            if (voice > 0)
            {
                if (!speech.isPlaying) HouseSounds.Loop(speech, Cue.Murmur, show.Loud);
                speech.pitch = voice;
            }
            speech.mute = voice <= 0;
            return show.Glow;
        }

        Color News()
        {
            float at = elapsed % 40;
            int section = at < 16 ? 0 : at < 24 ? 1 : at < 32 ? 2 : 3;
            if (section != segment)
            {
                if (segment >= 0) HouseSounds.Play(effects, Cue.Static, .19f);
                segment = section;
                HouseSounds.Play(effects, Cue.Jingle, .24f);
                if (section == 0) HouseSounds.Loop(speech, Cue.Murmur, .32f);
                else speech.Stop();
            }
            programme.Draw(section, at);
            return section switch
            {
                0 => new Color(.46f, .68f, 1), 1 => new Color(.38f, .94f, 1),
                2 => new Color(1, .73f, .48f), _ => new Color(.48f, 1, .66f)
            };
        }

        internal void Dispose()
        {
            enabled = false;
            Leave();
            speech.Stop();
            effects.Stop();
            studio.targetTexture = null;
            studio.gameObject.SetActive(false);
            programme.Dispose();
            output.Release();
            Destroy(output);
            Destroy(display);
            Destroy(noise);
            // Kamera, tuval, ekran ve ses kaynakları evin hiyerarşisiyle gider.
        }
    }
}
