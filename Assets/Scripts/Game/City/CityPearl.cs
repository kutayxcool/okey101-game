using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    /// <summary>
    /// Siyah İnci'nin sokak tezgâhları ve başlarındaki adamlar: çantası dolu geçenin yolunu keserler, kavgada yenilince tezgâh devrilir.
    /// Kurallar CareerState.Pearl.cs'tedir, kavganın sahnesi CitySparring'dedir.
    /// </summary>
    internal sealed class CityPearl : MonoBehaviour
    {
        internal enum Step { Behind, Coming, Asking, Back, Fighting }
        internal static CityPearl Current { get; private set; }
        static CareerState S => CareerMode.State;
        const float Near = 64, Gone = 82, Reach = 11, Give = 19;
        static readonly Vector3 Seat = new(0, 0, -.72f), Ring = new(0, 0, 1.35f);
        static readonly Vector3[] around = { new(-1.55f, 0, -.72f), new(-1.55f, 0, 1.0f) };

        sealed class Stand
        {
            public Quarter Area;
            public Transform T;
            public Folk Man;
            public Step Now;
            public readonly List<Vector3> Path = new();
            public float Owed, TalkUntil, Fall = -1, Level, Look;
        }

        readonly Stand[] all = new Stand[CareerState.QuarterCount];
        readonly (Vector3 at, float yaw)?[] seats = new (Vector3, float)?[CareerState.QuarterCount];
        readonly bool[] told = new bool[CareerState.QuarterCount];
        CareerRunner runner;
        float scan, quiet;

        internal static void Begin(Transform root, CareerRunner runner)
        {
            var me = Group(root, "Siyah İnci", new Vector3(-StreetBuilder.Offset.x, 0, 0)).gameObject.AddComponent<CityPearl>();
            me.runner = runner;
            Current = me;
        }

        /// <summary>Adamın kendisi: siyah takım, konuşulabilir.</summary>
        internal static Folk Dress(Transform parent, int quarter)
        {
            var man = CareerState.PearlMen[quarter];
            int look = Cosmetics.Set(0, Cosmetics.Slot.Outfit, 6);
            var f = Folk.Create(parent, man.Style, look, 830 + quarter);
            if (f == null) return null;
            f.Dress(look);
            f.Frame.name = man.Name;
            var hit = f.Frame.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new Vector3(0, .95f, 0);
            hit.size = new Vector3(.7f, 1.85f, .7f);
            StreetBuilder.SetLayer(f.Frame, StreetBuilder.Outside);
            return f;
        }

        internal Folk Man(Quarter q) => all[(int)q]?.Man;
        internal Step? Doing(Quarter q) => all[(int)q]?.Now;
        /// <summary>Tezgâhın yeri, evin yerelinde; yakında kurulu değilse null.</summary>
        internal Vector3? At(Quarter q, Vector3 local) => all[(int)q] is { } o && o.T ? HouseMode.Root.InverseTransformPoint(o.T.TransformPoint(local)) : null;
        internal bool Crowding => System.Array.Exists(all, o => o != null && o.Now is Step.Coming or Step.Asking or Step.Fighting);

        // Tezgâh duvara yaslanır; doluysa duvar boyunca kayar. Müşterilerin ve satıcıların önünü kapatmaz.
        bool Fit(int q, out Vector3 at, out float yaw)
        {
            var man = CareerState.PearlMen[q];
            yaw = man.Yaw;
            var turn = Quaternion.Euler(0, yaw, 0);
            Vector3 fore = turn * Vector3.forward, side = turn * Vector3.right;
            float from = CityHill.Over(new Vector3(man.X, Apartman.StreetY, man.Z)) ? CityHill.High(man.X, man.Z) : .12f;
            Physics.SyncTransforms();
            for (int i = 0; i < 61; i++)
            {
                float slide = (i + 1) / 2 * .4f * (i % 2 == 0 ? 1 : -1);
                at = new Vector3(man.X, from, man.Z) + side * slide;
                if (!Ground(at, out float y)) continue;
                at.y = y;
                if (Physics.Raycast(transform.TransformPoint(at + Vector3.up * 1.1f), transform.rotation * -fore, out var wall, 4, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    at = transform.InverseTransformPoint(wall.point) + fore * 1.2f;
                at.y = y;
                bool free = true;
                foreach (var b in CareerState.Buyers) free &= new Vector2(b.X - at.x, b.Z - at.z).sqrMagnitude > 5.3f;
                foreach (var k in CareerState.Sellers) free &= new Vector2(k.X - at.x, k.Z - at.z).sqrMagnitude > 5.3f;
                for (int c = 0; c < 6 && free; c++)
                    free = Ground(at + side * ((c % 3 - 1) * 1.1f) + fore * (c < 3 ? .5f : -1), out float g) && Mathf.Abs(g - y) < .06f;
                if (!free || Hit(at + fore * -.22f + Vector3.up * 1.32f, new Vector3(1.2f, 1.15f, .82f)) || Hit(at + fore * 1.5f + Vector3.up * 1.0f, new Vector3(.45f, .8f, .6f))) continue;
                return true;
            }
            at = default;
            return false;

            bool Hit(Vector3 p, Vector3 half) => Physics.CheckBox(transform.TransformPoint(p), half, transform.rotation * turn, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        bool Ground(Vector3 p, out float y)
        {
            bool hit = Physics.Raycast(transform.TransformPoint(p + Vector3.up * 1.2f), Vector3.down, out var h, 2.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            y = hit ? transform.InverseTransformPoint(h.point).y : 0;
            return hit;
        }

        static bool Awake24 { get { float h = S.Data.minute / 60 % 24; return h is >= 9 or < 2; } }

        void Update()
        {
            if (S == null || !HouseMode.Eye || !CareerMode.Active) return;
            var eye = HouseMode.Eye.transform;
            var me = transform.InverseTransformPoint(eye.position);
            if (Time.time > scan)
            {
                scan = Time.time + .5f;
                for (int q = 0; q < all.Length; q++) Watch(q, me, eye);
            }
            foreach (var o in all) if (o != null) Live(o, me, eye);
        }

        void Watch(int q, Vector3 me, Transform eye)
        {
            var o = all[q];
            var man = CareerState.PearlMen[q];
            bool open = S.StandOpen((Quarter)q);
            if (o == null && !open) return;
            var at = seats[q]?.at ?? new Vector3(man.X, 0, man.Z);
            float far = new Vector2(at.x - me.x, at.z - me.z).magnitude;
            bool on = open && me.y is > -4 and < 26 && far < (o == null ? Near : Gone);
            if (o != null && o.Fall >= 0) return;
            // Kavgada ya da yol keserken gece bitse de kaybolmaz.
            if (o != null && o.Now != Step.Behind && far < Gone) return;
            if (on && o == null)
            {
                if (seats[q] == null)
                {
                    if (!Fit(q, out var p, out float yaw))
                    {
                        // Zemini daha açılmamış olabilir: yaklaşınca yeniden bakılır.
                        if (!told[q] && far < 40) { told[q] = true; Debug.Log($"OKEY inci tezgâhı sığmadı {(Quarter)q}"); }
                        return;
                    }
                    seats[q] = (p, yaw);
                    Debug.Log($"OKEY inci tezgâhı {(Quarter)q} {p}");
                }
                all[q] = Make(q);
            }
            else if (!on && o != null) Drop(q);
            if (all[q] is not { } s) return;
            // Adam geceyarısından sonra ikide gider, dokuzda gelir.
            bool here = Awake24;
            if (here && s.Man == null) Hire(s);
            else if (!here && s.Man != null && (far > 34 || Vector3.Angle(eye.forward, s.T.position - eye.position) > 60)) { s.Man.Free(); s.Man = null; }
        }

        Stand Make(int q)
        {
            var (at, yaw) = seats[q].Value;
            var o = new Stand { Area = (Quarter)q, T = Group(transform, "Siyah İnci tezgâhı", at, yaw), Level = at.y };
            var cells = new List<Vector3>();
            CraftGear.PearlStand(o.T, cells);
            var goods = Group(o.T, "Mallar", Vector3.zero);
            for (int i = 0; i < cells.Count; i++) if ((i * 5 + q) % 7 != 0) PearlPack(goods, cells[i], (i + q) % 3);
            var act = o.T.gameObject.AddComponent<HouseInteractable>();
            var hit = o.T.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new Vector3(0, 1.0f, .2f);
            hit.size = new Vector3(2.3f, 1.4f, 1.0f);
            act.Available = () => o.Man != null && o.Now == Step.Behind && o.Fall < 0;
            act.DynamicPrompt = () => Say(o);
            act.Use = () => Speak(o);
            StreetBuilder.SetLayer(o.T, StreetBuilder.Outside);
            if (Awake24) Hire(o);
            return o;
        }

        // Onların malı: siyah kâğıt, mor ip.
        static void PearlPack(Transform g, Vector3 at, int kind)
        {
            const float W = .118f, H = .078f, D = .088f;
            at.y += H / 2 + .002f;
            PlaceKit.Soft(g, at, new Vector3(W, H, D), .008f, PlaceKit.Finish(kind == 0 ? 0x1c1826 : kind == 1 ? 0x35204a : 0x2a2a34, .5f));
            Shapes.Box(g, at, new Vector3(W + .003f, H + .003f, .012f), 0xb060f0);
            Shapes.Box(g, at, new Vector3(.012f, H + .003f, D + .003f), 0xb060f0);
            Shapes.Ball(g, at + new Vector3(0, H / 2 + .004f, 0), new Vector3(.026f, .016f, .026f), 0x101014);
        }

        void Hire(Stand o)
        {
            o.Man = Dress(o.T, (int)o.Area);
            if (o.Man == null) return;
            o.Man.Frame.localPosition = Seat;
            o.Man.Frame.localRotation = Quaternion.identity;
            var act = o.Man.Frame.gameObject.AddComponent<HouseInteractable>();
            act.Available = () => o.Now == Step.Behind && o.Fall < 0;
            act.DynamicPrompt = () => Say(o);
            act.Use = () => Speak(o);
        }

        static string Say(Stand o) => $"{CareerState.PearlMen[(int)o.Area].Name}  ·  {(S.PearlOffer ? "anlaşma teklifi var" : "Siyah İnci")}";
        void Speak(Stand o)
        {
            o.TalkUntil = Time.time + 3;
            runner.Ui.PearlTalk(o.Area);
        }

        void Drop(int q)
        {
            if (all[q] == null) return;
            if (all[q].T) Destroy(all[q].T.gameObject);
            all[q] = null;
        }

        void Live(Stand o, Vector3 me, Transform eye)
        {
            if (o.Fall >= 0) { Topple(o); return; }
            if (o.Man == null || o.Now == Step.Fighting) return;
            var frame = o.Man.Frame;
            float dt = Time.deltaTime, speed = 0;
            var to = eye.position - frame.position;
            float far = new Vector2(to.x, to.z).magnitude;
            bool busy = HouseHud.Paused || CareerMode.AtTable || CityRides.Riding != null || CityBins.Inside || runner.AtWork;
            switch (o.Now)
            {
                case Step.Behind:
                    if (busy || Time.time < quiet || far > Reach || far < 2.2f || !S.TollDue(o.Area) || CityCrowd.Current && CityCrowd.Current.Chased) break;
                    o.Now = Step.Coming;
                    o.Path.Clear();
                    o.Path.AddRange(around);
                    runner.Ui.Toast($"{CareerState.PearlMen[(int)o.Area].Name}: “{Okey.Core.Lang.T("Hop! Bir dakika bekle bakayım.")}”");
                    Debug.Log($"OKEY inci yol kesiyor {o.Area}");
                    break;
                case Step.Coming:
                    if (far > Give || CityRides.Riding != null || CareerMode.AtTable) { S.TollAsked(); Home(o); break; }
                    if (busy) break;
                    if (o.Path.Count > 0) speed = Go(o, o.Path[0], 2.3f, dt, true);
                    else if (far > 1.55f) speed = Go(o, o.T.InverseTransformPoint(new Vector3(eye.position.x, frame.position.y, eye.position.z)), 2.5f, dt, false);
                    else
                    {
                        o.Now = Step.Asking;
                        o.TalkUntil = Time.time + 3;
                        S.TollAsked();
                        runner.Ui.TollTalk(o.Area);
                    }
                    break;
                case Step.Asking:
                    // Konuşma kapandıysa yerine döner; kavga çıktıysa Fight durumu değiştirmiştir.
                    if (!HouseHud.Paused) Home(o);
                    break;
                case Step.Back:
                    if (o.Path.Count > 0) speed = Go(o, o.Path[0], 1.7f, dt, true);
                    else { frame.localPosition = Seat; o.Now = Step.Behind; }
                    break;
            }
            // Boştayken yoldan geçene döner, konuşanın yüzüne bakar.
            if (speed == 0)
            {
                var d = o.T.InverseTransformDirection(to);
                float yaw = far < 7 && Mathf.Abs(Mathf.Atan2(d.x, d.z)) < 1.7f || o.Now == Step.Asking ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : 12 * Mathf.Sin(Time.time * .37f + (int)o.Area);
                frame.localRotation = Quaternion.RotateTowards(frame.localRotation, Quaternion.Euler(0, yaw, 0), dt * 170);
            }
            o.Man.Look = far < 7 ? eye.position : null;
            o.Man.Talking = Time.time < o.TalkUntil;
            o.Man.Mood = -.35f;
            o.Man.Hands = o.Now is Step.Behind or Step.Asking && speed == 0 ? FolkHands.Fold : FolkHands.Swing;
            o.Owed += dt;
            if (far > 24 && (Time.frameCount + (int)o.Area) % 3 != 0) return;
            o.Man.Tick(o.Owed, speed);
            o.Owed = 0;
        }

        void Home(Stand o)
        {
            o.Now = Step.Back;
            o.Path.Clear();
            var p = o.Man.Frame.localPosition;
            if (p.z > .4f) o.Path.Add(around[1]);
            o.Path.Add(around[0]);
            o.Path.Add(Seat);
        }

        // Tezgâhın yerelinde yürür; zemini kaldırıma ve yola göre izler. Dönen: hızı.
        float Go(Stand o, Vector3 goal, float speed, float dt, bool drop)
        {
            var frame = o.Man.Frame;
            var p = frame.localPosition;
            var d = new Vector3(goal.x - p.x, 0, goal.z - p.z);
            float left = d.magnitude;
            if (drop && left < .12f) { o.Path.RemoveAt(0); return speed; }
            d /= Mathf.Max(left, .001f);
            p += d * Mathf.Min(left, speed * dt);
            if (Time.time > o.Look)
            {
                o.Look = Time.time + .1f;
                o.Level = Ground(transform.InverseTransformPoint(o.T.TransformPoint(p)), out float y) ? y - transform.InverseTransformPoint(o.T.position).y : 0;
            }
            p.y = Mathf.MoveTowards(p.y, o.Level, dt * 1.6f);
            frame.localPosition = p;
            frame.localRotation = Quaternion.RotateTowards(frame.localRotation, Quaternion.LookRotation(d), dt * 420);
            return speed;
        }

        // ---------- Kavga ----------

        /// <summary>Semt için kavga: yol kesildiyse olduğu yerde, değilse tezgâhın önünde. skip: hiç dövüşmeden sonucu zar belirler.</summary>
        internal void Fight(Quarter area, bool skip = false)
        {
            if (all[(int)area] is not { } o || o.Man == null || o.Fall >= 0) return;
            bool street = o.Now is Step.Coming or Step.Asking;
            o.Now = Step.Fighting;
            var frame = o.Man.Frame;
            if (!street) frame.localPosition = Ring;
            var to = HouseMode.Eye.transform.position - frame.position;
            to.y = 0;
            var look = street && to.sqrMagnitude > .01f ? Quaternion.LookRotation(to) : o.T.rotation;
            var ring = CitySparring.Current;
            ring.Begin(o.Man, (int)area, look, (won, skipped) => End(o, won, skipped));
            if (skip) ring.Skip();
        }

        void End(Stand o, bool won, bool skipped)
        {
            var (money, packs) = S.Brawl(o.Area, won, skipped);
            quiet = Time.time + 25;
            CareerMode.Save();
            runner.MoneyChanged();
            Debug.Log($"OKEY inci kavga {o.Area} kazandı={won} geçti={skipped} para={money} paket={packs}");
            if (won) { o.Fall = 0; ScreenSound.Play("kazan1", .8f); }
            else { o.Man.Frame.localPosition = Seat; o.Now = Step.Behind; }
            runner.Ui.BrawlPage(o.Area, won, skipped, money, packs);
        }

        // Devrilen tezgâh: sarsılır, yassılır, toz olur; adam arkasına bakmadan kaçar.
        void Topple(Stand o)
        {
            if (HouseHud.Paused) return;
            float was = o.Fall;
            o.Fall += Time.deltaTime;
            if (was == 0)
            {
                foreach (var c in o.T.GetComponentsInChildren<Collider>()) c.enabled = false;
                if (o.Man != null)
                {
                    o.Man.Frame.SetParent(transform, true);
                    o.Man.Hands = FolkHands.Up;
                    o.Man.Mood = -1;
                    o.Man.Look = null;
                }
                PearlDust.At(transform, o.T.position);
                if (!KiraathanePeople.Quiet) AudioSource.PlayClipAtPoint(CitySounds.Crash, o.T.position + Vector3.up, KiraathanePeople.Volume);
            }
            float t = o.Fall;
            if (o.T)
            {
                float squash = t < .5f ? 1 - .92f * (t / .5f) * (t / .5f) : .08f;
                o.T.localScale = t < .55f ? new Vector3(1 + (1 - squash) * .25f, squash, 1 + (1 - squash) * .25f) : Vector3.zero;
                if (t >= .55f) { Destroy(o.T.gameObject); o.T = null; }
            }
            if (o.Man != null)
            {
                // Kaldırım boyunca, oyuncunun olmadığı yana koşar.
                var frame = o.Man.Frame;
                var side = Quaternion.Euler(0, seats[(int)o.Area].Value.yaw, 0) * Vector3.right;
                var eye = transform.InverseTransformPoint(HouseMode.Eye.transform.position);
                if (Vector3.Dot(frame.localPosition - eye, side) < 0) side = -side;
                var p = frame.localPosition + side * (4.6f * Time.deltaTime);
                if (Ground(p, out float y)) p.y = Mathf.MoveTowards(p.y, y, Time.deltaTime * 2);
                frame.localPosition = p;
                frame.localRotation = Quaternion.RotateTowards(frame.localRotation, Quaternion.LookRotation(side), Time.deltaTime * 700);
                o.Man.Tick(Time.deltaTime, 4.6f);
            }
            if (t < 7) return;
            o.Man?.Free();
            all[(int)o.Area] = null;
        }
    }

    /// <summary>Devrilen tezgâhın tozu: açılıp sönen yumaklar.</summary>
    internal sealed class PearlDust : MonoBehaviour
    {
        readonly List<(Transform t, Vector3 v, float size)> puffs = new();
        float age;

        internal static void At(Transform parent, Vector3 at)
        {
            var g = Shapes.Root(parent, "Toz").gameObject.AddComponent<PearlDust>();
            g.transform.position = at;
            for (int i = 0; i < 22; i++)
            {
                float a = i * 2.4f, r = .25f + i * .035f;
                var b = Shapes.Ball(g.transform, new Vector3(Mathf.Cos(a) * r, .15f + i % 4 * .22f, Mathf.Sin(a) * r * .6f), Vector3.one * .1f, i % 5 == 0 ? 0x9a5ac8 : i % 2 == 0 ? 0xd8cdb8 : 0xbfb29a);
                if (b.TryGetComponent<Collider>(out var c)) Destroy(c);
                g.puffs.Add((b, new Vector3(Mathf.Cos(a) * 1.5f, .8f + i % 3 * .35f, Mathf.Sin(a) * 1.2f), .30f + i % 4 * .09f));
            }
            StreetBuilder.SetLayer(g.transform, StreetBuilder.Outside);
        }

        void Update()
        {
            age += Time.deltaTime;
            float k = age / 1.5f;
            foreach (var (t, v, size) in puffs)
            {
                t.localPosition += v * (Time.deltaTime * Mathf.Exp(-2.6f * age));
                t.localScale = Vector3.one * (size * 2 * Mathf.Sin(Mathf.PI * Mathf.Sqrt(Mathf.Clamp01(k))));
            }
            if (k >= 1) Destroy(gameObject);
        }
    }
}
