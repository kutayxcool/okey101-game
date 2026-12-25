using System.Collections;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using Okey.Core.Casino;
using UnityEngine;

namespace Okey.Game
{
    // Risk - Rich. rich:0 meydan, 1 salon, 2 kanatlar, 3 fuaye ve VIP, 4 kapıdan yürüyüş, 5 makineler, 6 büyük makineler,
    // 7 kart masaları, 8 gerçek masalar, 9 kapanış, 10 kare süresi, 11 kâğıtlar.
    internal static partial class CareerShots
    {
        static Vector3 K(float x, float y, float z) => RiskRich.Offset + new Vector3(x, y, z);
        static RiskLife Rich => RiskLife.Instance;

        static IEnumerator Views(params (string name, Vector3 from, Vector3 to)[] list)
        {
            foreach (var (name, from, to) in list) yield return View(name, from, to);
        }

        static IEnumerator RiskNight()
        {
            var s = CareerMode.State;
            var data = s.Data;
            bool Pick(int n) => picks == null || System.Array.IndexOf(picks, n) >= 0;
            float begun = Time.realtimeSinceStartup;
            yield return Arrive(CareerPlace.RiskRich);
            Debug.Log($"OKEY kariyer Risk - Rich kuruldu, {Time.realtimeSinceStartup - begun:F1} sn");
            data.minute = 22 * 60;
            Fed();
            data.money = 150000;
            data.fame = 340;
            const float E = 1.62f, V = RiskRich.Upper + 1.62f;
            if (Pick(0))
            {
                yield return Views(("a00_durak", K(7.6f, E, -5.6f), K(19, 4.5f, 0)), ("a01_cephe", K(20, E, -12.8f), K(20, 7.5f, 0)), ("a02_kapi", K(20, E, -5.2f), K(20, 2.4f, 0)),
                    ("a03_fiskiye", K(9.4f, E, -6.0f), K(12.6f, .9f, -3.6f)), ("a04_dogu", K(31.5f, E, -5.2f), K(20, 5, -1)), ("a05_taksi", K(32.0f, E, -4.6f), K(35.5f, .6f, -7.7f)),
                    ("a06_karsi", K(20, E, -1.4f), K(20, 3, -16)), ("a07_arabalar", K(15.8f, E, -5.2f), K(13.2f, .4f, -7.7f)));
                data.minute = 14 * 60;
                yield return Views(("a08_gunduz", K(20, E, -12.8f), K(20, 7.5f, 0)));
                data.minute = 22 * 60;
            }
            if (Pick(1))
                yield return Views(("b00_giris", K(20, E, .8f), K(20, 3.4f, 14)), ("b01_rotunda", K(20, E, 5.6f), K(20, 4.6f, 14)), ("b02_kubbe", K(17.2f, E, 8.4f), K(20.6f, 13, 14.8f)), ("b03_balkondan", K(20, V, 25.0f), K(20, 1.2f, 12)),
                    ("b04_kuzey", K(20, E, 17.6f), K(20, 3.4f, 28)), ("b05_kule", K(20, E, 10.6f), K(20, 2.6f, 14.2f)), ("b06_kosegen", K(38.6f, E, 6.0f), K(10, 3.4f, 20)), ("b07_tavandan", K(5, 8.4f, 5), K(24, .5f, 18)),
                    ("b08_sahne", K(20, E, 22.6f), K(20, 1.5f, 28)), ("b09_merdiven", K(12.0f, E, 20.6f), K(11.8f, 3.2f, 28)));
            if (Pick(2))
                yield return Views(("c00_bati", K(9.6f, E, 6.6f), K(2.5f, 1.0f, 14)), ("c01_kollu", K(3.6f, E, 9.2f), K(1.2f, 1.1f, 7.8f)), ("c02_videoslot", K(3.4f, E, 9.0f), K(5.6f, 1.1f, 8.2f)), ("c03_poker", K(3.5f, E, 16.6f), K(5.6f, 1.1f, 17.8f)),
                    ("c04_meyve", K(3.7f, E, 23.0f), K(1.2f, 1.2f, 21.2f)), ("c05_dogu", K(30.2f, E, 6.4f), K(38, 1, 14)), ("c06_keno", K(36.7f, E, 9.0f), K(38.7f, 1.1f, 7.6f)), ("c07_tombala", K(36.6f, E, 13.0f), K(38.7f, 1.1f, 14.8f)),
                    ("c08_plinko", K(35.4f, E, 20.4f), K(39, 1.7f, 20.4f)), ("c09_itici", K(33.2f, E, 6.4f), K(33.2f, 1.1f, 9.3f)), ("c10_ucak", K(35.2f, E, 15.6f), K(30.7f, 1.7f, 15.6f)), ("c11_kazi", K(32.2f, E, 19.4f), K(32.2f, 1.1f, 22)),
                    ("c12_cark", K(5.6f, E, 25.0f), K(5.6f, 2.4f, 30)), ("c13_at", K(34.6f, 1.95f, 25.3f), K(34.6f, .8f, 29)), ("c14_kuzeybati", K(9.6f, E, 23.4f), K(3, 2, 30)));
            if (Pick(3))
                yield return Views(("d00_vestiyer", K(11.4f, E, 6.9f), K(10.9f, 2.0f, 2)), ("d01_vezne", K(28.7f, E, 6.9f), K(29.2f, 2.0f, 2)), ("d02_araba", K(33.4f, E, 6.6f), K(36.6f, .9f, 2.6f)), ("d03_bar", K(6.6f, E, 4.6f), K(2.8f, 1.2f, .8f)),
                    ("d04_fuaye", K(20, E, 6.8f), K(20, 2.6f, 0)), ("d05_vip", K(13.95f, V, 25.0f), K(23, 5.2f, 29)), ("d06_vipbar", K(20, V, 25.3f), K(20, 5.6f, 31.5f)), ("d07_vip_rulet", K(17.6f, V, 25.5f), K(16.0f, 5.2f, 27.8f)),
                    ("d08_yirmibir", K(15.4f, E, 17.2f), K(17.2f, .8f, 19.6f)), ("d09_rulet", K(14.6f, E, 11.8f), K(14.4f, .8f, 14.4f)), ("d10_poker", K(27.6f, E, 12.0f), K(25.4f, .8f, 14.4f)), ("d11_bakara", K(22.9f, E, 16.6f), K(22.9f, .8f, 19.5f)),
                    ("d12_savas", K(24.8f, E, 7.2f), K(22.8f, .8f, 9.5f)), ("d13_garson", K(13.2f, E, 17.6f), K(11.9f, 1.2f, 18.6f)));
            if (Pick(4)) yield return RichWalk();
            if (Pick(5)) yield return RichScreens();
            if (Pick(6)) yield return RichBig();
            if (Pick(7)) yield return RichCards();
            for (int i = 0; i < 3; i++) if (Pick(8)) yield return CasinoTableTour(new[] { RoomRules.Blackjack, RoomRules.Roulette, RoomRules.Poker }[i], CareerVenue.RiskRich, "k");
            if (picks != null) for (int i = 0; i < 3; i++) if (Pick(20 + i)) yield return CasinoTableTour(new[] { RoomRules.Blackjack, RoomRules.Roulette, RoomRules.Poker }[i], CareerVenue.RiskVip, "v");
            if (Pick(9)) yield return RichClosing();
            if (Pick(11)) yield return RichPapers();
            if (Pick(10))
                foreach (var (name, pos, at) in new[] { ("meydan", K(20, E, -12.8f), K(20, 7.5f, 0)), ("giriş", K(20, E, .8f), K(20, 3.4f, 14)), ("balkon", K(20, V, 25.0f), K(20, 1.2f, 12)), ("köşegen", K(38.6f, E, 6.0f), K(10, 3.4f, 20)), ("batı kanadı", K(9.6f, E, 6.6f), K(2.5f, 1.0f, 14)) })
                {
                    Look(pos, at);
                    yield return new WaitForSecondsRealtime(1.2f);
                    yield return FrameTime("Risk - Rich " + name);
                }
            if (picks != null && Pick(13)) yield return RichCost();
        }

