using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // İşçiler ve kapıdan gelen beklenmedik misafirler (zabıta, veresiyeci, haraççılar).
    internal sealed partial class OwnLife
    {
        // ---------- İşçiler ----------

        static int Suit(StaffJob job, int style) => Cosmetics.Set(0, Cosmetics.Slot.Outfit, job == StaffJob.Manager ? 3 : Cosmetics.WhiteJacket);

        /// <summary>Çalışanın gövdesi: çırak işlerinde genç yüzler, ustalık isteyenlerde daha yaşlılar; kadınsa saç rengi.</summary>
        internal static (int style, int hair, int face) Body(WorkerData w)
        {
            int face = Mathf.Abs(w.face * 7 + w.name.GetHashCode() % 97);
            if (VenueStaff.Girl(w.name)) return (0, 1 + face % 5, face);
            int[] from = (StaffJob)w.job switch
            {
                StaffJob.Cook => new[] { 5, 3, 7 }, StaffJob.Hearth => new[] { 3, 7, 0, 2 }, StaffJob.Manager => new[] { 3, 5, 6 }, StaffJob.Host => new[] { 3, 6 },
                StaffJob.Guard or StaffJob.Lookout => new[] { 3, 7, 5 },
                _ => new[] { 2, 7, 3 }
            };
            return (from[face % from.Length], 0, face);
        }

        void Crew(float dt)
        {
            foreach (var w in V.Crew) if (w.Job is not (StaffJob.Dealer or StaffJob.Lookout or StaffJob.Courier) && !hands.Exists(h => h.Worker == w)) Hire(w); // krupiye ve gözcü OwnDen'de, kurye OwnPost'tadır
            for (int i = hands.Count - 1; i >= 0; i--)
            {
                var h = hands[i];
                bool stays = false;
                foreach (var w in V.Crew) stays |= w == h.Worker;
                if (!stays) { h.W.Folk?.Free(); hands.RemoveAt(i); continue; }
                Work(h, dt);
            }
        }

        void Hire(Worker w)
        {
            var (style, hair, face) = Body(w.Data);
            var folk = Folk.Create(Shop.Live, style, Cosmetics.Set(Suit(w.Job, style), Cosmetics.Slot.Hair, hair), face);
            if (folk == null) return;
            var h = new Hand { W = new Walker { Folk = folk }, Worker = w };
            hands.Add(h);
            Dress(h);
            (h.Goal, h.Yaw) = Post(h);
            h.W.At = h.Goal;
            folk.Frame.localRotation = Quaternion.Euler(0, h.Yaw, 0);
            Speak(h);
        }

        // İşçiye bakınca adı ve işi okunur.
        void Speak(Hand h)
        {
            var hit = h.W.Folk.Frame.gameObject.AddComponent<CapsuleCollider>();
            hit.isTrigger = true;
            hit.center = new Vector3(0, .95f, 0);
            hit.height = 1.9f;
            hit.radius = .26f;
            var say = h.W.Folk.Frame.gameObject.AddComponent<HouseInteractable>();
            say.DynamicPrompt = () => $"{h.Worker.Data.name} · {VenueStaff.LevelNames[h.Worker.Data.Level]} {VenueStaff.JobNames[h.Worker.Data.job].ToLower(new System.Globalization.CultureInfo("tr-TR"))}";
        }

        /// <summary>Kıyafet biçimi ya da rengi değişti.</summary>
        internal void Redress() { foreach (var h in hands) Dress(h); }

        void Dress(Hand h)
        {
            if (h.Worker.Job == StaffJob.Manager) return; // müdür takım elbise giyer
            h.W.Folk.Uniform(Shop.D.decor.style[(int)DecorFace.Uniform], Shop.Cloth, Shop.Trim);
        }

        // İşi yokken durduğu yer.
        (Vector3, float) Post(Hand h)
        {
            var s = Shop;
            int twin = 0;
            foreach (var o in hands) { if (o == h) break; if (o.Worker.Data.job == h.Worker.Data.job) twin++; }
            return h.Worker.Job switch
            {
                StaffJob.Hearth => (new(s.S + 2.1f + twin * .8f, 0, -10.05f), 0),
                StaffJob.Cook => s.Cafe ? (new(2.9f + twin * .85f, 0, -10.2f), 180) : (new(Mathf.Min(s.R - .7f, s.S + 5.3f + twin * .8f), 0, -10.05f), 0),
                StaffJob.Waiter => (new(s.S + 2.1f + twin * .85f, 0, -7.82f), 0),
                StaffJob.Cashier => (new(s.Till.Stand.x + twin * .7f, 0, s.Till.Stand.z), 0),
                StaffJob.Cleaner => (new(s.R - 1.95f - twin * .7f, 0, -7.75f), 0),
                _ => (new(s.DoorX - 1.35f, 0, -1.75f), 0)
            };
        }

        void Work(Hand h, float dt)
        {
            var w = h.Worker;
            var f = h.W.Folk;
            if (w.Task != h.Shown || w.Table != h.Table)
            {
                h.Shown = w.Task;
                h.Table = w.Table;
                h.Busy = false;
                Begin(h);
            }
            Move(h.W, dt);
            if (h.W.There)
            {
                f.Frame.localRotation = Quaternion.RotateTowards(f.Frame.localRotation, Quaternion.Euler(0, h.Yaw, 0), dt * 240);
                if (!h.Busy) { h.Busy = true; Arrived(h); }
            }
            Tools(h);
            f.Look = w.Task == StaffTask.Idle && (HouseMode.Eye.transform.position - f.Frame.position).sqrMagnitude < 6 ? HouseMode.Eye.transform.position
                : h.W.There && w.Task is StaffTask.Clear or StaffTask.Make or StaffTask.Brew ? f.Frame.TransformPoint(new(0, .95f, .6f)) : null;
            f.Talking = w.Job == StaffJob.Manager && w.Task == StaffTask.Calm;
            f.Tick(dt, h.W.Speed);
            Shop.Sun(f.Frame);
        }

        // Yeni iş: nereye gidecek, ne taşıyacak.
        void Begin(Hand h)
        {
            var w = h.Worker;
            var f = h.W.Folk;
            f.Hands = FolkHands.Swing;
            f.Bend = 0;
            float seconds = Mathf.Max(.5f, (w.Until - V.D.clock) / CareerMode.MinutesPerSecond);
            switch (w.Task)
            {
                case StaffTask.Idle:
                    Load(h, null);
                    (h.Goal, h.Yaw) = Post(h);
                    if (h.Worker.Job == StaffJob.Waiter) h.Yaw = 0;
                    if ((h.W.At - h.Goal).sqrMagnitude < .04f) { h.W.Stop(); return; }
                    h.W.Pace = 1.3f;
                    h.W.Go(Nav.Path(h.W.At, h.Goal));
                    return;
                case StaffTask.Brew: Send(h, Shop.Kettle.Stand, 180, seconds * .5f); return;
                case StaffTask.Make:
                    var post = Shop.Posts[w.Item];
                    if (post == null) return;
                    Send(h, post.Stand, post.Yaw, seconds * .45f);
                    return;
                case StaffTask.Carry:
                {
                    var items = new List<int>();
                    foreach (var g in w.For) if (g.Item >= 0) items.Add(g.Item);
                    // Tezgâhın önünden alıp masaya yürür.
                    var pass = new Vector3(Shop.S + 3.2f, 0, -7.86f);
                    var to = Beside(w.Table, pass, out float yaw);
                    var path = (h.W.At - pass).sqrMagnitude < .5f ? new List<Vector3>() : Nav.Path(h.W.At, pass);
                    var rest = Nav.Path(pass, to);
                    path.AddRange(rest);
                    h.Yaw = yaw;
                    h.Goal = to;
                    h.W.Go(path);
                    h.W.Pace = Mathf.Clamp(ShopNav.Length(h.W.At, path) / Mathf.Max(1, seconds - .4f), 1.25f, 2.5f);
                    Load(h, items);
                    return;
                }
                case StaffTask.Clear: Send(h, Beside(w.Table, h.W.At, out float turn), turn, seconds * .4f); return;
                case StaffTask.Sweep:
                {
                    var spot = Dirt.Count > 0 ? Dirt[rng.Next(Dirt.Count)].localPosition : new Vector3(R(Shop.L + 1, Shop.R - 2), 0, R(-7, -1.5f));
                    var at = Nav.Nearest(spot + new Vector3(.35f, 0, .35f));
                    var d = spot - at;
                    Send(h, at, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, seconds * .4f);
                    return;
                }
                case StaffTask.Calm:
                {
                    VenueTable table = null;
                    foreach (var p in V.Parties) if (p.Fighting) table = p.Table;
                    if (table != null) Send(h, Beside(table, h.W.At, out float face), face, seconds * .5f);
                    return;
                }
            }
        }

        void Send(Hand h, Vector3 to, float yaw, float seconds)
        {
            h.Goal = to;
            h.Yaw = yaw;
            if ((h.W.At - to).sqrMagnitude < .03f) { h.W.Stop(); return; }
            var path = Nav.Path(h.W.At, to);
            h.W.Go(path);
            h.W.Pace = Mathf.Clamp(ShopNav.Length(h.W.At, path) / Mathf.Max(.6f, seconds), 1.2f, 2.4f);
        }

        // Masanın iki sandalye arasındaki köşesi: ayakta oradan servis yapılır.
        Vector3 Beside(VenueTable t, Vector3 from, out float yaw)
        {
            var body = Body(t);
            yaw = 0;
            if (!body) return from;
            var center = new Vector3(body.Item.x, DecorPlan.Height(body.Item.level), body.Item.z);
            var best = center;
            float near = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                var p = center + Quaternion.Euler(0, body.Item.yaw + 45 + i * 90, 0) * new Vector3(0, 0, .92f);
                float d = (p - from).sqrMagnitude + (Nav.Free(p) ? 0 : 100);
                if (d < near) { near = d; best = p; }
            }
            var look = center - best;
            yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
            return best;
        }

        void Arrived(Hand h)
        {
            var f = h.W.Folk;
            switch (h.Worker.Task)
            {
                case StaffTask.Brew:
                case StaffTask.Make: f.Hands = FolkHands.Work; f.Bend = 8; break;
                case StaffTask.Clear: f.Hands = FolkHands.Work; f.Bend = 18; break;
                case StaffTask.Sweep: f.Hands = FolkHands.Broom; f.Bend = 10; break;
                case StaffTask.Calm: f.Hands = FolkHands.Shove; break;
                case StaffTask.Idle: f.Hands = h.Worker.Job is StaffJob.Manager or StaffJob.Waiter ? FolkHands.Fold : h.Worker.Job == StaffJob.Cashier ? FolkHands.Work : FolkHands.Swing; break;
            }
        }

        // Tepsi, süpürge ve bez.
        void Load(Hand h, List<int> items)
        {
            if (h.Tray) Destroy(h.Tray.gameObject);
            h.Tray = null;
            if (items == null) return;
            h.Tray = Tray(h.W.Folk.Frame, items);
            h.Tray.localPosition = h.W.Folk.TrayAt;
            h.W.Folk.Hands = FolkHands.Tray;
        }

        /// <summary>Üstünde siparişler duran tepsi.</summary>
        internal static Transform Tray(Transform parent, IReadOnlyList<int> items)
        {
            var t = Root(parent, "Tepsi");
            PlaceKit.Put(t, "Tepsi", TrayMesh, PlaceKit.Finish(0xc4cad0, .8f, .5f), Vector3.zero);
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == VenueMenu.Hookah) { VenueProps.Put(items[i], 2, t, new(0, .006f, 0)).localScale = Vector3.one * .7f; continue; }
                float a = i * 2 * Mathf.PI / Mathf.Max(1, items.Count) + .4f, r = items.Count == 1 ? 0 : .085f;
                VenueProps.Put(items[i], 2, t, new(Mathf.Sin(a) * r, .006f, Mathf.Cos(a) * r), i * 40).localScale = Vector3.one * .86f;
            }
            return t;
        }

        void Tools(Hand h)
        {
            bool sweeps = h.Worker.Task == StaffTask.Sweep;
            if (sweeps && !h.Tool) h.Tool = Broom(h.W.Folk.Frame);
            else if (!sweeps && h.Tool) { Destroy(h.Tool.gameObject); h.Tool = null; }
            if (!h.Tool) return;
            bool works = h.W.Folk.Hands == FolkHands.Broom;
            float sway = works ? Mathf.Sin((Time.time + h.Worker.Data.face) * 3.1f) : 0;
            var top = new Vector3(.12f, 1.36f, .18f);
            var foot = works ? new Vector3(-.10f + .30f * sway, .03f, .62f) : new Vector3(.20f, .35f, .40f);
            h.Tool.localPosition = foot;
            h.Tool.localRotation = Quaternion.FromToRotation(Vector3.up, top - foot);
            if (!works) h.W.Folk.Hands = FolkHands.Broom;
        }

        internal static Transform Broom(Transform parent)
        {
            var t = Root(parent, "Süpürge");
            Disc(t, new(0, .72f, 0), .026f, 1.36f, 0xb8864a);
            Disc(t, new(0, .10f, 0), .06f, .08f, 0x8a2a24);
            PlaceKit.Soft(t, new(0, .04f, 0), new(.32f, .11f, .07f), .02f, PlaceKit.Finish(0xd8b45a, .1f));
            return t;
        }

        // ---------- Yerdeki kir ----------

        internal readonly List<Transform> Dirt = new();
        static Mesh[] stains;

        internal void Swept(Transform spot) { Dirt.Remove(spot); if (spot) Destroy(spot.gameObject); }

        /// <summary>Kir arttıkça yere leke, kırıntı ve izmarit düşer; süpürülünce azalır.</summary>
        internal void Soil(System.Action<Transform> added)
        {
            int want = Mathf.Min(10, Mathf.FloorToInt(V.D.dirt / Venue.SweepDirt));
            while (Dirt.Count > want) { var last = Dirt[^1]; Dirt.RemoveAt(Dirt.Count - 1); if (last) Destroy(last.gameObject); }
            while (Dirt.Count < want)
            {
                Vector3 at = default;
                for (int i = 0; i < 30; i++)
                {
                    int level = Shop.Stair && rng.Next(3) == 0 ? 1 : 0;
                    at = new(R((level == 0 ? Shop.L : Shop.S) + .6f, Shop.R - 1.8f), level * OwnShop.Upper, R(-7.6f, -1.2f));
                    // Masanın altına değil, başında durulup süpürülebilecek açık bir yere.
                    if (Nav.Free(at) && Nav.Free(at + Vector3.right * .45f) && Nav.Free(at + Vector3.left * .45f) && Nav.Free(at + Vector3.forward * .45f) && Nav.Free(at + Vector3.back * .45f)
                        && !Dirt.Exists(d => d && (d.localPosition - at).sqrMagnitude < 1.2f)) break;
                }
                var spot = Root(Shop.Live, "Kir", at);
                Stain(spot, rng);
                Dirt.Add(spot);
                added?.Invoke(spot);
            }
        }

        /// <summary>Yerdeki leke, kırıntı ve izmarit.</summary>
        internal static void Stain(Transform spot, System.Random rng)
        {
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var stain = new[] { 0x4a3420, 0x5a4a34, 0x3a3428 }[rng.Next(3)];
            for (int i = 0; i < 4; i++) Disc(spot, new(R(-.16f, .16f), .003f + i * .0004f, R(-.16f, .16f)), R(.10f, .26f), .0012f, stain);
            for (int i = 0; i < 9; i++) Box(spot, new(R(-.28f, .28f), .007f, R(-.28f, .28f)), new(R(.01f, .03f), .008f, R(.008f, .02f)), rng.Next(2) == 0 ? 0xc8a058 : 0xe8e0d0).localEulerAngles = new(0, R(0, 180), 0);
            for (int i = 0; i < 3; i++) { var c = Root(spot, "İzmarit", new(R(-.25f, .25f), .008f, R(-.25f, .25f))); c.localEulerAngles = new(90, R(0, 360), 0); Disc(c, Vector3.zero, .009f, .03f, 0xf0ece0); Disc(c, new(0, .021f, 0), .0092f, .014f, 0xd08a3a); }
        }

        // ---------- Beklenmedik misafirler ----------

        sealed class Extra
        {
            public Walker W;
            public readonly List<(Vector3 at, float yaw, float stay)> Tour = new();
            public int Stop;
            public float Until;
            public bool Going;
            public Transform Board;
        }
        readonly List<Extra> extras = new();
        VenueTrouble shownTrouble;
        /// <summary>Konuşulacak kişi geldi: soru sayfasını açacak olan bağlanır.</summary>
        internal System.Action<Transform> Asked;

        void DropExtras()
        {
            foreach (var e in extras) e.W.Folk?.Free();
            extras.Clear();
            shownTrouble = VenueTrouble.None;
            foreach (var d in Dirt) if (d) Destroy(d.gameObject);
            Dirt.Clear();
        }

        void Extras(float dt)
        {
            var now = V.Troubled(VenueTrouble.Inspector) ? VenueTrouble.Inspector : V.Troubled(VenueTrouble.Tab) ? VenueTrouble.Tab : V.Troubled(VenueTrouble.Racket) ? VenueTrouble.Racket : VenueTrouble.None;
            if (now != shownTrouble)
            {
                foreach (var e in extras) { e.Going = true; e.W.Folk.Sitting = false; e.W.Pace = 1.35f; e.W.Go(Shop.Cafe ? Away(e.W.At, R(-9, 9) > 0 ? 1 : -1) : Nav.Path(e.W.At, new(R(-9, 9) > 0 ? 9.4f : -9.4f, 0, 1.1f))); }
                shownTrouble = now;
                float front = Shop.S + 4.6f;
                if (now == VenueTrouble.Inspector)
                {
                    var e = Enter(6, Cosmetics.Set(0, Cosmetics.Slot.Outfit, 1), 0);
                    e.Tour.Add((Nav.Nearest(new(Shop.S + 1.2f, 0, -1.6f)), 200, 1.4f));
                    e.Tour.Add((Nav.Nearest(new(Shop.S + 3.2f, 0, -7.8f)), 180, 1.6f));
                    e.Tour.Add((Nav.Nearest(new(Shop.L + 1, 0, -5.5f)), 60, 9));
                    e.Board = PlaceKit.Put(e.W.Folk.Frame, "Tutanak", PlaceKit.Rounded(new(.21f, .30f, .012f), .005f), PlaceKit.Finish(0x6a4022, .5f));
                    PlaceKit.Soft(e.Board, new(0, -.005f, .008f), new(.18f, .25f, .004f), .001f, PlaceKit.Finish(0xf6f2e6, .1f));
                }
                else if (now == VenueTrouble.Tab)
                {
                    var e = Enter(V.D.troubleWho.Length % 2 == 0 ? 1 : 5, Cosmetics.Set(0, Cosmetics.Slot.Outfit, 2), 0);
                    e.Tour.Add((new(Shop.Till.Stand.x, 0, -7.9f), 180, 999));
                }
                else if (now == VenueTrouble.Racket)
                    for (int i = 0; i < 2; i++)
                    {
                        var e = Enter(i == 0 ? 0 : 7, Cosmetics.Set(0, Cosmetics.Slot.Outfit, Cosmetics.BlackSuit), i);
                        e.Tour.Add((new(Shop.Till.Stand.x - i * .85f, 0, -7.9f + i * .2f), 180 + i * 14, 999));
                    }
            }
            for (int i = extras.Count - 1; i >= 0; i--)
            {
                var e = extras[i];
                var f = e.W.Folk;
                Move(e.W, dt);
                if (e.W.There)
                {
                    if (e.Going) { f.Free(); extras.RemoveAt(i); continue; }
                    var stop = e.Tour[Mathf.Min(e.Stop, e.Tour.Count - 1)];
                    f.Frame.localRotation = Quaternion.RotateTowards(f.Frame.localRotation, Quaternion.Euler(0, stop.yaw, 0), dt * 200);
                    if (e.Until == 0) e.Until = Time.time + stop.stay;
                    if (Time.time > e.Until && e.Stop + 1 < e.Tour.Count) { e.Stop++; e.Until = 0; e.W.Go(Nav.Path(e.W.At, e.Tour[e.Stop].at)); }
                    bool close = (HouseMode.Eye.transform.position - f.Frame.position).sqrMagnitude < 12;
                    f.Look = close ? HouseMode.Eye.transform.position : null;
                    f.Talking = close && shownTrouble is VenueTrouble.Tab or VenueTrouble.Racket && (int)(Time.time * .5f + i) % 2 == 0;
                    f.Hands = shownTrouble == VenueTrouble.Racket ? i == 0 ? FolkHands.Point : FolkHands.Fold : e.Board ? FolkHands.Tray : FolkHands.Swing;
                }
                else f.Hands = e.Board ? FolkHands.Tray : FolkHands.Swing;
                f.Tick(dt, e.W.Speed);
                Shop.Sun(f.Frame);
                if (e.Board) { e.Board.localPosition = f.TrayAt + new Vector3(0, .06f, -.04f); e.Board.localEulerAngles = new(-58, 180, 0); }
            }
        }

        Extra Enter(int style, int look, int order)
        {
            var folk = Folk.Create(Shop.Live, style, look, 700 + style + order);
            var e = new Extra { W = new Walker { Folk = folk, Pace = 1.45f } };
            extras.Add(e);
            e.W.At = Shop.Cafe ? new(10.8f + order * .7f, 0, Lane - order * .3f) : new(9.3f + order * .8f, 0, 1.1f + order * .3f);
            folk.Frame.localRotation = Quaternion.Euler(0, -90, 0);
            // Yolu, ilk durağı belli olunca (bir sonraki karede) çıkar.
            StartCoroutine(Walk());
            Asked?.Invoke(folk.Frame);
            return e;

            System.Collections.IEnumerator Walk()
            {
                yield return null;
                if (e.Tour.Count > 0 && e.W.Folk.Frame) e.W.Go(Nav.Path(e.W.At, e.Tour[0].at));
            }
        }
    }

    // Bekleyen müşterinin başının üstündeki balon: istediği şey ve kalan sabrı.
    internal sealed class Balloon
    {
        static Texture2D disc;
        static Mesh quad;
        static readonly Dictionary<int, Material> faces = new();
        readonly Transform root;
        readonly Material back;
        readonly Transform mark;

        internal static Balloon Make(Transform parent, int item) => new(parent, item);

        Balloon(Transform parent, int item)
        {
            if (!disc)
            {
                // Yuvarlak balon, altında küçük kuyruk.
                const int N = 128;
                disc = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = x - 63.5f, dy = y - 72, r = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(54 - r), rim = Mathf.Clamp01(r - 45);
                        float tail = y < 30 ? Mathf.Clamp01((y - 2) * .42f - Mathf.Abs(dx) + 1) : 0;
                        disc.SetPixel(x, y, new Color(1 - .0f * rim, 1, 1, Mathf.Max(a, tail)));
                    }
                disc.Apply(true, true);
            }
            root = Root(parent, "Balon");
            back = Sheet(disc);
            Face(root, back, .30f, 0);
            var card = Sheet(disc);
            card.SetColor("_BaseColor", new Color(1, .985f, .94f));
            Face(root, card, .245f, -.004f).localPosition += Vector3.up * .012f;
            if (item < 0) { mark = StreetKit.Sign(root, "!", new(0, .012f, -.012f), .17f, new Color(.80f, .10f, .08f), 0).transform; return; }
            if (!faces.TryGetValue(item, out var face) || !face) faces[item] = face = Sheet(VenueIcons.Item(item));
            Face(root, face, .19f, -.008f).localPosition += Vector3.up * .016f;
        }

        static Material Sheet(Texture tex)
        {
            var m = new Material(Bootstrap.Current.smokeBillboard);
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.renderQueue = 3100;
            return m;
        }

        static Transform Face(Transform root, Material m, float size, float z)
        {
            if (!quad)
            {
                quad = new Mesh { name = "Balon" };
                quad.SetVertices(new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) });
                quad.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) });
                quad.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
                quad.RecalculateNormals();
            }
            var t = PlaceKit.Put(root, "Yüz", quad, m, new(0, 0, z));
            t.localScale = Vector3.one * size;
            var r = t.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingOrder = Mathf.RoundToInt(-z * 1000) + 5;
            return t;
        }

        internal void Tick(Vector3 at, Guest g, Venue v)
        {
            var eye = HouseMode.Eye.transform;
            root.position = at + Vector3.up * (.012f * Mathf.Sin(Time.time * 2.2f + at.x));
            var d = root.position - eye.position;
            root.rotation = Quaternion.LookRotation(d);
            float far = d.magnitude;
            root.localScale = Vector3.one * Mathf.Clamp(far * .22f, .72f, 1.5f);
            if (mark) { back.SetColor("_BaseColor", new Color(.86f, .14f, .10f)); return; }
            float left = Mathf.Clamp01((g.Until - v.D.clock) / Mathf.Max(.1f, g.Patience));
            var c = left > .55f ? Color.Lerp(new Color(.95f, .72f, .16f), new Color(.24f, .66f, .34f), (left - .55f) / .3f) : Color.Lerp(new Color(.86f, .14f, .10f), new Color(.95f, .72f, .16f), left / .55f);
            if (left < .25f) c = Color.Lerp(c, Color.white, .35f + .35f * Mathf.Sin(Time.time * 9));
            back.SetColor("_BaseColor", c);
        }

        internal void Free()
        {
            if (root) Object.Destroy(root.gameObject);
            Object.Destroy(back);
        }
    }
}
