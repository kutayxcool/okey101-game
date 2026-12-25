using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Dükkândaki insanlar: müşteri kapıdan girip sandalyesine oturur, bekler, içer, konuşur, kalkar; işçiler ocakla
    // masalar arasında gidip gelir. Kararlar Venue'dedir; burası yalnızca onu görünür kılar.
    internal sealed partial class OwnLife : MonoBehaviour
    {
        enum Stage { Coming, Turning, Seated, Rising, Going }

        sealed class Walker
        {
            public Folk Folk;
            public List<Vector3> Path = new();
            public int Step;
            public float Pace = 1.2f, Speed, Patience;
            public bool There => Step >= Path.Count;
            public Vector3 At { get => Folk.Frame.localPosition; set => Folk.Frame.localPosition = value; }
            public void Go(List<Vector3> path) { Path = path; Step = 0; }
            public void Stop() { Path.Clear(); Step = 0; }
        }

        sealed class Visitor
        {
            public Walker W;
            public Guest Guest;
            public Party Party;
            public Stage Stage;
            public Transform Seat;          // masanın işaretlediği oturma yeri
            public float Since, Wait, NextSip, NextLook, TalkUntil;
            public Vector3 Side;            // sandalyenin yanı: buradan kayarak oturur
            public Balloon Balloon;
            public Setting Setting;
            public bool Angry;
            public float Smoke;             // nargile dumanının üfleneceği an
            int round = -1;                 // masaya konan son siparişin sırası
            public bool Drunk(Guest g) => round == g.Rounds;
            public void Mark(Guest g) => round = g.Rounds;
        }

        // Bir sandalyenin önündeki tabak, bardak ya da yanındaki nargile.
        sealed class Setting
        {
            public Transform Thing, Cup;
            public int Item, Level;
            public ParticleSystem Smoke;
        }

        sealed class Hand
        {
            public Walker W;
            public Worker Worker;
            public Transform Tray, Tool;
            public StaffTask Shown;
            public VenueTable Table;
            public Vector3 Goal;
            public float Yaw, Dwell;
            public int Load = -1;
            public bool Busy;
        }

        internal OwnShop Shop { get; private set; }
        Venue V => Shop.V;
        internal ShopNav Nav { get; private set; }
        readonly List<Visitor> visitors = new();
        readonly List<Hand> hands = new();
        readonly Dictionary<VenueTable, Setting[]> settings = new();
        readonly Dictionary<VenueTable, Transform> cash = new();
        System.Random rng;
        AudioSource hum, clink;
        bool near;
        float lastClock;
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        internal static OwnLife Begin(OwnShop shop)
        {
            var life = shop.gameObject.AddComponent<OwnLife>();
            life.Shop = shop;
            life.Nav = new ShopNav(shop);
            life.rng = new System.Random(shop.D.shop * 97 + 5);
            life.hum = KiraathanePeople.Source(Root(shop.Live, "Uğultu", new((shop.L + shop.R) / 2, 1.6f, -4.5f)).gameObject, 16);
            life.clink = KiraathanePeople.Source(Root(shop.Live, "Şıngırtı", new(shop.S + 3, 1.2f, -8.8f)).gameObject, 14);
            life.Rearrange();
            return life;
        }

        /// <summary>Kapıdan girmekte olan bir müşteri ve çalışanlar (denemeler).</summary>
        internal Transform Comer => visitors.Find(v => v.Stage == Stage.Coming && v.Wait <= 0 && v.W.Folk != null)?.W.Folk.Frame;
        internal List<Transform> Workers => hands.ConvertAll(h => h.W.Folk.Frame);

        /// <summary>Eşya yer değiştirdi: yollar yeniden çıkarılır, herkes yerine oturtulur.</summary>
        internal void Rearrange()
        {
            Nav.Rebuild();
            Clean();
        }

        void Clean()
        {
            foreach (var v in visitors) Drop(v);
            visitors.Clear();
            foreach (var h in hands) h.W.Folk?.Free();
            hands.Clear();
            foreach (var set in settings.Values) foreach (var s in set) Lift(s);
            settings.Clear();
            foreach (var t in cash.Values) if (t) Destroy(t.gameObject);
            cash.Clear();
            DropExtras();
        }

        void OnDisable() { if (Shop) Clean(); near = false; }

        DecorBody Body(VenueTable t) => t == null ? null : Shop.Bodies.Find(b => b.Item == t.Item);

        // ---------- Kare kare ----------

        void Update()
        {
            var eye = HouseMode.Eye;
            if (!eye || !Shop) return;
            var stand = Shop.transform.InverseTransformPoint(eye.transform.position);
            float far = (stand - new Vector3(0, 1.6f, -4)).magnitude;
            if (Shop.Cafe && Mathf.Abs(stand.x) < 40 && Mathf.Abs(stand.z) < 60) far = 0; // meydanın her yerinden görünür
            bool show = near ? far < 34 : far < 28;
            // Saat atladıysa (uyku, masa, yolculuk) kimse yürüyerek gelmez: herkes yerine kurulur.
            if (near && Mathf.Abs(V.D.clock - lastClock) > 4) Clean();
            lastClock = V.D.clock;
            if (show != near) { near = show; if (!near) Clean(); }
            hum.mute = clink.mute = KiraathanePeople.Quiet;
            if (!near) { if (hum.isPlaying) hum.Stop(); return; }
            if (HouseHud.Frozen) return;
            float dt = Time.deltaTime;
            Match();
            foreach (var v in visitors) Live(v, dt);
            visitors.RemoveAll(v => v.W.Folk == null);
            Crew(dt);
            Extras(dt);
            Soil(Soiled);
            Doors();
            Counters();
            Buzz();
        }

        /// <summary>Gol sevinci bu ana dek sürer.</summary>
        internal float Cheering;

        internal System.Action<Transform> Soiled;   // yere kir düştü: süpürme yeri bağlanır

        // Kapıya yaklaşanlar kanatları açar.
        void Doors()
        {
            var door = Shop.Door;
            if (!door) return;
            door.Walkers.Clear();
            void Near(Walker w) { if (w.Folk != null && w.Speed > .05f && Mathf.Abs(w.At.z) < 1.4f && Mathf.Abs(w.At.x - Shop.DoorX) < 1 && w.At.y < 1) door.Walkers.Add(w.Folk.Frame); }
            foreach (var v in visitors) Near(v.W);
            foreach (var h in hands) Near(h.W);
            foreach (var e in extras) Near(e.W);
            door.Walkers.AddRange(passing);
            passing.Clear();
        }

        // Kurye kendi başına yürür; kapıdan geçerken kanatları ona da açılır.
        readonly List<Transform> passing = new();
        internal void Pass(FolkWalker w) { if (w.Speed > .05f && Mathf.Abs(w.At.z) < 1.4f && Mathf.Abs(w.At.x - Shop.DoorX) < 1) passing.Add(w.Folk.Frame); }

        // Çekirdekteki partilerle görünenleri eşler.
        void Match()
        {
            foreach (var p in V.Parties)
            {
                int i = 0;
                foreach (var g in p.Guests)
                {
                    if (g.Step == GuestStep.Angry || p.Leaving || visitors.Exists(v => v.Guest == g)) { i++; continue; }
                    Arrive(p, g, i++);
                }
            }
            foreach (var v in visitors)
            {
                if (v.Stage is Stage.Going or Stage.Rising) continue;
                bool gone = v.Party.Leaving || !Contains(v.Party) || v.Guest.Step == GuestStep.Angry;
                if (gone) Leave(v);
            }
            // Masaların üstü: boşlar toplanınca kalkar, masada para kalır.
            foreach (var t in V.Tables)
            {
                if (settings.TryGetValue(t, out var set) && t.Guests == null && !t.Dirty)
                {
                    foreach (var s in set) Lift(s);
                    settings.Remove(t);
                }
                bool paid = t.Cash > 0;
                if (paid == cash.ContainsKey(t)) continue;
                if (!paid) { if (cash[t]) Destroy(cash[t].gameObject); cash.Remove(t); continue; }
                var body = Body(t);
                if (!body) continue;
                var bills = Root(body.transform, "Hesap", new(.06f, body.Top + .002f, -.03f));
                PlaceKit.Put(bills, "Tabak", TrayMesh, PlaceKit.Finish(0x6a4022, .5f), Vector3.zero).localScale = Vector3.one * .42f;
                for (int i = 0; i < 3; i++) Box(bills, new(.004f * i, .006f + i * .0025f, .003f * i), new(.11f, .0016f, .052f), i == 1 ? 0x8a5a9a : 0x4a8a6a).localEulerAngles = new(0, 14 * i - 10, 0);
                for (int i = 0; i < 3; i++) Disc(bills, new(-.03f + i * .018f, .010f + i * .002f, .028f), .02f, .002f, 0xd8b050);
                cash[t] = bills;
            }
            var gone2 = new List<VenueTable>();
            foreach (var t in settings.Keys) if (!Contains(t)) gone2.Add(t);
            foreach (var t in gone2) { foreach (var s in settings[t]) Lift(s); settings.Remove(t); }
        }

        static Mesh TrayMesh => OwnShop.TrayMesh;
        bool Contains(Party p) { foreach (var q in V.Parties) if (q == p) return true; return false; }
        bool Contains(VenueTable t) { foreach (var q in V.Tables) if (q == t) return true; return false; }

        // ---------- Müşteri ----------

        // Kadın karakterlerin saçı yalnız uyduğu modelde (CharacterSetup.Styles sırasıyla 2) kullanılır.
        internal static (int style, int look) Looks(int face)
        {
            int style = face % 8, outfit = face / 8 % 6;
            int hair = style == 2 && face / 48 % 3 != 0 || face % 23 == 5 ? 1 + face / 7 % 5 : 0;
            if (hair > 0) style = 2;
            return (style, Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit), Cosmetics.Slot.Hair, hair));
        }

        void Arrive(Party p, Guest g, int order)
        {
            var body = Body(p.Table);
            if (!body || g.Seat >= body.Chairs.Count) return;
            var (style, look) = Looks(g.Face);
            var folk = Folk.Create(Shop.Live, style, look, g.Face);
            if (folk == null) return;
            var v = new Visitor { W = new Walker { Folk = folk }, Guest = g, Party = p, Seat = body.Chairs[g.Seat], NextSip = Time.time + R(1, 4) };
            visitors.Add(v);
            var seat = SeatAt(v);
            var right = Quaternion.Euler(0, SeatYaw(v), 0) * Vector3.right;
            Vector3 a = seat + right * .50f, b = seat - right * .50f;
            v.Side = Nav.Free(b) && (!Nav.Free(a) || (g.Seat & 1) == 0) ? b : a;
            float left = (p.Arrives - V.D.clock) / CareerMode.MinutesPerSecond;
            if (g.Step != GuestStep.Walking || left < 5) { SitNow(v); return; }
            float end = p.Id % 2 == 0 ? 1 : -1;
            if (Shop.Cafe) { Stroll(v, end, left, order); return; }
            var from = new Vector3(end * R(8.4f, 9.4f), 0, R(.7f, 1.4f)) + new Vector3(end * order * .55f, 0, order % 2 * .4f - .2f);
            v.W.At = from;
            v.W.Folk.Frame.localRotation = Quaternion.Euler(0, -90 * end, 0);
            v.Wait = order * .35f;
            v.W.Go(Nav.Path(from, v.Side));
            v.W.Pace = Mathf.Clamp(ShopNav.Length(from, v.W.Path) / Mathf.Max(3, left - v.Wait), 1.15f, 1.75f);
        }

        // Meydandan gelen müşteri: vaktine göre uzaktan, yan sokakların ağzından yürür.
        const float Lane = 8.6f, Mouth = 24.5f;
        void Stroll(Visitor v, float end, float left, int order)
        {
            var gate = new Vector3(end * 10.8f, 0, Lane - order * .3f);
            var path = Nav.Path(gate, v.Side);
            v.Wait = order * .35f;
            float near = ShopNav.Length(gate, path), far = Mathf.Clamp((left - v.Wait) * 1.45f - near, .5f, Mouth - 10.8f);
            var from = gate + new Vector3(end * (far + order * .5f), 0, order % 2 * .4f);
            path.Insert(0, gate);
            v.W.At = from;
            v.W.Folk.Frame.localRotation = Quaternion.Euler(0, -90 * end, 0);
            v.W.Go(path);
            v.W.Pace = Mathf.Clamp((near + far) / Mathf.Max(3, left - v.Wait), 1.15f, 1.75f);
        }

        // Dükkândan çıkanın kaybolacağı yer.
        List<Vector3> Away(Vector3 at, float end)
        {
            if (!Shop.Cafe) return Nav.Path(at, new(end * 9.6f, 0, R(.7f, 1.5f)));
            var gate = new Vector3(end * 10.8f, 0, Lane - R(0, .7f));
            var path = Nav.Path(at, gate);
            path.Add(new Vector3(end * Mouth, 0, Lane + R(-.8f, .6f)));
            return path;
        }

        Vector3 SeatAt(Visitor v)
        {
            var p = Shop.transform.InverseTransformPoint(v.Seat.position);
            return new(p.x, p.y, p.z);
        }
        float SeatYaw(Visitor v) => (Quaternion.Inverse(Shop.transform.rotation) * v.Seat.rotation).eulerAngles.y;

        void SitNow(Visitor v)
        {
            v.Stage = Stage.Seated;
            v.Since = Time.time;
            v.W.Stop();
            v.W.At = SeatAt(v);
            v.W.Folk.Frame.localRotation = Quaternion.Euler(0, SeatYaw(v), 0);
            v.W.Folk.Sitting = true;
            v.W.Folk.Hands = FolkHands.Table;
            for (int i = 0; i < 12; i++) v.W.Folk.Tick(.1f, 0);
        }

        void Leave(Visitor v)
        {
            v.Angry = v.Guest.Step == GuestStep.Angry;
            v.Balloon?.Free();
            v.Balloon = v.Angry && v.Stage == Stage.Seated ? Balloon.Make(Shop.Live, -1) : null;
            if (v.Setting != null && v.Setting.Cup && v.W.Folk.Sip >= 0) { v.Setting.Cup.position = v.W.Folk.CupHome; v.Setting.Cup.localRotation = Quaternion.identity; }
            v.W.Folk.Sip = -1;
            v.W.Folk.Cup = null;
            if (v.Setting != null) Fill(v, v.Setting.Item, 0);
            if (v.Stage is Stage.Coming) { Walk(v); return; }
            v.Stage = Stage.Rising;
            v.Since = Time.time + (v.Angry ? 0 : (v.Guest.Seat % 4) * .4f);
        }

        void Walk(Visitor v)
        {
            v.Stage = Stage.Going;
            v.W.Folk.Sitting = false;
            v.W.Folk.Hands = FolkHands.Swing;
            float end = v.Guest.Face % 2 == 0 ? 1 : -1;
            v.W.Pace = v.Angry ? 1.75f : R(1.15f, 1.35f);
            v.W.Go(Away(v.W.At, end));
        }

        void Drop(Visitor v)
        {
            v.Balloon?.Free();
            v.W.Folk?.Free();
            v.W.Folk = null;
        }

        void Live(Visitor v, float dt)
        {
            var f = v.W.Folk;
            switch (v.Stage)
            {
                case Stage.Coming:
                    if (v.Wait > 0) { v.Wait -= dt; break; }
                    f.Look = null;
                    Move(v.W, dt);
                    if (v.W.There) { v.Stage = Stage.Turning; v.Since = Time.time; }
                    break;
                case Stage.Turning:
                {
                    v.W.Speed = 0;
                    var want = Quaternion.Euler(0, SeatYaw(v), 0);
                    f.Frame.localRotation = Quaternion.RotateTowards(f.Frame.localRotation, want, dt * 260);
                    if (Quaternion.Angle(f.Frame.localRotation, want) < 3 && !f.Sitting) { f.Sitting = true; v.Since = Time.time; }
                    if (!f.Sitting) break;
                    v.W.At = Vector3.Lerp(v.Side, SeatAt(v), Mathf.SmoothStep(0, 1, (Time.time - v.Since) / .75f));
                    if (Time.time < v.Since + .8f) break;
                    v.Stage = Stage.Seated;
                    f.Hands = FolkHands.Table;
                    break;
                }
                case Stage.Seated: Sit(v, dt); break;
                case Stage.Rising:
                {
                    if (Time.time < v.Since) break;
                    f.Sitting = false;
                    f.Hands = FolkHands.Swing;
                    f.Talking = false;
                    float t = (Time.time - v.Since) / .75f;
                    v.W.At = Vector3.Lerp(SeatAt(v), v.Side, Mathf.SmoothStep(0, 1, t));
                    if (t >= 1) Walk(v);
                    break;
                }
                default:
                    Move(v.W, dt);
                    if (v.W.There) { Drop(v); return; }
                    break;
            }
            f.Tick(dt, v.W.Speed);
            Shop.Sun(f.Frame);
            v.Balloon?.Tick(f.HeadTop + Vector3.up * .20f, v.Guest, V);
            if (v.Stage == Stage.Going && v.Balloon != null && (v.W.At - v.Side).sqrMagnitude > 12) { v.Balloon.Free(); v.Balloon = null; }
        }

        void Sit(Visitor v, float dt)
        {
            var f = v.W.Folk;
            var g = v.Guest;
            v.W.Speed = 0;
            float now = Time.time;
            if (v.Party.Fighting && v.Party.Guests.Count > 1 && (g == v.Party.Guests[0] || g == v.Party.Guests[1]))
            {
                // Kavga: ikisi ayağa kalkar, birbirine döner.
                var other = visitors.Find(o => o.Party == v.Party && o.Guest == v.Party.Guests[g == v.Party.Guests[0] ? 1 : 0]);
                f.Sitting = false;
                f.Hands = (int)(now * .6f + g.Face) % 2 == 0 ? FolkHands.Fist : FolkHands.Shove;
                f.Talking = true;
                v.W.At = Vector3.MoveTowards(v.W.At, v.Side, dt * .8f);
                if (other != null)
                {
                    var d = other.W.At - v.W.At;
                    d.y = 0;
                    if (d.sqrMagnitude > .01f) f.Frame.localRotation = Quaternion.Slerp(f.Frame.localRotation, Quaternion.LookRotation(d), dt * 6);
                    f.Look = other.W.Folk.HeadTop - Vector3.up * .15f;
                }
                return;
            }
            if (!f.Sitting) { f.Sitting = true; f.Hands = FolkHands.Table; }
            v.W.At = Vector3.MoveTowards(v.W.At, SeatAt(v), dt * .8f);
            f.Frame.localRotation = Quaternion.Slerp(f.Frame.localRotation, Quaternion.Euler(0, SeatYaw(v), 0), dt * 6);

            // Sipariş balonu.
            bool waits = g.Waits;
            if (waits && v.Balloon == null) v.Balloon = Balloon.Make(Shop.Live, g.Item);
            else if (!waits && v.Balloon != null) { v.Balloon.Free(); v.Balloon = null; }

            // Önündeki.
            if (g.Step == GuestStep.Having)
            {
                if (v.Setting == null || !v.Drunk(g)) { Fill(v, g.Item, 2); v.Mark(g); Clink(); }
                float part = Mathf.InverseLerp(g.Since, g.Until, V.D.clock);
                if (part > .55f && v.Setting.Level == 2 && f.Sip < 0) Fill(v, g.Item, 1);
            }
            else if (v.Setting != null && v.Setting.Level > 0 && f.Sip < 0) Fill(v, v.Setting.Item, 0);

            // Yudum.
            if (g.Step == GuestStep.Having && f.Sip < 0 && now > v.NextSip && v.Setting != null)
            {
                v.NextSip = now + R(5, 10);
                bool pipe = g.Item == VenueMenu.Hookah;
                bool food = VenueMenu.All[g.Item].At is Station.Kitchen or Station.Spit or Station.Case or Station.Sweets or Station.Oven or Station.Grill;
                f.Eating = food || pipe;
                f.Cup = food || pipe ? null : v.Setting.Cup;
                f.CupHome = f.Cup ? f.Cup.position : v.Setting.Thing.position + Vector3.up * (pipe ? .55f : .02f);
                f.Sip = 0;
                if (pipe && v.Setting.Smoke) v.Smoke = now + 2.6f;
            }
            if (v.Smoke > 0 && now > v.Smoke && v.Setting != null && v.Setting.Smoke)
            {
                v.Setting.Smoke.transform.position = f.Mouth;
                v.Setting.Smoke.Emit(14);
                v.Smoke = 0;
            }

            // Sohbet ve bakış.
            if (now > v.NextLook)
            {
                v.NextLook = now + R(1.6f, 4.5f);
                double roll = rng.NextDouble();
                var eye = HouseMode.Eye.transform.position;
                bool close = (eye - f.Frame.position).sqrMagnitude < 9;
                var friend = visitors.Find(o => o != v && o.Party == v.Party && o.Stage == Stage.Seated && rng.Next(2) == 0) ?? visitors.Find(o => o != v && o.Party == v.Party && o.Stage == Stage.Seated);
                f.Talking = false;
                f.Hands = FolkHands.Table;
                if (close && roll < (waits ? .7 : .35)) f.Look = eye;
                else if (waits && Impatient(g) && roll < .8) { f.Look = Shop.transform.TransformPoint(new(Shop.S + 3, 1.4f, -9)); if (roll < .3) f.Hands = FolkHands.Point; }
                else if (Shop.Match && !Shop.Dark && (V.Trouble == VenueTrouble.Derby || V.Airing != null) && roll < .8 && Shop.ScreenFor(f.Frame.position) is { } screen)
                {
                    f.Look = screen.transform.position;
                    if (Time.time < Cheering) { f.Hands = g.Face % 3 == 0 ? FolkHands.Point : FolkHands.Fist; f.Talking = true; }
                }
                else if (friend != null && roll < .85)
                {
                    f.Look = friend.W.Folk.HeadTop - Vector3.up * .15f;
                    if (roll < .5 && !visitors.Exists(o => o.Party == v.Party && o.W.Folk.Talking)) { f.Talking = true; if (roll < .22) f.Hands = FolkHands.Point; }
                }
                else f.Look = v.Setting != null ? v.Setting.Thing.position : Shop.transform.TransformPoint(new(R(Shop.S, Shop.R), 1.3f, R(-8, -1)));
            }
        }

        bool Impatient(Guest g) => (g.Until - V.D.clock) / Mathf.Max(.1f, g.Patience) < .45f;

        internal void Clink(AudioClip clip = null)
        {
            if (KiraathanePeople.Quiet) return;
            if (!clip) clip = SoundBank.Pick("Sounds/Ambience", "cay_");
            if (clip) clink.PlayOneShot(clip, .30f * KiraathanePeople.Volume);
        }

        // ---------- Masa üstü ----------

        void Fill(Visitor v, int item, int level)
        {
            var body = Body(v.Party.Table);
            if (!body) return;
            if (!settings.TryGetValue(v.Party.Table, out var set)) settings[v.Party.Table] = set = new Setting[4];
            var s = set[v.Guest.Seat];
            if (s != null && s.Item == item && s.Level == level) { v.Setting = s; return; }
            var smoke = s?.Smoke;
            if (s != null) { if (s.Thing) Destroy(s.Thing.gameObject); }
            set[v.Guest.Seat] = s = v.Setting = new Setting { Item = item, Level = level };
            var turn = Quaternion.Euler(0, v.Guest.Seat * 90, 0);
            bool pipe = item == VenueMenu.Hookah;
            var at = pipe ? turn * new Vector3(.40f, 0, .62f) : turn * new Vector3(-.10f, 0, .275f) + Vector3.up * body.Top;
            s.Thing = VenueProps.Put(item, level, body.transform, at, v.Guest.Seat * 90 + 180);
            StreetBuilder.SetLayer(s.Thing, body.gameObject.layer);
            s.Cup = s.Thing.Find("El");
            if (!pipe) { if (smoke) Destroy(smoke.gameObject); return; }
            s.Smoke = smoke ? smoke : HouseVices.Smoke(Shop.Live, Vector3.zero, 0);
        }

        static void Lift(Setting s)
        {
            if (s == null) return;
            if (s.Thing) Destroy(s.Thing.gameObject);
            if (s.Smoke) Destroy(s.Smoke.gameObject);
        }

        // Tezgâhta hazır bekleyenler ve demliğin buharı.
        readonly int[] shown = new int[VenueMenu.Count];
        readonly List<Transform> ready = new();
        float menuAt;
        void Counters()
        {
            bool changed = false;
            for (int i = 0; i < shown.Length; i++) if (shown[i] != V.Ready[i]) { shown[i] = V.Ready[i]; changed = true; }
            if (changed)
            {
                foreach (var t in ready) if (t) Destroy(t.gameObject);
                ready.Clear();
                int n = 0;
                for (int i = 0; i < shown.Length; i++)
                    for (int k = 0; k < shown[i] && n < 12; k++, n++)
                        if (i != VenueMenu.Hookah) ready.Add(VenueProps.Put(i, 2, Shop.Live, new(Shop.S + 2.55f + n % 6 * .29f, OwnShop.BarTop + .012f, -8.68f - n / 6 * .24f), 0));
            }
            if (Time.time > menuAt) { menuAt = Time.time + .5f; Shop.RefreshMenu(); }
            if (Shop.Steam)
            {
                var emission = Shop.Steam.emission;
                emission.rateOverTime = V.Brewing ? 26 : V.PotReady && !V.PotStale ? 7 : 0;
            }
        }

        // Uğultu içerideki kişi sayısıyla açılır.
        void Buzz()
        {
            int n = 0;
            foreach (var v in visitors) if (v.Stage == Stage.Seated) n++;
            float want = KiraathanePeople.Quiet ? 0 : Mathf.Clamp01(n / 14f) * .34f * KiraathanePeople.Volume;
            if (want > 0 && !hum.isPlaying)
            {
                hum.clip = Resources.Load<AudioClip>("Sounds/Ambience/kahvehane_dongu");
                hum.loop = true;
                hum.volume = 0;
                hum.Play();
            }
            hum.volume = Mathf.MoveTowards(hum.volume, want, Time.deltaTime * .2f);
            if (hum.volume <= 0 && want <= 0 && hum.isPlaying) hum.Stop();
        }

        // ---------- Yürüyüş ----------

        void Move(Walker w, float dt)
        {
            if (w.There) { w.Speed = 0; return; }
            var at = w.At;
            var to = w.Path[w.Step] - at;
            float left = to.magnitude;
            if (left < .05f) { w.Step++; if (w.There) w.Speed = 0; return; }
            var dir = to / left;
            var flat = new Vector3(dir.x, 0, dir.z);
            float pace = w.Pace;
            // Önünde oyuncu varsa bekler, biri varsa yavaşlar.
            var player = Shop.transform.InverseTransformPoint(HouseMode.Eye.transform.position);
            player.y -= 1.62f;
            if (Ahead(at, flat, player, .75f)) { w.Patience += dt; if (w.Patience < 2.5f) pace = 0; } else w.Patience = Mathf.Max(0, w.Patience - dt);
            if (pace > 0) foreach (var o in visitors) if (o.W != w && o.W.Folk != null && o.Stage is Stage.Coming or Stage.Going && Ahead(at, flat, o.W.At, .5f)) { pace *= .45f; break; }
            var frame = w.Folk.Frame;
            if (flat.sqrMagnitude > .001f)
            {
                var want = Quaternion.LookRotation(flat);
                float off = Quaternion.Angle(frame.localRotation, want);
                frame.localRotation = Quaternion.RotateTowards(frame.localRotation, want, dt * Mathf.Max(200, off * 6));
                if (off > 70) pace *= .25f;
            }
            w.Speed = Mathf.MoveTowards(w.Speed, pace, dt * 5);
            float go = Mathf.Min(left, w.Speed * dt);
            w.At = at + dir * go;
            if (go >= left - .001f) w.Step++;
        }

        static bool Ahead(Vector3 at, Vector3 dir, Vector3 other, float reach)
        {
            var d = other - at;
            if (Mathf.Abs(d.y) > 1.2f) return false;
            d.y = 0;
            float n = d.magnitude;
            return n < reach && n > .01f && Vector3.Dot(d / n, dir) > .55f;
        }
    }
}
