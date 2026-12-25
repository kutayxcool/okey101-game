using System.Collections;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Yan işlerin denemesi (-okeyCareerPart sehir:13): liman ve durak görüntüleri, balık tutma, paket servis, taksi mesaisi, telefondaki İşler.
    internal static partial class CareerShots
    {
        static IEnumerator CityWork()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            var jobs = CityJobs.Current;
            var rides = CityRides.Current;
            Check(CityHarbour.Current && CityTaxi.Current && jobs, "liman, durak ve işler kuruldu");
            if (!jobs) yield break;
            int doors = jobs.Doors.Count;
            Check(doors >= 24, $"teslimat kapısı {doors}");
            Vector3 L(float x, float y, float z) => CityHarbour.There(x, y, z);
            Vector3 T(float x, float y, float z) => CityTaxi.There(x, y, z);
            foreach (float hour in new[] { 11f, 21.5f })
            {
                s.Data.minute = hour * 60;
                Fed();
                foreach (var (name, at, look) in new[]
                {
                    ("liman_yol", L(-3, 1.75f, -9), L(1, 1.8f, 6)), ("liman", L(4, 1.75f, 1.2f), L(-3, .6f, 12)), ("hacer", L(-7.9f, 1.75f, -.9f), L(-9.6f, 1.2f, 5)), ("iskele", L(12, 1.75f, 14), L(0, .8f, 20)),
                    ("reis", L(4.7f, 1.75f, .3f), L(6.4f, 1.3f, 3.6f)), ("liman_sag", L(6.6f, 1.75f, 6.6f), L(-9, .3f, 13)),
                    ("durak_yol", T(9, 1.75f, 10.5f), T(-2, 1.6f, -6)), ("durak", T(-7.6f, 1.75f, 3.5f), T(2, 1.4f, -8)), ("kahya", T(1.4f, 1.75f, .6f), T(2.4f, 1.3f, -2.6f)), ("durak_ic", T(6.6f, 1.75f, -3), T(0, 1.4f, -10))
                })
                {
                    yield return Stand(at, look, .8f);
                    var m = new Meter();
                    for (float until = Time.unscaledTime + .5f; Time.unscaledTime < until;) { yield return null; m.Tick(); }
                    Debug.Log($"OKEY işler hız {(int)hour} {name}: {m}");
                    yield return Shot($"w{(int)hour}_{name}");
                }
            }
            s.Data.minute = 10 * 60;
            Fed();
            yield return Angling(L);
            yield return Courier(jobs, rides);
            yield return Driver(jobs, rides);
            // Telefondaki üç sayfa ve geçme tuşu.
            s.Data.phone.model = PhoneShop.Models.Length - 1;
            for (int i = 0; i < 3; i++)
            {
                Phone.Current.ShowJobs(i);
                yield return new WaitForSecondsRealtime(.7f);
                yield return Shot($"z_telefon_{i}");
            }
            Phone.Current.Close(true);
            long before = s.Money;
            int left = s.SkipsLeft;
            string said = jobs.Skip(JobKind.Fishing, jobs.Usual(JobKind.Fishing));
            Check(s.Money > before && s.SkipsLeft == left - 1, $"iş geçildi, {s.Money - before} dolar: {said}");
        }

        // Üç olta: atılır, vurunca çekilir, gerginliğe bakarak sarılır.
        static IEnumerator Angling(System.Func<float, float, float, Vector3> at)
        {
            var s = CareerMode.State;
            yield return Stand(at(CityHarbour.Posts[1], 1.75f, CityHarbour.PostZ - 1.6f), at(CityHarbour.Posts[1], 1.2f, CityHarbour.PostZ + 6), .5f);
            yield return Shot("b_yer");
            CityFishing.Open(1, Runner);
            var f = CityFishing.Current;
            Check(f, "olta alındı");
            if (!f) yield break;
            f.Force = false;
            yield return new WaitForSeconds(.5f);
            yield return Shot("b_hazir");
            int got = 0;
            for (int n = 0; n < 3; n++)
            {
                f.Force = true;
                yield return new WaitForSeconds(n == 0 ? .9f : .5f);
                if (n == 0) yield return Shot("b_guc");
                f.Force = false;
                yield return new WaitForSeconds(.45f);
                if (n == 0) yield return Shot("b_atis");
                bool shot = false;
                for (float until = Time.time + 40; Time.time < until && (f.Now is CityFishing.Step.Fly or CityFishing.Step.Wait);)
                {
                    if (!shot && f.Now == CityFishing.Step.Wait && n == 0) { shot = true; yield return new WaitForSeconds(.8f); yield return Shot("b_bekleme"); }
                    f.Force = f.Plunged;
                    yield return null;
                }
                shot = false;
                for (float until = Time.time + 45; f.Now == CityFishing.Step.Fight && Time.time < until;)
                {
                    f.Force = f.Fighting.Tension < .62f;
                    if (!shot && f.Fighting.Near > .45f) { shot = true; yield return Shot($"b_cekis_{n}"); }
                    yield return null;
                }
                f.Force = false;
                yield return new WaitForSeconds(1.1f);
                Check(f.Now == CityFishing.Step.Show, $"atış {n + 1} bitti: {f.Now}, kova {s.Jobs.creel.Count}");
                yield return Shot($"b_sonuc_{n}");
                got = s.Jobs.creel.Count;
                f.Force = true;
                yield return new WaitForSeconds(.2f);
                f.Force = false;
                yield return new WaitForSeconds(.3f);
            }
            f.Leave();
            yield return new WaitForSeconds(.4f);
            Check(!CityFishing.Current && HouseMode.Walker.enabled && !Runner.Busy, "olta bırakıldı");
            Check(got > 0, $"kovada {got} balık, {s.CreelWorth} dolar");
            long before = s.Money;
            int worth = s.CreelWorth;
            var (paid, _) = s.SellFish();
            Check(paid == worth && s.Money == before + worth && s.Jobs.creel.Count == 0, $"balık satıldı {paid}");
            Fed();
        }

        // İki kapılık iş: paket alınır, birine motorla gidilir, birinde yanlış zile de basılır.
        static IEnumerator Courier(CityJobs jobs, CityRides rides)
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            var job = jobs.Offers[1];
            Debug.Log($"OKEY iş {job.Cargo.Name} {job.Doors.Length} kapı {job.Metres:F0} m {job.Pay} dolar {job.Seconds:F0} sn");
            jobs.Take(job);
            var from = RichCity.Spots[(int)job.Cargo.From];
            float ground = Apartman.StreetY;
            yield return Stand(new Vector3(from.X - 1.2f, ground + 1.75f, from.Z - 1.4f), new Vector3(from.X, ground + .4f, from.Z), .8f);
            yield return Shot("k_paket");
            var pick = Spotted("Paketi al");
            Check(pick, "paket kapının önünde");
            if (!pick) { jobs.Drop(); yield break; }
            pick.Use();
            yield return new WaitForSeconds(.6f);
            Check(jobs.Stop == 0, "paket alındı");
            yield return Shot("k_kucak");
            // Motorla: çanta sürücünün sırtında.
            var moto = s.RideOf(0);
            if (moto == null) { s.Data.rides.Add(moto = new RideData { model = 0 }); rides.Refresh(); }
            yield return Ride(moto, new Vector3(RichCity.East - 1.75f, ground, 60), 180);
            yield return new WaitForSeconds(.4f);
            yield return Shot("k_motor");
            rides.Turn(120, 6);
            yield return new WaitForSeconds(.3f);
            yield return Shot("k_motor_yan");
            rides.Turn(0, 0);
            rides.Dismount();
            long before = s.Money;
            for (int stop = 0; stop < 2; stop++)
            {
                var goal = CityMap.Goal;
                CityJobs.Door door = default;
                float best = 99;
                foreach (var d in jobs.Doors) { float far = (new Vector2(d.At.x, d.At.z) - goal).magnitude; if (far < best) (best, door) = (far, d); }
                var face = Quaternion.Euler(0, door.Yaw, 0) * Vector3.forward;
                yield return Stand(door.Wall + face * 2.6f + Vector3.up * 1.75f, door.Wall + Vector3.up * 1.3f, .7f);
                yield return Shot($"k_kapi_{stop}");
                var bell = Spotted("Zile bas");
                Check(bell, $"zil {stop + 1}");
                if (!bell) { jobs.Drop(); yield break; }
                bell.Use();
                yield return new WaitForSecondsRealtime(.4f);
                yield return Shot($"k_zil_{stop}");
                string right = jobs.Parcel.Names[jobs.Stop];
                if (stop == 1)
                {
                    foreach (var n in CourierJob.Bells(right, jobs.BellSeed)) if (n != right) { jobs.Ring(n); break; }
                    yield return new WaitForSecondsRealtime(.4f);
                    yield return Shot("k_zil_yanlis");
                }
                jobs.Ring(right);
                yield return new WaitForSeconds(3);
                yield return Shot($"k_teslim_{stop}");
                yield return new WaitForSeconds(3.6f);
            }
            Check(jobs.Parcel == null && s.Money > before && s.Jobs.done[0] == 1, $"paketler teslim, {s.Money - before} dolar");
            yield return Shot("k_bitti");
            Fed();
        }

        // İş yerinin görünmez kutusu: E'nin yaptığını çağırır.
        static HouseInteractable Spotted(string prompt)
        {
            HouseInteractable best = null;
            float far = 5;
            foreach (var h in Object.FindObjectsByType<HouseInteractable>(FindObjectsSortMode.None))
            {
                if (h.Prompt == null || !h.Prompt.StartsWith(prompt)) continue;
                float d = (h.transform.position - HouseMode.Eye.transform.position).magnitude;
                if (d < far) (far, best) = (d, h);
            }
            return best;
        }

        // Durağın taksisiyle bir yolcu: teklif, alma, soru, varış, inen yolcu, mesai sonu.
        static IEnumerator Driver(CityJobs jobs, CityRides rides)
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            yield return Stand(CityTaxi.There(1.4f, 1.75f, .6f), CityTaxi.There(2.4f, 1.3f, -2.6f), .5f);
            ui.CabPage();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("t_defter");
            ui.CloseCareerPage();
            string no = jobs.StartShift(null);
            Check(no == null && jobs.OnLoan, $"mesai başladı {no}");
            if (no != null) yield break;
            yield return new WaitForSeconds(.5f);
            yield return Stand(CityTaxi.There(-5.4f, 1.75f, 1.5f), CityTaxi.There(-.3f, .8f, -6.2f), .8f);
            yield return Shot("t_kiralik");
            var cab = jobs.Cab1;
            var traffic = Object.FindAnyObjectByType<CityTraffic>();
            traffic.gameObject.SetActive(false);
            // Duraktan yola kendi tekeriyle çıkar.
            rides.Mount(cab);
            yield return new WaitForSeconds(.4f);
            int hits = rides.Crashes;
            yield return Through(12, new Vector3(RichCity.East + 1.8f, 0, cab.z + 2.5f), new Vector3(RichCity.East - 1.6f, 0, cab.z - 12));
            Check(rides.Auto.Count == 0 && rides.Crashes == hits, $"taksi duraktan çıktı, çarpma {rides.Crashes - hits}");
            yield return Halt();
            for (float until = Time.time + 8; jobs.Call == null && Time.time < until;) yield return null;
            Check(jobs.Call != null, "yolcu teklifi geldi");
            if (jobs.Call == null) yield break;
            yield return Shot("t_teklif");
            jobs.Accept();
            yield return Beside(CityMap.Goal, rides, cab);
            yield return new WaitForSeconds(.3f);
            yield return Shot("t_yolcu");
            for (float until = Time.time + 9; jobs.phase != CityJobs.Phase.Drive && Time.time < until;) yield return null;
            Check(jobs.phase == CityJobs.Phase.Drive, $"yolcu bindi: {jobs.phase}");
            if (jobs.phase != CityJobs.Phase.Drive) yield break;
            yield return Shot("t_bindi");
            // Yolun ortasına gelince soru sorulur.
            yield return new WaitForSecondsRealtime(.8f); // yol yeni hedefe göre çizilsin
            var way = new System.Collections.Generic.List<(float x, float z)>(CityMap.Way);
            if (way.Count > 1)
            {
                var (a, b) = (way[(way.Count - 1) / 2], way[(way.Count - 1) / 2 + 1]);
                yield return Beside(new Vector2((a.x + b.x) / 2, (a.z + b.z) / 2), rides, cab);
            }
            for (float until = Time.time + 12; jobs.Asking < 0 && Time.time < until;) yield return null;
            Check(jobs.Asking >= 0, "yolcu soru sordu");
            yield return Shot("t_soru");
            float joy = jobs.Fare?.Joy ?? 0;
            if (jobs.Asking >= 0) jobs.Reply(0);
            Check(jobs.Fare != null && !Mathf.Approximately(jobs.Fare.Joy, joy), $"cevap verildi, memnuniyet {joy:F0} > {jobs.Fare?.Joy:F0}");
            yield return new WaitForSeconds(.4f);
            yield return Shot("t_cevap");
            long before = s.Money;
            yield return Beside(CityMap.Goal, rides, cab);
            for (float until = Time.time + 5; jobs.Fare != null && Time.time < until;) yield return null;
            Check(jobs.Trips == 1 && s.Money > before, $"yolcu indi, {s.Money - before} dolar, yıldız {jobs.Stars:F0}");
            rides.Turn(70, 8);
            yield return new WaitForSeconds(.9f);
            yield return Shot("t_indi");
            rides.Turn(0, 0);
            rides.FirstPerson = true;
            yield return new WaitForSeconds(.4f);
            yield return Shot("t_ic");
            rides.FirstPerson = false;
            jobs.EndShift();
            yield return new WaitForSeconds(.6f);
            Check(!jobs.OnShift && CityRides.Riding == null && rides.Loan == null && HouseMode.Walker.enabled, "mesai bitti, taksi durağa döndü");
            yield return Shot("t_bitti");
            traffic.gameObject.SetActive(true);
            Fed();
        }

        // Taksiyi hedefin önündeki yola, sağ şeride koyar.
        static IEnumerator Beside(Vector2 goal, CityRides rides, RideData cab)
        {
            RichCity.Nearest(goal.x, goal.y, out float x, out float z, true);
            RichCity.Nearest(goal.x, goal.y + 3, out float x2, out float z2, true);
            bool north = Mathf.Abs(z2 - z) > .5f;
            yield return Ride(cab, new Vector3(north ? x + 1.75f : x, Apartman.StreetY, north ? z : z - 1.75f), north ? 0 : 90);
        }
    }
}
