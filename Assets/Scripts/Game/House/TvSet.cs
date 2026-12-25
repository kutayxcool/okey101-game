using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Televizyon yayınlarının çekildiği küçük platolar: dizinin üç mekânı ve yarışma stüdyosu. Evin çok altında, kendi
    // ışık katmanındadır; yalnız o kanal açıkken kurulur ve kendi kamerasıyla çekilir.
    internal sealed class TvSet
    {
        const int Air = 31;
        internal readonly RenderTexture Frame;
        readonly Transform root;
        readonly Camera cam;
        internal readonly List<Folk> Cast = new();

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal TvSet(Transform parent, bool quiz)
        {
            root = Root(parent, "Yayın platosu", P(quiz ? 60 : 0, -80, 0));
            Frame = new RenderTexture(512, 384, 24, RenderTextureFormat.ARGB32) { name = "Plato", filterMode = FilterMode.Bilinear, antiAliasing = 2 };
            var c = Root(root, "Kamera").gameObject;
            cam = c.AddComponent<Camera>();
            cam.enabled = false;
            cam.targetTexture = Frame;
            cam.cullingMask = 1 << Air;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.03f, .04f, .08f);
            cam.nearClipPlane = .1f;
            cam.farClipPlane = 24;
            cam.fieldOfView = 30;
            cam.allowHDR = false;
            StreetKit.Materials();
            if (quiz) Studio(); else { Kitchen(Root(root, "Mutfak", P(0, 0, 0))); Corner(Root(root, "Sokak", P(14, 0, 0))); Tea(Root(root, "Kahve", P(28, 0, 0))); }
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.Layer(Air);
        }

        internal Folk Add(int style, int outfit, int hair, int seed)
        {
            var f = Folk.Create(root, style, Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit), Cosmetics.Slot.Hair, hair), seed);
            if (f == null) return null;
            f.Hands = FolkHands.Swing;
            foreach (var t in f.Frame.GetComponentsInChildren<Transform>(true)) t.gameObject.Layer(Air);
            Cast.Add(f);
            return f;
        }

        internal void Stand(Folk f, Vector3 at, float yaw, bool sits)
        {
            f.Frame.gameObject.SetActive(true);
            f.Frame.localPosition = at;
            f.Frame.localRotation = Quaternion.Euler(0, yaw, 0);
            f.Sitting = sits;
            for (int i = 0; i < 10; i++) f.Tick(.1f, 0); // kesme anında duruş hazır olsun
        }

        internal void Shoot(Vector3 from, Vector3 to, float lens)
        {
            cam.fieldOfView = lens;
            cam.transform.localPosition = from;
            cam.transform.localRotation = Quaternion.LookRotation(to - from);
            // Platonun havası evinkinden bağımsızdır: gece yarısı da aynı aydınlıkta çekilir.
            var (ambient, fog) = (RenderSettings.ambientLight, RenderSettings.fog);
            RenderSettings.ambientLight = new Color(.36f, .36f, .40f);
            RenderSettings.fog = false;
            cam.Render();
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = fog;
        }

        internal void Free()
        {
            cam.targetTexture = null;
            Frame.Release();
            Object.Destroy(Frame);
            Object.Destroy(root.gameObject);
        }

        // ---------- Işık ----------

        static void Key(Transform p, float pitch, float yaw, float power, Color color)
        {
            var l = Root(p, "Plato ışığı").gameObject.AddLight();
            l.transform.localRotation = Quaternion.Euler(pitch, yaw, 0);
            l.type = LightType.Spot;
            l.spotAngle = 100;
            l.innerSpotAngle = 60;
            l.range = 14;
            l.transform.localPosition = P(0, 1.2f, 0) - l.transform.localRotation * Vector3.forward * 5;
            l.intensity = power;
            l.color = color;
            l.shadows = LightShadows.None;
            l.Only(1 << Air);
        }

        // ---------- Dizinin mekânları ----------

        static void Room(Transform g, int wall, Material floor, float w = 5.2f, float d = 3.4f)
        {
            Piece(g, P(-w / 2, -.1f, -d / 2), P(w / 2, 0, d / 2), floor);
            Piece(g, P(-w / 2, 0, -d / 2 - .1f), P(w / 2, 2.9f, -d / 2), StreetKit.Plaster(wall));
            foreach (int s in new[] { -1, 1 }) Piece(g, P(s * w / 2 - .05f, 0, -d / 2), P(s * w / 2 + .05f, 2.9f, d / 2), StreetKit.Plaster(wall));
            Piece(g, P(-w / 2, 0, -d / 2), P(w / 2, .10f, -d / 2 + .02f), Finish(0x4a2c18, .4f));
            Key(g, 34, 160, 22, new Color(1, .92f, .78f));
            Key(g, 26, 214, 13, new Color(.80f, .88f, 1));
        }

        static void Piece(Transform g, Vector3 a, Vector3 b, Material m) => StreetKit.Piece(g, a, b, m, 2, false, "Plato");

        static void Kitchen(Transform g)
        {
            Room(g, 0xe8c98a, Planks);
            // Tezgâh, ocak, raf, pencere, takvim.
            Soft(g, P(-1.25f, .44f, -1.42f), P(2.2f, .88f, .52f), .02f, Finish(0x4f8a86, .4f));
            Soft(g, P(-1.25f, .90f, -1.42f), P(2.3f, .05f, .58f), .012f, Finish(0xe6e0d2, .5f));
            for (int i = 0; i < 4; i++) Soft(g, P(-2.05f + i * .54f, .46f, -1.155f), P(.48f, .66f, .012f), .006f, Finish(0x67a29d, .4f));
            Soft(g, P(-1.25f, 1.62f, -1.56f), P(1.9f, .04f, .24f), .008f, Finish(0x7a4a28, .4f));
            for (int i = 0; i < 6; i++) Put(g, "Kavanoz", Turned(new Vector2(0, 170), new Vector2(40, 170), new Vector2(52, 140), new Vector2(52, 0), new Vector2(0, 0)), Finish(new[] { 0xc8503a, 0xe0b050, 0x6a8a48 }[i % 3], .6f), P(-2.0f + i * .30f, 1.64f, -1.56f));
            Put(g, "Çaydanlık", Turned(new Vector2(0, 230), new Vector2(20, 226), new Vector2(60, 190), new Vector2(105, 90), new Vector2(100, 10), new Vector2(0, 0)), Finish(0xc4ccd4, .8f, .6f), P(-1.5f, .93f, -1.42f));
            Window(g, P(.95f, 1.62f, -1.68f), 0x9fd0ec);
            Soft(g, P(2.05f, 1.75f, -1.67f), P(.34f, .46f, .012f), .004f, Finish(0xf4efe2, .1f));
            StreetKit.Sign(g, "24", P(2.05f, 1.70f, -1.655f), .20f, new Color(.7f, .1f, .1f), 180);
            Table(g, P(.35f, 0, .05f), 0xf0e8d8);
        }

        static void Window(Transform g, Vector3 at, int sky)
        {
            Box(g, at, P(1.16f, .96f, .03f), sky, true);
            foreach (float x in new[] { -.58f, 0, .58f }) Box(g, at + P(x, 0, .025f), P(.05f, 1.0f, .04f), 0xf4f0e6);
            foreach (float y in new[] { -.48f, 0, .48f }) Box(g, at + P(0, y, .025f), P(1.2f, .05f, .04f), 0xf4f0e6);
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 4; i++) Put(g, "Perde", Tube(new[] { at + P(s * (.50f + i * .07f), .62f, .07f), at + P(s * (.54f + i * .075f), -.60f, .07f) }, i % 2 == 0 ? .042f : .034f, 6), Finish(0xc8505a, .1f));
        }

        static void Table(Transform g, Vector3 at, int cloth)
        {
            Soft(g, at + P(0, .73f, 0), P(1.15f, .05f, .72f), .02f, Finish(cloth, .15f));
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Box(g, at + P(x * .50f, .35f, z * .29f), P(.05f, .70f, .05f), 0x5a3a20);
            foreach (int x in new[] { -1, 1 })
            {
                Thonet(g, at + P(x * .86f, 0, 0), -x * 90);
                Put(g, "Bardak", Turned(new Vector2(0, 86), new Vector2(24, 86), new Vector2(17, 50), new Vector2(24, 14), new Vector2(20, 0), new Vector2(0, 0)), Finish(0xa8330f, .85f), at + P(x * .28f, .765f, .06f));
                Disc(g, at + P(x * .28f, .760f, .06f), .11f, .008f, 0xf2ece0);
            }
        }

        static void Corner(Transform g)
        {
            Piece(g, P(-2.8f, -.1f, -1.9f), P(2.8f, 0, 2), StreetKit.Plaster(0x8a8478));
            Piece(g, P(-2.8f, 0, -2.0f), P(2.8f, 3.2f, -1.9f), Siding);
            Key(g, 40, 168, 24, new Color(1, .94f, .80f));
            Key(g, 20, 220, 12, new Color(.78f, .86f, 1));
            // Bakkal dükkânı: tente, kapı, kasalar, sokak lambası, sardunyalar.
            for (int i = 0; i < 9; i++) StreetKit.Slant(g, -2.4f + i * .34f, -2.06f + i * .34f, -1.9f, 2.45f, -1.15f, 2.10f, .02f, Finish(i % 2 == 0 ? 0x2f7a4a : 0xf0e8d4, .1f));
            Box(g, P(-1.45f, 1.45f, -1.88f), P(1.6f, 1.2f, .03f), 0xffdf9a, true);
            foreach (float x in new[] { -2.27f, -1.45f, -.63f }) Box(g, P(x, 1.45f, -1.86f), P(.06f, 1.3f, .05f), 0x2f4a38);
            StreetKit.Sign(g, "ÇİÇEK BAKKAL", P(-.9f, 2.74f, -1.88f), .30f, new Color(.98f, .90f, .62f), 180);
            Soft(g, P(1.35f, 1.08f, -1.86f), P(.95f, 2.1f, .06f), .02f, Finish(0x7a2f28, .4f));
            Ball(g, P(1.02f, 1.05f, -1.80f), Vector3.one * .06f, 0xd8b060);
            for (int k = 0; k < 3; k++)
            {
                Soft(g, P(-2.05f + k * .56f, .22f, -1.52f), P(.50f, .30f, .40f), .01f, Finish(0xa8794a, .1f));
                for (int i = 0; i < 9; i++) Ball(g, P(-2.2f + k * .56f + i % 3 * .15f, .40f, -1.64f + i / 3 * .12f), Vector3.one * .13f, new[] { 0xe8622a, 0xd02a30, 0x7ab03a }[k]);
            }
            Put(g, "Direk", Tube(new[] { P(2.35f, 0, -1.2f), P(2.35f, 3.1f, -1.2f) }, .045f, 8), Finish(0x20262a, .4f));
            Ball(g, P(2.35f, 2.95f, -1.2f), Vector3.one * .26f, 0xffe6b0, true);
        }

        static void Tea(Transform g)
        {
            Room(g, 0x8fa88a, CreamTile);
            Piece(g, P(-2.6f, 0, -1.69f), P(2.6f, 1.05f, -1.66f), Finish(0x4a2c18, .4f));
            Window(g, P(-1.35f, 1.72f, -1.68f), 0x2a3a66);
            Soft(g, P(.55f, 1.80f, -1.66f), P(.92f, .64f, .03f), .01f, Finish(0x6a4220, .4f));
            Box(g, P(.55f, 1.80f, -1.64f), P(.80f, .52f, .01f), 0x6a8a94);
            Ball(g, P(.70f, 1.86f, -1.634f), P(.16f, .16f, .01f), 0xf2d890);
            StreetKit.Sign(g, "VERESİYE YOKTUR", P(1.85f, 1.95f, -1.65f), .10f, new Color(.95f, .92f, .82f), 180);
            Table(g, P(.1f, 0, .05f), 0x2a6b50);
            Ball(g, P(0, 2.55f, -.3f), Vector3.one * .20f, 0xfff0c4, true);
            Put(g, "Kordon", Tube(new[] { P(0, 2.62f, -.3f), P(0, 2.95f, -.3f) }, .008f, 4), Finish(0x20160e, .2f));
        }

        // ---------- Yarışma stüdyosu ----------

        void Studio()
        {
            var g = Root(root, "Stüdyo");
            Piece(g, P(-3.4f, -.1f, -2.4f), P(3.4f, 0, 2.4f), Finish(0x141a44, .85f, .2f));
            Piece(g, P(-3.4f, 0, -2.5f), P(3.4f, 3.6f, -2.4f), Finish(0x101642, .3f));
            for (int i = 0; i < 7; i++)
            {
                float x = -3.0f + i;
                Box(g, P(x, 1.7f, -2.38f), P(.05f, 3.4f, .03f), i % 2 == 0 ? 0x3a6cff : 0x8a4aff, true);
            }
            // Ortada iç içe ışıklı halkalar.
            foreach (var (r, c) in new[] { (1.25f, 0xffc84a), (1.02f, 0x4a8aff), (.80f, 0xffc84a) })
            {
                var ring = new List<Vector3>();
                for (int i = 0; i < 40; i++) { float a = i / 40f * Mathf.PI * 2; ring.Add(P(Mathf.Cos(a) * r, 1.95f + Mathf.Sin(a) * r, -2.30f)); }
                Put(g, "Halka", Tube(ring, .022f, 6, true), Paint(c, true));
            }
            Soft(g, P(0, .52f, .20f), P(1.25f, 1.04f, .42f), .05f, Finish(0x2430a0, .7f, .2f));
            Box(g, P(0, .60f, .415f), P(1.05f, .05f, .01f), 0xffc84a, true);
            Soft(g, P(0, 1.06f, .20f), P(1.38f, .05f, .52f), .02f, Finish(0xe8ecff, .8f));
            Key(g, 32, 164, 24, new Color(1, .94f, .84f));
            Key(g, 24, 214, 14, new Color(.62f, .72f, 1));
        }
    }
}