        static IEnumerator RichCost()
        {
            Look(K(38.6f, 1.62f, 6.0f), K(10, 3.4f, 20));
            yield return new WaitForSecondsRealtime(1.5f);
            yield return FrameTime("tamamı");
            Transform live = Rich.transform.Find("Canlı"), statik = Rich.transform.Find("Statik");
            IEnumerator Without(string what, List<GameObject> parts)
            {
                int n = 0;
                foreach (var p in parts) { n += p.GetComponentsInChildren<Renderer>().Length; p.SetActive(false); }
                yield return FrameTime($"{what} yok ({parts.Count} nesne, {n} çizer)");
                foreach (var p in parts) p.SetActive(true);
                yield return null;
            }
            List<GameObject> Kids(System.Func<Transform, bool> pick)
            {
                var list = new List<GameObject>();
                foreach (Transform t in live) if (pick(t)) list.Add(t.gameObject);
                return list;
            }
            yield return Without("kalabalık", new() { live.Find("Kalabalık").gameObject });
            yield return Without("insanlar", Kids(t => t.GetComponent<Bystander>()));
            yield return Without("makineler", Kids(t => t.GetComponent<CasinoMachine>()));
            yield return Without("masalar", Kids(t => t.name.EndsWith(" masası")));
            yield return Without("ışıklar", new() { live.Find("Işıklar").gameObject });
            yield return Without("sabit parçalar", new() { statik.gameObject });
            var told = new HashSet<string>();
            foreach (Transform t in live)
            {
                var all = t.GetComponentsInChildren<Renderer>();
                if (all.Length <= 15 || !told.Add(t.name)) continue;
                var kinds = new Dictionary<string, int>();
                foreach (var r in all) { string k = r.GetComponent<TextMesh>() ? "yazı" : r.transform.parent.name + "/" + r.name; kinds[k] = kinds.TryGetValue(k, out int c) ? c + 1 : 1; }
                var list = new List<string>();
                foreach (var kv in kinds) list.Add(kv.Key + "×" + kv.Value);
                list.Sort((a, b) => int.Parse(b[(b.LastIndexOf('×') + 1)..]) - int.Parse(a[(a.LastIndexOf('×') + 1)..]));
                Debug.Log($"OKEY kariyer kare parça {t.name} {all.Length}: {string.Join(", ", list.GetRange(0, Mathf.Min(14, list.Count)))}");
            }
            int seen = 0;
            foreach (var r in Rich.GetComponentsInChildren<Renderer>()) if (r.isVisible) seen++;
            Debug.Log($"OKEY kariyer kare görünen={seen} sabit={statik.GetComponentsInChildren<Renderer>().Length}");
        }

