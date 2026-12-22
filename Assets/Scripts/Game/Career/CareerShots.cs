using System.Collections;
using System.IO;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Geliştirici testi: -okeyCareerShots <klasör> kariyeri (kayda dokunmadan) baştan sona gezer, görüntü alır,
    // altı oyunun her birinde bir maçı bitirtip cepteki parayı denetler ve çıkar.
    // -okeyCareerPart gez | masa:0,1.. | oyun:7,6.. | gece  yalnızca o bölümü çalıştırır (bölümler aynı anda koşabilir).
    internal static class CareerShots
    {
        static string folder;
        static int errors;
        static string part = "";
        static int[] picks;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-okeyCareerShots");
            if (i < 0 || i + 1 >= args.Length) return;
            folder = args[i + 1];
            int p = System.Array.IndexOf(args, "-okeyCareerPart");
            if (p >= 0 && p + 1 < args.Length)
            {
                var bits = args[p + 1].Split(':');
                part = bits[0];
                if (bits.Length > 1) picks = System.Array.ConvertAll(bits[1].Split(','), int.Parse);
            }
            var runner = new GameObject("Kariyer çekimleri");
            Object.DontDestroyOnLoad(runner);
            runner.AddComponent<HouseShotRunner>().StartCoroutine(Capture());
        }

        static void Check(bool ok, string what)
        {
            if (!ok) errors++;
            Debug.Log($"OKEY kariyer {(ok ? "tamam" : "HATA")}: {what}");
        }

        static IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return null;
            yield return null;
        }

        static bool Runs(string name) => part.Length == 0 || part == name;

        static CareerRunner Runner => HouseMode.Root.GetComponent<CareerRunner>();

        static IEnumerator Capture()
        {
            Directory.CreateDirectory(folder);
            CareerMode.Volatile = true;
            Interface.IgnoreFocus = true;
            yield return new WaitForSecondsRealtime(12);
            while (Bootstrap.Current?.UI == null) yield return null;
            var app = Bootstrap.Current;
            var ui = app.UI;
            yield return Shot("00_menu");
            ui.CareerPage();
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("01_sayfa");
            ui.EnterCareer(true);
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shot("02_baslangic");
            ui.CloseCareerPage();
            yield return new WaitForSecondsRealtime(.5f);
            if (Runs("gez")) yield return Tour();
            if (Runs("masa")) yield return Tables();
            if (Runs("oyun")) yield return Games();
            if (Runs("gece")) yield return Nights();
            ui.LeaveHouse();
            yield return new WaitForSecondsRealtime(1.5f);
            Check(!CareerMode.Active && !HouseMode.Active, "ana menüye dönüldü");
            yield return Shot("60_menu");
            Debug.Log($"OKEY kariyer denemesi bitti hata={errors}");
            yield return new WaitForSecondsRealtime(1);
            Application.Quit();
        }

        static IEnumerator Tour()
        {
            var ui = Bootstrap.Current.UI;
            yield return Shot("03_ev_sabah");
            ui.ToggleCareerBook();
            yield return new WaitForSecondsRealtime(.3f);
            yield return Shot("04_defter");
            ui.ToggleCareerBook();

            var data = CareerMode.State.Data;
            var walker = HouseMode.Walker;
            var eye = HouseMode.Eye.transform;
            foreach (float hour in new[] { 8f, 12f, 17.5f, 22f })
                foreach (var (name, pos, euler) in new (string, Vector3, Vector3)[]
                {
                    ("sokak", new(-7.3f, 1.75f, 3.2f), new(4, 186, 0)),
                    ("kiraathane", new(-9.2f, 1.75f, -55.5f), new(0, 258, 0)),
                    ("ic", new(-17.9f, 1.85f, -56.9f), new(15, 226, 0)),
                    ("salon", new(.84f, 1.6f, -3.94f), new(14, 286, 0)),
                })
                {
                    data.minute = hour * 60;
                    walker.TeleportView(pos, euler);
                    walker.enabled = false;
                    yield return null;
                    Runner.Sky.Snap(data.minute);
                    yield return Shot($"10_{hour:00}_{name}");
                    walker.enabled = true;
                }

            // Masaya bakış, oturma kâğıdı.
            data.minute = 14 * 60;
            data.money = 6000;
            walker.TeleportView(new(-20.6f, 1.74f, -61.9f), new(32, 330, 0));
            yield return new WaitForSecondsRealtime(.5f);
            yield return Shot("20_kiraathane_yuruyus");
            ui.CareerSitPanel(0);
            yield return new WaitForSecondsRealtime(.3f);
            yield return Shot("21_oturma");
            ui.CloseCareerPage();
        }

        static IEnumerator Tables()
        {
            var app = Bootstrap.Current;
            var data = CareerMode.State.Data;
            var walker = HouseMode.Walker;
            // Her masada otur, bak, kalk: bahis masada kalmalı, sahne eski yerine dönmeli.
            foreach (int t in picks ?? new[] { 0, 1, 2, 3, 4, 5, 6, 7 })
            {
                data.minute = 14 * 60;
                data.money = 6000;
                var before = walker.transform.position;
                Runner.Sit(t, 500);
                yield return Seated();
                Check(CareerMode.AtTable && app.board != null, $"masa {t} açıldı");
                yield return new WaitForSecondsRealtime(3);
                yield return Shot($"30_masa{t}_oyuncu");
                foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                app.board.ShotPose = (new Vector3(-1.5f, 2.35f, -3.0f), Quaternion.Euler(26, 27, 0));
                yield return new WaitForSecondsRealtime(.4f);
                yield return Shot($"30_masa{t}_arkadan");
                app.board.ShotPose = (new Vector3(1.7f, 2.2f, 2.3f), Quaternion.Euler(28, 217, 0));
                yield return new WaitForSecondsRealtime(.4f);
                yield return Shot($"30_masa{t}_karsidan");
                foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = true;
                app.board.ShotPose = null;
                app.Leave();
                yield return Seated();
                Check(!CareerMode.AtTable && data.money == 5500 && data.pendingStake == 0, $"masa {t} bırakıldı, para={data.money}");
                Check((walker.transform.position - before).magnitude < .1f && walker.enabled, $"masa {t} sonrası ayakta");
            }
            yield return Shot("31_kalktiktan_sonra");
        }

        static IEnumerator Games()
        {
            var app = Bootstrap.Current;
            var data = CareerMode.State.Data;
            // Altı oyunda birer maçı sonuna kadar oynat (hızlandırılmış) ve parayı denetle.
            Match.AutoplayHumans = true;
            foreach (int t in picks ?? new[] { 7, 6, 4, 2, 3, 0 })
            {
                int game = Kiraathane.Tables[t].game;
                data.minute = 9 * 60;
                data.money = 20000;
                Runner.Sit(t, 2000);
                yield return Seated();
                yield return Finish(app);
                bool done = !CareerMode.State.Seated;
                Check(done, $"{RoomRules.GameNames[game]} maçı bitti");
                int net = (int)(data.money - 20000);
                Check(done && (net == 6000 || net == 4000 || net == 2000 || net == 0 || net == -2000 || net == -4000 || net is 1000 or 666 or 667 or 668),
                    $"{RoomRules.GameNames[game]} net={net} saat={CareerMode.State.Clock}");
                yield return new WaitForSecondsRealtime(3.5f);
                yield return Shot($"40_sonuc_{game}");
                if (t == 7)
                {
                    // Kazanma yolunu da gör: galibiyet gelene kadar aynı masada devam et.
                    bool won = net > 0;
                    for (int again = 0; again < 25 && (!won || again == 0); again++)
                    {
                        data.minute = 9 * 60;
                        data.money = 20000;
                        app.NewMatch();
                        Check(CareerMode.State.Seated && data.money == 18000, "yeni maç bahsi cepten çıktı");
                        yield return new WaitForSecondsRealtime(.5f);
                        yield return Finish(app);
                        won |= data.money > 20000;
                        Check(!CareerMode.State.Seated && data.money is 18000 or 26000 or 22000, $"tekrar maçı bitti, para={data.money}");
                    }
                    Check(won, "galibiyet cebe işlendi");
                    yield return new WaitForSecondsRealtime(3.5f);
                    yield return Shot("41_tekrar_sonuc");
                }
                app.Leave();
                yield return Seated();
            }
            Match.AutoplayHumans = false;
        }

        static IEnumerator Nights()
        {
            var ui = Bootstrap.Current.UI;
            var data = CareerMode.State.Data;
            var walker = HouseMode.Walker;
            // Yatak, sabah, ödeme günü, kaybetme ve kazanma.
            data.minute = 23 * 60;
            data.money = 4200;
            walker.TeleportView(new(-2.4f, 1.63f, 2.4f), new(20, 330, 0));
            yield return new WaitForSecondsRealtime(.3f);
            HouseMode.Layout.Beds[0].Target.GetComponent<HouseInteractable>().Use();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("50_yatak");
            yield return Morning("51_sabah");
            Check(data.day == 1 && data.money == 5200, $"ilk sabah para={data.money}");
            data.day = 6;
            data.money = 30000;
            yield return Morning("52_odeme");
            Check(data.day == 7 && data.money == 6000 && data.paidWeeks == 1, $"ödeme sabahı para={data.money}");
            data.day = 27;
            data.paidWeeks = 3;
            data.money = 40000;
            yield return Morning("53_kazandi", false);
            Check(CareerMode.State.Phase == CareerPhase.Won, "dört ödeme kazandırdı");
            data.phase = 0;
            data.paidWeeks = 1;
            data.owed = CareerState.WeeklyDebt;
            data.day = 13;
            data.money = 9000;
            ui.CloseCareerPage();
            yield return Morning("54_kaybetti", false);
            Check(CareerMode.State.Phase == CareerPhase.Lost, "ödeyemeyen kaybetti");
        }

        static IEnumerator Seated()
        {
            float until = Time.realtimeSinceStartup + 30;
            yield return null;
            while (Runner.Busy && Time.realtimeSinceStartup < until) yield return null;
        }

        static IEnumerator Finish(Bootstrap app)
        {
            Time.timeScale = 8;
            float until = Time.realtimeSinceStartup + 240;
            while (CareerMode.State.Seated && Time.realtimeSinceStartup < until)
            {
                var v = app.View;
                if (v != null && v.playing && app.link)
                {
                    if (!v.IsParlor && !v.IsPisti && v.phase == Phase.HandEnd)
                    {
                        if (!v.chairs[v.me].confirmed) app.link.Send(Intent.ConfirmEnd);
                        yield return new WaitForSecondsRealtime(.3f);
                    }
                    else if (!v.IsParlor) app.SmokeMove();
                }
                yield return null;
            }
            Time.timeScale = 1;
        }

        static IEnumerator Morning(string shot, bool close = true)
        {
            Runner.Night(true);
            yield return new WaitForSecondsRealtime(2.4f);
            yield return Shot(shot);
            if (!close) { yield return Seated(); yield break; }
            HouseHud.Toggle(); // Esc: sabah kartını kapatır
            yield return Seated();
            yield return new WaitForSecondsRealtime(.7f);
        }
    }
}
