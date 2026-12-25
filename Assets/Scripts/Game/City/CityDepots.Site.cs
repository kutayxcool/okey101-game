using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    internal static partial class CityDepots
    {
        static void Site(Transform g, Transform night, Transform lit, System.Random r)
        {
            const int ink = 0x24323a, zinc = 0x9faeae, gold = 0xffbe28, red = 0xbd3929;
            const int milk = 0xfff1cb, green = 0x22625b, rubber = 0x222328, oak = 0xad7543;
            var concrete = Plaster(0x918e84);
            var lining = Plaster(0xd9ceaf);
            var sheet = Tint(Shutter, 0xb5c9cf);
            int[] sides = { -1, 1 };

            void Pane(Transform p, Vector3 at, float w, float h)
            {
                Block(p, at, P(w,h,.024f), Bootstrap.Current.glass, 0x87acb5);
                Blocker(p, at + P(0,0,.035f), P(w,h,.04f));
            }

            // Araç yolundaki bütün işaretler ve kantar zemine yakın.
            for (int x = -33; x < 33; x += 16)
            for (int z = -18; z < 18; z += 16)
            {
                float w = Mathf.Min(16,33-x), d = Mathf.Min(16,18-z);
                Slab(g,P(x+w/2,-.1f,z+d/2),P(w,.2f,d),concrete,3,true,"Avlu");
            }
            Slab(g,P(-3,.005f,12),P(4,.01f,12),Pavers,2);
            foreach (int z in new[] {-9,-2})
                for (int x=-29; x <= (z == -9 ? 19 : 28); x+=3)
                    Box(g,P(x,.004f,z),P(2,.008f,.12f),gold);
            for (int i=0; i<15; i++)
            {
                float x = -29+i*3, z = -6.7f + (float)r.NextDouble()*3;
                var spot = Group(g,"Yağ",P(x,0,z),r.Next(180));
                Disc(spot,P(0,.003f,0),.84f,.006f,0x504b42)
                    .localScale = P(.84f,.003f,.34f+.25f*(float)r.NextDouble());
                Disc(spot,P(.56f,.003f,.14f),.13f,.006f,0x574f44);
            }
            Slab(g,P(16,.005f,.2f),P(3,.01f,1.7f),Plaster(0x686965));
            foreach (int x in new[] {-29,0,19})
            {
                Box(g,P(x,.004f,.5f),P(1.3f,.008f,.54f),ink);
                for (int i=-7;i<=7;i++) Box(g,P(x+i*.085f,.013f,.5f),P(.045f,.01f,.5f),Iron);
            }

            // Dış kenardan içeri doğru tuğla, sıva ve süpürgelik.
            void Masonry(Transform p,float a,float b,float lo,float hi)
            {
                float x=(a+b)/2, y=(lo+hi)/2;
                Slab(p,P(x,y,.1f),P(b-a,hi-lo,.2f),Brick,1.8f,true,"Tuğla");
                Slab(p,P(x,y,.215f),P(b-a,hi-lo,.03f),lining);
                if (lo==0) Box(p,P(x,.1f,.245f),P(b-a,.16f,.03f),ink);
            }

            void Depot(int id,float a,float b,float c)
            {
                float w=b-a, m=(a+b)/2, half=id==2 ? 2.1f : 2;
                var front=Group(g,"Depo "+id,P(c,0,6));
                Masonry(front,a-c,-half,0,6.4f);
                Masonry(front,half,b-c,0,6.4f);
                Masonry(front,-half,half,4,6.4f);
                Masonry(Group(g,"Arka",P(m,0,17.6f),180),-w/2,w/2,0,6.4f);
                foreach (int s in sides)
                {
                    Masonry(Group(g,"Yan",P(m+s*w/2,0,11.8f),-90*s),-5.57f,5.57f,0,6.4f);
                    Box(front,P(s*(half+.09f),2,-.08f),P(.18f,4,.16f),ink);
                    Box(front,P(s*(half+.09f),.54f,-.17f),P(.16f,1.08f,.02f),gold);
                    Disc(g,P(m+s*(w/2-.32f),3.12f,5.88f),.16f,6.24f,zinc);
                    for (int i=1;i<=3;i++)
                        Box(g,P(m+s*(w/2-.32f),i*1.6f,5.98f),P(.22f,.07f,.04f),Iron);
                }
                Slab(g,P(m,.01f,11.8f),P(w-.46f,.02f,11.14f),concrete,3,true,"Depo zemini");
                Box(front,P(0,4.12f,-.11f),P(2*half+.36f,.24f,.22f),ink);
                Box(g,P(m,6.32f,5.87f),P(w,.16f,.26f),zinc);
                Box(front,P(0,5.16f,-.045f),P(6.6f,1.38f,.09f),green);
                Sign(front,"DEPO "+id,P(0,5.16f,-.102f),1.08f,Color.white);
                Box(front,P(-3.95f,3.7f,-.23f),P(.82f,.16f,.46f),ink);
                Box(front,P(-3.95f,3.58f,-.25f),P(.67f,.08f,.32f),milk);
                Box(front,P(-4,1.46f,-.14f),P(.76f,.96f,.28f),zinc);
                Sign(front,"380 V",P(-4,1.5f,-.29f),.16f,Rgb(ink));
                Disc(front,P(-4,2.79f,-.06f),.07f,1.7f,Iron);
                Box(front,P(2.92f,1.15f,-.06f),P(.42f,.8f,.12f),ink);
                Disc(front,P(2.92f,1.08f,-.24f),.24f,.62f,red);
                Box(front,P(2.92f,1.45f,-.24f),P(.25f,.12f,.09f),Iron);
                Box(front,P(2.92f,1.12f,-.365f),P(.14f,.19f,.02f),milk);
                if (id!=2)
                {
                    // Depo 1'in kepengi canlıdır: imalathane alınınca açılır.
                    if (id==3) Slab(front,P(0,2,.09f),P(4,4,.18f),Shutter,2,true,"Kepenk");
                    Box(front,P(0,.09f,-.04f),P(4,.18f,.08f),Iron);
                    Box(front,P(4.6f,1.17f,-.04f),P(1.38f,2.34f,.08f),ink);
                    Box(front,P(4.6f,1.13f,-.10f),P(1.2f,2.26f,.04f),0x546966);
                    Box(front,P(5,1,-.16f),P(.2f,.05f,.08f),zinc);
                    for(int i=0;i<5;i++) Box(front,P(4.6f,1.7f+i*.07f,-.14f),P(.72f,.035f,.04f),ink);
                }

                // Üç eğimli tavan, kuzeye bakan camlar ve üçgen alınlar.
                float pitch=11.6f/3;
                for(int i=0;i<3;i++)
                {
                    float z=6+i*pitch, end=z+pitch-.1f;
                    Slant(g,a,b,z,6.4f,end,7.8f,.12f,sheet);
                    foreach(float edge in new[]{a+.16f,b})
                    {
                        var cheek=Put(g,"Alın",Prism(new[]{new Vector2(0,0),new Vector2(1.4f,end-z),
                            new Vector2(0,end-z)},.16f),Steel,P(edge,6.4f,z));
                        cheek.localEulerAngles=P(0,0,90);
                    }
                    var light=Group(g,"Çatı camı",P(m,6.4f,end+.05f),180);
                    Box(light,P(0,.08f,0),P(w,.16f,.1f),ink);
                    Box(light,P(0,1.45f,0),P(w,.14f,.1f),ink);
                    float step=(w-.1f)/8;
                    for(int k=0;k<=8;k++)
                    {
                        float x=(k-4)*step;
                        Box(light,P(x,.77f,0),P(.1f,1.22f,.1f),zinc);
                        if(k<8) Pane(light,P(x+step/2,.77f,0),step-.1f,1.22f);
                    }
                }
            }
            Depot(1,-32,-15,-23.5f);
            Depot(2,-1,15.5f,7.3f);
            Depot(3,16.5f,32,24.25f);

            void Freight(Transform p,Vector3 foot,int kind,float yaw=0)
            {
                var t=Group(p,"Yük",foot,yaw);
                if(kind==2)
                {
                    Ball(t,P(0,.36f,0),P(.8f,.72f,.74f),0xcdba8b);
                    Disc(t,P(0,.76f,0),.13f,.08f,oak);
                    return;
                }
                if(kind==0)
                {
                    Box(t,P(0,.35f,0),P(.8f,.7f,.74f),r.Next(2)==0 ? 0xb98149 : 0xd5a360);
                    Box(t,P(0,.705f,0),P(.11f,.01f,.74f),0xe8c68e);
                    Box(t,P(0,.49f,-.375f),P(.34f,.18f,.01f),milk);
                    for(int k=0;k<6;k++)
                        Box(t,P(-.12f+k*.034f,.49f,-.385f),P(.012f,.11f,.01f),ink);
                    return;
                }
                Slab(t,P(0,.4f,0),P(.82f,.8f,.72f),Planks,1);
                foreach(int s in sides)
                {
                    foreach(int j in sides)
                        Box(t,P(.36f*j,.4f,.38f*s),P(.1f,.8f,.04f),oak);
                    Line(t,P(-.31f,.06f,.38f*s),P(.31f,.74f,.38f*s),.04f,oak);
                }
            }

            foreach(int s in sides)
            {
                float x=7.7f+s*5.7f;
                Blocker(g,P(x,2.37f,12.4f),P(2,4.7f,8.8f));
                foreach(int side in sides)
                for(int j=0;j<=4;j++)
                    Box(g,P(x+side*.95f,2.37f,8.08f+j*2.16f),P(.1f,4.7f,.12f),0x33546b);
                for(int level=0;level<4;level++)
                {
                    float y=.26f+level*1.21f;
                    Box(g,P(x,y-.08f,12.4f),P(1.8f,.16f,8.8f),0xda6729);
                    for(int j=0;j<8;j++)
                    foreach(int side in sides)
                        Freight(g,P(x+side*.44f,y,8.62f+j*1.08f),r.Next(3),90*s);
                }
            }
            foreach(float z in new[]{7.4f,11.6f,15.2f})
            {
                foreach(float y in new[]{5.34f,6.33f}) Box(g,P(7.25f,y,z),P(16.04f,.14f,.16f),ink);
                for(int i=0;i<16;i++)
                    Line(g,P(-.77f+i*1.0025f,i%2==0?5.41f:6.26f,z),
                        P(-.77f+(i+1)*1.0025f,i%2==0?6.26f:5.41f,z),.075f,zinc);
            }
            Pendant(g,P(7.25f,5.27f,11.6f),1.1f);
            Lamp(lit,P(7.25f,4,11.6f),6,Rgb(0xffedcf),10);
            void Seat(float x,float z,float yaw)
            {
                Thonet(g,P(x,.02f,z),yaw);
                Blocker(g,P(x,.46f,z),P(.44f,.88f,.48f));
            }
            Slab(g,P(6,.8f,16.8f),P(3.4f,.1f,.8f),Planks,1,true,"Masa");
            foreach(int s in sides) Box(g,P(6+s*1.34f,.385f,16.8f),P(.48f,.73f,.69f),green);
            Blocker(g,P(6,.385f,16.8f),P(3.4f,.73f,.8f));
            Seat(5.9f,15.94f,0);
            Box(g,P(5.9f,.87f,16.72f),P(.49f,.04f,.33f),milk);
            Box(g,P(5.9f,.895f,16.72f),P(.015f,.01f,.33f),oak);
            Box(g,P(6.93f,.91f,16.73f),P(.31f,.12f,.27f),ink);
            Box(g,P(6.93f,1.01f,16.81f),P(.37f,.08f,.08f),rubber);
            Disc(g,P(6.93f,.98f,16.68f),.14f,.02f,zinc);
            Box(g,P(6,1.83f,17.32f),P(2.4f,1.16f,.1f),oak);
            for(int i=-2;i<=2;i++)
            {
                float x=6+i*.43f;
                Box(g,P(x,1.86f,17.26f),P(.34f,.5f,.02f),milk);
                Ball(g,P(x,2.05f,17.24f),P(.04f,.04f,.02f),red);
            }
            Box(g,P(5.7f,5.19f,15.92f),P(.09f,.16f,1.6f),ink);
            Pendant(g,P(5.7f,5.11f,16.62f),2.77f);
            Lamp(lit,P(5.7f,2.17f,16.62f),2,Rgb(0xffcd81),4);

            void MeshPanel(float x,float z,float yaw,float w)
            {
                var p=Group(g,"Kafes",P(x,.02f,z),yaw);
                Blocker(p,P(0,1.3f,0),P(w,2.6f,.08f));
                foreach(int s in sides)
                    Box(p,P(s*(w/2-.04f),1.3f,0),P(.08f,2.6f,.08f),green);
                for(int i=0;i<=20;i++)
                    Box(p,P(0,.02f+i*.128f,-.007f),P(w-.16f,.014f,.014f),Iron);
                for(float u=.14f;u<w-.08f;u+=.12f)
                    Box(p,P(u-w/2,1.3f,.007f),P(.014f,2.6f,.014f),Iron);
            }
            MeshPanel(9.3f,15.4f,0,1);
            MeshPanel(11.3f,15.4f,0,1);
            MeshPanel(10.3f,17.16f,0,3);
            foreach(float x in new[]{8.84f,11.76f}) MeshPanel(x,16.28f,90,1.68f);
            Box(g,P(10.3f,2.67f,15.4f),P(3,.1f,.08f),green);
            Put(g,"Kilit halkası",Tube(new[]{P(9.65f,1.29f,15.31f),P(9.65f,1.4f,15.31f),
                P(9.75f,1.4f,15.31f),P(9.75f,1.29f,15.31f)},.014f),Steel);
            Box(g,P(9.7f,1.2f,15.31f),P(.18f,.18f,.1f),gold);

            // Konteynerlerin yerel ön yüzü açık sırada kuzeye bakar.
            void Cargo(float x,float y,float z,int color,bool open=false)
            {
                var t=Group(g,"Konteyner",P(x,y,z),180);
                foreach(int s in sides)
                {
                    Box(t,P(0,1.25f+s*1.2f,0),P(6,.1f,2.4f),color);
                    Box(t,P(s*2.95f,1.25f,0),P(.1f,2.3f,2.4f),color);
                }
                Box(t,P(0,1.25f,1.15f),P(5.8f,2.3f,.1f),color);
                if(!open)
                {
                    Blocker(t,P(0,1.25f,0),P(6,2.5f,2.4f));
                    Box(t,P(0,1.25f,-1.1f),P(5.8f,2.3f,.1f),color);
                    for(int i=-11;i<=11;i++)
                        Box(t,P(i*.245f,1.25f,-1.175f),P(.09f,2.22f,.05f),Darker(color,.78f));
                    Box(t,P(-2,1.88f,-1.215f),P(1.28f,.43f,.03f),ink);
                    Sign(t,"YÜK "+(int)(100+x),P(-2,1.88f,-1.24f),.23f,Color.white);
                    return;
                }
                Blocker(t,P(0,.05f,0),P(6,.1f,2.4f));
                Blocker(t,P(0,1.25f,1.15f),P(5.8f,2.3f,.1f));
                Blocker(t,P(0,.805f,-.065f),P(4.64f,1.41f,1.65f));
                foreach(int s in sides)
                {
                    Blocker(t,P(s*2.95f,1.25f,0),P(.1f,2.3f,2.4f));
                    var flap=Group(t,"Açık kapak",P(s*2.9f,0,-1.2f),-149*s);
                    Slab(flap,P(-s*1.45f,1.25f,0),P(2.9f,2.3f,.08f),Tint(Steel,color),1,true);
                    foreach(int k in sides)
                        Disc(flap,P(-s*1.45f+k*.88f,1.25f,.07f),.06f,2.26f,zinc);
                }
                for(int i=-2;i<=2;i++)
                for(int j=0;j<2;j++)
                for(int k=0;k<2+(i+j+2)%2;k++)
                    Freight(t,P(i*.96f,.1f+k*.71f,j*.91f-.52f),0);
            }
            int[] colors={0x953e2e,0x3b687f,0xcd872a,0x207369,0x8e5240};
            for(int i=0;i<5;i++)
            for(int j=0;j<2;j++)
            {
                float x=-28.8f+i*7.4f+(i>=3?6:0), z=-16.3f+j*3.8f;
                Cargo(x,0,z,colors[(i+j)%5],i==1 && j==1);
                if((j==0 && i%3==0) || (j==1 && i==4))
                    Cargo(x,2.5f,z,colors[(i+3)%5]);
            }
            var crane=Group(g,"Vinç",P(-10,0,-13.8f));
            Slab(crane,P(0,.08f,0),P(.2f,.16f,6.9f),Steel,1,true);
            Blocker(crane,P(0,3.8f,0),P(.9f,7.6f,3.4f));
            foreach(int s in sides)
            {
                Box(crane,P(0,.41f,s*1.6f),P(.86f,.5f,1.1f),ink);
                Line(crane,P(0,.66f,s*1.6f),P(0,7.4f,s*.25f),.46f,gold);
            }
            Box(crane,P(1.6f,7.7f,0),P(5.2f,.6f,1),gold);
            Disc(crane,P(3.5f,5.4f,0),.055f,4,ink);
            Box(crane,P(3.5f,3.2f,0),P(.48f,.4f,.34f),red);
            Put(crane,"Kanca",Tube(new[]{P(3.5f,3,0),P(3.5f,2.66f,0),P(3.66f,2.49f,0),
                P(3.9f,2.52f,0),P(4,2.73f,0)},.065f),Steel);

            // Sınır duvarları ve tel sıraları.
            void Fence(float x,float z,float yaw,float length)
            {
                var t=Group(g,"Çevre",P(x,0,z),yaw);
                Slab(t,P(0,1.3f,0),P(length,2.6f,.24f),Brick,1.8f,true);
                Box(t,P(0,2.65f,0),P(length,.1f,.28f),0x968e81);
                int n=Mathf.CeilToInt(length/3);
                for(int i=0;i<=n;i++)
                    Box(t,P((length-.12f)*(i/(float)n-.5f),2.96f,0),P(.05f,.52f,.05f),ink);
                for(int i=0;i<3;i++)
                    Box(t,P(0,2.82f+i*.17f,-.034f),P(length,.018f,.018f),Iron);
            }
            Fence(0,-17.88f,0,66);
            Fence(-32.88f,.12f,90,35.76f);
            Fence(32.88f,5.15f,90,25.7f);
            Fence(-10,17.86f,0,10);
            Fence(16,17.86f,0,1);
            Fence(-32.38f,17.86f,0,.76f);
            Fence(32.38f,17.86f,0,.76f);

            foreach(float z in new[]{-16.85f,-8.15f})
            {
                Slab(g,P(32.4f,2.35f,z),P(.9f,4.7f,.7f),Brick,1.6f,true,"Baba");
                Box(g,P(32.4f,4.8f,z),P(1,.2f,.84f),zinc);
            }
            Box(g,P(32.4f,.006f,-12.5f),P(.18f,.012f,8),Iron);
            Box(g,P(32.4f,.017f,-12.5f),P(.045f,.01f,8),zinc);
            Box(g,P(32.4f,5.46f,-12.5f),P(.34f,1.12f,9.4f),green);
            Sign(g,"ESKİ GÜMRÜK DEPOLARI",P(32.585f,5.45f,-12.5f),.61f,Rgb(milk),-90);
            for(int i=-6;i<6;i++)
            {
                Vector3 Arch(int k) => P(32.4f,6.02f+.68f*(1-k*k/36f),-12.5f+k*.75f);
                Line(g,Arch(i),Arch(i+1),.09f,gold);
                if(i!= -6) Line(g,P(32.4f,6.02f,-12.5f+i*.75f),Arch(i),.04f,gold);
            }
            Box(g,P(32.4f,4.81f,-12.5f),P(.31f,.18f,.85f),milk);
            Lamp(night,P(32,4.5f,-12.5f),4,Rgb(0xffdfab),8);
            Slab(g,P(27.2f,.009f,-12.5f),P(7,.018f,3.8f),Steel,1);
            foreach(int s in sides) Box(g,P(27.2f,.024f,-12.5f+s*1.8f),P(7,.012f,.12f),gold);
            Slab(g,P(31, .6f,-1.52f),P(.5f,1.2f,.54f),Steel,1,true);
            for(int i=0;i<10;i++)
                Box(g,P(31,1.44f+i*.48f,-1.52f),P(.14f,.48f,.16f),i%2==0?red:milk);

            void BoothWindow(float x,float z,float yaw,float half)
            {
                var p=Group(g,"Gözetleme",P(x,0,z),yaw);
                Masonry(p,-half,half,0,1);
                Masonry(p,-half,half,2.3f,2.7f);
                foreach(int s in sides)
                {
                    Masonry(p,s*(half-.13f)-.13f,s*(half-.13f)+.13f,1,2.3f);
                    Pane(p,P(s*(half-.23f)/2,1.65f,.1f),half-.29f,1.3f);
                }
                Box(p,P(0,1.65f,.1f),P(.06f,1.3f,.18f),green);
                Box(p,P(0,.96f,-.08f),P(half*2,.08f,.16f),green);
            }
            BoothWindow(29.5f,-1,0,1.5f);
            BoothWindow(31,.5f,-90,1.27f);
            BoothWindow(28,.5f,90,1.27f);
            var rear=Group(g,"Kulübe girişi",P(29.5f,0,2),180);
            foreach(int s in sides)
            {
                Masonry(rear,s-.5f,s+.5f,0,2.7f);
                Box(rear,P(s*.56f,1.1f,-.04f),P(.12f,2.2f,.08f),green);
            }
            Masonry(rear,-.5f,.5f,2.2f,2.7f);
            Box(rear,P(0,2.26f,-.04f),P(1.24f,.12f,.08f),green);
            Slab(g,P(29.5f,.01f,.5f),P(2.54f,.02f,2.54f),Planks,1,true);
            Box(g,P(29.5f,2.74f,.5f),P(3,.08f,3),milk);
            Slab(g,P(29.5f,2.87f,.5f),P(3.42f,.18f,3.42f),sheet,1);
            Seat(29.6f,.69f,145);
            Disc(g,P(28.68f,.45f,1.21f),.54f,.86f,Iron);
            Blocker(g,P(28.68f,.45f,1.21f),P(.54f,.86f,.54f));
            Disc(g,P(28.68f,1.79f,1.21f),.13f,1.82f,ink);
            Disc(g,P(28.68f,3.26f,1.21f),.13f,.6f,ink);
            Box(g,P(28.68f,.44f,.93f),P(.24f,.23f,.04f),rubber);
            Slab(g,P(30.24f,.39f,-.37f),P(.83f,.74f,.62f),Planks,1,true);
            Box(g,P(30.24f,.99f,-.37f),P(.67f,.46f,.42f),ink);
            Box(g,P(30.2f,.99f,-.15f),P(.49f,.35f,.02f),0x789b9e);
            foreach(float y in new[]{.92f,1.06f}) Ball(g,P(30.52f,y,-.14f),P(.06f,.06f,.04f),zinc);

            void Pallets(float x,float z,int count,bool load)
            {
                float h=count*.18f;
                Blocker(g,P(x,h/2,z),P(1.36f,h,1.08f));
                for(int i=0;i<count;i++)
                {
                    for(int k=-1;k<=1;k++)
                        Box(g,P(x+k*.55f,i*.18f+.06f,z),P(.12f,.12f,1.08f),Wood);
                    for(int k=-2;k<=2;k++)
                        Box(g,P(x,i*.18f+.15f,z+k*.22f),P(1.36f,.06f,.19f),oak);
                }
                if(!load) return;
                Blocker(g,P(x,h+.8f,z),P(.82f,1.6f,.8f));
                for(int i=0;i<2;i++) Freight(g,P(x,h+i*.8f,z),1);
            }
            for(int i=0;i<4;i++) Pallets(-13.8f,8+i*1.45f,r.Next(2,7),i%2==0);
            Pallets(-8,8,5,false);
            Pallets(18,3,2,true);
            Pallets(19.6f,3,3,true);
            Tree(g,P(-9.7f,.005f,13.6f),r);
            foreach(float x in new[]{-12.9f,12.8f})
            for(int i=0;i<5;i++)
            {
                float bx=x+i%3*.76f,bz=(x<0?15.5f:2)+i/3*.76f;
                Disc(g,P(bx,.49f,bz),.64f,.98f,i%2==0?red:green);
                Blocker(g,P(bx,.49f,bz),P(.64f,.98f,.64f));
                foreach(float y in new[]{.19f,.79f}) Disc(g,P(bx,y,bz),.66f,.05f,ink);
                Disc(g,P(bx+.19f,1,bz),.09f,.04f,zinc);
            }
            var tyre=Turned(new Vector2(180,240),new Vector2(340,240),new Vector2(370,200),
                new Vector2(370,40),new Vector2(340,0),new Vector2(180,0),new Vector2(180,240));
            for(int i=0;i<5;i++) Put(g,"Lastik",tyre,Paint(rubber),P(-27,i*.24f,3));
            Blocker(g,P(-27,.6f,3),P(.74f,1.2f,.74f));
            var cat=Group(g,"Kedi kutusu",P(-14,0,4.6f));
            Box(cat,P(0,.02f,0),P(.78f,.04f,.61f),oak);
            foreach(int s in sides)
                Box(cat,P(s*.37f,.23f,0),P(.04f,.38f,.61f),0xd09d62);
            Box(cat,P(0,.23f,.285f),P(.7f,.38f,.04f),oak);
            Box(cat,P(0,.45f,0),P(.78f,.06f,.61f),0xe2b07a);
            Disc(cat,P(.62f,.05f,-.22f),.32f,.1f,zinc);
            Disc(cat,P(.62f,.105f,-.22f),.27f,.01f,0x6499ad);
            // Tekerleklerin aksı yerel X doğrultusunda.
            void Axle(Transform p,float z,float span,float d,float width)
            {
                foreach(int s in sides)
                {
                    var wheel=Group(p,"Teker",P(span*s,d/2,z),0);
                    wheel.localEulerAngles=P(0,0,-90*s);
                    Disc(wheel,Vector3.zero,d,width,rubber);
                    Disc(wheel,P(0,width/2+.02f,0),d*.56f,.04f,zinc);
                    Disc(wheel,P(0,width/2+.05f,0),d*.23f,.02f,ink);
                }
            }
            var truck=Group(g,"Brandalı kamyon",P(-17.2f,0,2.6f),90); // imalathanenin kepengi açıkta kalır
            Blocker(truck,P(0,1.55f,0),P(2.4f,3.1f,7));
            foreach(float z in new[]{-2.63f,-1.55f,2.51f}) Axle(truck,z,.98f,.94f,.34f);
            Box(truck,P(0,.69f,0),P(1.62f,.52f,6.76f),ink);
            Box(truck,P(0,1.1f,-1.1f),P(2.4f,.3f,4.8f),0x485c6b);
            Slab(truck,P(0,2.29f,-1.1f),P(2.34f,2.08f,4.76f),Plaster(0x526755),2);
            Box(truck,P(0,1.47f,2.44f),P(2.3f,1.04f,1.98f),red);
            Box(truck,P(0,2.49f,2.44f),P(2.18f,1,1.86f),0x304854);
            Box(truck,P(0,3.07f,2.44f),P(2.34f,.16f,2),red);
            Box(truck,P(0,1.27f,3.455f),P(1.22f,.48f,.05f),ink);
            for(int i=0;i<4;i++) Box(truck,P(0,1.1f+i*.1f,3.49f),P(1.12f,.032f,.02f),zinc);
            Box(truck,P(0,.85f,3.41f),P(2.4f,.2f,.06f),zinc);
            foreach(int s in sides)
            {
                Box(truck,P(s*.91f,1.25f,3.46f),P(.34f,.22f,.06f),milk);
                Box(truck,P(s*.91f,1.1f,-3.52f),P(.28f,.14f,.04f),red);
                foreach(int j in sides)
                    Box(truck,P(s*1.12f,2.49f,2.44f+j*.87f),P(.06f,1,.12f),red);
                for(int i=0;i<6;i++)
                    Box(truck,P(s*1.185f,2.29f,-3.3f+i*.88f),P(.03f,2.08f,.065f),0x303f38);
            }

            var lift=Group(g,"Forklift",P(-12,0,3),180);
            Blocker(lift,P(0,1.12f,0),P(1.44f,2.24f,2.4f));
            Blocker(lift,P(0,.14f,1.85f),P(1.1f,.28f,1.3f));
            Axle(lift,-.73f,.57f,.54f,.22f);
            Axle(lift,.72f,.57f,.66f,.22f);
            Box(lift,P(0,.56f,-.07f),P(.92f,.48f,2.18f),ink);
            Box(lift,P(0,1,-.64f),P(1.36f,.4f,1.04f),gold);
            Box(lift,P(0,.89f,.19f),P(.57f,.18f,.58f),rubber);
            Box(lift,P(0,1.2f,-.05f),P(.57f,.44f,.1f),rubber);
            Line(lift,P(0,.8f,.81f),P(0,1.32f,.59f),.06f,Iron);
            Disc(lift,P(0,1.35f,.59f),.34f,.06f,rubber);
            Box(lift,P(0,2.26f,0),P(1.42f,.12f,1.78f),gold);
            Disc(lift,P(.46f,2.41f,-.55f),.16f,.18f,0xf58323);
            foreach(int s in sides)
            {
                Box(lift,P(s*.58f,1.7f,-.72f),P(.08f,1,.08f),ink);
                Box(lift,P(s*.4f,1.5f,.8f),P(.08f,1.4f,.08f),ink);
                Box(lift,P(s*.4f,1.8f,1.09f),P(.1f,2,.14f),Iron);
                Box(lift,P(s*.4f,.48f,1.09f),P(.1f,.64f,.14f),Iron);
                Box(lift,P(s*.4f,.2f,1.83f),P(.15f,.08f,1.34f),ink);
            }
            Box(lift,P(0,2.86f,1.09f),P(.9f,.12f,.14f),ink);
            var jack=Group(g,"Transpalet",P(16.6f,0,1),-30);
            Blocker(jack,P(0,.26f,.48f),P(.68f,.52f,1.65f));
            Axle(jack,0,.17f,.2f,.09f);
            Axle(jack,1.12f,.22f,.12f,.08f);
            Box(jack,P(0,.26f,0),P(.66f,.12f,.36f),red);
            foreach(int s in sides) Box(jack,P(.22f*s,.16f,.65f),P(.16f,.08f,1.3f),red);
            Line(jack,P(0,.32f,0),P(0,1.14f,-.36f),.06f,ink);
            Box(jack,P(0,1.17f,-.36f),P(.48f,.06f,.08f),rubber);

            foreach(float x in new[]{-30.6f,24.6f})
            {
                Disc(g,P(x,3.1f,1),.18f,6.2f,Iron);
                Blocker(g,P(x,3.1f,1),P(.2f,6.2f,.2f));
                Box(g,P(x,6.28f,1),P(1.6f,.16f,.22f),ink);
                foreach(int s in sides)
                {
                    Box(g,P(x+s*.44f,6.6f,1),P(.7f,.48f,.28f),Iron);
                    Box(g,P(x+s*.44f,6.6f,.84f),P(.58f,.36f,.04f),milk);
                }
                Lamp(night,P(x,6.12f,.54f),8,Rgb(0xffedca),14);
            }
            Box(g,P(-5.26f,2.3f,17.58f),P(.46f,.32f,.32f),ink);
            Box(g,P(-5.26f,2.29f,17.4f),P(.35f,.24f,.04f),milk);
            Lamp(night,P(-4.92f,2.22f,17.17f),3,Rgb(0xffd094),6);
        }
    }
}
