using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Okey.Game
{
    /// <summary>
    /// Arkadaşın aracında yolculuk: motorda sürenin arkasına, arabada boş koltuğa oturulur. Araç arkadaşındır, konumu ağdan gelir;
    /// yolcu yalnız bakar, radyoyu çevirir ve araç durunca iner.
    /// </summary>
    internal sealed class TownLift : MonoBehaviour
    {
        internal static TownLift Current { get; private set; }
        internal static bool On => Current;

        internal int Driver { get; private set; }
        internal int Seat { get; private set; }
        internal Vehicle Machine => TownLife.On ? TownLife.Current.Person(Driver)?.Machine : null;

        Folk me;
        readonly RiderHelmet helmet = new();
        float orbit, tilt, orbitAt, camYaw, near = 1, noteUntil, gone;
        bool first;

        /// <summary>Araca kaç yolcu sığar?</summary>
        internal static int Room(int model) => model < 0 ? 0 : CareerState.RideModels[model].Kind switch { RideKind.Motor => 1, RideKind.Car => 3, _ => 0 };

        /// <summary>Koltuğun yeri, aracın gövdesinin yerelinde: motorda arka sele, arabada sağ ön ve iki arka koltuk.</summary>
        internal static Vector3 Place(Vehicle v, int seat)
        {
            var s = v.SeatAt;
            if (!v.Car) return s + new Vector3(0, .07f, -.36f);
            return seat == 0 ? new Vector3(-s.x, s.y, s.z) : new Vector3(seat == 1 ? -.34f : .34f, s.y, s.z - .86f);
        }

        // Yolcunun elleri sürenin belinde, ayakları arka basamakta.
        internal static void Hold(Folk f, Vehicle v)
        {
            f.LeftGoal = new Vector3(-.17f, .26f, .30f);
            f.RightGoal = new Vector3(.17f, .26f, .30f);
            f.Steps = null;
            f.Pegs = v.PegAt - v.SeatAt + new Vector3(.03f, .02f, -.02f);
            f.Bend = 7;
        }

        internal static void Dress(RiderHelmet helmet, Folk f, bool on, Vehicle v)
        {
            if (on && v.Spec.Kind == RideKind.Motor) helmet.Wear(f, true, Motor.PaintOf(v.Model, v.Look), Motor.StripeOf(v.Model, v.Look));
            else helmet.Wear(f, false, 0, 0);
        }

        /// <summary>Arkadaşın aracında boş yer: yoksa −1.</summary>
        static int Free(TownLife t, int driver, int model)
        {
            int room = Room(model);
            for (int s = 0; s < room; s++) if (!t.Taken(driver, s)) return s;
            return -1;
        }

        internal static bool Can(int driver, out string why)
        {
            var t = TownLife.Current;
            var a = t.Person(driver);
            why = null;
            if (a?.Machine == null) return false;
            int model = a.Machine.Model;
            if (Room(model) == 0) why = "Bu araca yolcu binmez.";
            else if (a.Speed > 1.4f) why = "Araç dursun, öyle bin.";
            else if (Free(t, driver, model) < 0) why = "Araçta boş yer yok.";
            return why == null;
        }

        internal static bool Board(int driver)
        {
            if (On || CityRides.Riding != null || TownLife.Current.Runner.Busy || !Can(driver, out _)) return false;
            var l = new GameObject("Yolculuk").AddComponent<TownLift>();
            l.transform.SetParent(HouseMode.Root, false);
            Current = l;
            l.Driver = driver;
            l.Seat = Free(TownLife.Current, driver, l.Machine.Model);
            l.noteUntil = Time.time + 7;
            l.camYaw = l.Machine.Root.localEulerAngles.y;
            HouseMode.Mounted(true);
            if (!l.Machine.Car)
            {
                var s = Bootstrap.Current.settings;
                l.me = Folk.Create(HouseMode.Root, s.avatar, s.look, 5);
                if (l.me != null)
                {
                    foreach (var c in l.me.Frame.GetComponentsInChildren<Collider>(true)) Destroy(c);
                    StreetBuilder.SetLayer(l.me.Frame, StreetBuilder.Outside);
                    l.me.Sitting = true;
                    Dress(l.helmet, l.me, true, l.Machine);
                    Hold(l.me, l.Machine);
                    for (int i = 0; i < 4; i++) l.me.Tick(.4f, 0);
                }
            }
            TownLife.Current.Runner.Ui.Toast($"{TownLife.Current.NameOf(driver)} sürüyor, arkana yaslan.");
            Debug.Log($"OKEY mahalle yolcu {driver} koltuk {l.Seat}");
            return true;
        }

        /// <summary>İner: aracın yanındaki ilk boş yere basar.</summary>
        internal void Leave(string say = null)
        {
            if (Current != this) return;
            Current = null;
            var v = Machine;
            var body = HouseMode.Walker.transform;
            Vector3 at = v != null ? v.Root.position : body.position;
            float face = v != null ? v.Root.eulerAngles.y : body.eulerAngles.y;
            if (v != null) v.Inside(false);
            if (me != null) { helmet.Wear(me, false, 0, 0); me.Free(); me = null; }
            var turn = Quaternion.Euler(0, face, 0);
            float wide = (v?.Wide ?? .4f) + .55f;
            var spot = at + turn * Vector3.right * wide;
            foreach (var side in new[] { Vector3.right * wide, Vector3.left * wide, Vector3.back * ((v?.Nose ?? 1) + .7f), Vector3.right * (wide + .6f), Vector3.left * (wide + .6f) })
            {
                var p = at + turn * side;
                if (Physics.CheckCapsule(p + Vector3.up * .42f, p + Vector3.up * 1.45f, .27f, ~0, QueryTriggerInteraction.Ignore)) continue;
                spot = p;
                break;
            }
            HouseMode.Mounted(false);
            HouseMode.Walker.TeleportView(spot + Vector3.up * 1.64f, new Vector3(4, face, 0));
            Physics.SyncTransforms();
            if (say != null) TownLife.Current?.Runner.Ui.Toast(say);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (me != null) { helmet.Wear(me, false, 0, 0); me.Free(); me = null; }
            if (Current == this) { Current = null; if (HouseMode.Active) HouseMode.Mounted(false); }
        }

        void Update()
        {
            if (Current != this) return;
            var v = Machine;
            var t = TownLife.Current;
            // Süren indiyse, gittiyse ya da koltuğu bizden önce oturan kaptıysa inilir. Kısa kesintide beklenir.
            if (v == null || !TownLife.On || t.Lost)
            {
                gone += Time.deltaTime;
                if (gone > .8f) Leave("Yolculuk bitti.");
                return;
            }
            gone = 0;
            if (t.Taken(Driver, Seat, t.Me)) { Leave("Koltuk doluymuş, indin."); return; }
            if (HouseHud.Paused || t.Runner.Busy) return;
            Cursor.lockState = CursorLockMode.Locked;
            var keys = Keyboard.current;
            float speed = t.Person(Driver).Speed;
            if (keys != null)
            {
                if (keys.escapeKey.wasPressedThisFrame) { HouseHud.Toggle(); return; }
                if (keys.eKey.wasPressedThisFrame)
                {
                    if (speed < 2.6f) { Leave(); return; }
                    t.Runner.Ui.Toast("İnmek için aracın durmasını bekle.");
                }
                if (keys.vKey.wasPressedThisFrame) { first = !first; orbit = tilt = 0; v.Inside(first && v.Car); }
            }
            HouseHud.SetPrompt(Time.time < noteUntil ? "[E] Araç durunca in   ·   [V] Kamera   ·   [Q] Radyo" : speed < 1 ? "[E] İn" : "");
        }

        // Arkadaşın aracı TownLife'ta yürür; yolcu ve kamera ondan sonra yerleşir.
        void LateUpdate()
        {
            var v = Machine;
            if (Current != this || v == null) return;
            float dt = Time.deltaTime, yaw = v.Root.localEulerAngles.y, part = Mathf.InverseLerp(0, 26, TownLife.Current.Person(Driver).Speed);
            var walker = HouseMode.Walker.transform;
            walker.SetPositionAndRotation(v.Root.position, v.Root.rotation);
            if (me != null)
            {
                me.Frame.SetPositionAndRotation(v.Lean.TransformPoint(Place(v, Seat)), v.Lean.rotation);
                Hold(me, v);
                me.Tick(dt, 0);
                var skull = me.Bone("Head");
                if (skull) skull.localScale = first ? Vector3.one * .001f : Vector3.one;
            }
            if (!HouseHud.Paused && !TownLife.Current.Runner.Busy)
            {
                var mouse = (Mouse.current?.delta.ReadValue() ?? Vector2.zero) * Bootstrap.Current.settings.sensitivity;
                if (mouse.sqrMagnitude > .0004f) orbitAt = Time.time;
                orbit = first ? Mathf.Clamp(orbit + mouse.x, -140, 140) : Mathf.DeltaAngle(0, orbit + mouse.x);
                tilt = Mathf.Clamp(tilt - mouse.y, first ? -50 : -14, 55);
                if (!first && Time.time > orbitAt + 2.5f && part > .05f) orbit = Mathf.Lerp(orbit, 0, 1 - Mathf.Exp(-dt * 2));
            }
            var eye = HouseMode.Eye;
            if (first)
            {
                var head = v.Lean.TransformPoint(Place(v, Seat) + (v.EyeAt - v.SeatAt) + (v.Car ? Vector3.zero : new Vector3(0, .10f, -.04f)));
                eye.transform.SetPositionAndRotation(head, v.Root.rotation * Quaternion.Euler(6 + tilt, orbit, 0));
                eye.fieldOfView = Mathf.Lerp(eye.fieldOfView, 72 + 8 * part, 1 - Mathf.Exp(-dt * 5));
                return;
            }
            camYaw = Mathf.LerpAngle(camYaw, yaw, 1 - Mathf.Exp(-dt * (2.4f + 3 * part)));
            var root = HouseMode.Root;
            var focus = v.Root.position + Vector3.up * (v.Car ? 1.42f : 1.40f);
            float far = (v.Car ? 3.9f + v.Nose : 3.9f) + 1.7f * part;
            var look = root.rotation * Quaternion.Euler(13 + tilt, camYaw + orbit, 0);
            float free = Physics.SphereCast(focus, .22f, look * Vector3.back, out var wall, far, ~0, QueryTriggerInteraction.Ignore) && !wall.transform.IsChildOf(walker) ? Mathf.Max(.7f, wall.distance) / far : 1;
            near = free < near ? free : Mathf.Lerp(near, free, 1 - Mathf.Exp(-dt * 4));
            eye.transform.SetPositionAndRotation(focus + look * Vector3.back * (far * near), look * Quaternion.Euler(-4, 0, 0));
            eye.fieldOfView = Mathf.Lerp(eye.fieldOfView, 64 + 14 * part, 1 - Mathf.Exp(-dt * 5));
        }
    }
}
