using System.Collections;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Paket servis turu: tezgâhtaki köşe, scooter, yola çıkan kurye, oyuncunun götürdüğü paket ve telefondaki sayfa.
    internal static partial class CareerShots
    {
        // Beş kurye yüzü yan yana: kask, eller ve oturuş; bir gündüz bir gece karesi.
        static IEnumerator RiderRound()
        {
            var made = new System.Collections.Generic.List<(Scooter bike, Folk folk)>();
            int[] styles = { 3, 5, 0, 7, 1 };
            for (int i = 0; i < styles.Length; i++)
            {
                var b = new Scooter(own.Live, "Dostlar Kıraathanesi", i);
                b.Root.localPosition = new Vector3(own.R - 1.5f - i * 1.15f, 0, 6.2f);
                b.Root.localRotation = Quaternion.identity;
                StreetBuilder.SetLayer(b.Root, StreetBuilder.Outside);
                var f = Folk.Create(own.Live, styles[i], Cosmetics.Set(0, Cosmetics.Slot.Outfit, 1 + i % 3), i * 7 + 3);
                b.Take(f);
                made.Add((b, f));
            }
            foreach (int hour in new[] { 13, 21 })
            {
                CareerMode.State.Data.minute = hour * 60;
                Runner.Sky.Snap(hour * 60);
                foreach (var (b, _) in made) b.Lamp(hour > 18);
                for (int k = 0; k < 20; k++) { foreach (var (_, f) in made) f.Tick(.05f, 0); yield return null; }
                Vector3 mid = made[2].bike.Root.position, ahead = made[2].bike.Root.forward, side = made[2].bike.Root.right;
                foreach (var (name, from) in new[] { ("on", mid + ahead * 3.6f), ("yan", mid + ahead * 2.6f + side * 3.4f), ("arka", mid - ahead * 3.6f + side * 1.2f) })
                {
                    Look(HouseMode.Root.InverseTransformPoint(from + Vector3.up * 1.65f), HouseMode.Root.InverseTransformPoint(mid + Vector3.up * 1.05f));
                    HouseMode.Walker.enabled = false;
                    foreach (var (_, f) in made) f.Tick(.02f, 0);
                    yield return null;
                    yield return Shot($"r{hour}_{name}");
                }
            }
            HouseMode.Walker.enabled = true;
        }

        // Her kapıda bekleyen müşteri tek tek çekilir: kapıyla hizası gözle denetlenir.
        static IEnumerator DoorRound(Venue v, OwnPost post)
        {
            var d = v.NextDrop;
            Check(v.TakeParcel(d, out var why), "paket hazır " + why);
            for (int i = 0; i < v.Doors.Length; i++)
            {
                d.door = i;
                d.until = v.D.clock + 60;
                post.Recall();
                yield return new WaitForSeconds(.15f);
                var c = post.Client;
                Check(c, "müşteri kapıda: " + v.Doors[i].Name);
                if (!c) continue;
                Look(HouseMode.Root.InverseTransformPoint(c.position + c.forward * 5.4f + c.right * 1.1f + Vector3.up * 1.7f), HouseMode.Root.InverseTransformPoint(c.position + Vector3.up * 1.35f));
                HouseMode.Walker.enabled = false;
                yield return new WaitForSeconds(.5f);
                yield return Shot($"q{i}_kapi");
            }
            HouseMode.Walker.enabled = true;
        }

        static IEnumerator PostTour()
        {
            var s = CareerMode.State;
            s.Data.minute = 13 * 60;
            Runner.Sky.Snap(s.Data.minute);
            bool cafe = picks != null && (System.Array.IndexOf(picks, 1) >= 0 || System.Array.IndexOf(picks, 3) >= 0);
            bool round = picks != null && (System.Array.IndexOf(picks, 2) >= 0 || System.Array.IndexOf(picks, 3) >= 0); // yalnız kapılar
            int gear = 255 | 1 << VenueGear.Courier;
            Venue v;
            if (cafe)
            {
                yield return Arrive(CareerPlace.Meydan);
                v = BuyCafe(gear, 1);
            }
            else v = Buy(1, gear, 1);
            own = OwnShop.Current;
            Runner.Venues.Rebuilt(v);
            var post = own.GetComponent<OwnPost>();
            Check(post && post.Station, "paket köşesi kuruldu");
            v.D.rating = 90;
            for (int i = 0; i < v.D.stock.Length; i++) v.D.stock[i] = 90;
            v.D.pot = 40;
            float x = own.R - 2.8f;
            Look(O(x, 1.62f, -6.8f), O(x, 1.2f, -8.8f));
            yield return new WaitForSeconds(.3f);
            if (!v.D.open) Check(v.Flip(out var why), "dükkân açıldı " + why);
            yield return new WaitForSeconds(.3f);
            Check(v.PostOpen, "hat açık");
            for (int i = 0; i < 3; i++) Check(v.Ring() != null, "telefon çaldı");
            yield return new WaitForSeconds(.4f);
            if (picks != null && System.Array.IndexOf(picks, 4) >= 0) { yield return RiderRound(); yield break; }
            if (round) { yield return DoorRound(v, post); yield break; }
            yield return View("p0_kose", O(x + .1f, 1.62f, -7.35f), O(x, 1.12f, -8.75f));
            yield return View("p1_kose_yan", O(x - 1.0f, 1.62f, -7.6f), O(x, 1.16f, -8.8f));
            yield return View("p2_scooter", O(own.R - 2.4f, 1.62f, 3.4f), O(own.R - (cafe ? -.9f : 1.0f), .6f, cafe ? 1.9f : 1.0f));
            yield return View("p3_scooter_arka", O(own.R - (cafe ? -3.4f : 3.4f), 1.62f, cafe ? 4.6f : 1.9f), O(own.R - (cafe ? -.9f : 1.0f), .7f, cafe ? 1.9f : 1.0f));
            // Oyuncu götürür.
            HouseMode.Walker.enabled = true;
            Look(O(x, 1.62f, -7.3f), O(x, 1.1f, -8.8f));
            yield return new WaitForSeconds(.6f);
            var first = v.NextDrop;
            var act = post.Station.GetComponent<HouseInteractable>();
            Check(act.Blocked() == null, "paket hazırlanabiliyor: " + act.Blocked());
            Check(act.CurrentPrompt.Contains("Paketi hazırla"), act.CurrentPrompt);
            yield return Shot("p4_hazirla");
            act.Use();
            yield return new WaitForSeconds(.6f);
            Check(v.Parcel == first && post.Client, "paket elde, müşteri kapıda");
            yield return Shot("p5_elde");
            var client = post.Client;
            var front = client.position + client.forward * 6 + client.right * 2.2f;
            Look(HouseMode.Root.InverseTransformPoint(front + Vector3.up * 1.6f), HouseMode.Root.InverseTransformPoint(client.position + Vector3.up * 1.4f));
            yield return new WaitForSeconds(.7f);
            yield return Shot("p6_kapi_uzak");
            Look(HouseMode.Root.InverseTransformPoint(client.position + client.forward * 1.9f + Vector3.up * 1.6f), HouseMode.Root.InverseTransformPoint(client.position + Vector3.up * 1.45f));
            yield return new WaitForSeconds(.7f);
            yield return Shot("p7_kapi");
            long till = v.D.till, money = s.Money;
            post.Give(first);
            yield return new WaitForSeconds(.8f);
            Check(v.D.till > till && s.Money > money && v.Parcel == null, $"hesap {v.D.till - till}, bahşiş {s.Money - money}");
            yield return Shot("p8_verildi");
            // Kurye.
            var rider = new WorkerData { name = "Yusuf Kara", job = (int)StaffJob.Courier, face = 3, wage = 700, speed = 3, smile = 3 };
            v.D.pool.Add(rider);
            Check(v.Hire(rider, out var full), "kurye işe girdi " + full);
            v.Ring();
            Runner.Venues.Rebuilt(v);
            Look(O(x - 1, 1.62f, -6.2f), O(x, 1.1f, -8.0f));
            yield return new WaitForSeconds(1.2f);
            yield return Shot("p9_kurye_paketler");
            Look(O(own.R - 4.6f, 1.62f, 3.0f), O(own.R - 1, .9f, 1.0f));
            float until = Time.time + 45;
            while (!post.Bike && Time.time < until) yield return null;
            Check(post.Bike, "kurye yola çıktı");
            yield return new WaitForSeconds(.35f);
            for (int i = 0; i < 5 && post.Bike; i++)
            {
                var b = post.Bike;
                var from = b.position + b.right * (i % 2 == 0 ? 2.6f : -2.4f) + b.forward * (i == 3 ? -2.6f : 2.2f);
                Look(HouseMode.Root.InverseTransformPoint(from + Vector3.up * 1.5f), HouseMode.Root.InverseTransformPoint(b.position + Vector3.up * .95f));
                HouseMode.Walker.enabled = false;
                yield return null;
                yield return Shot("pa_yol_" + i);
                yield return new WaitForSeconds(.55f);
            }
            HouseMode.Walker.enabled = true;
            Look(O(own.R - 4.6f, 1.62f, 3.0f), O(own.R - 1, .9f, 1.0f));
            yield return FrameTime("paket servis");
            int before = v.Post.done;
            until = Time.time + 60;
            while (v.Post.done <= before && Time.time < until) yield return null;
            Check(v.Post.done > before, "kurye teslim etti");
            // Gece farı.
            s.Data.minute = 20 * 60;
            Runner.Sky.Snap(s.Data.minute);
            for (int i = 0; i < 3; i++) v.Ring();
            until = Time.time + 40;
            yield return new WaitForSeconds(3);
            while (!post.Bike && Time.time < until) yield return null;
            if (post.Bike)
            {
                yield return new WaitForSeconds(1.1f);
                var b = post.Bike;
                if (b)
                {
                    Look(HouseMode.Root.InverseTransformPoint(b.position + b.right * 2.2f + b.forward * 3.6f + Vector3.up * 1.5f), HouseMode.Root.InverseTransformPoint(b.position + Vector3.up * .9f));
                    HouseMode.Walker.enabled = false;
                    yield return null;
                    yield return Shot("pb_gece");
                    HouseMode.Walker.enabled = true;
                }
            }
            yield return Runner.Phone.PostTour(v, Shot);
        }
    }
}
