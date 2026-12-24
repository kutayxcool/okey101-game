using System.Collections;
using System.IO;
using UnityEngine;

namespace Okey.Game
{
    // Geliştirici testi: -okeyMasaShots <klasör> ikram, sesli konuşma ve kopma ekranlarını sırayla kaydeder.
    // Kurucuda (-okeyHost) sipariş verir ve Cemal'i izler; katılanda (-okeyJoin) ikramı yer, ses sayfasını açar.
    internal static class FriendShots
    {
        static string dir;

        static IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return null;
        }

        internal static IEnumerator Run(Bootstrap app, string folder)
        {
            dir = folder;
            Directory.CreateDirectory(folder);
            Interface.IgnoreFocus = true;
            float until = Time.time + 60;
            while (!app.link && Time.time < until) yield return null;
            bool host = app.Host;
            if (host)
            {
                while (Time.time < until && !(app.View?.chairs != null && Company(app))) yield return null; // arkadaş gelene kadar
                yield return new WaitForSeconds(1);
                app.link.Send(Intent.Start);
            }
            while ((app.board == null || app.View?.playing != true) && Time.time < until) yield return null;
            yield return new WaitForSeconds(5);
            if (host) yield return Host(app); else yield return Guest(app);
            Debug.Log("OKEY masa çekimi bitti");
            if (app.DropPlanned) { for (int i = 0; i < 16; i++) { yield return new WaitForSeconds(2); yield return Shot($"{(host ? "h" : "j")}9_kopma_{i:00}"); } }
            yield return new WaitForSeconds(1);
            Application.Quit();
        }

        static bool Company(Bootstrap app)
        {
            foreach (var c in app.View.chairs) if (!c.bot && !string.IsNullOrEmpty(c.name) && c.name != app.View.chairs[app.View.me].name) return true;
            return false;
        }

        static IEnumerator Host(Bootstrap app)
        {
            var v = app.View;
            int friend = 0, bot = 0;
            for (int s = 0; s < v.chairs.Length; s++) if (s != v.me && !string.IsNullOrEmpty(v.chairs[s].name)) { if (v.chairs[s].bot) bot = s; else friend = s; }
            app.Input.ShowEmote(true);
            yield return new WaitForSeconds(.4f);
            yield return Shot("h0_serit");
            app.Input.ShowEmote(false);
            app.OrderTreat(1, friend, 75);
            yield return new WaitForSeconds(.6f);
            yield return Shot("h1_siparis");
            // Cemal'in yürüyüşü, yandan.
            var cemal = app.board.Cemal;
            float end = Time.time + 24;
            for (int i = 0; Time.time < end && cemal != null; i++)
            {
                for (float t = 0; t < .9f; t += Time.deltaTime)
                {
                    var at = cemal.LocalPosition;
                    var from = at + cemal.Forward * 1.5f + Vector3.up * 1.62f + Vector3.Cross(Vector3.up, cemal.Forward) * .7f;
                    app.board.ShotPose = (from, Quaternion.LookRotation(at + Vector3.up * 1.1f - from));
                    yield return null;
                }
                yield return Shot($"h2_cemal_{i:00}");
                if (app.View.chairs[friend].coming == 0 && i > 2) end = Mathf.Min(end, Time.time + 1.5f);
            }
            yield return Plate(app, friend, "h3_kahve", 3);
            yield return new WaitForSeconds(3);
            app.OrderTreat(3, bot, 200);
            end = Time.time + 40;
            while (Time.time < end && app.View.chairs[bot].treat == 0) yield return null;
            yield return Plate(app, bot, "h4_kunefe", 2);
            end = Time.time + 25;
            while (Time.time < end && app.View.chairs[bot].bite == 2) yield return null;
            for (int i = 0; i < 8; i++) { yield return Shot($"h5_bot_yer_{i}"); yield return new WaitForSeconds(.22f); }
            yield return Plate(app, bot, "h6_yarim", 1);
            app.board.ShotPose = null;
        }

        static IEnumerator Plate(Bootstrap app, int seat, string name, int shots)
        {
            var yaw = Quaternion.Euler(0, -90 * seat, 0);
            var at = yaw * PlayerFigure.TreatAt;
            for (int i = 0; i < shots; i++)
            {
                var from = at + yaw * (i == 0 ? new Vector3(.25f, .55f, .45f) : i == 1 ? new Vector3(-.55f, 1.0f, 1.35f) : new Vector3(-.2f, .3f, .4f));
                app.board.ShotPose = (from, Quaternion.LookRotation((i == 1 ? yaw * new Vector3(-.35f, 1.15f, -1.6f) : at) - from));
                yield return new WaitForSeconds(.4f);
                yield return Shot($"{name}_{i}");
            }
        }

        static IEnumerator Guest(Bootstrap app)
        {
            yield return Shot("j0_konusan");
            app.ui.VoiceShot(true);
            yield return new WaitForSeconds(1);
            yield return Shot("j1_ses_sayfasi");
            app.ui.VoiceShot(false);
            float end = Time.time + 45;
            while (Time.time < end && app.View.chairs[app.View.me].treat == 0) yield return null;
            app.Input.Aim(new Vector2(-62, -48));
            yield return new WaitForSeconds(.8f);
            yield return Shot("j2_ikram");
            for (int b = 0; b < 2; b++)
            {
                app.link.Send(Intent.Prop, (int)PropState.Treat);
                for (int i = 0; i < 8; i++) { yield return new WaitForSeconds(.22f); yield return Shot($"j3_yudum{b}_{i}"); }
                yield return new WaitForSeconds(1);
            }
            yield return Shot("j4_bos");
            app.Input.Aim(Controls.Forward);
            yield return new WaitForSeconds(1);
        }
    }
}
