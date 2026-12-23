using System.Collections;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Çınaraltı Meydanı ve kendi kahvehanemiz. meydan:0 meydan ve kapalı dükkân, 1 yalın kahvehane, 2 bahçe-teras-gizli kat,
    // 3 kalabalık ve maç yayını, 4 gizli kat ve baskın, 5 turnuva, 6 telefon sayfaları, 7 eşya ve menü, 8 uzaktan işleyiş.
    internal static partial class CareerShots
    {
        static Vector3 M(float x, float y, float z) => Meydan.Offset + new Vector3(x, y, z);

        static Venue BuyCafe(int gear, int grown)
        {
            var s = CareerMode.State;
            s.Data.money = 3500000;
            s.Data.phone.model = PhoneShop.Models.Length - 1;
            var v = Runner.Venues.Grant(VenueKind.Kahvehane, 0, 0, out var why);
            Check(v != null, "kahvehane alındı " + why);
            v.D.gear = gear;
            v.D.grown = grown;
            for (int i = 0; i < v.D.stock.Length; i++) v.D.stock[i] = v.Unlocked(i) ? 90 : 0;
            v.D.decor.style[(int)DecorFace.Floor] = 3;
            v.D.decor.style[(int)DecorFace.Wall] = 2;
            Runner.Venues.Rebuilt(v);
            return v;
        }

        static IEnumerator WalkAt(Vector3 at, float limit)
        {
            var walker = HouseMode.Walker;
            float start = Time.time;
            walker.Drive = new Vector2(at.x, at.z);
            while (walker.Drive != null && Time.time < start + limit) yield return null;
            walker.Drive = null;
            yield return new WaitForSeconds(.1f);
        }

        // Kat kat masa ve eşya.
        static void Furnish(Venue v, int salon, int yard, int roof)
        {
            var plan = DecorPlan.Of(v.D);
            var items = v.D.decor.items;
            float s = v.Shop.Split, r = v.Shop.Right;
            void Fill(int[] ids, int count, int level, float x0, float x1, float z0, float z1)
            {
                for (int i = 0, put = 0; put < count && i < 60; i++)
                {
                    var at = plan.Place(ids[i % ids.Length], Mathf.Lerp(x0, x1, i * .37f % 1), Mathf.Lerp(z0, z1, i * .61f % 1), level, items);
                    if (at == null) continue;
                    at.style = i % 3;
                    items.Add(at);
                    put++;
                }
            }
            Fill(new[] { 0, 1, 2, 3, 4 }, salon, 0, s + 1, r - 1, -1.4f, -7.4f);
            Fill(new[] { 5, 19, 23, 9, 10, 12, 20, 18 }, 8, 0, s + 1, r - 1, -1.4f, -7.4f);
            if (v.Grown(0)) { Fill(new[] { 40, 41 }, yard, 0, s + 1, r - 1, 1.8f, 5.6f); Fill(new[] { 42, 43, 44, 44 }, 4, 0, s + 1, r - 1, 1.5f, 5.8f); }
            if (v.Grown(1)) { Fill(new[] { 41, 40 }, roof, 1, s + 1, r - 4, -1.6f, -10); Fill(new[] { 43, 42, 44, 44 }, 4, 1, s + 1, r - 4, -1.6f, -10); }
        }

        static void Gamble(Venue v)
        {
            var plan = DecorPlan.Of(v.D);
            foreach (var (id, x, z) in new[] { (36, -3.4f, -3.0f), (35, 1.2f, -2.8f), (37, -3.2f, -7.2f), (38, 1.0f, -7.0f), (35, 4.6f, -5.2f), (37, 1.0f, -10f) })
            {
                var at = plan.Place(id, x, z, DecorPlan.Cellar, v.D.decor.items);
                if (at != null) v.D.decor.items.Add(at);
            }
        }

        static IEnumerator Cafe()
        {
            var data = CareerMode.State.Data;
            data.minute = 13 * 60;
            bool Pick(int n) => picks == null || System.Array.IndexOf(picks, n) >= 0;
            if (Pick(0)) { yield return SquareTour(); yield break; }
            if (Pick(8)) { yield return FarCafe(); yield break; }
            yield return Arrive(CareerPlace.Meydan);
            if (Pick(1))
            {
                var v = BuyCafe(0, 0);
                own = OwnShop.Current;
                yield return CafeRounds("a", v);
            }
            else if (Pick(2))
            {
                var v = BuyCafe((1 << 14) - 1, 7);
                Furnish(v, 6, 6, 5);
                Gamble(v);
                Runner.Venues.Rebuilt(v);
                own = OwnShop.Current;
                yield return CafeRounds("b", v);
            }
            else if (Pick(3)) yield return CafeEvening();
            else if (Pick(4)) yield return CafeDen();
            else if (Pick(5)) yield return CafeCup();
            else if (Pick(6)) yield return Runner.Phone.NightParade(Shot, Check, () => { var v = BuyCafe((1 << 14) - 1, 3); Furnish(v, 5, 4, 3); Runner.Venues.Rebuilt(v); return v; });
            else if (Pick(7)) yield return CafeGoods();
        }

        static IEnumerator SquareTour()
        {
            var data = CareerMode.State.Data;
            var ui = Bootstrap.Current.UI;
            data.minute = 9 * 60;
            ui.CareerBusPanel();
            yield return new WaitForSecondsRealtime(.3f);
            yield return Shot("q_otobus");
            ui.CloseCareerPage();
            float before = Time.realtimeSinceStartup;
            yield return Arrive(CareerPlace.Meydan);
            foreach (float hour in new[] { 12f, 18f, 21.5f })
            {
                data.minute = hour * 60;
                foreach (var (n, from, to) in new (string, Vector3, Vector3)[]
                {
                    ("varis", M(-4.4f, 1.62f, 30.6f), M(-3, 2.6f, 0)), ("dukkan", M(-3.6f, 1.62f, 10.4f), M(-.4f, 2.4f, 0)), ("kapali", M(1.2f, 1.62f, 5.4f), M(.4f, 2.1f, 0)),
                    ("cinar", M(-1.6f, 1.62f, 21.5f), M(-11, 4.6f, 12)), ("cinar_alti", M(-6.4f, 1.62f, 9.2f), M(-12, 6.2f, 13.4f)), ("sadirvan", M(10.4f, 1.62f, 15.2f), M(4.5f, 2.5f, 20)),
                    ("kule", M(7.6f, 1.62f, 16.8f), M(14, 6.4f, 27)), ("bati", M(-7, 1.62f, 22), M(-26, 4.2f, 23)), ("dogu", M(10, 1.62f, 22), M(26, 4.2f, 20)), ("cadde", M(-14, 1.62f, 22), M(-2, 3.6f, 44)),
                    ("simitci", M(-1.8f, 1.62f, 15.6f), M(-4.8f, 1.0f, 14.2f)), ("kiosk", M(-7.2f, 1.62f, 25.6f), M(-9.4f, 1.2f, 29.4f)), ("yan_sokak", M(-20, 1.62f, 8.6f), M(-34, 2.8f, 6)), ("dogu_sokak", M(18, 1.62f, 9.2f), M(34, 2.8f, 5)),
                    ("kus", M(22, 17, 34), M(-2, 0, 12))
                }) yield return View($"q{hour:0}_{n}", from, to);
            }
            data.minute = 12 * 60;
            yield return FrameTime("meydan");
            // Satılık levhası ve satın alma sayfası.
            Look(M(-1.2f, 1.62f, 2.0f), M(-1.2f, 1.7f, 0));
            yield return null;
            yield return null;
            var sale = HouseInteraction.Instance.Aimed();
            Check(sale, "satılık levhası görülüyor: " + (sale ? sale.CurrentPrompt : "yok"));
            data.money = 700000;
            if (sale) sale.Use();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("q_satilik");
            ui.CloseCareerPage();
            // Yürüyüş: durağın önünden kapıya kadar engelsiz gidilir.
            HouseMode.Walker.TeleportView(M(-4.4f, 1.62f, 30.6f), new Vector3(4, 176, 0));
            yield return null;
            foreach (var (x, z) in new[] { (-3f, 24f), (-.8f, 14f), (3.4f, 8f), (4.5f, 2.4f) }) yield return WalkAt(M(x, 0, z), 14);
            var end = HouseMode.Walker.transform.localPosition - Meydan.Offset;
            Check(Mathf.Abs(end.x - 4.5f) < .6f && Mathf.Abs(end.z - 2.4f) < .6f, $"meydandan kapıya yüründü {end}");
        }

        static IEnumerator CafeRounds(string n, Venue v)
        {
            var data = CareerMode.State.Data;
            float s = v.Shop.Split, r = v.Shop.Right;
            data.minute = 13 * 60;
            yield return View(n + "0_cephe", O(-2.5f, 1.65f, 12.4f), O(-.3f, 2.4f, 0));
            yield return View(n + "1_kapi", O(3.0f, 1.62f, 8.6f), O(4.5f, 1.8f, 0));
            yield return View(n + "2_giris", O(4.55f, 1.62f, -1.0f), O(-3.5f, 1.1f, -8));
            yield return View(n + "3_salon", O(-5.8f, 1.68f, -1.0f), O(4.5f, 1.0f, -8.4f));
            yield return View(n + "4_tezgah", O(-1.6f, 1.62f, -5.4f), O(-1.8f, 1.3f, -11));
            yield return View(n + "5_mutfak", O(2.6f, 1.62f, -9.7f), O(2.7f, 1.1f, -11.6f));
            yield return View(n + "5_mutfak_on", O(2.6f, 1.62f, -5.6f), O(2.8f, 1.1f, -9.4f));
            yield return View(n + "6_tezgah_ici", O(5.4f, 1.65f, -9.7f), O(-4, 1.0f, -9.7f));
            yield return View(n + "7_kitaplik", O(-3.4f, 1.62f, -5.6f), O(-6.4f, 1.3f, -7.3f));
            if (v.Grown(0))
            {
                yield return View(n + "8_bahce", O(-6.2f, 1.62f, 7.9f), O(1.2f, .9f, 2.2f));
                yield return View(n + "8_bahce_ic", O(4.5f, 1.62f, .9f), O(-3.5f, .9f, 4.2f));
            }
            if (v.Grown(1))
            {
                yield return View(n + "9_merdiven", O(4.0f, 1.62f, -2.2f), O(6.2f, 1.6f, -5.5f));
                yield return View(n + "9_teras", O(-5.4f, 5.12f, -10.2f), O(3.0f, 4.3f, -2));
                yield return View(n + "9_teras_kule", O(-1.0f, 5.12f, -2.0f), O(5.6f, 4.8f, -7.5f));
                yield return View(n + "9_teras_manzara", O(.6f, 5.12f, -3.4f), O(-4, 5.4f, 14));
            }
            if (v.HasDen)
            {
                own.Bookcase.Snap(true);
                yield return View(n + "k0_acik", O(-3.8f, 1.62f, -6.6f), O(-7.1f, 1.2f, -7.4f));
                yield return View(n + "k1_merdiven", O(-7.13f, 1.4f, -6.9f), O(-7.13f, -2.2f, -1.2f));
                yield return View(n + "k2_mahzen", O(-6.0f, -1.88f, -1.3f), O(2.5f, -2.9f, -7.5f));
                yield return View(n + "k3_mahzen", O(5.8f, -1.88f, -10.8f), O(-3.0f, -2.7f, -3.5f));
                yield return View(n + "k4_kasa", O(1.6f, -1.88f, -8.4f), O(5.6f, -2.3f, -11));
                yield return View(n + "k5_kol", O(-5.0f, -1.88f, -1.7f), O(-6.3f, -2.1f, -1.62f));
                own.Bookcase.Snap(false);
            }
            data.minute = 21.5f * 60;
            yield return View(n + "n0_gece", O(-2.5f, 1.65f, 12.4f), O(-.3f, 2.4f, 0));
            yield return View(n + "n1_gece_ic", O(4.55f, 1.62f, -1.0f), O(-3.5f, 1.1f, -8));
            if (v.Grown(0)) yield return View(n + "n2_bahce", O(-6.2f, 1.62f, 7.9f), O(1.2f, .9f, 2.2f));
            if (v.Grown(1)) yield return View(n + "n3_teras", O(-5.4f, 5.12f, -10.2f), O(3.0f, 4.3f, -2));
            yield return View(n + "n4_uzak", M(-4.4f, 1.62f, 26), M(0, 2.6f, 0));
            yield return FrameTime("kahvehane " + n);
        }

        static void Crew(Venue v, bool den = false)
        {
            Employ(v, (StaffJob.Hearth, 5, 3), (StaffJob.Waiter, 5, 4), (StaffJob.Waiter, 4, 3), (StaffJob.Cook, 4, 3), (StaffJob.Cashier, 3, 3), (StaffJob.Cleaner, 3, 3));
            if (den) Employ(v, (StaffJob.Dealer, 4, 4), (StaffJob.Dealer, 4, 3), (StaffJob.Dealer, 3, 3), (StaffJob.Lookout, 4, 3));
        }

        // Akşam: maç yayını, bahçe ve teras dolu, ünlü geliyor.
        static IEnumerator CafeEvening()
        {
            var data = CareerMode.State.Data;
            data.minute = 18.5f * 60;
            var v = BuyCafe((1 << 14) - 1, 3);
            Furnish(v, 7, 6, 5);
            v.D.decor.style[(int)DecorFace.Uniform] = 1;
            Crew(v);
            v.D.rating = 90;
            Runner.Venues.Rebuilt(v);
            own = OwnShop.Current;
            Look(O(4.55f, 1.62f, -1.0f), O(-3.5f, 1.1f, -8));
            yield return new WaitForSeconds(.5f);
            Check(v.Flip(out var why), "açıldı " + why);
            MatchDay late = default;
            foreach (var m in MatchDay.From(data.day, 1)) if (m.Minute > 19 * 60) late = m;
            Check(v.BuyRight(late.Id, out why), $"yayın alındı {late.Title} {why}");
            v.ExpectStar(1);
            v.D.starAt = data.day * 1440f + late.Minute + 58; // golden sonra gelsin
            yield return View("r0_duyuru", O(3.2f, 1.62f, -4.2f), O(1.9f, 1.9f, -9));
            data.minute = late.Minute + 6;
            yield return new WaitForSeconds(9);
            Check(v.Airing != null, "maç yayında");
            Debug.Log($"OKEY kariyer akşam grup={v.Parties.Count} masa={v.TableCount} çekim={v.NightPull:F2}");
            yield return View("r1_mac", O(3.6f, 1.62f, -2.8f), O(.6f, 1.6f, -9));
            yield return View("r2_salon", O(4.55f, 1.62f, -1.0f), O(-3.5f, 1.1f, -8));
            yield return View("r3_salon", O(-5.8f, 1.72f, -1.0f), O(4.5f, 1.0f, -8.4f));
            yield return View("r4_bahce", O(-6.2f, 1.62f, 7.9f), O(1.2f, .9f, 2.2f));
            yield return View("r5_bahce", O(6.2f, 1.72f, 1.2f), O(-3.5f, .8f, 4.4f));
            yield return View("r6_teras", O(-5.4f, 5.12f, -10.2f), O(3.0f, 4.3f, -2));
            Time.timeScale = 4;
            int goals = v.GoalsHome + v.GoalsAway;
            Look(O(3.6f, 1.62f, -2.8f), O(.6f, 1.6f, -9));
            yield return Until(() => v.GoalsHome + v.GoalsAway > goals, 40);
            Time.timeScale = 1;
            yield return new WaitForSeconds(.6f);
            Check(v.GoalsHome + v.GoalsAway > goals, $"gol oldu {v.GoalsHome}-{v.GoalsAway}");
            yield return Shot("r7_gol");
            yield return View("r7_sevinc", O(1.4f, 1.62f, -7.4f), O(-1.5f, 1.1f, -3.0f));
            Time.timeScale = 4;
            yield return Until(() => v.StarInside, 60);
            Time.timeScale = 1;
            Check(v.StarInside, "ünlü geldi");
            yield return new WaitForSeconds(8);
            foreach (var p in v.Parties)
                if (p.Star >= 0)
                {
                    var i = p.Table.Item;
                    var eye = new Vector3(i.x, 0, i.z) + Quaternion.Euler(0, i.yaw + 30, 0) * new Vector3(0, 0, 1.9f);
                    float y = DecorPlan.Height(i.level);
                    yield return View("r8_unlu", O(eye.x, y + 1.62f, eye.z), O(i.x, y + 1.0f, i.z));
                }
            foreach (var h in own.Life.Workers)
            {
                var side = HouseMode.Root.InverseTransformPoint(h.position + h.rotation * new Vector3(.7f, 1.35f, 1.5f));
                yield return View("r9_" + h.name + own.Life.Workers.IndexOf(h), side, HouseMode.Root.InverseTransformPoint(h.position + Vector3.up * 1.0f));
            }
            yield return FrameTime("kahvehane dolu");
        }

        // Gizli kat: kitaplık, oyuncular, kol, baskın.
        static IEnumerator CafeDen()
        {
            var data = CareerMode.State.Data;
            data.minute = 20.5f * 60;
            var v = BuyCafe((1 << 14) - 1, 7);
            Furnish(v, 6, 4, 3);
            Gamble(v);
            Crew(v, true);
            v.D.rating = 90;
            Runner.Venues.Rebuilt(v);
            own = OwnShop.Current;
            var den = own.GetComponent<OwnDen>();
            Look(O(-5.4f, 1.62f, -7.3f), O(-7.4f, 1.35f, -7.3f));
            yield return new WaitForSeconds(.5f);
            Check(v.DenTables >= 5, $"kumar masası={v.DenTables}");
            Check(v.Flip(out var why), "açıldı " + why);
            Check(v.SwitchDen(true, out why), "gizli kat açıldı " + why);
            yield return null;
            yield return null;
            var book = HouseInteraction.Instance.Aimed();
            Check(book, "kitaplık bakınca seçiliyor: " + (book ? book.CurrentPrompt : "yok"));
            if (book) book.Use();
            yield return new WaitForSeconds(1.6f);
            Check(own.Bookcase.Open, "kitaplık açıldı");
            yield return Shot("s0_kitaplik");
            // Yürüyerek inilir.
            foreach (var (x, z) in new[] { (-5.6f, -7.3f), (-7.13f, -7.3f), (-7.13f, -4.2f), (-7.13f, -1.0f), (-5.4f, -1.1f) })
            {
                yield return WalkAt(O(x, 0, z), 9);
            }
            var at = own.Local(HouseMode.Walker.transform.localPosition);
            Check(at.y < -2.5f, $"merdivenden inildi {at}");
            yield return new WaitForSeconds(3);
            Check(den.Players > 6 && den.Dealers >= 3, $"oyuncu={den.Players} krupiye={den.Dealers} beklenen={v.DenGuests}/{v.DenServed}");
            yield return View("s1_mahzen", O(-6.0f, -1.88f, -1.3f), O(2.5f, -2.9f, -7.5f));
            yield return View("s2_mahzen", O(5.8f, -1.88f, -10.8f), O(-3.0f, -2.7f, -3.5f));
            int n = 0;
            foreach (var b in own.Bodies)
                if (DecorShop.IsGamble(b.Item.id) && n < 5)
                {
                    var from = b.transform.TransformPoint(new Vector3(1.5f, 1.72f, -2.2f));
                    yield return View($"s3_masa{b.Item.id}_{n++}", HouseMode.Root.InverseTransformPoint(from), HouseMode.Root.InverseTransformPoint(b.transform.TransformPoint(new Vector3(0, .9f, .1f))));
                }
            foreach (var b in own.Bodies)
                if (b.transform.Find("Masa/SayıTabelası") is { } board)
                {
                    yield return View("s3_pano", HouseMode.Root.InverseTransformPoint(board.TransformPoint(new Vector3(.3f, .75f, 1.5f))), HouseMode.Root.InverseTransformPoint(board.TransformPoint(new Vector3(0, .55f, 0))));
                    break;
                }
            yield return FrameTime("gizli kat");
            // Kol: masalar okey masasına döner.
            var box = den.Handle;
            var stand = O(-5.0f, -1.88f, -1.62f);
            Look(stand, HouseMode.Root.InverseTransformPoint(box.position + box.forward * .09f));
            yield return null;
            yield return null;
            var lever = HouseInteraction.Instance.Aimed();
            Check(lever && lever.CurrentPrompt.StartsWith("Masaları"), "kol görülüyor: " + (lever ? lever.CurrentPrompt : "yok"));
            v.PlanRaid(12);
            yield return Until(() => v.RaidComing, 30);
            Check(v.RaidComing, $"baskın haberi, {v.RaidIn:F1} dk");
            yield return new WaitForSeconds(.4f);
            yield return Shot("s4_alarm");
            if (lever) lever.Use();
            yield return new WaitForSeconds(.35f);
            yield return Shot("s5_donuyor");
            yield return new WaitForSeconds(1);
            Check(v.D.denHidden && den.Covered, "masalar gizlendi");
            yield return View("s6_okey", O(-6.0f, -1.88f, -1.3f), O(2.5f, -2.9f, -7.5f));
            n = 0;
            foreach (var b in own.Bodies)
                if (DecorShop.IsGamble(b.Item.id) && n < 4)
                    yield return View($"s6_masa{b.Item.id}_{n++}", HouseMode.Root.InverseTransformPoint(b.transform.TransformPoint(new Vector3(1.4f, 1.72f, -1.9f))), HouseMode.Root.InverseTransformPoint(b.transform.TransformPoint(new Vector3(0, .85f, 0))));
            Look(O(-2.6f, -1.88f, -1.6f), O(-7, -2.2f, -1.2f));
            Time.timeScale = 2;
            yield return Until(() => v.Raided, 40);
            Time.timeScale = 1;
            Check(v.Raided && den.Officers == 3, $"polis aşağıda, {den.Officers} kişi");
            yield return new WaitForSeconds(2.5f);
            yield return Shot("s7_polis");
            yield return View("s8_polis", O(-4.2f, -1.88f, -2.9f), O(-5.9f, -2.3f, -1.1f));
            long money = data.money;
            yield return Until(() => !v.Raided, 40);
            Check(!v.DenShut && data.money >= money, "bir şey bulamadılar");
            Time.timeScale = 4;
            yield return Until(() => den.Officers == 0, 25);
            Time.timeScale = 1;
            Check(den.Officers == 0, "polis gitti");
            v.HideDen(false);
            // Gözcü.
            yield return View("s9_gozcu", O(-6.0f, 1.62f, 3.0f), O(-7.5f, 1.2f, .7f));
        }

        // Turnuva: duyuru, tablo, maça oturma, tur atlama.
        static IEnumerator CafeCup()
        {
            var data = CareerMode.State.Data;
            data.minute = 17 * 60;
            var v = BuyCafe((1 << 14) - 1, 3);
            Furnish(v, 6, 4, 3);
            Crew(v);
            v.D.rating = 80;
            Runner.Venues.Rebuilt(v);
            own = OwnShop.Current;
            var ui = Bootstrap.Current.UI;
            Look(O(4.55f, 1.62f, -1.6f), O(-3.5f, 1.1f, -8));
            yield return new WaitForSeconds(.4f);
            v.Flip(out _);
            Check(v.PlanCup(RoomRules.Tavla, 1000, 5000, true, out var why), "turnuva duyuruldu " + why);
            yield return View("t0_levha", O(2.4f, 1.62f, 3.0f), O(3.0f, 1.6f, 0));
            data.minute = 20 * 60 + 2;
            Look(O(4.55f, 1.62f, -1.6f), O(-3.5f, 1.1f, -8));
            yield return new WaitForSeconds(3);
            Check(v.CupReady, $"ilk maç hazır, rakip {v.CupRival}");
            var spare = new List<VenueTable>(v.Tables).Find(t => t.Guests == null);
            Check(spare != null, "maç için boş masa var");
            var body = own.Bodies.Find(b => b.Item == spare?.Item);
            ui.OwnGames(body);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("t1_oyun_kur");
            ui.CloseCareerPage();
            long money = data.money;
            Runner.Venues.DealCup(body);
            yield return Until(() => CareerMode.AtTable && !Runner.Busy, 25);
            yield return new WaitForSecondsRealtime(3);
            Check(CareerMode.AtTable && Runner.CupTable, "turnuva maçına oturuldu");
            yield return Shot("t2_masada");
            Bootstrap.Current.Leave();
            yield return Until(() => !CareerMode.AtTable && !Runner.Busy, 20);
            yield return new WaitForSecondsRealtime(1);
            yield return Shot("t3_kalkti");
            Check(!CareerMode.AtTable && !Runner.CupTable && !v.CupReady && v.Cup.mine < 0, "maçı bırakan hükmen elendi");
            Check(data.money == money, $"turnuvada bahis yok ({data.money - money})");
            data.minute += 45;
            yield return new WaitForSeconds(2);
            Check(v.Cup.round >= 1, "tur ilerledi: " + v.Cup.round);
            data.minute += 45;
            yield return new WaitForSeconds(2);
            data.minute += 45;
            yield return new WaitForSeconds(2);
            Check(v.Cup.over, "kupa verildi: " + (v.Cup.wins[6] >= 0 ? v.Cup.names[v.Cup.wins[6]] : "?"));
            yield return Shot("t4_kupa");
        }

        static IEnumerator CafeGoods()
        {
            var v = BuyCafe((1 << 14) - 1, 7);
            v.D.decor.items.Clear();
            Runner.Venues.Rebuilt(v);
            own = OwnShop.Current;
            var stand = Shapes.Root(own.transform, "Sergi");
            for (int id = 35; id < DecorShop.Items.Length; id++)
            {
                foreach (Transform t in stand) Object.Destroy(t.gameObject);
                var good = DecorShop.Items[id];
                bool wall = good.Mount == DecorMount.Wall, table = DecorShop.IsGamble(id);
                for (int k = 0; k < (wall ? 6 : 1); k++)
                {
                    var body = DecorBody.Make(stand, new DecorItem { id = id, style = wall ? k : 0, hue = -1, hue2 = -1 });
                    body.transform.localPosition = wall ? new(-1.4f + k % 3 * .7f, 1.75f - k / 3 * .75f, -4) : new(-.7f, 0, -4);
                    body.transform.localRotation = Quaternion.Euler(0, wall ? 180 : table ? 0 : 160, 0);
                }
                yield return View($"u{id}_esya", O(wall ? -.7f : 1.0f, table ? 2.3f : 1.65f, table ? -6.9f : wall ? -5.9f : -6.4f), O(-.7f, wall ? 1.4f : table ? .7f : 1.05f, -4));
            }
            foreach (Transform t in stand) Object.Destroy(t.gameObject);
            Shapes.Box(stand, new(-.7f, .96f, -4), new(1.3f, .04f, .9f), 0x5a3820);
            for (int level = 2; level >= 0; level--)
            {
                foreach (Transform t in stand) if (t.name != "Kutu" && t.GetSiblingIndex() > 0) Object.Destroy(t.gameObject);
                for (int i = 16; i < VenueMenu.Count; i++) VenueProps.Put(i, level, stand, new(-.7f - .42f + (i - 16) % 3 * .42f, .98f, -4.28f + (i - 16) / 3 * .28f), 180);
                yield return View($"v{level}_menu", O(-.7f, 1.72f, -4.95f), O(-.7f, .98f, -4.02f));
            }
            for (int i = 16; i < VenueMenu.Count; i++)
            {
                var p = new Vector3(-.7f - .42f + (i - 16) % 3 * .42f, .98f, -4.28f + (i - 16) / 3 * .28f);
                foreach (Transform t in stand) if (t.GetSiblingIndex() > 0) Object.Destroy(t.gameObject);
                VenueProps.Put(i, 2, stand, p, 180);
                yield return View($"w{i}_yakin", O(p.x + .05f, 1.36f, p.z - .34f), O(p.x, p.y + .02f, p.z));
            }
        }

        // Semte hiç gitmeden sahip olunan kahvehane: kendi başına döner, gidince yeni hâliyle kurulur.
        static IEnumerator FarCafe()
        {
            var data = CareerMode.State.Data;
            var s = CareerMode.State;
            data.money = 3500000;
            data.phone.model = PhoneShop.Models.Length - 1;
            var v = s.BuyVenue(VenueKind.Kahvehane, 0, 1, out var why);
            Check(v != null, "uzaktan alındı " + why);
            v.D.gear = (1 << 14) - 1;
            v.D.grown = 7;
            for (int i = 0; i < v.D.stock.Length; i++) v.D.stock[i] = 200;
            Crew(v);
            Runner.Venues.Rebuilt(v);
            Check(OwnShop.Current == null || OwnShop.Current.V != v, "semti kurulmadan dükkân kurulmaz");
            Check(v.Flip(out why), "uzaktan açıldı " + why);
            Time.timeScale = 4;
            yield return new WaitForSeconds(160); // ölçekli süre: seksen oyun dakikası
            Time.timeScale = 1;
            Check(v.D.today.served > 5, $"sen yokken satış var: {v.D.today.served}, kasa {v.D.till}");
            yield return Arrive(CareerPlace.Meydan);
            own = OwnShop.Current;
            Check(own && own.V == v && own.Garden && own.Terrace && own.Den, "gidince büyümüş hâliyle kuruldu");
            yield return new WaitForSeconds(3);
            yield return View("x0_kapi", O(3.0f, 1.62f, 8.6f), O(4.5f, 1.8f, 0));
            yield return View("x1_salon", O(4.55f, 1.62f, -1.0f), O(-3.5f, 1.1f, -8));
            yield return Arrive(CareerPlace.Home);
            Check(OwnShop.Current == null || OwnShop.Current.V != v, "evde kahvehane görünmez");
            yield return new WaitForSeconds(1);
            yield return Shot("x2_ev");
            yield return Arrive(CareerPlace.Meydan);
            Check(OwnShop.Current && OwnShop.Current.V == v, "geri dönüldü");
        }
    }
}
