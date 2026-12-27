using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Yaya devriye: kalabalığın içinde kaldırımda dolaşan ya da devriye arabasından inen memur. Çantasında mal taşıyanı süzer, şüphesi dolunca durdurur; kaçanın geçtiği izden
    // koşar, gözden kaybedince son gördüğü yerde arar. Kurallar CareerState.Contraband.cs'tedir.
    internal sealed partial class CityCrowd
    {
        internal enum Beat { Walk, Call, Chase, Look, Talk, Back }

        internal const string Officer = "Memur Tekin";
        const float CallFor = 7, LookFor = 7, RunFor = 50, Fresh = 14, Fast = 4.55f, Tired = 3.9f, Gap = 48;

        One cop;
        internal Beat Duty { get; private set; }
        /// <summary>Memurun şüphesi, 0–1.</summary>
        internal float Doubt { get; private set; }
        internal bool Sees { get; private set; }
        internal bool Chased => cop != null && Duty is Beat.Call or Beat.Chase or Beat.Look;
        internal Vector3? OfficerAt => cop?.F.Frame.position;
        /// <summary>Sınama: memur gelmesin (false) ya da hemen gelsin (true).</summary>
        internal bool? Send;

        static readonly RaycastHit[] blocks = new RaycastHit[16];
        readonly Queue<Vector3> trail = new();
        readonly List<Vector3> back = new();
        AudioSource whistle;
        Vector3 lastFoot, lastMark;
        float copNext = 30, hail, since, react, lost, calm, glance, pace, told;
        int packs;

        bool CopDue(float hour)
        {
            if (cop != null || Send == false) return false;
            if (Send == true) return true;
            if (Time.time < copNext || CareerMode.AtTable) return false;
            // Çantası boş olanın yolunda memur seyrek görünür.
            if (S.CarryCount == 0 && dice.Next(3) > 0) { copNext = Time.time + 30; return false; }
            return true;
        }

        void CopGone()
        {
            cop = null;
            Doubt = 0;
            Duty = Beat.Walk;
            copNext = Time.time + (S.Police.heat >= 1.5f ? 18 : 35) + (float)dice.NextDouble() * 45;
            Meter(null, 0);
        }

        internal static void Meter(string text, float k)
        {
            // Peşinde kimse yokken de aranma sürer: kademe sönene kadar yazı durur.
            if (text == null && S.Wanted > 0) (text, k) = ("Aranıyorsun  ·  gözden uzak dur", S.WantedLeft);
            if (Bootstrap.Current && Bootstrap.Current.UI != null) Bootstrap.Current.UI.Heat(text, k);
        }

        // Memurun gözünden oyuncunun gözüne engelsiz bakış.
        static bool Sight(One o, Vector3 eye) => Sight(o.F.Frame.position + Vector3.up * 1.6f, eye);
        internal static bool Sight(Vector3 head, Vector3 eye)
        {
            var d = eye - head;
            float far = d.magnitude;
            if (far > 30) return false;
            if (far < .6f) return true;
            d /= far;
            int n = Physics.RaycastNonAlloc(head + d * .3f, d, blocks, far - .9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                // Direğin, ağacın ya da ayakta duran birinin arkasına saklanılmaz.
                var size = blocks[i].collider.bounds.size;
                if (blocks[i].collider.transform != HouseMode.Walker.transform && Mathf.Max(size.x, size.z) > 1.1f) return false;
            }
            return true;
        }

        bool Patrol(One o, Vector3 me, Transform eye)
        {
            o.Hello.Off = Duty != Beat.Walk || Doubt > .02f;
            var frame = o.F.Frame;
            var p = frame.localPosition;
            float dt = Time.deltaTime;
            var foot = transform.InverseTransformPoint(HouseMode.Walker.transform.position);
            bool riding = CityRides.Riding != null;
            pace = Mathf.Lerp(pace, new Vector2(foot.x - lastFoot.x, foot.z - lastFoot.z).magnitude / Mathf.Max(dt, .001f), 1 - Mathf.Exp(-8 * dt));
            lastFoot = foot;
            var to = foot - p;
            float far = new Vector2(to.x, to.z).magnitude;
            if (Time.time > glance)
            {
                glance = Time.time + .12f;
                var ahead = frame.localRotation * Vector3.forward;
                bool front = far < 2.5f || Duty == Beat.Chase || ahead.x * to.x + ahead.z * to.z > far * .2f;
                Sees = !CityBins.Inside && front && Mathf.Abs(to.y) < 7 && Sight(o, eye.position);
            }
            // Gözünün önünde mal el değiştirirse durdurmaya kalkmaz, doğrudan koşar.
            int now = S.CarryCount;
            if (Duty == Beat.Walk && now < packs && Sees && far < Fresh && Time.time > calm && !riding)
            {
                S.Commit(Crime.Sale);
                Halted();
                Run("Ne alıp veriyorsunuz orada? Kıpırdama!");
            }
            packs = now;
            // Uzağa ışınlanan (taksi, eve dönüş, koğuş) kurtulmuştur.
            if (Duty is Beat.Call or Beat.Chase or Beat.Look && (far > 90 || CareerMode.AtTable)) { Lost(); return false; }

            switch (Duty)
            {
                case Beat.Walk:
                    float rate = Sees && Time.time > calm && !CareerMode.AtTable ? S.Suspicion(far, pace > 3.3f || riding) : 0;
                    Doubt = Mathf.Clamp01(Doubt + (rate > 0 ? rate : -.14f) * dt);
                    o.Halt = Doubt > .3f;
                    Meter(Doubt > .02f ? "Polis seni süzüyor" : null, Doubt);
                    if (Doubt >= 1) { hail = far; Hail(foot, riding); return true; }
                    return Step(o, me, eye);

                case Beat.Call:
                    Follow(o, foot, dt, 2.4f, far > 1.7f);
                    Meter("Memur yanına geliyor  ·  dur ya da kaç", 1);
                    if (far < 1.9f && Sees) { Catch(); break; }
                    if (riding) { Radio(); break; }
                    if (Time.time > react && (pace > 3.3f || far > hail + 2.5f) || Time.time > since + CallFor + hail * .5f) { S.Commit(Crime.Flee); Run(); }
                    break;

                case Beat.Chase:
                    if (Time.time < react) { Turn(o, to, dt); o.F.Tick(dt, 0); break; }
                    lost = Sees ? 0 : lost + dt;
                    // Gözden kaybettikten sonra bir an daha nereye saptığını kestirir.
                    Follow(o, foot, dt, Time.time - since < 18 ? Fast : Tired, lost < 1.1f || CityBins.Watched);
                    Meter(Sees ? "Polis peşinde  ·  köşeyi dön, saklan" : "Gözden kayboldun  ·  uzaklaş", Sees ? 1 : Mathf.Clamp01(1 - lost / 5));
                    if (far < 1.35f && (Sees || CityBins.Watched)) { if (CityBins.Inside) CityBins.Out(); Catch(); break; }
                    if (riding) { Radio(); break; }
                    if (far > Gap || Time.time > since + RunFor) { Lost(); break; }
                    if (!Sees && trail.Count == 0) { Duty = Beat.Look; since = Time.time; Say("Nereye kayboldu bu?"); }
                    break;

                case Beat.Look:
                    float t = Time.time - since;
                    frame.localRotation *= Quaternion.Euler(0, 95 * Mathf.Cos(t * 1.5f) * dt, 0);
                    o.F.Look = null;
                    o.F.Tick(dt, 0);
                    Meter("Polis seni arıyor", 1 - t / LookFor);
                    if (Sees && far < Fresh) { Duty = Beat.Chase; since = Time.time - 10; react = Time.time + .4f; lost = 0; Mark(foot); Say("İşte orada!"); break; }
                    if (t > LookFor) Lost();
                    break;

                case Beat.Talk:
                    Turn(o, to, dt);
                    o.F.Look = eye.position;
                    o.F.Talking = Time.time < told;
                    o.F.Tick(dt, 0);
                    Meter(null, 0);
                    break;

                case Beat.Back:
                    if (back.Count > 0)
                    {
                        var goal = back[back.Count - 1];
                        Go(o, goal, dt, 1.35f);
                        if ((goal - frame.localPosition).sqrMagnitude < .2f) back.RemoveAt(back.Count - 1);
                    }
                    else o.F.Tick(dt, 0);
                    o.F.Look = null;
                    if (far > 16 && !Seen(frame.position + Vector3.up, eye) || far > 60) return false;
                    break;
            }
            return true;
        }

        void Say(string line) => Bootstrap.Current.UI.Toast($"{Officer}: “{Lang(line)}”");
        static string Lang(string s) => Okey.Core.Lang.T(s);

        void Whistle(One o)
        {
            // Kaynak kendi nesnesinde durur: yeri değişince yayalar yerinden oynamasın.
            if (!whistle) whistle = HouseSounds.Source(HouseRoom.Group(transform, "Düdük", Vector3.zero));
            whistle.transform.position = o.F.Frame.position;
            whistle.spatialBlend = .4f;
            whistle.PlayOneShot(CitySounds.Whistle, .7f * KiraathanePeople.Volume);
        }

        void Mark(Vector3 foot)
        {
            trail.Clear();
            trail.Enqueue(foot);
            lastMark = foot;
        }

        // Durdurur; araçtakini telsizle motorlu polise bildirir.
        void Hail(Vector3 foot, bool riding)
        {
            Halted();
            if (riding) { Radio(); return; }
            Duty = Beat.Call;
            since = Time.time;
            react = Time.time + 1.2f;
            Mark(foot);
            Whistle(cop);
            Say("Hop hemşerim! Dur bakalım, şu çantaya bir bakayım.");
        }

        // Yürüyüşünü bırakır; işi bitince döneceği yer burasıdır.
        void Halted()
        {
            Doubt = 0;
            cop.Halt = false;
            back.Clear();
            back.Add(cop.F.Frame.localPosition);
            Mark(transform.InverseTransformPoint(HouseMode.Walker.transform.position));
        }

        void Run(string line = "Kaçıyor! Dur!")
        {
            Duty = Beat.Chase;
            since = Time.time;
            react = Time.time + .5f;
            lost = 0;
            Whistle(cop);
            Say(line);
        }

        void Radio()
        {
            Duty = Beat.Back;
            calm = Time.time + 40;
            Meter(null, 0);
            Whistle(cop);
            if (CityPolice.Current && CityPolice.Current.Now == CityPolice.Mode.Post) CityPolice.Current.Begin(StopKind.Goods);
        }

        void Catch()
        {
            Duty = Beat.Talk;
            told = Time.time + 3;
            trail.Clear();
            Meter(null, 0);
            Bootstrap.Current.UI.SearchTalk(true, () => cop?.F.Frame.position + Vector3.up * 1.55f, Verdict);
        }

        // Aramanın sonu: kaçarsa kovalamaca başlar, bırakırsa yoluna döner.
        void Verdict(bool ran)
        {
            if (cop == null) return;
            if (ran)
            {
                Mark(transform.InverseTransformPoint(HouseMode.Walker.transform.position));
                S.Commit(Crime.Flee);
                Run();
                react = Time.time + 1.4f;
                return;
            }
            Duty = Beat.Back;
            calm = Time.time + 60;
        }

        void Lost()
        {
            Duty = Beat.Back;
            calm = Time.time + (S.Wanted > 0 ? 6 : 60);
            Meter(null, 0);
            Debug.Log("OKEY devriye izi kaybetti");
        }

        /// <summary>Devriye arabasından ya da barikattan memur iner; yakında kovalayan varsa inmez. chase: durdurmadan koşar.</summary>
        internal bool Deploy(Vector3 world, bool chase)
        {
            var at = transform.InverseTransformPoint(world);
            if (cop != null)
            {
                if (Duty is Beat.Call or Beat.Talk || Duty is Beat.Chase or Beat.Look && (cop.F.Frame.position - HouseMode.Walker.transform.position).magnitude < 22) return false;
                all.Remove(cop);
                cop.F.Free();
                CopGone();
            }
            int seed = dice.Next(1000);
            var f = Dress(seed, true);
            if (f == null) return false;
            float y = Ground(new Vector2(at.x, at.z), at.y, out float g) ? g : at.y;
            f.Frame.localPosition = new Vector3(at.x, y, at.z);
            var foot = transform.InverseTransformPoint(HouseMode.Walker.transform.position);
            f.Frame.localRotation = Quaternion.LookRotation(new Vector3(foot.x - at.x, 0, foot.z - at.z) + Vector3.forward * .001f);
            var o = new One { Id = nextId++ & 255, Seed = seed, F = f, Hello = Greeting.Attach(f, seed), Dir = 1, Side = 1, Y = y, Pace = 1.2f, Cop = true };
            o.Road = Mathf.Max(0, RichCity.Nearest(at.x, at.z, out _, out _));
            StreetBuilder.SetLayer(f.Frame, StreetBuilder.Outside);
            Dare(o, true);
            all.Add(o);
            (cop, Duty, Doubt, packs, calm, glance) = (o, Beat.Walk, 0, S.CarryCount, 0, 0);
            if (!chase) { hail = (foot - at).magnitude; Hail(foot, CityRides.Riding != null); return true; }
            Halted();
            Run();
            react = Time.time + .25f;
            return true;
        }

        /// <summary>Memurun gözü şu an oyuncuda mı ve peşinde mi?</summary>
        internal bool Pressing => cop != null && Sees && Duty is Beat.Call or Beat.Chase or Beat.Look;

        // İz: oyuncunun geçtiği noktalar. Memur köşe kesmez, duvardan geçmez.
        void Follow(One o, Vector3 foot, float dt, float speed, bool fresh)
        {
            if (fresh && (foot - lastMark).sqrMagnitude > .5f) { trail.Enqueue(foot); lastMark = foot; }
            while (trail.Count > 1 && (trail.Peek() - o.F.Frame.localPosition).sqrMagnitude < .35f) back.Add(trail.Dequeue());
            if (trail.Count == 0) { o.F.Tick(dt, 0); return; }
            Go(o, trail.Peek(), dt, speed);
            if ((trail.Peek() - o.F.Frame.localPosition).sqrMagnitude < .06f) back.Add(trail.Dequeue());
        }

        void Go(One o, Vector3 goal, float dt, float speed)
        {
            var frame = o.F.Frame;
            o.Speed = Mathf.MoveTowards(o.Speed, speed, dt * 7);
            var d = goal - frame.localPosition;
            frame.localPosition = Vector3.MoveTowards(frame.localPosition, goal, o.Speed * dt);
            Turn(o, d, dt);
            o.F.Look = Sees ? HouseMode.Eye.transform.position : null;
            o.F.Tick(dt, o.Speed);
        }

        static void Turn(One o, Vector3 d, float dt)
        {
            d.y = 0;
            if (d.sqrMagnitude > .002f) o.F.Frame.localRotation = Quaternion.RotateTowards(o.F.Frame.localRotation, Quaternion.LookRotation(d), dt * 420);
        }

        /// <summary>Sınama: memur bir anlığına yerin altında kalır, oyuncuyu göremez.</summary>
        internal void Dip() { if (cop != null) (cop.F.Frame.localPosition, Sees) = (cop.F.Frame.localPosition + Vector3.down * 6, false); }

        /// <summary>Sınama: aramadan kaçılır.</summary>
        internal void Flee() { Bootstrap.Current.UI.CloseCareerPage(); Verdict(true); }

        /// <summary>Sınama: memuru verilen yere, verilen yöne diker.</summary>
        internal bool Post(Vector3 at, float yaw)
        {
            if (cop == null) return false;
            cop.F.Frame.localPosition = transform.InverseTransformPoint(HouseMode.Root.TransformPoint(at));
            cop.F.Frame.localRotation = Quaternion.Euler(0, yaw, 0);
            // Yürüyüşü de o kaldırımdan, baktığı yöne sürer.
            var here = cop.F.Frame.localPosition;
            var ahead = cop.F.Frame.localRotation * Vector3.forward;
            for (int r = 0; r < RichCity.Roads.Length; r++)
            {
                var (a, way, n) = Line(r);
                var d = new Vector2(here.x, here.z) - a;
                float along = Vector2.Dot(d, way), across = d.x * way.y - d.y * way.x;
                if (RichCity.Roads[r].Foot || along < 0 || along > n || Mathf.Abs(Mathf.Abs(across) - RichCity.Roads[r].Half - 1.45f) > .8f) continue;
                (cop.Road, cop.At, cop.Side, cop.Dir) = (r, along, across > 0 ? 1 : -1, way.x * ahead.x + way.y * ahead.z > 0 ? 1 : -1);
                (cop.Shift, cop.Want, cop.Y, cop.Speed) = (0, 0, here.y, 0);
                break;
            }
            Duty = Beat.Walk;
            (Doubt, calm) = (0, 0);
            return true;
        }
    }
}