        // Yürüyüşü durduran gövdelerin adları.
        static string Ahead(Transform from, Vector3 to)
        {
            var at = from.position;
            var dir = HouseMode.Root.TransformPoint(to) - at;
            dir.y = 0;
            var names = new List<string>();
            foreach (var c in Physics.OverlapCapsule(at + Vector3.up * .5f + dir.normalized * .25f, at + Vector3.up * 1.5f + dir.normalized * .25f, .34f))
                if (!c.isTrigger && !c.transform.IsChildOf(from)) names.Add($"{(c.transform.parent ? c.transform.parent.name : "")}/{c.name}");
            return string.Join(", ", names);
        }

        static IEnumerator RichStep(float x, float z, float limit = 9)
        {
            var walker = HouseMode.Walker;
            float start = Time.time;
            walker.Drive = new Vector2(RiskRich.Offset.x + x, RiskRich.Offset.z + z);
            while (walker.Drive != null && Time.time < start + limit) yield return null;
            if (walker.Drive != null) Check(false, $"({x},{z}) noktasına varılamadı, yer={walker.transform.localPosition - RiskRich.Offset}, önünde: {Ahead(walker.transform, RiskRich.Offset + new Vector3(x, 0, z))}");
            walker.Drive = null;
            yield return null;
        }
        static Vector3 RichFeet => HouseMode.Walker.transform.localPosition - RiskRich.Offset;

