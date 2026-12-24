using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Evdeki kedi ya da köpek: dolaşır, oturur, uyur; köpek oyuncuyu izler ve kapıda karşılar. E ile sevilir.
    internal sealed class HomePet : MonoBehaviour
    {
        enum Mood { Stand, Walk, Sit, Sleep, Jump }

        // Odalar arasında eşyalara çarpmadan geçilen noktalar (evin uzayı) ve aralarındaki yollar.
        internal static readonly Vector2[] Nodes =
        {
            new(-.35f, -.70f), new(-.35f, -2.2f), new(-.45f, -3.9f), new(-1.95f, -.35f), new(-1.95f, .9f), new(-4.6f, .9f), new(1.2f, .9f), new(4.05f, .9f),
            new(4.05f, -.55f), new(.50f, -1.2f), new(1.95f, -1.2f), new(3.2f, -1.35f), new(-3.4f, -.60f), new(-3.75f, -1.75f)
        };
        internal static readonly (int a, int b)[] Ways =
            { (0, 1), (1, 2), (0, 3), (3, 4), (4, 5), (4, 6), (6, 7), (7, 8), (8, 11), (8, 10), (10, 11), (9, 10), (0, 9), (1, 9), (3, 12), (12, 13) };

        CareerHome home;
        Creature body;
        bool dog, met;
        Mood mood = Mood.Stand;
        readonly Vector3[] pose = new Vector3[20], shown = new Vector3[20];
        float drop, shownDrop, until, phase, speed, happy, blinkAt, turn;
        readonly Queue<Vector2> path = new();
        int node;
        bool onSofa;
        Vector3 jumpFrom, jumpTo;
        float jump;
        AudioSource voice, hum;
        System.Random rand;
        float Next(float a, float b) => a + (float)rand.NextDouble() * (b - a);

        internal static HomePet Build(Transform root, CareerHome home, bool dog)
        {
            var t = Shapes.Root(root, dog ? "Evin köpeği" : "Evin kedisi");
            var pet = t.gameObject.AddComponent<HomePet>();
            pet.home = home;
            pet.dog = dog;
            pet.rand = new System.Random(dog ? 12 : 31);
            pet.body = new Creature(t, dog);
            pet.voice = HouseSounds.Source(t);
            pet.hum = HouseSounds.Source(t);
            pet.hum.maxDistance = 4;
            var hit = t.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = dog ? new(0, .40f, .05f) : new(0, .19f, 0);
            hit.size = dog ? new(.42f, .78f, 1.0f) : new(.30f, .40f, .56f);
            var act = t.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => dog ? "Köpeği sev" : pet.mood == Mood.Sleep ? "Uyuyan kediyi okşa" : "Kediyi sev";
            act.Available = () => pet.mood != Mood.Jump;
            act.Use = pet.Stroke;
            pet.node = dog ? 5 : 1;
            t.localPosition = new(Nodes[pet.node].x, 0, Nodes[pet.node].y);
            pet.Settle(Mood.Sit, 5);
            pet.Snap();
            return pet;
        }

        Vector3 Player => transform.parent.InverseTransformPoint(HouseMode.Walker.transform.position);
        static bool AtHome(Vector3 p) => Mathf.Abs(p.x) < 6.1f && Mathf.Abs(p.z) < 4.6f && p.y is > -.6f and < 2.4f;

        internal void Stroke()
        {
            happy = 4.2f;
            if (dog) Speak(Voice.Bark, .16f, 1.12f);
            else
            {
                hum.clip = PetSounds.Clip(Voice.Purr);
                hum.loop = false;
                hum.volume = .5f * Bootstrap.Current.settings.sfxVolume;
                hum.Play();
                if (mood != Mood.Sleep) Speak(Voice.Meow, .16f, 1.05f);
            }
            if (mood == Mood.Walk) { path.Clear(); Settle(Mood.Sit, 5); }
            home.Stroked(dog);
        }

        void Speak(Voice what, float gain, float pitch = 1)
        {
            voice.pitch = pitch;
            voice.PlayOneShot(PetSounds.Clip(what), gain * Bootstrap.Current.settings.sfxVolume);
        }

        void Settle(Mood next, float seconds) { mood = next; until = Time.time + seconds; }

        void Go(int to)
        {
            // Düğümler arasında en kısa adımlı yol.
            var from = new int[Nodes.Length];
            for (int i = 0; i < from.Length; i++) from[i] = -1;
            from[node] = node;
            var open = new Queue<int>();
            open.Enqueue(node);
            while (open.Count > 0 && from[to] < 0)
            {
                int n = open.Dequeue();
                foreach (var (a, b) in Ways)
                {
                    int m = a == n ? b : b == n ? a : -1;
                    if (m >= 0 && from[m] < 0 && home.Decor.Open(Nodes[a], Nodes[b])) { from[m] = n; open.Enqueue(m); }
                }
            }
            if (from[to] < 0) return; // yol kapalı: eşya konmuş
            path.Clear();
            var steps = new List<Vector2>();
            for (int n = to; n != node; n = from[n]) steps.Add(Nodes[n]);
            steps.Reverse();
            foreach (var s in steps) path.Enqueue(s);
            node = to;
            if (path.Count > 0) mood = Mood.Walk;
        }

        /// <summary>Ev yeniden düzenlendi: kanepedeki kedi kanepeyle gider, eşyanın altında kalan boş yere geçer.</summary>
        internal void Rearranged()
        {
            path.Clear();
            if (mood == Mood.Walk || mood == Mood.Jump) Settle(Mood.Stand, 2);
            if (onSofa) { transform.localPosition = home.Decor.Carry(HomePieces.Sofa, new Vector3(-1.60f, home.SofaTop, -2.2f)); return; }
            var p = transform.localPosition;
            int best = -1;
            for (int i = 0; i < Nodes.Length; i++)
                if (home.Decor.Open(Nodes[i], Nodes[i]) && (best < 0 || Far(i) < Far(best))) best = i;
            float Far(int i) => (Nodes[i] - new Vector2(p.x, p.z)).sqrMagnitude;
            if (best < 0) return;
            node = best;
            transform.localPosition = new Vector3(Nodes[best].x, 0, Nodes[best].y);
        }

        static int Nearest(Vector3 p)
        {
            int best = 0;
            for (int i = 1; i < Nodes.Length; i++)
                if ((Nodes[i] - new Vector2(p.x, p.z)).sqrMagnitude < (Nodes[best] - new Vector2(p.x, p.z)).sqrMagnitude) best = i;
            return best;
        }

        void Update()
        {
            if (HouseHud.Frozen) return;
            var me = Player;
            bool here = AtHome(me);
            float far = Vector3.Distance(me, transform.localPosition);
            happy = Mathf.Max(0, happy - Time.deltaTime);
            if (!here) met = false;
            else if (!met && far < 6)
            {
                // Eve dönen oyuncuyu karşılar.
                met = true;
                if (dog) { Speak(Voice.Bark, .30f); Invoke(nameof(SecondBark), .42f); happy = 5; if (mood == Mood.Sleep) Settle(Mood.Stand, .5f); }
                else if (mood != Mood.Sleep) Speak(Voice.Meow, .24f);
            }
            switch (mood)
            {
                case Mood.Walk: Walk(far); break;
                case Mood.Jump: Leap(); break;
                default: if (Time.time > until || dog && here && far > 2.6f) Decide(me, here, far); break;
            }
            Pose(me, here && far < 3.2f);
        }

        void SecondBark() => Speak(Voice.Bark, .26f, 1.06f);

        void Decide(Vector3 me, bool here, float far)
        {
            if (dog)
            {
                if (here && far > 2.2f)
                {
                    int to = Nearest(me);
                    if (to != node) { Go(to); return; }
                }
                Settle(here && far < 3 ? Mood.Sit : Mood.Sleep, Next(6, 12));
                if (!here && node != 5) Go(5); // kapıda bekler
                return;
            }
            if (onSofa) { Jump(false); return; }
            int couch = Couch();
            if (mood == Mood.Sit && node == couch && rand.NextDouble() < .6) { Jump(true); return; }
            if (mood == Mood.Sit || mood == Mood.Sleep) Go(rand.NextDouble() < .45 && couch >= 0 ? couch : rand.Next(Nodes.Length));
            if (mood != Mood.Walk) Settle(Mood.Sit, Next(7, 14));
        }

        // Kediye kanepeye sıçranacak en yakın durak; kanepe uzağa taşındıysa -1.
        int Couch()
        {
            if (!home.Decor.Moved(HomePieces.Sofa)) return 0;
            var sofa = home.Decor.Anchor(HomePieces.Sofa);
            int best = -1;
            float near = 2.3f;
            for (int i = 0; i < Nodes.Length; i++)
            {
                var p = sofa.InverseTransformPoint(sofa.parent.TransformPoint(new(Nodes[i].x, 0, Nodes[i].y)));
                if (p.z < 0 && Mathf.Abs(p.x) < 1.2f || p.magnitude >= near) continue; // sırtlığın arkasından sıçramaz
                near = p.magnitude;
                best = i;
            }
            return best;
        }

        // Kedi kanepenin yanından ortasına sıçrar ve orada uyur.
        void Jump(bool up)
        {
            var seat = home.Decor.Carry(HomePieces.Sofa, new Vector3(-1.60f, home.SofaTop, -2.2f));
            jumpFrom = transform.localPosition;
            jumpTo = up ? seat : new Vector3(Nodes[node].x, 0, Nodes[node].y);
            onSofa = up;
            jump = 0;
            mood = Mood.Jump;
        }

        void Leap()
        {
            jump = Mathf.Min(1, jump + Time.deltaTime / .62f);
            var at = Vector3.Lerp(jumpFrom, jumpTo, jump);
            at.y += Mathf.Sin(jump * Mathf.PI) * .42f + (onSofa ? 0 : .12f * Mathf.Sin(jump * Mathf.PI));
            transform.localPosition = at;
            Face(jumpTo - jumpFrom, 14);
            if (jump < 1) return;
            Settle(onSofa ? Mood.Sleep : Mood.Sit, onSofa ? Next(45, 90) : Next(4, 8));
            if (onSofa) turn = home.Decor.Anchor(HomePieces.Sofa).localEulerAngles.y; // televizyona doğru kıvrılır
        }

        void Face(Vector3 dir, float rate)
        {
            dir.y = 0;
            if (dir.sqrMagnitude < 1e-5f) return;
            float yaw = Quaternion.LookRotation(dir).eulerAngles.y;
            transform.localRotation = Quaternion.Euler(0, Mathf.LerpAngle(transform.localEulerAngles.y, yaw, 1 - Mathf.Exp(-rate * Time.deltaTime)), 0);
        }

        void Walk(float far)
        {
            var at = new Vector2(transform.localPosition.x, transform.localPosition.z);
            var to = path.Peek() - at;
            float top = dog ? far > 3.5f ? 2.3f : 1.25f : .72f;
            speed = Mathf.MoveTowards(speed, top, Time.deltaTime * 3);
            float step = speed * Time.deltaTime;
            Face(new(to.x, 0, to.y), 7);
            phase += step * (dog ? 7.2f : 15.5f);
            if (to.magnitude <= step + .06f)
            {
                path.Dequeue();
                if (path.Count > 0) return;
                speed = 0;
                Settle(Mood.Sit, dog ? Next(5, 10) : Next(6, 13));
                return;
            }
            at += to.normalized * step;
            // Oyuncunun ayağının dibine girmez.
            if (dog && far < 1.0f) { path.Clear(); node = Nearest(transform.localPosition); speed = 0; Settle(Mood.Sit, 6); return; }
            transform.localPosition = new(at.x, 0, at.y);
        }

        // ---------- Duruşlar ----------

        void Pose(Vector3 me, bool look)
        {
            for (int i = 0; i < 20; i++) pose[i] = Vector3.zero;
            float t = Time.time, breath = Mathf.Sin(t * (mood == Mood.Sleep ? 1.5f : 2.4f));
            drop = 0;
            void Legs(float frontUp, float frontLow, float frontPaw, float thigh, float shank, float foot, float splay = 0)
            {
                for (int s = 0; s < 2; s++)
                {
                    int f = Creature.Front + s * 3, h = Creature.Hind + s * 3, k = s == 0 ? -1 : 1;
                    pose[f] = new(frontUp, 0, 0); pose[f + 1] = new(frontLow, 0, 0); pose[f + 2] = new(frontPaw, 0, 0);
                    pose[h] = new(thigh, k * splay, 0); pose[h + 1] = new(shank, 0, 0); pose[h + 2] = new(foot, 0, 0);
                }
            }
            float scale = dog ? 2.15f : 1;
            switch (mood)
            {
                case Mood.Walk:
                    for (int s = 0; s < 2; s++)
                    {
                        // Çapraz ayaklar birlikte; öne giden ayak bükülür.
                        float a = phase + s * Mathf.PI, b = phase + (1 - s) * Mathf.PI + .5f;
                        int f = Creature.Front + s * 3, h = Creature.Hind + s * 3;
                        float liftF = Mathf.Max(0, Mathf.Cos(a)), liftH = Mathf.Max(0, Mathf.Cos(b));
                        pose[f] = new(-22 * Mathf.Sin(a) - 8 * liftF, 0, 0);
                        pose[f + 1] = new(6 + 42 * liftF, 0, 0);
                        pose[f + 2] = new(-6 + 26 * liftF, 0, 0);
                        pose[h] = new(-20 * Mathf.Sin(b) - 14 * liftH, 0, 0);
                        pose[h + 1] = new(30 * liftH, 0, 0);
                        pose[h + 2] = new(-18 * liftH, 0, 0);
                    }
                    drop = -.004f * scale + .005f * scale * Mathf.Sin(phase * 2);
                    pose[Creature.Spine] = new(0, 3 * Mathf.Sin(phase), 0);
                    pose[Creature.Chest] = new(0, -4 * Mathf.Sin(phase), 0);
                    break;
                case Mood.Sit:
                    drop = -.122f * scale * (dog ? 1.03f : 1);
                    pose[Creature.Hips] = new(-37, 0, 0);
                    pose[Creature.Spine] = new(-9, 0, 0);
                    pose[Creature.Chest] = new(3, 0, 0);
                    pose[Creature.Neck] = new(8, 0, 0);
                    pose[Creature.Head] = new(32, 0, 0);
                    Legs(43, 2, -2, -38, 68, -32, 14);
                    break;
                case Mood.Sleep:
                    drop = -.142f * scale * (dog ? 1.02f : 1);
                    // Kedi kıvrılır, köpek başını patilerine koyar.
                    pose[Creature.Spine] = new(0, dog ? 6 : 26, 0);
                    pose[Creature.Chest] = new(2, dog ? 6 : 30, 0);
                    pose[Creature.Neck] = new(dog ? 26 : 30, dog ? 4 : 32, 0);
                    pose[Creature.Head] = new(dog ? -14 : 2, dog ? 0 : 22, dog ? 0 : 14);
                    Legs(-72, -8, -4, -62, 128, -62, 10);
                    pose[Creature.Tail] = new(dog ? 40 : 24, dog ? 20 : -62, 0);
                    pose[Creature.Tail + 1] = new(dog ? 20 : 10, dog ? 10 : -44, 0);
                    pose[Creature.Tail + 2] = new(dog ? 10 : 22, -40, 0);
                    break;
                case Mood.Jump:
                    float air = Mathf.Sin(jump * Mathf.PI);
                    Legs(-38 * air, 20 * air, 0, 34 * air, -10 * air, 14 * air);
                    pose[Creature.Hips] = new(Mathf.Lerp(-26, 24, jump) * air, 0, 0);
                    break;
            }
            pose[Creature.Spine].x += breath * .7f;
            float wag = dog ? happy > 0 ? 34 * Mathf.Sin(t * 17) : mood == Mood.Sleep ? 0 : 9 * Mathf.Sin(t * 5) : mood == Mood.Sleep ? 3 * Mathf.Sin(t * .8f) : 15 * Mathf.Sin(t * 1.3f);
            if (dog || mood != Mood.Sit) { pose[Creature.Tail].y += wag; pose[Creature.Tail + 1].y += wag * .6f; pose[Creature.Tail + 2].y += wag * .5f; }
            else { pose[Creature.Tail] = new(34, 30, 0); pose[Creature.Tail + 1] = new(-6, 42, 0); pose[Creature.Tail + 2] = new(-12, 40 + 14 * Mathf.Sin(t * 1.6f), 0); } // patilerine dolar
            // Yakındaki oyuncuya bakar.
            if (look && (mood is Mood.Sit or Mood.Stand || happy > 0 && mood == Mood.Sleep))
            {
                var eye = me + Vector3.up * 1.55f - transform.localPosition - Vector3.up * (dog ? .7f : .3f);
                var local = Quaternion.Inverse(transform.localRotation) * eye;
                float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -72, 72), pitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -42, 15);
                pose[Creature.Neck] += new Vector3(pitch * .4f, yaw * .45f, 0);
                pose[Creature.Head] += new Vector3(pitch * .5f, yaw * .5f, happy > 0 ? 9 * Mathf.Sin(t * 1.9f) : 0);
            }
            if (onSofa && mood == Mood.Sleep) transform.localRotation = Quaternion.Euler(0, Mathf.LerpAngle(transform.localEulerAngles.y, turn, Time.deltaTime * 3), 0);
            Settle(Time.deltaTime);
            bool shut = mood == Mood.Sleep && happy <= 0 || happy > 0 && !dog;
            if (!shut)
            {
                if (t > blinkAt + .13f) blinkAt = t + Next(2, 6);
                shut = t > blinkAt;
            }
            body.Blink(shut);
        }

        void Snap() { Pose(Vector3.one * 50, false); Settle(9); }

        void Settle(float dt)
        {
            float k = 1 - Mathf.Exp(-dt * (mood == Mood.Walk ? 22 : 7));
            shownDrop = Mathf.Lerp(shownDrop, drop, k);
            body.Bones[Creature.Hips].localPosition = body.RestHips + Vector3.up * shownDrop;
            for (int i = 0; i < 20; i++)
            {
                shown[i] = Vector3.Lerp(shown[i], pose[i], k);
                body.Bones[i].localRotation = Quaternion.Euler(shown[i]);
            }
        }

        // Denemeler için: verilen duruşta sabitler.
        internal void Show(string what, Vector3 at, float yaw)
        {
            path.Clear();
            node = Nearest(at);
            transform.localPosition = at;
            transform.localRotation = Quaternion.Euler(0, yaw, 0);
            turn = yaw;
            onSofa = what == "uyku" && !dog;
            mood = what switch { "uyku" => Mood.Sleep, "otur" => Mood.Sit, _ => Mood.Stand };
            until = Time.time + 60;
        }

        internal bool Walking => mood == Mood.Walk;
        internal void Send(int to)
        {
            // Kanepedeki hayvan önce yere iner; yoksa kanepenin içinden yürür.
            if (onSofa) { onSofa = false; transform.localPosition = new Vector3(Nodes[node].x, 0, Nodes[node].y); }
            Go(to);
        }
        internal int Node => node;
    }

    internal enum Voice { Purr, Meow, Bark }

    // Hayvan sesleri: mırıltı boğazdan gelen vuruşlar, miyav ve hav ise gırtlak tonunun ağız biçimiyle süzülmüşüdür.
    internal static class PetSounds
    {
        const int Rate = 22050;
        static readonly AudioClip[] clips = new AudioClip[3];

        internal static AudioClip Clip(Voice voice)
        {
            int k = (int)voice;
            if (clips[k]) return clips[k];
            var data = voice switch { Voice.Purr => Purr(), Voice.Meow => Meow(), _ => Bark() };
            float peak = .001f;
            foreach (float s in data) peak = Mathf.Max(peak, Mathf.Abs(s));
            for (int i = 0; i < data.Length; i++) data[i] = data[i] / peak * .85f;
            clips[k] = AudioClip.Create(voice.ToString(), data.Length, 1, Rate, false);
            clips[k].SetData(data, 0);
            return clips[k];
        }

        // İki kutuplu rezonatör: sesin bir biçimlenimi.
        struct Formant
        {
            float a, b;
            internal float Step(float x, float hz, float width)
            {
                float r = Mathf.Exp(-Mathf.PI * width / Rate), c = 2 * r * Mathf.Cos(2 * Mathf.PI * hz / Rate);
                float y = (1 - r) * x + c * a - r * r * b;
                b = a;
                a = y;
                return y;
            }
        }

        static float[] Purr()
        {
            var data = new float[(int)(4.2f * Rate)];
            var r = new System.Random(3);
            var low = new Formant();
            var mid = new Formant();
            float phase = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate, breath = Mathf.Repeat(t / 1.05f, 1), draw = breath < .48f ? 1 : .78f;
                phase = (phase + (breath < .48f ? 25.5f : 23f) / Rate) % 1;
                float puff = Mathf.Exp(-phase * 9) * ((float)r.NextDouble() * 1.4f - .4f);
                float s = low.Step(puff, 130, 90) + .45f * mid.Step(puff, 330, 160);
                data[i] = s * draw * Mathf.Clamp01(Mathf.Sin(Mathf.PI * Mathf.Repeat(breath * 2.08f, 1)) * 2.2f + .25f) * Mathf.Clamp01(t * 4) * Mathf.Clamp01((4.2f - t) * 3);
            }
            return data;
        }

        static float[] Meow()
        {
            const float Len = .62f;
            var data = new float[(int)(Len * Rate)];
            var r = new System.Random(8);
            Formant one = new(), two = new(), three = new();
            float phase = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate, u = t / Len;
                float hz = Mathf.Lerp(560, 690, Mathf.SmoothStep(0, 1, u * 3)) - 230 * Mathf.SmoothStep(0, 1, (u - .42f) / .58f) + 7 * Mathf.Sin(t * 45);
                phase = (phase + hz / Rate) % 1;
                float glottis = (1 - 2 * phase) * .8f + ((float)r.NextDouble() * 2 - 1) * .06f;
                // Ağız "i"den "a"ya açılır, "u" ile kapanır.
                float open = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.08f));
                float s = one.Step(glottis, Mathf.Lerp(420, 1050, open), 120) + .7f * two.Step(glottis, Mathf.Lerp(2300, 1650, Mathf.Clamp01(u * 2)) - 500 * Mathf.Clamp01((u - .6f) * 2.5f), 200) + .22f * three.Step(glottis, 3400, 380);
                data[i] = s * Mathf.Clamp01(t * 16) * Mathf.Pow(Mathf.Clamp01((1 - u) * 2.2f), 1.3f);
            }
            return data;
        }

        static float[] Bark()
        {
            const float Len = .24f;
            var data = new float[(int)(Len * Rate)];
            var r = new System.Random(6);
            Formant one = new(), two = new();
            float phase = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate, u = t / Len;
                float hz = 190 + 210 * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.25f)) + ((float)r.NextDouble() - .5f) * 60;
                phase = (phase + hz / Rate) % 1;
                float rough = (1 - 2 * phase) * (.75f + .25f * Mathf.Sin(t * 2 * Mathf.PI * 85)) + ((float)r.NextDouble() * 2 - 1) * .38f;
                float s = one.Step(rough, Mathf.Lerp(450, 780, Mathf.Sin(Mathf.PI * u)), 190) + .55f * two.Step(rough, 1450, 320);
                data[i] = s * Mathf.Clamp01(t * 120) * Mathf.Exp(-u * 3.1f) * Mathf.Clamp01((1 - u) * 6);
            }
            return data;
        }
    }
}
