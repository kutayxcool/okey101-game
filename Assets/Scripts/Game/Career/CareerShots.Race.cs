using System.Collections;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Yarış ve radyo denemesi (-okeyCareerPart sehir:15): defter, çizgi, geri sayım, iki halkada yarış, sonuç, bırakma, istasyonlar.
    internal static partial class CareerShots
    {
        static IEnumerator Racing()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            var race = CityRace.Current;
            var rides = CityRides.Current;
            Check(race, "yarış yeri kuruldu");
            s.Data.money = 60000;
            s.Data.minute = 14 * 60;
            Fed();
            float home = RichCity.Home;
            Vector3 G(float x, float y, float z) => new(home + x, Apartman.StreetY + y, -76 + z);
            foreach (var (name, at, look) in new[] { ("tak", G(1.2f, 1.75f, 10), G(0, 2.6f, 0)), ("tak_arka", G(-4.6f, 1.75f, -9), G(1, 2.8f, 0)), ("bayrakci", G(2.8f, 1.75f, -1.0f), G(4.6f, 1.35f, -.6f)) })
            {
                yield return Stand(at, look, .6f);
                yield return Shot("a_" + name);
            }
            var act = HouseInteraction.Instance.Aimed();
            Check(act && act.name == "Bayrakçı Sami", "Bayrakçı Sami'ye bakılıyor: " + (act ? act.name : "yok"));
            ui.RacePage();
            yield return new WaitForSecondsRealtime(.5f);
            yield return Shot("b_defter_yaya");
            ui.CloseCareerPage();

            Check(s.BuyRide(2, home - 1.4f, -70, 180, out string bought), "araç alındı " + bought);
            var d = s.RideOf(2);
            rides.Refresh();
            foreach (var (track, who) in new[] { (0, 0), (1, 1) })
            {
                s.Data.minute = track == 0 ? 15 * 60 : 21 * 60;
                Fed();
                rides.Mount(d);
                yield return new WaitForSeconds(.5f);
                rides.Put(new Vector3(home - 1.4f, rides.At.y, -70), 180);
                yield return new WaitForSeconds(.4f);
                Check(race.Serve(d) != null, "çizgide R ile yarış açılıyor");
                ui.RacePage();
                yield return new WaitForSecondsRealtime(.4f);
                yield return Shot($"c{track}_defter");
                ui.CloseCareerPage();
                long money = s.Money;
                string no = race.Go(who, 2, track);
                Check(no == null, $"yarış başladı ({no})");
                if (no != null) yield break;
                Check(s.Money == money - 2 * CareerState.Racers[who].Stake, "bahis kesildi");
                yield return new WaitForSeconds(1.4f);
                yield return Shot($"c{track}_cizgi");
                for (float until = Time.time + 6; race.Beat != 2 && Time.time < until;) yield return null;
                yield return Shot($"c{track}_sayim");
                float x0 = home, x1 = track == 0 ? RichCity.West : RichCity.East, z0 = track == 0 ? RichCity.North : RichCity.Coast;
                var c = new[] { new Vector2(x0, RichCity.South), new Vector2(x1, RichCity.South), new Vector2(x1, z0), new Vector2(x0, z0) };
                rides.Auto.Clear();
                for (int i = 0; i < 4; i++)
                {
                    Vector2 into = (c[i] - c[(i + 3) % 4]).normalized, away = (c[(i + 1) % 4] - c[i]).normalized;
                    Vector2 Left(Vector2 dir) => new Vector2(-dir.y, dir.x) * (track == 0 ? .6f : .3f);
                    rides.Auto.Enqueue(c[i] - into * 6 + Left(into));
                    rides.Auto.Enqueue(c[i] + away * 6 + Left(away));
                }
                rides.Auto.Enqueue(new Vector2(home + 1, -112));
                var m = new Meter();
                int shot = 0;
                float top = 0;
                bool astray = false;
                Time.timeScale = 2;      // tur iki kat hızlı izlenir
                for (float until = Time.time + 130; race.Now is CityRace.Step.Count or CityRace.Step.Run && Time.time < until;)
                {
                    yield return null;
                    m.Tick();
                    top = Mathf.Max(top, rides.Kmh);
                    astray |= race.Astray;
                    if (race.Now != CityRace.Step.Run) continue;
                    float part = race.Mine / race.Length;
                    if (shot == 0 && race.Clock > .3f || shot == 1 && race.Clock > 3 || shot == 2 && part > .16f || shot == 3 && part > .28f || shot == 4 && part > .55f || shot == 5 && part > .9f)
                        yield return Shot($"c{track}_yaris_{shot++}");
                }
                Time.timeScale = 1;
                Debug.Log($"OKEY yarış hız: {m}, en çok {top:F0} km/sa, sonuç {race.Result}");
                yield return new WaitForSeconds(.6f);
                yield return Shot($"c{track}_sonuc");
                Check(race.Now == CityRace.Step.Done, "yarış bitti");
                Check(!astray, "pistten çıkıldı sayılmadı");
                Check(race.Result.won == (s.Race.wins[who] == 1), $"sonuç deftere yazıldı, kazandı={race.Result.won}");
                if (race.Result.won) Check(s.Money == money + 2 * CareerState.Racers[who].Stake, $"kazanç geldi {s.Money - money}");
                else s.Race.wins[who] = 1;   // sıradaki rakip açılsın
                rides.Auto.Clear();
                for (float until = Time.time + 6; Mathf.Abs(rides.Speed) > .5f && Time.time < until;) yield return null;
                rides.Dismount();
                for (float until = Time.time + 45; race.Now != CityRace.Step.Idle && Time.time < until;) yield return null;
                Check(race.Now == CityRace.Step.Idle, "rakip uzaklaşıp kalktı");
                Check(CityTraffic.Current.Open, "yol trafiğe açıldı");
            }
            // Araçtan inen bahsi bırakmış sayılır.
            (d.x, d.z, d.yaw) = (home - 1.4f, -70, 180);
            rides.Refresh();
            rides.Mount(d);
            yield return new WaitForSeconds(.4f);
            long had = s.Money;
            Check(race.Go(0, 1, 0) == null, "ikinci yarış açıldı");
            yield return new WaitForSeconds(5);
            rides.Dismount();
            yield return null;
            yield return null;
            Check(race.Now == CityRace.Step.Done && !race.Result.won && s.Money == had - CareerState.Racers[0].Stake, "inince bahis yandı");
            yield return Radio1(d, rides);
        }

        static IEnumerator Radio1(RideData d, CityRides rides)
        {
            var radio = CityRadio.Current;
            rides.Mount(d);
            PlayerPrefs.SetInt("rideRadio", 0);
            for (int i = 1; i <= CityRadio.Stations.Length; i++)
            {
                radio.Turn(1);
                yield return new WaitForSecondsRealtime(1.3f);
                Check(CityRadio.Station == i && radio.Playing, $"istasyon {i}: {CityRadio.Stations[i - 1].name}, parça {radio.Song}");
                if (i == 2) yield return Shot("r_radyo");
            }
            radio.Turn(1);
            yield return new WaitForSecondsRealtime(1.6f);
            Debug.Log($"OKEY radyo klasör: istasyon {CityRadio.Station}, parça {radio.Song}, çalıyor {radio.Playing}");
            yield return Shot("r_klasor");
            Check(CityRadio.Station == (Radio.Songs().Count > 0 ? CityRadio.Stations.Length + 1 : 0), "kendi klasörü denendi");
            rides.Dismount();
            yield return new WaitForSecondsRealtime(1.2f);
            Check(!radio.Playing, "inince radyo sustu");
        }
    }
}
