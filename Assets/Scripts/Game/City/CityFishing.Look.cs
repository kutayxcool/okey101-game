using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Balık tutmanın görünüşü: olta, misina, mantar, sıçrayan su, balıklar ve göstergeler.
    internal sealed partial class CityFishing
    {
        const int Links = 12;
        const float Link1 = .19f;

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        Folk me;
        Transform rod, tip, crank, floater, shown;
        readonly Transform[] links = new Transform[Links];
        LineRenderer line;
        readonly List<(Transform t, float age, float size)> rings = new();
        readonly List<(Transform t, Vector3 v)> drops = new();
        AudioSource voice;
        float raised = 30, bend, turn;

        void Model()
        {
            var set = Bootstrap.Current.settings;
            me = Folk.Create(frame, set.avatar, set.look, 5);
            if (me != null)
            {
                me.Frame.localPosition = P(0, .12f, EyeZ - .16f);
                foreach (var c in me.Frame.GetComponentsInChildren<Collider>(true)) Destroy(c);
                if (me.Bone("Head") is { } skull) skull.localScale = Vector3.one * .001f;
                me.Bend = 4;
            }
            // Olta: mantar sap, makara ve ucuna doğru incelen, asılınca yay gibi eğilen kamış.
            rod = Root(frame, "Olta");
            var cork = Finish(0xb98a56, .15f);
            var black = Finish(0x17191d, .5f);
            var steel = Finish(0xc4cace, .85f, .5f);
            Put(rod, "Sap", Tube(new[] { P(0, 0, -.34f), P(0, 0, .10f) }, .0165f, 10), cork);
            Put(rod, "Topuz", Tube(new[] { P(0, 0, -.37f), P(0, 0, -.33f) }, .021f, 10), black);
            Put(rod, "Bilezik", Tube(new[] { P(0, 0, .09f), P(0, 0, .13f) }, .019f, 10), Finish(0xc83a2a, .6f));
            var reel = Root(rod, "Makara", P(0, -.058f, -.02f));
            Put(reel, "Ayak", Tube(new[] { P(0, .05f, 0), P(0, .01f, 0) }, .008f, 8), black);
            Disc(reel, default, .074f, .052f, 0x22262c).localEulerAngles = P(0, 0, 90);
            Disc(reel, default, .054f, .060f, 0xe8edf0).localEulerAngles = P(0, 0, 90);
            crank = Root(reel, "Kol", P(-.036f, 0, 0));
            Put(crank, "Mil", Tube(new[] { P(0, 0, 0), P(-.012f, .052f, 0) }, .005f, 6), steel);
            Put(crank, "Topuz", Tube(new[] { P(-.008f, .052f, 0), P(-.042f, .052f, 0) }, .010f, 8), black);
            var at = rod;
            for (int i = 0; i < Links; i++)
            {
                float a = Mathf.Lerp(.0105f, .0024f, (float)i / Links);
                links[i] = Root(at, "Kamış", P(0, 0, i == 0 ? .10f : Link1));
                Put(links[i], "Parça", Tube(new[] { P(0, 0, 0), P(0, 0, Link1 + .004f) }, a, 8), i % 3 == 2 ? Finish(0xd8b04a, .7f, .3f) : Finish(0x1f4a5e, .75f, .2f));
                if (i % 2 == 1) Disc(links[i], P(0, -a - .008f, Link1 * .9f), .020f, .003f, 0xb8bec4).localEulerAngles = P(90, 0, 0);
                at = links[i];
            }
            tip = Root(at, "Uç", P(0, 0, Link1));
            // Mantar: alt yarısı beyaz, üstü kırmızı, tepesi gece de seçilen çubuk.
            floater = Root(frame, "Mantar");
            Ball(floater, P(0, -.02f, 0), P(.15f, .15f, .15f), 0xf2f0e8);
            Ball(floater, P(0, .012f, 0), P(.152f, .13f, .152f), 0xd8281e);
            Disc(floater, P(0, .13f, 0), .020f, .15f, 0xffc42a, true);
            var thread = Root(frame, "Misina").gameObject;
            line = thread.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 14;
            line.sharedMaterial = Paint(0xeef4f6);
            line.startWidth = .0035f;
            line.endWidth = .014f;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var c in GetComponentsInChildren<Collider>(true)) Destroy(c);
            voice = KiraathanePeople.Source(gameObject, 30);
            voice.spatialBlend = 0;
            StreetBuilder.SetLayer(frame, StreetBuilder.Outside);
        }

        void Sound(AudioClip clip, float volume, float pitch = 1)
        {
            voice.pitch = pitch;
            voice.PlayOneShot(clip, volume * KiraathanePeople.Volume);
        }

        // ---------- Su ----------

        float SeaY(Vector3 local) => CityCoast.Sea ? frame.InverseTransformPoint(P(0, CityCoast.Sea.Surface(frame.TransformPoint(local)), 0)).y : Water;

        void Ring(float size)
        {
            var path = new List<Vector3>();
            for (int i = 0; i < 24; i++) path.Add(P(Mathf.Cos(i * Mathf.PI / 12), 0, Mathf.Sin(i * Mathf.PI / 12)));
            var r = Put(frame, "Halka", Tube(path, .03f, 4, true), Paint(0xb8dce6));
            r.localPosition = P(bob.x, SeaY(bob) + .02f, bob.z);
            r.localScale = Vector3.one * .08f;
            r.gameObject.layer = floater.gameObject.layer;
            rings.Add((r, 0, size));
        }

        void Splash(float size, float loud)
        {
            Ring(size);
            Ring(size * .6f);
            for (int i = 0; i < 9; i++)
            {
                var d = Ball(frame, P(bob.x, SeaY(bob), bob.z), Vector3.one * (.05f + .06f * (float)dice.NextDouble()) * size, 0xd6eef4);
                if (d.TryGetComponent<Collider>(out var c)) Destroy(c);
                d.gameObject.layer = floater.gameObject.layer;
                drops.Add((d, P((float)dice.NextDouble() - .5f, 1.3f + 1.4f * (float)dice.NextDouble(), (float)dice.NextDouble() - .5f) * (1.5f * size)));
            }
            Sound(CitySounds.Splash, loud, .9f + .3f * (float)dice.NextDouble());
        }

        void Spray(float dt)
        {
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                var (t, age, size) = rings[i];
                age += dt;
                if (age > 1.2f) { Destroy(t.gameObject); rings.RemoveAt(i); continue; }
                rings[i] = (t, age, size);
                float k = age / 1.2f;
                t.localScale = P(.08f + size * k, Mathf.Max(.01f, 1 - k) * .5f, .08f + size * k);
            }
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var (t, v) = drops[i];
                v += Vector3.down * 9 * dt;
                t.localPosition += v * dt;
                drops[i] = (t, v);
                if (t.localPosition.y > Water - .15f) continue;
                Destroy(t.gameObject);
                drops.RemoveAt(i);
            }
        }

        // ---------- Her karede ----------

        void LateUpdate()
        {
            if (this != Current || !frame) return;
            float dt = Mathf.Min(Time.deltaTime, .05f), pull = step == Step.Fight ? fight.Tension : 0;
            Spray(dt);
            // Göz: bakış yumuşar, balık asılınca hafifçe sarsılır.
            look = Mathf.Lerp(look, yaw, 1 - Mathf.Exp(-dt * 14));
            lookUp = Mathf.Lerp(lookUp, pitch, 1 - Mathf.Exp(-dt * 14));
            var eye = HouseMode.Eye;
            var shake = step == Step.Fight ? P(Mathf.PerlinNoise(Time.time * 9, 0) - .5f, Mathf.PerlinNoise(0, Time.time * 9) - .5f, 0) * (1.1f * fight.Pull) : default;
            eye.transform.SetPositionAndRotation(frame.TransformPoint(P(0, EyeY, EyeZ)), frame.rotation * Quaternion.Euler(lookUp + shake.y, look + shake.x, 0));
            eye.fieldOfView = Mathf.Lerp(eye.fieldOfView, step == Step.Fight ? 58 : step == Step.Wait ? 44 : 66, 1 - Mathf.Exp(-dt * 3));

            // Kamış: kurulurken geriye kalkar, savrulurken öne iner, çekerken yay olur.
            float want = step switch { Step.Charge => 40 + 48 * power, Step.Fly => since < .22f ? -8 : 20, Step.Fight => 52 - 10 * pull, Step.Show => 58, Step.Wait when plunged => 12, _ => 24 };
            raised = Mathf.Lerp(raised, want, 1 - Mathf.Exp(-dt * (step == Step.Fly ? 22 : 8)));
            float arc = step switch { Step.Charge => -16 * power, Step.Fly => since < .22f ? -38 : 6, Step.Fight => 14 + 92 * pull + 14 * fight.Pull, Step.Show => 26, Step.Wait when plunged => 38, _ => 7 };
            bend = Mathf.Lerp(bend, arc, 1 - Mathf.Exp(-dt * 11));
            var body = Quaternion.Euler(0, look, 0);
            rod.localPosition = P(0, EyeY - .46f, EyeZ) + body * P(.17f, 0, .40f);
            rod.localRotation = body * Quaternion.Euler(-raised, -5 + slide * 2, 0);
            for (int i = 0; i < Links; i++) links[i].localRotation = Quaternion.Euler(bend * (.4f + 1.2f * i / Links) / Links, 0, 0);
            if (step == Step.Fight && was) turn += dt * 620;
            crank.localRotation = Quaternion.Euler(turn, 0, 0);
            if (me != null)
            {
                me.Frame.localRotation = body;
                me.Frame.localPosition = P(0, .12f, EyeZ) + body * P(0, 0, -.16f);
                me.RightGoal = me.Frame.InverseTransformPoint(rod.TransformPoint(P(.02f, -.01f, -.17f)));
                me.LeftGoal = me.Frame.InverseTransformPoint(step == Step.Fight ? crank.TransformPoint(P(-.03f, .045f, 0)) : rod.TransformPoint(P(-.02f, -.012f, .06f)));
                me.Tick(dt, 0);
            }

            // Mantar ve misina.
            Vector3 end;
            if (step is Step.Ready or Step.Charge or Step.Show)
            {
                end = frame.InverseTransformPoint(tip.position) + P(Mathf.Sin(Time.time * 1.7f) * .02f, step == Step.Show ? -.34f : -.62f, Mathf.Cos(Time.time * 1.3f) * .02f);
                bob = end;
            }
            else
            {
                end = bob;
                if (step != Step.Fly) end.y = SeaY(bob) + .03f - dip;
            }
            floater.localPosition = end;
            // Uzağa düşen mantar da seçilsin: göze uzaklığıyla büyür.
            floater.localScale = Vector3.one * Mathf.Clamp((floater.position - eye.transform.position).magnitude / 6, 1, 2.6f);
            floater.localRotation = step == Step.Fight ? Quaternion.Euler(-30, 0, slide * 20) : Quaternion.Euler(6 * Mathf.Sin(Time.time * 1.9f), 0, 6 * Mathf.Cos(Time.time * 1.5f));
            floater.gameObject.SetActive(step != Step.Show);
            Vector3 a = tip.position, b = frame.TransformPoint(end + P(0, .1f, 0));
            float sag = step switch { Step.Wait => plunged ? .02f : .55f, Step.Fight => .35f * Mathf.Clamp01(.5f - pull), Step.Fly => .3f, _ => 0 };
            for (int i = 0; i < line.positionCount; i++)
            {
                float t = i / (line.positionCount - 1f);
                line.SetPosition(i, Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t)));
            }
            line.endWidth = Mathf.Lerp(.0035f, .016f, Mathf.InverseLerp(1, 14, (b - a).magnitude));
            if (shown)
            {
                // Tutulan balık oltanın ucunda, göz önünde çırpınır.
                float calm = Mathf.Exp(-since * .8f);
                var hang = eye.transform.TransformPoint(P(-.02f, .02f, 1.02f + .35f * bigger));
                shown.position = Vector3.Lerp(b, hang, Mathf.SmoothStep(0, 1, since / .5f));
                shown.rotation = eye.transform.rotation * Quaternion.Euler(0, 180 + 24 * Mathf.Sin(since * 1.1f), 0) * Quaternion.Euler(0, 0, -8 + 22 * calm * Mathf.Sin(since * 17));
                line.SetPosition(line.positionCount - 1, shown.TransformPoint(P(FishLook.Long(fish, grams) * .46f, .02f, 0)));
                for (int i = 1; i < line.positionCount - 1; i++) line.SetPosition(i, Vector3.Lerp(a, line.GetPosition(line.positionCount - 1), i / (line.positionCount - 1f)));
                if (step != Step.Show) { Destroy(shown.gameObject); shown = null; }
            }
        }

        float bigger;
        void Catch()
        {
            if (shown) Destroy(shown.gameObject);
            shown = Root(frame, "Tutulan");
            FishLook.Build(shown, fish, grams);
            bigger = FishLook.Long(fish, grams);
            StreetBuilder.SetLayer(shown, StreetBuilder.Outside);
        }

        // ---------- Göstergeler ----------

        static readonly Color ink = ScreenKit.Hex("10141CE6"), soft = ScreenKit.Hex("A9B4C4"), gold = ScreenKit.Hex("F2C14E"), good = ScreenKit.Hex("5FD08A"), bad = ScreenKit.Hex("F0644E");
        RectTransform canvas, body, needle, near1, fill;
        Text say;
        float sayUntil;

        void Ui()
        {
            canvas = BigScreen.Canvas("Balık ekranı", 240);
            var tag = ScreenKit.Plate(canvas, 0, 0, 620, 50, ink, 18);
            Anchor(tag.rectTransform, .5f, 1, 0, -210);
            say = ScreenKit.Txt(tag.transform, "", 0, 0, 590, 44, 22, Color.white, heavy: true);
            tag.gameObject.SetActive(false);
        }

        static void Anchor(RectTransform r, float ax, float ay, float x, float y)
        {
            r.anchorMin = r.anchorMax = new Vector2(ax, ay);
            r.anchoredPosition = new Vector2(x, y);
        }

        void Say(string text, bool fine)
        {
            say.text = Lang.T(text);
            say.color = fine ? good : Color.white;
            say.transform.parent.gameObject.SetActive(true);
            sayUntil = Time.time + 3.4f;
        }

        // Her adımın kendi alt şeridi vardır.
        void Draw()
        {
            if (!canvas) return;
            if (body) { body.gameObject.SetActive(false); Destroy(body.gameObject); }
            needle = near1 = fill = null;
            body = ScreenKit.Node(canvas, 0, 0, 0, 0, "Şerit");
            Anchor(body, .5f, 0, 0, 0);
            void Hint(string text, float y = 64)
            {
                var plate = ScreenKit.Plate(body, 0, y, 860, 50, ink, 18);
                ScreenKit.Txt(plate.transform, text, 0, 0, 830, 44, 21, Color.white);
            }
            int n = S.Jobs.creel.Count;
            string creel = n == 0 ? $"Kova boş   ·   Defterde {S.AlbumCount}/14 tür" : $"Kova {n}/{CareerState.CreelLimit}   ·   {ScreenKit.Cash(S.CreelWorth)}   ·   Defterde {S.AlbumCount}/14 tür";
            var top = ScreenKit.Plate(body, 0, 118, 520, 38, new Color(ink.r, ink.g, ink.b, .72f), 14);
            ScreenKit.Txt(top.transform, creel, 0, 0, 500, 34, 18, soft);
            switch (step)
            {
                case Step.Ready:
                    Hint("[Boşluk] basılı tut, güç dolunca bırak: olta savrulur   ·   [Esc] Bırak");
                    break;
                case Step.Charge:
                {
                    top.gameObject.SetActive(false);
                    var bar = Bar(150, 560, 30, "Savurma gücü");
                    fill = ScreenKit.Plate(bar, 0, 0, 10, 22, gold, 9).rectTransform;
                    Hint("Uzağa düşen oltaya iri balık gelir");
                    break;
                }
                case Step.Fly: break;
                case Step.Wait:
                    if (plunged)
                    {
                        var hot = ScreenKit.Plate(body, 0, 190, 420, 84, ScreenKit.Hex("D8382A"), 24, .3f);
                        ScreenKit.Rim(hot.transform, Color.white, 24, 3);
                        ScreenKit.Txt(hot.transform, "ŞİMDİ!   [Boşluk]", 0, 0, 390, 70, 38, Color.white, heavy: true);
                    }
                    else Hint("Mantarı izle: oynarken bekle, suya dalınca [Boşluk]");
                    break;
                case Step.Fight:
                {
                    top.gameObject.SetActive(false);
                    var bar = Bar(176, 700, 34, "Misina");
                    // Gevşek, iyi ve kopma bölgeleri.
                    foreach (var (a, b, c) in new[] { (0f, .14f, "3A6A9A"), (.14f, .72f, "2F8A52"), (.72f, .90f, "D8A02A"), (.90f, 1f, "D8382A") })
                        ScreenKit.Plate(bar, ((a + b) / 2 - .5f) * 688, 0, (b - a) * 688 - 2, 24, ScreenKit.Hex(c), 6);
                    needle = ScreenKit.Plate(bar, 0, 0, 10, 46, Color.white, 5).rectTransform;
                    var way = Bar(112, 700, 22, "Balık");
                    near1 = ScreenKit.Plate(way, 0, 0, 10, 14, gold, 6).rectTransform;
                    Hint("[Boşluk] basılı: sar   ·   Bırak: gevşet   ·   Kırmızıda kopar, mavide iğne çıkar", 58);
                    break;
                }
                case Step.Show:
                {
                    top.gameObject.SetActive(false);
                    var f = FishBook.All[fish];
                    var card = ScreenKit.Plate(body, 0, 214, 560, 190, ink, 24);
                    ScreenKit.Rim(card.transform, record ? gold : new Color(1, 1, 1, .18f), 24, record ? 3 : 1.5f);
                    ScreenKit.Txt(card.transform, f.Name, 0, 56, 520, 52, 38, Color.white, heavy: true);
                    ScreenKit.Txt(card.transform, f.Junk ? "Denizden çöp çıktı, Hacer yine de iki dolar verir" : $"{Weight(grams)}   ·   Hacer {ScreenKit.Cash(FishBook.Price(fish, grams))} verir", 0, 10, 520, 34, 22, gold, heavy: true);
                    ScreenKit.Txt(card.transform, f.Junk ? "Yine de iyi asıldın" : record ? "Bu türde en iri balığın, deftere yazıldı!" : $"En irisi {Weight(S.Jobs.album[fish])}", 0, -26, 520, 30, 19, record ? good : soft);
                    ScreenKit.Txt(card.transform, "[Boşluk] Kovaya koy", 0, -64, 520, 30, 20, Color.white, heavy: true);
                    break;
                }
            }

            RectTransform Bar(float y, float w, float h, string name)
            {
                var back = ScreenKit.Plate(body, 0, y, w, h, ink, 12);
                ScreenKit.Rim(back.transform, new Color(1, 1, 1, .25f), 12, 1.5f);
                var t = ScreenKit.Txt(body, name, -w / 2 - 78, y, 140, 28, 19, Color.white, TextAnchor.MiddleRight, true);
                ScreenKit.Shade(t);
                return back.rectTransform;
            }
        }

        internal static string Weight(int grams) => grams >= 1000 ? (grams / 1000f).ToString("0.0", ScreenKit.Turkish) + " kg" : grams + " g";

        void Meters()
        {
            if (say.transform.parent.gameObject.activeSelf && Time.time > sayUntil) say.transform.parent.gameObject.SetActive(false);
            if (fill)
            {
                float w = 548 * power;
                fill.sizeDelta = new Vector2(Mathf.Max(18, w), 22);
                fill.anchoredPosition = new Vector2(-274 + Mathf.Max(18, w) / 2, 0);
                fill.GetComponent<Image>().color = Color.Lerp(good, bad, power * power);
            }
            if (needle) needle.anchoredPosition = new Vector2((Mathf.Clamp01(fight.Tension) - .5f) * 684, 0);
            if (near1)
            {
                float w = Mathf.Max(14, 688 * fight.Near);
                near1.sizeDelta = new Vector2(w, 14);
                near1.anchoredPosition = new Vector2(-344 + w / 2, 0);
            }
        }
    }

    /// <summary>Balığın defterdeki fotoğrafı.</summary>
    internal static class FishArt
    {
        static readonly Texture2D[] shots = new Texture2D[FishBook.All.Length];
        internal static Texture2D Of(int fish)
        {
            if (shots[fish]) return shots[fish];
            int grams = (FishBook.All[fish].Least + FishBook.All[fish].Most) / 2;
            float n = FishLook.Long(fish, grams);
            return shots[fish] = Studio.Shot(FishBook.All[fish].Name, root => FishLook.Build(root, fish, grams), new Vector3(.4f, .5f, 3.2f) * n, default, 24, new Color(.16f, .30f, .38f));
        }
    }

    /// <summary>Balıkların modeli: her tür kendi renginde ve biçimindedir. Burun +X, sırt +Y.</summary>
    internal static class FishLook
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);

        /// <summary>Boyu, metre: ağırlığın küp kökünden.</summary>
        internal static float Long(int fish, int grams)
        {
            var f = FishBook.All[fish];
            return f.Junk ? .28f : Mathf.Clamp(.105f * Mathf.Pow(grams, 1 / 3f) * .43f, .17f, .95f);
        }

        internal static void Build(Transform p, int fish, int grams)
        {
            var f = FishBook.All[fish];
            float n = Long(fish, grams);
            if (f.Junk) { Junk(p, f.Name == "Eski çizme"); return; }
            bool flat = f.Name == "Kalkan", tuna = f.Name is "Orkinos" or "Palamut", tall = f.Name is "Çipura" or "Karagöz" or "İzmarit", slim = f.Name is "İstavrit" or "Sardalya" or "Mezgit";
            float h = n * (flat ? .66f : tall ? .42f : slim ? .20f : tuna ? .29f : .26f), t = n * (flat ? .08f : tuna ? .20f : .12f);
            var back = Finish(f.Color, .72f, .25f);
            var belly = Finish(f.Name == "Barbun" ? 0xf0b8a0 : flat ? 0xd8c8a8 : 0xe8ecec, .82f, .3f);
            var fin = Finish(Mix(f.Color, .72f), .5f);
            Oval(P(0, 0, 0), P(n * .80f, h, t), back);
            Oval(P(n * .02f, -h * .14f, 0), P(n * .74f, h * .74f, t * 1.03f), belly);
            Oval(P(n * .27f, -h * .02f, 0), P(n * .32f, h * .66f, t * .92f), back);
            // Kuyruk: iki çatal; hızlı balıklarda ince ve açık.
            Oval(P(-n * .41f, 0, 0), P(n * .16f, h * .26f, t * .5f), back);
            foreach (int s in new[] { -1, 1 })
            {
                var tail = Soft(p, P(-n * .47f, s * h * (tuna ? .30f : .20f), 0), P(n * .19f, n * (tuna ? .045f : .07f), n * .016f), n * .007f, fin, "Kuyruk");
                tail.localEulerAngles = P(0, 0, -s * (tuna ? 58 : 38));
            }
            // Yüzgeçler, solungaç, göz ve ağız.
            for (int i = 0; i < (tall || flat ? 7 : 4); i++)
            {
                float x = n * (.16f - i * .075f), y = h / 2 * Mathf.Sqrt(Mathf.Max(0, 1 - x * x / (n * n * .16f)));
                Soft(p, P(x, y, 0), P(n * .05f, n * (tall ? .10f : .085f), n * .012f), n * .005f, fin, "Sırt yüzgeci").localEulerAngles = P(0, 0, 24);
                if (flat) Soft(p, P(x, -y, 0), P(n * .05f, n * .08f, n * .012f), n * .005f, fin).localEulerAngles = P(0, 0, -24);
            }
            Soft(p, P(-n * .10f, -h * .48f, 0), P(n * .10f, n * .07f, n * .012f), n * .005f, fin, "Alt yüzgeç").localEulerAngles = P(0, 0, -30);
            foreach (int s in new[] { -1, 1 })
            {
                Soft(p, P(n * .12f, -h * .10f, s * t * .52f), P(n * .14f, n * .055f, n * .010f), n * .004f, fin, "Yan yüzgeç").localEulerAngles = P(0, s * 18, -22);
                Oval(P(n * .295f, h * .10f, s * t * .36f), Vector3.one * n * .060f, Finish(0xf6f4e8, .8f));
                Oval(P(n * .302f, h * .10f, s * (t * .36f + n * .018f)), Vector3.one * n * .034f, Finish(0x0c0e12, .9f));
                if (f.Name is "İstavrit" or "Lüfer" or "Levrek" or "Çinekop") Soft(p, P(-n * .05f, h * .04f, s * t * .505f), P(n * .54f, n * .010f, n * .006f), n * .003f, fin, "Yan çizgi");
                if (f.Name == "Karagöz") Soft(p, P(-n * .30f, 0, s * t * .30f), P(n * .06f, h * .46f, n * .02f), n * .008f, Finish(0x17191c, .5f), "Benek");
                if (f.Name == "Palamut") for (int i = 0; i < 4; i++) Soft(p, P(n * (.02f - i * .09f), h * .24f, s * t * .44f), P(n * .11f, n * .010f, n * .008f), n * .003f, Finish(0x14283c, .5f), "Çizgi").localEulerAngles = P(0, 0, 14);
                if (f.Name == "Çipura") Oval(P(n * .345f, h * .22f, s * t * .16f), P(n * .06f, n * .022f, n * .03f), Finish(0xe8b83a, .8f, .4f));
            }
            Soft(p, P(n * .392f, -h * .10f, 0), P(n * .05f, n * .012f, t * .44f), n * .004f, Finish(0x3a2a28, .4f), "Ağız").localEulerAngles = P(0, 0, -16);

            Transform Oval(Vector3 at, Vector3 size, Material m)
            {
                var b = Ball(p, at, size, 0xffffff);
                b.GetComponent<Renderer>().sharedMaterial = m;
                if (b.TryGetComponent<Collider>(out var c)) Object.Destroy(c);
                return b;
            }
        }

        static int Mix(int rgb, float k) => (int)((rgb >> 16 & 255) * k) << 16 | (int)((rgb >> 8 & 255) * k) << 8 | (int)((rgb & 255) * k);

        static void Junk(Transform p, bool boot)
        {
            var hide = Finish(0x5a4632, .35f);
            var sole = Finish(0x2a241e, .2f);
            var rust = Finish(0x9a5a3a, .3f, .2f);
            if (boot)
            {
                Soft(p, P(-.04f, .03f, 0), P(.12f, .24f, .10f), .035f, hide, "Konç");
                Soft(p, P(.03f, -.075f, 0), P(.26f, .09f, .10f), .035f, hide, "Burun");
                Soft(p, P(.03f, -.128f, 0), P(.27f, .026f, .108f), .010f, sole, "Taban");
                Soft(p, P(-.04f, .155f, 0), P(.13f, .022f, .108f), .009f, sole, "Ağız");
                for (int i = 0; i < 4; i++) Soft(p, P(.026f + i * .004f, .10f - i * .045f, 0), P(.012f, .010f, .07f), .004f, Finish(0xc8b890, .3f), "Bağ");
                Put(p, "Yosun", Tube(new[] { P(-.08f, .15f, .05f), P(-.10f, .02f, .06f), P(-.07f, -.10f, .06f) }, .008f, 6), Finish(0x3a6a3a, .3f));
                return;
            }
            Disc(p, default, .11f, .15f, 0x9a5a3a).GetComponent<Renderer>().sharedMaterial = rust;
            foreach (float y in new[] { -.074f, .074f }) Disc(p, P(0, y, 0), .116f, .010f, 0x8a8e92);
            var lid = Disc(p, P(.055f, .115f, 0), .10f, .004f, 0xa8acb0);
            lid.localEulerAngles = P(0, 0, 66);
            Put(p, "Yosun", Tube(new[] { P(-.05f, .06f, .04f), P(-.07f, -.04f, .03f), P(-.05f, -.12f, .05f) }, .007f, 6), Finish(0x3a6a3a, .3f));
        }
    }
}
