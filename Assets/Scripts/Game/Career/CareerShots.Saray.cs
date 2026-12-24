using System.Collections;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Fener Burnu ve kendi kumarhanemiz. saray:0 burun ve mühürlü saray, 1 yalın saray, 2 VIP-asma kat-sahne ve eşya.
    internal static partial class CareerShots
    {
        static Vector3 F(float x, float y, float z) => Fener.Offset + new Vector3(x, y, z);
        static Palace palace;

        static Venue BuyPalace(int gear, int grown)
        {
            var s = CareerMode.State;
            s.Data.money = 12000000;
            s.Data.phone.model = PhoneShop.Models.Length - 1;
            var v = Runner.Venues.Grant(VenueKind.Kumarhane, 0, 0, out var why);
            Check(v != null, "kumarhane alındı " + why);
            v.D.gear = gear;
            for (int i = 0; i < 3; i++) if ((grown >> i & 1) != 0) Check(v.Grow(i, out why), $"{v.Spec.Grow[i].name} yapıldı {why}");
            s.Data.money = 7000000;
            Runner.Venues.Rebuilt(v);
            palace = Palace.Current;
            return v;
        }

        static IEnumerator Saray()
        {
            var data = CareerMode.State.Data;
            data.minute = 15 * 60;
            bool Pick(int n) => picks == null || System.Array.IndexOf(picks, n) >= 0;
            if (Pick(0)) { yield return CapeTour(); yield break; }
            yield return Arrive(CareerPlace.Fener);
            if (Pick(1)) { BuyPalace(0, 0); yield return PalaceRounds("s", false); }
            else if (Pick(2)) { BuyPalace((1 << 19) - 1, 7); yield return PalaceRounds("t", true); }
            else if (Pick(3)) yield return PalaceCrowd();
            else if (Pick(4)) yield return PalaceShows();
            else if (Pick(5)) yield return PalaceNight();
            else if (Pick(6)) yield return PalaceCroupier();
            else if (Pick(7)) yield return LastNight();
            else if (Pick(8)) yield return PalacePages();
        }

        // Büyük final: üç mekân da alınır, uçuş, fişekler ve puan kartı.
        static IEnumerator LastNight()
        {
            var s = CareerMode.State;
            s.Data.money = 60000000;
            s.Data.phone.model = PhoneShop.Models.Length - 1;
            foreach (var kind in new[] { VenueKind.Kiraathane, VenueKind.Kahvehane, VenueKind.Kumarhane })
            {
                var v = Runner.Venues.Grant(kind, 0, 0, out var why);
                Check(v != null, $"{kind} alındı {why}");
                v.D.earned = 84000 * (1 + (int)kind * 7);
                v.D.boughtDay = 6 + (int)kind * 9;
            }
            s.Data.day = 31;
            s.Data.games = 214;
            s.Data.wins = 131;
            s.Data.minute = 14 * 60;
            Runner.Sky.Snap(s.Data.minute);
            Check(s.FinaleReady, "final hazır");
            int fame = s.Fame;
            Bootstrap.Current.UI.ShowIncomingMessageNotice(new FriendMessage { peerId = "deneme", senderName = "Deneme", text = "Merhaba", incoming = true });
            Check(Bootstrap.Current.UI.NoticeShown, "arkadaş mesajı göründü");
            Runner.Finale();
            yield return null;
            var f = GrandFinale.Current;
            Check(f, "final başladı");
            string[] names = { "ev", "meydan", "saray", "kutlama", "puan" };
            var taken = new int[5];
            float next = 0, until = Time.realtimeSinceStartup + 110;
            while (GrandFinale.Current && taken[4] < 5 && Time.realtimeSinceStartup < until)
            {
                yield return null;
                if (Time.realtimeSinceStartup < next || f.Chapter < 0) continue;
                next = Time.realtimeSinceStartup + (f.Chapter == 4 ? 1.1f : 1.7f);
                yield return Shot($"w{f.Chapter}_{names[f.Chapter]}{taken[f.Chapter]++}");
                if (f.Chapter == 3 && taken[3] == 3) yield return FrameTime("final");
            }
            Check(!Bootstrap.Current.UI.NoticeShown, "arkadaş mesajı finali bölmedi");
            Check(f && f.Chapter == 4 && f.Sky.Burst > 12, "fişekler patladı, puan kartı geldi");
            Check(s.Fame >= fame + 100 && !s.FinaleReady && s.Free, "ün eklendi, borç kalmadı");
            f.Close();
            for (int i = 0; i < 400 && GrandFinale.Current; i++) yield return null;
            Check(!GrandFinale.Current && !Runner.Busy && !HouseHud.Paused && HouseMode.Walker.enabled, "oyun sürüyor");
            yield return new WaitForSeconds(1);
            yield return Shot("w5_devam");
            float was = s.Data.minute;
            yield return new WaitForSeconds(2);
            Check(s.Data.minute > was, "saat akıyor");
            Check(Bootstrap.Current.UI.NoticeShown, "mesaj final bitince göründü");
            yield return new WaitForSecondsRealtime(6);
            Check(!Bootstrap.Current.UI.NoticeShown, "mesaj kutusu kendiliğinden kapandı");
        }

        static IEnumerator PalacePages()
        {
            CareerMode.State.Data.money = 9000000;
            CareerMode.State.Data.phone.model = PhoneShop.Models.Length - 1;
            Runner.Ui.VenueBuyPanel(VenueKind.Kumarhane, 0, 0);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("h_satilik");
            Runner.Ui.CloseCareerPage();
            var v = BusyPalace(21);
            v.H.broken = 2;
            yield return new WaitForSeconds(4);
            yield return Shot("h_kose");
            yield return Runner.Phone.PalaceParade(Shot, v);
        }

        // Kadrosu tam, salonu dolu bir gece.
        static Venue BusyPalace(float hour, float full = .85f)
        {
            var v = BuyPalace((1 << 19) - 1, 7);
            int face = 5;
            foreach (var (job, n) in new[] { (StaffJob.Dealer, 7), (StaffJob.Waiter, 3), (StaffJob.Cashier, 2), (StaffJob.Guard, 3), (StaffJob.Eye, 1), (StaffJob.Host, 1), (StaffJob.Cleaner, 2), (StaffJob.Manager, 1) })
                for (int i = 0; i < n; i++)
                {
                    var w = new WorkerData { name = new[] { "Selim", "Aylin", "Murat", "Derya", "Cem", "Pelin", "Hakan" }[i % 7] + " " + VenueStaff.JobNames[(int)job][0] + ".", job = (int)job, speed = 4, smile = 4, wage = 900, face = face += 7 };
                    v.D.pool.Add(w);
                    Check(v.Hire(w, out var why), $"{w.name} işe alındı {why}");
                }
            v.D.rating = 72;
            v.H.comps = 2;
            Runner.Venues.Rebuilt(v);
            CareerMode.State.Data.minute = hour * 60;
            v.D.clock = CareerMode.State.Data.day * 1440 + hour * 60;
            v.D.open = true;
            v.H.guests = v.HouseRoom * full;
            Runner.Sky.Snap(CareerMode.State.Data.minute);
            return v;
        }

        static IEnumerator PalaceCrowd()
        {
            var v = BusyPalace(21);
            var life = palace.Life;
            Look(F(0, 1.62f, -1.2f), F(0, 2.4f, -14));
            yield return new WaitForSeconds(5);
            Debug.Log($"OKEY kariyer saray misafir={v.Guests} masada={v.TablePlayers} makinede={v.SlotPlayers} görünen={life.Seated} dolaşan={life.Roaming}");
            Check(life.Seated > 25, "salon doldu");
            var bj = palace.Bodies.Find(b => b.Item.id == DecorShop.Blackjack);
            var slot = palace.Bodies.Find(b => DecorShop.IsMachine(b.Item.id));
            Vector3 By(DecorBody b, float x, float y, float z) => F(0, 0, 0) + b.transform.localPosition + b.transform.localRotation * new Vector3(x, y, z);
            foreach (var (n, from, to) in new (string, Vector3, Vector3)[]
            {
                ("salon", F(0, 1.62f, -1.2f), F(0, 2.0f, -14)), ("sol", F(-3.0f, 1.62f, -5.5f), F(-9, 1.0f, -12)), ("sag", F(3.0f, 1.62f, -5.5f), F(9, 1.0f, -12)),
                ("masa", By(bj, 1.9f, 1.62f, 1.7f), By(bj, 0, .9f, -.6f)), ("masa_on", By(bj, .3f, 1.62f, 2.3f), By(bj, 0, .95f, -.9f)), ("masa_arka", By(bj, -1.6f, 1.62f, -2.6f), By(bj, 0, 1.1f, .4f)),
                ("makine", By(slot, 1.6f, 1.62f, 1.9f), By(slot, 0, 1.1f, .4f)), ("bar", F(10.6f, 1.62f, -9.8f), F(15, 1.2f, -14.4f)), ("vezne", F(9.0f, 1.62f, -8.6f), F(14, 1.4f, -4.4f)),
                ("kamera_oda", F(-11.4f, 1.62f, -3.9f), F(-15.2f, 1.6f, -.6f)), ("vip", F(-18.6f, 1.62f, -14.5f), F(-25, 1.1f, -14)), ("asma", F(12.6f, Palace.Up + 1.62f, -4.6f), F(13.2f, Palace.Up + .9f, -14)),
                ("yukaridan", F(-9.2f, Palace.Up + 1.7f, -3.2f), F(3, .4f, -15)), ("kapi_ic", F(1.2f, 1.62f, -7.4f), F(-.6f, 1.2f, 0)), ("kapi_dis", F(4.4f, 1.62f, 8.2f), F(0, 1.4f, 0))
            })
            {
                Look(from, to);
                yield return new WaitForSeconds(1.4f);
                yield return View("k_" + n, from, to);
            }
            for (int i = 0; i < 4; i++) { yield return new WaitForSeconds(3); yield return View("k_yuruyen" + i, F(3.4f, 1.62f, -9.4f), F(-1.5f, 1.0f, -2)); }
            Look(F(0, 1.62f, -1.2f), F(0, 2.0f, -14));
            yield return new WaitForSeconds(2);
            yield return FrameTime("saray_kalabalik");
            Look(F(-9.2f, Palace.Up + 1.7f, -3.2f), F(3, .4f, -15));
            yield return new WaitForSeconds(2);
            yield return FrameTime("saray_ustten");
            // Kapanınca herkes çıkar.
            v.D.open = false;
            yield return new WaitForSeconds(14);
            Debug.Log($"OKEY kariyer saray kapandı görünen={life.Seated} dolaşan={life.Roaming}");
            yield return View("k_kapandi", F(0, 1.62f, -1.2f), F(0, 2.0f, -14));
        }

        static IEnumerator PalaceShows()
        {
            var v = BusyPalace(21.2f);
            Look(F(0, 1.62f, -19.5f), F(0, 2.6f, -30));
            yield return new WaitForSeconds(3);
            yield return View("g_perde", F(0, 1.62f, -19.5f), F(0, 2.9f, -30));
            for (int act = 0; act < 5; act++)
            {
                CareerMode.State.Data.minute = 21.2f * 60;
                v.D.clock = CareerMode.State.Data.day * 1440 + 21.2f * 60;
                v.H.act = act;
                v.H.actDay = CareerMode.State.Data.day;
                yield return new WaitForSeconds(6.5f);
                Check(palace.Show.Playing && palace.Show.Act == act, $"sahnede {HouseAct.All[act].Name}");
                foreach (float wait in act == 1 ? new[] { 1f, 8.5f, 11.5f } : act == 3 ? new[] { 1f, 5f, 6.5f } : act == 4 ? new[] { 1f, 19.5f } : new[] { 1f })
                {
                    yield return new WaitForSeconds(wait);
                    yield return View($"g{act}_{wait:0}_salon", F(0, 1.62f, -19.5f), F(0, 2.9f, -30));
                    yield return View($"g{act}_{wait:0}_yakin", F(2.4f, 2.1f, -24.6f), F(-.3f, 2.0f, -29.6f));
                }
                if (act == 4) { Look(F(0, 1.62f, -14.5f), F(0, 2.6f, -30)); yield return FrameTime("saray_gosteri"); yield return View("g_uzak", F(-6, Palace.Up + 1.7f, -3.2f), F(0, 2.4f, -30)); }
            }
            v.H.act = -1;
            yield return new WaitForSeconds(6);
            Check(!palace.Show.Playing, "gösteri bitti");
            yield return View("g_bitti", F(0, 1.62f, -19.5f), F(0, 2.9f, -30));
        }

        static IEnumerator PalaceNight()
        {
            var v = BusyPalace(20);
            var work = Runner.Venues.Work;
            var life = palace.Life;
            // Denemede olayların sırası elde tutulur.
            void Quiet() { v.H.cheatStep = 0; v.H.robStep = 0; v.H.auditStep = 0; if (v.H.vipStep == Venue.VipTold) v.H.vipStep = 0; }
            Quiet();
            Look(F(-12.0f, 1.62f, -3.6f), F(-14.4f, 1.7f, -.6f));
            yield return new WaitForSeconds(4);
            // Hileci ve kameralar.
            v.PlanCheat(.2f);
            for (int i = 0; i < 40 && !v.Cheating; i++) yield return new WaitForSeconds(.25f);
            Check(v.Cheating, "hileci masada");
            work.OpenWatch();
            Check(work.Watch, "kameralar açıldı");
            work.Watch.Scripted = true;
            yield return new WaitForSeconds(1.2f);
            yield return Shot("n_kamera0");
            int cam = 0;
            for (int i = 0; i < work.Watch.All.Count; i++) if (work.Watch.All[i].Table == v.CheatTable) cam = i;
            work.Watch.Go(cam);
            yield return new WaitForSeconds(2);
            Check(life.CheaterHead != null, "hileci kamerada görünüyor");
            for (int i = 0; i < 6; i++)
            {
                if (life.CheaterHead is { } head) Check(i > 0 || work.Watch.Hover(work.Watch.Where(head + Vector3.down * .15f)), "hileci işaretlendi");
                yield return Shot("n_hileci" + i);
                yield return new WaitForSeconds(.9f);
            }
            if (life.CheaterHead is { } h) work.Watch.Hover(work.Watch.Where(h + Vector3.down * .15f));
            work.Watch.Ask();
            yield return null;
            yield return Shot("n_suclama");
            var (table, seat) = (v.CheatTable, v.CheatSeat);
            Check(work.Watch.Accuse(table, seat), "hileci yakalandı");
            yield return new WaitForSeconds(1.2f);
            yield return Shot("n_yakalandi");
            foreach (int k in new[] { 0, 1, 2, 3 }) { work.Watch.Go(work.Watch.All.Count - 1 - k); yield return new WaitForSeconds(1.0f); yield return Shot("n_kam_genel" + k); }
            work.Watch.Close();
            yield return null;
            Check(!HouseHud.Paused && !Runner.AtWork, "kameralardan kalkıldı");
            yield return View("n_duvar", F(-12.0f, 1.62f, -3.6f), F(-14.4f, 1.8f, -.4f));

            // Hatırlı misafir.
            Look(F(0, 1.62f, -8), F(0, 1.6f, 0));
            v.ExpectVip(1, CareerMode.State.Data.minute + .3f);
            for (int i = 0; i < 40 && !v.VipInside; i++) yield return new WaitForSeconds(.25f);
            Check(v.VipInside, "hatırlı misafir geldi");
            v.H.vipWishAt = v.D.clock;
            yield return new WaitForSeconds(2.5f);
            var spot = life.VipTable ? palace.transform.InverseTransformPoint(life.VipTable.transform.position) : Palace.VipMid;
            yield return View("n_vip", F(0, 0, 0) + spot + new Vector3(2.6f, 1.62f, 1.2f), F(0, 0, 0) + spot + new Vector3(0, 1.1f, -.4f));
            Check(v.VipSays != null, "misafirin isteği var");
            Runner.Ui.HouseVipPanel(v);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("n_vip_panel");
            Runner.Ui.CloseCareerPage();
            v.Offer(HouseVip.All[1].Likes[0]);
            v.H.vipEnd = v.D.clock;
            Quiet();

            // Büyük ikramiye.
            Look(F(-4, 1.62f, -20), F(-14, 1.4f, -16));
            yield return new WaitForSeconds(2);
            life.Jackpot();
            yield return new WaitForSeconds(1.0f);
            var rain = palace.Live.Find("Altın yağmuru");
            if (rain) yield return View("n_ikramiye", rain.position - HouseMode.Root.position + new Vector3(2.2f, -.3f, 2.4f), rain.position - HouseMode.Root.position + new Vector3(0, -.6f, 0));

            // Denetçi.
            v.PlanAudit(.1f);
            for (int i = 0; i < 40 && !v.Audited; i++) yield return new WaitForSeconds(.25f);
            Look(F(3.2f, 1.62f, -8.5f), F(0, 1.2f, -2));
            yield return new WaitForSeconds(9);
            yield return View("n_denetci", F(12.4f, 1.62f, -11.6f), F(12.6f, 1.2f, -5.4f));
            Runner.Ui.HouseAuditPanel(v);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("n_denetim_panel");
            Runner.Ui.CloseCareerPage();
            v.H.auditAt = v.D.clock;
            yield return new WaitForSeconds(1);
            Quiet();

            // Soygun: kasa kilitli, alarma basıldı.
            Look(F(2.4f, 1.62f, -2.2f), F(7.6f, 1.0f, 12));
            v.PlanRobbery(.1f);
            for (int i = 0; i < 40 && !v.RobberyComing; i++) yield return new WaitForSeconds(.25f);
            yield return new WaitForSeconds(.6f);
            yield return View("n_araba", F(1.6f, 1.62f, 4.4f), F(7.6f, .9f, 12.0f));
            Check(v.LockVault() && v.Alarm(), "kasa kilitlendi, alarma basıldı");
            v.H.robAt = v.D.clock + .3f;
            for (int i = 0; i < 40 && !v.Robbed; i++) yield return new WaitForSeconds(.25f);
            for (int i = 0; i < 7; i++) { yield return new WaitForSeconds(1.6f); yield return View("n_soygun" + i, i % 2 == 0 ? F(9.8f, 1.7f, -11.2f) : F(6.2f, 1.7f, -7.6f), F(12.2f, 1.1f, -5.8f)); }
            Check(life.Robbers == 3, "üç maskeli içeride");
            v.H.robAt = v.D.clock;
            for (int i = 0; i < 6; i++) { yield return new WaitForSeconds(1.5f); yield return View("n_polis" + i, i % 2 == 0 ? F(12.3f, 1.62f, -11.8f) : F(3.4f, 1.62f, -9.4f), i % 2 == 0 ? F(13.2f, 1.2f, -5.0f) : F(2.0f, 1.2f, -1.0f)); }
            // Polis üçünü de kordona kadar yürütür.
            for (int i = 0; i < 100 && life.Robbers + life.Officers > 0; i++) yield return new WaitForSeconds(.6f);
            Check(life.Robbers == 0 && life.Officers == 0, "polis hepsini götürdü");
            v.H.broken = 4;
            Look(F(-4, 1.62f, -20), F(-14, 1.4f, -16));
            yield return new WaitForSeconds(1);
            var last = palace.Bodies.FindLast(b => DecorShop.IsMachine(b.Item.id));
            yield return View("n_ariza", F(0, 0, 0) + last.transform.localPosition + last.transform.localRotation * new Vector3(.5f, 1.62f, 1.9f), F(0, 1.2f, 0) + last.transform.localPosition);
        }

        static IEnumerator PalaceCroupier()
        {
            var v = BusyPalace(21);
            var work = Runner.Venues.Work;
            v.H.cheatStep = v.H.robStep = v.H.auditStep = v.H.vipStep = 0;
            Look(F(0, 1.62f, -3), F(0, 1.4f, -12));
            yield return new WaitForSeconds(3);
            foreach (int id in new[] { DecorShop.Blackjack, DecorShop.Roulette, DecorShop.Wheel })
            {
                var body = palace.Bodies.Find(b => b.Item.id == id);
                if (!body) { Check(false, "masa yok " + id); continue; }
                long before = CareerMode.State.Money;
                work.OpenDeal(body);
                Check(work.Deal, "krupiyelik açıldı");
                var d = work.Deal;
                d.Scripted = true;
                yield return new WaitForSeconds(.9f);
                yield return Shot($"d{id}_dagitim");
                for (int round = 0; round < 6 && work.Deal; round++)
                {
                    for (int i = 0; i < 40 && !d.Ready; i++) yield return new WaitForSeconds(.2f);
                    yield return null;
                    if (round < 2) yield return Shot($"d{id}_el{round}");
                    while (d.Shift.Turn >= 0)
                    {
                        int turn = d.Shift.Turn, right = d.Shift.Seats[turn].Right;
                        d.Answer(round == 1 && turn == 2 ? right == 0 ? 1 : 0 : right);
                        yield return new WaitForSeconds(.12f);
                    }
                    if (round < 2) { yield return new WaitForSeconds(.4f); yield return Shot($"d{id}_odendi{round}"); }
                    yield return new WaitForSeconds(2.1f);
                }
                yield return new WaitForSeconds(.5f);
                yield return Shot($"d{id}_bitti");
                Check(d.Shift.Over && d.Shift.Wrong == 1 && d.Shift.Right == 23, $"vardiya doğru={d.Shift.Right} yanlış={d.Shift.Wrong}");
                Check(CareerMode.State.Money == before + d.Tips && d.Tips > 0, $"bahşiş cebe girdi {d.Tips}");
                d.Close();
                yield return null;
                Check(!HouseHud.Paused && !v.Dealing, "masadan kalkıldı");
                yield return new WaitForSeconds(.5f);
            }
        }

        static IEnumerator CapeTour()
        {
            var data = CareerMode.State.Data;
            yield return Arrive(CareerPlace.Fener);
            foreach (float hour in new[] { 12f, 18f, 22f })
            {
                data.minute = hour * 60;
                foreach (var (n, from, to) in new (string, Vector3, Vector3)[]
                {
                    ("varis", F(-9.6f, 1.62f, 27.6f), F(-2, 5, 0)), ("saray", F(0, 1.62f, 27.5f), F(0, 6, 0)), ("saray_yan", F(24, 1.62f, 20), F(0, 6, -4)), ("kapi", F(2.2f, 1.62f, 10.4f), F(0, 2.6f, 0)),
                    ("fiskiye", F(8, 1.62f, 24), F(0, 2.6f, 14)), ("kordon", F(6, 1.62f, 39), F(-32, 6, 52)), ("fener", F(-18, 1.62f, 40), F(-35, 10, 57)), ("liman", F(8, 1.62f, 40), F(26, 2.6f, 54)),
                    ("deniz", F(0, 1.62f, 41), F(-6, 5, 120)), ("cadde", F(-28, 1.62f, 29), F(10, 3, 32)), ("bati", F(-8, 1.62f, 20), F(-34, 3, 6)), ("dogu", F(8, 1.62f, 20), F(34, 3, 6)), ("kus", F(34, 26, 58), F(-4, 0, 6))
                }) yield return View($"f{hour:0}_{n}", from, to);
            }
            // Hız, oyuncunun durabildiği yerden ölçülür: kuşbakışı bütün şehri gördüğü için ağırdır, oyunda oraya çıkılmaz.
            yield return View("f22_hiz_varis", F(-9.6f, 1.62f, 27.6f), F(-2, 5, 0));
            yield return FrameTime("burun");
            yield return View("f22_hiz_cadde", F(-28, 1.62f, 29), F(10, 3, 32));
            yield return FrameTime("burun cadde");
        }

        static IEnumerator PalaceRounds(string tag, bool full)
        {
            var data = CareerMode.State.Data;
            foreach (float hour in full ? new[] { 21.5f } : new[] { 14f, 21.5f })
            {
                data.minute = hour * 60;
                yield return null;
                var list = new List<(string, Vector3, Vector3)>
                {
                    ("cephe", F(0, 1.62f, 26), F(0, 6, 0)), ("giris", F(1.4f, 1.62f, 5.2f), F(0, 2.4f, -6)), ("salon", F(0, 1.62f, -1.2f), F(0, 3.4f, -14)), ("kubbe", F(1.5f, 1.62f, -10.2f), F(0, 11, -14.6f)), ("havuz", F(3.6f, 1.62f, -9.2f), F(0, 1.2f, -13.5f)),
                    ("vezne", F(8.6f, 1.62f, -8.2f), F(14, 1.7f, -4)), ("vezne_ic", F(11.2f, 1.62f, -3.9f), F(16.4f, 1.4f, -1.6f)), ("kamera", F(-9.0f, 1.62f, -8), F(-14, 1.7f, -4)), ("kamera_ic", F(-12.0f, 1.62f, -3.4f), F(-15.4f, 1.6f, -.6f)),
                    ("bar", F(9.8f, 1.62f, -10.4f), F(16, 1.6f, -14.6f)), ("sol", F(-7.8f, 1.62f, -24), F(-13, 1.7f, -14)), ("sag", F(7.8f, 1.62f, -25), F(13, 2, -12)), ("arka", F(0, 1.62f, -18.6f), F(0, 3, -30)),
                    ("geri", F(2.6f, 1.62f, -24.6f), F(-1, 3.4f, -4)), ("yukari", F(7.8f, 1.62f, -20), F(-14, 6.4f, -12))
                };
                if (full) list.AddRange(new (string, Vector3, Vector3)[]
                {
                    ("merdiven", F(4.0f, 1.62f, -8.2f), F(8.8f, 2.6f, -8.6f)), ("balkon", F(13.6f, Palace.Up + 1.62f, -4), F(13, Palace.Up + 1.2f, -22)), ("kopru", F(0, Palace.Up + 1.62f, -2.4f), F(0, 3.4f, -16)),
                    ("vip", F(-18.4f, 1.62f, -14.5f), F(-26, 1.6f, -15)), ("vip2", F(-26.6f, 1.62f, -9.6f), F(-19, 1.6f, -18)), ("sahne", F(0, 1.62f, -20.6f), F(0, 2.6f, -30)), ("sahneden", F(0, 2.6f, -30), F(0, 3, -10)), ("kus", F(26, 24, 30), F(-4, 2, -8))
                });
                foreach (var (n, from, to) in list) yield return View($"{tag}{hour:0}_{n}", from, to);
            }
            Look(F(0, 1.62f, -1.2f), F(0, 2.4f, -14));
            yield return FrameTime("saray_" + tag);
        }
    }
}
