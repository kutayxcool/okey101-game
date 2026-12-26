using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Okey.Game
{
    /// <summary>
    /// Oyuncunun araçları: park yerleri, binip inme ve sürüş. Sürüş kolaydır: W gaz, S fren, A/D dönüş, Boşluk el freni,
    /// V kamera, F korna, R pompada depo doldurur ve sanayide atölyeye girer, E iner. Yürüyen gövde aracın üstünde taşınır; konumu okuyan her şey (ortak mahalle, sınır) aynı kalır.
    /// Arabanın kendi yol tutuşu CityRides.Car.cs'tedir.
    /// </summary>
    internal sealed partial class CityRides : MonoBehaviour
    {
        internal static CityRides Current { get; private set; }
        internal static RideData Riding => Current ? Current.on : null;

        sealed class Bike { public RideData D; public Vehicle M; public float Left = -99; }

        CareerRunner runner;
        Transform yard;                 // araçların kökü, mahallenin uzayında
        readonly List<Bike> bikes = new();
        CareerState S => CareerMode.State;

        RideData on;
        Vehicle bike;
        Folk rider;
        readonly RiderHelmet helmet = new();
        CharacterController body;
        AudioSource engine, skid, horn;
        float v, yaw, handle, lean, squat, fall, lift, hurtAt, noteUntil, warnAt, crashYaw;
        Vector3 safe;
        // Kamera
        static bool first;              // kendi gözünden
        float orbit, tilt, orbitAt, camYaw, shake, near, rise;

        internal float Speed => v;
        internal float Kmh => Mathf.Abs(v) * 3.6f;
        internal float Heading => yaw;
        internal bool FirstPerson { get => first; set => first = value; }
        internal Vehicle Machine => bike;
        internal Folk Driver => rider;
        /// <summary>Durağın taksisi: kayda girmez, mesai bitince kalkar.</summary>
        internal RideData Loan { get; private set; }
        /// <summary>Çalışırken çarpınca: çarpma hızı, m/sn.</summary>
        internal event System.Action<float> Hit;

        internal void Lend(RideData d)
        {
            if (d == null && on != null && on == Loan) Dismount();
            Loan = d;
            Refresh();
        }
        internal Vehicle MachineOf(RideData d) => bikes.Find(b => b.D == d)?.M;
        IEnumerable<RideData> All { get { foreach (var d in S.Rides) yield return d; if (Loan != null) yield return Loan; } }

        internal static CityRides Begin(Transform root, CareerRunner owner)
        {
            var r = root.gameObject.AddComponent<CityRides>();
            r.runner = owner;
            r.yard = Shapes.Root(root, "Araçlar");
            r.Refresh();
            return Current = r;
        }

        void OnDestroy() { if (Current == this) Current = null; }

        // ---------- Park ----------

        static Vector3 World(float x, float y, float z) => HouseMode.Root.TransformPoint(new Vector3(x, y, z));

        /// <summary>Kayıttaki araçları yerlerine koyar; satılan kalkar, alınan gelir.</summary>
        internal void Refresh()
        {
            for (int i = bikes.Count - 1; i >= 0; i--)
                if (!S.Rides.Contains(bikes[i].D) && bikes[i].D != Loan)
                {
                    if (bikes[i].D == on) Drop(); // ortak dünyada arkadaş satmış
                    Destroy(bikes[i].M.Root.gameObject); bikes.RemoveAt(i);
                }
            foreach (var d in All)
            {
                var b = bikes.Find(x => x.D == d);
                var look = new RideLook(d);
                // Boyası, plakası ya da neonu değişen araç yeniden kurulur; binili olan atölyede inilince değişir.
                if (b != null && d != on && !b.M.Look.Equals(look)) { Destroy(b.M.Root.gameObject); bikes.Remove(b); b = null; }
                if (b == null)
                {
                    b = new Bike { D = d, M = Vehicle.Make(yard, d.model, look) };
                    bikes.Add(b);
                    var data = d;
                    var act = b.M.Root.gameObject.AddComponent<HouseInteractable>();
                    act.DynamicPrompt = () => Vehicle.Hop(CareerState.RideModels[data.model]) + (data.wear >= 40 ? $"  ·  hasar %{Mathf.RoundToInt(data.wear)}" : "") + (CareerState.Fuel(data) <= CareerState.LowFuel ? (CareerState.RideModels[data.model].Petrol ? $"  ·  yakıt %{Mathf.CeilToInt(CareerState.Fuel(data))}" : $"  ·  pil %{Mathf.CeilToInt(CareerState.Fuel(data))}") : "");
                    act.Use = () => Mount(data);
                }
                if (d != on) Park(b);
            }
            CityYard.Refresh();
            if (CityGallery.Current) CityGallery.Current.Refresh();
        }

        void Park(Bike b)
        {
            var d = b.D;
            b.M.Root.localPosition = new Vector3(d.x, Ground(d.x, d.z, b.M), d.z) - StreetBuilder.Offset;
            b.M.Root.localRotation = Quaternion.Euler(0, d.yaw, 0);
            b.M.Down(true);
            b.M.Lamp(false);
            b.M.Neon(Motor.Dark);
        }

        /// <summary>Araç atölyenin tablasındayken yerinde görünmez.</summary>
        internal void Show(RideData d, bool shown)
        {
            var b = bikes.Find(x => x.D == d);
            if (b != null) b.M.Root.gameObject.SetActive(shown);
        }
        /// <summary>Depo dolarken araç kıpırdamaz.</summary>
        internal void Still(RideData d) { if (d == on) v = 0; }
        /// <summary>Deponun kapağı, dünya uzayında; arabada pompaya bakan yandadır.</summary>
        internal Vector3 Tank(RideData d, Vector3 pump)
        {
            var m = bikes.Find(b => b.D == d).M;
            var cap = m.Cap;
            if (m.Car && m.Root.InverseTransformPoint(pump).x < 0) cap.x = -cap.x;
            return m.Root.TransformPoint(cap);
        }

        // Noktanın zemini (ev kökünün yerelinde); kapalı semtin zemini bulunamazsa yol yüzeyi.
        static readonly RaycastHit[] under = new RaycastHit[12];
        static float Ground(float x, float z, Vehicle self)
        {
            float best = Apartman.StreetY;
            int n = Physics.RaycastNonAlloc(World(x, Apartman.StreetY + 1.2f, z), Vector3.down, under, 2.2f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!under[i].transform.IsChildOf(self.Root) && !under[i].transform.IsChildOf(HouseMode.Walker.transform) && under[i].normal.y > .8f)
                    best = Mathf.Max(best, HouseMode.Root.InverseTransformPoint(under[i].point).y);
            return best;
        }

        /// <summary>Yolun ortasına bırakılan aracı kaldırar: küçüğü en yakın kaldırıma, arabayı sanayideki garaja.</summary>
        internal void Tow(RideData d, Vector3 aside)
        {
            string name = CareerState.RideModels[d.model].Name;
            if (CareerState.RideModels[d.model].Car && CityWorks.Current && CityWorks.Current.Bring(d)) { runner.Ui.Toast($"{name} yolu kapatıyordu, sanayideki garaja çekildi."); return; }
            (d.x, d.z) = (d.x + aside.x, d.z + aside.z);
            Park(bikes.Find(b => b.D == d));
            runner.Ui.Toast($"{name} yolu kapatıyordu, esnaf kenara çekti.");
        }

        /// <summary>Aracın sürücüsüz geçirdiği süre, saniye.</summary>
        internal float Idle(RideData d) => bikes.Find(b => b.D == d) is { } b && d != on ? Time.time - b.Left : 0;

        /// <summary>Park etmiş araçların yolu kapatan noktaları; arabanın burnu ve kuyruğu ayrı sayılır.</summary>
        internal IEnumerable<(RideData d, Vector3 at)> Parked
        {
            get
            {
                foreach (var b in bikes)
                    if (b.D != on && b.M.Root.gameObject.activeSelf)
                        foreach (var p in Along(b.M)) yield return (b.D, p);
            }
        }
        /// <summary>Sürülen aracın aynı noktaları.</summary>
        internal IEnumerable<Vector3> Mine { get { if (bike != null) foreach (var p in Along(bike)) yield return p; } }

        static IEnumerable<Vector3> Along(Vehicle m)
        {
            var at = m.Root.localPosition;
            yield return at;
            if (!m.Car) yield break;
            var nose = m.Root.localRotation * Vector3.forward * (m.Nose - .5f);
            yield return at + nose;
            yield return at - nose;
        }

        /// <summary>Bu yere bu model sığar mı: öbür araçlara değmez. Yerler evin kökünün uzayındadır.</summary>
        internal static bool Free(int model, float x, float z, float yaw, RideData self = null)
        {
            foreach (var o in Current ? Current.All : CareerMode.State.Rides)
            {
                if (o == self) continue;
                foreach (var (a, ra) in Rounds(model, x, z, yaw))
                    foreach (var (b, rb) in Rounds(o.model, o.x, o.z, o.yaw))
                        if ((a - b).sqrMagnitude < (ra + rb + .12f) * (ra + rb + .12f)) return false;
            }
            return true;

            // Araç boyunca dizili daireler.
            static IEnumerable<(Vector2 at, float r)> Rounds(int model, float x, float z, float yaw)
            {
                var (half, wide) = Vehicle.Size(model);
                float a = yaw * Mathf.Deg2Rad;
                int n = Mathf.CeilToInt(half / wide);
                for (int i = 0; i < n; i++)
                {
                    float t = n == 1 ? 0 : Mathf.Lerp(-half + wide, half - wide, i / (n - 1f));
                    yield return (new Vector2(x + Mathf.Sin(a) * t, z + Mathf.Cos(a) * t), wide);
                }
            }
        }

        /// <summary>Sırayla denenen yerlerden boş olan ilki; hepsi doluysa sonuncusu.</summary>
        internal static (float x, float z, float yaw) Spot(int model, RideData self, IEnumerable<(float x, float z, float yaw)> places)
        {
            (float x, float z, float yaw) last = default;
            foreach (var p in places) { last = p; if (Free(model, p.x, p.z, p.yaw, self) && Clear(model, p.x, p.z, p.yaw)) return p; }
            return last;
        }

        // Direk, ağaç, park etmiş araba gibi yerinde duran bir şeye değiyor mu.
        static bool Clear(int model, float x, float z, float yaw)
        {
            if (!Current) return true;
            var (half, wide) = Vehicle.Size(model);
            var at = HouseMode.Root.TransformPoint(new Vector3(x, Apartman.StreetY + .66f, z));
            int n = Physics.OverlapBoxNonAlloc(at, new Vector3(wide, .36f, half), near4, Quaternion.Euler(0, yaw, 0), ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!near4[i].transform.IsChildOf(Current.yard) && !near4[i].transform.IsChildOf(HouseMode.Walker.transform)) return false;
            return true;
        }

        /// <summary>Oturulan evin araçlık yeri; doluysa ya da eski dairedeyse sokağın kaldırım kenarında, kapıya en yakın boş yer.</summary>
        internal static (float x, float z, float yaw) Curb(RideData d)
        {
            IEnumerable<(float, float, float)> Places()
            {
                foreach (var p in CityHomes.Parking(CareerMode.State.Living)) yield return p;
                for (float z = CareerState.RideModels[d.model].Car ? 6.4f : 4.4f; z < 60; z += .5f) yield return (-11.75f, z, 180);
            }
            return Spot(d.model, d, Places());
        }

        // ---------- Binme ve inme ----------

        internal void Mount(RideData d)
        {
            if (TownLife.Shared && TownLife.Current.Rider(d.model) is >= 0 and var m1) { runner.Ui.Toast($"Bunu şimdi {TownLife.Current.NameOf(m1)} kullanıyor."); return; }
            if (on != null || TownLift.On || runner.Busy || runner.Table >= 0 || HouseInteraction.Instance && HouseInteraction.Instance.Busy) return;
            var b = bikes.Find(x => x.D == d);
            (on, bike) = (d, b.M);
            bike.Solid = false;
            body = bike.Root.GetComponent<CharacterController>();
            if (!body && !bike.Car)
            {
                body = bike.Root.gameObject.AddComponent<CharacterController>();
                body.height = 1.45f;
                body.radius = .33f;
                body.center = new Vector3(0, .80f, 0);
                body.skinWidth = .03f;
                body.stepOffset = .24f;
                body.slopeLimit = 50;
            }
            var all = bike.Root.GetComponents<AudioSource>();
            if (all.Length < 3)
            {
                engine = CitySounds.Loop(bike.Root.gameObject, CitySounds.Drive(d.model), 60);
                engine.spatialBlend = .5f;
                skid = CitySounds.Loop(bike.Root.gameObject, CitySounds.Skid, 40);
                horn = KiraathanePeople.Source(bike.Root.gameObject, 50);
                horn.minDistance = 3;
            }
            else (engine, skid, horn) = (all[0], all[1], all[2]);
            if (body) body.enabled = true;
            engine.Play();
            skid.Play();
            v = handle = lean = squat = fall = lift = orbit = tilt = shake = 0;
            yaw = camYaw = d.yaw;
            near = 1;
            settle = 0;
            safe = bike.Root.localPosition;
            var me = Bootstrap.Current.settings;
            rider = Folk.Create(bike.Lean, me.avatar, me.look, 5);
            if (rider != null)
            {
                rider.Frame.localPosition = bike.SeatAt;
                rider.Sitting = !bike.Stands;
                rider.Bend = Lying(d.model);
                Hold1();
                foreach (var c in rider.Frame.GetComponentsInChildren<Collider>(true)) Destroy(c);
                StreetBuilder.SetLayer(rider.Frame, StreetBuilder.Outside);
                // Boyatılan motorun kaskı da onun rengine uyar; bisiklette ve arabada kask yoktur.
                var look = new RideLook(d);
                if (bike.Spec.Kind == RideKind.Motor) helmet.Wear(rider, true, look.PaintRgb ?? d.model switch { 0 => 0xe9dcbc, 1 => 0xc8ccd0, _ => 0x1a1c20 }, look.StripeRgb ?? d.model switch { 0 => 0x9c2c24, 1 => 0x1d5a66, _ => 0xe0601a });
                for (int i = 0; i < 4; i++) rider.Tick(.4f, 0);
            }
            bike.Down(false);
            HouseMode.Mounted(true);
            noteUntil = Time.time + 8;
            fuelTold = CareerState.Dry(d) ? 2 : CareerState.Fuel(d) <= CareerState.LowFuel ? 1 : 0;
            if (fuelTold > 0) Thirsty();
            Follow(1);
        }

        // Gidona ya da direksiyona uzanan eller, basamağa ya da pedala basan ayaklar.
        void Hold1()
        {
            (rider.LeftGoal, rider.RightGoal) = (bike.Hand(-1), bike.Hand(1));
            rider.Steps = bike.Steps;
            rider.Pegs = rider.Steps == null ? bike.PegAt - bike.SeatAt : null;
        }
        // Öne eğilme: Doğan'da depoya, bisiklette gidona doğru.
        static float Lying(int model) => CareerState.RideModels[model].Kind switch { RideKind.Bicycle => 21, RideKind.Scooter => 3, RideKind.Car => 0, _ => model == 2 ? 15 : 8 };

        /// <summary>İner: aracın yanındaki ilk boş yere basılır.</summary>
        internal void Dismount()
        {
            if (on == null) return;
            var at = bike.Root.position;
            float face = yaw, side1 = bike.Wide + .51f, back1 = bike.Nose + .55f;
            Drop();
            var turn = Quaternion.Euler(0, face, 0);
            var spot = at + turn * Vector3.left * side1;
            foreach (var side in new[] { Vector3.left * side1, Vector3.right * side1, Vector3.back * back1, Vector3.left * (side1 + .45f), Vector3.right * (side1 + .45f), Vector3.forward * (back1 + .1f) })
            {
                var p = at + turn * side;
                if (Physics.CheckCapsule(p + Vector3.up * .42f, p + Vector3.up * 1.45f, .27f, ~0, QueryTriggerInteraction.Ignore)) continue;
                spot = p;
                break;
            }
            HouseMode.Walker.TeleportView(spot + Vector3.up * 1.64f, new Vector3(4, face + (first ? orbit : 0), 0));
            Physics.SyncTransforms();
            CareerMode.Save();
        }

        /// <summary>Aracı olduğu yerde bırakır; yürüyen gövde serbest kalır, yerini çağıran belirler (semt değişimi).</summary>
        internal void Drop()
        {
            if (on == null) return;
            var b = bikes.Find(x => x.D == on);
            Write();
            if (body) body.enabled = false;
            engine.Stop();
            skid.Stop();
            if (rider != null)
            {
                helmet.Wear(rider, false, 0, 0);
                rider.Free();
                rider = null;
            }
            bike.Lean.localPosition = Vector3.zero;
            bike.Lean.localRotation = Quaternion.identity;
            on = null;
            bike.Solid = true;
            b.Left = Time.time;
            Park(b);
            bike = null;
            HouseHud.SetPrompt("");
            HouseMode.Mounted(false);
        }

        void Write()
        {
            var p = bike.Root.localPosition + StreetBuilder.Offset;
            (on.x, on.z, on.yaw) = (p.x, p.z, Mathf.DeltaAngle(0, yaw));
        }

        // ---------- Sürüş ----------

        internal readonly Queue<Vector2> Auto = new();   // geliştirici sınaması: bu noktalardan (x, z) kendi gider
        internal bool Hold;                              // sınama: el freni çekili
        internal bool Locked;                            // yarışın çizgisinde: gaz döner, araç kıpırdamaz
        internal Vector3 At => bike.Root.localPosition + StreetBuilder.Offset;
        /// <summary>Aracı verilen yere koyar (ev kökünün yerelinde); yarış çizgisine dizilirken.</summary>
        internal void Put(Vector3 at, float turn)
        {
            if (on == null) return;
            body.enabled = false;
            bike.Root.localPosition = at - StreetBuilder.Offset;
            body.enabled = true;
            (yaw, v, fall, handle) = (turn, 0, 0, 0);
            bike.Root.rotation = Quaternion.Euler(0, yaw, 0);
            HouseMode.Walker.transform.SetPositionAndRotation(bike.Root.position, Quaternion.Euler(0, yaw, 0));
            safe = bike.Root.localPosition;
        }
        internal int Crashes { get; private set; }

        // Yakıt uyarısı: azalınca bir kez, bitince bir kez.
        int fuelTold;
        void Thirsty()
        {
            int left = Mathf.CeilToInt(CareerState.Fuel(on));
            runner.Ui.Toast(bike.Spec.Petrol ? fuelTold > 1 ? "Yakıt bitti, motor tekleyerek gidiyor. Benzinlik Fener Yolu'nda." : $"Yakıt azaldı: %{left}. Benzinlik Fener Yolu'nda."
                : fuelTold > 1 ? "Pil bitti, ayağınla itiyorsun. Gece kendiliğinden dolar." : $"Pil azaldı: %{left}. Gece kendiliğinden dolar.");
        }

        /// <summary>Durulan yerdeki iş: pompada depo, sanayide atölye.</summary>
        (string prompt, System.Action go)? Service() => (CityStation.Current ? CityStation.Current.Serve(on) : null) ?? (CityWorks.Current ? CityWorks.Current.Serve(on) : null) ?? (CityRace.Current ? CityRace.Current.Serve(on) : null);

        float neonAt;
        void Update()
        {
            if (Time.time > neonAt) { neonAt = Time.time + 1; foreach (var b in bikes) b.M.Neon(Motor.Dark); }
            if (on == null) return;
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) HouseHud.Toggle();
            bool live = !HouseHud.Paused && !runner.Busy;
            float gas = 0, turn = 0, dt = Mathf.Min(Time.deltaTime, .05f);
            bool hand = false, pumping = CityStation.Current && CityStation.Current.Filling(on) || CityWorks.Current && CityWorks.Current.Holding(on);
            if (live)
            {
                var service = Mathf.Abs(v) < 1.2f ? Service() : null;
                Cursor.lockState = CursorLockMode.Locked;
                if (keys != null)
                {
                    if (keys.eKey.wasPressedThisFrame)
                    {
                        if (Mathf.Abs(v) < 2.6f) { Dismount(); return; }
                        runner.Ui.Toast("İnmek için önce dur.");
                    }
                    if (keys.vKey.wasPressedThisFrame) { first = !first; orbit = tilt = 0; }
                    if (keys.fKey.wasPressedThisFrame) Honk();
                    if (keys.rKey.wasPressedThisFrame && service is { } job) { v = 0; job.go(); if (on == null) return; service = Service(); }
                    gas = (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1 : 0) - (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1 : 0);
                    turn = (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1 : 0) - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1 : 0);
                    hand = keys.spaceKey.isPressed;
                }
                hand |= Hold;
                if (Auto.Count > 0) Steer(ref gas, ref turn);
                if (pumping || Locked) { turn = v = 0; hand = true; if (pumping) gas = 0; }
                Move(dt, gas, turn, hand);
                bool still = Mathf.Abs(v) < 1;
                HouseHud.SetPrompt(service == null && Time.time < noteUntil ? "[Boşluk] El freni   ·   [V] Kamera   ·   [F] Korna" + (bike.Spec.Kind == RideKind.Bicycle ? "" : "   ·   [Q] Radyo") + "   ·   [E] İn" : still ? (service is { } offer ? $"[R] {offer.prompt}   ·   " : "") + "[E] İn" : "");
                int thirst = CareerState.Dry(on) ? 2 : CareerState.Fuel(on) <= CareerState.LowFuel ? 1 : 0;
                if (thirst > fuelTold) { fuelTold = thirst; Thirsty(); }
                else fuelTold = thirst;
            }
            Sound(live, gas > 0, hand);
        }

        // Sınama sürücüsü: noktaya döner, köşeye yaklaşınca yavaşlar.
        void Steer(ref float gas, ref float turn)
        {
            var p = bike.Root.localPosition + StreetBuilder.Offset;
            var goal = Auto.Peek();
            var way = new Vector2(goal.x - p.x, goal.y - p.z);
            if (way.magnitude < (bike.Car ? 4.6f : 3.2f)) { Auto.Dequeue(); if (Auto.Count == 0) return; goal = Auto.Peek(); way = new Vector2(goal.x - p.x, goal.y - p.z); }
            float off = Mathf.DeltaAngle(yaw, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg);
            turn = Mathf.Clamp(off / 14, -1, 1);
            float want = Mathf.Min(Mathf.Abs(off) > 25 ? 4.5f : 99, 4.5f + way.magnitude * .42f);
            gas = v < want ? 1 : v > want + 1.5f ? -1 : 0;
            // Önde giden arabanın arkasında bekler.
            if (Physics.SphereCast(bike.Root.position + Vector3.up * .7f + bike.Root.forward * (bike.Car ? bike.Nose + .32f : 0), .3f, bike.Root.forward, out var car, 4 + v * .5f + v * v / 14, ~0, QueryTriggerInteraction.Ignore) && car.rigidbody) gas = v > 1 ? -1 : 0;
        }
        /// <summary>Sınama: kamerayı aracın çevresinde döndürür.</summary>
        internal void Turn(float around, float up) => (orbit, tilt, orbitAt) = (around, up, Time.time);

        void Move(float dt, float gas, float turn, bool hand)
        {
            var m = CareerState.RideModels[on.model];
            float top = CareerState.TopSpeed(on), was = v, drunk = HouseWalker.Stagger;
            // Islak yolda fren uzar, dönüş açılır.
            float grip = 1 - .3f * CityWeather.Wet;
            // Sarhoşken gidon kendi kendine oynar.
            if (drunk > .02f && Mathf.Abs(v) > 1) turn = Mathf.Clamp(turn + (Mathf.Sin(Time.time * 1.3f) * .7f + Mathf.Sin(Time.time * .53f + 2) * .5f) * drunk * .8f, -1, 1);
            if (gas > 0) v = v < 0 ? v + 9 * dt : v > top ? Mathf.MoveTowards(v, top, 4 * dt) : Mathf.MoveTowards(v, top, m.Pull * (1 - .72f * (v / top) * (v / top)) * dt);
            else if (gas < 0) v = v > .15f ? Mathf.Max(0, v - 8.5f * grip * dt) : Mathf.Max(-1.8f, v - 2.4f * dt);
            else v = Mathf.MoveTowards(v, 0, (.8f + .045f * Mathf.Abs(v)) * dt);
            if (hand) v = Mathf.MoveTowards(v, 0, 11 * grip * dt);
            handle = Mathf.MoveTowards(handle, turn, dt * (turn == 0 ? 5.5f : 3.8f));
            if (bike.Car) { Drive(dt, was, gas, hand, grip); return; }
            float a = Mathf.Abs(v), rate = handle * Mathf.Min(1.75f, Mathf.Min(a / 2.2f, 9.8f * (.4f + .6f * grip) / Mathf.Max(a, .01f))) * Mathf.Sign(v);
            if (hand && a > 4) rate *= 1.35f;
            yaw += rate * Mathf.Rad2Deg * dt;
            var ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var before = bike.Root.position;
            float step = v * dt;

            // Burun: ön teker duvara girmeden durur. Dik vuruş çarpmadır, sıyırma yalnız yönü çevirir.
            float nose = bike.Nose - .17f;
            if (step > 0 && Physics.SphereCast(before + Vector3.up * .62f, .22f, ahead, out var wall, nose + step, ~0, QueryTriggerInteraction.Ignore) && !wall.transform.IsChildOf(bike.Root))
            {
                var n = wall.normal;
                n.y = 0;
                n.Normalize();
                float head = -Vector3.Dot(n, ahead), room = Mathf.Max(0, wall.distance - nose);
                if (room < step && head > 0)
                {
                    if (head > .42f)
                    {
                        Bump(v * head, wall.point);
                        step = room;
                        v = v > 3 ? -v * .14f : 0;
                    }
                    else
                    {
                        var along = ahead + n * head;
                        yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg, 150 * dt);
                        v *= Mathf.Exp(-dt * (.5f + head * 3));
                    }
                }
            }
            fall = body.isGrounded ? -2 : fall - 18 * dt;
            body.Move(ahead * step + Vector3.up * (fall * dt));
            var now = bike.Root.position;
            var moved = now - before;
            moved.y = 0;
            // Yandan sıkışınca hız düşer; bir binanın içine girilmez, boşluğa düşülmez.
            if (v > 1.5f && step > 0 && moved.magnitude < step * .35f) v *= Mathf.Exp(-dt * 7);
            var local = bike.Root.localPosition + StreetBuilder.Offset;
            if (Shut(local))
            {
                body.enabled = false;
                bike.Root.localPosition = safe;
                body.enabled = true;
                v = 0;
                fall = 0;
            }
            else if (body.isGrounded) safe = Vector3.Distance(safe, bike.Root.localPosition) > .5f ? Vector3.Lerp(safe, bike.Root.localPosition, .7f) : safe;
            // Bordüre çıkarken gövde zıplamaz, süspansiyon gibi yetişir.
            lift += before.y - bike.Root.position.y;
            lift = Mathf.Clamp(lift * Mathf.Exp(-dt * 13), -.2f, .2f);
            if (Mathf.Abs(before.y - bike.Root.position.y) < .004f && Mathf.Abs(lift) < .004f) lift = 0;

            lean = Mathf.Lerp(lean, -Mathf.Clamp(Mathf.Atan(v * rate / 9.81f) * Mathf.Rad2Deg * .92f, -38, 38), 1 - Mathf.Exp(-dt * 7));
            squat = Mathf.Lerp(squat, Mathf.Clamp((v - was) / Mathf.Max(dt, .001f) * -.32f, -4, 5), 1 - Mathf.Exp(-dt * 6));
            bike.Root.rotation = Quaternion.Euler(0, yaw, 0);
            bike.Pose(handle * Mathf.Lerp(30, 3.5f, Mathf.InverseLerp(0, 11, a)), lean, a / 33);
            bike.Lean.localRotation = Quaternion.Euler(squat, 0, lean);
            bike.Lean.localPosition = Vector3.up * lift;
            Rolled(dt, moved.magnitude, gas, hand);
        }

        // Araçla girilmeyen yer: binaların içi ve şehrin dışı.
        bool Shut(Vector3 local) => runner.Sky.Home.Zone(local + Vector3.up) != SkyZone.Outside || runner.Places.Scene.Sky.Zone(local + Vector3.up) != SkyZone.Outside || CityBazaar.Indoors(local) || CityHill.Over(local) || CityStation.Indoors(local) || CityHomes.Indoors(local) || CityEstate.Indoors(local) || CraftPlaces.Indoors(local) || CityWorks.Indoors(local) || CityHospital.Indoors(local) || CityGallery.Indoors(local) || local.y < Apartman.StreetY - 1.2f;

        // Tekerler, lambalar, binenin duruşu, sayaç ve taşınan gövde: her araçta aynı.
        void Rolled(float dt, float metres, float gas, bool hand)
        {
            float a = Mathf.Abs(v);
            bike.Roll(Mathf.Sign(v) * metres);
            float hour = S.Data.minute / 60 % 24;
            bike.Lamp(hour is < 7.4f or > 17.1f);
            bike.Brake(gas < 0 || hand);
            if (rider != null)
            {
                bool seen = first || !bike.Car;
                if (rider.Frame.gameObject.activeSelf != seen) rider.Frame.gameObject.SetActive(seen);
                Hold1();
                rider.Look = rider.Frame.TransformPoint(new Vector3(handle * 3.2f, 1.15f, 6));
                // Bisiklette öne eğilen sırt kendi gözünden bakışı örtmesin.
                rider.Bend = first && bike.Spec.Kind != RideKind.Motor ? 0 : Lying(on.model) + (bike.Spec.Kind == RideKind.Motor ? 7 * Mathf.InverseLerp(8, 26, a) : 0);
                if (seen) rider.Tick(dt, 0);
            }
            CareerState.Roll(on, metres, S.RideThirst);
            Write();
            HouseMode.Walker.transform.SetPositionAndRotation(bike.Root.position, Quaternion.Euler(0, yaw, 0));
        }

        void Bump(float speed, Vector3 at)
        {
            if (Time.time < hurtAt) return;
            hurtAt = Time.time + .5f;
            Hit?.Invoke(speed);
            float hurt = CareerState.Crash(on, speed);
            if (hurt <= 0) return;
            Crashes++;
            shake = Mathf.Clamp01(speed / 14);
            horn.PlayOneShot(CitySounds.Crash, Mathf.Clamp(speed / 14, .2f, 1) * KiraathanePeople.Volume);
            Debug.Log($"OKEY araç çarptı {speed:F1} m/sn hasar +{hurt:F0} toplam {on.wear:F0}");
            if (Time.time > warnAt || on.wear >= 100)
            {
                warnAt = Time.time + 6;
                runner.Ui.Toast(on.wear >= 100 ? $"{bike.Spec.Name} pert oldu, ancak sürünerek gider. Ustaya götür." : $"{bike.Spec.Name} hasar aldı: %{Mathf.RoundToInt(on.wear)}. Tamiri şimdilik {Interface.Cash(CareerState.RepairPrice(on))}.");
            }
        }

        internal void Honk() => horn.PlayOneShot(CitySounds.Toot(on.model), .5f * KiraathanePeople.Volume);

        void Sound(bool live, bool gas, bool hand)
        {
            bool quiet = KiraathanePeople.Quiet;
            float part = Mathf.Abs(v) / CareerState.RideModels[on.model].Top, revs = CitySounds.Revs(part, gas), ease = 1 - Mathf.Exp(-Time.deltaTime * 9);
            // Hurda motor da susuz kalan da tekler.
            if (bike.Spec.Petrol && (on.wear > 70 || CareerState.Dry(on)) && Mathf.PerlinNoise(Time.time * 5, 3) > .62f) revs *= .5f;
            // Bisikletin zinciri ve scooter'ın elektrikli sesi yalnız giderken duyulur; vitesleri yoktur.
            bool still = !bike.Spec.Petrol;
            engine.pitch = Mathf.Lerp(engine.pitch, still ? .45f + 1.25f * part : .72f + revs * (bike.Car ? 1.45f : 1.75f), ease);
            engine.volume = Mathf.Lerp(engine.volume, quiet || !live ? 0 : (still ? .26f * Mathf.Clamp01(part * 3) : .16f + .20f * revs + (gas ? .06f : 0)) * KiraathanePeople.Volume, ease);
            bool slide = live && Mathf.Abs(v) > 4 && (hand || (bike.Car ? sliding : Mathf.Abs(lean) > 36));
            skid.volume = Mathf.Lerp(skid.volume, slide && !quiet ? .22f * KiraathanePeople.Volume : 0, ease);
            horn.mute = quiet;
        }

        // ---------- Kamera ----------

        void LateUpdate()
        {
            if (on == null) return;
            float dt = Time.deltaTime;
            if (!HouseHud.Paused && !runner.Busy)
            {
                var mouse = (Mouse.current?.delta.ReadValue() ?? Vector2.zero) * Bootstrap.Current.settings.sensitivity;
                if (mouse.sqrMagnitude > .0004f) orbitAt = Time.time;
                orbit = first ? Mathf.Clamp(orbit + mouse.x, -110, 110) : Mathf.DeltaAngle(0, orbit + mouse.x);
                tilt = Mathf.Clamp(tilt - mouse.y, first ? -45 : -14, first ? 50 : 55);
                // Bakış bir süre sonra yola döner.
                if (Time.time > orbitAt + 1.3f && Mathf.Abs(v) > 1.5f) { orbit = Mathf.Lerp(orbit, 0, 1 - Mathf.Exp(-dt * 3)); tilt = Mathf.Lerp(tilt, 0, 1 - Mathf.Exp(-dt * 3)); }
            }
            Follow(dt);
        }

        void Follow(float dt)
        {
            var eye = HouseMode.Eye;
            float part = Mathf.InverseLerp(0, 26, Mathf.Abs(v));
            shake = Mathf.MoveTowards(shake, 0, dt * 2.2f);
            var jolt = shake > 0 ? Random.insideUnitSphere * (.10f * shake) : Vector3.zero;
            var skull = rider?.Bone("Head");
            if (skull) skull.localScale = first ? Vector3.one * .001f : Vector3.one;
            bike.Inside(first);
            if (first)
            {
                camYaw = yaw;
                var head = bike.Lean.TransformPoint(bike.EyeAt);
                eye.transform.SetPositionAndRotation(head + jolt * (bike.Car ? .4f : 1), Quaternion.Euler(bike.Gaze + tilt, yaw + orbit, lean * .55f));
                eye.fieldOfView = Mathf.Lerp(eye.fieldOfView, bike.Lens + 12 * part, 1 - Mathf.Exp(-dt * 5));
                return;
            }
            camYaw = Mathf.LerpAngle(camYaw, yaw, 1 - Mathf.Exp(-dt * (2.4f + 3 * part)));
            var focus = bike.Root.position + Vector3.up * (bike.Car ? 1.42f : 1.28f);
            float far = bike.Car ? 3.9f + bike.Nose + 1.7f * part : 3.7f + 1.5f * part;
            // Kamera duvarın arkasına düşmesin; arkada yer yoksa yukarı kalkıp tepeden bakar.
            float Room(float pitch) => Physics.SphereCast(focus, .22f, Quaternion.Euler(pitch, camYaw + orbit, 0) * Vector3.back, out var wall, far, ~0, QueryTriggerInteraction.Ignore) && !wall.transform.IsChildOf(bike.Root) ? wall.distance : far;
            float back = Room(13 + tilt);
            rise = Mathf.Lerp(rise, back < 2.4f ? Mathf.Clamp(62 - tilt, 0, 49) * Mathf.InverseLerp(2.4f, 1.1f, back) : 0, 1 - Mathf.Exp(-dt * 5));
            float pitch = 13 + tilt + rise, free = Mathf.Max(.7f, Room(pitch)) / far;
            near = free < near ? free : Mathf.Lerp(near, free, 1 - Mathf.Exp(-dt * 4));
            var look = Quaternion.Euler(pitch, camYaw + orbit, 0);
            eye.transform.SetPositionAndRotation(focus + look * Vector3.back * (far * near) + jolt, Quaternion.Euler(pitch - 4 + rise * .1f, camYaw + orbit, lean * .08f));
            eye.fieldOfView = Mathf.Lerp(eye.fieldOfView, 64 + 14 * part, 1 - Mathf.Exp(-dt * 5));
        }
    }
}
