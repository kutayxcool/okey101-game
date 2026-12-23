using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Çalışanlar ve kendi kendine dönen şeyler: krupiyeler, garsonlar, güvenlik, makaralar, çark, kapı.
    internal sealed partial class PalaceLife
    {
        sealed class Hand
        {
            public FolkWalker W;
            public Worker Worker;                        // null: barla birlikte gelen barmen
            public Vector3 Home;
            public float Yaw, Until;
            public bool Away, Busy;                      // görevinin başından ayrıldı; vardığı yerde işini yapıyor
            public Transform Tray, Tool, Spot;
            public int Load;
        }

        readonly List<Hand> hands = new();
        readonly Dictionary<DecorBody, Folk> dealers = new();
        readonly List<Transform> dirt = new();

        void DropCrew()
        {
            foreach (var h in hands) h.W.Free();
            hands.Clear();
            foreach (var f in dealers.Values) f.Free();
            dealers.Clear();
            foreach (var d in dirt) if (d) Destroy(d.gameObject);
            dirt.Clear();
        }

        /// <summary>Kıyafet biçimi ya da rengi değişti.</summary>
        internal void Redress()
        {
            foreach (var h in hands) Dress(h.W.Folk, h.Worker?.Job ?? StaffJob.Waiter);
            foreach (var f in dealers.Values) Dress(f, StaffJob.Dealer);
        }

        void Dress(Folk f, StaffJob job)
        {
            SalonDress.Formal(f.Frame);
            if (job is StaffJob.Manager or StaffJob.Guard or StaffJob.Eye or StaffJob.Host) return; // takım elbiseliler
            f.Uniform(palace.D.decor.style[(int)DecorFace.Uniform], palace.Cloth, palace.Trim);
        }

        void Crew(float dt)
        {
            // İşe alınan gelir, çıkarılan gider.
            foreach (var w in V.Crew) if (w.Job != StaffJob.Dealer && !hands.Exists(h => h.Worker == w)) Hire(w);
            if (V.HasGear(VenueGear.Cocktails) && !hands.Exists(h => h.Worker == null)) Hire(null);
            for (int i = hands.Count - 1; i >= 0; i--)
            {
                var h = hands[i];
                bool stays = h.Worker == null;
                foreach (var w in V.Crew) stays |= w == h.Worker;
                if (!stays) { h.W.Free(); if (h.Tray) Destroy(h.Tray.gameObject); hands.RemoveAt(i); continue; }
                Work(h, dt);
            }
            Dealers(dt);
            Soil();
        }

        void Hire(Worker w)
        {
            var job = w?.Job ?? StaffJob.Waiter;
            int face = w == null ? 11 : Mathf.Abs(w.Data.face * 7 + w.Data.name.GetHashCode() % 97);
            int outfit = job is StaffJob.Guard or StaffJob.Eye or StaffJob.Host ? Cosmetics.BlackSuit : job == StaffJob.Manager ? 3 : Cosmetics.WhiteJacket;
            var f = Folk.Create(palace.Live, new[] { 2, 7, 3, 0, 5, 1 }[face % 6], Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit), face);
            if (f == null) return;
            Dress(f, job);
            var h = new Hand { W = new FolkWalker { Folk = f, Pace = 1.35f }, Worker = w };
            hands.Add(h);
            (h.Home, h.Yaw) = Post(h);
            h.W.At = h.Home;
            h.W.Facing = Quaternion.Euler(0, h.Yaw, 0);
            h.Until = Time.time + R(3, 12);
            Name(f.Frame, () => w == null ? "Barmen" : $"{w.Data.name} · {VenueStaff.LevelNames[w.Data.Level]} {VenueStaff.JobNames[w.Data.job].ToLower(ScreenKit.Turkish)}");
        }

        // Bakınca adı ve işi okunur.
        static HouseInteractable Name(Transform frame, System.Func<string> text)
        {
            var hit = frame.gameObject.AddComponent<CapsuleCollider>();
            hit.isTrigger = true;
            hit.center = P(0, .95f, 0);
            hit.height = 1.9f;
            hit.radius = .28f;
            var say = frame.gameObject.AddComponent<HouseInteractable>();
            say.DynamicPrompt = text;
            say.Blocked = text;
            return say;
        }

        (Vector3, float) Post(Hand h)
        {
            if (h.Worker == null) return (Palace.Barman, -90);
            int twin = 0;
            foreach (var o in hands) { if (o == h) break; if (o.Worker != null && o.Worker.Job == h.Worker.Job) twin++; }
            switch (h.Worker.Job)
            {
                case StaffJob.Cashier: return (Palace.Teller + P(-1.73f * twin, 0, 0), 180);
                case StaffJob.Eye: return (Palace.Desk + P(-.95f - .9f * twin, 0, 0), 0);
                case StaffJob.Host: return palace.Vip ? (P(-15.7f, 0, DecorPlan.VipDoor + 1.9f), 110) : (P(-2.5f, 0, -1.9f), 20);
                case StaffJob.Manager: return (P(2.4f, 0, -3.0f), 200);
                case StaffJob.Waiter: return (P(14.6f - twin * .8f, 0, -8.05f), 200);
                case StaffJob.Cleaner: return (P(-16.0f + twin * .8f, 0, -6.4f), 130);
                default:
                    return (twin % 4) switch
                    {
                        0 => (P(3.1f, 0, -1.15f), 205), 1 => (P(9.7f, 0, -6.6f), 215),
                        2 => (P(-9.6f, 0, -6.6f), 145), _ => (P(9.4f, 0, -24.6f), 330)
                    };
            }
        }

        void Work(Hand h, float dt)
        {
            var f = h.W.Folk;
            var job = h.Worker?.Job;
            h.W.Move(dt, eye, walking);
            if (h.W.There)
            {
                h.W.Turn(h.Yaw, dt);
                if (h.Away && !h.Busy) { h.Busy = true; h.Until = Time.time + Arrived(h); }
                else if (Time.time > h.Until) Errand(h);
            }
            bool close = (HouseMode.Eye.transform.position - f.Frame.position).sqrMagnitude < 7;
            f.Look = Scared ? Threat : close ? HouseMode.Eye.transform.position : h.W.There ? f.Frame.TransformPoint(P(Mathf.Sin(Time.time * .37f + h.Home.x) * 1.4f, 1.35f, 2.4f)) : null;
            f.Bend = 0;
            if (Scared && job != StaffJob.Guard) f.Hands = FolkHands.Up;
            else if (h.Tray) f.Hands = FolkHands.Tray;
            else if (h.Tool) Sweeps(h);
            else f.Hands = !h.W.There ? FolkHands.Swing : job switch
            {
                StaffJob.Guard => Threatened ? FolkHands.Point : FolkHands.Fold,
                StaffJob.Eye => FolkHands.Work,
                StaffJob.Cashier => (int)(Time.time * .3f) % 3 == 0 ? FolkHands.Fold : FolkHands.Work,
                null => (int)(Time.time * .25f) % 4 == 0 ? FolkHands.Fold : FolkHands.Work,
                _ => h.Busy ? FolkHands.Point : FolkHands.Fold
            };
            f.Talking = job is StaffJob.Manager or StaffJob.Host && h.Busy && (int)(Time.time * .7f) % 3 != 0;
            h.W.Pose(dt, Every(h.W.At));
            if (h.Tray) h.Tray.localPosition = f.TrayAt;
        }

        // Sıradaki iş: garson masaya içki taşır, güvenlik devriye gezer, müdür ve ağırlayan misafirlerle konuşur.
        void Errand(Hand h)
        {
            var job = h.Worker?.Job;
            if (h.Tool) { Destroy(h.Tool.gameObject); h.Tool = null; }
            if (h.Away)
            {
                h.Away = h.Busy = false;
                if (h.Tray) { Destroy(h.Tray.gameObject); h.Tray = null; }
                h.W.Go(Nav.Path(h.W.At, h.Home));
                (h.Home, h.Yaw) = Post(h);
                h.Until = Time.time + (job == StaffJob.Waiter ? R(2, 5) : R(10, 26));
                return;
            }
            h.Until = Time.time + 4;
            if (!V.HouseRuns || Scared || job is null or StaffJob.Cashier or StaffJob.Eye) return;
            Vector3 to;
            if (job == StaffJob.Cleaner)
            {
                if (dirt.Count == 0) return;
                h.Spot = dirt[rng.Next(dirt.Count)];
                to = Nav.Nearest(h.Spot.localPosition + P(.45f, 0, .3f));
            }
            else
            {
                // Oturanlardan birinin yanı.
                Chair who = null;
                foreach (var c in all) if (c.W != null && c.Body && c.Stage == Stage.Seated && (who == null || rng.Next(6) == 0)) who = c;
                if (who == null) return;
                to = Nav.Nearest(P(who.At.x, who.At.y > 4 ? Palace.Up : 0, who.At.z) + Quaternion.Euler(0, who.Yaw, 0) * P(.62f, 0, -.42f));
                h.Yaw = Yaw(to, who.At);
                if (job == StaffJob.Host && VipHere is { } guest) { to = Nav.Nearest(guest.At + P(.8f, 0, .8f)); h.Yaw = Yaw(to, guest.At); }
                if (job == StaffJob.Waiter && V.H.comps > 0) { h.Tray = Drinks(h.W.Folk.Frame, V.H.comps); h.Tray.localPosition = h.W.Folk.TrayAt; }
            }
            if (h.Spot) h.Yaw = Yaw(to, h.Spot.localPosition);
            h.Away = true;
            h.Busy = false;
            h.W.Go(Nav.Path(h.W.At, to));
        }

        static float Yaw(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;

        // Vardığı yerde ne kadar kalacağı.
        float Arrived(Hand h)
        {
            if (h.Worker.Job == StaffJob.Cleaner) { h.Tool = OwnLife.Broom(h.W.Folk.Frame); return 4; }
            return h.Worker.Job == StaffJob.Waiter ? R(1.6f, 2.8f) : R(5, 11);
        }

        void Sweeps(Hand h)
        {
            var f = h.W.Folk;
            f.Hands = FolkHands.Broom;
            float sway = Mathf.Sin(Time.time * 3.1f);
            Vector3 top = P(.12f, 1.36f, .18f), foot = P(-.10f + .30f * sway, .03f, .62f);
            h.Tool.localPosition = foot;
            h.Tool.localRotation = Quaternion.FromToRotation(Vector3.up, top - foot);
        }

        Transform Drinks(Transform parent, int comps)
        {
            if (comps == 1) return OwnLife.Tray(parent, new[] { VenueMenu.Coffee, VenueMenu.Tea, VenueMenu.Coffee });
            var t = OwnLife.Tray(parent, System.Array.Empty<int>());
            stem = stem ? stem : Turned(new Vector2(50, 142), new Vector2(47, 138), new Vector2(6, 92), new Vector2(4, 60), new Vector2(5, 8), new Vector2(34, 3), new Vector2(34, 0), new Vector2(0, 0));
            for (int i = 0; i < 4; i++)
            {
                var at = Quaternion.Euler(0, i * 90 + 20, 0) * P(0, .006f, .085f);
                Put(t, "Kadeh", stem, Finish(0xdfe8f0, .95f, .1f), at);
                Disc(t, at + P(0, .135f, 0), .084f, .006f, new[] { 0xe8a030, 0x4a8ad8, 0xd03058, 0xf0e2c0 }[i]);
            }
            return t;
        }

        // Krupiyeli masaların başında birer krupiye; oyuncunun dağıttığı masada kimse durmaz.
        void Dealers(float dt)
        {
            var need = new List<DecorBody>();
            foreach (var c in all)
                if (c.Index >= 0 && c.Body && c.Body != Mine && !need.Contains(c.Body)) need.Add(c.Body);
            if (VipHere != null && VipTable && VipTable != Mine && !need.Contains(VipTable)) need.Add(VipTable);
            var gone = new List<DecorBody>();
            foreach (var (body, f) in dealers) if (!body || !need.Contains(body) && (body == Mine || !Seen(palace.transform.InverseTransformPoint(f.Frame.position)))) gone.Add(body);
            foreach (var b in gone) { dealers[b].Free(); dealers.Remove(b); }
            int made = 0;
            foreach (var body in need)
            {
                if (made > 0 || dealers.ContainsKey(body)) continue;
                var spot = body.transform.Find("Krupiye yeri");
                if (!spot) continue;
                var at = palace.transform.InverseTransformPoint(spot.position);
                if (Seen(at)) continue;
                int n = dealers.Count;
                var f = Folk.Create(palace.Live, new[] { 7, 2, 3, 0, 5, 1 }[n % 6], Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, Cosmetics.WhiteJacket), Cosmetics.Slot.Hair, n % 6 == 1 ? 3 : 0), 40 + n);
                if (f == null) return;
                Dress(f, StaffJob.Dealer);
                f.Frame.SetPositionAndRotation(spot.position, spot.rotation);
                f.Hands = FolkHands.Work;
                for (int i = 0; i < 6; i++) f.Tick(.1f, 0);
                dealers[body] = f;
                made++;
            }
            int row = 0;
            foreach (var (body, f) in dealers)
            {
                int every = Every(palace.transform.InverseTransformPoint(f.Frame.position));
                if ((Time.frameCount + row++) % every != 0) continue;
                f.Hands = Scared ? FolkHands.Up : FolkHands.Work;
                f.Bend = Scared ? 0 : 6;
                f.Look = Scared ? Threat : (HouseMode.Eye.transform.position - f.Frame.position).sqrMagnitude < 5 ? HouseMode.Eye.transform.position : body.transform.TransformPoint(P(Mathf.Sin(Time.time * .4f + row * 2) * .8f, .8f, -.7f));
                f.Talking = !Scared && (int)(Time.time * .4f + row * 3) % 5 == 0;
                f.Tick(dt * every, 0);
            }
        }

        // Kir arttıkça yere leke düşer; temizlikçi süpürdükçe azalır.
        void Soil()
        {
            int want = Mathf.Min(12, Mathf.FloorToInt(V.D.dirt / Venue.SweepDirt));
            while (dirt.Count > want) { if (dirt[0]) Destroy(dirt[0].gameObject); dirt.RemoveAt(0); }
            if (dirt.Count >= want) return;
            for (int i = 0; i < 20; i++)
            {
                var at = P(R(-15, 12.5f), .012f, R(-25, -6));
                if (!Nav.Free(at) || !Nav.Free(at + P(.45f, 0, .3f)) || Seen(at) || dirt.Exists(d => d && (d.localPosition - at).sqrMagnitude < 4)) continue;
                var spot = Root(palace.Live, "Kir", at);
                OwnLife.Stain(spot, rng);
                Weld(spot, 0);
                dirt.Add(spot);
                Dirty?.Invoke(spot);
                return;
            }
        }
        /// <summary>Yere yeni leke düştü: süpürme burada bağlanır.</summary>
        internal System.Action<Transform> Dirty;
        internal void Swept(Transform spot) { dirt.Remove(spot); if (spot) Destroy(spot.gameObject); }

        // ---------- Makineler ----------

        sealed class Machine
        {
            public DecorBody Body;
            public Chair Chair;
            public Transform[] Reels;
            public Vector3[] Rest;
            public Vector3 Size;
            public Transform Lamp, Note;
            public bool Works = true;
            public float Start = -9, Next, Cheer = -9;
        }
        readonly List<Machine> machines = new();
        readonly List<Transform> wheels = new(), turning = new();
        AudioSource chime;

        void Machines()
        {
            machines.Clear();
            wheels.Clear();
            turning.Clear();
            foreach (var body in palace.Bodies)
            {
                if (body.transform.Find("Çark") is { } wheel) wheels.Add(wheel);
                if (body.transform.Find("Döner tabla") is { } table) turning.Add(table);
                if (!DecorShop.IsMachine(body.Item.id)) continue;
                var m = new Machine { Body = body, Reels = new Transform[3], Rest = new Vector3[3], Lamp = body.transform.Find("Tepe lambası"), Next = Time.time + R(0, 6) };
                for (int i = 0; i < 3; i++) if (body.transform.Find("Makara " + i) is { } reel) { m.Reels[i] = reel; m.Rest[i] = reel.localPosition; m.Size = reel.localScale; }
                chairs.TryGetValue((body.Item, 0), out m.Chair);
                machines.Add(m);
            }
            if (!chime) { chime = KiraathanePeople.Source(Root(palace.Live, "Makine sesi").gameObject, 16); chime.minDistance = 1.4f; }
        }

        /// <summary>Bu makine bozuk mu (sabotajdan sonra tamirci bekler)?</summary>
        internal bool Broken(DecorBody body) { foreach (var m in machines) if (m.Body == body) return !m.Works; return false; }

        // Oynanan makinenin makaraları döner, sırayla durur; tepe lambası arada bir yanıp söner.
        void Spin(float dt)
        {
            int broken = V.H.broken, n = machines.Count;
            for (int i = 0; i < n; i++)
            {
                var m = machines[i];
                if (!m.Body) continue;
                m.Works = i < n - broken;
                if (!m.Works != (bool)m.Note) Label(m);
                float d = (m.Body.transform.localPosition - eye).sqrMagnitude;
                bool played = m.Works && m.Chair is { W: { } } && m.Chair.Stage == Stage.Seated;
                float now = Time.time;
                if (played && now > m.Next && !Scared)
                {
                    m.Start = now;
                    m.Next = now + R(4.5f, 8);
                    if (rng.Next(9) == 0) m.Cheer = now + 1.9f;
                    if (d < 60 && !KiraathanePeople.Quiet && !chime.isPlaying && Time.timeScale > 0) { chime.transform.localPosition = m.Body.transform.localPosition + Vector3.up; MachineSounds.Play(chime, MachineSounds.Cue.Whirr, .10f); }
                }
                if (d > 170) continue;
                float t = now - m.Start;
                for (int k = 0; k < 3; k++)
                {
                    var reel = m.Reels[k];
                    if (!reel) continue;
                    float stop = 1.1f + k * .35f;
                    if (t >= stop) { if (reel.localPosition != m.Rest[k]) { reel.localPosition = m.Rest[k]; reel.localScale = m.Size; } continue; }
                    float u = Mathf.Repeat(t * 7 + k * .31f, 1) - .5f;
                    reel.localPosition = m.Rest[k] - reel.localRotation * Vector3.up * (u * .15f);
                    reel.localScale = Vector3.Scale(m.Size, P(.9f, 1 - Mathf.Abs(u) * 1.2f, 1));
                }
                bool cheer = now > m.Cheer && now < m.Cheer + 2.6f;
                if (cheer && m.Chair?.W != null && m.Chair.Stage == Stage.Seated && !Scared) m.Chair.W.Folk.Hands = FolkHands.Fist;
                if (m.Lamp) m.Lamp.localScale = Vector3.one * (!m.Works ? .01f : cheer ? .9f + .7f * Mathf.Abs(Mathf.Sin(now * 14)) : 1);
            }
        }

        static void Label(Machine m)
        {
            if (m.Note) { Destroy(m.Note.gameObject); m.Note = null; return; }
            m.Note = HouseRoom.Group(m.Body.transform, "Arıza kâğıdı", P(.02f, 1.24f, .02f));
            m.Note.localEulerAngles = P(-6, 0, 4);
            Soft(m.Note, default, P(.36f, .22f, .004f), .001f, Finish(0xf6f0e0, .1f));
            StreetKit.Sign(m.Note, "ARIZALI", P(0, .035f, .004f), .062f, new Color(.72f, .08f, .08f), 180);
            StreetKit.Sign(m.Note, "tamirci bekleniyor", P(0, -.05f, .004f), .028f, new Color(.2f, .2f, .22f), 180);
        }

        // ---------- Kapı, inci, çark, kasa ----------

        float slide, fortune = 90, vault;
        void Props(float dt)
        {
            foreach (var w in wheels)
            {
                if (!w || !V.HouseRuns) continue;
                // On altı saniyede bir çevrilir, giderek yavaşlar.
                float t = Mathf.Repeat(Time.time + w.position.x, 16);
                fortune = 400 * Mathf.Exp(-t * .42f) * (t < 13 ? 1 : 0);
                w.localRotation *= Quaternion.Euler(0, 0, fortune * dt);
            }
            foreach (var t in turning) if (t) t.localRotation *= Quaternion.Euler(0, 9 * dt, 0);
            if (palace.Pearl3) palace.Pearl3.localPosition = P(0, 1.46f + .03f * Mathf.Sin(Time.time * .9f), 0);
            // Kasa kapısı mesaide aralık durur; kilitlenince kapanır, çarkı döner.
            if (!palace.VaultDoor) return;
            float want = V.H.locked || !V.D.open ? 0 : Robbing ? 1 : .22f;
            if (vault != want && palace.VaultWheel) palace.VaultWheel.localRotation *= Quaternion.Euler(0, 0, 260 * dt * Mathf.Sign(want - vault));
            vault = Mathf.MoveTowards(vault, want, dt * .9f);
            palace.VaultDoor.localRotation = Quaternion.Euler(0, -90 - 78 * vault, 0);
        }

        // Cam kapı, yaklaşan biri olunca iki yana kayar.
        void Doors()
        {
            if (!palace || !palace.Leaves[0] || !HouseMode.Eye) return;
            bool Near(Vector3 p) => Mathf.Abs(p.x) < 2.2f && p.z is > -3.2f and < 3.0f && p.y < 3;
            bool open = Near(palace.transform.InverseTransformPoint(HouseMode.Eye.transform.position));
            for (int i = 0; i < walking.Count && !open; i++) open = walking[i].Folk != null && Near(walking[i].At);
            slide = Mathf.MoveTowards(slide, open ? 1 : 0, Time.deltaTime * 1.9f);
            float k = Mathf.SmoothStep(0, 1, slide);
            for (int s = 0; s < 2; s++) palace.Leaves[s].localPosition = P((s * 2 - 1) * (.68f + 1.18f * k), 0, -.11f);
        }
    }
}
