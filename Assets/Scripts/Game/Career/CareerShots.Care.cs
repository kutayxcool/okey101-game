using System.Collections;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Hastane, polis ve hava denemesi (-okeyCareerPart sehir:11): hastanenin içi dışı, bayılıp uyanma, muayene, radar, çevirme, kaçış, yağmur ve sis.
    internal static partial class CareerShots
    {
        static IEnumerator CityCare()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            var clinic = CityHospital.Current;
            var police = CityPolice.Current;
            Check(clinic && police && CityWeather.Current, "hastane, polis ve hava kuruldu");
            if (!clinic || !police) yield break;
            Fed();
            if (s.RideOf(2) == null) { s.Data.money += 40000; s.BuyRide(2, RichCity.Home, 11, 0, out _); }
            var d = s.RideOf(2);
            Vector3 H(float x, float y, float z) => CityHospital.There(x, y, z);
            foreach (float hour in new[] { 11f, 21.5f })
            {
                s.Data.minute = hour * 60;
                Fed();
                foreach (var (name, at, look) in new[]
                {
                    ("yol", H(12, 1.7f, 11), H(-3, 3.4f, -8)), ("bahce", H(-15, 1.7f, 3), H(-4, 2.6f, -8)), ("acil", H(16, 1.7f, 2), H(8, 2, -10)),
                    ("danisma", H(-3, 1.75f, -7.2f), H(-3, 1.4f, -12)), ("bekleme", H(2.6f, 1.75f, -11), H(-8, 1.2f, -7.6f)), ("yatak", H(2.4f, 1.75f, -12.6f), H(4.6f, 1.0f, -17)),
                    ("eczane", H(1.2f, 1.75f, -9.6f), H(6, 1.5f, -9.2f)), ("doktor", H(-10.4f, 1.75f, -9.4f), H(-14, 1.2f, -14)),
                })
                {
                    yield return Stand(at, look, .8f);
                    yield return Shot($"h{(int)hour}_{name}");
                }
            }

            // Bayılan hastanede uyanır, muayene toparlar.
            s.Data.minute = 14 * 60;
            Fed();
            long had = s.Data.money;
            yield return Runner.Collapse(Trouble.Faint);
            yield return new WaitForSeconds(.5f);
            Check(s.Place == CareerPlace.Fener && CityHospital.Indoors(HouseMode.Walker.transform.localPosition), $"bayılan hastanede uyandı {HouseMode.Walker.transform.localPosition:F1} {s.Clock}");
            Check(had - s.Data.money == CareerState.FaintBill, $"serum {had - s.Data.money}");
            yield return Shot("i0_uyandi");
            s.Data.needs.drunk = 60;
            s.Data.needs.food = 20;
            Check(s.CanExamine(out _), "doktor sarhoşa bakar");
            s.Examine();
            Check(s.Drunk < 35 && s.Data.needs.food > 69, $"muayene toparladı: sarhoşluk {s.Drunk:F0}, tokluk {s.Data.needs.food:F0}");
            ui.CounterPage("Şehir Eczanesi", "Geçmiş olsun, aldığın doğruca çantana girer.", Dishes.Chemist, pack: true);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("i1_eczane_sayfa");
            ui.CloseCareerPage();

            // Radar: sınırı aşan durdurulur, kâğıt gelir, rica ve ödeme.
            s.Data.minute = 11 * 60;
            Fed();
            var road = new Vector3(RichCity.East - 1.8f, Apartman.StreetY, 20);
            yield return Ride(d, road, 180);
            police.Place((RichCity.East + 4.2f, -66, 180));
            police.Hold = true;
            CityRides.Current.Auto.Enqueue(new Vector2(RichCity.East - 1.8f, -120));
            for (float until = Time.time + 12; police.Now == CityPolice.Mode.Post && Time.time < until;) yield return null;
            Check(police.Now == CityPolice.Mode.Chase && police.Kind == StopKind.Speed, $"radar yakaladı: {police.Seen:F0} km/sa, sınır {police.Limit}");
            yield return new WaitForSeconds(1.6f);
            CityRides.Current.Turn(150, 9);
            yield return new WaitForSeconds(.2f);
            yield return Shot("p0_kovalamaca");
            CityRides.Current.Auto.Clear();
            CityRides.Current.Hold = true;
            for (float until = Time.time + 9; police.Now == CityPolice.Mode.Chase && Time.time < until;) yield return null;
            Check(police.Now == CityPolice.Mode.Stop, "kenara çekince kâğıt geldi");
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("p1_ceza");
            CityRides.Current.Hold = false;
            ui.CloseCareerPage();
            police.Over();
            CityRides.Current.Turn(150, 9);
            yield return new WaitForSeconds(.3f);
            yield return Shot("p2_durdu");
            CityRides.Current.Dismount();

            // Gece çevirmesi: alkollü sürücü.
            s.Data.minute = 22 * 60;
            Fed();
            s.Data.needs.drunk = 45;
            yield return Ride(d, new Vector3(RichCity.East - 1.8f, Apartman.StreetY, -36), 180);
            police.Place((RichCity.East + 4.2f, -66, 180));
            police.Ready();
            CityRides.Current.Auto.Enqueue(new Vector2(RichCity.East - 1.8f, -120));
            for (float until = Time.time + 12; police.Now == CityPolice.Mode.Post && Time.time < until;) yield return null;
            Check(police.Now == CityPolice.Mode.Chase && police.Kind == StopKind.Drunk, "gece çevirmesi durdurdu");
            CityRides.Current.Auto.Clear();
            CityRides.Current.Hold = true;
            for (float until = Time.time + 9; police.Now == CityPolice.Mode.Chase && Time.time < until;) yield return null;
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("p3_alkol");
            CityRides.Current.Hold = false;
            ui.CloseCareerPage();
            police.Over();
            CityRides.Current.Dismount();
            // Kaçış: arayı açan kurtulur, ceza plakaya yazılır.
            int ticket = s.Police.ticket;
            yield return Ride(d, new Vector3(RichCity.East - 1.8f, Apartman.StreetY, -80), 180);
            police.Place((RichCity.East + 4.2f, 40, 180));
            police.Begin(StopKind.Speed);
            yield return new WaitForSeconds(.4f);
            Check(police.Now != CityPolice.Mode.Chase && s.Police.ticket > ticket, $"arayı açan kurtuldu, plakaya {s.Police.ticket - ticket}");
            CityRides.Current.Dismount();
            police.Hold = false;

            // Hava: yağmur ve sis, gündüz ve gece.
            foreach (var (name, hour, rain, fog) in new[] { ("yagmur", 13f, 1f, 0f), ("yagmur_gece", 21.5f, 1f, 0f), ("sis", 8.5f, 0f, 1f) })
            {
                s.Data.minute = hour * 60;
                Fed();
                CityWeather.Force = (rain, fog);
                foreach (var (spot, at, look) in new[]
                {
                    ("fener_yolu", new Vector3(RichCity.East + 1, Apartman.StreetY + 1.75f, -50), new Vector3(RichCity.East - 1, Apartman.StreetY + 1.6f, -100)),
                    ("benzinlik", CityStation.There(8, 1.75f, 6), CityStation.There(-1, 2.2f, -8)), ("sundurma", CityStation.There(1.5f, 1.75f, -8.6f), CityStation.There(-4, 1.4f, 8)),
                    ("sokak", new Vector3(RichCity.Home + 1.2f, Apartman.StreetY + 1.75f, -30), new Vector3(RichCity.Home, Apartman.StreetY + 1.8f, 20))
                })
                {
                    yield return Stand(at, look, 1.1f);
                    var m = new Meter();
                    for (float until = Time.unscaledTime + .6f; Time.unscaledTime < until;) { yield return null; m.Tick(); }
                    Debug.Log($"OKEY hava hız {name} {spot}: {m}");
                    yield return Shot($"w_{name}_{spot}");
                }
            }
            CityWeather.Force = null;
        }
    }
}
