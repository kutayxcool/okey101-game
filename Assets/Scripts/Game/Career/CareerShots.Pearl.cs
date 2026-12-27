using System.Collections;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Siyah İnci: beş tezgâh, konuşma, anlaşma, yol kesme, kavga ve telefondaki semtler (-okeyCareerPart sehir:25).
    internal static partial class CareerShots
    {
        /// <summary>Bakılan yöndeki ilk katı cisim.</summary>
        static string Ahead() => Physics.Raycast(HouseMode.Eye.transform.position, HouseMode.Eye.transform.forward, out var h, 4, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? $"{h.collider.name} {h.distance:F1} m" : "boş";

        /// <summary>Kavgayı kendi oynar: win ise yaklaşır, vurur, karşıdaki gerilince gard alır; değilse elini kaldırmaz.</summary>
        internal static IEnumerator Brawl(bool win, string shot, float limit = 70)
        {
            var ring = CityFight.Current;
            bool guard = false, punch = false, hurt = false;
            float next = 0, t = 0;
            for (; CityFight.On && t < limit; t += Time.deltaTime)
            {
                var (me, foe) = (ring.Now.All[0], ring.Now.All[1]);
                var body = ring.Foe.Body.Frame;
                var eye = HouseMode.Eye.transform.position;
                var way = body.position - eye;
                way.y = 0;
                HouseMode.Walker.TeleportView(HouseMode.Walker.transform.localPosition + Vector3.up * 1.62f, HouseMode.Root.InverseTransformDirection(body.position + Vector3.up * 1.35f - eye) is var d ? new Vector3(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0) : default);
                if (win && way.magnitude > 1.25f && foe.Now == null) HouseWalker.Shove = way.normalized * 2.4f;
                bool danger = foe.Now != null && foe.Elapsed < .34f;
                bool hit = win && !danger && Time.time > next && way.magnitude < 1.7f;
                if (hit) next = Time.time + .5f;
                ring.Force = (hit, win && danger, false);
                if (shot != null && !guard && win && danger && foe.Elapsed > .16f) { guard = true; yield return Shot(shot + "_gard"); }
                if (shot != null && !punch && me.Now != null && me.Elapsed > .1f) { punch = true; yield return Shot(shot + "_vur"); }
                if (shot != null && !hurt && me.Health < 75) { hurt = true; yield return Shot(shot + "_yedi"); }
                yield return null;
            }
            ring.Force = null;
            Check(!CityFight.On, $"kavga bitti, {t:F0} sn");
        }

        static IEnumerator PearlTour()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            var pearl = CityPearl.Current;
            CityCrowd.Current.Send = false;
            CityWatch.Current.Send = false;
            s.Data.money = 300000;
            s.Data.fame = 100;
            s.Data.minute = 13 * 60;
            s.Data.phone.model = PhoneShop.Models.Length - 1;
            Fed();
            s.BuyLeaves(Brew.Tea);
            s.BuyExtra(0);
            int tea = s.Cook(Brew.Tea, new[] { 0 }, .9f, out _);
            void Pack(int n)
            {
                s.Data.craft.bag.Clear();
                if (n > 0) s.Data.craft.bag.Add(new Packs { recipe = tea, grade = 2, count = n });
            }
            // Yayılmadan önce Çakal Nuri antrenman yaptırır.
            Vector3 Man(int q, float dy) => new(CareerState.PearlMen[q].X, Apartman.StreetY + dy, CareerState.PearlMen[q].Z);
            yield return Stand(Man(0, 1.74f) + new Vector3(2.0f, 0, .4f), Man(0, 1.4f), 1.6f);
            Check(CityCoach.Current.Man != null, "antrenör yerinde");
            var coach = HouseInteraction.Instance.Aimed();
            Check(coach, "antrenöre bakılıyor: " + (coach ? coach.CurrentPrompt : "yok"));
            if (coach)
            {
                coach.Use();
                yield return new WaitForSeconds(1.2f);
                Check(CityFight.On, "antrenman başladı");
                yield return Shot("a0_antrenman");
                yield return Brawl(true, "a1");
                yield return new WaitForSeconds(1.2f);
                yield return Shot("a2_antrenman_bitti");
            }

            // Siyah İnci ilk gün hiç başlamaz.
            s.Data.day = 2;
            Fed();
            _ = s.PearlOn;
            s.Data.pearl.day = s.Data.day;
            for (int q = 0; q < 5; q++) s.Data.pearl.grip[q] = 40 + q * 10;
            Check(s.PearlOn && s.StandOpen(Quarter.Ev), "Siyah İnci şehirde");
            s.TollAsked();
            for (int q = 0; q < 5; q++)
            {
                var area = (Quarter)q;
                yield return Stand(Man(q, 1.74f) + Quaternion.Euler(0, CareerState.PearlMen[q].Yaw, 0) * new Vector3(0, 0, 5), Man(q, 1.2f), 1.3f);
                if (pearl.At(area, Vector3.zero) is not { } at) { Check(false, $"{area} tezgâhı kurulmadı"); continue; }
                yield return Stand(pearl.At(area, new Vector3(1.5f, 1.72f, 3.5f)).Value, pearl.At(area, new Vector3(0, 1.3f, 0)).Value, .7f);
                yield return Shot($"b{q}_tezgah");
                yield return Stand(pearl.At(area, new Vector3(0, 1.68f, 1.7f)).Value, pearl.At(area, new Vector3(0, 1.35f, -.7f)).Value, .4f);
                var act = HouseInteraction.Instance.Aimed();
                Check(act && act.CurrentPrompt.Contains(CareerState.PearlMen[q].Name), $"{area} tezgâhı ({at.x:F1}, {at.y:F1}, {at.z:F1}): {(act ? act.CurrentPrompt : "yok")}, önünde {Ahead()}");
            }

            // Polis yaklaşınca bavul kapanır, uzaklaşınca açılır.
            var crowd = CityCrowd.Current;
            yield return Stand(Man(0, 1.74f) + Quaternion.Euler(0, CareerState.PearlMen[0].Yaw, 0) * new Vector3(0, 0, 5), Man(0, 1.2f), 1.3f);
            yield return Stand(pearl.At(Quarter.Ev, new Vector3(1.2f, 1.7f, 2.6f)) ?? Man(0, 1.7f), pearl.At(Quarter.Ev, new Vector3(0, 1.0f, -.3f)) ?? Man(0, 1.2f), .8f);
            Check(!pearl.Hidden(Quarter.Ev), "bavul açık");
            Pack(0);
            crowd.Send = true;
            for (float t = 0; crowd.OfficerAt == null && t < 14; t += Time.deltaTime) yield return null;
            crowd.Send = false;
            crowd.Post(pearl.At(Quarter.Ev, new Vector3(-9, 0, 2)) ?? Man(0, 0), 90);
            yield return new WaitForSeconds(1.3f);
            Check(crowd.OfficerAt != null && pearl.Hidden(Quarter.Ev), "polisi görünce kapattı");
            yield return Shot("b8_kapali");
            yield return Stand(pearl.At(Quarter.Ev, new Vector3(0, 1.7f, 1.7f)) ?? Man(0, 1.7f), pearl.At(Quarter.Ev, new Vector3(0, 1.0f, -.2f)) ?? Man(0, 1.2f), .3f);
            var shut = HouseInteraction.Instance.Aimed();
            Check(shut && shut.Blocked?.Invoke() != null, "kapalıyken konuşmuyor");
            yield return Stand(Man(1, 1.7f), Man(1, 1.3f), 1.5f);

            // İhbar: Kapalı Çarşı tarafındaki satıcı bavulu kapıp kaçar.
            yield return Stand(pearl.At(Quarter.Carsi, new Vector3(0, 1.68f, 4)) ?? Man(2, 1.7f) + Vector3.back * 4, pearl.At(Quarter.Carsi, new Vector3(0, 1.2f, -.7f)) ?? Man(2, 1.2f), 1.5f);
            yield return Stand(pearl.At(Quarter.Carsi, new Vector3(.4f, 1.68f, 2.6f)) ?? Man(2, 1.7f), pearl.At(Quarter.Carsi, new Vector3(0, 1.1f, -.5f)) ?? Man(2, 1.2f), .6f);
            int hold = s.Grip(Quarter.Carsi);
            ui.PearlTalk(Quarter.Carsi);
            yield return new WaitForSecondsRealtime(2.2f);
            yield return Shot("b9_ihbar");
            yield return Press("Polisi arıyorum!");
            yield return new WaitForSeconds(.3f);
            yield return Shot("b9a_kapak");
            yield return new WaitForSeconds(.45f);
            yield return Shot("b9b_kapti");
            for (float t = 0; t < .7f; t += Time.deltaTime)
            {
                if (pearl.Man(Quarter.Carsi) is { } him)
                {
                    var from = HouseMode.Walker.transform.localPosition + Vector3.up * 1.62f;
                    var d = HouseMode.Root.InverseTransformPoint(him.Frame.position) + Vector3.up - from;
                    HouseMode.Walker.TeleportView(from, new Vector3(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0));
                }
                yield return null;
            }
            yield return Shot("b9c_kaciyor");
            Check(s.Grip(Quarter.Carsi) == hold - CareerState.SnitchGrip && !s.StandOpen(Quarter.Carsi) && s.Grudge == 1, $"ihbar: {hold} → {s.Grip(Quarter.Carsi)}");
            Pack(12);

            // Konuşma ve kazanılan kavga: Bizim Mahalle.
            yield return Stand(pearl.At(Quarter.Ev, new Vector3(0, 1.68f, 1.9f)) ?? Man(0, 1.7f) + Vector3.right * 5, pearl.At(Quarter.Ev, new Vector3(0, 1.4f, -.7f)) ?? Man(0, 1.4f), 1.4f);
            ui.PearlTalk(Quarter.Ev);
            yield return new WaitForSecondsRealtime(2.2f);
            yield return Shot("c1_konusma");
            ui.CloseCareerPage();
            s.Data.buyers.met |= 1;
            s.Lure(0);
            long money = s.Money;
            pearl.Fight(Quarter.Ev);
            yield return Brawl(true, "d");
            yield return new WaitForSecondsRealtime(.5f);
            yield return Shot("d4_devrildi");
            Check(s.PearlWins == 1 && s.Money > money && !s.StandOpen(Quarter.Ev) && !s.Lured(0), $"kavga kazanıldı, kasadan {s.Money - money}");
            ui.CloseCareerPage();
            yield return new WaitForSeconds(.42f);
            yield return Shot("d5_yikilis");
            yield return new WaitForSeconds(.8f);
            yield return Shot("d6_kacis");
            yield return new WaitForSeconds(7);
            Check(pearl.At(Quarter.Ev, Vector3.zero) == null, "tezgâh kalktı");

            // Kaybedilen kavga: Altın Cadde.
            Pack(12);
            yield return Stand(Man(3, 1.7f) + Quaternion.Euler(0, 180, 0) * new Vector3(0, 0, 4), Man(3, 1.3f), 1.4f);
            yield return Stand(pearl.At(Quarter.Altin, new Vector3(0, 1.68f, 1.9f)) ?? Man(3, 1.7f), pearl.At(Quarter.Altin, new Vector3(0, 1.4f, -.7f)) ?? Man(3, 1.4f), .5f);
            pearl.Fight(Quarter.Altin);
            yield return Brawl(false, "e");
            yield return new WaitForSecondsRealtime(.5f);
            yield return Shot("e4_yenilgi");
            yield return Woke();
            yield return Shot("e5_hastane");
            Fed();
            Check(s.CarryCount == 8 && s.StandOpen(Quarter.Altin), $"yenilince mal gitti: {s.CarryCount}");
            ui.CloseCareerPage();

            // Yol kesme: sahilde, çanta dolu yürürken.
            Pack(12);
            s.Data.pearl.tollDay = -1;
            yield return Stand(Man(4, 1.7f) + new Vector3(16, 0, 1), Man(4, 1.3f), 1.4f);
            yield return new WaitForSeconds(26);
            var front = pearl.At(Quarter.Sahil, new Vector3(-5.5f, 1.7f, 1.2f)) ?? Man(4, 1.7f);
            yield return Stand(front, pearl.At(Quarter.Sahil, new Vector3(0, 1.3f, 0)) ?? Man(4, 1.3f), 1.5f);
            Check(pearl.Doing(Quarter.Sahil) == CityPearl.Step.Coming, $"yol kesiyor: {pearl.Doing(Quarter.Sahil)}");
            yield return Shot("f1_geliyor");
            for (float t = 0; pearl.Doing(Quarter.Sahil) == CityPearl.Step.Coming && t < 12; t += Time.deltaTime) yield return null;
            Check(pearl.Doing(Quarter.Sahil) == CityPearl.Step.Asking, $"mal istedi: {pearl.Doing(Quarter.Sahil)}");
            yield return new WaitForSecondsRealtime(2.2f);
            yield return Shot("f2_istek");
            yield return Press($"Malı ver  ·  {s.TollPacks} {Okey.Core.Lang.T("paket")}");
            Check(s.CarryCount == 8, $"üçte biri gitti: {s.CarryCount}");
            yield return new WaitForSecondsRealtime(.3f);
            ui.CloseCareerPage();
            yield return new WaitForSeconds(9);
            Check(pearl.Doing(Quarter.Sahil) == CityPearl.Step.Behind, $"yerine döndü: {pearl.Doing(Quarter.Sahil)}");

            // Anlaşma, telefon ve çelinen müşteri.
            s.Data.pearl.offered = true;
            s.Lure(0);
            ui.PearlTalk(Quarter.Sahil);
            yield return new WaitForSecondsRealtime(3.4f);
            yield return Press("Anlaşmayı konuşalım");
            yield return new WaitForSecondsRealtime(2.6f);
            yield return Shot("g1_anlasma");
            ui.CloseCareerPage();
            Phone.Current.ShowBuyers(2);
            yield return new WaitForSecondsRealtime(.8f);
            yield return Shot("g2_semtler");
            Phone.Current.ShowBuyers(1);
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("g3_defter");
            Phone.Current.Close(true);
            ui.BuyerTalk(0);
            yield return new WaitForSecondsRealtime(2);
            yield return Shot("g4_celindi");
            ui.CloseCareerPage();
            Check(s.TakeDeal() && s.Dealt && !s.Lured(0), "anlaşma yapıldı, müşteri döndü");
        }
    }
}
