using System.Collections;
using System.IO;
using Okey.Core;
using UnityEngine;

namespace Okey.Game
{
    // Geliştirici testi: -okeyHost -okeyGame 14|15 -okeyShots <klasör> dart ya da bilardoyu oynatıp kareler alır.
    // Rehber görselleri de (Resources/Rehber/g14_*, g15_*) buradan çıkar.
    internal static class SportShots
    {
        static Bootstrap app;
        static string folder;

        static void Interface(bool on)
        {
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = on;
        }

        static IEnumerator Shot(string name, bool ui = true, Vector3 pos = default, Vector3 look = default)
        {
            Interface(ui);
            app.board.ShotPose = pos == default ? null : (pos, Quaternion.LookRotation(look - pos));
            yield return null;
            yield return new WaitForEndOfFrame();
            yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return null;
            yield return null;
            app.board.ShotPose = null;
            Interface(true);
        }

        internal static IEnumerator Run(Bootstrap a, string to)
        {
            app = a;
            folder = to;
            Okey.Game.Interface.IgnoreFocus = true;
            Match.AutoplayHumans = false;
            yield return new WaitForSeconds(1.2f);
            if (app.View.game == RoomRules.Dart) yield return Dart();
            else yield return Pool();
            Debug.Log("OKEY salon kareleri bitti");
            Application.Quit();
        }

        static SportTable T => app.board.Sport;

        static IEnumerator Until(System.Func<bool> done, float limit)
        {
            float end = Time.time + limit;
            while (!done() && Time.time < end) yield return null;
        }

        static IEnumerator Dart()
        {
            // Odanın içi: kök atış çizgisinin ortası, tahta +Z yönünde.
            yield return Shot("salon_a", false, new(3.9f, 2.0f, -6.6f), new(-1.5f, 1.0f, 0));
            yield return Shot("salon_b", false, new(-3.6f, 1.75f, -.5f), new(2.5f, 1.2f, -3));
            yield return Shot("tahta", false, new(.35f, 1.80f, 1.35f), new(0, 1.70f, SportKit.Oche));
            yield return Shot("hat", false, new(1.55f, 1.75f, -1.35f), new(-.25f, 1.35f, 1.7f));
            for (int visit = 0; visit < 3; visit++)
            {
                yield return Until(() => T.MyTurn && T.Phase == SportTable.Sweep.Across, 25);
                for (int d = 0; d < 3; d++)
                {
                    yield return Until(() => T.Phase == SportTable.Sweep.Across, 4);
                    yield return new WaitForSeconds(.35f);
                    if (visit == 0) yield return Shot($"dart_x{d}", d != 1);
                    T.StopBar();
                    yield return new WaitForSeconds(.5f);
                    if (visit == 0) yield return Shot($"dart_y{d}", d != 1);
                    T.StopBar();
                    yield return new WaitForSeconds(.45f);
                    yield return Shot($"dart_{visit}_{d}");
                }
                yield return Until(() => !T.MyTurn, 8);
                for (int i = 0; i < 4; i++)
                {
                    yield return new WaitForSeconds(1.05f);
                    yield return Shot($"rakip_{visit}_{i}", i != 1);
                }
            }
        }

        static IEnumerator Pool()
        {
            float h = SportKit.Height;
            yield return Shot("salon_a", false, new(-1.9f, 2.2f, -7.2f), new(1.2f, .8f, 0));
            yield return Shot("salon_b", false, new(6.6f, 2.0f, 1.6f), new(-1, .7f, -1.6f));
            yield return Shot("salon_c", false, new(-2.6f, 1.9f, -1.6f), new(4.5f, 1.2f, -4.4f));
            yield return Shot("masa", false, new(-1.9f, 1.75f, -1.35f), new(.1f, h, 0));
            yield return Shot("delik", false, new(.55f, 1.12f, -.15f), new(1.0f, h, .5f));
            yield return Until(() => T.Aiming, 10);
            for (int turn = 0; turn < 5; turn++)
            {
                yield return Until(() => T.Aiming, 45);
                if (T.Placing)
                {
                    yield return new WaitForSeconds(.9f);
                    T.Hover(new Vector2(-.4f, .12f));
                    yield return Shot($"yerlestir_{turn}", turn % 2 == 0);
                    for (int i = 0; i < 40 && !T.PlaceFits; i++) T.Hover(new Vector2(Random.Range(-.8f, .8f), Random.Range(-.4f, .4f)));
                    T.Drop();
                    yield return new WaitForSeconds(.6f);
                }
                if (turn == 0) T.Aim += .6f;
                yield return new WaitForSeconds(.9f);
                yield return Shot($"nisan_{turn}");
                if (turn == 0) yield return Shot("nisan_sade", false);
                T.Side = .4f; T.Top = -.35f; T.Pull = .75f;
                yield return new WaitForSeconds(.25f);
                yield return Shot($"guc_{turn}");
                if (turn == 0)
                {
                    app.SetTopDown(true);
                    yield return new WaitForSeconds(.9f);
                    yield return Shot("yukaridan");
                    yield return Shot("yukaridan_sade", false);
                    app.SetTopDown(false);
                    yield return new WaitForSeconds(.5f);
                }
                T.Side = T.Top = 0;
                T.Pull = .8f;
                T.Strike(turn == 0 ? .95f : .55f);
                for (int i = 0; i < 4; i++) { yield return new WaitForSeconds(i == 0 ? .12f : .7f); yield return Shot($"vurus_{turn}_{i}"); }
                yield return Until(() => !T.Rolling, 20);
                yield return new WaitForSeconds(.3f);
                for (int i = 0; i < 7 && !T.Aiming; i++)
                {
                    yield return new WaitForSeconds(.8f);
                    if (i % 3 == 2) yield return Shot($"rakip_{turn}_{i}y", false, new(1.9f, 1.7f, -1.7f), new(-.2f, .95f, .1f));
                    else yield return Shot($"rakip_{turn}_{i}");
                }
            }
        }
    }
}
