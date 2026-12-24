using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Paket servisin görünen yüzü: tezgâhtaki telefon ve paketler, kapının önündeki scooterlar, siparişi kapıya götüren
    // kurye ve paketi oyuncu taşırken kapıda bekleyen müşteri. Kararlar Venue.Courier.cs içindedir.
    internal sealed class OwnPost : MonoBehaviour
    {
        enum Stage { Inside, Leaving, Riding, Waiting, Returning, Entering }

        // Bir kurye ve scooterı.
        sealed class Rider
        {
            public Worker Worker;
            public FolkWalker W;
            public Scooter Bike;
            public Stage Stage;
            public DropData Drop;
            public List<Vector3> Way;      // scooterın yolu, dükkânın yerelinde
            public float Along, Length, Speed, Since;
            public int Slot;
        }

        OwnShop shop;
        CareerRunner runner;
        Venue V => shop.V;
        Interface Ui => runner.Ui;
        readonly List<Rider> riders = new();
        readonly List<Scooter> parked = new();
        Transform station, bags, hand;
        TextMesh slip;
        AudioSource sound;
        int shownBags = -1;

        FolkWalker client;             // paketi oyuncudan alacak kişi
        Transform arrow;
        DropData clientFor;
        float doneAt = -1;

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static bool Dark => CareerMode.State.Data.minute / 60 % 24 is < 6.6f or > 18.6f;

        // ---------- Kapılar ----------

        // Paketin bırakılacağı yer ve bakılan yön; sokakta “Mahalle” kökünün, meydanda meydanın yerelinde. Sıra Venue.PostDoors ile aynıdır.
        static readonly (Vector3 at, float yaw)[][] doors =
        {
            new[]
            {
                (P(-7.0f, .12f, 1.05f), -90f), (P(-6.8f, .12f, -21f), -90f), (P(-7.0f, .12f, -45f), -90f), (P(-7.0f, .12f, 13.45f), -90f),
                (P(-16.1f, .12f, -12.5f), 90f), (P(-40f, .12f, -44.9f), 180f), (P(-16.1f, .12f, -75.5f), 90f)
            },
            new[]
            {
                (P(15.28f, 0, 1.15f), 0f), (P(24.88f, 0, 1.15f), 0f), (P(-9.22f, 0, 1.15f), 0f), (P(-18.32f, 0, 1.15f), 0f),
                (P(-24.85f, 0, 20.37f), 90f), (P(-24.85f, 0, 27.57f), 90f), (P(24.85f, 0, 25.23f), -90f), (P(24.85f, 0, 32.43f), -90f)
            }
        };

        Transform Ground => shop.Cafe ? Meydan.Root : HouseMode.Root.Find("Mahalle");
        internal (Vector3 at, float yaw) DoorOf(DropData d) => doors[shop.Cafe ? 1 : 0][Mathf.Clamp(d.door, 0, V.Doors.Length - 1)];
        internal Transform Client => client?.Folk?.Frame;
        internal Transform Bike => riders.Find(r => r.Stage is Stage.Riding or Stage.Returning)?.Bike.Root;
        internal Transform Station => station;
        /// <summary>Deneme: müşteri paketin yeni kapısına geçer.</summary>
        internal void Recall() => FreeClient();

        internal static OwnPost Begin(OwnShop shop, CareerRunner runner)
        {
            var p = shop.gameObject.AddComponent<OwnPost>();
            p.shop = shop;
            p.runner = runner;
            p.sound = HouseSounds.Source(Root(shop.Live, "Paket sesi", P(shop.R - 2.9f, 1.2f, -8.8f)));
            p.Build();
            return p;
        }

        // ---------- Tezgâhtaki köşe ----------

        float StationX => shop.R - 1.5f - 1.32f;

        /// <summary>Donanım alındıysa köşeyi ve scooterları kurar; dükkân yeniden kurulunca da çağrılır.</summary>
        internal void Build()
        {
            Clean();
            if (station) Destroy(station.gameObject);
            station = null;
            if (!V.HasPost) return;
            var g = station = Root(shop.Live, "Paket köşesi", P(StationX, OwnShop.BarTop, (OwnShop.BarFront + OwnShop.BarBack) / 2));
            // Çevirmeli kırmızı telefon.
            var red = Finish(0xb3201e, .72f);
            var tel = Root(g, "Telefon", P(-.26f, 0, .02f));
            tel.localRotation = Quaternion.Euler(0, 186, 0);
            Soft(tel, P(0, .035f, 0), P(.21f, .07f, .19f), .028f, red);
            Soft(tel, P(0, .085f, -.02f), P(.15f, .07f, .11f), .026f, red).localEulerAngles = new(-16, 0, 0);
            var dial = Root(tel, "Kadran", P(0, .095f, .045f));
            dial.localRotation = Quaternion.Euler(58, 0, 0);
            Disc(dial, Vector3.zero, .10f, .012f, 0xf2ead8);
            for (int i = 0; i < 10; i++) { float a = (40 + i * 29) * Mathf.Deg2Rad; Disc(dial, P(Mathf.Sin(a) * .036f, .007f, Mathf.Cos(a) * .036f), .015f, .003f, 0x24201c); }
            Disc(dial, P(0, .008f, 0), .034f, .004f, 0xb3201e);
            Put(tel, "Ahize", Tube(Smooth(6, P(-.115f, .135f, -.03f), P(-.07f, .165f, -.03f), P(.07f, .165f, -.03f), P(.115f, .135f, -.03f)), .017f, 10), red);
            foreach (int s in new[] { -1, 1 }) Ball(tel, P(s * .115f, .125f, -.03f), P(.055f, .045f, .055f), 0xb3201e);
            var cord = new List<Vector3>();
            for (int i = 0; i <= 60; i++) { float t = i / 60f, a = t * 22 * Mathf.PI; cord.Add(P(-.12f - t * .05f + Mathf.Sin(a) * .008f, .10f - t * .09f + Mathf.Cos(a) * .008f, -.03f + t * .10f)); }
            Put(tel, "Kordon", Tube(cord, .0028f, 5), Finish(0x2a1210, .4f));
            // Sipariş fişlerinin takıldığı pirinç ray ve en üstteki fiş.
            foreach (float x in new[] { -.08f, .40f }) Line(g, P(x, 0, .17f), P(x, .33f, .17f), .010f, 0xb98d45);
            Soft(g, P(.16f, .335f, .17f), P(.52f, .024f, .018f), .006f, Brass);
            Soft(g, P(.16f, .245f, .172f), P(.42f, .15f, .003f), .001f, Finish(0xf8f2e0, .1f));
            slip = StreetKit.Sign(g, "", P(.16f, .245f, .1755f), .044f, new Color(.10f, .08f, .20f), 180);
            slip.lineSpacing = .95f;
            bags = Root(g, "Paketler", P(.16f, 0, -.05f));
            shownBags = -1;
            var box = g.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = P(.08f, .20f, .02f);
            box.size = P(.98f, .44f, .62f);
            var act = g.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => V.NextDrop is { } d ? $"Paketi hazırla: {V.Doors[d.door].Name}  ·  {Venue.DropText(d)}" : "Paket servis";
            act.Blocked = Says;
            act.Hold = () => 1.0f + .45f * (V.NextDrop?.items.Length ?? 0);
            act.Use = Take;
            for (int i = 0; i < Mathf.Max(1, V.Couriers); i++) Park(i);
        }

        void Park(int slot)
        {
            while (parked.Count <= slot)
            {
                var s = new Scooter(shop.Live, V.Name, parked.Count);
                (s.Root.localPosition, s.Root.localRotation) = Spot(parked.Count);
                StreetBuilder.SetLayer(s.Root, StreetBuilder.Outside);
                parked.Add(s);
            }
        }

        // Kapının yanında, cepheye paralel park yeri.
        (Vector3, Quaternion) Spot(int slot) => shop.Cafe
            ? (P(shop.R + .9f + slot * .95f, .0f, 1.9f), Quaternion.Euler(0, 24, 0))
            : (P(shop.R - 1.0f - slot * 2.0f, 0, 1.02f), Quaternion.Euler(0, slot % 2 == 0 ? 84 : 96, 0));

        string Says()
        {
            if (V.Parcel is { } held) return $"Elindeki paketi götür: {V.Doors[held.door].Name}";
            var d = V.NextDrop;
            if (d == null) return V.Post.off ? "Paket servis kapalı, telefondan açılır" : !V.D.open ? "Dükkân kapalıyken sipariş gelmez" : "Telefon çalınca siparişler buraya gelir";
            return V.CanPack(d, out var why) ? null : $"{Venue.DropText(d)}: {why}";
        }

        void Take()
        {
            var d = V.NextDrop;
            if (!V.TakeParcel(d, out var why)) { Ui.Toast(why); return; }
            HouseSounds.Play(sound, HouseSounds.Cue.Seal, .45f);
            CareerMode.Save();
            Ui.Toast($"Paket hazır. {V.Doors[d.door].Name} kapıda bekliyor, sarı oku takip et.");
        }

        // ---------- Kare kare ----------

        void Update()
        {
            if (!station || !HouseMode.Eye || CareerMode.State == null || HouseHud.Frozen) return;
            float dt = Time.deltaTime;
            Shelf();
            var eye = HouseMode.Eye.transform.position;
            float far = (shop.transform.InverseTransformPoint(eye) - P(0, 1.6f, 0)).magnitude;
            if (far < (shop.Cafe ? 60 : 70)) Couriers(dt); else Clean(false);
            Client_(dt, eye);
            Carry();
        }

        void OnDisable() => Clean();

        void Clean(bool all = true)
        {
            foreach (var r in riders) r.W.Free();
            riders.Clear();
            for (int i = 0; i < parked.Count; i++) if (parked[i].Root) (parked[i].Root.localPosition, parked[i].Root.localRotation) = Spot(i);
            if (!all) return;
            foreach (var s in parked) if (s.Root) Destroy(s.Root.gameObject);
            parked.Clear();
            FreeClient();
            if (hand) Destroy(hand.gameObject);
        }

        // Tezgâhta bekleyen paket kadar kese ve en eski siparişin fişi.
        void Shelf()
        {
            int n = 0;
            foreach (var d in V.Post.drops) if (d.step is (int)DropStep.Asked or (int)DropStep.Packing) n++;
            var next = V.NextDrop;
            string text = next == null ? n == 0 ? "" : "hazırlanıyor" : $"{Short(V.Doors[next.door].Name)}\n{Mathf.Max(0, Mathf.CeilToInt(next.until - V.D.clock))} dk";
            if (slip.text != text) slip.text = text;
            if (n == shownBags) return;
            shownBags = n;
            for (int i = bags.childCount - 1; i >= 0; i--) Destroy(bags.GetChild(i).gameObject);
            for (int i = 0; i < Mathf.Min(n, 4); i++) Bag(bags, P(-.16f + i * .115f, 0, i % 2 * .05f), i * 11 - 14, .72f);
        }

        static string Short(string name) => name.Contains(",") ? name[..name.IndexOf(',')] : name;

        /// <summary>Kulplu kraft paket, önünde mühür.</summary>
        internal static Transform Bag(Transform parent, Vector3 at, float yaw, float scale = 1)
        {
            var t = Root(parent, "Paket", at);
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            t.localScale = Vector3.one * scale;
            var kraft = Finish(0xb98a56, .12f);
            Soft(t, P(0, .13f, 0), P(.20f, .26f, .12f), .012f, kraft);
            Soft(t, P(0, .272f, 0), P(.20f, .03f, .035f), .006f, Finish(0xa87a48, .12f));
            foreach (int s in new[] { -1, 1 }) Put(t, "Kulp", Tube(Smooth(6, P(-.05f, .28f, s * .012f), P(-.045f, .34f, s * .014f), P(.045f, .34f, s * .014f), P(.05f, .28f, s * .012f)), .0045f, 6), Finish(0x8a6034, .2f));
            foreach (int s in new[] { -1, 1 })
            {
                var seal = Disc(t, P(0, .15f, s * .061f), .085f, .003f, 0xa81e22);
                seal.localRotation = Quaternion.Euler(90, 0, 0);
                var ring = Disc(t, P(0, .15f, s * .062f), .062f, .003f, 0xf4ead2);
                ring.localRotation = Quaternion.Euler(90, 0, 0);
                Ball(t, P(0, .15f, s * .064f), P(.026f, .034f, .003f), 0xa81e22);
            }
            foreach (var c in t.GetComponentsInChildren<Collider>(true)) Destroy(c);
            return t;
        }

        // ---------- Kurye ----------

        void Couriers(float dt)
        {
            int slot = 0;
            foreach (var w in V.Crew)
            {
                if (w.Job != StaffJob.Courier) continue;
                if (!riders.Exists(r => r.Worker == w)) Hire(w, slot);
                slot++;
            }
            for (int i = riders.Count - 1; i >= 0; i--)
            {
                bool stays = false;
                foreach (var w in V.Crew) stays |= w == riders[i].Worker;
                if (stays) continue;
                riders[i].W.Free();
                (riders[i].Bike.Root.localPosition, riders[i].Bike.Root.localRotation) = Spot(riders[i].Slot);
                riders.RemoveAt(i);
            }
            var player = shop.transform.InverseTransformPoint(HouseMode.Eye.transform.position);
            foreach (var r in riders) Step(r, dt, player);
        }

        void Hire(Worker w, int slot)
        {
            int face = Mathf.Abs(w.Data.face * 7 + w.Data.name.GetHashCode() % 97);
            int style = new[] { 3, 5, 0, 7, 1 }[face % 5];
            var folk = Folk.Create(shop.Live, style, Cosmetics.Set(0, Cosmetics.Slot.Outfit, 1 + face % 3), face);
            if (folk == null) return;
            Park(slot);
            var r = new Rider { Worker = w, W = new FolkWalker { Folk = folk, Pace = 2.1f }, Bike = parked[slot], Slot = slot };
            riders.Add(r);
            folk.Uniform(shop.D.decor.style[(int)DecorFace.Uniform], shop.Cloth, shop.Trim);
            r.W.At = Desk(r);
            var hit = folk.Frame.gameObject.AddComponent<CapsuleCollider>();
            hit.isTrigger = true;
            hit.center = P(0, .95f, 0);
            hit.height = 1.9f;
            hit.radius = .26f;
            var say = folk.Frame.gameObject.AddComponent<HouseInteractable>();
            say.DynamicPrompt = () => $"{w.Data.name} · {VenueStaff.LevelNames[w.Data.Level]} kurye" + (w.Task switch { StaffTask.Pack => ", paket hazırlıyor", StaffTask.Ride => ", yolda", _ => "" });
            say.Blocked = () => say.DynamicPrompt();
            // Oyuncu geldiğinde yolda olan kurye yolun ortasından görünür.
            if (w.Task == StaffTask.Ride && w.Drop != null) { Mount(r); r.Along = r.Length; r.Stage = Stage.Waiting; Place(r); }
        }

        Vector3 Desk(Rider r) => P(StationX - .1f + r.Slot * .75f, 0, -7.86f);

        void Step(Rider r, float dt, Vector3 player)
        {
            var w = r.Worker;
            var f = r.W.Folk;
            switch (r.Stage)
            {
                case Stage.Inside:
                    if (w.Task == StaffTask.Ride && w.Drop != null)
                    {
                        r.Drop = w.Drop;
                        r.Stage = Stage.Leaving;
                        r.W.Pace = 2.2f;
                        f.Bend = 0;
                        f.Hands = FolkHands.Tray;
                        Hold(r, true);
                        r.W.Go(shop.Life.Nav.Path(r.W.At, Beside(r)));
                        break;
                    }
                    if ((r.W.At - Desk(r)).sqrMagnitude > .05f && r.W.There) r.W.Go(shop.Life.Nav.Path(r.W.At, Desk(r)));
                    f.Hands = r.W.There ? w.Task == StaffTask.Pack ? FolkHands.Work : FolkHands.Fold : FolkHands.Swing;
                    f.Bend = r.W.There && w.Task == StaffTask.Pack ? 8 : 0;
                    if (r.W.There) r.W.Turn(w.Task == StaffTask.Pack ? 180 : 0, dt);
                    break;
                case Stage.Leaving:
                    if (r.W.There) { Hold(r, false); Mount(r); }
                    break;
                case Stage.Riding:
                case Stage.Returning:
                    Ride(r, dt, player);
                    return;
                case Stage.Waiting:
                    // Kapıda: zili çalar, paketi verir, dönüş vakti gelince döner.
                    f.Look = Local(DoorOf(r.Drop).at) + Vector3.up * 1.2f;
                    f.Look = shop.transform.TransformPoint(f.Look.Value);
                    if (w.Task != StaffTask.Ride || V.D.clock > w.From + (w.Until - w.From) * .56f)
                    {
                        r.Way.Reverse();
                        r.Along = 0;
                        r.Speed = 0;
                        r.Stage = Stage.Returning;
                        f.Look = null;
                    }
                    f.Tick(dt, 0);
                    return;
                case Stage.Entering:
                    if (r.W.There) r.Stage = Stage.Inside;
                    break;
            }
            r.W.Move(dt, player, System.Array.Empty<FolkWalker>());
            f.Look = r.Stage == Stage.Inside && w.Task == StaffTask.Idle && (HouseMode.Eye.transform.position - f.Frame.position).sqrMagnitude < 6 ? HouseMode.Eye.transform.position : null;
            f.Tick(dt, r.W.Speed);
            shop.Sun(f.Frame);
            shop.Life.Pass(r.W);
        }

        Vector3 Beside(Rider r)
        {
            var (at, turn) = Spot(r.Slot);
            return at + turn * P(-.62f, 0, -.1f);
        }

        void Hold(Rider r, bool on)
        {
            var f = r.W.Folk;
            var had = f.Frame.Find("Paket");
            if (had) Destroy(had.gameObject);
            if (on) Bag(f.Frame, f.TrayAt + P(0, -.06f, .02f), 0, .85f);
        }

        void Mount(Rider r)
        {
            var f = r.W.Folk;
            r.Drop = r.Worker.Drop ?? r.Drop;
            r.W.Stop();
            r.Bike.Take(f);
            r.Way = Route(r.Slot, DoorOf(r.Drop));
            r.Length = Total(r.Way);
            r.Along = 0;
            r.Speed = 0;
            r.Stage = Stage.Riding;
            r.Bike.Lamp(Dark);
        }

        void Dismount(Rider r)
        {
            var f = r.W.Folk;
            r.Bike.Helmet(f, false);
            r.Bike.Lamp(false);
            r.Bike.Stand(true);
            f.Frame.SetParent(shop.Live, false);
            f.Frame.localPosition = Beside(r);
            f.Frame.localRotation = r.Bike.Root.localRotation;
            f.Sitting = false;
            f.Bend = 0;
            f.LeftGoal = f.RightGoal = null;
            f.Hands = FolkHands.Swing;
            r.Stage = Stage.Entering;
            r.W.Pace = 1.7f;
            r.W.Go(shop.Life.Nav.Path(r.W.At, Desk(r)));
        }

        void Ride(Rider r, float dt, Vector3 player)
        {
            var w = r.Worker;
            // Kalan vakte göre hız; yaya önündeyse durur.
            float left = r.Stage == Stage.Riding ? (w.From + (w.Until - w.From) * .46f - V.D.clock) / CareerMode.MinutesPerSecond : (w.Until - V.D.clock) / CareerMode.MinutesPerSecond - 3;
            float want = Mathf.Clamp((r.Length - r.Along) / Mathf.Max(.8f, left), 3.2f, 11f);
            var at = Sample(r.Way, r.Along, out var dir);
            var ahead = player - at;
            ahead.y = 0;
            if (ahead.sqrMagnitude < 9 && Vector3.Dot(ahead.normalized, dir) > .5f) want = 0;
            want = Mathf.Min(want, 1.6f + (r.Length - r.Along) * 1.5f); // yavaşlayarak yanaşır
            r.Speed = Mathf.MoveTowards(r.Speed, want, dt * (want < r.Speed ? 9 : 4));
            r.Along += r.Speed * dt;
            Place(r);
            r.Bike.Roll(r.Speed * dt);
            r.Bike.Lamp(Dark);
            r.W.Folk.Tick(dt, 0);
            if (r.Along < r.Length - .02f) return;
            if (r.Stage == Stage.Riding) { r.Stage = Stage.Waiting; return; }
            (r.Bike.Root.localPosition, r.Bike.Root.localRotation) = Spot(r.Slot);
            Dismount(r);
        }

        static void Place(Rider r)
        {
            var at = Sample(r.Way, r.Along, out var dir);
            // Ön teker biraz ileriyi görür: dönüşler yumuşar, gövde içe yatar.
            Sample(r.Way, r.Along + 1.6f, out var next);
            var facing = Quaternion.Slerp(Quaternion.LookRotation(dir), Quaternion.LookRotation(next), .5f);
            float turn = Vector3.SignedAngle(dir, next, Vector3.up);
            r.Bike.Root.localPosition = at;
            r.Bike.Root.localRotation = Quaternion.RotateTowards(r.Bike.Root.localRotation, facing * Quaternion.Euler(0, 0, -Mathf.Clamp(turn, -26, 26) * Mathf.Clamp01(r.Speed / 6)), Time.deltaTime * 260);
        }

        // ---------- Yol ----------

        Vector3 Local(Vector3 ground) => shop.transform.InverseTransformPoint(Ground.TransformPoint(ground));

        // Kaldırımdan iner, yolun ortasından gider, kapının önünde durur.
        List<Vector3> Route(int slot, (Vector3 at, float yaw) door)
        {
            var from = Spot(slot).Item1;
            var start = Ground.InverseTransformPoint(shop.transform.TransformPoint(from));
            var stop = door.at + Quaternion.Euler(0, door.yaw, 0) * P(.9f, 0, 1.5f);
            var way = new List<Vector3> { start };
            if (shop.Cafe)
            {
                float row = 8.9f;
                way.Add(P(start.x + 1.2f, 0, 5));
                if (Mathf.Abs(door.at.x) > 24) { float x = Mathf.Sign(door.at.x) * 22.4f; way.Add(P(Mathf.Clamp(start.x + 4 * Mathf.Sign(x), -22, 22), 0, row)); way.Add(P(x, 0, row + .4f)); way.Add(P(x, 0, stop.z - 2)); }
                else { way.Add(P(Mathf.Lerp(start.x, stop.x, .3f), 0, row)); way.Add(P(Mathf.Lerp(start.x, stop.x, .85f), 0, row)); }
            }
            else
            {
                const float Mid = -11.5f, Road = .02f;
                bool side = door.at.x < -20;
                float to = side ? -48.2f : stop.z, dir = Mathf.Sign(to - start.z), lane = Mid - dir * 1.1f; // sağdan gider
                way.Add(P(-8.6f, Road, start.z + dir * 2.6f));
                way.Add(P(lane, Road, start.z + dir * 6.2f));
                if (side) { way.Add(P(lane, Road, to - dir * 3.4f)); way.Add(P(-15.5f, Road, to)); way.Add(P(stop.x + 5, Road, to)); stop.z = -46.8f; }
                else way.Add(P(lane, Road, to - dir * 4.6f));
                stop.y = Road;
                if (!side) stop.x = door.at.x > Mid ? -8.75f : -14.35f;
            }
            way.Add(stop);
            for (int i = 0; i < way.Count; i++) way[i] = Local(way[i]);
            // Köşeler yuvarlanır.
            var smooth = Smooth(10, way.ToArray());
            for (int i = smooth.Count - 1; i > 0; i--) if ((smooth[i] - smooth[i - 1]).sqrMagnitude < .0004f) smooth.RemoveAt(i);
            return smooth;
        }

        static float Total(List<Vector3> way)
        {
            float n = 0;
            for (int i = 1; i < way.Count; i++) n += (way[i] - way[i - 1]).magnitude;
            return n;
        }

        static Vector3 Sample(List<Vector3> way, float along, out Vector3 dir)
        {
            for (int i = 1; i < way.Count; i++)
            {
                var d = way[i] - way[i - 1];
                float n = d.magnitude;
                dir = d / n;
                dir.y = 0;
                if (along <= n || i == way.Count - 1) return way[i - 1] + d * Mathf.Clamp01(along / n);
                along -= n;
            }
            dir = Vector3.forward;
            return way[0];
        }

        // ---------- Oyuncunun paketi ----------

        void Carry()
        {
            bool on = V.Parcel != null && !CareerMode.AtTable && !HouseHud.Paused;
            if (on && !hand)
            {
                hand = Bag(HouseMode.Eye.transform, P(.25f, -.36f, .56f), 14, .74f);
                hand.localRotation = Quaternion.Euler(-7, 14, 3);
            }
            if (hand && hand.gameObject.activeSelf != on) hand.gameObject.SetActive(on);
            if (hand && on) hand.localPosition = P(.25f, -.36f + Mathf.Sin(Time.time * 1.6f) * .004f, .56f);
        }

        void Client_(float dt, Vector3 eye)
        {
            var d = V.Parcel;
            if (d != null && d != clientFor) { FreeClient(); Await(d); }
            if (d == null && clientFor != null && doneAt < 0) FreeClient(); // sipariş iptal oldu
            if (client?.Folk == null) return;
            var f = client.Folk;
            float far = (eye - f.Frame.position).magnitude;
            if (doneAt >= 0)
            {
                // Paketi alan kapısına döner; oyuncu bakmıyorken kaybolur.
                if (Time.time > doneAt + 1.6f && client.There && client.Path.Count == 0)
                {
                    var (at, yaw) = DoorOf(clientFor);
                    client.Go(new List<Vector3> { at + Quaternion.Euler(0, yaw + 180, 0) * P(0, 0, .55f) });
                    client.Pace = .8f;
                }
                bool seen = Vector3.Dot((f.Frame.position - eye).normalized, HouseMode.Eye.transform.forward) > .3f && far < 40;
                if (Time.time > doneAt + 3 && (!seen || Time.time > doneAt + 12)) { FreeClient(); return; }
            }
            if (far > 70) { if (arrow) Point(eye, far); return; }
            client.Move(dt, client.At + P(9, 9, 9), System.Array.Empty<FolkWalker>());
            f.Look = far < 7 ? eye : null;
            f.Talking = doneAt >= 0 && Time.time < doneAt + 1.4f;
            f.Tick(dt, client.Speed);
            if (arrow) Point(eye, far);
        }

        void Await(DropData d)
        {
            clientFor = d;
            doneAt = -1;
            var (at, yaw) = DoorOf(d);
            var (style, look) = OwnLife.Looks(d.face);
            var folk = Folk.Create(Ground, style, look, d.face);
            if (folk == null) return;
            client = new FolkWalker { Folk = folk, At = at, Facing = Quaternion.Euler(0, yaw, 0) };
            folk.Hands = FolkHands.Fold;
            StreetBuilder.SetLayer(folk.Frame, StreetBuilder.Outside);
            var hit = folk.Frame.gameObject.AddComponent<CapsuleCollider>();
            hit.isTrigger = true;
            hit.center = P(0, .95f, 0);
            hit.height = 1.9f;
            hit.radius = .34f;
            var act = folk.Frame.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => $"Paketi ver: {Venue.DropText(d)}";
            act.Available = () => doneAt < 0 && V.Parcel == d;
            act.Use = () => Give(d);
            // Uzaktan da görünen ok.
            arrow = Root(Ground, "Paket oku", at + P(0, 2.45f, 0));
            var amber = Paint(0xffb53a, true);
            Put(arrow, "Uç", Turned(new Vector2(0, 0), new Vector2(150, 0), new Vector2(0, -230)), amber);
            Soft(arrow, P(0, .13f, 0), P(.12f, .26f, .12f), .02f, amber);
            StreetBuilder.SetLayer(arrow, StreetBuilder.Outside);
        }

        void Point(Vector3 eye, float far)
        {
            var (at, yaw) = DoorOf(clientFor);
            if (shop.Cafe) at += Quaternion.Euler(0, yaw, 0) * P(0, .55f, 1.35f); // dükkân tentesinin önünde dursun
            arrow.localPosition = at + P(0, 2.40f + .10f * Mathf.Sin(Time.time * 3.2f) + Mathf.Clamp(far - 8, 0, 60) * .035f, 0);
            arrow.localRotation = Quaternion.Euler(0, Time.time * 70, 0);
            arrow.localScale = Vector3.one * Mathf.Clamp(far / 11, .8f, 5);
        }

        internal void Give(DropData d)
        {
            float left = d.until - V.D.clock;
            int tip = V.HandOver(d);
            CareerMode.Save();
            runner.MoneyChanged();
            doneAt = Time.time;
            if (arrow) Destroy(arrow.gameObject);
            if (client?.Folk != null)
            {
                Bag(client.Folk.Frame, client.Folk.TrayAt + P(0, -.06f, .02f), 0, .8f);
                client.Folk.Hands = FolkHands.Tray;
                client.Folk.Mood = left > 0 ? 1 : -.4f;
                StreetBuilder.SetLayer(client.Folk.Frame, StreetBuilder.Outside);
            }
            ScreenSound.Play(tip > 0 ? "para" : "klik", .6f);
            string thanks = left < 0 ? "Buz gibi olmuş… Neyse, sağ ol." : new[] { "Eline sağlık, üstü kalsın.", "Dumanı üstünde, helal olsun!", "Patron kendi getiriyor, bu devirde! Sağ ol." }[d.id % 3];
            Ui.Toast(tip > 0 ? $"“{thanks}”  {Interface.Cash(tip)} bahşiş, hesap kasada." : $"“{thanks}”  Hesap kasada.");
        }

        void FreeClient()
        {
            client?.Free();
            client = null;
            clientFor = null;
            doneAt = -1;
            if (arrow) Destroy(arrow.gameObject);
        }

        /// <summary>Dışarıdayken üstte duran satır: nereye, ne kadar vakit, kaç metre.</summary>
        internal string Guide()
        {
            if (V.Parcel is not { } d || HouseMode.Eye == null) return null;
            int left = Mathf.CeilToInt(d.until - V.D.clock), far = Mathf.RoundToInt((Ground.TransformPoint(DoorOf(d).at) - HouseMode.Eye.transform.position).magnitude);
            return $"{V.Doors[d.door].Name}  ·  {(left > 0 ? $"{left} dk" : "geç kaldın")}  ·  {far} m";
        }
    }

    /// <summary>Kuryenin elektrikli scooterı: yuvarlak hatlı gövde, geniş ayaklık, arkasında ısı tutan kutu.</summary>
    internal sealed class Scooter
    {
        internal readonly Transform Root;
        internal static readonly Vector3 Seat = new(0, .265f, -.30f); // binenin kökü: ayaklar basamakta
        internal static Vector3 Grip(int side) => new(side * .27f, 1.005f, .235f);
        readonly Transform front, rear;
        readonly GameObject glow;
        readonly Material head, lensOff;
        readonly Transform lens, stand;
        Transform helmet;
        static readonly int[] colors = { 0xb3221f, 0x1f6f6a, 0xd9a32c };

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal Scooter(Transform parent, string name, int index)
        {
            Root = Shapes.Root(parent, "Scooter");
            int color = colors[index % colors.Length];
            Material paint = Finish(color, .74f, .08f), cream = Finish(0xf0e6d0, .6f), black = Finish(0x17171a, .3f), chrome = Finish(0xc8ccd0, .86f, .7f);
            front = Wheel(P(0, .215f, .60f), chrome, black);
            rear = Wheel(P(0, .215f, -.62f), chrome, black);
            // Ayaklık ve lastik şeritleri.
            Soft(Root, P(0, .225f, .04f), P(.34f, .07f, .70f), .03f, paint);
            for (int i = 0; i < 4; i++) Soft(Root, P(-.105f + i * .07f, .263f, .04f), P(.03f, .008f, .54f), .003f, black);
            // Ön siperlik, çamurluk ve gidon.
            var shield = Soft(Root, P(0, .60f, .415f), P(.42f, .70f, .055f), .026f, paint);
            shield.localEulerAngles = P(-13, 0, 0);
            var inner = Soft(Root, P(0, .60f, .385f), P(.34f, .60f, .03f), .012f, cream);
            inner.localEulerAngles = P(-13, 0, 0);
            Put(Root, "Ön çamurluk", Tube(Arc2(P(0, .215f, .60f), .255f, 10, 170, 14), .055f, 10), paint);
            foreach (int s in new[] { -1, 1 }) Line(Root, P(s * .055f, .215f, .60f), P(s * .045f, .62f, .44f), .026f, 0xb8bcc0);
            Put(Root, "Gidon boğazı", Tube(new[] { P(0, .88f, .335f), P(0, 1.00f, .285f) }, .034f, 10), paint);
            Put(Root, "Gidon", Tube(Smooth(6, P(-.31f, .995f, .215f), P(-.16f, 1.015f, .275f), P(.16f, 1.015f, .275f), P(.31f, .995f, .215f)), .013f, 8), chrome);
            foreach (int s in new[] { -1, 1 })
            {
                Put(Root, "Elcik", Tube(new[] { P(s * .22f, 1.003f, .250f), P(s * .325f, .993f, .207f) }, .019f, 10), black);
                Put(Root, "Ayna kolu", Tube(Smooth(4, P(s * .19f, 1.01f, .265f), P(s * .25f, 1.10f, .27f), P(s * .27f, 1.19f, .25f)), .006f, 6), chrome);
                var mirror = Ball(Root, P(s * .27f, 1.21f, .25f), P(.10f, .075f, .022f), 0xb8bcc0);
                mirror.localEulerAngles = P(0, s * -8, 0);
            }
            // Far.
            Soft(Root, P(0, 1.00f, .335f), P(.20f, .13f, .13f), .05f, paint);
            head = Finish(0xf6f0dc, .9f);
            lens = Shapes.Disc(Root, P(0, 1.00f, .405f), .105f, .016f, 0xfaf4e0);
            lens.localEulerAngles = P(90, 0, 0);
            lensOff = lens.GetComponent<Renderer>().sharedMaterial;
            var light = Shapes.Root(Root, "Far ışığı", P(0, 1.0f, .43f));
            light.localRotation = Quaternion.Euler(14, 0, 0);
            glow = light.gameObject;
            var l = glow.AddLight();
            l.type = LightType.Spot;
            l.intensity = 55;
            l.range = 15;
            l.spotAngle = 58;
            l.innerSpotAngle = 22;
            l.color = new Color(1, .93f, .78f);
            l.shadows = LightShadows.None;
            l.Only(1 << StreetBuilder.Outside | 1);
            glow.SetActive(false);
            // Arka gövde, sele, stop.
            Soft(Root, P(0, .50f, -.46f), P(.36f, .42f, .66f), .13f, paint);
            foreach (int s in new[] { -1, 1 }) Soft(Root, P(s * .172f, .47f, -.47f), P(.03f, .16f, .36f), .012f, cream);
            Soft(Root, P(0, .765f, -.36f), P(.30f, .10f, .58f), .045f, Finish(0x3a2418, .35f));
            Soft(Root, P(0, .56f, -.795f), P(.16f, .06f, .03f), .012f, Paint(0xd02018, true));
            Soft(Root, P(0, .43f, -.80f), P(.19f, .11f, .012f), .004f, cream);
            StreetKit.Sign(Root, $"34 PKT {101 + index}", P(0, .43f, -.809f), .045f, new Color(.08f, .08f, .1f), 0);
            Put(Root, "Arka çamurluk", Tube(Arc2(P(0, .215f, -.62f), .25f, 20, 160, 10), .05f, 8), black);
            // Kutu: iki yanında ve arkasında dükkânın adı.
            foreach (int s in new[] { -1, 1 }) Line(Root, P(s * .13f, .74f, -.62f), P(s * .13f, .86f, -.72f), .018f, 0x2a2a2c);
            var box = Shapes.Root(Root, "Kutu", P(0, 1.10f, -.80f));
            Soft(box, default, P(.48f, .44f, .46f), .035f, cream);
            Soft(box, P(0, .195f, 0), P(.50f, .07f, .48f), .03f, paint);
            Soft(box, P(0, -.02f, -.235f), P(.03f, .05f, .02f), .006f, chrome);
            string sign = name.Contains(" ") ? name[..name.LastIndexOf(' ')] : name;
            var ink = new Color((color >> 16 & 255) / 255f, (color >> 8 & 255) / 255f, (color & 255) / 255f);
            foreach (var (at, yaw) in new[] { (P(.242f, 0, 0), 270f), (P(-.242f, 0, 0), 90f), (P(0, .02f, -.232f), 0f) })
            {
                StreetKit.Sign(box, sign.ToUpper(ScreenKit.Turkish), at + P(0, .05f, 0), Mathf.Min(.075f, .72f / Mathf.Max(6, sign.Length)), ink, yaw);
                StreetKit.Sign(box, "sıcak sıcak kapında", at + P(0, -.06f, 0), .034f, new Color(.3f, .22f, .16f), yaw);
            }
            // Yan ayak.
            stand = Shapes.Root(Root, "Ayak");
            Line(stand, P(-.10f, .20f, -.08f), P(-.22f, .01f, -.02f), .018f, 0x8a8e92);
            foreach (var c in Root.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            var hit = Root.gameObject.AddComponent<BoxCollider>();
            hit.center = P(0, .65f, -.1f);
            hit.size = P(.5f, 1.3f, 1.7f);
        }

        Transform Wheel(Vector3 at, Material rim, Material tyre)
        {
            var w = Shapes.Root(Root, "Teker", at);
            Put(w, "Lastik", Tube(Arc2(default, .165f, 0, 360, 28), .05f, 10, true), tyre);
            Put(w, "Jant", Tube(Arc2(default, .115f, 0, 360, 24), .014f, 6, true), rim);
            for (int i = 0; i < 5; i++) { float a = i * 72 * Mathf.Deg2Rad; Put(w, "Kol", Tube(new[] { default, P(0, Mathf.Sin(a) * .115f, Mathf.Cos(a) * .115f) }, .012f, 6), rim); }
            var hub = Shapes.Disc(w, default, .07f, .09f, 0xb8bcc0);
            hub.localEulerAngles = P(0, 0, 90);
            return w;
        }

        // Tekerin düzleminde (YZ) yay; tam turda uç yinelenmez.
        static List<Vector3> Arc2(Vector3 c, float r, float from, float to, int steps)
        {
            var list = new List<Vector3>();
            int n = to - from >= 360 ? steps : steps + 1;
            for (int i = 0; i < n; i++) { float a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad; list.Add(c + P(0, Mathf.Sin(a) * r, Mathf.Cos(a) * r)); }
            return list;
        }

        internal void Roll(float metres)
        {
            foreach (var w in new[] { front, rear }) w.Rotate(metres / .215f * Mathf.Rad2Deg, 0, 0, Space.Self);
        }

        internal void Lamp(bool on)
        {
            if (!glow || glow.activeSelf == on) return;
            glow.SetActive(on);
            lens.GetComponent<Renderer>().sharedMaterial = on ? Paint(0xfff0c8, true) : lensOff;
        }

        internal void Stand(bool down) { if (stand) stand.gameObject.SetActive(down); }

        /// <summary>Sürücüyü seleye oturtur: eller gidonda, kask başta, ayak kapalı.</summary>
        internal void Take(Folk f)
        {
            f.Frame.SetParent(Root, false);
            f.Frame.localPosition = Seat;
            f.Frame.localRotation = Quaternion.identity;
            f.Sitting = true;
            f.Hands = FolkHands.Swing;
            f.Bend = 9;
            (f.LeftGoal, f.RightGoal) = (Grip(-1) - Seat, Grip(1) - Seat);
            StreetBuilder.SetLayer(f.Frame, StreetBuilder.Outside);
            Helmet(f, true);
            Stand(false);
        }

        // Kasketi olanın şapkası kaskın altında görünmez olur, inince geri gelir.
        static Material nothing;
        readonly List<(Renderer r, Material[] had)> hats = new();
        void Bare(Folk f, bool on)
        {
            foreach (var (r, had) in hats) if (r) r.sharedMaterials = had;
            hats.Clear();
            if (!on || !(Resources.Load<Shader>("Shaders/MasaYazisi") is { } clear)) return;
            if (!nothing) { nothing = new Material(clear) { name = "Görünmez", mainTexture = Texture2D.whiteTexture }; nothing.SetColor("_Color", Color.clear); }
            foreach (var r in f.Frame.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mats = r.sharedMaterials;
                if (!System.Array.Exists(mats, m => m && m.name.Contains("_Hat"))) continue;
                hats.Add((r, r.sharedMaterials));
                for (int i = 0; i < mats.Length; i++) if (mats[i] && mats[i].name.Contains("_Hat")) mats[i] = nothing;
                r.sharedMaterials = mats;
            }
        }

        /// <summary>Kask: başın üstüne oturur, siperliği önde.</summary>
        internal void Helmet(Folk f, bool on)
        {
            if (helmet) Object.Destroy(helmet.gameObject);
            helmet = null;
            Bare(f, on);
            if (!on) return;
            var bone = f.Bone("Head");
            if (!bone) return;
            helmet = Shapes.Root(f.Frame, "Kask");
            helmet.position = f.HeadTop + f.Frame.up * -.105f;
            helmet.localRotation = Quaternion.identity;
            Ball(helmet, P(0, .01f, -.012f), P(.335f, .30f, .36f), 0xf0e6d0);
            Soft(helmet, P(0, -.02f, .165f), P(.26f, .025f, .11f), .01f, Finish(0x17171a, .5f));
            Soft(helmet, P(0, .045f, -.012f), P(.342f, .035f, .366f), .017f, Finish(colors[0], .7f));
            foreach (var c in helmet.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            StreetBuilder.SetLayer(helmet, StreetBuilder.Outside);
            helmet.SetParent(bone, true);
        }
    }
}
