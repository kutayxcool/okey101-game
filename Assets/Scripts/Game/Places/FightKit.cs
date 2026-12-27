using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Kavganın aletleri: elde tutulanlar, havada uçanlar, bıraktıkları iz.
    internal static class FightKit
    {
        const int Honey = 0xda9149, Bark = 0x924929, Cream = 0xffebc7, Red = 0xe73522;
        const int Berry = 0xac3050, Pink = 0xff8293, Blue = 0x248fdf, Sun = 0xffbf32;
        static readonly int[] Sides = { -1, 1 };
        static Mesh round, bat, wrap, winding, grain, fruit, leaf, egg, fork, elastic;
        static Mesh socket, star, halo, board, sole, stitch, splash;
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        // Küçük parçaların konumları ve tam boyutları milimetre.
        static Vector3 M(float x, float y, float z) => V(x,y,z) * .001f;

        static Mesh Globe()
        {
            var profile = new Vector2[21];
            for (int i = 0; i <= 20; i++)
            {
                float a = i * Mathf.PI / 20;
                profile[i] = new(i == 20 ? 0 : 500 * Mathf.Sin(a), 500 * Mathf.Cos(a));
            }
            return Turned(profile);
        }

        static Transform Oval(Transform p, string name, Vector3 at, Vector3 size, int rgb, float shine = .42f)
        {
            var t = Put(p, name, round ??= Globe(), Finish(rgb, shine), at);
            t.localScale = size;
            return t;
        }

        static Mesh Coil(float radius, float y, float rise, int turns, float width)
        {
            int n = 64 * turns;
            var path = new Vector3[n + (rise == 0 ? 0 : 1)];
            for (int i = 0; i < path.Length; i++)
            {
                float a = i * Mathf.PI / 32;
                path[i] = M(radius * Mathf.Cos(a), y + rise * i / n, radius * Mathf.Sin(a));
            }
            return Tube(path, width * .001f, 8, rise == 0);
        }

        internal static Transform Bat(Transform p)
        {
            var g = Root(p, "Sopa");
            bat ??= Turned(new(0,660), new(22,659), new(29,657), new(33,653), new(35,646),
                new(35,470), new(33,410), new(26,300), new(17,180), new(14,106), new(13,-90),
                new(15,-96), new(22,-101), new(24,-106), new(24,-113), new(21,-118), new(15,-120), new(0,-120));
            Put(g, "Akçaağaç", bat, Finish(Honey,.48f));
            wrap ??= Turned(new(14,99), new(16,96), new(16,-89), new(14,-94), new(12,-94), new(12,99), new(14,99));
            Put(g, "Kavrama", wrap, Paint(0x255455));
            Put(g, "Sarımı", winding ??= Coil(16,-88,182,13,.65f), Paint(0x56968a));
            grain ??= Tube(new[] { M(0,410,33), M(2,470,34.94f), M(1,525,34.98f),
                M(-3,592,34.86f), M(-2,645,34.94f) }, .00055f);
            for (int i = 0; i < 9; i++)
                Put(g, "Damar", grain, Paint(i % 2 == 0 ? 0xbd7439 : 0xedaa61), default, i*40);
            return g;
        }

        internal static Transform Slipper(Transform p)
        {
            var g = Root(p, "Terlik");
            sole ??= Turned(new(0,11), new(44,11), new(51,9), new(54,5), new(54,-5),
                new(51,-9), new(44,-11), new(0,-11));
            Put(g, "Taban", sole, Paint(Berry)).localScale = V(1,1,2.4f);
            Oval(g, "Astar", M(0,10,0), M(98,11,234), Cream);
            Oval(g, "Pelüş bant", M(0,30,51), M(101,61,104), Pink,.18f);
            for (int i = -5; i <= 5; i++)
            {
                float a = i * .27f;
                Oval(g, "Tüy", M(44*Mathf.Sin(a),18+36*Mathf.Cos(a),24), M(19,20,25), 0xffc4ae,.12f);
            }
            stitch ??= Tube(new[] { M(-2,0,0), M(2,0,0) }, .00085f);
            for (int i = 0; i < 48; i++)
            {
                float a = i * Mathf.PI / 24;
                Put(g, "Dikiş", stitch, Paint(Cream), M(54*Mathf.Sin(a),0,129.6f*Mathf.Cos(a)),
                    Mathf.Atan2(2.4f*Mathf.Sin(a),Mathf.Cos(a))*Mathf.Rad2Deg);
            }
            // Burnundaki ponpon.
            for (int i = 0; i < 9; i++)
            {
                float a = i * .785f, r = i == 8 ? 0 : 13;
                Oval(g, "Ponpon", M(r*Mathf.Cos(a),i == 8 ? 74 : 64 + i%2*5,66+r*Mathf.Sin(a)), M(25,24,25), i % 2 == 0 ? 0xfff4e4 : 0xffe3d2,.10f);
            }
            return g;
        }

        static Mesh Lobes(Mesh mesh, int count, float depth)
        {
            var v = mesh.vertices;
            for (int i = 0; i < v.Length; i++)
            {
                float a = Mathf.Atan2(v[i].z,v[i].x);
                float k = 1 - depth * (1 - Mathf.Cos(count*a));
                v[i].x *= k;
                v[i].z *= k;
            }
            mesh.vertices = v;
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            return mesh;
        }

        internal static Transform Tomato(Transform p)
        {
            var g = Root(p, "Domates");
            fruit ??= Lobes(Turned(new(0,28), new(9,32), new(18,34), new(26,32), new(34,27),
                new(40,17), new(42.5f,5), new(42,-7), new(38,-18), new(31,-27),
                new(22,-32), new(11,-34), new(0,-33)), 8,.018f);
            Put(g, "Dilimler", fruit, Finish(Red,.62f));
            leaf ??= Turned(new(0,27), new(1,23), new(4,15), new(5,8), new(3,0), new(0,-1));
            for (int i = 0; i < 5; i++)
            {
                var t = Put(g, "Çanak yaprağı", leaf, Paint(0x51832d), M(0,32,0), 72*i);
                t.localRotation *= Quaternion.Euler(85,0,0);
                t.localScale = V(1,1,.48f);
            }
            Oval(g, "Sap", M(1,36,0), M(7,19,7), 0x486926).localEulerAngles = V(0,0,-16);
            return g;
        }

        internal static Transform Egg(Transform p)
        {
            egg ??= Turned(new(0,31), new(5,30), new(10,27), new(15,21), new(19,13),
                new(21.5f,4), new(22,-4), new(21,-13), new(18,-20), new(13,-26),
                new(7,-30), new(0,-31));
            return Put(p, "Yumurta", egg, Finish(Cream,.33f));
        }

        internal static Transform Pebble(Transform p) =>
            Oval(p, "Bilye", default, M(24,24,24), Blue,.88f);

        internal sealed class Sling
        {
            public Transform Root, Pouch;
            internal Transform marble;
            internal readonly Transform[] bands = new Transform[2];

            public void Loaded(bool on) => marble.gameObject.SetActive(on);

            public void Draw(float k)
            {
                Pouch.localPosition = M(0,158,-28 - 340*Mathf.Clamp01(k));
                for (int i = 0; i < 2; i++)
                {
                    int s = Sides[i];
                    var t = bands[i];
                    var d = Pouch.localPosition + M(19*s,0,0) - t.localPosition;
                    t.localRotation = Quaternion.FromToRotation(Vector3.up,d);
                    t.localScale = V(1,d.magnitude,1);
                }
            }
        }

        internal static Sling Slingshot(Transform p)
        {
            var g = Root(p, "Sapan");
            var sling = new Sling { Root = g, Pouch = Root(g, "Meşin") };
            Oval(g, "Sap", M(0,4,0), M(34,134,34), Bark);
            fork ??= Tube(new[] { M(0,49,0), M(13,71,0), M(39,93,0), M(55,117,0), M(60,158,0) }, .011f,16);
            elastic ??= Tube(new[] { Vector3.zero, Vector3.up }, .0035f,12);
            for (int i = 0; i < 2; i++)
            {
                int s = Sides[i];
                Put(g, "Çatal", fork, Paint(Bark), default, 180*i);
                var tip = M(60*s,158,0);
                Oval(g, "Bağ", tip, M(26,24,26), Berry);
                sling.bands[i] = Put(g, "Lastik", elastic, Paint(Sun), tip);
            }
            Oval(sling.Pouch, "Yuva", default, M(46,28,10), Bark);
            sling.marble = Pebble(sling.Pouch);
            sling.marble.localPosition = M(0,0,16);
            sling.Draw(0);
            return sling;
        }

        static Mesh Star()
        {
            var points = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI / 5;
                points[i] = new Vector2(Mathf.Cos(a),Mathf.Sin(a)) * (i%2 == 0 ? .023f : .011f);
            }
            return Prism(points,.005f);
        }

        static int Tone(int kind) => kind == 0 ? Red : kind == 1 ? 0xfff2ce : 0xdba672;

        internal static Transform Splat(Transform p, int kind)
        {
            var g = Root(p, "İz");
            int c = Tone(kind);
            splash ??= Lobes(Globe(), 7,.155f);
            Put(g, "Leke", splash, Finish(c,kind == 2 ? .1f : .72f), M(0,4,0)).localScale = M(345,8,305);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                float d = i%2 == 0 ? 30 : 17;
                var at = M(210*Mathf.Cos(a),0,184*Mathf.Sin(a));
                if (kind == 2 && i%2 == 1)
                    Put(g, "Yıldız", star ??= Star(), Paint(Sun,true), at, i*41);
                else Oval(g, "Sıçrama", at + M(0,3,0), M(d,6,d*.78f), c);
            }
            if (kind == 1) Oval(g, "Sarı", M(12,9,-6), M(104,17,94), 0xffa415,.8f);
            return g;
        }

        // Damlanın üst ucu sabit kalır, alt ucu yavaşça uzar.
        static readonly AnimationClip[] flows = new AnimationClip[2];
        internal static Transform FaceSplat(Transform p, int kind)
        {
            var g = Root(p, "Yüz lekesi");
            var stain = Splat(g,kind);
            stain.localEulerAngles = V(90,0,0);
            stain.localScale = Vector3.one * (200f/450);
            for (int i = 0; i < 2; i++)
            {
                var drop = Root(g, "Damla", M(i == 0 ? -32 : 38,-26,2));
                Oval(drop, "Akıntı", M(0,-12,0), M(9,30,3), Tone(kind));
                Oval(drop, "Uç", M(0,-24,0), M(12,10,4), Tone(kind));
                if (!flows[i])
                {
                    var clip = new AnimationClip { legacy = true, wrapMode = WrapMode.ClampForever };
                    clip.SetCurve("",typeof(Transform),"localScale.y",AnimationCurve.EaseInOut(0,1,3+i,2.5f-i*.5f));
                    flows[i] = clip;
                }
                var anim = drop.gameObject.AddComponent<Animation>();
                anim.AddClip(flows[i],"Ak");
                anim.clip = flows[i];
                anim.Play("Ak");
            }
            return g;
        }

        internal static Transform Pickup(Transform p, int gear)
        {
            var g = Root(p, "Yerdeki alet");
            Put(g, "Altın halka", halo ??= Coil(187,4,0,1,2.6f), Paint(0xffce57,true));
            var spin = Root(g, "Dönen", M(0,350,0));
            var tilt = Root(spin, "Eğim");
            tilt.localEulerAngles = V(0,0,20);
            switch (gear)
            {
                case 1: Bat(tilt).localPosition = M(0,-235,0); break;
                case 2: Slingshot(tilt).Root.localPosition = M(0,-54,0); break;
                case 3: Tomato(tilt); break;
                case 4: Egg(tilt); break;
                case 5: Slipper(tilt); break;
            }
            return g;
        }

        internal static Transform Crate(Transform p, Vector3 at, float yaw)
        {
            var g = Group(p, "Tezgâh", at, yaw);
            board ??= Prism(new Vector2[] { new(-.5f,-.5f), new(.5f,-.5f), new(.5f,.5f), new(-.5f,.5f) },1);
            void Wood(Vector3 pos, Vector3 size, int c)
            {
                Put(g, "Tahta", board, Finish(c,.32f),pos).localScale = size;
            }
            Wood(default,M(900,30,500),Bark);
            Wood(M(0,30,-184),M(900,140,132),Honey);
            Wood(M(0,30,239),M(900,42,22),Honey);
            for (int i = -2; i <= 2; i++)
                Wood(M(220*i,30,55),M(20,62,346),0xb97039);
            for (int i = -1; i <= 1; i++)
            {
                socket ??= Turned(new(25,12), new(29,12), new(31,10), new(31,0), new(25,0), new(25,12));
                Put(g, "Sopa yuvası", socket, Paint(Bark), M(i*135,170,-184));
                Bat(g).localPosition = M(i*135,290,-184);
                Oval(g, "Perçin", M(i*135,54,250), M(10,10,4), 0x78442b);
            }
            foreach (int s in Sides)
                foreach (int z in Sides)
                    Tomato(g).localPosition = M(-330+46*s,64,55+55*z);
            for (int i = 0; i < 3; i++)
                foreach (int s in Sides)
                    Egg(g).localPosition = M(-110+32*s,61,55+(i-1)*65);
            Slipper(g).localPosition = M(110,41,55);
            var sling = Slingshot(g);
            sling.Root.localEulerAngles = V(91.49f,0,0);
            sling.Root.localPosition = M(330,47.15f,-5);
            var box = g.gameObject.AddComponent<BoxCollider>();
            box.center = M(0,475,0);
            box.size = M(900,950,500);
            return g;
        }
    }
}

