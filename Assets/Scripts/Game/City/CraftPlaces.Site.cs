using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Üç mutfağın durağan görünümü.
    internal static partial class CraftPlaces
    {
        const int KitInk=0x263338, KitMilk=0xffefcd, KitLeaf=0x47866a, KitRed=0xb53636;
        const int KitZinc=0xaabbba, KitGold=0xe9b451, KitOak=0x98582e, KitBlue=0x22548a;
        static readonly int[] KitSides={-1,1};
        static readonly int[] KitFlavours={0xcb4054,0xe59635,0x79a550,0x963c62,0x369791};
        static Material KitCopper => Finish(0xc66535,.72f,.55f);

        static void KitGlass(Transform p,Vector3 at,Vector3 size)
        {
            Block(p,at,size,Bootstrap.Current.glass,0xafd6d9);
        }

        static void KitPot(Transform p,Vector3 at,float d)
        {
            var t=Group(p,"Dövme bakır",at);
            t.localScale=Vector3.one*d;
            Put(t,"Gövde",Lathe(new(0,0),new(380,0),new(475,95),new(485,480),
                new(500,500),new(500,530),new(464,530),new(448,110),new(0,65)),KitCopper);
            Disc(t,P(0,.428f,0),.92f,.012f,0x92391e);
            foreach(int s in KitSides)
                Put(t,"Kulp",Tube(new[]{P(s*.47f,.37f,-.12f),P(s*.63f,.42f,-.1f),
                    P(s*.63f,.42f,.1f),P(s*.47f,.37f,.12f)},.025f),Brass);
        }

        static void KitJar(Transform p,Vector3 at,int i,bool tin=false)
        {
            var t=Group(p,tin?"Teneke":"Kavanoz",at);
            int c=KitFlavours[i%5];
            Disc(t,P(0,.13f,0),.18f,.26f,c);
            if(!tin) KitGlass(t,P(0,.13f,0),P(.19f,.25f,.19f));
            Disc(t,P(0,.275f,0),.2f,.03f,KitGold);
            float face=tin ? -.09f : -.095f;
            Box(t,P(0,.14f,face-.0045f),P(.105f,.071f,.009f),KitMilk);
            if(!tin) Box(t,P(0,.14f,face-.0115f),P(.066f,.012f,.005f),KitInk);
        }

        static void KitPack(Transform p,Vector3 at,int i)
        {
            Box(p,at+P(0,.055f,0),P(.29f,.11f,.2f),KitFlavours[i%5]);
            Box(p,at+P(0,.114f,0),P(.075f,.008f,.2f),KitMilk);
            Box(p,at+P(0,.055f,-.104f),P(.075f,.11f,.008f),KitMilk);
            Disc(p,at+P(0,.122f,0),.05f,.008f,KitGold);
        }

        static void KitCrate(Transform p,Vector3 at,float w,float h,float d)
        {
            var t=Group(p,"Sandık",at);
            Slab(t,P(0,h/2,0),P(w-.06f,h,d-.06f),Planks,.8f,true);
            foreach(int s in KitSides)
            {
                foreach(float y in new[]{.045f,h-.045f})
                    Box(t,P(0,y,s*(d/2-.015f)),P(w,.09f,.03f),KitOak);
                Box(t,P(s*(w/2-.015f),h/2,0),P(.03f,h,d-.06f),KitOak);
                Line(t,P(-w/2+.03f,.12f,s*(d/2-.015f)),P(w/2-.03f,h-.12f,s*(d/2-.015f)),.03f,KitOak);
            }
        }

        static void KitSack(Transform p,Vector3 at)
        {
            var t=Group(p,"Şeker çuvalı",at);
            Put(t,"Keten",Lathe(new(0,0),new(170,0),new(225,100),new(215,410),
                new(60,510),new(105,570),new(0,560)),Paint(0xe0be87));
            Disc(t,P(0,.51f,0),.145f,.03f,KitRed);
            Put(t,"Kuşak",Lathe(new(222,217),new(228,219),new(226,281),new(219,283)),Paint(KitLeaf));
            Blocker(t,P(0,.26f,0),P(.42f,.52f,.42f));
        }

        // Raf kotları tahtanın üst yüzünden alınır.
        static void KitShelf(Transform g,float x,float z,float bottom,float top,float length,
            float depth,float[] levels,bool factory=false)
        {
            var t=Group(g,"Raf",P(x,0,z));
            int n=factory?3:1;
            float pitch=length/n;
            for(int i=0;i<=n;i++)
            {
                float u=-length/2+i*pitch+(i==0?.03f:i==n?-.03f:0);
                foreach(int s in KitSides)
                    Box(t,P(s*(depth/2-.03f),(bottom+top)/2,u),P(.06f,top-bottom,.06f),factory?KitBlue:KitOak);
            }
            for(int i=0;i<n;i++)
            foreach(float y in levels)
            {
                float a=-length/2+i*pitch+(i==0?.06f:.03f);
                float b=-length/2+(i+1)*pitch-(i==n-1?.06f:.03f);
                Slab(t,P(0,y-.03f,(a+b)/2),P(depth,.06f,b-a),factory?Steel:Planks,1,true);
                if(factory)
                    foreach(int s in KitSides)
                        Box(t,P(s*.32f,y-.11f,(a+b)/2),P(.06f,.1f,b-a),0xeb7624);
            }
            Blocker(t,P(0,(bottom+top)/2,0),P(depth,top-bottom,length));
        }

        static void KitStove(Transform g,Vector3 at,int rows)
        {
            var t=Group(g,"Ocak",at);
            float d=rows*.38f;
            Slab(t,P(0,.06f,0),P(.88f,.12f,d),Steel,1,true);
            for(int i=0;i<rows*2;i++)
            {
                float x=(i%2)*.44f-.22f,z=.19f-d/2+i/2*.38f;
                Disc(t,P(x,.14f,z),.31f,.04f,KitInk);
                if(i==0 || i==3) KitPot(t,P(x,.16f,z),.31f);
                else Disc(t,P(x,.17f,z),.19f,.02f,KitZinc);
                Box(t,P((i-(rows-.5f))*.15f,.06f,-d/2-.025f),P(.08f,.07f,.05f),KitInk);
            }
        }

        static void Cage(Transform g,Transform lit,System.Random r)
        {
            foreach(float x in new[]{9.32f,11.28f}) KitCrate(g,P(x,.02f,16.72f),.62f,.8f,.57f);
            Slab(g,P(10.3f,.86f,16.72f),P(2.6f,.08f,.62f),Planks,1,true,"Kapı tablası");
            Blocker(g,P(10.3f,.42f,16.72f),P(2.6f,.8f,.62f));
            KitStove(g,P(10.3f,.9f,16.72f),1);
            var gas=Group(g,"Tüp",P(10.3f,.02f,16.72f));
            Put(gas,"Emaye",Lathe(new(0,0),new(175,0),new(195,55),new(195,480),
                new(158,540),new(65,570),new(0,570)),Finish(0x218a8c,.5f));
            Disc(gas,P(0,.61f,0),.09f,.08f,KitGold);
            Put(gas,"Hortum",Tube(new[]{P(0,.65f,0),P(.22f,.67f,0),P(.26f,.8f,0)},.016f),Dark);
            for(int i=0;i<3;i++)
            {
                KitJar(g,P(9.17f+i*.255f,.9f,16.68f),i);
                KitPack(g,P(11.17f,.9f+i*.126f,16.7f),i+2);
            }
            KitShelf(g,11.55f,15.95f,.02f,1.56f,.8f,.28f,new[]{.77f,1.42f});
            foreach(float y in new[]{.77f,1.42f})
                for(int i=0;i<3;i++) KitJar(g,P(11.55f,y,15.72f+i*.23f),i+1,true);

            for(int i=0;i<3;i++)
            {
                float z=15.67f+i*.29f;
                Line(g,P(8.85f,1.704f,z),P(9.05f,1.704f,z),.027f,KitOak);
                Line(g,P(9.05f,1.704f,z),P(9.05f,1.32f,z),.028f,KitZinc);
                if(i==0) Ball(g,P(9.05f,1.25f,z),P(.09f,.15f,.15f),KitZinc);
                if(i==1)
                {
                    Disc(g,P(9.05f,1.22f,z),.21f,.023f,KitZinc).localEulerAngles=P(0,0,90);
                    for(int j=-2;j<=2;j++)
                        Box(g,P(9.066f,1.22f+j*.03f,z),P(.009f,.009f,.14f),KitInk);
                }
                if(i==2)
                {
                    KitPot(g,P(9.05f,1.24f,z),.16f);
                    Line(g,P(9.05f,1.32f,z),P(9.12f,1.31f,z),.02f,KitOak);
                }
            }
            Box(g,P(10.3f,2.6635f,17.16f),P(.05f,.113f,.05f),KitOak);
            Line(g,P(10.3f,2.745f,15.4f),P(10.3f,2.745f,17.16f),.05f,KitOak);
            Line(g,P(10.3f,2.72f,16.28f),P(10.3f,2.4f,16.28f),.018f,KitInk);
            Disc(g,P(10.3f,2.36f,16.28f),.08f,.08f,KitInk);
            Ball(g,P(10.3f,2.23f,16.28f),P(.15f,.18f,.15f),0xffdf93,true);
            Lamp(lit,P(10.3f,2.11f,16.28f),2,Rgb(0xffaa58),4);
        }

        static Material KitTile(int a,int b)
        {
            return StreetKit.Lit(StreetKit.Tex(256,(x,y)=>
                x%64<2 || y%64<2 ? Rgb(0x998c7b) :
                Rgb(((x/64+y/64)&1)==0?a:b)*(.95f+.05f*Mathf.PerlinNoise(x*.1f,y*.1f))),.54f);
        }

        static void KitWindow(Transform g,float x)
        {
            var t=Group(g,"Kavisli vitrin",P(x,0,-1.3f));
            Slab(t,P(0,.35f,0),P(5,.46f,.2f),Cini,1,true);
            Slab(t,P(0,.62f,-.16f),P(5,.08f,.88f),Marble,1,true);
            Blocker(t,P(0,1.59f,-.22f),P(5,1.86f,.76f));
            Vector3 Edge(int i) => P((i-5)*.5f,1.59f,.23f*Mathf.Sin(i*Mathf.PI/10));
            for(int i=0;i<10;i++)
            {
                var a=Edge(i);
                var b=Edge(i+1);
                var pane=Group(t,"Cam",(a+b)/2,-Mathf.Atan2(b.z-a.z,.5f)*Mathf.Rad2Deg);
                KitGlass(pane,Vector3.zero,P((b-a).magnitude-.024f,1.86f,.018f));
                if(i>0) Box(t,a,P(.024f,1.86f,.036f),i%2==0?KitLeaf:KitGold);
            }
            for(int i=0;i<9;i++)
            {
                float u=(i-4)*.54f;
                if(i%3==1)
                {
                    for(int j=0;j<7;j++)
                        Disc(t,P(u,.72f+j*.12f,-.28f),.45f-.047f*j,.12f,KitFlavours[(i+j)%5]);
                    Ball(t,P(u,1.57f,-.28f),Vector3.one*.14f,KitGold);
                }
                else
                {
                    var row=Group(t,"Teşhir",P(u,.66f,-.29f),180);
                    KitJar(row,P(-.12f,0,0),i);
                    KitJar(row,P(.12f,0,0),i+1,true);
                    Sign(row,i%2==0?"ÇAY":"KAHVE",P(.12f,.139f,-.105f),.03f,Rgb(KitInk));
                }
            }
        }

        static void KitFront(Transform g)
        {
            foreach(float x in new[]{-9.45f,-4.15f,-2.25f,3.05f})
            {
                Slab(g,P(x,1.32f,-1.3f),P(.3f,2.4f,.2f),Paint(KitLeaf),1,true);
                Box(g,P(x,1.32f,-1.18f),P(.09f,2.4f,.04f),0x99bc80);
                foreach(float y in new[]{.21f,2.43f})
                    Box(g,P(x,y,-1.14f),P(.3f,.18f,.04f),KitGold);
            }
            KitWindow(g,-6.8f);
            KitWindow(g,.4f);
            Slab(g,P(-3.2f,3.02f,-1.3f),P(12.8f,1,.2f),Paint(KitLeaf),1,true);
            Box(g,P(-3.2f,3.15f,-1.14f),P(12.7f,.94f,.12f),0x184d42);
            foreach(float y in new[]{2.71f,3.59f})
                Box(g,P(-3.2f,y,-1.065f),P(12.6f,.033f,.03f),KitGold);
            Sign(g,"ESKİ ŞEKERCİ",P(-3.2f,3.29f,-1.055f),.55f,Rgb(KitGold),180);
            Sign(g,"ÇAY · KAHVE · LOKUM · AKİDE",P(-3.2f,2.87f,-1.055f),.2f,Rgb(KitMilk),180);
            foreach(float x in new[]{-8.15f,1.75f})
            {
                Disc(g,P(x,3.15f,-1.05f),.59f,.06f,KitGold).localEulerAngles=P(90,0,0);
                Box(g,P(x,3.15f,-1.01f),P(.27f,.27f,.02f),KitRed).localEulerAngles=P(0,0,45);
            }
            Box(g,P(-3.2f,2.63f,-1.135f),P(12.8f,.08f,.13f),KitLeaf);
            for(int i=0;i<32;i++)
            {
                float x=-9.6f+i*.4f;
                int c=i%2==0?0xe58494:KitMilk;
                Slant(g,x,x+.4f,-1.07f,2.61f,-.36f,2.36f,.05f,Paint(c));
                Box(g,P(x+.2f,2.325f,-.34f),P(.4f,.17f,.04f),c);
            }

            Slab(g,P(-3.2f,5.22f,-6.7f),P(12.8f,3.4f,11),Plaster(0xbc7874),3,true);
            for(int i=0;i<6;i++)
            {
                float x=-8.45f+i*2.1f;
                Box(g,P(x,5.23f,-1.15f),P(1.42f,2,.1f),KitMilk);
                foreach(int s in KitSides)
                    Block(g,P(x+s*.31f,5.23f,-1.08f),P(.55f,1.77f,.04f),Finish(0x426571,.85f),KitInk);
                Box(g,P(x,5.64f,-1.04f),P(1.26f,.07f,.04f),KitMilk);
                Box(g,P(x,4.16f,-1.09f),P(1.65f,.14f,.22f),KitMilk);
            }
            Box(g,P(-3.2f,6.99f,-6.7f),P(13.34f,.14f,11.56f),KitOak);
            var roof=Tint(Shutter,0xb6482b);
            Slant(g,-9.95f,3.55f,-12.6f,7.06f,-6.7f,8.16f,.12f,roof);
            Slant(g,-9.95f,3.55f,-6.7f,8.16f,-.8f,7.06f,.12f,roof);
            foreach(float x in new[]{-9.44f,3.2f})
                Put(g,"Alın",Prism(new[]{new Vector2(0,-5.9f),new Vector2(1.1f,0),new Vector2(0,5.9f)},.16f),
                    Plaster(0xbc7874),P(x,7.06f,-6.7f)).localEulerAngles=P(0,0,90);
            Disc(g,P(-4,7.92f,-11.6f),.43f,1.34f,KitZinc);
            Disc(g,P(-4,8.64f,-11.6f),.61f,.1f,KitInk);
        }

        static void KitSales(Transform g)
        {
            var t=Group(g,"Şeker bankosu",P(-6.5f,0,-3.9f),180);
            Slab(t,P(0,.29f,0),P(3.8f,.34f,.76f),Planks,1,true);
            Slab(t,P(0,1.02f,0),P(3.8f,.08f,.8f),Marble,1,true);
            Blocker(t,P(0,.72f,0),P(3.8f,.52f,.76f));
            KitGlass(t,P(0,.72f,-.37f),P(3.8f,.52f,.02f));
            foreach(int s in KitSides)
            {
                KitGlass(t,P(s*1.89f,.72f,.01f),P(.02f,.52f,.74f));
                foreach(float z in new[]{-.33f,.35f})
                    Box(t,P(s*1.84f,.72f,z),P(.06f,.52f,.06f),KitGold);
            }
            for(int i=0;i<8;i++)
            {
                float x=(i-3.5f)*.44f;
                Box(t,P(x,.48f,0),P(.41f,.04f,.59f),KitMilk);
                for(int j=0;j<6;j++)
                    Ball(t,P(x+(j%2-.5f)*.17f,.58f,(j/2-1)*.17f),Vector3.one*.16f,KitFlavours[(i+j/2)%5]);
            }
            Block(g,P(-6.5f,2.16f,-5.58f),P(4.1f,2.56f,.04f),Finish(0xabcacb,.95f,.7f),KitZinc);
            for(int i=0;i<3;i++)
            {
                float y=2.01f+i*.50f;
                Slab(g,P(-6.5f,y-.03f,-5.44f),P(4,.06f,.24f),Planks);
                for(int j=0;j<12;j++)
                {
                    float x=-8.26f+j*.32f;
                    Disc(g,P(x,y+.14f,-5.43f),.14f,.28f,KitFlavours[(i+j)%5]);
                    Disc(g,P(x,y+.34f,-5.43f),.06f,.12f,KitLeaf);
                    Disc(g,P(x,y+.415f,-5.43f),.073f,.03f,KitGold);
                }
            }
        }

        static void KitTable(Transform g,Vector3 at,float w,float d,float h,Material m)
        {
            var t=Group(g,"Çalışma masası",at);
            Slab(t,P(0,h-.04f,0),P(w,.08f,d),m,1,true);
            foreach(int s in KitSides)
            foreach(int k in KitSides)
                Box(t,P(s*(w/2-.1f),(h-.08f)/2,k*(d/2-.1f)),P(.1f,h-.08f,.1f),KitZinc);
            Blocker(t,P(0,h/2,0),P(w,h,d));
        }

        static void KitSink(Transform g,Vector3 at,float yaw)
        {
            var t=Group(g,"Evye",at,yaw);
            Slab(t,P(0,.34f,0),P(.72f,.68f,.54f),Steel,1,true);
            Box(t,P(0,.69f,0),P(.64f,.02f,.42f),0x52676b);
            foreach(int s in KitSides)
            {
                Box(t,P(s*.34f,.76f,0),P(.04f,.16f,.54f),KitZinc);
                Box(t,P(0,.76f,s*.24f),P(.64f,.16f,.06f),KitZinc);
            }
            Put(t,"Musluk",Tube(new[]{P(0,.84f,.24f),P(0,1.12f,.24f),P(0,1.12f,0),P(0,1.05f,0)},.022f),Steel);
            Disc(t,P(0,.705f,0),.078f,.01f,KitInk);
        }

        static void KitKitchen(Transform g)
        {
            Slab(g,P(-3.8f,.45f,-11.59f),P(6.4f,.66f,.76f),Brick,1.4f,true);
            Slab(g,P(-3.8f,.81f,-11.59f),P(6.4f,.06f,.76f),Steel,1,true);
            for(int i=0;i<4;i++)
            {
                float x=-6.2f+1.6f*i;
                Disc(g,P(x,.85f,-11.59f),.72f,.02f,KitInk);
                if(i<3) KitPot(g,P(x,.86f,-11.59f),i==0?.7f:.5f);
                Box(g,P(x,.46f,-11.18f),P(.72f,.39f,.06f),KitInk);
                for(int j=-2;j<=2;j++) Box(g,P(x+j*.11f,.46f,-11.14f),P(.044f,.26f,.02f),KitZinc);
            }
            Slab(g,P(-3.8f,2.39f,-11.42f),P(6.4f,.22f,1.1f),KitCopper);
            var hood=Group(g,"Davlumbaz",P(-.6f,2.5f,-11.97f));
            Put(hood,"Bakır etek",Prism(new[]{new Vector2(0,0),new Vector2(.48f,0),
                new Vector2(.48f,.65f),new Vector2(0,1.1f)},6.4f),KitCopper).localEulerAngles=P(0,0,90);
            Disc(g,P(-4,3.25f,-11.6f),.43f,.54f,KitZinc);

            KitTable(g,P(-3.6f,.12f,-8.4f),3,1.1f,.78f,Marble);
            Box(g,P(-4.36f,.925f,-8.4f),P(1.16f,.05f,.84f),KitZinc);
            Box(g,P(-4.36f,.96f,-8.4f),P(1.1f,.02f,.78f),0xfff9ee);
            for(int i=0;i<6;i++)
            for(int j=0;j<4;j++)
                Box(g,P(-4.76f+i*.16f,1.03f,-8.64f+j*.16f),P(.14f,.12f,.14f),i<3?0xf1a6ac:0xc2cf86);
            Box(g,P(-3.29f,.91f,-8.17f),P(.52f,.02f,.12f),KitZinc);
            Box(g,P(-2.89f,.925f,-8.17f),P(.28f,.05f,.07f),KitOak);
            Disc(g,P(-2.99f,.964f,-8.59f),.128f,.72f,KitOak).localEulerAngles=P(0,0,90);
            foreach(int s in KitSides)
                Line(g,P(-2.99f+s*.36f,.964f,-8.59f),P(-2.99f+s*.53f,.964f,-8.59f),.045f,KitOak);

            float[] levels={.23f,.96f,1.51f,2.06f,2.61f,3.16f};
            KitShelf(g,-9.1f,-8.8f,.12f,3.52f,4.4f,.5f,levels);
            for(int i=0;i<8;i++) KitSack(g,P(-9.1f,.23f,-10.62f+i*.52f));
            for(int j=1;j<levels.Length;j++)
            for(int i=0;i<13;i++)
                KitJar(Group(g,"Erzak",P(-9.1f,levels[j],-10.68f+i*.31f),-90),Vector3.zero,i+j,j%2==0);
            KitShelf(g,2.7f,-8.7f,.12f,2.22f,4.6f,.5f,new[]{.35f,.9f,1.45f,2f});
            KitSink(g,P(.89f,.12f,-11.68f),180);
            KitTable(g,P(-7.94f,.12f,-11.61f),1.15f,.68f,.73f,Planks);
            foreach(int s in KitSides)
                Box(g,P(-7.94f+s*.38f,1.05f,-11.6f),P(.06f,.4f,.22f),KitInk);
            var drum=Disc(g,P(-7.94f,1.19f,-11.6f),.51f,.7f,KitGold);
            drum.localEulerAngles=P(0,0,90);
            drum.GetComponent<Renderer>().sharedMaterial=Brass;
            Line(g,P(-7.53f,1.19f,-11.6f),P(-7.39f,1.19f,-11.6f),.035f,KitInk);
            Line(g,P(-7.39f,1.19f,-11.6f),P(-7.39f,1.37f,-11.6f),.035f,KitInk);
            Line(g,P(-7.39f,1.37f,-11.6f),P(-7.23f,1.37f,-11.6f),.045f,KitOak);
        }

        static void KitBike(Transform g)
        {
            var t=Group(g,"Yük bisikleti",P(4.22f,.12f,-4),180);
            void Wheel(float x,float z)
            {
                var c=P(x,.31f,z);
                var path=new Vector3[24];
                for(int j=0;j<24;j++)
                {
                    float a=j*Mathf.PI/12;
                    path[j]=c+P(0,.28f*Mathf.Sin(a),.28f*Mathf.Cos(a));
                    if(j%3==0) Line(t,c,path[j],.012f,KitZinc);
                }
                Put(t,"Lastik",Tube(path,.03f,8,true),Paint(KitInk));
            }
            Wheel(0,.82f);
            foreach(int s in KitSides)
            {
                Wheel(s*.51f,-.64f);
                Line(t,P(0,.31f,.82f),P(s*.12f,.48f,.26f),.04f,KitLeaf);
                Line(t,P(s*.12f,.48f,.26f),P(0,.42f,-.20f),.04f,KitLeaf);
            }
            Line(t,P(-.51f,.31f,-.64f),P(.51f,.31f,-.64f),.055f,KitInk);
            Box(t,P(0,.38f,-.64f),P(.75f,.085f,.82f),KitLeaf);
            KitCrate(t,P(0,.4225f,-.64f),.86f,.45f,.83f);
            Line(t,P(-.12f,.48f,.26f),P(.12f,.48f,.26f),.045f,KitLeaf);
            Line(t,P(0,.48f,.26f),P(0,.83f,.39f),.05f,KitInk);
            Ball(t,P(0,.87f,.39f),P(.29f,.09f,.26f),KitOak);
            Line(t,P(0,.42f,-.20f),P(0,1.03f,-.12f),.04f,KitZinc);
            Line(t,P(-.36f,1.03f,-.12f),P(.36f,1.03f,-.12f),.045f,KitInk);
            Blocker(t,P(0,.5f,0),P(1.1f,1,2.24f));
        }

        static void KitYard(Transform g,System.Random r)
        {
            Floor(g,3.2f,9.8f,-13,0,.12f,.12f,Pavers,2,"Avlu");
            foreach(float x in new[]{3.3f,9.7f})
                Slab(g,P(x,1.32f,-6),P(.2f,2.4f,12),Brick,2,true);
            Slab(g,P(6.5f,1.32f,-12.1f),P(6.6f,2.4f,.2f),Brick,2,true);
            foreach(float x in new[]{4.2f,8.8f})
            {
                Slab(g,P(x,.42f,-.12f),P(1.6f,.6f,.24f),Brick,1,true);
                for(int i=0;i<10;i++)
                    Disc(g,P(x-.72f+i*.16f,1.13f,-.12f),.034f,.82f,KitInk);
                Box(g,P(x,1.56f,-.12f),P(1.6f,.04f,.06f),KitInk);
                Blocker(g,P(x,1.14f,-.12f),P(1.6f,.84f,.1f));
            }
            KitBike(g);
            for(int i=0;i<3;i++)
            {
                KitCrate(g,P(4.11f,.12f,-11.34f+i*.97f),1,.8f,.9f);
                KitSack(g,P(4.11f,.92f,-11.34f+i*.97f));
            }
            var t=Group(g,"Asma",P(7.78f,.12f,-9.62f));
            foreach(int s in KitSides)
            {
                foreach(int k in KitSides)
                    Slab(t,P(s*1.54f,1.2f,k*1.67f),P(.13f,2.4f,.13f),Planks,1,true);
                Box(t,P(0,2.47f,s*1.67f),P(3.4f,.14f,.14f),KitOak);
                Thonet(t,P(0,0,s*.82f),s>0?180:0);
                Blocker(t,P(0,.45f,s*.82f),P(.48f,.9f,.5f));
            }
            KitTable(t,Vector3.zero,.85f,.74f,.75f,Planks);
            for(int i=-4;i<=4;i++)
            {
                float x=i*.39f;
                Box(t,P(x,2.59f,0),P(.1f,.1f,3.68f),KitOak);
                for(int j=-4;j<=4;j++)
                {
                    Ball(t,P(x,2.74f,j*.39f),P(.46f,.2f,.47f),r.Next(2)==0?0x688e39:0x49752e);
                    if(r.Next(5)==0) Ball(t,P(x+.13f,2.51f,j*.39f),P(.16f,.31f,.16f),0x743c62);
                }
            }
        }

        static void Sweet(Transform g,Transform night,Transform lit,System.Random r)
        {
            Floor(g,-9.8f,3.2f,-13,-12.2f,.12f,.12f,Pavers,2,"Arka");
            Floor(g,-9.8f,-9.6f,-12.2f,0,.12f,.12f,Pavers,2,"Kenar");
            Floor(g,-9.6f,3.2f,-1.2f,0,.12f,.12f,Pavers,2,"Giriş");
            Floor(g,-9.6f,3.2f,-5.7f,-1.2f,.12f,.12f,KitTile(0x252525,0xfffcf2),1.6f,"Dama");
            Floor(g,-9.6f,3.2f,-12.2f,-5.7f,.12f,.12f,KitTile(0xb54c37,0xaa4635),1.2f,"Karo");
            var cream=Plaster(0xf4dfb8);
            var white=KitTile(0xffffff,0xf9faf4);
            Slab(g,P(-3.2f,1.82f,-12.1f),P(12.8f,3.4f,.2f),cream,2,true);
            Slab(g,P(-3.2f,.92f,-11.99f),P(12.4f,1.6f,.02f),white,.92f);
            foreach(int s in KitSides)
            {
                float x=-3.2f+s*6.3f;
                Slab(g,P(x,1.82f,-6.7f),P(.2f,3.4f,10.6f),cream,2,true);
                Slab(g,P(x-s*.11f,.92f,-8.89f),P(.02f,1.6f,6.18f),white,.92f);
                Slab(g,P(x-s*.11f,.92f,-3.5f),P(.02f,1.6f,4.2f),Cini,1);
                float u=-3.2f+s*3.5f;
                Slab(g,P(u,1.82f,-5.7f),P(5.4f,3.4f,.2f),cream,2,true);
                Slab(g,P(u,.92f,-5.81f),P(5.36f,1.6f,.02f),white,.92f);
                Box(g,P(-3.2f+s*.85f,1.2f,-5.57f),P(.1f,2.16f,.06f),KitLeaf);
            }
            var edge=new Vector2[19];
            for(int i=0;i<=16;i++)
            {
                float a=i*Mathf.PI/16;
                edge[i]=new(-.8f*Mathf.Cos(a),2.28f+.24f*Mathf.Sin(a));
            }
            edge[17]=new(.8f,3.52f);
            edge[18]=new(-.8f,3.52f);
            Put(g,"Basık kemer",Prism(edge,.2f),cream,P(-3.2f,0,-5.6f)).localEulerAngles=P(-90,0,0);
            Blocker(g,P(-3.2f,3.02f,-5.7f),P(1.6f,1,.2f));
            KitFront(g);
            KitSales(g);
            KitKitchen(g);
            KitYard(g,r);
            foreach(var pos in new[]{P(-3.2f,3.52f,-3.6f),P(-5,3.52f,-10.25f),P(-3.6f,3.52f,-8.4f)})
            {
                Pendant(g,pos,.74f);
                Lamp(lit,pos-P(0,.9f,0),4,Rgb(0xffe5ba),7);
            }
            Lamp(night,P(-3.2f,3.42f,-.38f),3,Rgb(0xffdc94),7);
            Pendant(g,P(7.78f,2.66f,-9.62f),.4f);
            Lamp(night,P(7.78f,2.1f,-9.62f),3,Rgb(0xffddab),7);
            CityStation.Backdrop(g,9.8f,13,r);
        }

        static void KitClock(Transform g,Vector3 at,float d)
        {
            var t=Group(g,"Kadran",at);
            Disc(t,Vector3.zero,d,.04f,KitInk).localEulerAngles=P(90,0,0);
            Disc(t,P(0,0,-.025f),d*.9f,.01f,KitMilk).localEulerAngles=P(90,0,0);
            Line(t,P(0,0,-.035f),P(.25f*d,.25f*d,-.035f),.01f,KitInk);
            Line(t,P(0,0,-.046f),P(-.22f*d,.05f*d,-.046f),.012f,KitRed);
        }

        static void KitBoiler(Transform g,float z,int i)
        {
            var t=Group(g,"Kaynatma kazanı",P(-30.6f,.032f,z),-90);
            Disc(t,P(0,.15f,0),1.08f,.3f,KitInk);
            var body=Disc(t,P(0,1.05f,0),1.3f,1.5f,KitOak);
            body.GetComponent<Renderer>().sharedMaterial=KitCopper;
            Blocker(t,P(0,.96f,0),P(1.3f,1.92f,1.3f));
            foreach(float y in new[]{.34f,1.76f})
                Disc(t,P(0,y,0),1.33f,.055f,KitGold);
            Put(t,"Kapak",Lathe(new(650,0),new(610,85),new(290,190),new(0,190)),KitCopper,P(0,1.8f,0));
            Disc(t,P(0,2.05f,0),.2f,.12f,KitZinc);
            Disc(t,P(0,2.31f,0),.39f,.4f,KitBlue);
            for(int j=0;j<4;j++) Disc(t,P(0,2.15f+j*.09f,0),.43f,.032f,KitInk);
            KitClock(t,P(0,1.44f,-.67f),.32f);
            Box(t,P(0,.96f,-.665f),P(.32f,.18f,.03f),KitInk);
            Sign(t,"0"+(i+1),P(0,.96f,-.69f),.15f,Rgb(KitMilk));
            // Borular makasların arkasındaki ortak hatta bağlanır.
            Put(t,"Buhar",Tube(new[]{P(.38f,1.94f,0),P(.38f,2.66f,0),P(.38f,2.91f,.25f),
                P(.38f,2.91f,.8f),P(.38f,6.02f,.8f)},.068f),Steel);
            Line(t,P(.38f,2.36f,0),P(.38f,2.36f,-.21f),.045f,KitZinc);
            Disc(t,P(.38f,2.36f,-.23f),.25f,.04f,KitFlavours[i]).localEulerAngles=P(90,0,0);
            for(int j=0;j<2;j++)
            {
                float h=.32f-j*.16f,u=-.78f-j*.27f;
                foreach(float x in new[]{-.72f,.72f})
                    Box(t,P(x,(h-.075f)/2,u),P(.08f,h-.075f,.24f),KitInk);
                Box(t,P(0,h-.0575f,u),P(1.52f,.035f,.18f),KitInk);
                for(int k=-8;k<=8;k++)
                    Box(t,P(k*.09f,h-.02f,u),P(.062f,.04f,.25f),KitZinc);
                Blocker(t,P(0,h/2,u),P(1.52f,h,.25f));
            }
        }

        static void KitLine(Transform g)
        {
            KitTable(g,P(-27.1f,.032f,12),1.6f,6,.868f,Steel);
            KitStove(g,P(-27.1f,.9f,10),2);
            for(int i=0;i<3;i++)
            {
                float z=11.07f+i*.91f;
                Slab(g,P(-27.1f,.924f,z),P(1.29f,.048f,.78f),Steel);
                for(int j=0;j<15;j++)
                {
                    var at=P(-27.58f+j%5*.24f,.973f,z+(j/5-1)*.235f);
                    Disc(g,at,.2f,.05f,KitInk);
                    Disc(g,at+P(0,.03f,0),.16f,.01f,i==0?KitZinc:KitFlavours[(i+j)%5]);
                }
            }
            Box(g,P(-27.1f,1,14.28f),P(.69f,.2f,.56f),KitLeaf);
            Disc(g,P(-27.1f,1.14f,14.28f),.46f,.08f,KitZinc);
            KitClock(Group(g,"Terazi",P(-26.755f,1,14.28f),-90),P(0,0,-.02f),.2f);

            var t=Group(g,"Paket bandı",P(-20,0,12));
            foreach(int s in KitSides)
            {
                Slab(t,P(s*.55f,.76f,0),P(.1f,.18f,7),Steel,1,true);
                for(int i=-3;i<=3;i++)
                    Box(t,P(s*.55f,.351f,i),P(.1f,.638f,.12f),KitBlue);
            }
            Blocker(t,P(0,.44f,0),P(1.2f,.82f,7));
            for(int i=0;i<50;i++)
                Disc(t,P(0,.79f,-3.43f+i*.14f),.12f,1,i%2==0?KitZinc:0x728891).localEulerAngles=P(0,0,90);
            for(int i=0;i<10;i++) KitPack(t,P(i%2==0?-.16f:.16f,.85f,-3.22f+i*.56f),i);
            Slab(t,P(0,1.03f,2.89f),P(1.17f,.36f,1.2f),Steel,1,true);
            KitGlass(t,P(0,1.52f,2.89f),P(1.12f,.62f,1.14f));
            KitPack(t,P(0,1.21f,2.89f),2);
            Box(t,P(0,1.88f,2.89f),P(1.17f,.1f,1.2f),KitBlue);
            Disc(t,P(0,1.67f,2.89f),.09f,.32f,KitZinc);
            Box(t,P(0,1.47f,2.89f),P(.78f,.08f,.17f),KitInk);
            for(int i=0;i<3;i++)
                Ball(t,P(-.29f+i*.29f,1.03f,2.29f),Vector3.one*.091f,i==2?0x6dff77:KitRed,i==2);
        }

        static void KitMaster(Transform g)
        {
            KitTable(g,P(-23.2f,.026f,16.77f),1.6f,.66f,1.024f,Planks);
            KitSink(g,P(-22,.026f,16.82f),0);
            Box(g,P(-23.2f,2.2f,17.35f),P(1.48f,.18f,.04f),KitOak);
            Box(g,P(-23.2f,1.86f,17.29f),P(1.6f,1.08f,.08f),KitOak);
            for(int i=0;i<6;i++)
            {
                float x=-23.68f+i%3*.48f,y=1.62f+i/3*.47f;
                Box(g,P(x,y,17.244f),P(.38f,.37f,.012f),KitMilk);
                Ball(g,P(x,y+.15f,17.232f),Vector3.one*.035f,KitRed);
                for(int j=0;j<4;j++)
                    Box(g,P(x,y+.064f-j*.052f,17.234f),P(.26f,.012f,.008f),KitInk);
            }
            Box(g,P(-23.64f,1.17f,16.75f),P(.53f,.24f,.35f),KitBlue);
            Sign(g,"BONE",P(-23.64f,1.17f,16.565f),.115f,Color.white);
            Ball(g,P(-23.64f,1.29f,16.75f),P(.24f,.09f,.14f),0xffffff);
            KitClock(g,P(-22,2.68f,17.35f),.49f);
            foreach(float x in new[]{-22.19f,-21.8f})
            {
                Line(g,P(x,2.28f,17.37f),P(x,2.28f,17.2f),.03f,KitOak);
                foreach(int s in KitSides)
                    Line(g,P(x,2.28f,17.2f),P(x+s*.086f,2.09f,17.2f),.025f,0xffffff);
                Box(g,P(x,1.95f,17.2f),P(.2f,.28f,.03f),0xffffff);
                Box(g,P(x,1.56f,17.2f),P(.34f,.5f,.03f),0xffffff);
                Box(g,P(x,1.6f,17.18f),P(.18f,.14f,.01f),0xcedee3);
            }
        }

        static void KitFreight(Transform g)
        {
            foreach(float x in new[]{-30.43f,-29.36f,-27.08f,-20,-16.56f})
            {
                KitCrate(g,P(x,.026f,7.09f),.98f,.72f,.92f);
                foreach(int s in KitSides) KitSack(g,P(x+s*.235f,.746f,7.09f));
            }
            var t=Group(g,"Transpalet",P(-18.31f,.026f,7.07f),90);
            foreach(int s in KitSides)
            {
                Box(t,P(s*.23f,.13f,0),P(.17f,.1f,1.67f),KitGold);
                foreach(float z in new[]{-.66f,.66f})
                    Disc(t,P(s*.23f,.04f,z),.08f,.15f,KitInk).localEulerAngles=P(0,0,90);
                Line(t,P(0,.87f,.93f),P(s*.21f,1.12f,1.01f),.037f,KitInk);
            }
            Box(t,P(0,1.12f,1.01f),P(.45f,.04f,.04f),KitInk);
            Box(t,P(0,.29f,.66f),P(.69f,.22f,.34f),KitGold);
            Line(t,P(0,.4f,.66f),P(0,.87f,.93f),.052f,KitInk);
            Blocker(t,P(0,.28f,.09f),P(.7f,.56f,1.88f));
            Box(g,P(-26,1.05f,6.32f),P(.34f,.7f,.1f),KitInk);
            Disc(g,P(-26,1,6.49f),.24f,.62f,KitRed);
            Box(g,P(-26,1.37f,6.49f),P(.21f,.12f,.08f),KitInk);
            Box(g,P(-26,1,6.614f),P(.13f,.18f,.008f),KitMilk);
        }

        static void Works(Transform g,Transform lit,System.Random r)
        {
            // Depo kaplamasının iç yüzü dış sınırdan 23 cm içeride.
            Slab(g,P(-23.5f,.023f,11.8f),P(16.46f,.006f,11.06f),Paint(0xc7cdcc),2,true);
            foreach(int s in KitSides)
            {
                Box(g,P(-23.5f+s*1.56f,.029f,11.8f),P(.12f,.006f,10.96f),0xffc326);
                Box(g,P(-23.5f+s*8.25f,1.013f,11.8f),P(.04f,1.974f,11.06f),0x85b796);
                Box(g,P(-23.5f+s*5.135f,1.013f,6.25f),P(6.27f,1.974f,.04f),0x85b796);
            }
            Box(g,P(-23.5f,1.013f,17.35f),P(16.54f,1.974f,.04f),0x85b796);
            Box(g,P(-23.5f,3.72f,17.294f),P(10.8f,1.22f,.152f),KitMilk);
            Sign(g,"TEMİZ İŞ, TATLI İŞ",P(-23.5f,3.72f,17.2f),.79f,Rgb(KitLeaf));
            foreach(float z in new[]{7.4f,11.6f,15.2f})
            {
                const float step=16.54f/16;
                foreach(float y in new[]{5.34f,6.33f}) Box(g,P(-23.5f,y,z),P(16.54f,.14f,.16f),KitInk);
                for(int i=0;i<16;i++)
                    Line(g,P(-31.77f+i*step,i%2==0?5.41f:6.26f,z),
                        P(-31.77f+(i+1)*step,i%2==0?6.26f:5.41f,z),.075f,KitZinc);
            }
            foreach(var pos in new[]{P(-23.5f,5.27f,7.4f),P(-23.5f,5.27f,15.2f),
                P(-28.75f,5.27f,11.6f),P(-17.6f,5.27f,11.6f)})
            {
                Pendant(g,pos,1.1f);
                Lamp(lit,pos-P(0,1.27f,0),6,Rgb(0xffedcf),10);
            }
            Box(g,P(-30.42f,.029f,12.15f),P(2.04f,.006f,8.6f),0xb55448);
            Box(g,P(-27.1f,.029f,12),P(1.76f,.006f,6.3f),0xb55448);
            Box(g,P(-20,.029f,12),P(1.38f,.006f,7.2f),0xb55448);
            for(int i=0;i<4;i++) KitBoiler(g,8.84f+i*2.2f,i);
            Put(g,"Buhar hattı",Tube(new[]{P(-31.4f,6.052f,6.23f),P(-31.4f,6.052f,17.37f)},.093f),Steel);
            KitLine(g);
            KitShelf(g,-15.7f,12.3f,.026f,3.16f,8.6f,.7f,new[]{.30f,1.15f,2f,2.85f},true);
            KitMaster(g);
            KitFreight(g);
        }
    }
}
