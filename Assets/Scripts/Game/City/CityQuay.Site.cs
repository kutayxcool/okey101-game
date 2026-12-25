using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    internal static partial class CityQuay
    {
        const int QRed = 0xb62635, QGold = 0xf3b646, QMilk = 0xfff3d7, QBlue = 0x164262;
        const int QWood = 0x884329, QIron = 0x263440, QSilver = 0xb8ccd2;
        static readonly int[] QSides = { -1, 1 };

        static Vector3 QLight(Transform g, Transform night, Vector3 p) =>
            night.InverseTransformPoint(g.TransformPoint(p));

        static void QBoard(Transform g, Vector3 p, float w, float h, string title, int color)
        {
            Box(g, p, P(w,h,.05f), QGold);
            Box(g, p + P(0,0,.032f), P(w-.04f,h-.04f,.014f), color);
            Sign(g, title, p + P(0,0,.048f), h*.62f, Rgb(QMilk), 180);
        }

        static void QShade(Transform g, Vector3 foot, float height, float radius, int color)
        {
            Disc(g, foot + P(0,height/2,0), .054f, height, QWood);
            var top = Group(g,"Şemsiye",foot + P(0,height,0));
            for (int i=0; i<12; i++)
            {
                var panel = Group(top,"Dilim",Vector3.zero,30*i);
                float span = radius*.248f, run = radius*.966f;
                var mesh = Prism(new Vector2[] { new(0,0), new(span,run), new(-span,run) }, .022f);
                int c = i%2==0 ? color : QMilk;
                Put(panel,"Kanvas",mesh,Paint(c)).localRotation = Quaternion.Euler(17,0,0);
                Ball(panel,P(0,-run*.292f,run*.956f),P(2*span,.16f,.036f),c);
            }
            Ball(top,P(0,.035f,0),P(.12f,.11f,.12f),QGold);
        }

        static void QLantern(Transform g, Vector3 at)
        {
            var f = Group(g,"Fener",at);
            Disc(f,P(0,.02f,0),.18f,.04f,QIron);
            Disc(f,P(0,.145f,0),.125f,.21f,0xffcd66,true);
            foreach (int a in QSides)
                foreach (int b in QSides)
                    Disc(f,P(.05f*a,.145f,.05f*b),.012f,.21f,QIron);
            Put(f,"Başlık",Turned(new(0,300),new(35,300),new(100,255),new(0,250)),Brass);
        }

        static void SimitCart(Transform s, Transform night, Vector3 at, float yaw)
        {
            var g = Group(s,"Simit arabası",at,yaw);
            Solid(g,P(0,.68f,0),P(1.46f,.38f,.72f),QRed);
            Box(g,P(0,.895f,0),P(1.5f,.05f,.8f),QMilk);
            QBoard(g,P(0,.66f,.385f),1.22f,.27f,"TAZE SİMİT",QRed);
            foreach (int a in QSides)
            {
                foreach (int b in QSides)
                {
                    var wheel = Group(g,"Teker",P(.52f*a,.24f,.316f*b));
                    Box(wheel,P(0,.128f,-b*.068f),P(.07f,.25f,.045f),QIron);
                    Put(wheel,"Lastik",Tube(Arc(Vector3.zero,.215f,0,345,23),.025f,8,true),Paint(QIron))
                        .localRotation = Quaternion.Euler(90,0,0);
                    for (int i=0;i<10;i++)
                    {
                        float t=i*Mathf.PI/5;
                        Line(wheel,Vector3.zero,P(.207f*Mathf.Cos(t),.207f*Mathf.Sin(t),0),.013f,QMilk);
                    }
                    Disc(wheel,Vector3.zero,.09f,.1f,QRed).localRotation=Quaternion.Euler(90,0,0);
                    Box(g,P(.71f*a,1.19f,.36f*b),P(.05f,.54f,.05f),QRed);
                }
                Block(g,P(.71f*a,1.19f,0),P(.012f,.54f,.67f),Bootstrap.Current.glass,QSilver);
                Blocker(g,P(.69f*a,1.19f,0),P(.03f,.54f,.67f));
            }
            Block(g,P(0,1.19f,.36f),P(1.37f,.54f,.012f),Bootstrap.Current.glass,QSilver);
            Blocker(g,P(0,1.19f,.34f),P(1.37f,.54f,.028f));
            Box(g,P(0,1.49f,0),P(1.5f,.06f,.8f),QRed);
            foreach(int a in QSides)
                foreach(float x in new[]{-.669f,.448f})
                    Line(g,P(x,.92f,a*.31f),P(x,1.163f,a*.31f),.018f,QGold);
            Box(g,P(-.11f,1.175f,0),P(1.14f,.024f,.65f),QGold);
            var ring = Tube(Arc(Vector3.zero,.082f,0,342,19),.024f,8,true);
            for (int j=0;j<2;j++)
                for (int i=0;i<5;i++)
                    for (int k=-1;k<=1;k++)
                    {
                        var bread = Group(g,"Simit",P(-.54f+i*.222f,.944f+j*.267f,k*.215f),i*17);
                        Put(bread,"Kabuk",ring,Paint((i+j)%2==0 ? 0xc56520 : 0xa94918));
                        foreach (var v in Arc(P(0,.024f,0),.082f,0,330,11))
                            Ball(bread,v,P(.012f,.006f,.007f),QMilk);
                    }
            Disc(g,P(.57f,1.12f,0),.18f,.4f,QSilver);
            Disc(g,P(.57f,1.36f,0),.16f,.08f,QRed);
            Line(g,P(.57f,1.25f,-.08f),P(.57f,1.25f,-.17f),.035f,QIron);
            QShade(g,P(0,1.52f,0),.94f,1.12f,QRed);
            Lamp(night,QLight(g,night,P(0,1.41f,.14f)),.65f,Rgb(0xffdda1),2.6f);
        }

        static void IceCream(Transform s, Transform night, Vector3 at, float yaw)
        {
            var g=Group(s,"Maraş dondurması",at,yaw);
            Solid(g,P(0,.46f,0),P(1.94f,.92f,.84f),QRed);
            Box(g,P(0,.96f,0),P(2,.08f,.9f),QSilver);
            QBoard(g,P(0,.6f,.445f),1.64f,.32f,"DONDURMACI",0x821932);
            foreach (float y in new[]{.08f,.84f})
                Box(g,P(0,y,.435f),P(1.94f,.036f,.03f),QGold);
            int[] flavors={0xffdf9a,0xcb7456,0x9ac671,0xff8490,0xfff6e1,0x9964bc};
            for (int i=0;i<6;i++)
            {
                float x=(i%3-1)*.36f,z=i<3 ? -.18f : .18f;
                Disc(g,P(x,1.05f,z),.326f,.1f,QIron);
                Disc(g,P(x,1.108f,z),.35f,.016f,QSilver);
                Ball(g,P(x,1.116f,z),P(.31f,.115f,.31f),flavors[i]);
            }
            Line(g,P(.39f,1.16f,-.18f),P(.79f,1.97f,-.18f),.024f,QSilver);
            Ball(g,P(.39f,1.17f,-.18f),P(.12f,.046f,.086f),QSilver);
            var cone=Turned(new(0,140),new(54,140),new(2,0),new(0,0));
            foreach (int a in QSides)
            {
                foreach (int b in QSides)
                    Disc(g,P(a*.92f,1.65f,b*.37f),.055f,1.3f,QGold);
                float x=.716f*a;
                Disc(g,P(x,1.055f,.17f),.15f,.11f,QGold);
                for (int i=0;i<8+a;i++)
                    Put(g,"Külah",cone,Paint(i%2==0 ? 0xf2bd64 : 0xda9644),P(x,1.25f+.032f*i,.17f))
                        .localRotation=Quaternion.Euler(180,0,0);
                Disc(g,P(x,2.21f,.41f),.016f,.18f,QGold);
                Put(g,"Çan",Turned(new(0,150),new(48,135),new(70,36),new(103,0),new(0,0)),Brass,P(x,1.97f,.41f));
                Ball(g,P(x,1.953f,.41f),P(.045f,.05f,.045f),QGold);
            }
            var dome=Put(g,"Kadife kubbe",Turned(new(0,600),new(400,560),new(740,450),
                new(1040,260),new(1260,40),new(1260,0),new(0,0)),Tint(Velvet,0xb51832),P(0,2.3f,0));
            dome.localScale=P(1,1,.62f);
            for (int i=0;i<64;i++)
            {
                float t=i*Mathf.PI/32;
                float x=1.24f*Mathf.Sin(t),z=.765f*Mathf.Cos(t);
                Disc(g,P(x,2.245f,z),.026f,.11f,QGold);
                Ball(g,P(x,2.19f,z),P(.054f,.064f,.054f),QGold);
            }
            Ball(g,P(0,2.96f,0),P(.13f,.15f,.13f),QGold);
            Lamp(night,QLight(g,night,P(0,2.14f,0)),1.3f,Rgb(0xffdda5),4);
        }

        static void MusselStand(Transform s, Transform night, Vector3 at, float yaw)
        {
            var g=Group(s,"Midye dolma",at,yaw);
            Solid(g,P(0,.84f,0),P(1.5f,.08f,.9f),QBlue);
            foreach (int a in QSides)
            {
                foreach (int b in QSides)
                {
                    float z=b*.31f+a*.03f;
                    Line(g,P(a*.56f,.016f,z),P(-a*.56f,.784f,z),.047f,QSilver);
                }
                Disc(g,P(0,.4f,.31f*a),.075f,.13f,QGold).localRotation=Quaternion.Euler(90,0,0);
            }
            QBoard(g,P(0,.755f,.475f),1.06f,.24f,"MİDYECİ",QBlue);
            var tray=Group(g,"Tepsi",P(.13f,.88f,0));
            Disc(tray,P(0,.018f,0),.84f,.036f,QSilver);
            Put(tray,"Kenar",Tube(Arc(P(0,.041f,0),.41f,0,350,35),.012f,8,true),Brass);
            for(int j=1;j<=3;j++)
                for(int i=0;i<8*j;i++)
                {
                    var m=Group(tray,"Midye",Vector3.zero,i*45f/j+j*10);
                    float z=.108f*j;
                    Ball(m,P(0,.054f,z),P(.067f,.036f,.098f),0x141923);
                    Ball(m,P(0,.072f,z),P(.045f,.024f,.072f),0xf48134);
                    Ball(m,P(.024f,.087f,z),P(.014f,.062f,.096f),0x242b38)
                        .localRotation=Quaternion.Euler(0,0,24);
                }
            Disc(g,P(-.535f,.9f,.14f),.35f,.04f,QMilk);
            foreach(var v in Arc(P(-.535f,.967f,.14f),.103f,0,300,5))
                Ball(g,v,P(.096f,.094f,.106f),0xffda27);
            foreach(int a in QSides)
                Ball(g,P(-.535f+a*.05f,1.045f,.14f),P(.097f,.094f,.105f),0xffe450);
            QLantern(g,P(-.55f,.88f,-.22f));
            Lamp(night,QLight(g,night,P(-.55f,1.04f,-.12f)),.85f,Rgb(0xffc66a),3);
        }

        static void FishBoat(Transform s, Transform night, Vector3 at, float yaw)
        {
            var g=Group(s,"Balık ekmek teknesi",at,yaw);
            // Baş ve kıçta daralan kaplama kuşakları.
            void Course(float y,float h,float x,float z,Material mat)
            {
                var shape=new Vector2[] { new(-x,0),new(-.86f*x,-.72f*z),new(-.65f*x,-z),
                    new(.65f*x,-z),new(.86f*x,-.72f*z),new(x,0),new(.86f*x,.72f*z),
                    new(.65f*x,z),new(-.65f*x,z),new(-.86f*x,.72f*z) };
                Put(g,"Borda",Prism(shape,h),mat,P(0,y,-1.85f));
            }
            Course(-1.22f,.32f,3.14f,1.29f,Paint(QBlue));
            Course(-.9f,.45f,3.32f,1.43f,Tint(Planks,QRed));
            Course(-.45f,.065f,3.42f,1.5f,Gold);
            Course(-.385f,.215f,3.46f,1.52f,Paint(QRed));
            Course(-.17f,.07f,3.5f,1.55f,Planks);
            Blocker(g,P(0,-.6f,-1.85f),P(4.54f,1,3.1f));
            foreach(int a in QSides)
            {
                Blocker(g,P(a*2.63f,-.6f,-1.85f),P(.72f,1,2.18f));
                Blocker(g,P(a*3.16f,-.6f,-1.85f),P(.34f,1,.8f));
                foreach(float z in new[]{-2.86f,-.84f})
                {
                    Solid(g,P(a*2.08f,1.08f,z),P(.12f,2.36f,.12f),QRed);
                    foreach(float y in new[]{.04f,1.94f,2.18f})
                        Disc(g,P(a*2.08f,y,z),.19f,.07f,QGold);
                }
                float x=a*1.68f;
                Disc(g,P(x,2.16f,-.55f),.018f,.2f,QIron);
                QLantern(g,P(x,1.76f,-.55f));
                Disc(g,P(a*2.24f,.04f,-.61f),.13f,.28f,QGold);
                Disc(g,P(a*2.94f,.11f,.26f),.19f,.22f,QIron);
                Disc(g,P(a*2.94f,.245f,.26f),.26f,.05f,QIron);
                Put(g,"Palamar",Tube(Smooth(6,P(a*2.24f,.12f,-.61f),P(a*2.6f,.044f,-.15f),
                    P(a*2.94f,.16f,.26f)),.026f),Paint(0xd4a873));
                Put(g,"Yaldız",Tube(Smooth(5,P(a*1.06f,2.34f,-.331f),P(a*1.42f,2.43f,-.331f),
                    P(a*1.9f,2.32f,-.331f),P(a*2.17f,2.41f,-.331f),P(a*2.04f,2.45f,-.331f),
                    P(a*2,2.4f,-.331f)),.019f),Gold);
            }
            Solid(g,P(0,.41f,-.7f),P(3.86f,1.02f,.62f),QRed,Tint(Planks,QRed));
            Box(g,P(0,.96f,-.7f),P(3.96f,.08f,.76f),QMilk);
            for(int i=-4;i<=4;i++)
            {
                float x=i*.413f;
                Put(g,"Dalga",Tube(Smooth(5,P(x-.2f,.29f,-.375f),P(x,.57f,-.375f),
                    P(x+.16f,.44f,-.375f),P(x+.08f,.34f,-.375f),P(x+.025f,.41f,-.375f)),.022f),Gold);
            }
            Box(g,P(0,2.37f,-1.85f),P(4.64f,.22f,3),QRed);
            Box(g,P(0,2.51f,-1.85f),P(4.72f,.06f,3.08f),QGold);
            for(int i=0;i<5;i++)
                Box(g,P(0,2.59f+i*.1f,-1.85f),P(4.54f-i*.31f,.1f,2.9f-i*.55f),i==4 ? QGold : QRed);
            QBoard(g,P(0,2.4f,-.325f),2.06f,.38f,"BALIK EKMEK",QBlue);
            Solid(g,P(.97f,.34f,-2.52f),P(1.58f,.88f,.69f),QIron);
            Box(g,P(.97f,.8f,-2.52f),P(1.48f,.04f,.62f),0xc8441b,true);
            for(int i=0;i<24;i++)
                Box(g,P(.28f+i*.06f,.835f,-2.52f),P(.025f,.03f,.65f),QIron);
            for(int i=0;i<6;i++)
            {
                float x=.4f+i*.226f;
                Ball(g,P(x,.89f,-2.5f),P(.152f,.08f,.38f),QSilver);
                Ball(g,P(x,.873f,-2.724f),P(.139f,.046f,.09f),QBlue);
                for(int k=-1;k<=1;k++)
                    Box(g,P(x,.929f,-2.5f+k*.064f),P(.078f,.008f,.014f),QWood);
            }
            var basket=Group(g,"Ekmek sepeti",P(-1.23f,1,-.7f));
            Box(basket,P(0,.03f,0),P(.86f,.06f,.47f),QWood);
            foreach(int a in QSides)
                for(int i=0;i<4;i++)
                {
                    float y=.08f+i*.04f;
                    Box(basket,P(0,y,a*.219f),P(.86f,.037f,.032f),0xcb8944);
                    Box(basket,P(a*.414f,y,0),P(.032f,.037f,.406f),0xbb7432);
                }
            for(int i=-2;i<=2;i++)
                Ball(basket,P(i*.15f,.195f,0),P(.146f,.27f,.39f),0xefad50);
            Lamp(night,QLight(g,night,P(0,2,-1.2f)),3,Rgb(0xffcc83),6);
        }

        static void TeaGarden(Transform s, Transform night, Vector3 at, float yaw, System.Random r)
        {
            var g=Group(s,"Çay bahçesi",at,yaw);
            var cloth=Lit(Tex(128,(x,y)=>Rgb(((x/16+y/16)&1)==0 ? 0x3278bc : 0xfff9eb)));
            for(int i=0;i<6;i++)
            {
                var table=Group(g,"Sofra",P((i%3-1)*3,0,i<3 ? -.46f : 1.56f));
                Solid(table,P(0,.72f,0),P(.8f,.08f,.8f),QWood);
                Blocker(table,P(0,.34f,0),P(.68f,.68f,.68f));
                foreach(int a in QSides)
                {
                    foreach(int b in QSides)
                        Box(table,P(a*.32f,.34f,b*.32f),P(.058f,.68f,.058f),QWood);
                    Thonet(table,P(a*.76f,0,0),-a*90+r.Next(-9,10),r.Next(2)==0 ? QWood : 0x542d22);
                }
                if(i==1 || i==2 || i==4)
                    Thonet(table,P(0,0,-.76f),r.Next(-7,8),0xb36a39);
                Slab(table,P(0,.766f,0),P(.84f,.012f,.84f),cloth,.84f);
                foreach(int a in QSides)
                {
                    Slab(table,P(0,.69f,a*.41f),P(.84f,.14f,.02f),cloth,.84f);
                    Slab(table,P(a*.41f,.69f,0),P(.02f,.14f,.8f),cloth,.84f);
                    var tea=Group(table,"Çay",P(a*.317f,.772f,a*.273f));
                    Disc(tea,P(0,.008f,0),.134f,.016f,QMilk);
                    Put(tea,"İnce belli",Turned(new(0,122),new(35,122),new(25,77),
                        new(36,40),new(26,16),new(0,16)),Paint(0x922f14));
                    Disc(tea,P(0,.125f,0),.073f,.006f,QGold);
                }
                if(i==3) QBackgammon(table);
            }
            foreach(int a in QSides)
            {
                QShade(g,P(a*1.5f,0,.56f),2.83f,1.43f,a<0 ? 0x238d93 : QRed);
                Blocker(g,P(a*1.5f,1,.56f),P(.08f,2,.08f));
                Lamp(night,QLight(g,night,P(a*1.5f,2.19f,.56f)),2.3f,Rgb(0xffdfa4),5);
            }
            for(int i=0;i<7;i++)
            {
                float x=-2.15f+i*1.02f;
                Solid(g,P(x,.19f,-2.26f),P(.98f,.38f,.42f),QWood,Planks);
                Box(g,P(x,.4f,-2.26f),P(1,.04f,.46f),0xb86a44);
                for(int j=-1;j<=1;j++)
                    Ball(g,P(x+j*.3f,.61f,-2.26f),P(.38f,.56f+r.Next(9)*.02f,.41f),
                        j==0 ? 0x488342 : 0x316847);
            }
            var hut=Group(g,"Çay ocağı",P(-3.6f,0,-1.9f));
            Solid(hut,P(0,1.12f,-.54f),P(1.76f,2.24f,.1f),0x256862);
            Box(hut,P(0,1.12f,-.48f),P(1.56f,2.24f,.02f),QMilk);
            Box(hut,P(0,.06f,-.455f),P(1.52f,.12f,.03f),QWood);
            foreach(int a in QSides)
            {
                Solid(hut,P(a*.83f,1.12f,.02f),P(.1f,2.24f,1.02f),0x256862);
                Box(hut,P(a*.77f,1.12f,.03f),P(.02f,2.24f,1),QMilk);
                Box(hut,P(a*.745f,.06f,.035f),P(.03f,.12f,1.01f),QWood);
            }
            Solid(hut,P(0,2.32f,0),P(1.8f,.16f,1.2f),QRed);
            Box(hut,P(0,2.22f,.03f),P(1.52f,.04f,1),QMilk);
            QBoard(hut,P(0,2.25f,.625f),1.37f,.28f,"ÇAY OCAĞI",QBlue);
            Solid(hut,P(0,.47f,.26f),P(1.43f,.94f,.54f),QWood,Planks);
            Put(hut,"Semaver",Turned(new(0,630),new(76,630),new(76,510),new(202,456),
                new(210,170),new(132,110),new(180,0),new(0,0)),Brass,P(.25f,.94f,.25f));
            Line(hut,P(.25f,1.18f,.45f),P(.25f,1.18f,.59f),.035f,QGold);
            Disc(hut,P(.25f,1.2f,.59f),.034f,.1f,QIron);
            for(int i=0;i<3;i++)
                Disc(hut,P(-.52f+i*.15f,1.01f,.32f),.124f,.14f,QMilk);
            foreach(int a in QSides)
                Disc(g,P(a*4.38f,1.52f,2.31f),.062f,3.04f,QWood);
            Vector3 Cable(float x) => P(x,2.49f+.028f*x*x,2.31f);
            for(int i=0;i<24;i++)
            {
                float x=-4.38f+.365f*i;
                Line(g,Cable(x),Cable(x+.365f),.015f,QIron);
                var v=(Cable(x)+Cable(x+.365f))*.5f;
                Disc(g,v-P(0,.033f,0),.035f,.066f,QIron);
                Ball(g,v-P(0,.106f,0),P(.085f,.098f,.085f),0xffdf92,true);
            }
        }

        static void QBackgammon(Transform table)
        {
            var board=Group(table,"Tavla",P(0,.772f,0));
            Box(board,P(0,.02f,0),P(.65f,.04f,.45f),QWood);
            var point=Prism(new Vector2[]{new(-.022f,0),new(.022f,0),new(0,.16f)},.005f);
            foreach(int a in QSides)
            {
                Box(board,P(a*.159f,.045f,0),P(.296f,.01f,.41f),0xe1ac67);
                for(int i=0;i<6;i++)
                    foreach(int b in QSides)
                    {
                        float x=a*(.037f+.048f*i);
                        Put(board,"Hane",point,Paint(i%2==0 ? QRed : QIron),P(x,.05f,b*.2f),b>0 ? 180 : 0);
                        if(i==0 || i==4)
                            for(int j=0;j<(i==0 ? 2 : 3);j++)
                                Disc(board,P(x,.061f,b*(.178f-.043f*j)),.041f,.012f,a*b>0 ? QMilk : QIron);
                    }
            }
        }

        static void BigLetters(Transform s, Transform night, Vector3 at, float yaw)
        {
            var g=Group(s,"Kordon harfleri",at,yaw);
            Solid(g,P(0,.17f,0),P(9,.34f,.94f),0xfffefa);
            Sign(g,"BEN BU ŞEHRİ BİLİRİM",P(0,.17f,.48f),.224f,Rgb(QBlue),180);
            Blocker(g,P(0,1.19f,0),P(8.76f,1.7f,.39f));
            int[] colors={0xf14748,0xff9328,0x178fc3,0x14ae89,0xad54b9,0xed5087,0x3957ad,0xf4bb24};
            // Yazı düzleminde sağ yön yerel -X.
            for(int i=0;i<8;i++)
            {
                char ch="RICHCITY"[i];
                var letter=Group(g,ch.ToString(),P((3.5f-i)*1.11f,.34f,0));
                int c=colors[i];
                void Bar(float x,float y,float w,float h)
                {
                    Box(letter,P(-x,y,0),P(w,h,.4f),c);
                    int n=Mathf.Max(1,Mathf.RoundToInt(Mathf.Max(w,h)/.205f));
                    for(int k=0;k<n;k++)
                    {
                        float t=(k+.5f)/n-.5f;
                        float u=w>h ? x+w*t : x,v=w>h ? y : y+h*t;
                        Disc(letter,P(-u,v,.21f),.065f,.02f,QMilk,true).localRotation=Quaternion.Euler(90,0,0);
                    }
                }
                void Diagonal(float x,float y,float u,float v)
                {
                    var a=P(-x,y,0);
                    var b=P(-u,v,0);
                    var t=Group(letter,"Eğik kol",(a+b)/2);
                    t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
                    Box(t,Vector3.zero,P(.246f,(b-a).magnitude,.38f),c);
                    for(int k=0;k<4;k++)
                        Ball(t,P(0,(k-1.5f)*(b-a).magnitude/4,.19f),P(.062f,.062f,.052f),QMilk,true);
                }
                switch(ch)
                {
                    case 'R':
                        Bar(-.345f,.85f,.27f,1.7f);
                        Bar(.08f,1.57f,.58f,.26f);
                        Bar(.345f,1.22f,.25f,.44f);
                        Bar(.08f,.87f,.58f,.26f);
                        Diagonal(-.065f,.821f,.374f,.061f);
                        break;
                    case 'I':
                    case 'T':
                        Bar(0,1.56f,ch=='I' ? .76f : .98f,.28f);
                        if(ch=='I') { Bar(0,.14f,.76f,.28f); Bar(0,.85f,.28f,1.14f); }
                        else Bar(0,.71f,.28f,1.42f);
                        break;
                    case 'C':
                        Bar(0,.14f,.93f,.28f);
                        Bar(0,1.56f,.93f,.28f);
                        Bar(-.325f,.85f,.28f,1.14f);
                        break;
                    case 'H':
                        foreach(int a in QSides) Bar(.35f*a,.85f,.27f,1.7f);
                        Bar(0,.85f,.43f,.28f);
                        break;
                    case 'Y':
                        Bar(0,.43f,.28f,.86f);
                        foreach(int a in QSides) Diagonal(0,.805f,a*.38f,1.65f);
                        break;
                }
            }
            foreach(int a in QSides)
                Lamp(night,QLight(g,night,P(a*2.2f,1.2f,.88f)),1.45f,Rgb(0xffe2af),5);
        }

        internal static void Telescope(Transform s, Vector3 at, float yaw)
        {
            var g=Group(s,"Seyir dürbünü",at,yaw);
            Solid(g,P(0,.095f,.57f),P(.85f,.19f,.52f),QIron);
            for(int i=0;i<6;i++)
                Box(g,P(0,.198f,.37f+i*.08f),P(.78f,.016f,.027f),QSilver);
            Put(g,"Döküm",Turned(new(0,1290),new(143,1290),new(143,1210),new(71,1150),
                new(85,250),new(173,110),new(290,72),new(290,0),new(0,0)),Paint(QIron));
            Blocker(g,P(0,.8f,0),P(.32f,1.6f,.34f));
            Disc(g,P(0,1.31f,0),.29f,.04f,QGold);
            Box(g,P(0,1.42f,0),P(.44f,.18f,.22f),QSilver);
            Box(g,P(0,1.422f,.115f),P(.088f,.017f,.01f),QIron);
            foreach(int a in QSides)
            {
                Box(g,P(a*.25f,1.444f,0),P(.06f,.388f,.08f),QIron);
                Line(g,P(a*.196f,1.59f,0),P(a*.296f,1.59f,0),.052f,QGold);
                var tube=Group(g,"Optik",P(.107f*a,1.59f,0));
                tube.localRotation=Quaternion.Euler(86,0,0);
                Put(tube,"Gövde",Turned(new(0,245),new(47,245),new(47,164),new(85,125),
                    new(103,-212),new(0,-212)),Finish(QSilver,.58f,.55f));
                Disc(tube,P(0,.25f,0),.108f,.026f,QIron);
                Disc(tube,P(0,-.224f,0),.19f,.024f,QBlue);
            }
        }

        static void KiteStand(Transform s, Vector3 at, float yaw)
        {
            var g=Group(s,"Uçurtmacı",at,yaw);
            Solid(g,P(0,.24f,0),P(1.24f,.48f,.7f),QWood,Planks);
            foreach(int a in QSides)
                Box(g,P(.45f*a,.24f,.365f),P(.065f,.48f,.03f),QGold);
            Disc(g,P(0,1.82f,-.12f),.076f,2.68f,QWood);
            int[] colors={0xf34c48,0x1bb8ce,0xf6ae23,0x8656ca,0x32ad6f,0xe94a8a,0x3875d6};
            var sail=Prism(new Vector2[]{new(0,-.37f),new(.277f,0),new(0,.24f),new(-.277f,0)},.013f);
            foreach(int row in new[]{0,1})
            {
                float y=3.12f-row*1.13f,w=1.12f-row*.34f;
                Line(g,P(-w,y,-.12f),P(w,y,-.12f),.044f,QWood);
                for(int i=0;i<4-row;i++)
                {
                    int c=colors[i+4*row];
                    float x=(i-1.5f+.5f*row)*.71f;
                    var kite=Group(g,"Uçurtma",P(x,y-.36f,0));
                    Line(kite,P(0,.36f,-.12f),P(0,.24f,0),.009f,QMilk);
                    Put(kite,"Yelken",sail,Paint(c)).localRotation=Quaternion.Euler(90,0,0);
                    Line(kite,P(0,-.37f,.02f),P(0,.24f,.02f),.014f,QMilk);
                    Line(kite,P(-.277f,0,.021f),P(.277f,0,.021f),.012f,QGold);
                    Vector3 Tail(int k)=>P(.055f*Mathf.Sin(k*1.7f),-.37f-k*.119f,0);
                    for(int j=1;j<=3;j++)
                    {
                        Line(kite,Tail(j-1),Tail(j),.009f,c);
                        Box(kite,Tail(j),P(.102f,.032f,.015f),j==2 ? QMilk : c)
                            .localRotation=Quaternion.Euler(0,0,j%2==0 ? -24 : 24);
                    }
                }
            }
            for(int i=0;i<7;i++)
            {
                var v=P(-1.56f+(i%3-1)*.35f,1.64f+i/3*.46f,.38f+i/3*.44f);
                Line(g,P(-.55f,.48f,.29f),v-P(0,.212f,0),.007f,QMilk);
                Ball(g,v,P(.327f,.44f,.327f),colors[i]);
            }
        }

        static void CatHouse(Transform s, Vector3 at, float yaw)
        {
            var g=Group(s,"Kedi evi",at,yaw);
            Solid(g,P(0,.056f,0),P(1.54f,.112f,.82f),QWood,Planks);
            Solid(g,P(0,.452f,-.37f),P(1.5f,.68f,.06f),0x238885);
            Box(g,P(0,.452f,-.33f),P(1.38f,.68f,.02f),QMilk);
            foreach(int i in new[]{-1,0,1})
            {
                Solid(g,P(.72f*i,.452f,.025f),P(.06f,.68f,.73f),0x238885);
                foreach(int a in QSides)
                    if(i*a<=0)
                        Box(g,P(.72f*i+.04f*a,.452f,.01f),P(.02f,.68f,.66f),QMilk);
            }
            foreach(int a in QSides)
            {
                var bay=Group(g,"Yuva",P(.36f*a,0,0));
                int c=a>0 ? 0xffac38 : 0x42babc;
                Box(bay,P(0,.14f,-.305f),P(.62f,.056f,.03f),QWood);
                Ball(bay,P(0,.153f,0),P(.56f,.082f,.52f),a>0 ? QRed : QBlue);
                foreach(int b in QSides)
                {
                    Solid(bay,P(.256f*b,.36f,.365f),P(.148f,.496f,.05f),c);
                    Box(bay,P(.246f*b,.36f,.33f),P(.128f,.496f,.02f),QMilk);
                    Box(bay,P(.197f*b,.36f,.405f),P(.03f,.496f,.03f),QMilk);
                }
                Solid(bay,P(0,.7f,.365f),P(.66f,.184f,.05f),c);
                Box(bay,P(0,.7f,.33f),P(.62f,.184f,.02f),QMilk);
                Box(bay,P(0,.624f,.405f),P(.424f,.032f,.03f),QMilk);
                var bowl=Group(g,a>0 ? "Su" : "Mama",P(a*.24f,0,.64f));
                Put(bowl,"Kap",Turned(new(0,90),new(126,90),new(148,0),new(0,0)),Paint(c));
                Disc(bowl,P(0,.094f,0),.216f,.008f,a>0 ? 0x67c9ef : QWood);
                if(a<0)
                    foreach(var v in Arc(P(0,.11f,0),.068f,0,315,7))
                        Ball(bowl,v,P(.04f,.032f,.04f),0xb46b31);
            }
            Box(g,P(0,.812f,0),P(1.5f,.04f,.8f),QMilk);
            for(int i=-4;i<=4;i++)
                Box(g,P(i*.18f,.874f,0),P(.179f,.084f,.97f),i%2==0 ? QRed : 0xcf3941);
            QBoard(g,P(0,.839f,.51f),.78f,.18f,"KEDİ EVİ",QBlue);
        }

        static (Transform root, Transform left, Transform right) Gull(Transform parent, Vector3 at, bool folded)
        {
            var root=Group(parent,"Martı",at);
            const int white=0xfffdf4, grey=0xabbcc8, yellow=0xffb523;
            Ball(root,Vector3.zero,P(.178f,.17f,.45f),white);
            Ball(root,P(0,.088f,.161f),P(.14f,.144f,.15f),white);
            Ball(root,P(0,.077f,.261f),P(.052f,.037f,.105f),yellow);
            Ball(root,P(0,.012f,-.231f),P(.129f,.045f,.106f),QIron);
            Transform Wing(int side)
            {
                var pivot=Group(root,side<0 ? "Sol omuz" : "Sağ omuz",P(side*.068f,.033f,.045f));
                Ball(root,P(side*.055f,.109f,.2f),P(.018f,.018f,.018f),QIron);
                if(folded)
                {
                    Ball(pivot,P(side*.009f,0,-.105f),P(.064f,.11f,.323f),grey);
                    Line(root,P(side*.042f,-.067f,0),P(side*.042f,-.155f,0),.015f,yellow);
                    Ball(root,P(side*.042f,-.158f,.021f),P(.043f,.016f,.081f),yellow);
                }
                else
                {
                    Ball(pivot,P(side*.13f,.019f,-.02f),P(.304f,.064f,.18f),grey);
                    Ball(pivot,P(side*.38f,.009f,-.056f),P(.304f,.036f,.119f),grey);
                    Ball(root,P(side*.038f,-.059f,-.141f),P(.032f,.026f,.096f),yellow);
                }
                return pivot;
            }
            return (root,Wing(-1),Wing(1));
        }
    }
}
