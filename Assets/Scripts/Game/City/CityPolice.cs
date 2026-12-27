using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Şehrin motorlu polisi. Gündüz yol kenarında radar tutar, akşam sekizden sonra çevirme yapar. Yakalanan kenara çekerse ceza kâğıdı
    /// gelir; çekmezse peşine düşülür. Kırk saniye dayanan ya da arayı açan kurtulur ama ceza plakaya fazlasıyla yazılır.
    /// </summary>
    internal sealed class CityPolice : MonoBehaviour
    {
        internal static CityPolice Current { get; private set; }
        internal enum Mode { Post, Chase, Stop, Return }

        // Nöbet yerleri: kaldırımın yola bakan yanı, ağaçların ve lambaların arası. (x, z, yolun yönü)
        static readonly (float x, float z, float yaw)[] posts =
        {
            (RichCity.East + 4.2f, -66, 180), (RichCity.East - 4.2f, 32, 0), (72, RichCity.South - 4.4f, 90), (RichCity.Home + 4.2f, 41, 0),
            (52, RichCity.Coast - 4.2f, 90), (-52, RichCity.Coast - 4.2f, 270), (-46, RichCity.South + 4.2f, 90)
        };

        CareerRunner runner;
        Transform yard, beacon, check;
        Motor bike;
        Folk rider;
        readonly RiderHelmet helmet = new();
        AudioSource engine, siren;
        Light blue, red;
        CareerState S => CareerMode.State;

        internal Mode Now { get; private set; }
        internal Vector3 At { get; private set; }
        internal int Spot { get; private set; } = -1;
        internal StopKind Kind { get; private set; }
        internal float Seen { get; private set; }       // radarın okuduğu hız
        internal int Limit { get; private set; }
        float yaw, speed, since, still, calm;
        readonly Queue<Vector3> trail = new();          // oyuncunun geçtiği yol: polis aynı izden gider, köşe kesmez
        Vector3 last;

        internal static int LimitAt(Vector3 at) => RichCity.Between(at.x, at.z) ? 70 : 50;

        internal static CityPolice Begin(Transform root, CareerRunner owner)
        {
            var me = Shapes.Root(root, "Polis").gameObject.AddComponent<CityPolice>();
            me.runner = owner;
            me.Make();
            return Current = me;
        }

        void OnDestroy() { rider?.Free(); if (Current == this) Current = null; }

        // ---------- Görünüm ----------

        void Make()
        {
            yard = transform;
            // Beyaz motor, lacivert şerit.
            bike = new Motor(yard, 1, look: new RideLook { Paint = 15, Stripe = 11, Neon = 0, Plate = "155" });
            bike.Solid = false;
            bike.Down(false);
            rider = Folk.Create(bike.Lean, 4, Cosmetics.Set(0, Cosmetics.Slot.Outfit, 3), 77);
            if (rider != null)
            {
                rider.Frame.localPosition = Motor.Seat;
                rider.Sitting = true;
                rider.Pegs = Motor.Peg - Motor.Seat;
                foreach (var c in rider.Frame.GetComponentsInChildren<Collider>(true)) Destroy(c);
                helmet.Wear(rider, true, 0xf2f4f6, 0x1c3f8c);
                for (int i = 0; i < 4; i++) rider.Tick(.4f, 0);
            }
            // Tepe lambası: selenin arkasında, iki renk sırayla.
            beacon = Shapes.Root(bike.Lean, "Tepe lambası", new Vector3(0, .98f, -.62f));
            Disc(beacon, new(0, .10f, 0), .03f, .24f, 0x2a2e34);
            Ball(beacon, new(-.05f, .25f, 0), Vector3.one * .09f, 0x2f6bff, true);
            Ball(beacon, new(.05f, .25f, 0), Vector3.one * .09f, 0xff2a2a, true);
            blue = Glow(-.3f, new Color(.25f, .45f, 1));
            red = Glow(.3f, new Color(1, .2f, .2f));
            // Gece çevirmesi: motorun gerisinde levha, kaldırım kenarında dubalar.
            check = Shapes.Root(yard, "Kontrol noktası");
            PatrolKit.StopBoard(check, new Vector3(.1f, 0, -2.9f), 0);
            foreach (float z in new[] { -4.6f, -1.7f, 1.9f }) PatrolKit.Cone(check, new Vector3(-.15f, 0, z));
            foreach (var c in check.GetComponentsInChildren<Collider>(true)) Destroy(c);
            StreetBuilder.SetLayer(check, StreetBuilder.Outside);
            engine = CitySounds.Loop(bike.Root.gameObject, CitySounds.Engine(1), 45);
            siren = CitySounds.Loop(bike.Root.gameObject, CitySounds.Siren, 70);
            StreetBuilder.SetLayer(bike.Root, StreetBuilder.Outside);

            Light Glow(float x, Color c)
            {
                var l = Shapes.Root(beacon, "Çakar", new Vector3(x, .4f, 0)).gameObject.AddLight();
                l.type = LightType.Point;
                l.color = c;
                l.range = 9;
                l.intensity = 0;
                l.shadows = LightShadows.None;
                l.Only(1 << StreetBuilder.Outside | 1);
                return l;
            }
        }

        // ---------- Nöbet ----------

        /// <summary>Nöbet yeri dört saatte bir değişir; herkes için aynı güne aynı sırayla düşer.</summary>
        static int Turn(int day, float hour) => (day * 5 + (int)(hour / 4) * 3) % posts.Length;

        /// <summary>Sınama: nöbet yeri değişmez; Ready ara vermeden yeniden bakar.</summary>
        internal bool Hold;
        internal void Ready() { Now = Mode.Post; calm = 0; }

        void Stand()
        {
            if (Hold) return;
            float hour = S.Data.minute / 60 % 24;
            int want = Turn(S.Data.day, hour);
            if (want == Spot) return;
            // Oyuncunun gözünün önünde yer değiştirmez.
            if (Spot >= 0 && (Me - At).sqrMagnitude < 70 * 70) return;
            Spot = want;
            Place(posts[want]);
        }

        internal void Place((float x, float z, float yaw) p)
        {
            At = new Vector3(p.x, Apartman.StreetY + .12f, p.z);
            yaw = p.yaw;
            speed = 0;
            Now = Mode.Post;
            check.localPosition = At - StreetBuilder.Offset;
            // Yanındaki şeridin aktığı yöne döner: levhanın yüzü gelen araca bakar.
            RichCity.Nearest(At.x, At.z, out float x, out float z, true);
            check.localRotation = Quaternion.LookRotation(new Vector3(z - At.z, 0, At.x - x));
            Pose(0);
        }

        static Vector3 Me => HouseMode.Walker.transform.localPosition;

        void Pose(float turned)
        {
            bike.Root.localPosition = At - StreetBuilder.Offset;
            bike.Root.localRotation = Quaternion.Euler(0, yaw, 0);
            bike.Pose(Mathf.Clamp(turned * .3f, -24, 24), -Mathf.Clamp(Mathf.Atan(speed * turned * Mathf.Deg2Rad / 9.81f) * Mathf.Rad2Deg, -34, 34), speed / 33);
        }

        void Update()
        {
            if (CareerMode.AtTable || !HouseMode.Walker) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            var riding = CityRides.Riding;
            var me = Me;
            switch (Now)
            {
                case Mode.Post:
                    Stand();
                    if (riding != null && Time.time > calm && !runner.Busy && !CityRace.On) Watch(me);
                    break;
                case Mode.Chase: Chase(me, riding, dt); break;
                case Mode.Return:
                    // Gözden kaybolunca nöbet yerine döner.
                    if ((me - At).sqrMagnitude > 60 * 60 || Time.time > since + 12) { Now = Mode.Post; Spot = -1; }
                    break;
            }
            bool loud = Now == Mode.Chase || Now == Mode.Stop, dark = Motor.Dark;
            // Kovalarken de yerinde kalır; saati gelince oyuncu uzaktayken kurulup kaldırılır.
            if (check.gameObject.activeSelf != S.DrunkHours && (check.localPosition + StreetBuilder.Offset - me).sqrMagnitude > 45 * 45) check.gameObject.SetActive(S.DrunkHours);
            bool first = Mathf.Repeat(Time.time * 3.2f, 1) < .5f;
            float power = loud || S.DrunkHours ? dark ? 14 : 5 : 0;
            blue.intensity = first ? power : 0;
            red.intensity = first ? 0 : power;
            bool quiet = KiraathanePeople.Quiet;
            Sing(siren, Now == Mode.Chase && !quiet, .30f);
            Sing(engine, speed > .5f && !quiet, .30f);
            engine.pitch = .75f + speed / 22;
            bike.Lamp(dark);
            if (rider != null)
            {
                (rider.LeftGoal, rider.RightGoal) = (bike.Hand(-1), bike.Hand(1));
                rider.Bend = 6 + speed * .3f;
                rider.Look = riding != null || (me - At).sqrMagnitude < 100 ? HouseMode.Root.TransformPoint(me + Vector3.up * 1.3f) : (Vector3?)null;
                rider.Tick(dt, 0);
            }

            void Sing(AudioSource s, bool on, float volume)
            {
                if (on && !s.isPlaying) s.Play(); else if (!on && s.isPlaying) s.Stop();
                s.volume = volume * KiraathanePeople.Volume;
            }
        }

        // Radar ve çevirme: önünden geçen araca bakar.
        void Watch(Vector3 me)
        {
            var off = me - At;
            off.y = 0;
            float near = off.magnitude;
            Limit = LimitAt(me);
            if (S.DrunkHours && near < 13)
            {
                Seen = CityRides.Current.Kmh;
                Begin(StopKind.Drunk);
                return;
            }
            if (near < 24 && S.SpeedFine(CityRides.Current.Kmh, Limit) > 0)
            {
                Seen = CityRides.Current.Kmh;
                Begin(StopKind.Speed);
            }
        }

        internal void Begin(StopKind kind)
        {
            Kind = kind;
            Now = Mode.Chase;
            since = Time.time;
            still = 0;
            trail.Clear();
            last = Me;
            trail.Enqueue(last);
            runner.Ui.Toast(kind == StopKind.Goods ? "Devriye telsizle haber verdi. Kenara çek ve dur." : kind == StopKind.Drunk ? "Polis çevirmesi: kenara çek ve dur." : $"Radar: {Mathf.RoundToInt(Seen)} km/sa, sınır {Limit}. Kenara çek ve dur.");
            Debug.Log($"OKEY polis {kind} hız {Seen:F0} sınır {Limit}");
        }

        void Chase(Vector3 me, RideData riding, float dt)
        {
            if (riding == null) { Caught(); return; } // araçtan inen de durmuş sayılır
            if ((me - last).sqrMagnitude > 1.4f) { trail.Enqueue(me); last = me; }
            float gap = Vector3.Distance(new Vector3(me.x, 0, me.z), new Vector3(At.x, 0, At.z)), theirs = Mathf.Abs(CityRides.Current.Speed);
            // Uzaktayken yetişir, yaklaşınca aynı hızda arkada kalır.
            float want = gap > 9 ? Mathf.Min(34, theirs + (gap - 7) * .55f) : gap < 5 ? 0 : theirs;
            speed = Mathf.MoveTowards(speed, want, dt * (want > speed ? 7.5f : 11));
            float step = speed * dt, was = yaw;
            while (step > 0 && trail.Count > 0)
            {
                var to = trail.Peek() - At;
                to.y = 0;
                float d = to.magnitude;
                if (d < .7f) { trail.Dequeue(); continue; }
                float go = Mathf.Min(step, d);
                At += to / d * go;
                yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 260 * dt);
                step -= go;
                if (go >= d) trail.Dequeue();
            }
            At = new Vector3(At.x, Mathf.MoveTowards(At.y, me.y, dt * 1.5f), At.z);
            Pose(Mathf.DeltaAngle(was, yaw) / Mathf.Max(dt, .001f));
            bike.Roll(speed * dt);
            still = theirs < 1.2f ? still + dt : 0;
            if (still > .8f && gap < 14) { Caught(); return; }
            if (Time.time - since > CareerState.ChaseFor || gap > CareerState.ChaseFree) Lost();
        }

        void Lost()
        {
            int fine = S.StopFine(Kind, Seen, Limit);
            // Ayık sürücü çevirmeden kaçarsa da kaçmıştır: en az durmama cezası yazılır.
            int written = S.Escaped(Mathf.Max(fine, 400));
            runner.Ui.Toast($"İzini kaybettirdin. Plakana {Interface.Cash(written)} ceza yazıldı, sabah kesilir.");
            Over();
            CareerMode.Save();
        }

        void Caught()
        {
            Now = Mode.Stop;
            speed = 0;
            Pose(0);
            runner.Ui.PolicePage(this);
        }

        /// <summary>İşlem bitti: polis bir süre gözünü başka yere çevirir.</summary>
        internal void Over()
        {
            Now = Mode.Return;
            since = Time.time;
            calm = Time.time + 25;
        }
    }
}
