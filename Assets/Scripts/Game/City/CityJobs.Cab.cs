using System.Collections;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Okey.Game
{
    // Taksicilik: mesai açılınca arabada yolcu teklifi düşer; al (1) ya da sıradakini bekle (2). Yolcu kaldırımda el sallar,
    // yanında durunca biner. Yolda sorduğuna 1, 2, 3 ile cevap verilir; sert fren, savrulma ve çarpma memnuniyeti düşürür.
    internal sealed partial class CityJobs
    {
        internal enum Phase { Wait, Offer, Go, Board, Drive }

        internal Phase phase { get; private set; }
        RideData shift;
        Transform badge;
        Folk waiting;
        float pause, clock, rate, lastV, lastYaw, away, askLeft;
        int seed, asked;

        internal bool OnShift => shift != null;
        internal bool OnLoan => shift != null && shift == CityRides.Current.Loan;
        internal RideData Cab1 => shift;
        internal bool Driving => shift != null && CityRides.Riding == shift;
        /// <summary>Kabul edilen yolcu.</summary>
        internal CabRide Fare { get; private set; }
        /// <summary>Cevap bekleyen teklif.</summary>
        internal CabRide Call { get; private set; }
        /// <summary>Yolcunun cevap beklediği söz; -1 yok.</summary>
        internal int Asking { get; private set; } = -1;
        internal float Clock => clock;
        internal int Trips { get; private set; }
        internal int Made { get; private set; }
        int stars;
        internal float Stars => Trips == 0 ? 0 : stars / (float)Trips;
        internal string Said { get; private set; }         // yolcunun son sözü ya da cevaba tepkisi
        float saidUntil;

        void Say(string line, float seconds) => (Said, saidUntil) = (line, Time.time + seconds);

        /// <summary>Mesaiyi başlatır. own null ise durağın sarı taksisi verilir. Dönen: olmadıysa nedeni.</summary>
        internal string StartShift(RideData own)
        {
            if (OnShift) return "Zaten mesaidesin.";
            if (Parcel != null) return "Önce elindeki paketi bitir.";
            if (S.OverDrunk) return "“Bu nefesle direksiyona geçemezsin, önce ayıl.”";
            var rides = CityRides.Current;
            if (own == null)
            {
                var (x, z, yaw) = CityTaxi.Bay;
                if (!CityRides.Free(6, x, z, yaw)) (x, z, yaw) = CityRides.Spot(6, null, Around());
                own = new RideData { model = 6, x = x, z = z, yaw = yaw, paint = 4, plate = "34 T 1453" };
                rides.Lend(own);
            }
            shift = own;
            (phase, pause, Trips, Made, stars, Asking, Said) = (Phase.Wait, 3, 0, 0, 0, -1, null);
            seed = S.Data.day * 512 + (int)S.Data.minute + S.Jobs.done[1] * 7;
            if (CityRides.Riding != own) CityMap.Aim(CareerState.RideModels[own.model].Name, own.x, own.z);
            return null;

            static IEnumerable<(float, float, float)> Around()
            {
                for (float z = RichCity.CabsFrom - 2; z > RichCity.CabsFrom - 40; z -= 1.5f) yield return (RichCity.East + 1.9f, z, 0);
            }
        }

        /// <summary>Mesai biter; durağın arabasındaki hasar kazançtan kesilir.</summary>
        internal void EndShift(bool quiet = false)
        {
            if (!OnShift) return;
            LoseFare();
            Call = null;
            int cost = 0;
            bool loan = OnLoan;
            var car = shift;
            shift = null;
            if (badge) Destroy(badge.gameObject);
            badge = null;
            if (loan)
            {
                cost = Mathf.Min(CareerState.RepairPrice(car) / 5 * 5, Mathf.Max(0, Made / 2));
                if (cost > 0) S.PayJobDamage(cost);
                CityRides.Current.Lend(null);
            }
            if (CityMap.GoalName == CareerState.RideModels[car.model].Name) CityMap.Forget();
            runner.MoneyChanged();
            CareerMode.Save();
            if (quiet) return;
            runner.Ui.Toast(Trips == 0 ? "Mesai bitti. Bugün siftah olmadı." : cost > 0 ? $"Mesai bitti: {Trips} yolcu, {Interface.Cash(Made)}. Kaporta için {Interface.Cash(cost)} kesildi." : $"Mesai bitti: {Trips} yolcu, {Interface.Cash(Made)}.");
        }

        void LoseFare()
        {
            if (Fare == null && waiting == null) return;
            Fare = null;
            Asking = -1;
            if (waiting != null) { Leave(waiting, waiting.Frame.localPosition); waiting = null; }
            ForgetGoal();
            CityRides.Current.Hold = false;
        }

        Vector3 CabAt()
        {
            var m = CityRides.Current.MachineOf(shift);
            return m == null ? new Vector3(shift.x, 0, shift.z) : HouseMode.Root.InverseTransformPoint(m.Root.position);
        }

        // Kapının önündeki yolun noktası: araba oraya yanaşır.
        static Vector2 Road((float x, float z) p)
        {
            RichCity.Nearest(p.x, p.z, out float x, out float z, true);
            return new Vector2(x, z);
        }
        static float Off(Vector3 at, (float x, float z) p) => (new Vector2(at.x, at.z) - Road(p)).magnitude;

        void Cab(float dt, bool still)
        {
            var rides = CityRides.Current;
            if (!OnLoan && !S.Rides.Contains(shift)) { EndShift(); return; }
            var m = rides.MachineOf(shift);
            if (!badge && m != null) badge = CityTaxi.Dress(m);
            if (Said != null && Time.time > saidUntil) Said = null;
            if (still) return;
            var keys = Keyboard.current;
            int key = keys == null ? 0 : keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame ? 1 : keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame ? 2
                : keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame ? 3 : 0;
            var at = CabAt();
            if (Driving && CityMap.GoalName == CareerState.RideModels[shift.model].Name) CityMap.Forget();
            switch (phase)
            {
                case Phase.Wait:
                    if (!Driving || (pause -= dt) > 0) return;
                    Call = CabRide.Make(++seed, (at.x, at.z), Steps);
                    (phase, clock) = (Phase.Offer, 20);
                    ScreenSound.Play("zil", .5f);
                    break;
                case Phase.Offer:
                    if (!Driving) return;
                    if (key == 1) Accept();
                    else if (key == 2 || (clock -= dt) <= 0) Next1();
                    break;
                case Phase.Go:
                    clock -= dt;
                    if (waiting != null)
                    {
                        // Araba görününce el sallar.
                        bool near = (at - waiting.Frame.localPosition).magnitude < 45;
                        waiting.RightGoal = near ? new Vector3(.34f + .10f * Mathf.Sin(Time.time * 6), 1.86f, .18f) : null;
                        if (m != null) waiting.Look = m.Root.position + Vector3.up;
                        waiting.Tick(dt, 0);
                    }
                    if (clock <= 0)
                    {
                        LoseFare();
                        runner.Ui.Toast("Yolcu beklemekten sıkıldı, dolmuşa bindi.");
                        (phase, pause) = (Phase.Wait, 4);
                    }
                    else if (Driving && Mathf.Abs(rides.Speed) < .8f && Off(at, Fare.From) < 9) StartCoroutine(Board());
                    break;
                case Phase.Drive: Drive(dt, at, key); break;
            }
        }

        internal void Accept()
        {
            if (Call == null) return;
            if (S.OverDrunk) { EndShift(true); runner.Ui.Toast("Bu kafayla yolcu taşınmaz, mesai bitti."); return; }
            (Fare, Call) = (Call, null);
            var d = DoorAt(Fare.From);
            waiting = Resident(ground, seed * 7 + (int)Fare.Kind);
            if (waiting != null)
            {
                waiting.Frame.localPosition = d.At;
                waiting.Frame.localRotation = Quaternion.Euler(0, d.Yaw, 0);
            }
            var here = CabAt();
            clock = 45 + RichCity.Along(here.x, here.z, Fare.From.x, Fare.From.z) / 5;
            phase = Phase.Go;
            var road = Road(Fare.From);
            Aim("Yolcu", road.x, road.y);
            ScreenSound.Play("tuszil", .4f);
        }

        internal void Next1()
        {
            Call = null;
            (phase, pause) = (Phase.Wait, 2);
        }

        IEnumerator Board()
        {
            phase = Phase.Board;
            CityRides.Current.Hold = true;
            var m = CityRides.Current.MachineOf(shift);
            if (waiting != null && m != null)
            {
                waiting.RightGoal = null;
                // Yolcunun durduğu yandaki arka kapıya yürür.
                var f = waiting.Frame;
                float side = m.Root.InverseTransformPoint(f.position).x >= 0 ? 1 : -1;
                yield return Walk(waiting, HouseMode.Root.InverseTransformPoint(m.Root.TransformPoint(new Vector3(side * (m.Wide + .42f), 0, -.55f))), 2.1f, 3.2f);
                Door1(m);
                yield return new WaitForSeconds(.35f);
                waiting?.Free();
                waiting = null;
            }
            CityRides.Current.Hold = false;
            if (Fare == null || shift == null) yield break;
            phase = Phase.Drive;
            (clock, asked, Asking, away, rate, lastV, lastYaw) = (Fare.Seconds, 0, -1, 0, 0, 0, CityRides.Current.Heading);
            var to = Road(Fare.To);
            Aim(Fare.Where, to.x, to.y);
            Say(CabRide.Hellos[(int)Fare.Kind], 6);
        }

        void Door1(Vehicle m)
        {
            var s = m.Root.GetComponent<AudioSource>();
            if (!s) s = KiraathanePeople.Source(m.Root.gameObject, 25);
            s.PlayOneShot(CitySounds.Clunk, .9f * KiraathanePeople.Volume);
        }

        // Kaldırımdan yola iner, arabanın yanında durur.
        static IEnumerator Walk(Folk f, Vector3 to, float pace, float longest)
        {
            var from = f.Frame.localPosition;
            float len = new Vector2(to.x - from.x, to.z - from.z).magnitude, time = Mathf.Min(longest, len / pace);
            var turn = Quaternion.LookRotation(new Vector3(to.x - from.x, 0, to.z - from.z).normalized);
            for (float t = 0; t < time; t += Time.deltaTime)
            {
                if (f.Frame == null) yield break;
                var p = Vector3.Lerp(from, to, t / time);
                if (Physics.Raycast(HouseMode.Root.TransformPoint(new Vector3(p.x, Apartman.StreetY + 1, p.z)), Vector3.down, out var hit, 1.6f, ~0, QueryTriggerInteraction.Ignore) && hit.normal.y > .8f && hit.distance > .6f)
                    p.y = HouseMode.Root.InverseTransformPoint(hit.point).y;
                f.Frame.localPosition = p;
                f.Frame.localRotation = Quaternion.Slerp(f.Frame.localRotation, turn, 1 - Mathf.Exp(-9 * Time.deltaTime));
                f.Look = null;
                f.Tick(Time.deltaTime, len / time);
                yield return null;
            }
        }

        void Drive(float dt, Vector3 at, int key)
        {
            var rides = CityRides.Current;
            if (!Driving)
            {
                // Yolcuyu arabada bırakıp giden parasını da bırakır.
                if ((away += dt) < 20) return;
                Trips++;
                stars++;
                LoseFare();
                runner.Ui.Toast("“Beni arabada unuttun!” Yolcu para vermeden indi.");
                (phase, pause) = (Phase.Wait, 4);
                return;
            }
            away = 0;
            clock -= dt;
            float raw = Mathf.Clamp((rides.Speed - lastV) / Mathf.Max(dt, .001f), -24, 24);
            rate += (raw - rate) * Mathf.Min(1, dt * 7);
            float turned = Mathf.DeltaAngle(lastYaw, rides.Heading) * Mathf.Deg2Rad / Mathf.Max(dt, .001f);
            (lastV, lastYaw) = (rides.Speed, rides.Heading);
            Fare.Feel(dt, rate, Mathf.Clamp(turned * rides.Speed, -24, 24), rides.Kmh);
            float left = CityMap.GoalName == goalName ? CityMap.Left : Off(at, Fare.To), part = 1 - left / Mathf.Max(1, Fare.Metres);
            if (Asking < 0 && asked < Fare.Asks.Length && part > (asked == 0 ? .16f : .55f) && Said == null) (Asking, askLeft) = (asked++, 11);
            if (Asking >= 0)
            {
                if (key > 0) Reply(key - 1);
                else if ((askLeft -= dt) <= 0) { Asking = -1; Fare.Joy = Mathf.Max(0, Fare.Joy - 4); Say("Yolcu camdan dışarı bakmaya başladı.", 3); }
            }
            if (Mathf.Abs(rides.Speed) < .8f && Off(at, Fare.To) < 11) Pay();
        }

        internal void Reply(int choice)
        {
            if (Asking < 0 || Fare == null) return;
            int joy = Fare.Answer(Asking, choice);
            Asking = -1;
            Say(joy >= 9 ? "Yolcu güldü, çok hoşuna gitti." : joy > 0 ? "Yolcu başını salladı." : joy > -9 ? "Yolcu yüzünü buruşturdu." : "Yolcu bozuldu, sustu.", 3.5f);
            ScreenSound.Play(joy > 0 ? "tuszil" : "hata", .3f);
        }

        void Pay()
        {
            var ride = Fare;
            bool lucky = Random.value < .5f, late = clock < 0;
            var (fare, tip) = ride.Settle(late, lucky);
            fare = S.JobPay(JobKind.Taxi, fare);
            if (OnLoan) fare = Mathf.RoundToInt(fare * (1 - CareerState.CabCut) / 5) * 5; // durağın payı; bahşiş şoförün
            string rank = S.EarnJob(JobKind.Taxi, fare + tip);
            Trips++;
            Made += fare + tip;
            stars += ride.Stars;
            // Yolcu iner, kaldırıma yürür.
            var m = CityRides.Current.MachineOf(shift);
            var road = Road(ride.To);
            var walk = new Vector3(ride.To.x - road.x, 0, ride.To.z - road.y).normalized;
            float side = m.Root.InverseTransformDirection(walk).x >= 0 ? 1 : -1;
            var f = Resident(ground, seed * 7 + (int)ride.Kind);
            if (f != null)
            {
                var from = HouseMode.Root.InverseTransformPoint(m.Root.TransformPoint(new Vector3(side * (m.Wide + .42f), 0, -.55f)));
                f.Frame.localRotation = Quaternion.LookRotation(walk);
                Leave(f, from, from + walk * Mathf.Min(7, Mathf.Max(2.4f, (new Vector2(ride.To.x, ride.To.z) - road).magnitude)));
            }
            Door1(m);
            Fare = null;
            Asking = -1;
            Said = null;
            ForgetGoal();
            runner.MoneyChanged();
            CareerMode.Save();
            ScreenSound.Play("para", .7f);
            string line = ride.Kind == RiderKind.Gambler ? tip > 0 ? "“Yazı geldi! Bahşişin iki katı.”" : "“Tura geldi, kısmet değilmiş.”" : ride.Stars >= 4 ? "“Ellerine sağlık kaptan.”" : ride.Stars >= 3 ? "“Hayırlı işler.”" : "“Bir daha bu taksiye binmem.”";
            Result("Yolcu indi", line, fare, tip, ride.Stars, rank);
            (phase, pause) = (Phase.Wait, 6);
        }

        // ---------- Yürüyüp gidenler ----------

        readonly List<Coroutine> going = new();
        void Leave(Folk f, Vector3 from, Vector3? to = null)
        {
            f.RightGoal = null;
            f.Frame.localPosition = from;
            going.Add(StartCoroutine(Go()));
            IEnumerator Go()
            {
                var end = to ?? from + f.Frame.localRotation * Vector3.forward * -.9f;
                yield return Walk(f, end, 1.5f, 6);
                yield return new WaitForSeconds(.4f);
                f.Free();
            }
        }
    }
}