        // Duraktan kapıya, kiralık takımla içeri, vezne, salon turu, merdiven ve VIP.
        static IEnumerator RichWalk()
        {
            var s = CareerMode.State;
            var data = s.Data;
            data.money = 40000;
            Look(K(7.6f, 1.62f, -5.0f), K(8.6f, 1.6f, -6.0f)); // salon turundan sonra da duraktan başlar
            foreach (var (x, z) in new[] { (8.6f, -6.0f), (15.6f, -6.0f), (20f, -4.2f), (20f, -1.3f) }) yield return RichStep(x, z);
            Look(K(20, 1.62f, -1.3f), K(20.6f, 1.4f, 0));
            yield return new WaitForSecondsRealtime(.5f);
            Check(Prompted().Contains("gir"), $"kapı: {Prompted()}");
            Rich.Doors[1].GetComponent<HouseInteractable>().Use();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("w0_kapi_sart");
            Bootstrap.Current.UI.CloseCareerPage();
            Check(!s.CanEnterCasino(out var why), "takımsız ve parasız girilmiyor: " + why);
            Check(s.RentSuit() && data.money == 38000, $"takım kiralandı, para={data.money}");
            Check(!s.CanEnterCasino(out why), "100.000 göstermeden girilmiyor: " + why);
            data.money = 120000;
            Bootstrap.Current.UI.CareerRiskDoor();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("w1_kapi_tamam");
            Bootstrap.Current.UI.CloseCareerPage();
            Rich.Admit();
            yield return new WaitForSeconds(1.3f);
            yield return Shot("w2_kapi_acik");
            Check(data.casinoSeen && data.money == 120000, "ilk giriş, para alınmadı");
            foreach (var (x, z) in new[] { (20f, 1.6f), (23.0f, 2.6f), (24.8f, 4.9f), (27.0f, 4.9f), (29.2f, 5.0f) }) yield return RichStep(x, z);
            Look(K(29.2f, 1.62f, 5.0f), K(29.2f, 1.35f, 3.0f));
            yield return new WaitForSecondsRealtime(.4f);
            Check(Prompted().Contains("Vezne"), $"vezne: {Prompted()}");
            Bootstrap.Current.UI.CareerCashier();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("w3_vezne");
            Bootstrap.Current.UI.CloseCareerPage();
            Check(s.BuyChips(70000) == 70000 && data.money == 50000 && s.Purse == 70000, $"fiş alındı, fiş={s.Chips} nakit={data.money}");
            Runner.MoneyChanged();
            foreach (var (x, z) in new[] { (27.0f, 4.9f), (24.8f, 4.9f), (23.0f, 2.6f), (20f, 3.4f), (14.8f, 3.6f), (12.0f, 8.6f), (12.0f, 16.6f), (12.0f, 22.8f), (11.8f, 23.3f) }) yield return RichStep(x, z);
            yield return Shot("w4_salon");
            Look(K(11.8f, 1.62f, 22.6f), K(11.8f, 1.1f, 24.1f));
            yield return new WaitForSecondsRealtime(.4f);
            Check(Prompted().Contains("VIP"), $"halat: {Prompted()}");
            data.vip = true;
            yield return new WaitForSeconds(.5f);
            foreach (var (x, z) in new[] { (11.8f, 24.4f), (11.8f, 30.6f), (14.6f, 30.85f), (15.2f, 29.8f), (18.0f, 29.6f) }) yield return RichStep(x, z);
            Check(Mathf.Abs(RichFeet.y - RiskRich.Upper) < .1f, $"VIP salona çıkıldı, yer={RichFeet}");
            yield return Shot("w5_vip");
            foreach (var (x, z) in new[] { (22.0f, 29.6f), (25.2f, 29.9f), (25.4f, 30.85f), (28.2f, 30.7f), (28.2f, 23.2f), (28.0f, 21.0f), (30.4f, 19.6f), (29.4f, 12.0f), (29.4f, 7.4f), (27.0f, 4.9f), (24.8f, 4.9f), (23.0f, 2.6f), (20f, 1.2f) }) yield return RichStep(x, z);
            Look(K(20, 1.62f, 1.3f), K(20.7f, 1.4f, 0));
            yield return new WaitForSecondsRealtime(.4f);
            Check(Prompted().Contains("çık"), $"çıkış: {Prompted()}");
            Rich.Doors[0].GetComponent<HouseInteractable>().Use();
            yield return new WaitForSeconds(1.2f);
            foreach (var (x, z) in new[] { (20f, -1.4f), (20f, -4.6f) }) yield return RichStep(x, z);
            Check(RichFeet.z < -4, $"dışarı çıkıldı, yer={RichFeet}");
            yield return new WaitForSeconds(1.6f);
            long chips = s.Chips;
            Runner.GoHome(); // H tuşu: bilet kesilir, kapıdan içeri girilir
            yield return Until(() => !Runner.Busy, 25);
            var flat = HouseMode.Root.InverseTransformPoint(HouseMode.Walker.transform.position);
            Check(s.Place == CareerPlace.Home && Mathf.Abs(flat.x) < 6.1f && Mathf.Abs(flat.z) < 4.6f && Mathf.Abs(flat.y) < 1, $"doğruca eve dönüldü {flat}");
            Check(s.Chips == 0 && data.money == 50000 + chips - (s.BusRuns ? CareerState.BusFare : CareerState.TaxiFare), $"yolda fiş bozuldu, para={data.money}");
        }

