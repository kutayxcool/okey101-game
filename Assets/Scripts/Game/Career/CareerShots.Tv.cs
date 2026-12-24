using System.Collections;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Televizyon turu: dört kanal, dizinin üç sahnesi, maçta gol, evden katılınan yarışma.
    internal static partial class CareerShots
    {
        static IEnumerator TvTour()
        {
            var s = CareerMode.State;
            var data = s.Data;
            data.minute = 21 * 60;
            Runner.Sky.Snap(data.minute);
            var tv = HouseMode.Layout.TvScreen.GetComponent<HouseTv>();
            if (!tv.On) tv.Toggle();
            yield return new WaitForSeconds(1.2f);
            // Yürüyüş kapanır: göz ekranla aynı hizada kalır.
            void Face(float far)
            {
                Look(HouseMode.Root.InverseTransformPoint(tv.transform.position + tv.transform.forward * far + Vector3.up * .06f), HouseMode.Root.InverseTransformPoint(tv.transform.position));
                HouseMode.Walker.enabled = false;
            }
            Face(1.35f);
            yield return Pause(.5f);
            Check(tv.Hint != null && tv.Hint.Contains("[K]"), "kumanda yazısı: " + tv.Hint);
            tv.Tune(0);
            yield return new WaitForSeconds(1.2f);
            yield return Shot("v0_haber");
            Face(.72f);
            // Dizi: açılış ve her sahnenin geniş ve yakın planı.
            for (int day = 0; day < 2; day++)
            {
                data.day = 1 + day * 2;
                foreach (var (name, at) in new[] { ("acilis", 1.5f), ("mutfak_genis", 6.5f), ("mutfak_a", 9.0f), ("mutfak_b", 12.6f), ("sokak_genis", 25.5f), ("sokak_a", 27.8f), ("sokak_b", 31.4f), ("kahve_genis", 44.2f), ("kahve_a", 46.6f), ("kahve_b", 50.2f), ("son", 63.0f) })
                {
                    if (day == 1 && !name.EndsWith("_a") && !name.EndsWith("genis")) continue;
                    tv.Tune(1, at - .3f);
                    yield return new WaitForSeconds(.8f);
                    yield return Shot($"v1_{day}_{name}");
                }
            }
            yield return FrameTime("dizi");
            // Maç: canlı saatinde ve özette.
            MatchDay late = new(data.day * 2 + 1);
            data.minute = late.Minute + 30;
            tv.Tune(2);
            yield return new WaitForSeconds(1.6f);
            yield return Shot("v2_canli");
            int goals = 0;
            for (int at = 0; at < MatchDay.Length && goals == 0; at++) { var (h, a) = late.GoalsAt(at); if (h + a > 0) { goals = at; data.minute = late.Minute + at - 1; } }
            if (goals > 0)
            {
                yield return new WaitForSeconds(.5f);
                data.minute = late.Minute + goals + .2f;
                yield return new WaitForSeconds(.7f);
                yield return Shot("v2_gol");
            }
            data.minute = 11 * 60;
            yield return new WaitForSeconds(1);
            yield return Shot("v2_ozet");
            yield return FrameTime("maç");
            // Yarışma: iki doğru, çekilme; ertesi gün bir yanlış.
            tv.Tune(3);
            yield return new WaitForSeconds(1.6f);
            Check(tv.Hint != null && tv.Hint.Contains("katıl"), "yarışma daveti: " + tv.Hint);
            yield return Shot("v3_davet");
            long money = data.money;
            tv.Now.Press(1);
            yield return new WaitForSeconds(.9f);
            Check(s.QuizOpen, "yarışmaya katılındı");
            yield return Shot("v3_soru");
            for (int i = 0; i < 2; i++)
            {
                s.QuizNow(out var order);
                tv.Now.Press(System.Array.IndexOf(order, 0) + 1);
                yield return new WaitForSeconds(.6f);
                if (i == 0) yield return Shot("v3_dogru");
                yield return new WaitForSeconds(2.6f);
            }
            Check(s.Tv.step == 2 && s.QuizHeld == 250, "iki doğru, cepte " + s.QuizHeld);
            yield return Shot("v3_cekil");
            tv.Now.Press(5);
            yield return new WaitForSeconds(.6f);
            Check(data.money == money + 250 && !s.QuizOpen, $"çekildi, para {money} → {data.money}");
            yield return Shot("v3_cekildi");
            data.day++;
            yield return new WaitForSeconds(5);
            tv.Now.Press(1);
            yield return new WaitForSeconds(.9f);
            s.QuizNow(out var last);
            tv.Now.Press((System.Array.IndexOf(last, 0) + 1) % 4 + 1);
            yield return new WaitForSeconds(.6f);
            yield return Shot("v3_yanlis");
            Check(!s.QuizOpen && data.money == money + 250, "yanlışta para değişmedi");
            yield return FrameTime("yarışma");
            HouseMode.Walker.enabled = true;
            Look(HouseMode.Root.InverseTransformPoint(tv.transform.position + tv.transform.forward * 2.6f + Vector3.up * .4f), HouseMode.Root.InverseTransformPoint(tv.transform.position));
            yield return Pause(.4f);
            yield return Shot("v4_oda");
            // Kapatınca plato kalkar.
            tv.Toggle();
            yield return new WaitForSeconds(.6f);
            Check(!GameObject.Find("Yayın platosu"), "kapanınca plato kalktı");
            Check(tv.Hint == null, "kapalıyken kumanda yazısı yok");
        }
    }
}
