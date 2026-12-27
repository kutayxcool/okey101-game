using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Yumruk kavgasının eşyaları: oyuncunun yumruğu, sersem yıldızları ve vuruş patlaması.
    internal static class BrawlGear
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static Mesh palm, wrist, coat, cuff, seam, beak, star, red, orange, yellow;
        static readonly float[] spikes = { 1, .84f, .96f, .79f, .93f, .88f, 1, .81f, .95f, .86f, .99f, .78f };

        static int Tone(int rgb, int target, float amount)
        {
            int Channel(int shift) => Mathf.RoundToInt(Mathf.Lerp((rgb >> shift) & 255, target, amount));
            return (Channel(16) << 16) | (Channel(8) << 8) | Channel(0);
        }

        // Profildeki yükseklik ileri yönde, milimetre cinsinden.
        static Transform Forward(Transform g, string name, Mesh mesh, int color, Vector3 at = default)
        {
            var t = Put(g, name, mesh, Paint(color), at);
            t.localEulerAngles = P(90, 0, 0);
            return t;
        }

        /// <summary>arm: ceket kolu da gelir; kolu başkası çiziyorsa yalnız el ve bilek.</summary>
        internal static void Fist(Transform g, int side, int skin, int sleeve, bool arm = true)
        {
            var hand = Group(g, "Yumruk", Vector3.zero);
            hand.localScale = P(side, 1, 1);
            int crease = Tone(skin, 0, .19f);
            int thread = Tone(sleeve, 255, .28f);

            wrist ??= Turned(new(0,12), new(38,10), new(37,0), new(37,-50), new(0,-54));
            palm ??= Turned(new(0,105), new(28,103), new(42,97), new(49,87),
                new(51,71), new(50,50), new(46,27), new(39,5), new(36,-4), new(0,-6));
            Forward(hand, "Bilek", wrist, skin).localScale = P(1,1,.88f);
            Forward(hand, "El", palm, skin, P(.0015f,0,0)).localScale = P(1,1,.82f);

            void Finger(float x, float y, float z, float width)
            {
                Ball(hand, P(x,y,z), P(width,.049f,.047f), skin);
                Ball(hand, P(x,y-.028f,z+.001f), P(width-.001f,.049f,.037f), skin)
                    .localEulerAngles = P(19,0,0);
                Ball(hand, P(x,y-.043f,z-.013f), P(width-.003f,.029f,.043f), skin)
                    .localEulerAngles = P(-15,0,0);
            }
            Finger(-.031f,.016f,.098f,.031f);
            Finger(-.006f,.018f,.1015f,.031f);
            Finger(.018f,.016f,.097f,.030f);
            Finger(.039f,.012f,.089f,.025f);
            void Line(float x, float y, float z)
            {
                Ball(hand, P(x,y,z), P(.0022f,.003f,.024f), crease).localEulerAngles = P(12,0,0);
            }
            Line(-.0185f,.031f,.098f);
            Line(.006f,.032f,.098f);
            Line(.030f,.029f,.091f);

            // Başparmak işaret parmağının yanından alta kıvrılır.
            Ball(hand, P(-.0355f,-.006f,.074f), P(.034f,.043f,.072f), skin)
                .localEulerAngles = P(23,-9,0);
            Ball(hand, P(-.031f,-.026f,.104f), P(.036f,.032f,.058f), skin)
                .localEulerAngles = P(13,56,0);
            Ball(hand, P(-.025f,-.025f,.121f), P(.017f,.013f,.004f), Tone(skin,255,.53f))
                .localEulerAngles = P(-8,-33,-14);

            if (!arm) return;
            coat ??= Turned(new(0,-53), new(48,-53), new(49,-80), new(53,-190),
                new(62,-415), new(62,-420), new(0,-420));
            cuff ??= Turned(new(31,-50), new(41,-49), new(50,-50), new(54,-54),
                new(55,-60), new(55,-69), new(53,-73), new(48,-75), new(31,-75), new(31,-50));
            seam ??= Turned(new(54,-58), new(55.7f,-58), new(56,-59), new(55.7f,-60), new(54,-60));
            Forward(hand, "Ceket", coat, sleeve);
            Forward(hand, "Manşet", cuff, Tone(sleeve,255,.09f));
            Forward(hand, "Dikiş", seam, thread);
            for (int i = 0; i < 2; i++)
            {
                float angle = 24 + i * 18;
                var button = Group(hand, "Düğme", P(0,0,-.067f));
                button.localEulerAngles = P(0,0,-angle);
                Ball(button, P(0,.055f,0), P(.010f,.005f,.010f), 0xffcf79);
                for (int s = -1; s <= 1; s += 2)
                    Ball(button, P(s*.0016f,.0574f,0), P(.0015f,.001f,.0015f), 0x714021);
                Ball(hand, P(i == 0 ? -.009f : .011f,.047f,-.112f-i*.054f),
                    P(.076f,.014f,.019f), Tone(sleeve,255,.055f))
                    .localEulerAngles = P(0,i == 0 ? 21 : -26,i == 0 ? 10 : -12);
            }
        }

        // Saat yönünün tersine kontur. Altın yıldızın uçları kavisli, kenarları bombeli.
        static Mesh RayMesh(float outer, float inner, bool rounded = false)
        {
            int count = rounded ? 10 : 24;
            var corners = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float a = i * 2 * Mathf.PI / count;
                float r = i % 2 == 1 ? inner : outer * (rounded ? 1 : spikes[i/2]);
                corners[i] = P(-Mathf.Sin(a),Mathf.Cos(a),0) * r;
            }
            int n = rounded ? count * 5 : count;
            var path = new Vector3[n];
            for (int i = 0; i < count; i++)
            {
                Vector3 v = corners[i];
                if (!rounded) { path[i] = v; continue; }
                Vector3 a = Vector3.Lerp(v,corners[(i+count-1)%count],.15f);
                Vector3 b = Vector3.Lerp(v,corners[(i+1)%count],.15f);
                for (int j = 0; j < 5; j++)
                {
                    float t = j * .25f;
                    path[i*5+j] = Vector3.Lerp(Vector3.Lerp(a,v,t),Vector3.Lerp(v,b,t),t);
                }
            }
            float[] depth = rounded ? new[] { -.008f,-.007f,-.004f,.004f,.007f,.008f }
                                    : new[] { -.004f,.004f };
            int last = (depth.Length-1)*n;
            int back = last+n, front = back+1;
            var verts = new Vector3[front+1];
            var indices = new int[6*back];
            int index = 0;
            void Tri(int a, int b, int c)
            {
                indices[index++] = a;
                indices[index++] = b;
                indices[index++] = c;
            }
            verts[back] = Vector3.forward * depth[0];
            verts[front] = -verts[back];
            for (int k = 0; k < depth.Length; k++)
            {
                float scale = !rounded ? 1 : Mathf.Abs(depth[k]) == .008f ? .87f :
                    Mathf.Abs(depth[k]) == .007f ? .96f : 1;
                for (int i = 0; i < n; i++)
                {
                    int j = (i+1)%n, a = k*n+i, b = k*n+j;
                    verts[a] = path[i]*scale + Vector3.forward*depth[k];
                    if (k == 0)
                    {
                        Tri(back,j,i);
                        Tri(front,last+i,last+j);
                    }
                    else
                    {
                        Tri(a-n,b-n,b);
                        Tri(a-n,b,a);
                    }
                }
            }
            var mesh = new Mesh { vertices = verts, triangles = indices };
            mesh.RecalculateNormals();
            return mesh;
        }

        internal static void Stars(Transform g)
        {
            star ??= RayMesh(.0445f,.020f,true);
            beak ??= Turned(new(0,12),new(2,10),new(7,0),new(0,0));
            for (int i = 0; i < 5; i++)
            {
                var orbit = Group(g,"Yıldız",Vector3.zero,i*72);
                float y = .019f*Mathf.Sin(i*2*Mathf.PI/5);
                Put(orbit,"Altın",star,Paint(0xffd329,true),P(0,y,.26f))
                    .localEulerAngles = P(i*5-10,0,i%2 == 0 ? 8+i*2 : -9-i*2);
            }
            for (int i = 0; i < 2; i++)
            {
                var orbit = Group(g,"Kuş",Vector3.zero,18+i*180);
                var bird = Group(orbit,"Maviş",P(0,i == 0 ? -.012f : .015f,.26f));
                Ball(bird,P(0,0,-.009f),P(.036f,.034f,.052f),0x2388ef);
                Ball(bird,P(0,.012f,.010f),P(.034f,.033f,.034f),0x41bfff);
                Forward(bird,"Gaga",beak,0xff9524,P(0,.009f,.023f)).localScale = P(1,1,.68f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Ball(bird,P(s*.022f,.009f,-.012f),P(.015f,.035f,.024f),0x1559bd)
                        .localEulerAngles = P(-24,0,-s*(35+i*24));
                    Ball(bird,P(s*.008f,.017f,.024f),P(.006f,.007f,.005f),0x142441);
                }
            }
        }

        internal static void Burst(Transform g)
        {
            red ??= RayMesh(.20f,.125f);
            orange ??= RayMesh(.165f,.10f);
            yellow ??= RayMesh(.125f,.075f);
            Put(g,"Kızıl",red,Paint(0xa31820,true));
            Put(g,"Turuncu",orange,Paint(0xff7215,true),P(0,0,.012f));
            Put(g,"Sarı",yellow,Paint(0xffed47,true),P(0,0,.024f));
            for (int i = 0; i < 4; i++)
            {
                var streak = Group(g,"Hız çizgisi",Vector3.zero);
                streak.localEulerAngles = P(0,0,15+i*90);
                Ball(streak,P(0,.204f,0),P(.009f,i%2 == 0 ? .067f : .048f,.008f),0xffb322,true);
            }
        }
    }
}