        static IEnumerator Take(CasinoMachine m, int seat, string key)
        {
            var stool = m.StoolAt(seat);
            var action = stool.GetComponent<HouseInteractable>();
            Check(action && !m.PromptAt(stool).Contains("dolu"), $"{m.Title}: {m.PromptAt(stool)}");
            Look(stool.position - HouseMode.Root.position + Quaternion.Euler(0, stool.eulerAngles.y, 0) * new Vector3(.5f, 1.62f, -.9f), m.transform.position - HouseMode.Root.position + Vector3.up);
            yield return null;
            action.Use();
            yield return new WaitForSecondsRealtime(1.1f);
            Check(HouseInteraction.Instance.Busy, $"{m.Title} başına oturuldu");
            yield return Shot(key + "_0");
        }

        static IEnumerator Rise(CasinoMachine m)
        {
            yield return Until(() => m.Idle, 30);
            HouseInteraction.Instance.Stand();
            yield return new WaitForSecondsRealtime(.7f);
            Check(!HouseInteraction.Instance.Busy, $"{m.Title} bırakıldı");
        }

        static CasinoMachine Free<T>(System.Func<T, bool> pick = null) where T : CasinoMachine
        {
            foreach (var m in Rich.Machines) if (m is T t && !m.Taken && (pick == null || pick(t))) return m;
            return null;
        }

        // Saat bir anda ileri alınınca açlık ve susuzluk da işler; deneme bayılmasın diye karnı tok, suya kanmış olur.
        static void Fed()
        {
            var data = CareerMode.State.Data;
            data.needs = new NeedsData { day = data.day, minute = data.minute };
        }

        static void Fund(long chips)
        {
            var data = CareerMode.State.Data;
            data.chips = chips;
            data.minute = 22 * 60;
            Runner.MoneyChanged();
        }

