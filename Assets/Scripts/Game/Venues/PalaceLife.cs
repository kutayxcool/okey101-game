using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Kumarhanenin insanları. Kaç kişinin nerede oturduğuna Venue karar verir; burası onları kapıdan getirir, masaya oturtur,
    // oynatır ve uğurlar. Kimse göz önünde belirip kaybolmaz: görünmeyen yerler hemen dolar, görünenlere yürüyerek gelinir.
    internal sealed partial class PalaceLife : MonoBehaviour
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        const int MostSeated = 64, MostRoaming = 9;

        enum Stage { Turning, Seated, Rising }

        // Oturulan yer: masanın sandalyesi, makinenin taburesi ya da bar taburesi.
        sealed class Chair
        {
            public DecorBody Body;                       // bar taburesinde null
            public Transform Mark;
            public int Seat, Index = -1;                 // Index: oturma sırası (Venue.HouseSeats), krupiyesizse -1
            public bool Machine, Wanted, Awaited;
            public Vector3 At, Side;                     // sarayın yerelinde; Side: kalkılan yer
            public float Yaw, Far;
            public FolkWalker W;
            public Stage Stage;
            public float Since, Until, NextLook, NextMove, NextStack;
            public Transform Chips, Drink, Card;
            public int Stack;
        }

        // Salonda dolaşan misafir: seyreder, barda durur, yer boşalınca oturur, sonunda çıkar.
        sealed class Roamer
        {
            public FolkWalker W;
            public Chair Chair;                          // oturmaya gittiği yer
            public int Left;
            public float Until, Yaw;
            public bool Leaving, Stands;
        }

        Palace palace;
        Venue V => palace.V;
        internal PalaceNav Nav { get; private set; }
        System.Random rng;
        readonly Dictionary<(DecorItem, int), Chair> chairs = new();
        readonly List<Chair> all = new();
        readonly List<Roamer> roamers = new();
        readonly List<FolkWalker> walking = new();
        AudioSource hum;
        float fresh, nextSync, nextFill;
        bool empty = true;
        Vector3 eye;                                     // gözün sarayın yerelindeki yeri
        Transform view;
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        /// <summary>Güvenlik kamerasından bakılırken kalabalık kameranın gözüne göre kurulur.</summary>
        internal Transform Watching;
        /// <summary>Oyuncunun krupiyelik ettiği ya da oturduğu masa: orada krupiye ve o sandalyede misafir durmaz.</summary>
        internal DecorBody Mine;

        internal static PalaceLife Begin(Palace p)
        {
            var l = p.gameObject.AddComponent<PalaceLife>();
            l.palace = p;
            l.Nav = new PalaceNav(p);
            l.rng = new System.Random(p.D.staff.Count * 31 + CareerMode.State.Data.day * 7 + 5);
            l.hum = KiraathanePeople.Source(Root(p.Live, "Uğultu", Palace.Heart + P(0, 2, 1)).gameObject, 40);
            l.hum.loop = true;
            l.hum.minDistance = 7;
            p.Show = PalaceShow.Begin(p);
            l.Rearrange();
            return l;
        }

        /// <summary>Eşya ya da bina değişti: yollar ve yerler baştan çıkarılır, herkes yeni düzende oturur.</summary>
        internal void Rearrange()
        {
            Empty();
            Nav.Rebuild();
            chairs.Clear();
            all.Clear();
            foreach (var body in palace.Bodies)
            {
                bool machine = DecorShop.IsMachine(body.Item.id);
                if (!machine && !DecorShop.IsGamble(body.Item.id)) continue;
                for (int i = 0; i < body.Chairs.Count; i++) Seat(body, body.Chairs[i], i, machine ? .15f : body.Item.id == DecorShop.Wheel ? .12f : 0);
            }
            for (int i = 0; i < 9; i += 2) Seat(null, Root(palace.Live, "Bar yeri", P(13.43f, 0, -18.25f + i * 1.09f)), i, .20f).Yaw = 90;
            Machines();
            fresh = Time.time + 4;
            nextSync = 0;
        }

        Chair Seat(DecorBody body, Transform mark, int i, float lift)
        {
            var c = new Chair { Body = body, Mark = mark, Seat = i, Machine = body && DecorShop.IsMachine(body.Item.id) };
            c.At = palace.transform.InverseTransformPoint(mark.position) + Vector3.up * lift;
            c.Yaw = (Quaternion.Inverse(palace.transform.rotation) * mark.rotation).eulerAngles.y;
            all.Add(c);
            if (body) chairs[(body.Item, i)] = c;
            return c;
        }

        // Sandalyenin boş yanı: oradan kayarak oturulur.
        void Aside(Chair c)
        {
            var ground = P(c.At.x, c.At.y > 4 ? Palace.Up : 0, c.At.z);
            var turn = Quaternion.Euler(0, c.Yaw, 0);
            Vector3 best = ground + turn * P(0, 0, -.75f);
            float near = float.MaxValue;
            foreach (var d in new[] { P(.56f, 0, -.05f), P(-.56f, 0, -.05f), P(.45f, 0, -.55f), P(-.45f, 0, -.55f), P(0, 0, -.75f) })
            {
                var p = ground + turn * d;
                float cost = d.magnitude + (Nav.Free(p) ? 0 : 5) + (float)rng.NextDouble() * .1f;
                if (cost < near) { near = cost; best = p; }
            }
            c.Side = best;
        }

        /// <summary>Göz birden başka yere geçti (kamera, krupiyelik): orası hemen dolar.</summary>
        internal void Jump(float seconds = .3f) { fresh = Mathf.Max(fresh, Time.time + seconds); nextSync = 0; }

        void OnDisable() { if (palace) Empty(); }
        void OnEnable() => fresh = Time.time + 4;

        void Empty()
        {
            foreach (var c in all) Clear(c);
            foreach (var r in roamers) r.W.Free();
            roamers.Clear();
            DropCrew();
            DropNight();
            empty = true;
        }

        static void Clear(Chair c)
        {
            c.W?.Free();
            c.W = null;
            c.Awaited = false;
            if (c.Chips) Destroy(c.Chips.gameObject);
            if (c.Drink) Destroy(c.Drink.gameObject);
            if (c.Card) Destroy(c.Card.gameObject);
            c.Chips = c.Drink = c.Card = null;
        }

        // ---------- Kare kare ----------

        void Update()
        {
            Doors();
            if (HouseHud.Frozen && !Watching) return;
            view = Watching ? Watching : HouseMode.Eye ? HouseMode.Eye.transform : null;
            if (!view) return;
            eye = palace.transform.InverseTransformPoint(view.position);
            // Döşeme yapılırken ve oyun masasında otururken salon boşalır.
            if (DecorEditor.Current || CareerMode.AtTable)
            {
                if (!empty) Empty();
                fresh = Time.time + 4;
                return;
            }
            empty = false;
            float dt = Time.deltaTime;
            if (Time.time >= nextSync) { nextSync = Time.time + .5f; Sync(); }
            walking.Clear();
            foreach (var r in roamers) walking.Add(r.W);
            Fill();
            foreach (var c in all) if (c.W != null) Live(c, dt);
            for (int i = roamers.Count - 1; i >= 0; i--) Roam(roamers[i], dt);
            Crew(dt);
            Night(dt);
            Spin(dt);
            Props(dt);
            Hum(dt);
        }

        // Gözün göremediği yer: arkası, öbür kat ya da VIP salonun duvarının ardı.
        bool Seen(Vector3 at)
        {
            if (Time.time < fresh) return false;
            bool wing = at.x < -17, inWing = eye.x < -17;
            if (wing != inWing && Mathf.Abs((wing ? eye : at).z - DecorPlan.VipDoor) > 5) return false;
            var to = palace.transform.TransformPoint(at + Vector3.up) - view.position;
            return to.sqrMagnitude < 45 * 45 && Vector3.Angle(view.forward, to) < 60;
        }

        // Duruş kaç karede bir hesaplansın?
        int Every(Vector3 at)
        {
            var to = palace.transform.TransformPoint(at + Vector3.up) - view.position;
            float d = to.magnitude;
            if (d > 3 && Vector3.Angle(view.forward, to) > 62) return 8;
            return d < 9 ? 1 : d < 16 ? 2 : d < 26 ? 3 : 5;
        }

        // Kapının dışındayken güneş ve sokak lambaları, içerideyken salonun ışıkları vurur.
        static void Sun(Transform t)
        {
            int want = t.localPosition.z > -.1f ? StreetBuilder.Outside : 0;
            if (t.gameObject.layer != want) StreetBuilder.SetLayer(t, want);
        }

        // Kimler oturmalı: krupiyeli masaların ilk koltukları, çalışan makinelerin bir kısmı, barın birkaç taburesi.
        void Sync()
        {
            foreach (var c in all) { c.Wanted = false; c.Index = -1; }
            var seats = V.HouseSeats();
            int n = V.TablePlayers, cheat = V.Cheating ? V.H.cheatSeat : -1;
            for (int i = 0; i < seats.Count; i++)
                if (chairs.TryGetValue(seats[i], out var c)) { c.Index = i; c.Wanted = i < n || i == cheat; }
            int slots = V.SlotPlayers, total = machines.Count;
            for (int i = 0, k = 0; i < total && k < slots; i++)
            {
                var m = machines[(i * 7 + 3) % total];              // makineler arka arkaya değil, serpilerek dolar
                if (total % 7 == 0) m = machines[(i * 5 + 1) % total];
                if (!m.Works || m.Chair == null) continue;
                m.Chair.Wanted = true;
                k++;
            }
            int bar = V.Guests / 14, sat = 0;
            foreach (var c in all) if (!c.Body && sat < bar) { c.Wanted = true; sat++; }
            if (VipChair is { } own) own.Wanted = false;
            // Oyuncunun kart dağıttığı masa doludur.
            if (Mine) foreach (var c in all) if (c.Body == Mine && c != VipChair) c.Wanted = true;
            // Çok kalabalıkta yalnız yakındakiler çizilir.
            var near = new List<Chair>();
            foreach (var c in all)
            {
                if (!c.Wanted) continue;
                c.Far = (c.At - eye).sqrMagnitude + (Mathf.Abs(c.At.y - eye.y + 1.6f) > 3 ? 200 : 0) - (c.W != null ? 60 : 0) - (c.Index >= 0 && c.Index == cheat ? 1e6f : 0);
                near.Add(c);
            }
            if (near.Count > MostSeated)
            {
                near.Sort((a, b) => a.Far.CompareTo(b.Far));
                for (int i = MostSeated; i < near.Count; i++) near[i].Wanted = false;
            }
        }

        void Fill()
        {
            if (Time.time < nextFill) return;
            bool now = Time.time < fresh;
            nextFill = Time.time + (now ? 0 : .22f);
            int done = 0, rising = 0;
            foreach (var c in all) if (c.W != null && c.Stage == Stage.Rising) rising++;
            foreach (var c in all)
            {
                if (done >= (now ? 3 : 1)) break;
                bool sits = c.W != null;
                if (c.Wanted == sits)
                {
                    // Uzun oturan kalkar, yerine başkası gelir.
                    if (!sits || Time.time < c.Until || c.Stage != Stage.Seated || Cheater(c)) continue;
                    c.Until = Time.time + R(70, 200);
                    if (Seen(c.At)) { if (rising < 2 && roamers.Count < MostRoaming) { Rise(c); rising++; } }
                    else { Clear(c); Settle(c, rng.Next(100000)); }
                    done++;
                    continue;
                }
                if (sits)
                {
                    if (!Seen(c.At)) { Clear(c); done++; }
                    else if (c.Stage == Stage.Seated && rising < 3) { Rise(c); rising++; done++; }
                    continue;
                }
                if (c.Awaited || Seen(c.At)) continue;
                Settle(c, rng.Next(100000));
                done++;
            }
            if (done == 0 || now) Wander(now);
        }

        bool Cheater(Chair c) => V.Cheating && c.Index >= 0 && c.Index == V.H.cheatSeat;

        static readonly int[] gentlemen = { 1, 7, 6, 4, 3, 1, 7, 5, 4, 1, 7 };
        static readonly int[] suits = { Cosmetics.BlackSuit, 3, Cosmetics.BlackSuit, 1, Cosmetics.WhiteJacket, Cosmetics.BlackSuit, 4 };
        static readonly int[] gowns = { 0x7a1230, 0x14407a, 0x0e5a48, 0x561c5e, 0xa8842e, 0x1c1c24, 0xc8beb0, 0xa82a4a };
        /// <summary>Gece kıyafetli misafir: beşte ikisi gece elbiseli, ötekiler takım elbiselidir.</summary>
        Folk Dressed(int face)
        {
            bool lady = face % 5 is 1 or 3;
            int style = lady ? 2 : gentlemen[face / 5 % gentlemen.Length], outfit = lady ? Cosmetics.BlackSuit : suits[face / 7 % suits.Length];
            int look = Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit), Cosmetics.Slot.Hair, lady ? 1 + face / 11 % 5 : 0);
            if (face % 3 == 0) look = Cosmetics.Set(look, lady ? Cosmetics.Slot.Necklace : Cosmetics.Slot.Watch, 1);
            var f = Folk.Create(palace.Live, style, look, face);
            if (f == null) return null;
            SalonDress.Formal(f.Frame);
            if (lady) f.Evening(gowns[face / 13 % gowns.Length]);
            return f;
        }

        void Settle(Chair c, int face)
        {
            var f = Dressed(face);
            if (f == null) return;
            c.W = new FolkWalker { Folk = f };
            Aside(c);
            SitNow(c);
        }

        void SitNow(Chair c)
        {
            c.Stage = Stage.Seated;
            c.W.Stop();
            c.W.At = c.At;
            c.W.Facing = Quaternion.Euler(0, c.Yaw, 0);
            c.W.Folk.Sitting = true;
            c.W.Folk.Hands = FolkHands.Table;
            for (int i = 0; i < 12; i++) c.W.Folk.Tick(.1f, 0);
            Begin(c);
        }

        // Yerine oturdu: önüne fişi ve içkisi gelir.
        void Begin(Chair c)
        {
            c.Until = Time.time + R(70, 200);
            c.NextMove = Time.time + R(.5f, 4);
            c.NextLook = 0;
            c.Stack = 2 + rng.Next(7);
            if (c.Body && !c.Machine) Chips(c);
            if (V.H.comps > 0 && (!c.Body || !c.Machine && rng.Next(3) == 0)) Pour(c);
        }

        static float Top(DecorBody b) => b.Item.id >= DecorShop.Slot ? b.Top + .008f : .772f;

        static readonly int[] chipTones = { 0x7c1018, 0x1f3f7a, 0x14603c, 0x16161a, 0xb8892f };
        void Chips(Chair c)
        {
            if (c.Chips) Destroy(c.Chips.gameObject);
            c.Chips = Root(c.Mark, "Fişler", P(0, Top(c.Body), .52f));
            // Uzayan yığın yanına yenisini açar.
            int left = c.Stack * 3;
            for (int s = 0; left > 0 && s < 8; s++)
            {
                int high = Mathf.Min(left, 5 + (s * 5 + c.Seat * 3) % 8);
                left -= high;
                for (int k = 0; k < high; k++) Disc(c.Chips, P(-.08f + s % 4 * .055f, .003f + k * .006f, s / 4 * .055f + s % 2 * .012f), .050f, .0054f, chipTones[(s + c.Seat + c.Body.Item.id) % 5]);
            }
            Weld(c.Chips, 0);
        }

        static Mesh stem;
        void Pour(Chair c)
        {
            float top = c.Body ? Top(c.Body) : 1.135f;
            var at = c.Body ? P(.27f, top, .45f) : P(.10f, top - .20f + .20f, .60f);
            if (V.H.comps == 1) { c.Drink = VenueProps.Put(rng.Next(2) == 0 ? VenueMenu.Coffee : VenueMenu.Tea, 2, c.Mark, at, rng.Next(360)); return; }
            // Kokteyl: ince ayaklı kadeh, renkli içki.
            c.Drink = Root(c.Mark, "Kokteyl", at);
            stem = stem ? stem : Turned(new Vector2(50, 142), new Vector2(47, 138), new Vector2(6, 92), new Vector2(4, 60), new Vector2(5, 8), new Vector2(34, 3), new Vector2(34, 0), new Vector2(0, 0));
            Put(c.Drink, "Kadeh", stem, Finish(0xdfe8f0, .95f, .1f));
            Disc(c.Drink, P(0, .135f, 0), .084f, .006f, new[] { 0xe8a030, 0x4a8ad8, 0xd03058, 0x3aa87a, 0xf0e2c0 }[rng.Next(5)]);
            Ball(c.Drink, P(.034f, .146f, 0), Vector3.one * .018f, 0xb01c28);
        }

        void Live(Chair c, float dt)
        {
            var f = c.W.Folk;
            switch (c.Stage)
            {
                case Stage.Turning:
                {
                    c.W.Speed = 0;
                    var want = Quaternion.Euler(0, c.Yaw, 0);
                    c.W.Turn(c.Yaw, dt, 260);
                    if (Quaternion.Angle(c.W.Facing, want) < 3 && !f.Sitting) { f.Sitting = true; c.Since = Time.time; }
                    if (!f.Sitting) break;
                    c.W.At = Vector3.Lerp(c.Side, c.At, Mathf.SmoothStep(0, 1, (Time.time - c.Since) / .75f));
                    if (Time.time < c.Since + .8f) break;
                    c.Stage = Stage.Seated;
                    f.Hands = FolkHands.Table;
                    Begin(c);
                    break;
                }
                case Stage.Rising:
                {
                    f.Sitting = false;
                    f.Hands = FolkHands.Swing;
                    f.Talking = false;
                    float t = (Time.time - c.Since) / .75f;
                    c.W.At = Vector3.Lerp(c.At, c.Side, Mathf.SmoothStep(0, 1, t));
                    if (t < 1) break;
                    var walker = c.W;
                    c.W = null;
                    Clear(c);
                    var r = new Roamer { W = walker, Left = rng.Next(3) - 1 };
                    roamers.Add(r);
                    Next(r);
                    return;
                }
                default: Play(c); break;
            }
            c.W.Pose(dt, c.Stage == Stage.Seated ? Every(c.At) : 1);
            if (c.Card) Flash(c);
        }

        void Rise(Chair c)
        {
            if (c.Drink) { Destroy(c.Drink.gameObject); c.Drink = null; }
            if (c.Card) { Destroy(c.Card.gameObject); c.Card = null; }
            c.W.Folk.Sip = -1;
            c.Stage = Stage.Rising;
            c.Since = Time.time;
        }

        // Masada ya da makinede geçen an: bakar, düşünür, sevinir, içkisini yudumlar.
        void Play(Chair c)
        {
            var f = c.W.Folk;
            float now = Time.time;
            bool cheats = Cheater(c);
            if (Scared)
            {
                f.Hands = FolkHands.Up;
                f.Bend = 12;
                f.Talking = false;
                f.Look = Threat;
                return;
            }
            f.Bend = 0;
            if (now > c.NextLook)
            {
                c.NextLook = now + R(1.2f, 4);
                double roll = rng.NextDouble();
                var cam = HouseMode.Eye.transform.position;
                if (c.Machine) f.Look = roll < .85 ? c.Body.transform.TransformPoint(P(R(-.1f, .1f), 1.25f, -.1f)) : f.Frame.TransformPoint(P(R(-2, 2), 1.2f, 1.4f));
                else if (!c.Body) f.Look = roll < .5 ? f.Frame.TransformPoint(P(R(-1.5f, 1.5f), 1.25f, 1.5f)) : f.Frame.TransformPoint(P(0, 1.1f, 2));
                // Hileci krupiyeyi ve güvenliği kollar.
                else if (cheats && roll < .5) f.Look = c.Body.transform.TransformPoint(P(0, 1.55f, 1));
                else f.Look = (cam - f.Frame.position).sqrMagnitude < 7 && roll < .35 ? cam : roll < .8 ? c.Body.transform.TransformPoint(P(R(-.4f, .4f), .8f, R(-.2f, .3f))) : f.Frame.TransformPoint(P(R(-2, 2), 1.2f, 2));
                f.Talking = !c.Machine && !cheats && rng.NextDouble() < .18;
            }
            if (now > c.NextMove && f.Sip < 0)
            {
                double roll = rng.NextDouble();
                if (cheats && roll < .42)
                {
                    f.Hands = FolkHands.Sleeve;
                    c.NextMove = now + R(1.5f, 2.3f);
                    if (!c.Card) c.Card = Soft(palace.Live, default, P(.050f, .002f, .074f), .001f, Finish(0xf8f4ea, .4f), "Yenden kart");
                }
                else if (c.Drink && roll > .86)
                {
                    f.Hands = FolkHands.Table;
                    f.Cup = c.Drink;
                    f.CupHome = c.Drink.position;
                    f.Sip = 0;
                    c.NextMove = now + 4.4f;
                }
                else
                {
                    f.Hands = c.Machine ? roll < .55 ? FolkHands.Table : roll < .82 ? FolkHands.Point : roll < .92 ? FolkHands.Chin : FolkHands.Fist
                        : roll < .58 ? FolkHands.Table : roll < .72 ? FolkHands.Point : roll < .86 ? FolkHands.Chin : roll < .93 ? FolkHands.Fist : FolkHands.Clap;
                    c.NextMove = now + (f.Hands is FolkHands.Table or FolkHands.Chin ? R(2, 6) : R(.8f, 1.7f));
                }
            }
            if (c.Chips && now > c.NextStack)
            {
                c.NextStack = now + (cheats ? 5 : R(9, 20));
                int old = c.Stack;
                // Hilecinin yığını götürdüğü parayla uzar; ötekilerinki inip çıkar.
                c.Stack = cheats ? Mathf.Min(24, Mathf.Max(c.Stack, 6 + (int)(V.H.cheatTook / 450))) : Mathf.Clamp(c.Stack + rng.Next(-2, 3), 1, 10);
                if (c.Stack != old && (c.At - eye).sqrMagnitude < 150) Chips(c);
            }
        }

        // Yenden masaya kayan kart: yalnız el manşetteyken görünür.
        void Flash(Chair c)
        {
            var hand = c.W.Folk.Bone("LeftHand");
            bool on = c.W.Folk.Hands == FolkHands.Sleeve && hand && !Scared;
            if (c.Card.gameObject.activeSelf != on) c.Card.gameObject.SetActive(on);
            if (!on) return;
            float k = Mathf.PingPong(Time.time * 1.3f, 1);
            c.Card.position = hand.position + c.Mark.rotation * P(.02f, .028f, Mathf.Lerp(-.05f, .05f, k));
            c.Card.rotation = c.Mark.rotation * Quaternion.Euler(-14, 12, 0);
        }

        // ---------- Dolaşanlar ----------

        static readonly Vector3[] approach = { P(42, 0, 28.6f), P(24, 0, 28), P(15.5f, 0, 26.2f), P(12.4f, 0, 14.4f), P(9, 0, 7.6f) };
        static Vector3 Way(int i, int side) => P(approach[i].x * side, 0, approach[i].z);

        void Wander(bool now)
        {
            bool open = V.HouseRuns;
            int waiting = 0;
            foreach (var c in all) if (c.Wanted && c.W == null && !c.Awaited) waiting++;
            int want = !open ? 0 : Mathf.Min(MostRoaming, 1 + V.Guests / 9 + Mathf.Min(3, waiting));
            if (!open) foreach (var r in roamers) if (!r.Leaving) Leave(r);
            if (roamers.Count >= want || !now && rng.Next(3) != 0) return;
            int face = rng.Next(100000), side = rng.Next(2) * 2 - 1;
            var spot = now ? Spot(out _) : default;
            // Kapıdan gelen, göze batmadan yolun başından yürür.
            int from = 0;
            if (!now) for (int i = 3; i > 0; i--) if (!Seen(Way(i, side))) { from = i; break; }
            if (now && Vector3.Distance(spot, eye) < 1.5f) return;
            var f = Dressed(face);
            if (f == null) return;
            var guest = new Roamer { W = new FolkWalker { Folk = f, Pace = R(1.05f, 1.35f) }, Left = 1 + rng.Next(3) };
            roamers.Add(guest);
            guest.W.At = now ? spot : Way(from, side);
            guest.W.Facing = Quaternion.Euler(0, now ? rng.Next(360) : -90 * side, 0);
            if (now) { guest.Until = Time.time + R(1, 9); guest.Yaw = guest.W.Facing.eulerAngles.y; guest.Stands = true; return; }
            Next(guest);
            for (int i = approach.Length - 1; i > from; i--) guest.W.Path.Insert(0, Way(i, side));
        }

        // Seyredilecek yer: bir masanın ya da süsün başı, havuzun kenarı, sahnenin önü.
        Vector3 Spot(out float yaw)
        {
            for (int i = 0; i < 14; i++)
            {
                Vector3 mid;
                float r;
                int pick = rng.Next(10);
                if (palace.Show && palace.Show.Playing && pick < 7) { mid = P(R(-5, 5), 0, Palace.Back - 2); r = R(4.8f, 7.5f); }
                else if (pick < 6 && palace.Bodies.Count > 0)
                {
                    var b = palace.Bodies[rng.Next(palace.Bodies.Count)];
                    if (b.Item.y > .1f || DecorShop.Items[b.Item.id].Mount != DecorMount.Floor) continue;
                    mid = P(b.Item.x, b.Item.level * Palace.Up, b.Item.z);
                    r = Mathf.Max(DecorShop.Items[b.Item.id].Wide, DecorShop.Items[b.Item.id].Deep) / 2 + R(.35f, .7f);
                }
                else if (pick < 8) { mid = Palace.Heart; r = R(2.7f, 3.3f); }
                else { mid = P(14.3f, 0, R(-18, -9.4f)); r = 1.9f; }
                float a = R(0, 2 * Mathf.PI);
                var at = mid + P(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r);
                if (!Nav.Free(at) || roamers.Exists(o => (o.W.At - at).sqrMagnitude < .8f) || (at - Flat(eye)).sqrMagnitude < 1.4f) continue;
                yaw = Mathf.Atan2(mid.x - at.x, mid.z - at.z) * Mathf.Rad2Deg;
                return at;
            }
            yaw = 180;
            return Nav.Nearest(P(R(-3, 3), 0, -7));
        }
        static Vector3 Flat(Vector3 p) => P(p.x, p.y > 5 ? Palace.Up : 0, p.z);

        void Next(Roamer r)
        {
            r.Stands = false;
            r.W.Folk.Hands = FolkHands.Swing;
            r.W.Folk.Talking = false;
            if (r.Left-- <= 0 && !Free(out r.Chair)) { Leave(r); return; }
            if (r.Chair == null && !Free(out r.Chair)) { var to = Spot(out r.Yaw); r.W.Go(Nav.Path(r.W.At, to)); return; }
            r.Chair.Awaited = true;
            Aside(r.Chair);
            r.W.Go(Nav.Path(r.W.At, r.Chair.Side));
        }

        // Boşalmış, dolması gereken en yakın yerlerden biri.
        bool Free(out Chair chair)
        {
            chair = null;
            foreach (var c in all) if (c.Wanted && c.W == null && !c.Awaited && (chair == null || rng.Next(3) == 0)) chair = c;
            return chair != null;
        }

        void Leave(Roamer r)
        {
            if (r.Chair != null) { r.Chair.Awaited = false; r.Chair = null; }
            r.Leaving = true;
            r.Stands = false;
            r.W.Folk.Hands = FolkHands.Swing;
            r.W.Folk.Talking = false;
            int side = rng.Next(2) * 2 - 1;
            r.W.Go(r.W.At.z > .2f ? new List<Vector3>() : Nav.Path(r.W.At, Way(4, side)));
            for (int i = 3; i >= 0; i--) r.W.Path.Add(Way(i, side));
        }

        void Roam(Roamer r, float dt)
        {
            var f = r.W.Folk;
            if (Scared && r.W.At.z < -.5f)
            {
                r.W.Speed = 0;
                f.Hands = FolkHands.Up;
                f.Look = Threat;
                r.W.Pose(dt, Every(r.W.At));
                return;
            }
            if (r.Chair != null && (!r.Chair.Wanted || r.Chair.W != null)) { r.Chair.Awaited = false; r.Chair = null; r.Left = Mathf.Max(1, r.Left); Next(r); }
            r.W.Move(dt, eye, walking);
            if (r.W.There)
            {
                if (r.Leaving) { r.W.Free(); roamers.Remove(r); return; }
                if (r.Chair != null)
                {
                    var c = r.Chair;
                    c.Awaited = false;
                    c.W = r.W;
                    c.Side = r.W.At;
                    c.Stage = Stage.Turning;
                    roamers.Remove(r);
                    return;
                }
                if (!r.Stands)
                {
                    r.Stands = true;
                    r.Until = Time.time + R(6, 16);
                    bool show = palace.Show && palace.Show.Playing && r.W.At.z < -18;
                    if (show) r.Until += 12;
                    f.Hands = show ? FolkHands.Clap : rng.Next(3) switch { 0 => FolkHands.Fold, 1 => FolkHands.Chin, _ => FolkHands.Swing };
                    f.Talking = !show && rng.Next(4) == 0;
                }
                r.W.Turn(r.Yaw, dt);
                f.Look = (HouseMode.Eye.transform.position - f.Frame.position).sqrMagnitude < 5 ? HouseMode.Eye.transform.position : f.Frame.TransformPoint(P(Mathf.Sin(Time.time * .4f + r.Yaw) * .8f, 1.3f, 2));
                if (Time.time > r.Until) Next(r);
            }
            else f.Look = null;
            r.W.Pose(dt, Every(r.W.At));
            Sun(f.Frame);
        }

        // ---------- Ses ----------

        void Hum(float dt)
        {
            float want = V.HouseRuns && !KiraathanePeople.Quiet ? Mathf.Clamp01(V.Guests / 60f) * .34f * KiraathanePeople.Volume : 0;
            if (palace.Show && palace.Show.Playing) want *= .45f;
            if (want > 0 && !hum.isPlaying) { hum.clip = Resources.Load<AudioClip>("Sounds/Ambience/kalabalik_dongu"); hum.volume = 0; hum.Play(); }
            hum.volume = Mathf.MoveTowards(hum.volume, want, dt * .2f);
            if (hum.volume <= 0 && want <= 0 && hum.isPlaying) hum.Stop();
        }

        // ---------- Denemeler ----------

        internal int Seated { get { int n = 0; foreach (var c in all) if (c.W != null) n++; return n; } }
        internal int Roaming => roamers.Count;
        internal bool Settled => Time.time > fresh;
        /// <summary>Hilecinin dünyadaki başı; görünmüyorsa null.</summary>
        internal Vector3? CheaterHead { get { foreach (var c in all) if (Cheater(c) && c.W != null) return c.W.Folk.HeadTop; return null; } }

        /// <summary>Verilen ışına en yakın oturan masa misafiri: kameradan birini işaretlemek için.</summary>
        internal bool Pointed(Ray ray, out DecorItem table, out int seat, out Vector3 head)
        {
            table = null; seat = -1; head = default;
            float near = .42f;
            foreach (var c in all)
            {
                if (c.W == null || c.Stage != Stage.Seated || !c.Body || c.Machine) continue;
                foreach (float down in new[] { .15f, .5f })
                {
                    var p = c.W.Folk.HeadTop + Vector3.down * down;
                    float off = Vector3.Cross(ray.direction, p - ray.origin).magnitude;
                    if (off >= near || Vector3.Dot(ray.direction, p - ray.origin) < 0) continue;
                    near = off;
                    (table, seat, head) = (c.Body.Item, c.Seat, c.W.Folk.HeadTop);
                }
            }
            return table != null;
        }

        /// <summary>Suçlanan ya da yakalanan misafir masadan kalkar.</summary>
        internal void Throw(DecorItem table, int seat)
        {
            if (!chairs.TryGetValue((table, seat), out var c) || c.W == null || c.Stage != Stage.Seated) return;
            c.Until = Time.time + 40;
            Rise(c);
        }
    }
}
