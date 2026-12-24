using System.Collections;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Mahalledeki bilardo salonu: cephe, kapı, içerisi, dört oyun yeri ve maç sonunda para.
    internal static partial class CareerShots
    {
        static Vector3 S(float x, float y, float z) => SportHall.Center + Quaternion.Euler(0, 90, 0) * new Vector3(x, y, z);

        static IEnumerator Salon()
        {
            var app = Bootstrap.Current;
            var ui = app.UI;
            var data = CareerMode.State.Data;
            var walker = HouseMode.Walker;
            foreach (float hour in new[] { 12f, 21.5f })
            {
                data.minute = hour * 60;
                foreach (var (n, from, to) in new (string, Vector3, Vector3)[]
                {
                    ("cephe", S(-3.4f, 1.62f, 14.5f), S(.4f, 2.6f, 5.6f)), ("sokak", S(9.5f, 1.62f, 9.5f), S(-3, 2.4f, 6)), ("sokak_kuzey", S(-13, 1.62f, 10), S(4, 2.6f, 6)),
                    ("kapi", S(3.2f, 1.62f, 8.6f), S(3.2f, 1.6f, 5.4f)), ("giris", S(3.3f, 1.62f, 4.6f), S(-2.4f, 1.1f, -2.6f)), ("masalar", S(4.6f, 1.75f, -.6f), S(-3, .9f, 1.2f)),
                    ("bar", S(-.6f, 1.62f, .8f), S(3.4f, 1.3f, -4.6f)), ("kose", S(1.4f, 1.62f, -.4f), S(-3.4f, 1.1f, -5)), ("dart", S(.2f, 1.62f, 3.4f), S(5, 1.6f, 1.6f)),
                }) yield return View($"s{hour:0}_{n}", from, to);
            }
            Look(S(3.3f, 1.62f, 4.6f), S(-2.4f, 1.1f, -2.6f));
            yield return FrameTime("salon");

            // Kapı: kapalıyken durur, açılınca geçilir.
            data.minute = 14 * 60;
            Look(S(3.25f, 1.62f, 7.2f), S(3.55f, 1.3f, 5.5f));
            yield return null;
            yield return null;
            var door = HouseInteraction.Instance.Aimed();
            Check(door && door.CurrentPrompt.EndsWith("aç"), "salon kapısı görülüyor: " + (door ? door.CurrentPrompt : "yok"));
            float Depth() => (Quaternion.Euler(0, -90, 0) * (walker.transform.localPosition - SportHall.Center)).z;
            yield return WalkAt(S(3.25f, 0, 4.2f), 2);
            Check(Depth() > 5.3f, $"kapalı kapıda duruldu, derinlik={Depth():F2}");
            if (door) door.Use();
            yield return new WaitForSeconds(1);
            yield return WalkAt(S(3.25f, 0, 3.6f), 6);
            Check(Depth() < 4.2f, $"açık kapıdan girildi, derinlik={Depth():F2}");
            yield return WalkAt(S(1.2f, 0, .6f), 6);
            yield return Shot("s_iceride");

            // Dört oyun yeri: bakınca sorar, bahis sayfası açılır, oturulur, kalkılır.
            int first = -1, count = 0;
            for (int i = Runner.Tables.Count - 1; i >= 0; i--) if (Runner.Tables[i].Venue == CareerVenue.Salon) { first = i; count++; }
            Check(count == 4, $"salonda {count} oyun yeri var, ilki {first}");
            for (int i = 0; i < 4 && first >= 0; i++)
            {
                if (picks != null && System.Array.IndexOf(picks, i) < 0) continue;
                data.minute = 14 * 60;
                data.money = 6000;
                var (_, _, at, _) = SportHall.Spots[i];
                Look(i < 2 ? S(at.x + .3f, 1.62f, at.y - 1.35f) : S(at.x + .1f, 1.62f, at.y), i < 2 ? S(at.x, .8f, at.y) : S(5.1f, 1.73f, at.y));
                yield return null;
                yield return null;
                var spot = HouseInteraction.Instance.Aimed();
                Check(spot, $"yer {i} görülüyor: " + (spot ? spot.CurrentPrompt : "yok"));
                if (spot) spot.Use();
                yield return new WaitForSecondsRealtime(.4f);
                yield return Shot($"s_bahis{i}");
                ui.CloseCareerPage();
                var before = walker.transform.position;
                Runner.Sit(first + i, 500);
                yield return Seated();
                Check(CareerMode.AtTable && app.board?.Sport != null, $"yer {i} açıldı");
                yield return new WaitForSecondsRealtime(3);
                yield return Shot($"s_oyun{i}");
                app.Leave();
                yield return Seated();
                Check(!CareerMode.AtTable && data.money == 5500 && data.pendingStake == 0, $"yer {i} bırakıldı, para={data.money}");
                Check((walker.transform.position - before).magnitude < .1f && walker.enabled, $"yer {i} sonrası ayakta");
            }

            // Birer maç sonuna kadar: para ve saat.
            Match.AutoplayHumans = true;
            foreach (int i in new[] { 0, 2 })
            {
                data.minute = 11 * 60;
                data.money = 20000;
                Runner.Sit(first + i, 2000);
                yield return Seated();
                yield return Finish(app);
                int net = (int)(data.money - 20000);
                Check(!CareerMode.State.Seated && net is 2000 or -2000, $"{RoomRules.GameNames[SportHall.Spots[i].game]} maçı bitti, net={net}, saat={CareerMode.State.Clock}");
                yield return new WaitForSecondsRealtime(3);
                yield return Shot($"s_sonuc{i}");
                app.Leave();
                yield return Seated();
            }
            Match.AutoplayHumans = false;
            yield return Shot("s_son");
            Runner.Phone.Open();
            yield return new WaitForSecondsRealtime(.6f);
            Runner.Phone.CityApp(1);
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("s_harita");
            Runner.Phone.Close();
            yield return new WaitForSecondsRealtime(.5f);
        }
    }
}
