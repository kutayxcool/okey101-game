using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Devriye arabası, yol çevirmesi ve köşe başının eşyaları.
    internal static class PatrolKit
    {
        const int White = 0xf4f5ee, Navy = 0x12336a, Black = 0x202632, Orange = 0xff641c;
        const int Red = 0xce2634, Chrome = 0xb7c4cb, Leather = 0x733f29;
        static readonly int[] Sides = { -1, 1 };
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Transform Pad(Transform p, Vector3 at, Vector3 size, float r, int rgb, string name) =>
            Soft(p, at, size, r, Finish(rgb, .48f), name);

        // TextMesh önü yerel -Z. Verilen nokta baskı yüzeyinin merkezidir.
        static Font font;
        static void Label(Transform p, Vector3 face, float yaw, string value, float w, float h, int rgb = White)
        {
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var t = Group(p, value, face, yaw);
            t.localPosition -= t.localRotation * Vector3.forward * .004f;
            var m = t.gameObject.AddComponent<TextMesh>();
            m.font = font;
            m.fontSize = 80;
            m.fontStyle = FontStyle.Bold;
            m.anchor = TextAnchor.MiddleCenter;
            m.color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            m.text = value;
            var renderer = t.GetComponent<Renderer>();
            renderer.sharedMaterial = TableText(font);
            var b = renderer.localBounds;
            var scale = V(w / Mathf.Max(.001f, b.size.x), h / Mathf.Max(.001f, b.size.y), 1);
            t.localScale = scale;
            t.localPosition -= t.localRotation * Vector3.Scale(scale, V(b.center.x, b.center.y, 0));
        }

        internal sealed class Cruiser
        {
            public Transform Root;
            public Transform[] Wheels = new Transform[4];
            internal readonly Renderer[] lenses = new Renderer[2], headlights = new Renderer[2];
            internal readonly Light[] flashes = new Light[2], beams = new Light[2];

            public void Roll(float metres)
            {
                foreach (var w in Wheels) w.Rotate(Vector3.right, metres / .32f * Mathf.Rad2Deg, Space.Self);
            }

            public void Lights(bool on, float time)
            {
                for (int i = 0; i < 2; i++)
                {
                    bool bright = on && (Mathf.FloorToInt(time * 6) & 1) == i;
                    flashes[i].enabled = on;
                    flashes[i].intensity = bright ? 5 : .08f;
                    lenses[i].sharedMaterial = bright ? Paint(i == 0 ? 0x419aff : 0xff4440, true)
                        : Finish(i == 0 ? 0x163977 : 0x771523, .92f);
                }
            }

            public void Head(bool on)
            {
                for (int i = 0; i < 2; i++)
                {
                    beams[i].enabled = on;
                    headlights[i].sharedMaterial = on ? Paint(0xfff6d2, true) : Finish(0x9aaebd, .94f);
                }
            }
        }

        // Camın kesitleri yukarı doğru daralır, ön cam arkaya yatar.
        static Mesh glass, star;
        static Mesh Cabin()
        {
            var v = new List<Vector3>();
            var tris = new List<int>();
            const int n = 24;
            void Ring(float y, float x, float z, float offset)
            {
                int start = v.Count;
                for (int j = 0; j < n; j++)
                {
                    float a = (j / 6 * 90 + j % 6 * 18) * Mathf.Deg2Rad;
                    float dx = j / 6 is 0 or 3 ? 1 : -1;
                    float dz = j < 12 ? 1 : -1;
                    v.Add(V(dx * (x - .14f) + .14f * Mathf.Cos(a), y,
                        offset + dz * (z - .14f) + .14f * Mathf.Sin(a)));
                    if (start == 0) continue;
                    int b = start + j, c = start + (j + 1) % n;
                    tris.AddRange(new[] { b-n, b, c, b-n, c, c-n });
                }
            }
            Ring(.97f, .795f, 1.36f, -.12f);
            Ring(1.04f, .785f, 1.31f, -.13f);
            Ring(1.36f, .674f, .929f, -.21f);
            Ring(1.39f, .65f, .88f, -.22f);
            var mesh = new Mesh { name = "Panoramik cam" };
            mesh.SetVertices(v);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        static Mesh Star()
        {
            var points = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = (90 + i * 36) * Mathf.Deg2Rad;
                points[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? .076f : .034f);
            }
            return Prism(points, .002f);
        }

        internal static Cruiser Car(Transform p)
        {
            var t = Root(p, "Devriye");
            var car = new Cruiser { Root = t };
            Pad(t, V(0,.81f,0), V(1.75f,.32f,4.2f), .072f, White, "Kaporta");
            Pad(t, V(0,.45f,0), V(1.73f,.4f,2.02f), .065f, White, "Kapılar");
            foreach (int s in Sides)
                Pad(t, V(0,.45f,s*1.36f), V(1.27f,.39f,.7f), .04f, Black, "Aks yuvası");
            if (!glass) glass = Cabin();
            if (!star) star = Star();
            Put(t, "Cam", glass, Finish(0x162d42,.96f,.24f));
            Pad(t, V(0,1.42f,-.22f), V(1.37f,.06f,1.84f), .029f, White, "Tavan");
            Pad(t, V(0,1.47f,-.1f), V(1.08f,.04f,.22f), .017f, Black, "Işık rayı");
            int wheel = 0;
            for (int i = 0; i < 2; i++)
            {
                int s = Sides[i];
                Pad(t, V(s*.882f,.81f,0), V(.014f,.17f,3.99f), .006f, Navy, "Şerit");
                Label(t, V(s*.889f,.81f,.12f), -90*s, "POLİS", .59f,.126f);
                Put(t, "Yıldız", star, Paint(White), V(s*.889f,.81f,-.34f)).localEulerAngles = V(-90,-90*s,0);
                Pad(t, V(s*.922f,.85f,.89f), V(.066f,.05f,.072f), .008f, Black, "Ayna kolu");
                Pad(t, V(s*1.037f,.85f,.89f), V(.164f,.108f,.215f), .034f, White, "Ayna");
                Pad(t, V(s*1.045f,.85f,.7795f), V(.115f,.069f,.006f), .002f, Black, "Ayna camı");
                foreach (int z in Sides)
                {
                    var w = car.Wheels[wheel++] = Root(t,"Tekerlek",V(s*.745f,.32f,z*1.36f));
                    Disc(w,default,.64f,.22f,0x191b21).localEulerAngles = V(0,0,90);
                    Disc(w,V(s*.122f,0,0),.412f,.024f,Chrome).localEulerAngles = V(0,0,90);
                    Pad(w,V(s*.14f,0,0),V(.012f,.32f,.067f),.005f,Navy,"Jant");
                }
                Pad(t,V(0,.45f,s*1.9f),V(1.71f,.4f,.38f),.06f,White,"Etek");
                Pad(t,V(0,.35f,s*2.12f),V(1.61f,.13f,.06f),.026f,Black,"Tampon");
                Pad(t,V(0,.537f,s*2.1f),V(.48f,.142f,.02f),.009f,White,"Plaka");
                Label(t,V(0,.537f,s*2.11f),s>0 ? 180 : 0,"155",.25f,.096f,Navy);
                Pad(t,V(s*.59f,.805f,-2.12f),V(.34f,.139f,.04f),.019f,Red,"Stop");
                car.headlights[i] = Pad(t,V(s*.59f,.805f,2.12f),V(.34f,.139f,.04f),.019f,Chrome,"Far").GetComponent<Renderer>();
                var l = car.beams[i] = Lamp(t,V(s*.59f,.805f,2.16f),8,new Color(1,.94f,.8f),18);
                l.type = LightType.Spot;
                l.spotAngle = 48;
                l.transform.localEulerAngles = V(8,0,0);
                car.lenses[i] = Pad(t,V(s*.263f,1.54f,-.1f),V(.51f,.1f,.2f),.036f,Navy,"Çakar").GetComponent<Renderer>();
                car.flashes[i] = Lamp(t,V(s*.29f,1.64f,-.1f),0,i==0 ? new Color(.1f,.32f,1) : Color.red,5);
            }
            Pad(t,V(0,.81f,2.114f),V(.74f,.165f,.028f),.013f,Black,"Izgara");
            car.Head(false);
            car.Lights(false,0);
            return car;
        }

        internal static Transform Barrier(Transform p, Vector3 at, float yaw, float width)
        {
            var t = Group(p,"Bariyer",at,yaw);
            width = Mathf.Max(.32f,width);
            foreach (int s in Sides)
            {
                float x = s*(width*.5f-.08f);
                Pad(t,V(x,.045f,0),V(.15f,.09f,.56f),.03f,Black,"Ayak");
                Pad(t,V(x,.36f,0),V(.075f,.54f,.075f),.014f,Orange,"Dikme");
            }
            Pad(t,V(0,.78f,0),V(width,.3f,.09f),.025f,Orange,"Kiriş");
            int count = Mathf.Max(1,Mathf.FloorToInt(width/.43f));
            float step = width/count;
            for (int j = 0; j < count; j++)
                foreach (int s in Sides)
                    Pad(t,V((j+.5f-count*.5f)*step,.78f,s*.048f),V(step*.38f,.232f,.006f),.002f,White,"Reflektör")
                        .localEulerAngles = V(0,0,-19);
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = V(0,.465f,0);
            box.size = V(width,.93f,.17f);
            Disc(t,V(0,.96f,0),.15f,.06f,Black);
            var bulb = Ball(t,V(0,1.065f,0),V(.15f,.15f,.15f),0xffb410);
            var blink = t.gameObject.AddComponent<PatrolBlink>();
            blink.bulb = bulb.GetComponent<Renderer>();
            blink.lightSource = Lamp(t,V(0,1.17f,0),1.7f,new Color(1,.59f,.04f),2.6f);
            return t;
        }

        static Mesh lower, band, tip;
        internal static Transform Cone(Transform p, Vector3 at)
        {
            var t = Root(p,"Koni",at);
            Pad(t,V(0,.03f,0),V(.42f,.06f,.42f),.023f,Black,"Taban");
            if (!lower)
            {
                lower = Lathe(new(165,60),new(110,280));
                band = Lathe(new(110,280),new(80,400));
                tip = Lathe(new(80,400),new(35,580),new(28,590),new(0,590));
            }
            Put(t,"Gövde",lower,Paint(Orange));
            Put(t,"Şerit",band,Paint(White));
            Put(t,"Uç",tip,Paint(Orange));
            return t;
        }

        static void Round(Transform t, float y, float z, float diameter, float depth, int rgb)
        {
            Disc(t,V(0,y,z),diameter,depth,rgb).localEulerAngles = V(90,0,0);
        }

        internal static Transform StopBoard(Transform p, Vector3 at, float yaw)
        {
            var t = Group(p,"Kontrol",at,yaw);
            Pad(t,V(0,.05f,0),V(.6f,.1f,.46f),.038f,Black,"Kaide");
            Disc(t,V(0,.88f,0),.057f,1.56f,Chrome);
            Pad(t,V(0,1.42f,-.0585f),V(.92f,.52f,.06f),.028f,White,"Çerçeve");
            Pad(t,V(0,1.42f,-.0945f),V(.87f,.47f,.012f),.005f,Red,"Levha");
            Label(t,V(0,1.505f,-.1005f),0,"DUR",.417f,.173f);
            Label(t,V(0,1.375f,-.1005f),0,"·",.025f,.025f);
            Label(t,V(0,1.285f,-.1005f),0,"POLİS KONTROLÜ",.773f,.093f);
            return t;
        }

        internal static Transform Paddle(Transform p)
        {
            var t = Root(p,"El levhası");
            Disc(t,V(0,.095f,0),.032f,.36f,Black);
            Round(t,.29f,-.03f,.284f,.028f,White);
            Round(t,.29f,-.047f,.252f,.006f,Red);
            Label(t,V(0,.29f,-.05f),0,"DUR",.195f,.074f);
            return t;
        }

        internal static Transform Block(Transform p, Vector3 at, float yaw, float half)
        {
            var t = Group(p,"Çevirme",at,yaw);
            float width = Mathf.Max(.32f,half-.55f);
            foreach (int s in Sides)
            {
                Barrier(t,V(s*(.55f+width/2),0,0),0,width);
                Cone(t,V(s*.79f,0,-.83f));
                Cone(t,V(s*Mathf.Max(.79f,half-.24f),0,-1.65f));
            }
            StopBoard(t,V(1.04f,0,.67f),0);
            return t;
        }

        static Mesh lantern;
        internal static Transform Case(Transform p, Vector3 at, float yaw, out Transform lid)
        {
            var t = Group(p,"Bavul tezgâhı",at,yaw);
            foreach (int s in Sides)
            {
                // Makas kolları yan yana iki ayrı düzlemde.
                foreach (int d in Sides)
                {
                    float x = s*(.4f+d*.021f);
                    Line(t,V(x,.0098f,d*.23f),V(x,.6902f,-d*.23f),.035f,Black);
                }
                Disc(t,V(s*.4485f,.35f,0),.056f,.02f,Chrome).localEulerAngles = V(0,0,90);
            }
            Pad(t,V(0,.723f,0),V(1.14f,.046f,.6f),.018f,Trim,"Tabla");
            var tray = Root(t,"Bavul",V(-.13f,.746f,0));
            Pad(tray,V(0,.025f,0),V(.84f,.05f,.52f),.019f,Leather,"Deri taban");
            foreach (int s in Sides)
            {
                Pad(tray,V(s*.405f,.102f,0),V(.03f,.104f,.52f),.009f,Leather,"Yan");
                Pad(tray,V(0,.102f,s*.245f),V(.78f,.104f,.03f),.008f,Leather,"Kenar");
                Pad(tray,V(s*.27f,.105f,-.268f),V(.06f,.075f,.016f),.006f,0xdbae60,"Kilit");
            }
            for (int row = -1; row <= 1; row++)
                for (int col = -3; col <= 3; col++)
                {
                    float x = col*.108f, z = row*.146f;
                    Pad(tray,V(x,.094f,z),V(.099f,.088f,.137f),.009f,0x17171c,"Siyah kâğıt");
                    Pad(tray,V(x,.139f,z),V(.08f,.002f,.016f),.0008f,0xb89860,"Kuşak");
                }
            lid = Root(tray,"Menteşe",V(0,.154f,.26f));
            lid.localRotation = Quaternion.Euler(100,0,0);
            foreach (int s in Sides)
            {
                Pad(tray,V(s*.426f,.124f,.24f),V(.012f,.06f,.04f),.004f,Black,"Menteşe altı");
                Pad(lid,V(s*.438f,.02f,-.02f),V(.012f,.04f,.04f),.004f,Black,"Menteşe üstü");
                Pad(lid,V(s*.426f,.028f,-.056f),V(.012f,.024f,.056f),.004f,Black,"Bağlantı"); 
                Disc(tray,V(s*.45f,.154f,.26f),.032f,.012f,Chrome).localEulerAngles = V(0,0,90);
            }
            Pad(lid,V(0,.028f,-.26f),V(.84f,.056f,.52f),.018f,Leather,"Kapak");
            Pad(lid,V(0,-.003f,-.26f),V(.768f,.006f,.45f),.002f,0x995b43,"Astar");
            var lamp = Root(t,"Gaz lambası",V(.425f,.746f,0));
            Disc(lamp,V(0,.042f,0),.185f,.084f,0x38554d);
            if (!lantern) lantern = Lathe(new(52,84),new(71,116),new(69,155),new(42,239));
            Put(lamp,"Fanus",lantern,Paint(0xffd586,true));
            Disc(lamp,V(0,.255f,0),.18f,.032f,0x38554d);
            Disc(lamp,V(0,.29f,0),.079f,.038f,Black);
            foreach (int s in Sides) Disc(lamp,V(s*.082f,.1615f,0),.012f,.155f,Black);
            Lamp(lamp,V(0,.17f,-.085f),1.2f,new Color(1,.56f,.22f),1.8f);
            return t;
        }
    }

    internal sealed class PatrolBlink : MonoBehaviour
    {
        internal Renderer bulb;
        internal Light lightSource;
        void Update()
        {
            bool on = Mathf.Repeat(Time.time,.86f) < .38f;
            lightSource.enabled = on;
            bulb.sharedMaterial = on ? Shapes.Paint(0xffdb38,true) : PlaceKit.Finish(0xad650e,.8f);
        }
    }
}
