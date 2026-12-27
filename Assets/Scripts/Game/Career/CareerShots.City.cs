using System.Collections;
using System.Linq;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // RichCity denemesi (-okeyCareerPart sehir[:0,1..]): 0 kuşbakışı ve gündüz sokakları, 1 yürüyerek sınır geçme,
    // 2 motor alma ve iç halkayı sürme, 3 çarpma, tamir ve kayıt, 4 köşe haritası ve sayfalar, 5 akşam ve gece,
    // 7 motorla dış halka (Beylerbeyi, Fener Burnu, Risk - Rich), 8 dış halkanın sokakları gündüz, 9 gece, 10 benzinlik ve sanayi (CareerShots.Works.cs).
    internal static partial class CareerShots
    {
        static Vector3 Sk(float x, float y, float z) => StreetBuilder.Offset + new Vector3(x, y, z);   // mahallenin uzayı

        // Oyuncuyu sokakta bir noktaya koyar, yürürkenki gibi bütün düzen kendiliğinden kurulur.
        internal static IEnumerator Stand(Vector3 at, Vector3 look, float seconds = .5f)
        {
            var d = look - at;
            HouseMode.Walker.TeleportView(at, new Vector3(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0));
            Physics.SyncTransforms();
            Runner.Places.Tick();
            Runner.Sky.Snap(CareerMode.State.Data.minute);
            yield return new WaitForSeconds(seconds);
        }

        // Şu an açık olan semtler, "Home+Meydan" gibi.
        static string Open()
        {
            var on = new System.Collections.Generic.List<string>();
            for (var p = CareerPlace.Home; p < CareerPlace.Cell; p++) if (Runner.Places.Shown(p)) on.Add(p.ToString());
            return string.Join("+", on);
        }

        static IEnumerator Street(string name, Vector3 at, Vector3 look)
        {
            yield return Stand(at, look);
            yield return Shot(name);
        }

        // Kareleri ölçer: ortalama, en kötü ve yirmi beş milisaniyeyi aşan kare sayısı.
        sealed class Meter { public int Frames, Slow; public float Sum, Worst; public void Tick() { float t = Time.unscaledDeltaTime * 1000; Frames++; Sum += t; Worst = Mathf.Max(Worst, t); if (t > 25) Slow++; } public override string ToString() => $"kare {Frames}, ortalama {Sum / Mathf.Max(1, Frames):F1} ms, en kötü {Worst:F0} ms, yavaş {Slow}"; }

        static IEnumerator CityTour()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            var places = Runner.Places;
            bool Pick(int n) => picks == null || System.Array.IndexOf(picks, n) >= 0;
            s.Data.money = 60000;
            s.Data.minute = 11 * 60;
            Runner.MoneyChanged();
            Application.targetFrameRate = 60;
            var city = places.City;
            Check(city && Meydan.Root, "şehir ve meydan açılışta kuruldu");
            Check(Open() == "Home", $"evdeyken yalnız kendi sokağı açık {Open()}");
            if (Pick(0))
            {
                // Kuşbakışı: iki yan birden açılır, sis kaldırılır.
                HouseMode.Walker.enabled = false;
                var closed = new System.Collections.Generic.List<GameObject>();
                foreach (Transform t in HouseMode.Root) if (!t.gameObject.activeSelf && t.name is "Çınaraltı Meydanı" or "Beylerbeyi" or "Risk - Rich" or "Fener Burnu" or "Meydan") { closed.Add(t.gameObject); t.gameObject.SetActive(true); }
                if (!CityCoast.Root.gameObject.activeSelf) { closed.Add(CityCoast.Root.gameObject); CityCoast.Root.gameObject.SetActive(true); }
                var eye = HouseMode.Eye;
                float far = eye.farClipPlane;
                eye.farClipPlane = 900;
                RenderSettings.fog = false;
                Runner.Sky.Snap(s.Data.minute);
                foreach (var (name, at, turn, fov) in new[] { ("a0_plan", Sk(-5, 460, -10), new Vector3(90, 0, 0), 52f), ("a3_denizden", Sk(10, 90, 250), new Vector3(28, 180, 0), 66f), ("a4_kuzey", Sk(20, 60, -20), new Vector3(24, 0, 0), 70f), ("a1_guneyden", Sk(-70, 95, -290), new Vector3(38, 0, 0), 60f), ("a2_dogudan", Sk(70, 70, -110), new Vector3(34, -90, 0), 60f) })
                {
                    eye.transform.SetPositionAndRotation(at, Quaternion.Euler(turn));
                    eye.fieldOfView = fov;
                    yield return null;
                    yield return Shot(name);
                }
                eye.fieldOfView = 72;
                eye.farClipPlane = far;
                RenderSettings.fog = true;
                foreach (var g in closed) g.SetActive(false);
                HouseMode.Walker.enabled = true;
                yield return Street("b0_evden_guney", Sk(-12.6f, 1.62f, -70), Sk(-11.5f, 1.6f, -120));
                yield return Street("b1_bizim_guney", Sk(-10.2f, 1.62f, -92), Sk(-13.5f, 2.4f, -120));
                yield return Street("b2_usta_karsidan", Sk(-7.4f, 1.7f, -117), Sk(-24, 1.9f, -118.4f));
                yield return Street("b3_usta_icerisi", Sk(-22.6f, 1.75f, -119), Sk(-31, 1.6f, -116));
                yield return Street("b4_motorlar", Sk(-16.6f, 1.6f, -122.4f), Sk(-20.4f, .9f, -122.6f));
                yield return Street("b5_guney_kavsak", Sk(-12.6f, 1.62f, -152), Sk(-26, 2.2f, -168));
                yield return Street("b6_doguya", Sk(-20, 1.62f, -165.4f), Sk(0, 1.9f, -165.4f));
                yield return Street("b7_cadde", Sk(-30, 1.62f, -164.2f), Sk(-70, 2.6f, -172));
                yield return Street("b8_meydan", Sk(-64, 1.75f, -167.5f), Sk(-72, 3.2f, -195));
                yield return Street("b9_guneybati", Sk(-122, 1.62f, -166.5f), Sk(-136, 2.6f, -150));
                yield return Street("c0_bahce", Sk(-132.6f, 1.62f, -152), Sk(-134, 2.6f, -110));
                yield return Street("c1_kuzeybati", Sk(-134.6f, 1.62f, -64), Sk(-120, 2.6f, -47));
                yield return Street("c2_cicek_sokagi", Sk(-112, 1.62f, -49.6f), Sk(-60, 2.2f, -49));
                yield return Street("c3_cicek_dogu", Sk(-62, 1.62f, -49.6f), Sk(-10, 2.2f, -49));
                foreach (var (what, at, look) in new[] { ("evin sokağı", Sk(-11.5f, 1.62f, -20), Sk(-11.5f, 1.6f, -60)), ("güney kavşağı", Sk(-11.5f, 1.62f, -150), Sk(-30, 1.6f, -168)), ("meydan", Sk(-66, 1.62f, -172), Sk(-74, 2, -200)), ("bahçe sokağı", Sk(-133, 1.62f, -110), Sk(-133, 1.6f, -60)), ("kavşaktan kuzey", Sk(-11.5f, 1.62f, -158), Sk(-11.5f, 1.6f, -60)) })
                {
                    yield return Stand(at, look, .8f);
                    var m = new Meter();
                    for (float until = Time.unscaledTime + 1.5f; Time.unscaledTime < until;) { yield return null; m.Tick(); }
                    Debug.Log($"OKEY kariyer şehir hız {what}: {m}, açık {Open()}");
                }
            }
            if (Pick(1)) yield return CityWalk();
            if (Pick(2) || Pick(3)) yield return CityRide(Pick(2), Pick(3));
            if (Pick(4)) yield return CityPages();
            if (Pick(5))
            {
                if (s.RideOf(1) == null) s.BuyRide(1, -14.5f, -112, 180, out _);
                CityRides.Current.Refresh();
                foreach (float hour in new[] { 17.7f, 21.5f })
                {
                    s.Data.minute = hour * 60;
                    string h = $"{(int)hour}";
                    yield return Street($"g{h}_ev", Sk(-10.4f, 1.62f, -14), Sk(-12, 1.9f, -50));
                    yield return Street($"g{h}_bizim", Sk(-10.4f, 1.62f, -90), Sk(-13, 2.2f, -125));
                    yield return Street($"g{h}_usta", Sk(-8, 1.7f, -116.5f), Sk(-24, 2.0f, -118.4f));
                    yield return Street($"g{h}_kavsak", Sk(-12.6f, 1.62f, -150), Sk(-26, 2.2f, -168));
                    yield return Street($"g{h}_bahce", Sk(-132.6f, 1.62f, -140), Sk(-134, 2.6f, -100));
                    var mine = s.RideOf(1);
                    (mine.x, mine.z, mine.yaw) = (-13.9f, -108, 180);
                    CityRides.Current.Refresh();
                    CityRides.Current.Mount(mine);
                    yield return new WaitForSeconds(.6f);
                    CityRides.Current.Auto.Enqueue(new Vector2(-13.9f, -148));
                    yield return new WaitForSeconds(1.6f);
                    yield return Shot($"g{h}_motor");
                    CityRides.Current.Auto.Clear();
                    for (float until = Time.time + 6; Mathf.Abs(CityRides.Current.Speed) > .5f && Time.time < until;) yield return null;
                    CityRides.Current.Dismount();
                }
            }
            if (Pick(7)) yield return CityLoop();
            if (Pick(8)) yield return CityStreets(11, "k");
            if (Pick(9)) yield return CityStreets(21.5f, "n");
            if (Pick(10)) yield return CityServices();
            if (Pick(11)) yield return CityCare();
            if (Pick(12)) yield return CityCars();
            if (Pick(13)) yield return CityWork();
            if (Pick(14)) yield return RealEstate();
            if (Pick(15)) yield return Racing();
            if (Pick(16)) yield return BazaarTour();
            if (Pick(18)) yield return HillTour();
            if (Pick(19)) yield return QuayTour();
            if (Pick(20)) yield return CraftTour();
            if (Pick(21)) yield return BuyerTour();
            if (Pick(22)) yield return SitesTour();
            if (Pick(23)) yield return QuarterTour();
            if (Pick(24)) yield return SmuggleTour();
            if (Pick(25)) yield return PearlTour();
            if (Pick(29)) yield return WantedTour();
            if (Pick(30)) yield return FightTour();
            if (Pick(31)) yield return AmbushTour();
            if (picks != null && Pick(32)) yield return LookTour();
            if (Pick(26)) yield return BikerTour();
            if (picks != null && Pick(17)) yield return Wander();
            if (picks != null && Pick(6)) yield return CityCost();
            Application.targetFrameRate = -1;
        }

        // Kare süresini neyin yediğini ölçer: kavşaktan kuzeye bakarken kökleri sırayla kapatır (yalnız istenince).
        static IEnumerator CityCost()
        {
            var sync = QualitySettings.vSyncCount;
            (QualitySettings.vSyncCount, Application.targetFrameRate) = (0, -1);
            yield return Stand(Sk(-11.5f, 1.62f, -158), Sk(-11.5f, 1.6f, -60), 2);
            float took = 0;
            IEnumerator Time60()
            {
                for (int i = 0; i < 12; i++) yield return null;
                float from = Time.realtimeSinceStartup;
                for (int i = 0; i < 90; i++) yield return null;
                took = (Time.realtimeSinceStartup - from) / 90 * 1000;
            }
            yield return Time60();
            float all = took;
            Debug.Log($"OKEY kariyer maliyet hepsi {all:F1} ms");
            var parts = new System.Collections.Generic.List<Transform>();
            void Gather(Transform t, int depth)
            {
                foreach (Transform c in t)
                {
                    if (!c.gameObject.activeSelf || c == HouseMode.Walker.transform || c.GetComponentInChildren<Camera>()) continue;
                    if (c.GetComponentsInChildren<Renderer>().Length < 3 && c.GetComponentsInChildren<Light>().Length == 0) continue;
                    parts.Add(c);
                    if (depth > 0) Gather(c, depth - 1);
                }
            }
            Gather(HouseMode.Root, 1);
            foreach (var t in parts)
            {
                if (!t || !t.gameObject.activeInHierarchy) continue;
                int renderers = t.GetComponentsInChildren<Renderer>().Length;
                t.gameObject.SetActive(false);
                yield return Time60();
                t.gameObject.SetActive(true);
                if (all - took > .25f) Debug.Log($"OKEY kariyer maliyet {t.parent.name}/{t.name}: {all - took:F1} ms, {renderers} parça");
            }
            yield return Time60();
            Debug.Log($"OKEY kariyer maliyet yine hepsi {took:F1} ms");
            QualitySettings.vSyncCount = sync;
        }

        // Evin sokağından meydana yürünür: ekran kararmaz, semt sınırda değişir, saat yolda yavaşlar.
        static IEnumerator CityWalk()
        {
            var s = CareerMode.State;
            var places = Runner.Places;
            var walker = HouseMode.Walker;
            long money = s.Money;
            yield return Stand(Sk(-14.2f, 1.64f, -86), Sk(-14.2f, 1.6f, -100));
            Check(s.Place == CareerPlace.Home, "başlangıç evin sokağı");
            float minute = s.Data.minute, began = Time.time;
            var m = new Meter();
            CareerPlace was = s.Place;
            bool busy = false;
            walker.DriveFast = true;
            foreach (var (x, z) in new[] { (-14.2f, -157.4f), (-16.4f, -160.2f), (-22f, -160.6f), (-52f, -160.4f), (-60f, -160.6f), (-60.5f, -172f), (-62f, -178f) })
            {
                var goal = Sk(x, 0, z);
                walker.Drive = new Vector2(goal.x, goal.z);
                var last = walker.transform.position;
                float lastAt = Time.time;
                for (float until = Time.time + 24; walker.Drive != null && Time.time < until;)
                {
                    yield return null;
                    if (Vector3.Distance(last, walker.transform.position) > .4f) (last, lastAt) = (walker.transform.position, Time.time);
                    else if (Time.time > lastAt + 2.5f) break;
                    m.Tick();
                    busy |= Runner.Busy;
                    if (s.Place == was) continue;
                    was = s.Place;
                    Debug.Log($"OKEY kariyer şehir sınırı {was} z={walker.transform.position.z:F1} açık {Open()} dt={Time.unscaledDeltaTime * 1000:F0} ms");
                }
                Check(walker.Drive == null, $"yürünen nokta {x} {z}, duran {walker.transform.position - StreetBuilder.Offset:F1}");
                walker.Drive = null;
            }
            walker.DriveFast = false;
            Check(s.Place == CareerPlace.Meydan && places.Current == CareerPlace.Meydan && !busy, "meydana yürüyerek, ekran kararmadan girildi");
            Check(s.Money == money, "yürümek bedava");
            Check(!places.Shown(CareerPlace.Home) && places.Shown(CareerPlace.Meydan), $"meydanda evin sokağı kapalı {Open()}");
            float passed = s.Data.minute - minute, real = Time.time - began;
            Check(passed < real * CareerMode.MinutesPerSecond * .85f, $"yolda saat yavaş: {real:F0} saniyede {passed:F0} dakika");
            Debug.Log($"OKEY kariyer şehir yürüyüş {m}");
            yield return Shot("d0_meydanda");
            // Dönüş: Bahçe Sokağı'ndan dolaşınca da ev görünür olur.
            yield return Stand(Sk(-60, 1.74f, -51.6f), Sk(-20, 1.6f, -50));
            Check(s.Place == CareerPlace.Home && Open() == "Home", $"kuzeyden eve {s.Place} {Open()}");
            // Otobüs hızlı yoldur: gidilen semt açılır, görünmeyenler kapanır, şehir açık kalır.
            s.Data.minute = 12 * 60;
            yield return Arrive(CareerPlace.Fener);
            Check(places.City.gameObject.activeSelf && places.Shown(CareerPlace.Fener) && !places.Shown(CareerPlace.Meydan), $"otobüsle Fener {Open()}");
            yield return Arrive(CareerPlace.Meydan);
            Check(places.Shown(CareerPlace.Meydan) && !places.Shown(CareerPlace.Home) && !places.Shown(CareerPlace.Fener), $"otobüsle meydan {Open()}");
            yield return Arrive(CareerPlace.Home);
            Check(Open() == "Home", $"otobüsle ev {Open()}");
        }

        static IEnumerator CityRide(bool ring, bool crash)
        {
            var s = CareerMode.State;
            var rides = CityRides.Current;
            var ui = Bootstrap.Current.UI;
            long money = s.Money;
            yield return Stand(Sk(-16.2f, 1.74f, -118), Sk(-24, 1.5f, -118));
            ui.YardPanel();
            yield return new WaitForSecondsRealtime(.5f);
            yield return Shot("e0_usta_defteri");
            ui.CloseCareerPage();
            var (hx, hz, yaw) = CityYard.Handover(0);
            Check(s.BuyRide(0, hx, hz, yaw, out _) && s.Money == money - 7500, "Serçe alındı");
            rides.Refresh();
            var d = s.RideOf(0);
            yield return Street("e1_serce", Sk(-14.2f, 1.45f, -119.4f), Sk(-16.1f, .55f, -121));
            rides.Mount(d);
            yield return null;
            Check(CityRides.Riding == d && !HouseMode.Walker.enabled, "motora binildi");
            yield return new WaitForSeconds(.5f);
            yield return Shot("e2_binince");
            foreach (var (name, around, up) in new[] { ("e2_sagdan", -90f, -6f), ("e2_onden", 150f, -4f) })
            {
                rides.Turn(around, up);
                yield return new WaitForSeconds(.15f);
                yield return Shot(name);
            }
            rides.Turn(0, 0);
            if (ring)
            {
                // Halkanın tamamı: Bizim Sokak, cadde, Bahçe Sokağı, Çiçek Sokağı.
                var m = new Meter();
                float metres = d.metres, top = 0, began = Time.time;
                int hits = rides.Crashes;
                var seen = new System.Collections.Generic.HashSet<string>();
                rides.Auto.Clear();
                foreach (var (x, z) in new[] { (-10.2f, -126f), (-11.8f, -152f), (-12.2f, -160.6f), (-15.4f, -164.6f), (-24f, -165.4f), (-50f, -165.4f), (-104f, -165.4f), (-122f, -165.4f), (-128.4f, -164.8f), (-131.6f, -160.6f), (-131.8f, -150f), (-131.8f, -62f), (-131.4f, -54.6f), (-128.2f, -51f), (-122f, -50.4f), (-58f, -50.4f), (-20f, -50.4f), (-14f, -51f), (-11.7f, -55f), (-11.5f, -62f), (-11.5f, -100f) })
                    rides.Auto.Enqueue(new Vector2(x + StreetBuilder.Offset.x, z));
                int shot = 0;
                CareerPlace was = s.Place;
                for (float until = Time.time + 95; rides.Auto.Count > 0 && Time.time < until;)
                {
                    yield return null;
                    m.Tick();
                    top = Mathf.Max(top, rides.Kmh);
                    seen.Add(ui.City.Street);
                    if (s.Place != was) { was = s.Place; Debug.Log($"OKEY kariyer şehir motorla sınır {was}, {rides.Kmh:F0} km/sa, dt={Time.unscaledDeltaTime * 1000:F0} ms"); }
                    int left = rides.Auto.Count;
                    if (shot == 0 && left <= 18 || shot == 1 && left <= 15 && rides.Kmh > 20 || shot == 3 && left <= 6 && rides.Kmh > 20 || shot == 4 && left <= 1 && rides.Kmh > 20)
                        yield return Shot($"e3_yolda_{shot++}");
                    if (shot == 2 && left <= 10) { rides.FirstPerson = true; yield return new WaitForSeconds(.8f); yield return Shot($"e3_yolda_{shot++}"); rides.FirstPerson = false; }
                }
                Check(rides.Auto.Count == 0, $"halka tamamlandı, kalan nokta {rides.Auto.Count}, yer {HouseMode.Walker.transform.position - StreetBuilder.Offset:F0}");
                Check(rides.Crashes == hits, $"halkada çarpma yok ({rides.Crashes - hits})");
                Check(d.metres - metres > 380, $"yol {d.metres - metres:F0} m, süre {Time.time - began:F0} sn, en çok {top:F0} km/sa");
                Check(seen.Contains("Çınaraltı Caddesi") && seen.Contains("Bahçe Sokağı") && seen.Contains("Çiçek Sokağı"), "sokak adları: " + string.Join(", ", seen));
                Debug.Log($"OKEY kariyer şehir motor {m}");
            }
            if (crash)
            {
                // Duvara: hız düşer, hasar yazılır; motor binanın içine girmez.
                rides.Auto.Clear();
                for (float until = Time.time + 8; Mathf.Abs(rides.Speed) > .5f && Time.time < until;) yield return null;
                rides.Dismount();
                Check(HouseMode.Walker.enabled && CityRides.Riding == null, "inildi");
                Check(Vector3.Distance(HouseMode.Walker.transform.position, new Vector3(d.x, HouseMode.Walker.transform.position.y, d.z)) < 2, "motorun yanına inildi");
                yield return new WaitForSeconds(.4f);
                Check(HouseMode.Walker.transform.position.y < Apartman.StreetY + .4f, "ayak yerde");
                yield return Shot("f0_inince");
                (d.x, d.z, d.yaw) = (-13.9f, -140, 90);
                rides.Refresh();
                rides.Mount(d);
                float wear = d.wear;
                int before = rides.Crashes;
                rides.Auto.Enqueue(new Vector2(40, -140));
                for (float until = Time.time + 5; rides.Crashes == before && Time.time < until;) yield return null;
                yield return new WaitForSeconds(.25f);
                yield return Shot("f1_carpma");
                Check(d.wear > wear + 1, $"çarpınca hasar {wear:F1} → {d.wear:F1}");
                Check(d.x < -8.2f, $"duvarın önünde durdu x={d.x:F1}");
                // Arkası duvara dönükken kamera yukarı kalkar.
                rides.Auto.Clear();
                rides.Turn(180, 0);
                yield return new WaitForSeconds(.9f);
                yield return Shot("f2_duvar_dibi");
                rides.Auto.Clear();
                for (float until = Time.time + 5; Mathf.Abs(rides.Speed) > .5f && Time.time < until;) yield return null;
                rides.Dismount();
                int price = CareerState.RepairPrice(d);
                long had = s.Money;
                Check(price > 0 && s.RepairRide(d) && s.Money == had - price, $"tamir {price}");
                // Kayıt: motor bırakıldığı yerde durur.
                var copy = JsonUtility.FromJson<CareerData>(JsonUtility.ToJson(s.Data));
                Check(copy.rides.Count == 1 && Mathf.Abs(copy.rides[0].x - d.x) < .01f && Mathf.Abs(copy.rides[0].z - d.z) < .01f, "motorun yeri kayda yazılıyor");
                // Motordayken H: motor olduğu yerde kalır, eve dönülür.
                rides.Mount(d);
                float px = d.x, pz = d.z;
                Runner.GoHome();
                for (float until = Time.realtimeSinceStartup + 12; (Runner.Busy || CityRides.Riding != null) && Time.realtimeSinceStartup < until;) yield return null;
                Check(CityRides.Riding == null && CareerRunner.InFlat && HouseMode.Walker.enabled, "motordan H ile eve");
                Check(Mathf.Abs(d.x - px) < .5f && Mathf.Abs(d.z - pz) < .5f, "motor bırakıldığı yerde");
            }
        }

        // Dış halkanın tamamı motorla: ev, sahil yolu, Beylerbeyi, Fener Burnu, Fener Yolu, Altın Cadde, ev. Ekran hiç kararmaz.
        static IEnumerator CityLoop()
        {
            var s = CareerMode.State;
            var rides = CityRides.Current;
            var ui = Bootstrap.Current.UI;
            if (s.RideOf(0) == null) s.BuyRide(0, RichCity.Home, 8, 0, out _);
            var d = s.RideOf(0);
            (d.x, d.z, d.yaw, d.wear) = (RichCity.Home, 8, 0, 0);
            rides.Refresh();
            yield return Stand(new Vector3(RichCity.Home + 2, Apartman.StreetY + 1.62f, 6), new Vector3(RichCity.Home, Apartman.StreetY + 1, 30));
            rides.Mount(d);
            yield return new WaitForSeconds(.5f);
            const float hx = RichCity.Home, ex = RichCity.East;
            // Trafiğin karşısına çıkmamak için yolun sağından gidilir.
            var way = new (float x, float z)[]
            {
                (hx + .9f, 24), (hx + .8f, 80), (hx + 1.2f, 88), (hx - .3f, 97), (hx - 4, 100.8f), (-30, 101.5f), (-46, 100.2f), (-58, 100.3f), (-65, 101.8f), (-69.6f, 101.2f), (-70.6f, 98.6f), (-66, 98.2f), (-62.5f, 99.8f), (-46, 99.9f), (-34, 98.6f), (5, 98.4f),
                (48, 98.2f), (78, 99.3f), (98, 99.3f), (112, 98.4f), (ex - 5, 98), (ex - 1.8f, 93), (ex - 1.6f, 80), (ex - 1.6f, 0), (ex - 1.6f, -90), (ex - 1.6f, -154), (ex - 2.6f, -161), (ex - 8, -163.8f), (100, -163.9f), (84, -164.6f), (46, -164.6f), (12, -163.9f), (-4, -163.8f), (hx + 2.6f, -161), (hx + .9f, -148), (hx + .8f, -86), (hx + .8f, -60)
            };
            rides.Auto.Clear();
            foreach (var (x, z) in way) rides.Auto.Enqueue(new Vector2(x, z));
            var m = new Meter();
            var visited = new System.Collections.Generic.List<string> { s.Place.ToString() };
            var streets = new System.Collections.Generic.HashSet<string>();
            string open = Open();
            int hits = rides.Crashes, shot = 0;
            float began = Time.time;
            bool busy = false;
            var marks = new[] { 30, 22, 18, 14, 10, 6, 3 };
            float told = Time.time;
            for (float until = Time.time + 150; rides.Auto.Count > 0 && Time.time < until;)
            {
                yield return null;
                m.Tick();
                busy |= Runner.Busy;
                streets.Add(ui.City.Street);
                if (Time.time - told > 8) { told = Time.time; Debug.Log($"OKEY kariyer dış halka yer {HouseMode.Walker.transform.position:F0}, {rides.Kmh:F0} km/sa, kalan {rides.Auto.Count}"); }
                if (Open() != open) { open = Open(); Debug.Log($"OKEY kariyer dış halka açık {open}, yer {HouseMode.Walker.transform.position:F0}, dt={Time.unscaledDeltaTime * 1000:F0} ms"); }
                if (s.Place.ToString() != visited[^1]) { visited.Add(s.Place.ToString()); Debug.Log($"OKEY kariyer dış halka semt {s.Place}, dt={Time.unscaledDeltaTime * 1000:F0} ms"); }
                if (shot < marks.Length && rides.Auto.Count <= marks[shot] && rides.Kmh > 15) yield return Shot($"j{shot++}_yolda");
            }
            Check(rides.Auto.Count == 0, $"dış halka tamamlandı, kalan {rides.Auto.Count}, yer {HouseMode.Walker.transform.position:F0}");
            Check(rides.Crashes == hits, $"dış halkada çarpma yok ({rides.Crashes - hits})");
            Check(string.Join(">", visited) == "Home>Beylerbeyi>Home>Fener>RiskRich>Meydan>Home", "semtler: " + string.Join(">", visited));
            Check(!busy, "ekran hiç kararmadı");
            Check(new[] { "Bizim Sokak", "Sahil Yolu", "Fener Yolu", "Altın Cadde" }.All(streets.Contains), "sokak adları: " + string.Join(", ", streets));
            Debug.Log($"OKEY kariyer dış halka süre {Time.time - began:F0} sn, {m}");
            rides.Auto.Clear();
            for (float until = Time.time + 8; Mathf.Abs(rides.Speed) > .5f && Time.time < until;) yield return null;
            rides.Dismount();
            // Motorla hiçbir mekânın kapısından girilmez.
            foreach (var (name, x, z, line, dir) in new[] { ("Beylerbeyi", RichCity.KahveX + 9, RichCity.Coast + .6f, RichCity.Coast + 5.65f, 1), ("Risk - Rich", RichCity.RichX + 20, RichCity.South + .4f, RichCity.South + 10.4f, 1), ("saray", RichCity.FenerX, RichCity.Coast - 28, RichCity.Coast - 33.4f, -1) })
            {
                (d.x, d.z, d.yaw, d.wear) = (x, z, dir > 0 ? 0 : 180, 0);
                rides.Refresh();
                yield return Stand(new Vector3(x + 1.6f, Apartman.StreetY + 1.62f, z - dir), new Vector3(x, Apartman.StreetY + 1, line));
                rides.Mount(d);
                rides.Auto.Enqueue(new Vector2(x, line + dir * 9));
                for (float until = Time.time + 6; Time.time < until;) yield return null;
                float at = HouseMode.Walker.transform.position.z;
                Check((at - line) * dir < .8f, $"motor {name} kapısından girmedi, {(at - line) * dir:F1} m");
                rides.Auto.Clear();
                for (float until = Time.time + 6; Mathf.Abs(rides.Speed) > .5f && Time.time < until;) yield return null;
                rides.Dismount();
            }
        }

        // Dış halkanın sokakları ve birleşme yerleri; her noktada kare süresi de ölçülür.
        static IEnumerator CityStreets(float hour, string mark)
        {
            CareerMode.State.Data.minute = hour * 60;
            Vector3 E(float x, float y, float z) => new(x, Apartman.StreetY + y, z);
            const float hx = RichCity.Home, ex = RichCity.East, cz = RichCity.Coast, sz = RichCity.South;
            int n = 0;
            foreach (var (name, at, look) in new[]
            {
                ("kuzey_sokak", E(hx + 1, 1.62f, 14), E(hx, 2.4f, 60)), ("sahil_kavsak", E(hx - 1, 1.62f, 82), E(hx + 4, 1.8f, 110)), ("sahil_bati", E(-24, 1.7f, cz + 6), E(-60, 3.2f, cz + 4)),
                ("park", E(-19, 1.75f, cz + 6.6f), E(-31, 1.6f, cz + 14)), ("beylerbeyi", E(-46, 1.7f, cz - 4.4f), E(-64, 3, cz + 6)), ("kopru", E(-80, 1.7f, cz - 1), E(-104, 7, cz + 2)),
                ("sahil_dogu", E(-9, 1.7f, cz + 6.8f), E(40, 2.4f, cz + 3)), ("sahil_guneye", E(hx, 1.7f, cz + 7), E(hx, 2.2f, 40)), ("fener", E(22, 1.7f, cz + 4.6f), E(58, 5, cz - 28)), ("fener_dogu", E(104, 1.7f, cz + 6), E(140, 3, cz - 6)),
                ("fener_yolu", E(ex + 4.6f, 1.7f, 84), E(ex - 3, 2.2f, 20)), ("benzinlik", E(ex + 3, 1.7f, 12), E(ex - 7, 2.6f, -8)), ("arsa_hastane", E(ex - 4.6f, 1.7f, -8), E(ex + 7, 2.6f, -28)), ("fener_yolu_guney", E(ex - 4.5f, 1.7f, -104), E(ex, 2.4f, -165)),
                ("altin_dogu", E(ex - 2, 1.7f, sz - 1), E(80, 4, sz + 8)), ("rich_uzak", E(4, 1.7f, sz + 1), E(60, 5, sz + 8)), ("rich_yan", E(32, 1.7f, sz + 5), E(46, 4, sz + 12)), ("rich_dogu", E(88, 1.7f, sz - 4), E(72, 5, sz + 12)),
                ("altin_bati", E(22, 1.7f, sz - 5), E(-24, 3, sz + 3)), ("bizim_kavsak", E(hx + 4.6f, 1.7f, sz + 12), E(hx - 6, 2.4f, sz - 5))
            })
            {
                yield return Stand(at, look, .6f);
                var m = new Meter();
                for (float until = Time.unscaledTime + .8f; Time.unscaledTime < until;) { yield return null; m.Tick(); }
                Debug.Log($"OKEY kariyer dış halka hız {name}: {m}, açık {Open()}");
                yield return Shot($"{mark}{n++:00}_{name}");
            }
        }

        static IEnumerator CityPages()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            if (s.RideOf(0) == null) s.BuyRide(0, -16.3f, -121, 90, out _);
            s.RideOf(0).wear = 47;
            CityRides.Current.Refresh();
            yield return Stand(Sk(-15.6f, 1.74f, -60), Sk(-13, 1.6f, -100));
            Check(ui.City.Shown, "köşe haritası sokakta görünür");
            CityMap.Aim(RichCity.Spots[4].Name, RichCity.Spots[4].X, RichCity.Spots[4].Z);
            yield return new WaitForSeconds(.7f);
            yield return Shot("h0_yol_tarifi");
            ui.YardPanel(0);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("h1_defter_benim");
            ui.CloseCareerPage();
            s.Phone.model = Mathf.Max(s.Phone.model, 3);
            Runner.Phone.Toggle();
            yield return new WaitForSecondsRealtime(.8f);
            Runner.Phone.CityApp();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("h2_telefon_harita");
            Runner.Phone.CityApp(4);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("h3_telefon_sehir");
            Runner.Phone.CityApp(7);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("h3_telefon_fener");
            Runner.Phone.CityApp(100);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("h4_telefon_motor");
            Runner.Phone.Close(true);
            yield return new WaitForSeconds(.4f);
            // Hedefe varınca tarif kapanır.
            var goal = RichCity.Spots[3];
            CityMap.Aim(goal.Name, goal.X, goal.Z);
            yield return Street("h5_hedef_oku", new Vector3(goal.X + 3, Apartman.StreetY + 1.62f, goal.Z + 22), new Vector3(goal.X, Apartman.StreetY + 1.8f, goal.Z));
            yield return Stand(new Vector3(goal.X, Apartman.StreetY + 1.74f, goal.Z + 2), new Vector3(goal.X - 5, Apartman.StreetY + 1.6f, goal.Z), 1.2f);
            Check(CityMap.GoalName == null, "hedefe varınca tarif kapandı");
            yield return Stand(new Vector3(0, 1.62f, 0), new Vector3(3, 1.5f, 0), .8f);
            Check(!ui.City.Shown, "evde köşe haritası kapalı");
        }
    }
}
