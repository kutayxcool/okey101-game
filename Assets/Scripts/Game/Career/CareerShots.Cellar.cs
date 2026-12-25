using System.Collections;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using Okey.Core.Casino;
using UnityEngine;

namespace Okey.Game
{
    // Beylerbeyi'nin gizli alt katı. alt:0 görüntüler, 1 yürüyerek iniş, 2 makineler, 3 yirmibir, 4 rulet, 5 poker,
    // 6 baskından kaçış, 7 baskında yakalanma, 8 ünsüz giriş, 9 tefeci ve kapalı saat, 10 kare süresi.
    internal static partial class CareerShots
    {
        static CellarLife Cell => CellarLife.Instance;

        static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            for (float until = Time.realtimeSinceStartup + seconds; !done() && Time.realtimeSinceStartup < until;) yield return null;
        }

        static void Down(Vector3 at, Vector3 to) => Look(at, to);

        static IEnumerator Cellar()
        {
            var ui = Bootstrap.Current.UI;
            var s = CareerMode.State;
            var data = s.Data;
            bool Pick(int n) => picks == null || System.Array.IndexOf(picks, n) >= 0;
            yield return Arrive(CareerPlace.Beylerbeyi);
            data.minute = 20 * 60;
            Fed();
            data.money = 60000;
            data.fame = Pick(8) && picks != null ? 120 : 340;
            data.raidDay = data.day;
            data.raidMinute = 0;
            if (Pick(0)) yield return CellarViews();
            if (Pick(1)) yield return WalkDown();
            if (Pick(2)) yield return PlayMachines();
            for (int i = 0; i < 3; i++)
                if (Pick(3 + i)) yield return CasinoTableTour(new[] { RoomRules.Blackjack, RoomRules.Roulette, RoomRules.Poker }[i], CareerVenue.Cellar, "s");
            if (Pick(6)) yield return RaidNight(true);
            if (Pick(7)) yield return RaidNight(false);
            if (Pick(8))
            {
                data.cellarSeen = false;
                data.fame = 120;
                Down(B(2.3f, -1.4f, 11.6f), B(2.3f, -1.4f, 4));
                yield return new WaitForSecondsRealtime(.4f);
                yield return Walk(2.3f, 6.0f, 5);
                yield return Until(() => Runner.Busy, 2);
                yield return new WaitForSecondsRealtime(.8f);
                yield return Shot("v0_koruma");
                yield return Until(() => !Runner.Busy, 9);
                var p = HouseMode.Walker.transform.localPosition - Beylerbeyi.Offset;
                Check(p.y > -.2f && !data.cellarSeen, $"ünü yetmeyen yukarı çıkarıldı, yer={p}");
                yield return Shot("v1_wc");
            }
            if (Pick(9))
            {
                data.minute = 15 * 60;
                Down(B(2.1f, -1.4f, 1.5f), B(3.1f, -1.6f, 1.0f));
                yield return new WaitForSecondsRealtime(.4f);
                Check(Prompted().Contains("açılır"), $"kapalı saatte kapı: {Prompted()}");
                data.minute = 21 * 60;
                Down(B(4.95f, -4.4f, 2.6f), B(4.95f, -4.7f, .5f));
                yield return new WaitForSecondsRealtime(.4f);
                Check(Prompted().Contains("Sabri"), $"tefeci: {Prompted()}");
                Cell.Lend();
                yield return new WaitForSecondsRealtime(.4f);
                yield return Shot("w0_tefeci");
                ui.CloseCareerPage();
                s.Borrow(10000);
                Cell.Lend();
                yield return new WaitForSecondsRealtime(.4f);
                yield return Shot("w1_borc");
                ui.CloseCareerPage();
                ui.ToggleCareerBook();
                yield return new WaitForSecondsRealtime(.4f);
                yield return Shot("w2_defter");
                ui.ToggleCareerBook();
                data.money = 3000;
                data.loanDay = data.day + 1;
                Runner.Night(false);
                yield return new WaitForSecondsRealtime(3.5f);
                yield return Shot("w3_sabah");
                ui.CloseCareerPage();
            }
            if (picks != null && Pick(11)) yield return CellarCost();
            if (Pick(10))
                foreach (var (name, pos, at) in new[] { ("salon", B(3.8f, -1.4f, 1.0f), B(12, -4.6f, 8)), ("zemin", B(10.5f, -4.4f, 5.6f), B(10.5f, -4.4f, 12)), ("makineler", B(6.2f, -4.4f, 7.9f), B(3.4f, -4.7f, 7.9f)) })
                {
                    Look(pos, at);
                    yield return new WaitForSecondsRealtime(.6f);
                    yield return FrameTime("alt kat " + name);
                }
        }