        // Bir oyun: başlat, ortasında ve sonunda görüntü al, para hesabını doğrula.
        static IEnumerator PlayOnce(CasinoMachine m, string key, float middle, System.Action during = null, float limit = 40, bool shoot = true)
        {
            var s = CareerMode.State;
            long before = s.Chips, night = s.RiskNight;
            m.TryPlay();
            Check(!m.Idle, $"{m.Title} başladı ({m.Note})");
            yield return new WaitForSecondsRealtime(middle);
            if (shoot) yield return Shot(key + "_1");
            for (float until = Time.realtimeSinceStartup + limit; !m.Idle && Time.realtimeSinceStartup < until;) { during?.Invoke(); yield return null; }
            yield return new WaitForSecondsRealtime(.15f);
            if (shoot) yield return Shot(key + "_2");
            Check(m.Idle && s.Chips - before == s.RiskNight - night, $"{m.Title}: bahis={m.Bet} kazanç={m.LastWin} fiş {before}→{s.Chips} ({m.Note})");
        }

        static IEnumerator RichScreens()
        {
            Fund(400000);
            yield return Session(Free<ReelMachine>(r => r.Title == "Kollu Slot"), "m0_kollu", .9f, 2);
            yield return Session(Free<ReelMachine>(r => r.Title == "Meyve Makinesi"), "m1_meyve", .9f, 2);
            yield return Session(Free<VideoSlotMachine>(), "m2_video", .9f, 3);
            var vp = (VideoPokerMachine)Free<VideoPokerMachine>();
            yield return Take(vp, 0, "m3_poker");
            float wait = 0;
            yield return PlayOnce(vp, "m3_poker", 1.4f, () => { if ((wait += Time.deltaTime) > 1.2f) { wait = 0; vp.PlayAdvice(); } });
            yield return Rise(vp);
            var keno = (KenoMachine)Free<KenoMachine>();
            yield return Take(keno, 0, "m4_keno");
            keno.Quick();
            yield return null;
            yield return PlayOnce(keno, "m4_keno", 1.6f);
            yield return Rise(keno);
            yield return Session(Free<TombalaCabinet>(), "m5_tombala", 2.6f, 1);
            var card = Free<ScratchMachine>();
            yield return Take(card, 0, "m6_kazi");
            yield return PlayOnce(card, "m6_kazi", 1.0f, ((ScratchMachine)card).Scrape);
            yield return Rise(card);
            yield return Session(Free<ReelMachine>(r => HouseMode.Root.InverseTransformPoint(r.transform.position).y > Apartman.StreetY + .05f), "m7_ikramiye", .9f, 2);
        }

        static IEnumerator Session(CasinoMachine m, string key, float middle, int rounds)
        {
            Check(m, key + " bulundu");
            if (!m) yield break;
            yield return Take(m, 0, key);
            for (int i = 0; i < rounds; i++) yield return PlayOnce(m, key, middle, null, 40, i == rounds - 1);
            yield return Rise(m);
        }

        static IEnumerator RichBig()
        {
            Fund(400000);
            var wheel = (WheelMachine)Free<WheelMachine>();
            yield return Take(wheel, 2, "n0_cark");
            wheel.Choose(1);
            yield return PlayOnce(wheel, "n0_cark", 1.2f);
            yield return Rise(wheel);
            var horse = (HorseMachine)Free<HorseMachine>();
            yield return Take(horse, 2, "n1_at");
            horse.Choose(2);
            yield return PlayOnce(horse, "n1_at", 6);
            yield return Rise(horse);
            var plinko = (PlinkoMachine)Free<PlinkoMachine>();
            yield return Take(plinko, 0, "n2_plinko");
            plinko.Choose(1);
            yield return PlayOnce(plinko, "n2_plinko", 1.4f);
            yield return Rise(plinko);
            var pusher = Free<PusherMachine>();
            yield return Take(pusher, 0, "n3_itici");
            for (int i = 0; i < 4; i++) yield return PlayOnce(pusher, "n3_itici", .3f, null, 12, i == 3);
            yield return Rise(pusher);
            var crash = (CrashMachine)Free<CrashMachine>();
            yield return Take(crash, 2, "n4_ucak");
            float t = 0;
            yield return PlayOnce(crash, "n4_ucak", 2.2f, () => { if ((t += Time.deltaTime) > 1.2f) crash.Leave(); });
            yield return PlayOnce(crash, "n5_ucak_dustu", 3.0f);
            yield return Rise(crash);
        }

