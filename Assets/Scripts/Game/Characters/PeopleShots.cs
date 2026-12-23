using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Geliştirici testi: -okeyPeopleShots <klasör> bütün kişileri boş bir sahnede dizer; boylarını, yüzlerini,
    // duruşlarını, kıyafetlerini ve şapkalarını PNG olarak kaydeder ve çıkar.
    internal static class PeopleShots
    {
        static readonly Vector3 Stage = new(0, -80, 0);
        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal static IEnumerator Run(string folder)
        {
            Directory.CreateDirectory(folder);
            yield return new WaitForSeconds(1.5f);
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            RenderSettings.ambientLight = new Color(.34f, .34f, .37f);
            var root = Root(null, "Kişiler", Stage);
            Disc(root, P(0, -.02f, 0), 16, .04f, 0x6d6a66);
            Box(root, P(0, 3, -5), P(24, 8, .1f), 0x7c7a78);
            foreach (var (x, y, power, warm) in new[] { (38f, 205f, 1.5f, true), (14f, 130f, .5f, false) })
            {
                var sun = Root(root, "Işık").gameObject.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = power;
                sun.color = warm ? new Color(1, .95f, .87f) : new Color(.8f, .88f, 1);
                sun.shadows = warm ? LightShadows.Soft : LightShadows.None;
                sun.transform.rotation = Quaternion.Euler(x, y, 0);
            }
            var cam = Root(root, "Kamera").gameObject.AddComponent<Camera>();
            cam.depth = 100;
            cam.nearClipPlane = .05f;
            cam.farClipPlane = 60;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
            var folk = new List<Folk>();
            var others = new List<GameObject>();
            Transform stage = null;
            void Clear()
            {
                if (stage) Object.Destroy(stage.gameObject);
                folk.Clear();
                stage = Root(root, "Takım");
            }
            Folk Put(GameObject prefab, int look, Vector3 at, float yaw = 0)
            {
                var f = Folk.Create(stage, prefab, look, 11 + folk.Count * 7);
                if (f == null) return null;
                f.Frame.localPosition = at;
                f.Frame.localRotation = Quaternion.Euler(0, yaw, 0);
                folk.Add(f);
                return f;
            }
            IEnumerator Shot(string name, Vector3 eye, Vector3 at, float fov, float speed = 0, float seconds = 1.6f)
            {
                cam.fieldOfView = fov;
                cam.transform.position = Stage + eye;
                cam.transform.LookAt(Stage + at);
                float until = Time.time + seconds;
                while (Time.time < until)
                {
                    foreach (var f in folk) f.Tick(Time.deltaTime, speed);
                    yield return null;
                }
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
                yield return null;
            }

            var art = RoomArt.Current;
            var all = new List<GameObject>(art.characters) { art.cemalDayi, art.lady };
            int Look(int outfit, int hair = 0) => Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit), Cosmetics.Slot.Hair, hair);

            // Boylar: önden, yandan, arkadan.
            foreach (var (name, yaw) in new[] { ("boy_on", 0f), ("boy_yan", 70f), ("boy_arka", 180f) })
            {
                Clear();
                for (int i = 0; i < all.Count; i++) Put(all[i], i == 9 ? Look(0, 1) : 0, P(3.6f - i * .8f, 0, 0), yaw);
                yield return Shot(name, P(0, 1.2f, 7.4f), P(0, .92f, 0), 34);
            }
            // Yüzler: sakin, güler, üzgün, konuşur, kırpar.
            foreach (var (name, mood, jaw, blink) in new[] { ("yuz_sakin", 0f, 0f, 0f), ("yuz_guler", 1f, 0f, 0f), ("yuz_uzgun", -1f, 0f, 0f), ("yuz_konusur", 0f, .9f, 0f), ("yuz_kirpar", 0f, 0f, 1f) })
            {
                Clear();
                FaceRig.Force = jaw > 0 || blink > 0 ? (jaw, blink) : null;
                for (int i = 0; i < all.Count; i++)
                {
                    var f = Put(all[i], i == 9 ? Look(0, 1) : 0, P(1.10f - i % 5 * .55f, i < 5 ? .62f : 0, i < 5 ? -.5f : 0));
                    f.Mood = mood;
                    f.Look = Stage + P(f.Frame.localPosition.x * .6f, 1.5f, 6);
                }
                yield return Shot(name, P(0, 1.78f, 4.6f), P(0, 1.76f, 0), 21);
            }
            FaceRig.Force = null;
            // Duruşlar: ayakta ve otururken.
            var hands = (FolkHands[])System.Enum.GetValues(typeof(FolkHands));
            foreach (bool sitting in new[] { false, true })
                for (int page = 0; page * 6 < hands.Length; page++)
                {
                    Clear();
                    for (int i = 0; i < 6 && page * 6 + i < hands.Length; i++)
                    {
                        var f = Put(all[(page * 6 + i) % 8], 0, P(2.4f - i * .96f, 0, 0), 24);
                        f.Hands = hands[page * 6 + i];
                        f.Sitting = sitting;
                        if (sitting) Box(stage, P(2.4f - i * .96f, .23f, -.08f), P(.44f, .46f, .44f), 0x4a3020);
                    }
                    yield return Shot((sitting ? "otur_" : "durus_") + page, P(0, 1.25f, 5.6f), P(0, .92f, 0), 34);
                }
            // Yürüyüş.
            Clear();
            for (int i = 0; i < 8; i++) Put(all[i], 0, P(2.6f - i * .75f, 0, 0), 62);
            yield return Shot("yuruyus", P(0, 1.2f, 5.8f), P(0, .9f, 0), 36, 1.2f);
            // Takılar ve kıyafet renkleri.
            Clear();
            for (int i = 0; i < 8; i++)
            {
                int look = 0;
                for (int s = 0; s < Cosmetics.Count; s++) if ((Cosmetics.Slot)s != Cosmetics.Slot.Hair) look = Cosmetics.Set(look, (Cosmetics.Slot)s, 1 + (i + s) % (Cosmetics.Options[s].Length - 1));
                Put(all[i], look, P(2.1f - i * .6f, 0, 0), 10).Hands = i % 2 == 0 ? FolkHands.Clap : FolkHands.Point;
            }
            yield return Shot("taki", P(0, 1.3f, 3.9f), P(0, 1.05f, 0), 40);
            // Kadınlar: saç renkleri, gece elbisesi, işçi kıyafeti.
            Clear();
            for (int i = 0; i < 6; i++)
            {
                var f = Put(art.lady, Look(i + 1, 1 + i % 5), P(2.1f - i * .84f, 0, 0), 12 - i * 6);
                if (i is 1 or 2 or 3) f.Evening(new[] { 0x8a1230, 0x1c3a7a, 0x5a1a5e }[i - 1]);
                if (i > 3) f.Uniform(i - 4, PlaceKit.Finish(0x1c2a40, .2f), PlaceKit.Finish(0xd2a142, .5f));
                f.Mood = .6f;
            }
            yield return Shot("kadin", P(0, 1.25f, 5.0f), P(0, .92f, 0), 34);
            // İşçi kıyafetleri, polis ve soyguncu.
            Clear();
            for (int i = 0; i < 6; i++)
            {
                var f = Put(all[i < 4 ? new[] { 0, 1, 5, 6 }[i] : 3], i == 4 ? Look(1) : i == 5 ? Look(Cosmetics.BlackSuit) : 0, P(2.1f - i * .84f, 0, 0), 14);
                if (i < 4) f.Uniform(i, PlaceKit.Finish(0x1f4a3a, .2f), PlaceKit.Finish(0xd2a142, .5f));
                else if (i == 4) OwnDen.Cap(f);
                else PalaceLife.Mask(f);
            }
            yield return Shot("isci", P(0, 1.25f, 5.0f), P(0, .92f, 0), 34);
            // Gövdesi DealerFigure olanlar: koruma gözlüğü ve çalgıcılar.
            Clear();
            SalonDress.Shades(PlaceKit.Stand(stage, "Koruma", P(1.8f, 0, 0), 0, 3, 1, 1));
            SalonDress.Gown(PlaceKit.Stand(stage, "Hostes", P(.9f, 0, 0), 0, 2, 4, 1, 3), 0x7a1230);
            Musician.Add(PlaceKit.Stand(stage, "Keman", P(0, 0, 0), 0, 0, 0, 0), Musician.Kind.Violin);
            Musician.Add(PlaceKit.Stand(stage, "Klarnet", P(-.9f, 0, 0), 0, 7, 0, 0), Musician.Kind.Clarinet);
            Musician.Add(PlaceKit.Stand(stage, "Kontrbas", P(-1.9f, 0, 0), 0, 1, 0, 0), Musician.Kind.Bass);
            yield return Shot("calgi", P(0, 1.3f, 4.6f), P(0, .95f, 0), 36);
            // Cemal Dayı: boş, tepsiyle, çay uzatırken.
            Clear();
            var cemal = new CemalBody[3];
            for (int i = 0; i < 3; i++) { cemal[i] = new CemalBody(stage, P(1.0f - i, 0, 0), 20, 1); cemal[i].ShowTea(i > 0); if (i == 0) cemal[i].DropTray(); }
            float end = Time.time + 1.6f;
            while (Time.time < end) { cemal[0].Idle(Time.deltaTime); cemal[1].Idle(Time.deltaTime); cemal[2].Serve(Time.deltaTime, 1); yield return null; }
            yield return Shot("cemal", P(0, 1.3f, 3.6f), P(0, .95f, 0), 36, 0, .05f);
            RenderSettings.fog = fog;
            Debug.Log("OKEY kişiler tamam");
            Application.Quit();
        }
    }
}
