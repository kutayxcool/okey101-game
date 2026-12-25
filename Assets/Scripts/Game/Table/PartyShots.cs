using System.Collections;
using System.IO;
using System.Linq;
using Okey.Core;
using Okey.Core.Party;
using UnityEngine;
using UnityEngine.Rendering;

namespace Okey.Game
{
    // Geliştirici testi: -okeyHost -okeyGame 16-20 -okeyShots <klasör> eğlence masalarını oynatıp kareler alır.
    // Rehber görselleri de (Resources/Rehber/g16_* … g20_*) buradan çıkar.
    internal static class PartyShots
    {
        static Bootstrap app;
        static string folder;
        static ParlorTable T => app.board.Parlor;
        static ParlorInfo P => app.View.parlor;

        static IEnumerator Shot(string name, bool ui = true, Vector3 pos = default, Vector3 look = default)
        {
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = ui;
            app.board.ShotPose = pos == default ? null : (pos, Quaternion.LookRotation(look - pos, Mathf.Abs(look.x - pos.x) + Mathf.Abs(look.z - pos.z) < .05f ? Vector3.forward : Vector3.up));
            // Dışarıdan çekilen karede oyuncunun kendi başı da görünür.
            var hidden = pos == default ? new Renderer[0] : Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None).Where(r => r.shadowCastingMode == ShadowCastingMode.ShadowsOnly).ToArray<Renderer>();
            foreach (var r in hidden) r.shadowCastingMode = ShadowCastingMode.On;
            yield return null;
            yield return new WaitForEndOfFrame();
            yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return null;
            yield return null;
            app.board.ShotPose = null;
            foreach (var r in hidden) if (r) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = true;
        }

        static IEnumerator Until(System.Func<bool> done, float limit)
        {
            float end = Time.time + limit;
            while (!done() && Time.time < end) yield return null;
        }

        internal static IEnumerator Run(Bootstrap a, string to)
        {
            app = a;
            folder = to;
            Interface.IgnoreFocus = true;
            yield return new WaitForSeconds(1.5f);
            var routine = app.View.game switch
            {
                RoomRules.Tombala => Tombala(), RoomRules.KizmaBirader => Kizma(), RoomRules.Blof => Blof(), RoomRules.BilekGuresi => Arms(), _ => Sea()
            };
            yield return routine;
            yield return Until(() => P.winners.Length > 0, 1);
            Debug.Log($"OKEY parti kareleri bitti kazanan={string.Join(",", P.winners)}");
            Application.Quit();
        }

        static IEnumerator Tombala()
        {
            yield return Shot("masa_ust", false, new(0, 2.15f, -.02f), Vector3.zero);
            yield return Shot("yan", false, new(1.5f, 1.65f, -1.5f), new(-.1f, .75f, 0));
            yield return Shot("oturan_0");
            for (int i = 0; i < 4; i++)
            {
                int had = P.drawn.Length;
                yield return Until(() => P.drawn.Length > had, 12);
                yield return new WaitForSeconds(i == 1 ? .3f : 1.1f);
                yield return Shot($"cekilis_{i}", i != 2);
            }
            ParlorHost.DrawHurry = 14;
            yield return Until(() => P.prizes[0] >= 0 || P.winners.Length > 0, 60);
            yield return new WaitForSeconds(.35f);
            yield return Shot("cinko", true);
            yield return Shot("kart", false, new(0, 1.35f, -1.12f), new(0, .78f, -.62f));
            yield return Shot("masa_ust2", false, new(0, 2.0f, -.3f), new(0, .76f, -.12f));
            yield return Until(() => P.winners.Length > 0, 60);
            yield return new WaitForSeconds(.4f);
            yield return Shot("tombala");
            yield return new WaitForSeconds(2.6f);
            yield return Shot("bitis");
            ParlorHost.DrawHurry = 1;
        }