        // Salonun tamamına bakarken bölümlerin kare süresine payı.
        static IEnumerator CellarCost()
        {
            Look(B(3.8f, -1.4f, 1.0f), B(12, -4.6f, 8));
            yield return new WaitForSecondsRealtime(1.5f);
            yield return FrameTime("tamamı");
            Transform k = Cell.transform, live = k.Find("Canlı"), statik = k.Find("Statik");
            IEnumerator Without(string what, List<GameObject> parts)
            {
                foreach (var p in parts) p.SetActive(false);
                yield return FrameTime($"{what} yok ({parts.Count})");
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
            yield return Without("makineler", Kids(t => t.GetComponent<ReelMachine>()));
            yield return Without("masalar", Kids(t => t.name.EndsWith(" masası")));
            yield return Without("ışıklar", new() { live.Find("Işıklar").gameObject });
            yield return Without("sabit parçalar", new() { statik.gameObject });
            yield return Without("canlı", new() { live.gameObject });
            foreach (Transform t in live) { int n = t.GetComponentsInChildren<Renderer>().Length; if (n > 20) Debug.Log($"OKEY kariyer kare parça {t.name} {n}"); }
            int seen = 0, shade = 0;
            foreach (var r in k.GetComponentsInChildren<Renderer>()) { if (r.isVisible) seen++; if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) shade++; }
            int lamps = 0, cast = 0;
            foreach (var l in Object.FindObjectsByType<Light>()) if (l.isActiveAndEnabled) { lamps++; if (l.shadows != LightShadows.None) cast++; }
            Debug.Log($"OKEY kariyer kare görünen={seen} gölgeli={shade} sabit={statik.GetComponentsInChildren<Renderer>().Length} ışık={lamps} gölgeışığı={cast}");
        }

        static IEnumerator Walk(float x, float z, float limit = 6)
        {
            var walker = HouseMode.Walker;
            float start = Time.time;
            walker.Drive = new Vector2(Beylerbeyi.Offset.x + x, Beylerbeyi.Offset.z + z);
            while (walker.Drive != null && Time.time < start + limit) yield return null;
            if (walker.Drive != null) Check(false, $"({x},{z}) noktasına varılamadı, yer={walker.transform.localPosition - Beylerbeyi.Offset}");
            walker.Drive = null;
            yield return null;
        }

        static IEnumerator CellarViews()
        {
            // İlk açılış ve ışık yerleşimi.
            Look(B(3.8f, -1.4f, 1.0f), B(12, -4.6f, 8));
            yield return new WaitForSecondsRealtime(1.2f);
            foreach (var (name, from, to) in new[]
            {
                ("p00_merdiven", B(.8f, 1.5f, 5.9f), B(.8f, -2.2f, 11.5f)),
                ("p01_gecit", B(2.3f, -1.38f, 11.7f), B(2.1f, -1.7f, 1.5f)),
                ("p02_kapi", B(1.9f, -1.38f, 2.9f), B(3.0f, -1.6f, .9f)),
                ("p03_galeri", B(3.7f, -1.38f, 1.0f), B(12.5f, -4.4f, 8.5f)),
                ("p04_sahanlik", B(10.5f, -2.4f, 1.0f), B(10.5f, -5.0f, 11)),
                ("p05_salondan_merdiven", B(10.5f, -4.38f, 11.6f), B(10.5f, -3.9f, 1.5f)),
                ("p06_bati", B(9.0f, -4.38f, 5.7f), B(3.2f, -4.4f, 8.2f)),
                ("p07_dogu", B(12.2f, -4.38f, 5.9f), B(18, -4.2f, 8.4f)),
                ("p08_kuzey", B(10.5f, -4.38f, 5.7f), B(10.5f, -3.6f, 13)),
                ("p09_avize", B(8.0f, -4.38f, 9.2f), B(10.5f, -1.9f, 7.2f)),
                ("p10_orkestra", B(13.6f, -4.38f, 5.3f), B(15.4f, -4.7f, .6f)),
                ("p11_tefeci", B(5.6f, -4.38f, 3.7f), B(4.9f, -5.0f, .5f)),
                ("p12_rulet", B(10.9f, -4.3f, 5.8f), B(10.3f, -5.2f, 8.3f)),
                ("p13_poker", B(15.2f, -4.38f, 7.6f), B(13.7f, -5.2f, 10.3f)),
                ("p14_yirmibir", B(6.4f, -4.38f, 8.2f), B(7.4f, -5.2f, 10.8f)),
                ("p15_slot", B(4.9f, -4.12f, 5.42f), B(3.4f, -4.55f, 5.42f)),
                ("p16_meyve", B(16.2f, -4.12f, 7.06f), B(17.7f, -4.55f, 7.06f)),
                ("p17_koruma", B(2.4f, -1.38f, 5.6f), B(2.62f, -1.55f, 3.9f)),
                ("p18_suzan", B(11.2f, -4.55f, 7.3f), B(12.5f, -4.75f, 7.9f)),
                ("p19_kose", B(16.9f, -4.38f, 12.3f), B(6, -4.2f, 3)),
                ("p20_kaman", B(13.9f, -4.4f, 3.0f), B(13.7f, -4.45f, 1.0f)),
                ("p21_misafir", B(5.45f, -4.42f, 4.55f), B(6.5f, -4.6f, 4.15f)),
            }) yield return View(name, from, to);
        }

