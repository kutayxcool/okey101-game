using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Taksi durağının durağan görünümü.
    internal sealed partial class CityTaxi
    {
        const int Sun = 0xf2b81c, Ink = 0x20282b, Milk = 0xfff1cc, Tin = 0xbac6c6;
        const int Walnut = 0x80472d, Honey = 0xcb8949, Jade = 0x227268, Clay = 0xb64931;

        static void Site(Transform g, Transform night, System.Random r)
        {
            Slab(g, P(0,.06f,-6.5f), P(18,.12f,13), Asphalt, 3, true, "Eski asfalt");
            CityStation.Apron(g, -8.4f, 1.8f);
            foreach (int s in new[] {-1,1})
            {
                Slab(g, P(s*8.9f,1.12f,-6.25f), P(.2f,2,12.5f), Plaster(0xd8c6a5), 2, true);
                Box(g, P(s*8.9f,2.16f,-6.25f), P(.2f,.08f,12.5f), Ink);
                Slab(g, P(s*8.6f,.125f,-1.95f), P(.4f,.01f,2.5f), Pavers, 1);
            }
            Slab(g, P(5.3f,.125f,-.35f), P(7,.01f,.7f), Pavers, 1);
            Slab(g, P(0,1.32f,-12.6f), P(18,2.4f,.2f), Plaster(0xeadabe), 2, true);
            Box(g, P(0,2.57f,-12.6f), P(18,.1f,.28f), Ink);
            Checks(g, 0,2.32f,-12.5f, 88,.2f);
            Sign(g,"HAYIRLI İŞLER",P(0,1.8f,-12.49f),.48f,Rgb(Jade),180);
            foreach (var (x,z,w) in new[] {(-6.5f,-2f,.64f),(-3.7f,-5f,.8f),(-2f,-10.5f,.45f)})
            {
                Ball(g,P(x,.123f,z),P(w,.006f,w*.68f),0x343536);
                for (int i=0;i<3;i++)
                    Disc(g,P(x+w*(.6f+i*.22f),.123f,z+(float)r.NextDouble()*.25f),w*.12f,.006f,0x383735);
            }
            Shelter(g,night);
            Office(g,night);
            Terrace(g,night);
            Wash(g);
            Roadside(g,night);
            CityStation.Backdrop(g, Half, Deep, r);
        }

        // Dama bandı, ön yüzü +Z.
        static void Checks(Transform g,float x,float y,float z,int n,float d)
        {
            Box(g,P(x,y,z+.01f),P(n*d,2*d,.02f),Sun);
            for (int i=0;i<n;i++)
                Box(g,P(x+(i+.5f-n*.5f)*d,y+(i%2-.5f)*d,z+.025f),P(d,d,.01f),Ink);
        }

        static void LightBox(Transform g,Vector3 at,float w,float h,float d,float size,string label)
        {
            Box(g,at,P(w,h,d),0xffcc35,true);
            foreach (int s in new[] {-1,1})
                Sign(g,label,at+P(0,0,s*(d/2+.008f)),size,Rgb(Ink),s>0 ? 180 : 0);
        }

        // Araç kökeni tekerlerin bastığı düzlemde, burun +Z.
        static void Badge(Transform car, float roof, float half)
        {
            Box(car,P(0,roof+.02f,-.2f),P(.62f,.04f,.24f),Ink);
            LightBox(car,P(0,roof+.13f,-.2f),.58f,.18f,.2f,.128f,"TAKSİ");
            foreach (int s in new[] {-1,1})
            {
                var side = Group(car,"Kapı daması",P(s*(half+.012f),.62f,0),90*s);
                Box(side,P(0,0,-.016f),P(2,.16f,.032f),Ink);
                Checks(side,0,0,0,25,.08f);
            }
        }

        static void Shelter(Transform g,Transform night)
        {
            foreach (float x in new[] {-6.9f,-3.6f,-.3f})
            {
                foreach (int s in new[] {-1,1})
                {
                    Box(g,P(x+s*1.46f,.124f,-6.2f),P(.08f,.008f,5.4f),Milk);
                    Box(g,P(x,.124f,-6.2f+s*2.66f),P(2.84f,.008f,.08f),Milk);
                }
                Sign(g,"TAKSİ",P(x,.13f,-4.23f),.55f,Rgb(Sun)).transform.localEulerAngles=P(90,180,0);
                if (x> -1) continue;
                // Automobile gövde engelini de kurar. Süsleri araç eksenine geri çevir.
                var car = Automobile(g,P(x,.12f,-6.2f),-90,0xd9a21e,CarStyle.Sedan);
                Badge(Group(car,"Taksi",Vector3.zero,90),1.48f,.92f);
            }
            foreach (float x in new[] {-8.7f,-5.25f,-1.95f,1.5f})
                foreach (float z in new[] {-9.4f,-3.8f})
                {
                    if (z>-4 && x>-8 && x<1) continue;
                    Box(g,P(x,.32f,z),P(.2f,.4f,.26f),Ink);
                    Box(g,P(x,1.76f,z),P(.15f,2.48f,.15f),Sun);
                    Blocker(g,P(x,1.56f,z),P(.2f,2.88f,.26f));
                }
            Slab(g,P(-3.6f,3.12f,-6.6f),P(10.4f,.24f,6),Steel,2,true);
            Box(g,P(-3.6f,3.52f,-3.7f),P(10.4f,.56f,.2f),Ink);
            Checks(g,-7.4f,3.4f,-3.6f,14,.2f);
            Checks(g,.2f,3.4f,-3.6f,14,.2f);
            Box(g,P(-3.6f,3.4f,-3.54f),P(4.8f,.8f,.12f),0xffcc35,true);
            Sign(g,"FENER TAKSİ",P(-3.6f,3.4f,-3.47f),.62f,Rgb(Ink),180);
            foreach (float x in new[] {-6.2f,-1f})
            {
                Box(g,P(x,2.96f,-6.4f),P(1.6f,.08f,.24f),Milk,true);
                Lamp(night,P(x,2.8f,-6.4f),3.2f,Rgb(0xffe1af),6);
            }
        }

        // Pencere ve altındaki nervürlü sac.
        static void Window(Transform p,Vector3 at,float yaw,float w)
        {
            var g=Group(p,"Vitrin",at,yaw);
            Box(g,P(0,.7f,0),P(w,1.16f,.12f),Sun);
            for (float x=.16f;x<w-.1f;x+=.22f)
                Box(g,P(x-w/2,.7f,.07f),P(.026f,1.12f,.02f),0xd29219);
            Box(g,P(0,1.32f,0),P(w,.08f,.16f),Ink);
            Box(g,P(0,2.83f,0),P(w,.14f,.12f),Ink);
            int n=Mathf.CeilToInt(w/1.5f);
            float step=(w-.06f)/n;
            for (int i=0;i<=n;i++)
            {
                float x=.03f-w/2+i*step;
                Box(g,P(x,2.06f,0),P(.06f,1.4f,.1f),Ink);
                if (i<n) Block(g,P(x+step/2,2.06f,0),P(step-.06f,1.4f,.024f),Bootstrap.Current.glass,0x466675);
            }
        }

        static void Office(Transform g,Transform night)
        {
            Blocker(g,P(5.7f,1.51f,-6.6f),P(5,2.78f,4));
            Box(g,P(5.7f,.15f,-6.6f),P(4.76f,.06f,3.76f),Honey);
            Box(g,P(5.7f,1.51f,-8.54f),P(5,2.78f,.12f),Milk);
            Window(g,P(3.26f,0,-6.6f),-90,3.76f);
            Window(g,P(8.14f,0,-6.6f),90,3.76f);
            Window(g,P(4.75f,0,-4.66f),0,3.1f);
            Window(g,P(7.85f,0,-4.66f),0,.7f);
            Box(g,P(6.9f,1.31f,-4.66f),P(1.2f,2.38f,.12f),Jade);
            Box(g,P(6.9f,2.7f,-4.66f),P(1.2f,.4f,.12f),Ink);
            Box(g,P(6.9f,1.8f,-4.59f),P(.9f,1,.02f),Ink);
            Box(g,P(6.9f,1.8f,-4.575f),P(.8f,.9f,.01f),0x53737a);
            Box(g,P(6.48f,1.15f,-4.54f),P(.06f,.28f,.12f),Tin);
            Box(g,P(4.75f,.85f,-4.49f),P(2.1f,.48f,.18f),Jade);
            Sign(g,"7/24 AÇIK",P(4.75f,.85f,-4.39f),.34f,Rgb(Milk),180);
            Slab(g,P(5.7f,3,-6.6f),P(5.38f,.2f,4.38f),Steel,2,true);
            Box(g,P(5.7f,3.15f,-6.6f),P(5.42f,.1f,4.42f),Ink);
            Box(g,P(5,3.27f,-5.1f),P(2.6f,.14f,.55f),Ink);
            LightBox(g,P(5,3.73f,-5.1f),2.45f,.78f,.44f,.61f,"TAKSİ");
            Disc(g,P(7.6f,3.3f,-7.9f),.32f,.2f,Ink);
            Disc(g,P(7.6f,4.5f,-7.9f),.04f,2.2f,Tin);
            for (int i=0;i<3;i++)
                Box(g,P(7.6f,5.44f-i*.26f,-7.86f),P(.6f+i*.25f,.024f,.04f),Ink);
            Disc(g,P(5,2.84f,-6.5f),.55f,.12f,Milk,true);
            Lamp(night,P(5,2.62f,-6.5f),3,Rgb(0xffcb8a),5);
            Dispatch(g);
        }
        static void Bench(Transform g,float x,float y,float z,float w,float h,float d,int c)
        {
            Box(g,P(x,y+h-.04f,z),P(w,.08f,d),c);
            foreach (int i in new[] {-1,1})
                foreach (int j in new[] {-1,1})
                    Box(g,P(x+i*(w/2-.06f),y+(h-.08f)/2,z+j*(d/2-.06f)),P(.065f,h-.08f,.065f),c);
            Blocker(g,P(x,y+h/2,z),P(w,h,d));
        }

        static void Dispatch(Transform g)
        {
            Bench(g,4.85f,.18f,-6,2.3f,.94f,.8f,Walnut);
            Box(g,P(4.4f,1.27f,-6),P(.66f,.3f,.36f),Ink);
            Box(g,P(4.3f,1.28f,-5.81f),P(.34f,.11f,.02f),0x74d8a6,true);
            Disc(g,P(4.15f,1.68f,-6.1f),.025f,.52f,Tin);
            for (int i=0;i<2;i++)
                Disc(g,P(4.56f+i*.1f,1.27f,-5.79f),.07f,.06f,Tin).localEulerAngles=P(90,0,0);
            Disc(g,P(5.55f,1.26f,-6),.34f,.28f,Clay);
            Disc(g,P(5.55f,1.42f,-6),.32f,.04f,Tin);
            Ball(g,P(5.55f,1.48f,-6),P(.1f,.08f,.1f),Ink);
            Line(g,P(5.38f,1.27f,-6),P(5.21f,1.43f,-6),.065f,Tin);
            Put(g,"Kulp",Tube(new[]{P(5.72f,1.2f,-6),P(5.84f,1.22f,-6),P(5.84f,1.36f,-6),P(5.72f,1.36f,-6)},.02f),Dark);
            Bench(g,4.7f,.18f,-7,.52f,.48f,.52f,Milk);
            for (int i=-2;i<=2;i++)
                Box(g,P(4.7f+i*.1f,.94f,-7.22f),P(.065f,.56f,.06f),Milk);
            Box(g,P(4.7f,1.28f,-7.22f),P(.52f,.12f,.06f),Milk);
            Box(g,P(5.2f,1.98f,-8.42f),P(1.8f,.92f,.12f),Walnut);
            for (int i=0;i<10;i++)
            {
                float x=4.56f+i%5*.32f, y=2.31f-i/5*.4f;
                Box(g,P(x,y,-8.32f),P(.025f,.025f,.08f),Tin);
                Disc(g,P(x,y-.06f,-8.3f),.095f,.018f,Sun).localEulerAngles=P(90,0,0);
                Box(g,P(x,y-.18f,-8.3f),P(.032f,.15f,.018f),Tin);
                Box(g,P(x+.036f,y-.23f,-8.3f),P(.04f,.04f,.018f),Tin);
            }
        }

        static void Terrace(Transform g,Transform night)
        {
            var t=Group(g,"Çay molası",P(4.95f,.12f,-2.75f),-8);
            Bench(t,0,0,0,.96f,.75f,.96f,Honey);
            foreach (int s in new[] {-1,1})
                Bench(t,s*.8f,0,0,.4f,.44f,.4f,Walnut);
            Box(t,P(0,.79f,0),P(.62f,.08f,.32f),Walnut);
            for (int i=-1;i<=1;i+=2)
                Box(t,P(i*.23f,.836f,0),P(.025f,.012f,.32f),Sun);
            for (int i=0;i<5;i++)
                Box(t,P((i-2)*.052f,.837f,0),P(.024f,.014f,.024f),Milk).localEulerAngles=P(0,45,0);
            var tea=Lathe(new(0,0),new(34,0),new(42,28),new(27,72),new(39,112),new(0,112));
            foreach (int s in new[] {-1,1})
            {
                var cup=Group(t,"İnce belli",P(s*.32f,.75f,s*.28f));
                Disc(cup,P(0,.009f,0),.16f,.018f,Milk);
                Put(cup,"Çay",tea,Finish(0x9c3013,.93f),P(0,.018f,0));
                Disc(cup,P(0,.135f,0),.082f,.01f,Tin);
                Disc(cup,P(0,.143f,0),.069f,.006f,0x792407);
            }
            Disc(t,P(0,.8f,-.31f),.15f,.1f,Milk);
            Disc(t,P(0,.86f,-.31f),.16f,.02f,Jade);
            Ball(t,P(0,.89f,-.31f),P(.04f,.04f,.04f),Sun);

            var radio=Group(g,"Eski radyo",P(7.65f,.12f,-2.45f),-25);
            Bench(radio,0,0,0,.72f,.66f,.42f,Walnut);
            Box(radio,P(0,.87f,0),P(.68f,.42f,.34f),Honey);
            Blocker(radio,P(0,.87f,0),P(.68f,.42f,.34f));
            Box(radio,P(0,.87f,.18f),P(.62f,.34f,.02f),Ink);
            for (int i=0;i<8;i++)
                Box(radio,P(-.27f+i*.04f,.87f,.2f),P(.018f,.3f,.02f),Honey);
            Box(radio,P(.16f,.95f,.2f),P(.23f,.09f,.02f),Milk,true);
            for (int i=0;i<2;i++)
                Disc(radio,P(.1f+i*.12f,.79f,.22f),.08f,.06f,Sun).localEulerAngles=P(90,0,0);
            Line(radio,P(.24f,1.08f,0),P(.56f,1.72f,0),.014f,Tin);

            foreach (float z in new[]{-1.6f,-4f})
            {
                Box(g,P(3.54f,1.37f,z),P(.14f,2.5f,.14f),Walnut);
                Blocker(g,P(3.54f,1.37f,z),P(.14f,2.5f,.14f));
                for (int i=0;i<19;i++)
                {
                    float a=i*1.4f;
                    Ball(g,P(3.54f+.1f*Mathf.Cos(a),.31f+i*.12f,z+.1f*Mathf.Sin(a)),P(.2f,.17f,.22f),i%2==0?0x438442:0x74a443);
                }
            }
            Box(g,P(3.54f,2.69f,-2.8f),P(.16f,.14f,2.76f),Honey);
            Box(g,P(3.94f,2.84f,-2.8f),P(1.1f,.16f,.12f),Walnut);
            Disc(g,P(4.32f,2.5f,-2.8f),.024f,.52f,Ink);
            Ball(g,P(4.32f,2.12f,-2.8f),P(.26f,.24f,.26f),Milk,true);
            Lamp(night,P(4.32f,1.95f,-2.8f),1.5f,Rgb(0xffda94),3.6f);
            Disc(g,P(7.86f,.33f,-3.84f),.46f,.42f,Clay);
            Disc(g,P(7.86f,.58f,-3.84f),.52f,.08f,Walnut);
            for (int i=-2;i<=2;i++)
                Ball(g,P(7.86f+i*.075f,.8f,-3.84f),P(.14f,.5f,.25f),0x47844a).localEulerAngles=P(0,0,-i*17);
        }

        static void Wash(Transform g)
        {
            var tyre=Lathe(new(185,0),new(295,0),new(330,32),new(330,178),
                new(295,210),new(185,210),new(185,0));
            for (int i=0;i<4;i++)
                Put(g,"Yedek lastik",tyre,Finish(0x262729,.32f),P(-7,.12f+i*.21f,-11.88f));
            Blocker(g,P(-7,.54f,-11.88f),P(.66f,.84f,.66f));
            Slab(g,P(-5.7f,.77f,-12.1f),P(1,1.3f,.68f),Steel,1,true);
            for (int i=0;i<5;i++)
            {
                float y=.27f+i*.25f;
                Box(g,P(-5.7f,y,-11.73f),P(.94f,.22f,.06f),Clay);
                Box(g,P(-5.7f,y+.04f,-11.67f),P(.44f,.035f,.06f),Tin);
            }
            // Hortum duvardaki kancaya sarılı.
            Box(g,P(3,1.52f,-12.35f),P(.12f,.08f,.3f),Ink);
            Box(g,P(3,1.57f,-12.18f),P(.12f,.18f,.04f),Ink);
            var coil=new Vector3[121];
            for (int i=0;i<coil.Length;i++)
            {
                float a=i*Mathf.PI/15;
                coil[i]=P(3+.38f*Mathf.Sin(a),1.2f+.38f*Mathf.Cos(a),-12.46f+i*.0016f);
            }
            Put(g,"Hortum",Tube(coil,.02f),Finish(Jade,.62f));
            Put(g,"Hortum ucu",Tube(new[]{coil[120],P(2.52f,1.47f,-12.24f),P(2.43f,.55f,-12.2f)},.02f),Finish(Jade,.62f));
            Disc(g,P(2.43f,.48f,-12.2f),.058f,.14f,Sun);
            var bucket=Lathe(new(0,0),new(138,0),new(180,320),new(166,320),new(125,16),new(0,16));
            Put(g,"Kova",bucket,Finish(0x428cbc,.5f),P(3.4f,.12f,-11.54f));
            Disc(g,P(3.4f,.395f,-11.54f),.31f,.02f,0x79bace);
            Box(g,P(3.4f,.445f,-11.54f),P(.2f,.08f,.11f),Sun);
        }

        static void Roadside(Transform g,Transform night)
        {
            Disc(g,P(8.4f,.19f,-.5f),.38f,.12f,Ink);
            Disc(g,P(8.4f,1.395f,-.5f),.11f,2.29f,Sun);
            Blocker(g,P(8.4f,1.335f,-.5f),P(.2f,2.41f,.2f));
            LightBox(g,P(8.4f,2.83f,-.5f),1.12f,.58f,.26f,.3f,"TAKSİ");
            Lamp(night,P(8.4f,2.46f,-.3f),1.8f,Rgb(0xffcc55),4);
            Box(g,P(2.8f,.27f,-.41f),P(.4f,.28f,.52f),Clay);
            Blocker(g,P(2.8f,.27f,-.41f),P(.4f,.28f,.52f));
            Box(g,P(2.8f,.425f,-.41f),P(.36f,.03f,.48f),Walnut);
            for (int i=0;i<6;i++)
            {
                float x=2.71f+i%2*.18f,z=-.57f+i/2*.16f;
                Ball(g,P(x,.51f,z),P(.17f,.18f,.16f),0x488241);
                Ball(g,P(x,.62f,z),P(.13f,.1f,.12f),i%3==0?Milk:0xe84f42);
            }
        }
    }
}