        static IEnumerator RichCards()
        {
            Fund(600000);
            var baccarat = (BaccaratTable)Free<BaccaratTable>();
            yield return Take(baccarat, 0, "o0_bakara");
            for (int i = 0; i < 3; i++) { baccarat.Pick(i); yield return PlayOnce(baccarat, "o0_bakara", 2.2f, null, 20, i == 1); }
            yield return Rise(baccarat);
            var three = (ThreeCardTable)Free<ThreeCardTable>();
            yield return Take(three, 0, "o1_uckart");
            for (int i = 0; i < 3; i++) yield return PlayOnce(three, "o1_uckart", 2.8f, () => three.Reply(1), 20, i == 0);
            yield return PlayOnce(three, "o1_kacti", 2.8f, () => three.Reply(2), 20, false);
            yield return Rise(three);
            var war = (WarTable)Free<WarTable>();
            yield return Take(war, 0, "o2_savas");
            bool tied = false;
            for (int i = 0; i < 30 && !tied; i++) { yield return PlayOnce(war, "o2_savas", i == 0 ? 1.6f : .1f, () => { if (war.Running.StartsWith("Eşit")) { tied = true; war.Reply(1); } }, 20, i == 0); }
            yield return Shot("o2_savas_3");
            Debug.Log($"OKEY kariyer kart savaşı eşitlik görüldü={tied}");
            yield return Rise(war);
        }

        static IEnumerator RichClosing()
        {
            var s = CareerMode.State;
            var data = s.Data;
            Fund(30000);
            data.money = 10000;
            Look(K(20, 1.62f, 8), K(20, 2, 14));
            yield return new WaitForSecondsRealtime(.5f);
            data.minute = 29 * 60 - .5f;
            Fed();
            yield return Until(() => Runner.Busy, 10);
            yield return new WaitForSecondsRealtime(3.0f);
            yield return Shot("z0_kapanis");
            yield return Until(() => !Runner.Busy, 12);
            yield return new WaitForSecondsRealtime(.5f);
            yield return Shot("z1_disari");
            Check(RichFeet.z < -2 && s.Chips == 0 && data.money == 40000, $"kapanışta dışarı çıkıldı, yer={RichFeet} para={data.money}");
        }

        static IEnumerator RichPapers()
        {
            var ui = Bootstrap.Current.UI;
            var s = CareerMode.State;
            var data = s.Data;
            Look(K(20, 1.62f, 5.6f), K(20, 3, 14));
            data.money = 90000;
            data.chips = 45000;
            data.riskNight = 26000;
            data.casinoSeen = true;
            Runner.MoneyChanged();
            int fame = s.Fame;
            RiskLife.Treat();
            int now = s.Fame; // hemen ölçülür: birazdan düşen başarımlar da ün verir
            yield return new WaitForSecondsRealtime(2.4f);
            yield return Shot("y0_ikram");
            Check(now == fame + CareerState.TreatFame, $"ikram, ün {fame}→{now}");
            data.riskNight = 64000;
            RiskLife.Treat();
            yield return new WaitForSecondsRealtime(2.4f);
            yield return Shot("y1_davet");
            Check(s.CanEnterVip, "VIP daveti");
            ui.CloseCareerPage();
            foreach (var (name, open) in new (string, System.Action)[] { ("y2_vezne", ui.CareerCashier), ("y3_vestiyer", ui.CareerCoat), ("y4_kapi", ui.CareerRiskDoor) })
            {
                open();
                yield return new WaitForSecondsRealtime(.4f);
                yield return Shot(name);
                ui.CloseCareerPage();
            }
            int t = 0;
            while (Runner.Tables[t].Venue != CareerVenue.RiskVip) t++;
            ui.CareerSitPanel(t);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("y5_masa");
            ui.CloseCareerPage();
        }
    }
}