        // WC'den aşağı: gizli duvar, merdiven, geçit, korumaların arası, kapı, galeri, kırmızı merdiven, platform, çıkış.
        static IEnumerator WalkDown()
        {
            var data = CareerMode.State.Data;
            HouseInteractable Door(string name)
            {
                foreach (var d in Runner.Places.Scene.Layout.RoomDoors) if (d.parent.name == name) return d.GetComponent<HouseInteractable>();
                return null;
            }
            Look(B(.66f, 1.62f, 3.0f), B(.66f, 1.2f, 5));
            yield return new WaitForSecondsRealtime(.4f);
            foreach (string name in new[] { "Arızalı kabin", "Gizli kapı" }) { Door(name).Use(); yield return new WaitForSeconds(1); }
            foreach (var (x, z) in new[] { (.66f, 4.8f), (.66f, 6.2f), (.78f, 11.6f), (2.3f, 11.6f) }) yield return Walk(x, z);
            yield return Shot("q0_gecit");
            foreach (var (x, z) in new[] { (2.25f, 6.0f), (2.2f, 2.9f), (2.25f, 1.1f) }) yield return Walk(x, z);
            var p = HouseMode.Walker.transform.localPosition - Beylerbeyi.Offset;
            Check(Mathf.Abs(p.y + 3) < .1f, $"geçitten yüründü, yer={p}");
            Look(HouseMode.Walker.transform.localPosition + Vector3.up * 1.62f, B(3.0f, -1.7f, 1.0f));
            yield return new WaitForSecondsRealtime(.3f);
            Check(Prompted().Contains("aç"), $"lombozlu kapı: {Prompted()}");
            Door("Lombozlu kapı").Use();
            yield return new WaitForSeconds(1);
            yield return Shot("q1_kapi_acik");
            foreach (var (x, z) in new[] { (4.6f, 1.0f), (7.0f, 1.0f), (9.6f, 1.0f), (10.5f, 1.2f), (10.5f, 5.55f) }) yield return Walk(x, z);
            p = HouseMode.Walker.transform.localPosition - Beylerbeyi.Offset;
            Check(Mathf.Abs(p.y + 6) < .1f && data.cellarSeen, $"salona inildi, yer={p}");
            yield return Shot("q2_salon");
            foreach (var (x, z) in new[] { (8.4f, 5.65f), (6.9f, 6.6f), (5.2f, 7.0f), (4.8f, 7.9f) }) yield return Walk(x, z);
            p = HouseMode.Walker.transform.localPosition - Beylerbeyi.Offset;
            Check(Mathf.Abs(p.y + 6 - .26f) < .08f, $"platforma çıkıldı, yer={p}");
            foreach (var (x, z) in new[] { (6.9f, 6.6f), (8.4f, 5.65f), (10.5f, 5.55f), (10.5f, 1.2f), (6.0f, 1.0f), (2.3f, 1.05f) }) yield return Walk(x, z);
            p = HouseMode.Walker.transform.localPosition - Beylerbeyi.Offset;
            Check(Mathf.Abs(p.y + 3) < .1f, $"geçide dönüldü, yer={p}");
        }