        static IEnumerator Kizma()
        {
            yield return Shot("masa_ust", false, new(0, 2.25f, -.02f), Vector3.zero);
            yield return Shot("yan", false, new(1.45f, 1.7f, -1.45f), new(-.1f, .75f, 0));
            yield return Shot("oturan_0");
            for (int i = 0; i < 26; i++)
            {
                int had = P.rollSeq;
                yield return Until(() => P.rollSeq > had, 6);
                if (i % 5 == 0) { yield return new WaitForSeconds(.35f); yield return Shot($"zar_{i}", i % 10 != 0); }
                if (i % 5 == 2) { yield return new WaitForSeconds(2.0f); yield return Shot($"oyun_{i}", i % 10 != 2); }
            }
            yield return Shot("masa_ust2", false, new(0, 2.3f, -.35f), new(0, .76f, -.08f));
            Match.AutoplayHumans = false;
            for (int i = 0; i < 6; i++)
            {
                yield return Until(() => P.turnSeat == app.View.me && P.stage == 0 && !T.DiceRolling && !T.PawnsMoving, 25);
                yield return new WaitForSeconds(.3f);
                if (i == 0) yield return Shot("sira_bende");
                app.link.Send(Intent.DiceRoll);
                yield return new WaitForSeconds(2.4f);
                if (P.turnSeat != app.View.me || P.stage != 1 || P.legal.Length == 0) continue;
                T.HoveredPawn = P.legal[0];
                yield return null;
                T.HoveredPawn = P.legal[0];
                yield return Shot($"secim_{i}", i % 2 == 0);
                app.link.Send(Intent.PartyMove, P.legal[0]);
                yield return new WaitForSeconds(.5f);
                yield return Shot($"yuru_{i}", false);
                yield return new WaitForSeconds(1f);
            }
        }

        static IEnumerator Blof()
        {
            Match.AutoplayHumans = false;
            yield return new WaitForSeconds(1.5f);
            yield return Shot("masa_ust", false, new(0, 2.15f, -.02f), Vector3.zero);
            for (int i = 0; i < 7; i++)
            {
                yield return Until(() => P.turnSeat == app.View.me && !T.BlofRevealing || P.winners.Length > 0, 30);
                if (P.winners.Length > 0) break;
                yield return new WaitForSeconds(.4f);
                T.Selected.Clear();
                for (int k = 0; k < Mathf.Min(1 + i % 3, P.hand.Length); k++) T.Selected.Add(k * 2 % P.hand.Length);
                app.UI.ParlorRefreshBar();
                yield return new WaitForSeconds(.5f);
                yield return Shot($"sira_{i}");
                var ids = T.Selected.Select(k => P.hand[k]).ToArray();
                int seen = P.shown.Length;
                if (P.rank > 0 && i % 2 == 1) app.link.Send(Intent.PartyCall);
                else { app.link.Send(Intent.PartyLay, P.rank > 0 ? P.rank : BlofGame.RankOf(ids[0]), ids: ids); T.Selected.Clear(); }
                yield return new WaitForSeconds(.7f);
                yield return Shot($"atis_{i}", i % 3 != 2);
                yield return new WaitForSeconds(.7f);
                if (T.BlofRevealing) { yield return Shot($"acilan_{i}"); yield return Shot($"acilan_ust_{i}", false, new(0, 1.75f, -.55f), new(0, .76f, 0)); }
                yield return Until(() => T.BlofRevealing || P.turnSeat == app.View.me, 6);
                if (T.BlofRevealing) { yield return new WaitForSeconds(.9f); yield return Shot($"baska_{i}"); }
                yield return new WaitForSeconds(1.2f);
                if (i == 2) yield return Shot("yan", false, new(1.6f, 1.7f, -1.6f), new(-.1f, .8f, .1f));
            }
        }

