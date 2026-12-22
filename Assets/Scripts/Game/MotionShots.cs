using System.Collections;
using System.IO;
using System.Linq;
using Okey.Core;
using UnityEngine;

namespace Okey.Game
{
    // Geliştirici testi: -okeyHost -okeyMotion <klasör> Okey masasındaki hareketleri art arda karelerle kaydeder ve çıkar:
    // dağıtım, atış, çekiş, açma, yüzler ve el sonu. Zaman sabit adımla ilerler, aralar hızlı geçilir.
    static class MotionShots
    {
        const float Step = 1f / 20f;

        public static IEnumerator Run(Bootstrap app, string folder)
        {
            Directory.CreateDirectory(folder);
            float limit = Time.realtimeSinceStartup + 80f;
            bool Late() => Time.realtimeSinceStartup > limit;
            while (!app.link && !Late()) yield return null;
            yield return new WaitForSeconds(1f);
            Time.captureDeltaTime = Step;
            if (app.link) app.link.Send(Intent.Start);
            while ((app.board == null || app.View?.playing != true) && !Late()) yield return null;

            var above = (new Vector3(0, 2.55f, -1.75f), Quaternion.Euler(56, 0, 0));
            var side = (new Vector3(1.5f, 1.75f, -1.6f), Quaternion.Euler(33, -42, 0));
            IEnumerator Burst(string name, int count, int every, (Vector3, Quaternion)? pose)
            {
                Time.timeScale = 1f;
                app.board.ShotPose = pose;
                for (int i = 0; i < count && app.board != null; i++)
                {
                    for (int k = 0; k < every; k++) yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{name}_{i:00}.png"));
                    yield return null;
                }
                if (app.board != null) app.board.ShotPose = null;
            }

            yield return Burst("dagit", 18, 3, above);
            int throws = 0, draws = 0, opens = 0, faces = 0;
            bool won = false;
            var seen = app.View;
            while (!Late() && !won)
            {
                Time.timeScale = 4f;
                yield return null;
                var v = app.View;
                if (v == null || v == seen || app.board == null) continue;
                bool threw = v.turns != seen.turns, opened = v.table.Length > seen.table.Length, drew = v.count < seen.count;
                bool ended = v.phase == Phase.HandEnd && seen.phase != Phase.HandEnd;
                seen = v;
                if (ended)
                {
                    won = v.winner >= 0;
                    if (won || throws >= 3 && !File.Exists(Path.Combine(folder, "deste_00.png")))
                        yield return Burst(won ? "bitis" : "deste", won ? 34 : 16, 4, null);
                    foreach (var _ in Enumerable.Range(0, 3)) yield return null;
                    app.link.Send(Intent.ConfirmEnd);
                }
                else if (opened && opens < 2) yield return Burst("ac" + opens++, 12, 2, opens == 1 ? above : side);
                else if (threw && throws < 4) yield return Burst("at" + throws++, 9, 1, throws % 2 == 1 ? side : null);
                else if (drew && draws < 2) yield return Burst("cek" + draws++, 9, 2, draws == 1 ? above : side);
                else if (faces < 1 && throws >= 4 && v.turn == v.me)
                {
                    faces++;
                    Match.AutoplayOkey = false; // sunucu beklesin, karakter değişikliği ezilmesin
                    // Karşıdaki koltukta sekiz karakterin yüzü yakından: konuşurken ve göz kırparken.
                    int front = (v.me + 2) % 4, own = v.chairs[front].avatar;
                    Time.timeScale = 1f;
                    for (int avatar = 0; avatar < Avatars.Count && !Late(); avatar++)
                    {
                        FaceRig.Force = (0f, 0f);
                        app.link.Host.ShowAvatar(front, avatar);
                        for (int i = 0; i < 22; i++) yield return null;
                        var head = app.board.RoomRoot.InverseTransformPoint(app.board.HeadWorld(front));
                        var eye = head + new Vector3(.05f, -.12f, -.62f);
                        var pose = (eye, Quaternion.LookRotation(head + Vector3.down * .15f - eye));
                        FaceRig.Force = (.8f, 0f);
                        yield return Burst("yuz" + avatar + "_konus", 1, 2, pose);
                        FaceRig.Force = (0f, 1f);
                        yield return Burst("yuz" + avatar + "_kirp", 1, 2, pose);
                    }
                    FaceRig.Force = null;
                    Match.AutoplayOkey = true;
                    app.link.Host.ShowAvatar(front, own);
                    yield return null;
                    seen = app.View;
                }
            }
            Debug.Log($"OKEY motion shots atis={throws} cekis={draws} acis={opens} bitis={won}");
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            Application.Quit();
        }
    }
}