        static IEnumerator PlayMachines()
        {
            var data = CareerMode.State.Data;
            foreach (var (name, eye, to) in new[] { ("Kollu Slot", B(4.75f, -4.12f, 5.42f), B(3.6f, -4.7f, 5.42f)), ("Meyve Makinesi", B(16.3f, -4.12f, 7.06f), B(17.5f, -4.7f, 7.06f)) })
            {
                Look(eye, to);
                yield return new WaitForSecondsRealtime(.6f);
                Check(Prompted().Contains(name), $"makine yazısı: {Prompted()}");
                ReelMachine machine = null;
                foreach (var m in Object.FindObjectsByType<ReelMachine>())
                    if (m.Title == name && !m.Taken && (!machine || (m.transform.position - HouseMode.Eye.transform.position).sqrMagnitude < (machine.transform.position - HouseMode.Eye.transform.position).sqrMagnitude)) machine = m;
                foreach (var h in Object.FindObjectsByType<HouseInteractable>()) if (h.transform.parent == machine.transform) h.Use();
                yield return new WaitForSecondsRealtime(.9f);
                yield return Shot($"r_{name[0]}0_oturdu");
                long start = data.money;
                long spent = 0, won = 0;                       // sent
                start = start * 100 + data.coins;
                for (int k = 0; k < 8; k++)
                {
                    spent += machine.Bet * 100;
                    machine.TryPlay();
                    if (k == 0) { yield return new WaitForSecondsRealtime(.3f); yield return Shot($"r_{name[0]}1_kol"); }
                    yield return Until(() => machine.Idle, 6);
                    won += machine.LastWin;
                    if (k == 0 || machine.LastWin > 0) yield return Shot($"r_{name[0]}2_{k}");
                    if (machine.Offer > 0) { int put = machine.Offer; machine.Double(0); won += machine.LastWin - put * 100L; if (machine.Offer == 0) break; }
                }
                long end = data.money * 100 + data.coins;
                Debug.Log($"OKEY kariyer makine {name} sent olarak yatırılan={spent} alınan={won} para {start}→{end}");
                Check(end == start - spent + won, $"{name} oynandı, her sent hesapta");
                HouseInteraction.Instance.Stand();
                yield return new WaitForSecondsRealtime(.8f);
                Check(!HouseInteraction.Instance.Busy, $"{name} bırakıldı");
            }
        }

        static IEnumerator CasinoTableTour(int game, CareerVenue venue, string key)
        {
            var app = Bootstrap.Current;
            var s = CareerMode.State;
            var data = s.Data;
            int t = 0;
            while (Runner.Tables[t].Venue != venue || Runner.Tables[t].Game != game) t++;
            string name = RoomRules.GameNames[game];
            var at = Runner.Tables[t].At;
            if (venue == CareerVenue.RiskVip) data.vip = true;
            Look(at + new Vector3(0, 1.62f, venue == CareerVenue.RiskVip && game == RoomRules.Poker ? 2.6f : -2.6f), at + new Vector3(0, .8f, 0));
            yield return new WaitForSecondsRealtime(.6f);
            Check(Prompted().Contains(name), $"masa yazısı: {Prompted()}");
            int unit = s.MinStakeAt(venue);
            bool chips = s.InRisk;
            long Purse() => s.Purse;
            if (chips) data.chips = unit * 60; else data.money = 60000;
            data.minute = 21 * 60;
            app.UI.CareerSitPanel(t);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot($"{key}{game}_0_kagit");
            app.UI.CloseCareerPage();
            Runner.Sit(t, 0);
            yield return Until(() => !Runner.Busy && app.View != null && app.View.playing && app.View.casino != null, 25);
            Check(CareerMode.AtTable && app.View?.casino != null, $"{name} açıldı");
            yield return new WaitForSecondsRealtime(1);
            yield return Shot($"{key}{game}_1_masa");
            int fame = data.fame, rounds = 0;
            long stake = 0;
            float limit = Time.realtimeSinceStartup + 75;
            bool shot = false;
            while (s.SessionRounds < 3 && Time.realtimeSinceStartup < limit && CareerMode.AtTable)
            {
                var c = app.View?.casino;
                var link = app.link;
                if (c != null && link)
                {
                    int me = app.View.me;
                    tellWatch?.Invoke(c);
                    if (tellWatch != null && c.tells != null && System.Array.Exists(c.tells, t => t != 0) && !tellShot) { tellShot = true; yield return Shot($"{key}{game}_yuz"); }
                    if (game == RoomRules.Blackjack)
                    {
                        if (c.stage == 0 && !c.ready[me]) { if (c.pending[me] == 0) link.Send(Intent.CasinoBet, unit * 2); else link.Send(Intent.CasinoReady); }
                        else if (c.stage == 1) link.Send(Intent.CasinoInsure, 0);
                        else if (c.turnSeat == me) link.Send(Intent.CasinoMove, (int)BlackjackBot.Move.Stand);
                    }
                    else if (game == RoomRules.Roulette)
                    {
                        if (c.stage == 0 && !c.ready[me]) { if (c.pending[me] == 0) link.Send(Intent.RouletteBet, ids: new[] { (int)RouletteBetKind.Red, 0, unit * 2 }); else link.Send(Intent.CasinoReady); }
                    }
                    else if (c.turnSeat == me) link.Send(Intent.CasinoMove, (int)(c.toCall > 0 ? c.toCall > unit * 3 ? PokerMove.Fold : PokerMove.Call : PokerMove.Check));
                    stake = System.Math.Max(stake, data.pendingStake);
                    if (s.SessionRounds != rounds)
                    {
                        rounds = s.SessionRounds;
                        int table = app.View.casino.wallet[me]; // gönderilen hamle hemen işlenir: c eskimiş olabilir
                        Check(Purse() == table, $"{name} {rounds}. el, cep={Purse()} masa={table} masadaki={data.pendingStake} saat={s.Clock}");
                    }
                    if (!shot && data.pendingStake > 0 && c.stage != 0) { shot = true; yield return new WaitForSecondsRealtime(1.5f); yield return Shot($"{key}{game}_2_el"); }
                }
                yield return new WaitForSecondsRealtime(.25f);
            }
            rounds = s.SessionRounds;
            Check(rounds >= 3 && stake > 0, $"{name}: {rounds} el, en yüksek bahis {stake}, net {s.SessionNet}");
            yield return Until(() => data.pendingStake == 0, 12);
            yield return Shot($"{key}{game}_3_sonuc");
            long money = Purse(), net = s.SessionNet;
            app.Leave();
            yield return Until(() => !CareerMode.AtTable && !Runner.Busy, 20);
            Check(!CareerMode.AtTable && !s.AtCasino && Purse() == money, $"{name} bırakıldı, para={Purse()} net={net} ün {fame}→{data.fame}");
            yield return new WaitForSecondsRealtime(.5f);
            yield return Shot($"{key}{game}_4_kalkti");
        }