        static IEnumerator Arms()
        {
            Match.AutoplayHumans = false;
            yield return Shot("masa", false, new(1.25f, 1.65f, -.75f), new(0, .95f, 0));
            yield return Shot("hazirlan");
            yield return Until(() => T.ArmWait <= 0, 8);
            int shot = 0;
            float next = Time.time + .8f;
            float end = Time.time + 80;
            while (Time.time < end && P.winners.Length == 0)
            {
                yield return null;
                float zone = (float)BilekGame.ZoneFor(P.streaks[app.View.me]);
                if (Time.time > next && Mathf.Abs(T.ArmNeedle) < zone * .8f && T.ArmPress(out int at))
                {
                    app.link.Send(Intent.PartyPush, at);
                    next = Time.time + (shot < 8 ? .5f : .75f);
                    if (++shot % 3 != 0) continue;
                    yield return null;
                    if (shot % 2 == 0) yield return Shot($"bilek_{shot}");
                    else yield return Shot($"yandan_{shot}", false, shot % 9 == 0 ? new(-1.15f, 1.45f, -.35f) : new(1.2f, 1.5f, .25f), new(0, 1.02f, 0));
                }
            }
            yield return new WaitForSeconds(.6f);
            yield return Shot("son", false, new(1.2f, 1.5f, -.45f), new(0, .95f, 0));
            yield return Shot("son_ben");
        }

        static IEnumerator Sea()
        {
            Match.AutoplayHumans = false;
            yield return Shot("masa_ust", false, new(0, 2.25f, -.02f), Vector3.zero);
            yield return Shot("yan", false, new(1.45f, 1.6f, -1.35f), new(-.1f, .85f, -.2f));
            yield return Shot("dizilis");
            yield return Shot("gemiler", false, new(.05f, 1.32f, -1.28f), new(0, .78f, -.80f));
            T.SeaClick(T.SeaLayout[1] / 2);
            T.SeaHover = 145;
            yield return null;
            T.SeaHover = 145;
            yield return Shot("tutma");
            for (int c = 0; c < 100 && T.HeldShip >= 0; c++) T.SeaClick(c);
            yield return Shot("biraktim");
            yield return new WaitForSeconds(2.5f);
            app.link.Send(Intent.PartyPlace, ids: T.SeaLayout);
            yield return Until(() => P.stage == 1, 8);
            var random = new System.Random(4);
            for (int i = 0; i < 26 && P.winners.Length == 0; i++)
            {
                yield return Until(() => P.turnSeat == app.View.me || P.winners.Length > 0, 40);
                if (P.winners.Length > 0) break;
                yield return new WaitForSeconds(1.7f);
                // Gerçek yerlere bakıp çoğunlukla isabet ettir: batma ve patlama görülsün.
                var fleet = app.link.Host.DevFleet(1 - app.View.me);
                var good = Enumerable.Range(0, 5).SelectMany(k => AmiralGame.CellsOf(k, fleet[k])).Where(c => P.enemy[c] == 0).ToArray();
                int cell = i % 4 == 3 || good.Length == 0 ? Enumerable.Range(0, 100).Where(c => P.enemy[c] == 0).OrderBy(_ => random.Next()).First() : good[0];
                T.SeaHover = cell;
                yield return null;
                T.SeaHover = cell;
                if (i < 2) yield return Shot($"nisan_{i}");
                app.link.Send(Intent.PartyShoot, cell);
                if (i % 3 == 0) { yield return new WaitForSeconds(.45f); yield return Shot($"gulle_{i}", i % 2 == 0); }
                if (i % 3 == 1) { yield return new WaitForSeconds(.98f); yield return Shot($"patlama_{i}", i % 2 == 0); }
                if (i % 4 == 3) { yield return new WaitForSeconds(2.2f); yield return Shot($"durum_{i}", i % 8 == 3); }
                if (i == 10) yield return Shot("yan2", false, new(1.2f, 1.75f, -1.5f), new(-.1f, .85f, -.35f));
            }
            yield return new WaitForSeconds(2f);
            yield return Shot("bitis");
            yield return Shot("bitis_ust", false, new(0, 2.25f, -.02f), Vector3.zero);
        }
    }
}
