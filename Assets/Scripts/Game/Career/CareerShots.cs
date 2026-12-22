using System.Collections;
using System.IO;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Geliştirici testi: -okeyCareerShots <klasör> kariyeri (kayda dokunmadan) baştan sona gezer, görüntü alır,
    // altı oyunun her birinde bir maçı bitirtip cepteki parayı denetler ve çıkar.
    // -okeyCareerPart gez | merdiven | kapi | kalabalik | cemal | masa:0,1.. | oyun:7,6.. | gece  yalnızca o bölümü çalıştırır (bölümler aynı anda koşabilir).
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
            if (Runs("merdiven")) yield return Stairs();
            if (Runs("kapi")) yield return ParlorDoor();
            if (Runs("kalabalik")) yield return Crowd();
            if (Runs("cemal")) yield return TeaRound();
            if (Runs("masa")) yield return Tables();
            if (Runs("oyun")) yield return Games();
            if (Runs("gece")) yield return Nights();
            if (Runs("un")) yield return Fame();
            ui.LeaveHouse();
            yield return new WaitForSecondsRealtime(1.5f);
            Check(!CareerMode.Active && !HouseMode.Active, "ana menüye dönüldü");
            yield return Shot("60_menu");
            if (part == "un")
            {
                ui.CareerPage();
                yield return new WaitForSecondsRealtime(1);
                yield return Shot("61_zor_oynayis");
            }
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
                    ("sokak", StreetBuilder.Offset + new Vector3(-7.3f, 1.75f, 3.2f), new(4, 186, 0)),
                    ("kiraathane", StreetBuilder.Offset + new Vector3(-9.2f, 1.75f, -55.5f), new(0, 258, 0)),
                    ("ic", StreetBuilder.Offset + new Vector3(-17.9f, 1.85f, -56.9f), new(15, 226, 0)),
                    ("salon", new(.84f, 1.6f, -3.94f), new(14, 286, 0)),
                    ("merdiven", new(-8.05f, 1.65f, 1.5f), new(20, 128, 0)),
                    ("manzara", new(-3.35f, 1.62f, -3.75f), new(13, 196, 0)),
                    ("apartman", new(-16.2f, Apartman.StreetY + 1.75f, -5.4f), new(-19, 62, 0)),
                })
                {
                    data.minute = hour * 60;
                    walker.TeleportView(pos, euler);
                    walker.enabled = false;
                    yield return null;
                    Runner.Sky.Snap(data.minute);
                    yield return Shot($"10_{hour:00}_{name}");
                    if (hour is 12f or 22f)
                    {
                        // Kare süresi: eşitleme ve sınır kapalıyken 40 kare.
                        int sync = QualitySettings.vSyncCount, cap = Application.targetFrameRate;
                        QualitySettings.vSyncCount = 0;
                        Application.targetFrameRate = -1;
                        for (int i = 0; i < 10; i++) yield return null;
                        float from = Time.realtimeSinceStartup;
                        for (int i = 0; i < 40; i++) yield return null;
                        Debug.Log($"OKEY kariyer kare {hour:00}:00 {name} {(Time.realtimeSinceStartup - from) * 25:F1} ms");
                        QualitySettings.vSyncCount = sync;
                        Application.targetFrameRate = cap;
                    }
                    walker.enabled = true;
                }

            // Masaya bakış, oturma kâğıdı.
            data.minute = 14 * 60;
            data.money = 6000;
            walker.TeleportView(StreetBuilder.Offset + new Vector3(-20.6f, 1.74f, -61.9f), new(32, 330, 0));
            yield return new WaitForSecondsRealtime(.5f);
            yield return Shot("20_kiraathane_yuruyus");
            ui.CareerSitPanel(0);
            yield return new WaitForSecondsRealtime(.3f);
            yield return Shot("21_oturma");
            ui.CloseCareerPage();
        }

        // Daireden sokağa gerçekten yürüyerek iner, sonra koşarak geri çıkar.
        static IEnumerator Stairs()
        {
            var walker = HouseMode.Walker;
            var doors = HouseMode.Layout.RoomDoors;
            var flat = doors.Find(t => t.parent.name == "Dış kapı");
            var street = doors.Find(t => t.parent.name == "Apartman kapısı");
            const float W = -7.81f, E = -6.63f, Low = -2.55f, Hi = .95f;
            float slowest = 0;
            IEnumerator Go(string what, float x, float z, float y, bool run)
            {
                float start = Time.time;
                walker.Drive = new Vector2(x, z);
                walker.DriveFast = run;
                while (walker.Drive != null && Time.time < start + 7) yield return null;
                float took = Time.time - start;
                slowest = Mathf.Max(slowest, took);
                bool there = walker.Drive == null;
                walker.Drive = null;
                yield return new WaitForSeconds(.15f);
                float at = walker.transform.position.y;
                if (!there || Mathf.Abs(at - y) > .09f) Check(false, $"{what}: varış={there} y={at:F2} beklenen={y:F2}");
            }
            IEnumerator Open(Transform door, string name)
            {
                var hinge = door.GetComponent<HouseInteractable>();
                Check(hinge.CurrentPrompt.EndsWith("aç"), $"{name} kapalı başlıyor ({hinge.CurrentPrompt})");
                hinge.Use();
                yield return new WaitForSeconds(.9f);
                Check(hinge.CurrentPrompt.EndsWith("kapat"), $"{name} açıldı");
            }
            walker.TeleportView(new(-4.6f, 1.63f, .9f), new(8, 270, 0));
            yield return Open(flat, "daire kapısı");
            yield return Shot("70_kapidan");
            yield return Go("sahanlık", W, Hi, 0, false);
            for (int k = Apartman.Below; k > 0; k--)
            {
                float top = Apartman.Level(k), mid = top - Apartman.Pitch / 2;
                yield return Go($"{k}. kat batı kolu", W, Low, mid, false);
                if (k == 2) yield return Shot("71_ara_sahanlik");
                yield return Go($"{k}. kat dönüş", E, Low, mid, false);
                yield return Go($"{k}. kat doğu kolu", E, Hi, Apartman.Level(k - 1), false);
                if (k == 3) yield return Shot("72_ikinci_kat");
                if (k > 1) yield return Go("sahanlık", W, Hi, Apartman.Level(k - 1), false);
            }
            yield return Shot("73_zemin");
            walker.TeleportView(new(-7.1f, Apartman.Ground + 1.63f, .9f), new(4, 270, 0));
            yield return Open(street, "apartman kapısı");
            yield return Shot("74_sokak_kapisi");
            float pavement = Apartman.StreetY + .12f;
            yield return Go("kaldırım", -9.4f, .9f, pavement, false);
            Check(Mathf.Abs(walker.transform.position.y - pavement) < .1f, $"sokağa inildi, y={walker.transform.position.y:F2}");
            yield return Shot("75_kaldirim");
            yield return Go("eşik", -7.9f, .9f, Apartman.Ground, true);
            for (int k = 0; k < Apartman.Below; k++)
            {
                float mid = Apartman.Level(k) + Apartman.Pitch / 2;
                yield return Go($"{k}. kat doğu başı", E, Hi, Apartman.Level(k), true);
                yield return Go($"{k}. kat doğu çıkış", E, Low, mid, true);
                yield return Go($"{k}. kat dönüş çıkış", W, Low, mid, true);
                yield return Go($"{k}. kat batı çıkış", W, Hi, Apartman.Level(k + 1), true);
            }
            yield return Go("daireye giriş", -4.6f, .9f, 0, true);
            Check(Mathf.Abs(walker.transform.position.y) < .05f && walker.transform.position.x > -5, "koşarak daireye dönüldü");
            Debug.Log($"OKEY kariyer en uzun adım {slowest:F1} sn");
        }

        // Kıraathanenin yerelindeki nokta, ev uzayında.
        static Vector3 In(float x, float y, float z) => Kiraathane.Center + Quaternion.Euler(0, Kiraathane.Yaw, 0) * new Vector3(x, y, z);

        static void Look(Vector3 from, Vector3 to) =>
            HouseMode.Walker.TeleportView(from, Quaternion.LookRotation(to - from).eulerAngles);

        static IEnumerator View(string name, Vector3 from, Vector3 to)
        {
            Look(from, to);
            HouseMode.Walker.enabled = false;
            yield return null;
            Runner.Sky.Snap(CareerMode.State.Data.minute);
            yield return Shot(name);
            HouseMode.Walker.enabled = true;
        }

        static IEnumerator WalkTo(float x, float z, float limit = 4)
        {
            var walker = HouseMode.Walker;
            var goal = In(x, 0, z);
            float start = Time.time;
            walker.Drive = new Vector2(goal.x, goal.z);
            while (walker.Drive != null && Time.time < start + limit) yield return null;
            walker.Drive = null;
            yield return new WaitForSeconds(.1f);
        }

        // Kıraathane kapısı: iki kanat birlikte ve oyuncudan uzağa açılır, kapalıyken geçilmez, açıkken geçilir.
        static IEnumerator ParlorDoor()
        {
            var walker = HouseMode.Walker;
            var frame = HouseMode.Layout.SwingDoors[0];
            var door = frame.GetComponent<HouseInteractable>();
            float Yaw(string leaf) => Mathf.DeltaAngle(0, frame.Find(leaf).localEulerAngles.y);
            float Depth() => (Quaternion.Euler(0, -Kiraathane.Yaw, 0) * (walker.transform.position - Kiraathane.Center)).z;
            bool Aimed()
            {
                var eye = HouseMode.Eye.transform;
                bool any = Physics.Raycast(eye.position, eye.forward, out var hit, 2.3f, ~0, QueryTriggerInteraction.Ignore);
                if (any && hit.collider.GetComponentInParent<HouseInteractable>() == door) return true;
                Debug.Log($"OKEY kariyer bakış: {(any ? hit.collider.transform.parent.name + "/" + hit.collider.name : "boş")} göz={eye.position} yön={eye.forward}");
                return false;
            }
            CareerMode.State.Data.minute = 14 * 60;
            yield return View("80_kapi_kapali", In(4.9f, 1.63f, 6.9f), In(3.9f, 1.2f, 4.8f));
            Look(In(4, 1.63f, 6.2f), In(4.3f, 1.3f, 4.85f));
            yield return null;
            Check(Aimed(), "dışarıdan kapıya bakınca kullanılabiliyor");
            yield return WalkTo(4, 3.2f, 2);
            Check(Depth() > 5.1f, $"kapalı kapı geçirmiyor, derinlik={Depth():F2}");
            door.Use(); // kapıya yapışıkken
            yield return new WaitForSeconds(.9f);
            Check(Mathf.Abs(Yaw("Sol menteşe") + 88) < 1 && Mathf.Abs(Yaw("Sağ menteşe") - 88) < 1,
                $"dışarıdan içeri açıldı: {Yaw("Sol menteşe"):F0}/{Yaw("Sağ menteşe"):F0}");
            yield return View("81_kapi_acik", In(4.9f, 1.63f, 6.9f), In(3.9f, 1.2f, 4.8f));
            Look(In(4, 1.63f, 6.2f), In(4, 1.4f, 3));
            yield return WalkTo(4, 3.2f);
            Check(Depth() < 3.4f, $"açık kapıdan girildi, derinlik={Depth():F2}");
            door.Use();
            yield return new WaitForSeconds(.9f);
            Check(Mathf.Abs(Yaw("Sol menteşe")) < 1 && door.CurrentPrompt.EndsWith("aç"), "içeriden kapandı");
            yield return View("82_kapi_iceriden", In(3.7f, 1.63f, 2.5f), In(4.05f, 1.25f, 4.85f));
            Look(In(4, 1.63f, 3.2f), In(4.3f, 1.3f, 4.85f));
            yield return WalkTo(4, 6.3f, 2);
            Check(Depth() < 4.6f, $"içeriden kapalı kapıda duruldu, derinlik={Depth():F2}");
            Check(Aimed(), "içeriden kapıya bakınca kullanılabiliyor");
            door.Use();
            yield return new WaitForSeconds(.9f);
            Check(Mathf.Abs(Yaw("Sol menteşe") - 88) < 1, $"içeriden dışarı açıldı: {Yaw("Sol menteşe"):F0}");
            yield return View("83_kapi_disari", In(4.4f, 1.63f, 2.3f), In(3.9f, 1.2f, 4.9f));
            Look(In(4, 1.63f, 3.6f), In(4, 1.4f, 6));
            yield return WalkTo(4, 6.3f);
            Check(Depth() > 6.1f, $"dışarı çıkıldı, derinlik={Depth():F2}");
        }

        // Müşteriler ve Cemal Dayı yerlerinde mi, çay içiliyor mu.
        static IEnumerator Crowd()
        {
            var layout = HouseMode.Layout;
            var cemal = layout.TeaMan;
            var guests = Object.FindObjectsByType<Patron>(FindObjectsSortMode.None);
            Check(guests.Length == 5 && cemal, $"müşteri={guests.Length}, Cemal={(bool)cemal}");
            CareerMode.State.Data.minute = 14 * 60;
            HouseMode.Walker.TeleportView(In(4, 1.63f, 3.2f), new(8, 215, 0));
            yield return new WaitForSeconds(2);
            yield return View("90_kapidan", In(4.1f, 1.65f, 4.2f), In(-.6f, .7f, .9f));
            yield return View("91_okey", In(-.2f, 1.6f, 1.3f), In(-2.4f, .85f, 2.85f));
            yield return View("92_okey_yakin", In(-1.2f, 1.45f, 3.3f), In(-2.9f, .95f, 2.8f));
            yield return View("93_tavla", In(3.1f, 1.6f, .75f), In(1.6f, .85f, -.6f));
            yield return View("94_cemal_ocak", In(4.5f, 1.6f, 3.3f), In(6.3f, 1.05f, 2.0f));
            // Yudum anı.
            float until = Time.time + 25;
            Patron sipper = null;
            Look(In(.2f, 1.6f, 1.2f), In(-2.4f, .85f, 2.85f));
            while (!sipper && Time.time < until)
            {
                foreach (var g in guests) if (g.SipAge is > 1.55f and < 2) sipper = g;
                yield return null;
            }
            Check(sipper, "bir müşteri çayını yudumladı");
            if (sipper)
            {
                var face = HouseMode.Root.InverseTransformPoint(sipper.transform.TransformPoint(new(0, 1.2f, -SeatedFigure.HipDepth + .1f)));
                var side = HouseMode.Root.InverseTransformPoint(sipper.transform.TransformPoint(new(-.25f, 1.55f, -SeatedFigure.HipDepth + 1.2f)));
                yield return View("95_yudum", side, face);
            }
        }

        // Cemal'in çay turu.
        static IEnumerator TeaRound()
        {
            var cemal = HouseMode.Layout.TeaMan;
            float until;
            CareerMode.State.Data.minute = 14 * 60;
            // Yol boyunca mobilyaya girmemeli.
            HouseMode.Walker.TeleportView(In(4.6f, 1.63f, -2.3f), new(10, 300, 0));
            Time.timeScale = 3;
            bool shotWalk = false, shotServe = false;
            string bump = null;
            until = Time.realtimeSinceStartup + 75;
            var hits = new Collider[16];
            while ((cemal.Served < 2 || cemal.Doing != TeaMan.Job.Hearth) && Time.realtimeSinceStartup < until)
            {
                int n = Physics.OverlapCapsuleNonAlloc(cemal.transform.position + Vector3.up * .3f, cemal.transform.position + Vector3.up * 1.4f, .2f, hits, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                    if (!hits[i].transform.IsChildOf(cemal.transform) && !hits[i].GetComponentInParent<HouseWalker>())
                        bump ??= $"{hits[i].transform.parent.name}/{hits[i].name} yer={cemal.transform.localPosition}";
                if (cemal.Doing == TeaMan.Job.Going && !shotWalk && cemal.transform.localPosition.x < 4)
                {
                    shotWalk = true;
                    yield return View("96_cemal_yolda", In(.6f, 1.6f, .1f), In(3.4f, .95f, .95f));
                    HouseMode.Walker.TeleportView(In(4.6f, 1.63f, -2.3f), new(10, 300, 0));
                }
                if (cemal.Doing == TeaMan.Job.Serving && !shotServe)
                {
                    shotServe = true;
                    yield return new WaitForSeconds(1);
                    var at = cemal.transform.localPosition;
                    yield return View("97_cemal_servis", In(at.x + 1.5f, 1.6f, at.z + .9f), In(at.x - .25f, .95f, at.z));
                    HouseMode.Walker.TeleportView(In(4.6f, 1.63f, -2.3f), new(10, 300, 0));
                }
                yield return null;
            }
            Time.timeScale = 1;
            Check(cemal.Served >= 2 && cemal.Doing == TeaMan.Job.Hearth, $"iki masaya çay gitti, servis={cemal.Served} iş={cemal.Doing}");
            Check(bump == null, "Cemal yolda bir şeye değmedi " + bump);
            // Oyuncu yolunu kesince durur.
            HouseMode.Walker.TeleportView(In(4.2f, 1.63f, .95f), new(5, 90, 0));
            until = Time.realtimeSinceStartup + 45;
            Time.timeScale = 3;
            while (cemal.Doing != TeaMan.Job.Going && Time.realtimeSinceStartup < until) yield return null;
            yield return new WaitForSeconds(5);
            Time.timeScale = 1;
            var gap = HouseMode.Walker.transform.position - cemal.transform.position;
            gap.y = 0;
            Check(cemal.Doing == TeaMan.Job.Going && gap.magnitude is > .55f and < 1.1f, $"Cemal oyuncunun önünde bekledi, ara={gap.magnitude:F2}");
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

        // Ün, zar sınırı, haciz, puan ve zor oynayış ekranları.
        static IEnumerator Fame()
        {
            var ui = Bootstrap.Current.UI;
            var data = CareerMode.State.Data;
            data.minute = 14 * 60;
            data.money = 9000;
            data.fame = 140;
            data.diceToday = 2;
            CareerMode.State.AddFame(0);
            ui.CareerSitPanel(6);
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("55_zar_masasi");
            Check(CareerState.IsDice(Runner.Tables[6].Game) && CareerMode.State.StakeCap(Runner.Tables[6].Game) == 4000, "Tanıdık zar tavanı 4.000");
            ui.CloseCareerPage();
            ui.ToggleCareerBook();
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("56_defter");
            ui.ToggleCareerBook();
            // Haciz: 25.000 borç, sabah 10.000 para; koltuk, televizyon ve müzik seti var.
            data.day = 6;
            data.money = 16000;
            data.goods.AddRange(new[] { CareerGoods.Tv, CareerGoods.Sofa, CareerGoods.Stereo, CareerGoods.Suit });
            yield return Morning("57_haciz");
            Check(data.paidWeeks == 1 && data.goods.Contains(CareerGoods.Suit) && data.goods.Count < 4, $"haciz: kalan eşya {data.goods.Count}, para={data.money}");
            data.day = 27;
            data.paidWeeks = 3;
            data.money = 60000;
            data.owed = 25000;
            data.beaten[1] = 2;
            yield return Morning("58_kazandi", false);
            Runner.KeepGoing();
            ui.CloseCareerPage();
            yield return new WaitForSecondsRealtime(.6f);
            Check(CareerMode.State.Free && CareerMode.State.Running, "borçsuz devam");
            yield return Shot("59_borcsuz");
            yield return Morning("59_borcsuz_sabah");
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
