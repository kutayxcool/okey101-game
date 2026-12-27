using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    /// <summary>
    /// Tanıdık müşteriler: saati gelince sokaktaki yerlerinde dururlar, oyuncu uzaktayken kurulur ve kaldırılırlar.
    /// Tattıkları malın hâli üstlerinde görünür. Kurallar CareerState.Buyers.cs'tedir.
    /// </summary>
    internal sealed class CityBuyers : MonoBehaviour
    {
        internal static CityBuyers Current { get; private set; }
        static CareerState S => CareerMode.State;
        const float Near = 46, Gone = 58;

        internal sealed class One
        {
            public int Id;
            public Folk F;
            public BuyerMood Mood;
            public Transform Mark;
            public Vector3 Seat;
            public float Owed, TalkUntil, Hop = -1, Gave = -9;   // Hop: konteynerden çıkışının başı; Gave: malı aldığı an
            public int Nook = -1;
            public Transform Pack;
        }

        readonly One[] all = new One[CareerState.BuyerCount];
        readonly Vector3?[] seats = new Vector3?[CareerState.BuyerCount];
        CareerRunner runner;
        float scan, post;
        int heard = -1;

        internal static void Begin(Transform root, CareerRunner runner)
        {
            var me = Group(root, "Tanıdık müşteriler", new Vector3(-StreetBuilder.Offset.x, 0, 0)).gameObject.AddComponent<CityBuyers>();
            me.runner = runner;
            Current = me;
        }

        internal One Shown(int id) => all[id];
        /// <summary>Müşterinin durduğu yer, evin yerelinde.</summary>
        internal Vector3 Seat(int id) => HouseMode.Root.InverseTransformPoint(transform.TransformPoint(Place(id)));

        // ---------- Ara sokakta buluşma ----------

        const float MeetFor = 420;
        readonly int[] nooks = Filled(), slots = new int[CareerState.BuyerCount];
        readonly float[] until = new float[CareerState.BuyerCount];
        static int[] Filled() { var n = new int[CareerState.BuyerCount]; System.Array.Fill(n, -1); return n; }

        /// <summary>Müşteri kuytuda mı? Orada alışveriş görülmez.</summary>
        internal bool Tucked(int id)
        {
            if (all[id] is { } o && o.Nook >= 0) return o.Hop < 0;
            var p = Place(id);
            foreach (var (x, z, _) in RichCity.Nooks) if ((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) < 49) return true;
            return false;
        }
        internal bool Meeting(int id) => nooks[id] >= 0;

        /// <summary>Müşteriyi en yakın kuytuya çağırır: oyuncu bakmıyorken gider, önce varan bekler. Dönen: buluşma yeri.</summary>
        internal Vector3 Meet(int id)
        {
            var b = CareerState.Buyers[id];
            int nook = RichCity.NookBy(b.X, b.Z), slot = 0;
            for (int i = 0; i < nooks.Length; i++) if (i != id && nooks[i] == nook) slot = Mathf.Max(slot, slots[i] + 1);
            (nooks[id], slots[id], until[id]) = (nook, slot % 4, Time.time + MeetFor);
            var at = Corner(nook, slot % 4);
            CityMap.Aim(b.Name, at.x, at.z);
            return at;
        }

        // Konteynerin iki yanı: ikişer kişi.
        Vector3 Corner(int nook, int slot)
        {
            var (x, z, yaw) = RichCity.Nooks[nook];
            var turn = Quaternion.Euler(0, yaw, 0);
            var at = new Vector3(x, 0, z);
            if (CityBins.AtNook(nook) is { } bin) { at = transform.InverseTransformPoint(bin.position); turn = Quaternion.Inverse(transform.rotation) * bin.rotation; }
            at += turn * new Vector3((slot % 2 == 0 ? 1 : -1) * (1.65f + slot / 2 * .85f), 0, .35f);
            return Settle(transform, at.x, at.z);
        }

        /// <summary>Alışveriş bitti: malı alır, oyuncu uzaklaşınca kendi yerine döner.</summary>
        internal void Take(int id)
        {
            if (all[id] is not { } o) return;
            o.Gave = Time.time;
            if (!o.Pack)
            {
                o.Pack = Shapes.Root(o.F.Frame, "Aldığı paket", new Vector3(.13f, 1.16f, .44f));
                Shapes.Box(o.Pack, default, new Vector3(.12f, .08f, .09f), 0xc99a5a);
                Shapes.Box(o.Pack, default, new Vector3(.125f, .085f, .014f), 0xf0e0b0);
                foreach (var c in o.Pack.GetComponentsInChildren<Collider>()) Destroy(c);
                StreetBuilder.SetLayer(o.Pack, StreetBuilder.Outside);
            }
            o.Pack.gameObject.SetActive(true);
            if (nooks[id] >= 0) until[id] = Time.time + 6;
        }

        // Meydanın zemini uzaktayken kapalıdır: zemini bulunmayan yer saklanmaz, yaklaşınca yeniden aranır.
        Vector3 Place(int id)
        {
            if (nooks[id] >= 0) return Corner(nooks[id], slots[id]);
            if (seats[id] is { } known) return known;
            var p = Settle(transform, CareerState.Buyers[id].X, CareerState.Buyers[id].Z);
            if (p.y > -.02f) seats[id] = p; else p.y = .12f;
            return p;
        }

        // Yazılı yer bir direğe ya da banka denk gelirse yanındaki ilk boş noktaya kayar.
        internal static Vector3 Settle(Transform transform, float x, float z)
        {
            float from = CityHill.Over(new Vector3(x, Apartman.StreetY, z)) ? CityHill.High(x, z) : .12f;
            for (int k = 0; k < 41; k++)
            {
                float turn = k * 2.4f, r = .32f * Mathf.Sqrt(k);
                var p = new Vector3(x + r * Mathf.Cos(turn), from, z + r * Mathf.Sin(turn));
                if (!Physics.Raycast(transform.TransformPoint(p + Vector3.up * 1.2f), Vector3.down, out var h, 2.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                p.y = transform.InverseTransformPoint(h.point).y;
                // Ayakların bastığı yer düz olsun: eşik, basamak ve bordür kenarı atlanır.
                bool flat = true;
                for (int q = 0; q < 6 && flat; q++)
                {
                    var foot = p + new Vector3(.24f * Mathf.Cos(q * 1.0472f), 1.2f, .24f * Mathf.Sin(q * 1.0472f));
                    flat = Physics.Raycast(transform.TransformPoint(foot), Vector3.down, out var g, 2.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && Mathf.Abs(g.point.y - h.point.y) < (from > 1 ? .12f : .03f);
                }
                if (!flat) continue;
                if (Physics.CheckCapsule(transform.TransformPoint(p + Vector3.up * .5f), transform.TransformPoint(p + Vector3.up * 1.5f), .3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                return p;
            }
            return new Vector3(x, from, z);
        }

        void Update()
        {
            if (S == null || !HouseMode.Eye || !CareerMode.Active) return;
            var eye = HouseMode.Eye.transform;
            var me = transform.InverseTransformPoint(eye.position);
            if (Time.time > scan)
            {
                scan = Time.time + .5f;
                for (int i = 0; i < all.Length; i++)
                {
                    var b = CareerState.Buyers[i];
                    if (nooks[i] >= 0 && (Time.time > until[i] || !S.BuyerOut(i))) nooks[i] = -1;
                    if (nooks[i] >= 0 || all[i] is { Nook: >= 0 }) { Move(i, me, eye); continue; }
                    float far = new Vector2(b.X - me.x, b.Z - me.z).magnitude;
                    bool level = me.y is > -4 and < 26;
                    bool on = S.BuyerOut(i) && level && far < (all[i] == null ? Near : Gone);
                    // Gözün önünde belirmez ve kaybolmaz: dönmesi ya da uzaklaşması beklenir. Işınlanınca hemen kurulur.
                    bool seen = far < 32 && Vector3.Angle(eye.forward, transform.TransformPoint(new Vector3(b.X, 1.2f, b.Z)) - eye.position) < 50 && Time.time - moved > 1.5f;
                    if (all[i] != null && seats[i] == null) { all[i].Seat = Place(i); all[i].F.Frame.localPosition = all[i].Seat; all[i].Mood.Begin(all[i].F, all[i].Seat); }
                    if (on == (all[i] != null) || seen || all[i] != null && FightMark.Holds(all[i].F)) continue;
                    if (on) all[i] = Make(i); else { all[i].F.Free(); all[i] = null; }
                }
            }
            if ((me - last).magnitude > 12) moved = Time.time;
            last = me;
            if (Time.time > post) { post = Time.time + 2; News(); }
            foreach (var o in all) if (o != null && !FightMark.Holds(o.F)) Live(o, eye);
        }

        // Buluşmaya giden ya da dönen: bulunduğu yerden kimse bakmıyorken kalkar. Oyuncu kuytuya ondan önce varırsa konteynerin içinden çıkar.
        void Move(int i, Vector3 me, Transform eye)
        {
            var o = all[i];
            if (o != null)
            {
                if (o.Nook == nooks[i] || FightMark.Holds(o.F) || Shows(o.F.Frame.position)) return;
                o.F.Free();
                all[i] = null;
                return;
            }
            if (nooks[i] < 0) return;
            var at = Place(i);
            float far = new Vector2(at.x - me.x, at.z - me.z).magnitude;
            bool late = far < 8;
            if (far > Near || !late && Shows(transform.TransformPoint(at)) || CityBins.Inside) return;
            all[i] = o = Make(i);
            if (o == null) return;
            o.Nook = nooks[i];
            if (late && Shows(transform.TransformPoint(at)) && CityBins.AtNook(o.Nook)) { o.Hop = Time.time; ScreenSound.Play("klik", .6f); runner.Ui.Toast($"{CareerState.Buyers[i].Name}: “{Lang.T("Buradayım, buradayım! Kimse görmedi, değil mi?")}”"); }

            bool Shows(Vector3 world)
            {
                var d = world + Vector3.up - eye.position;
                return d.magnitude < 34 && Vector3.Angle(eye.forward, d) < 55 && CityCrowd.Sight(world + Vector3.up * 1.4f, eye.position);
            }
        }

        // Konteynerden yerine bir yay çizerek atlar.
        void Hop(One o)
        {
            float k = (Time.time - o.Hop) / .75f;
            var bin = CityBins.AtNook(o.Nook);
            if (k >= 1 || !bin) { o.F.Frame.localPosition = o.Seat; o.Hop = -1; return; }
            var from = transform.InverseTransformPoint(bin.position + Vector3.up * .15f);
            o.F.Frame.localPosition = Vector3.Lerp(from, o.Seat, k) + Vector3.up * (1.5f * 4 * k * (1 - k));
        }

        Vector3 last;
        float moved = -9;

        One Make(int id)
        {
            var b = CareerState.Buyers[id];
            int look = Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, b.Outfit), Cosmetics.Slot.Hair, b.Hair);
            var f = Folk.Create(transform, b.Style, look, 40 + id * 3);
            if (f == null) return null;
            f.Dress(look);
            var at = Place(id);
            f.Frame.name = b.Name;
            f.Frame.localPosition = at;
            f.Frame.localRotation = Quaternion.Euler(0, b.Yaw, 0);
            var o = new One { Id = id, F = f, Seat = at };
            o.Mood = f.Frame.gameObject.AddComponent<BuyerMood>();
            o.Mood.Begin(f, at);
            var hit = f.Frame.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new Vector3(0, .95f, 0);
            hit.size = new Vector3(.66f, 1.85f, .66f);
            var act = f.Frame.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => o.Nook < 0 && Meeting(id) ? $"{b.Name}  ·  sen git, arkandan gelecek" : S.OrderOf(id) != null ? $"{b.Name}  ·  siparişini bekliyor" : S.Knows(id) ? $"{b.Name}  ·  konuş" : $"{b.Name}  ·  tanış";
            act.Available = () => !FightMark.Holds(f);
            act.Use = () => { o.TalkUntil = Time.time + 3; runner.Ui.BuyerTalk(id); };
            // Sipariş bekleyenin başında dönen paket.
            o.Mark = Shapes.Root(f.Frame, "Sipariş işareti", new Vector3(0, 2.18f, 0));
            Shapes.Box(o.Mark, default, new Vector3(.17f, .13f, .17f), 0xe8a83a);
            Shapes.Box(o.Mark, default, new Vector3(.18f, .135f, .035f), 0xf4ecd8);
            Shapes.Box(o.Mark, default, new Vector3(.035f, .135f, .18f), 0xf4ecd8);
            foreach (var c in o.Mark.GetComponentsInChildren<Collider>()) Destroy(c);
            StreetBuilder.SetLayer(f.Frame, StreetBuilder.Outside);
            var dare = FightMark.Put(f, FoeKind.Buyer, id, b.Name, 1 + id % 3);
            dare.Can = () => o.Hop < 0;
            dare.Home = () => o.Seat;
            return o;
        }

        void Live(One o, Transform eye)
        {
            if (o.Hop >= 0) Hop(o);
            bool holds = Time.time < o.Gave + 2.2f;
            if (o.Pack && o.Pack.gameObject.activeSelf != holds) o.Pack.gameObject.SetActive(holds);
            o.F.RightGoal = holds ? new Vector3(.13f, 1.10f, .42f) : null;
            bool waits = S.OrderOf(o.Id) != null;
            if (o.Mark.gameObject.activeSelf != waits) o.Mark.gameObject.SetActive(waits);
            if (waits)
            {
                o.Mark.localPosition = new Vector3(0, 2.18f + .05f * Mathf.Sin(Time.time * 2.4f), 0);
                o.Mark.localRotation = Quaternion.Euler(0, Time.time * 70, 0);
            }
            var d = o.F.Frame.position - eye.position;
            float far = d.magnitude;
            bool close = far < 4.5f && !CareerMode.AtTable;
            o.F.Look = close ? eye.position : null;
            o.F.Talking = Time.time < o.TalkUntil;
            o.F.Mood = S.Knows(o.Id) ? .3f + S.Regard(o.Id) * .007f : 0;
            // Yaklaşana döner, giden olunca yola bakar.
            float yaw = CareerState.Buyers[o.Id].Yaw;
            if (close) { var to = transform.InverseTransformDirection(-d); yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; }
            if (!o.Mood.Busy) o.F.Frame.localRotation = Quaternion.RotateTowards(o.F.Frame.localRotation, Quaternion.Euler(0, yaw, 0), Time.deltaTime * 160);
            o.Owed += Time.deltaTime;
            bool seen = far < 60 && Vector3.Angle(eye.forward, d) < 58;
            int every = !seen ? 6 : far > 26 ? 3 : far > 14 ? 2 : 1;
            if ((Time.frameCount + o.Id) % every != 0) return;
            o.F.Tick(o.Owed, 0);
            o.Owed = 0;
        }

        // Sabah dokuzda düşen siparişler telefona yazılır.
        void News()
        {
            if (S.Data.minute < 9 * 60 || heard == S.Data.day) return;
            var orders = S.PhoneOrders;
            heard = S.Data.day;
            bool fresh = false;
            foreach (var o in orders) fresh |= !o.taken;
            if (!fresh || S.Shouted == S.Data.day) return;
            S.Shouted = S.Data.day;
            foreach (var o in orders) if (!o.taken) S.Receive(CareerState.Buyers[o.buyer].Name, Ask(o));
            CareerMode.Save();
        }

        /// <summary>Siparişin tek cümlesi.</summary>
        internal static string Ask(BuyerOrder o) => o.trip < 0
            ? $"{o.count} paket {CareerState.BrewNames[o.brew]} lazım. En geç {Hour(o.until)} gibi getir, yerimi biliyorsun."
            : $"{o.count} paket {CareerState.BrewNames[o.brew]} lazım, içinde {CareerState.Trips[o.trip].Name} hâli olsun. En geç {Hour(o.until)} gibi getir.";
        internal static string Hour(int minute) => $"{minute / 60 % 24:00}:{minute % 60:00}";

        /// <summary>Müşteri malı tattı: hâlleri üstünde görünür.</summary>
        internal void Taste(int id, int trips) { if (all[id] != null) all[id].Mood.Feel(trips); }
    }

    /// <summary>Tattığı malın müşterideki hâli: büyür, küçülür, zıplar, döner, alev ya da baloncuk çıkarır. On dört saniye sürer.</summary>
    internal sealed class BuyerMood : MonoBehaviour
    {
        const float Lasts = 14;
        Folk who;
        Vector3 seat;
        int trips;
        float until, puff, said;
        Light lamp;
        Transform ball, ears;
        internal bool Busy => Time.time < until && (On(Trip.Disco) || On(Trip.Upside));
        bool On(Trip t) => (trips >> (int)t & 1) == 1;

        internal void Begin(Folk f, Vector3 at) => (who, seat) = (f, at);

        internal void Feel(int mask)
        {
            (trips, until, said) = (mask, Time.time + Lasts, Time.time + .7f);
            Clean();
        }

        // Önceki hâlin ışığı, topu ve kulakları yenisinde kalmaz.
        void Clean()
        {
            if (lamp) Destroy(lamp.gameObject);
            if (ball) Destroy(ball.gameObject);
            if (ears) Destroy(ears.gameObject);
            (lamp, ball, ears) = (null, null, null);
        }

        void Update()
        {
            if (trips == 0) return;
            float left = until - Time.time, t = Time.time;
            var frame = who.Frame;
            if (left <= 0)
            {
                trips = 0;
                frame.localScale = Vector3.one;
                frame.localPosition = seat;
                var e = frame.localEulerAngles;
                frame.localEulerAngles = new Vector3(0, e.y, 0);
                Clean();
                return;
            }
            float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Min(Lasts - left, left) * 1.6f));
            float size = 1 + k * ((On(Trip.Giant) ? .45f : 0) - (On(Trip.Tiny) ? .55f : 0));
            float up = (On(Trip.Feather) ? .42f + .10f * Mathf.Sin(t * 1.9f) : 0) + (On(Trip.Bouncy) ? .5f * Mathf.Abs(Mathf.Sin(t * 5.2f)) : 0) + (On(Trip.Hiccup) ? .16f * Mathf.Max(0, Mathf.Sin(t * 2.6f) * 4 - 3) : 0);
            float flip = On(Trip.Upside) ? 180 * k : 0;
            frame.localScale = new Vector3(size, size * (On(Trip.Giggle) ? 1 + .025f * Mathf.Sin(t * 26) : 1), size);
            // Baş aşağı dönenin başı yere değmesin.
            frame.localPosition = seat + Vector3.up * (up * k + (On(Trip.Upside) ? 1.95f * size * k : 0));
            float yaw = frame.localEulerAngles.y + (On(Trip.Disco) ? 150 * k * Time.deltaTime : 0);
            frame.localRotation = Quaternion.Euler(0, yaw, flip + (On(Trip.Slow) || On(Trip.Deep) ? 7 * k * Mathf.Sin(t * 1.1f) : 0));
            bool shine = On(Trip.Disco) || On(Trip.Rainbow);
            if (shine && !lamp)
            {
                lamp = Shapes.Root(frame, "Renkli ışık", new Vector3(0, 1.5f, .9f)).gameObject.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = 3.2f;
                lamp.shadows = LightShadows.None;
            }
            if (lamp)
            {
                lamp.color = Color.HSVToRGB(Mathf.Repeat(t * (On(Trip.Disco) ? .9f : .35f), 1), .8f, 1);
                lamp.intensity = 4 * k;
            }
            // Disko: başının üstünde dönen aynalı top. Miyav: iki turuncu kulak.
            if (On(Trip.Disco) && !ball)
            {
                ball = Shapes.Root(frame, "Disko topu", new Vector3(0, 2.42f, 0));
                Shapes.Ball(ball, default, Vector3.one * .30f, 0xb8c4d0).GetComponent<Renderer>().sharedMaterial = PlaceKit.Finish(0xc8d2dc, .95f, .9f);
                for (int i = 0; i < 46; i++)
                {
                    float y = 1 - (i + .5f) * 2 / 46, r = Mathf.Sqrt(1 - y * y), a = i * 2.39996f;
                    var way = new Vector3(r * Mathf.Cos(a), y, r * Mathf.Sin(a));
                    Shapes.Box(ball, way * .15f, new Vector3(.034f, .034f, .008f), i % 3 == 0 ? 0xff5a9a : i % 3 == 1 ? 0x5ad0ff : 0xffe26a, i % 2 == 0).localRotation = Quaternion.LookRotation(way);
                }
                foreach (var c in ball.GetComponentsInChildren<Collider>()) Destroy(c);
                StreetBuilder.SetLayer(ball, StreetBuilder.Outside);
            }
            if (ball) (ball.localRotation, ball.localScale) = (Quaternion.Euler(0, t * 120, 0), Vector3.one * k);
            if (On(Trip.Meow) && !ears)
            {
                ears = Shapes.Root(frame, "Kedi kulakları", default);
                foreach (int s in new[] { -1, 1 })
                {
                    // Üçgen levha dik durur: ucu yukarı, içi pembe yüzü öne.
                    var ear = Shapes.Root(ears, "Kulak", new Vector3(s * .078f, -.045f, 0));
                    ear.localRotation = Quaternion.Euler(0, 0, -s * 14);
                    PlaceKit.Put(ear, "Dış", PlaceKit.Prism(new[] { new Vector2(-.062f, 0), new Vector2(.062f, 0), new Vector2(0, .145f) }, .034f), PlaceKit.Finish(0xe88a3a, .2f), new Vector3(0, 0, .017f)).localRotation = Quaternion.Euler(-90, 0, 0);
                    PlaceKit.Put(ear, "İç", PlaceKit.Prism(new[] { new Vector2(-.034f, .018f), new Vector2(.034f, .018f), new Vector2(0, .10f) }, .006f), PlaceKit.Finish(0xf6a8b0, .2f), new Vector3(0, 0, .022f)).localRotation = Quaternion.Euler(-90, 0, 0);
                }
                StreetBuilder.SetLayer(ears, StreetBuilder.Outside);
            }
            if (ears) { ears.position = who.HeadTop; ears.localScale = Vector3.one * k; }
            if (!CareerTrips.Current) return;
            if ((puff -= Time.deltaTime) <= 0)
            {
                puff = .07f;
                CareerTrips.Current.Breathe(who.Mouth, frame.forward, frame.position, trips, size, Lasts - left);
            }
            if (t > said)
            {
                said = t + Random.Range(2.6f, 4.2f);
                CareerTrips.Current.Speak(transform.position + Vector3.up * 1.5f, trips);
            }
        }
    }
}