        static IEnumerator RaidNight(bool escape)
        {
            var s = CareerMode.State;
            var data = s.Data;
            string key = escape ? "t" : "u";
            data.minute = 22 * 60;
            data.money = 60000;
            data.cellarSeen = true;
            data.raidDay = data.day;
            data.raidMinute = 22 * 60 + 1;
            Look(B(9.0f, -4.38f, 9.6f), B(9.0f, -4.4f, 3));
            yield return Until(() => Cell.Raiding, 8);
            Check(Cell.Raiding, "baskın başladı");
            yield return new WaitForSecondsRealtime(2.2f);
            for (int i = 0; i < 3; i++)
            {
                yield return Shot($"{key}{i}_baskin");
                yield return new WaitForSecondsRealtime(.23f);
            }
            Look(B(10.5f, -4.38f, 9.5f), B(10.5f, -4.7f, 13));
            yield return Shot($"{key}3_kacis_kapisi");
            if (escape)
            {
                yield return Walk(10.5f, 11.9f);
                yield return new WaitForSecondsRealtime(.2f);
                Check(Prompted().Contains("kaç"), $"kaçış kapısı: {Prompted()}");
                Cell.Escape.GetComponent<HouseInteractable>().Use();
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Shot($"{key}4_yazi");
                yield return Until(() => !Runner.Busy, 10);
                yield return new WaitForSecondsRealtime(.4f);
                yield return Shot($"{key}5_iskele");
                var p = HouseMode.Walker.transform.localPosition - Beylerbeyi.Offset;
                Check(p.y > -.3f && p.z > 13.3f && data.money == 60000 && s.CellarSealed && !s.IsOpen(CareerVenue.Cellar), $"kaçıldı, para={data.money} yer={p}");
                yield break;
            }
            Look(B(10.5f, -4.38f, 8.8f), B(10.5f, -4.0f, 1));
            yield return new WaitForSecondsRealtime(20);
            yield return Shot($"{key}4_polis");
            yield return Until(() => !Cell.Raiding, 20);
            yield return new WaitForSecondsRealtime(1);
            yield return Shot($"{key}5_karakol");
            yield return new WaitForSecondsRealtime(6);
            Check(s.InCell && Runner.Places.Current == CareerPlace.Cell && data.money == 42000, $"yakalandı, nezarette, gün={data.day} para={data.money}");
            yield return Shot($"{key}6_nezaret");
            Bootstrap.Current.UI.CloseCareerPage();
        }
    }
}
