using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    internal static class HouseClutter
    {
        static Transform Item(Transform p,string name,Vector3 pos,Vector3 size,float yaw=0)
        {
            var t=Group(p,name,pos,yaw);
            var hit=t.gameObject.AddComponent<BoxCollider>();
            hit.size=size;
            hit.center=Vector3.up*size.y/2;
            hit.isTrigger=true;
            return t;
        }

        internal static Transform Bottle(Transform p,Vector3 pos,bool trigger=false)
        {
            var t=trigger ? Item(p,"Bira",pos,new(.078f,.26f,.078f)) : Root(p,"Şişe",pos);
            Disc(t,new(0,.085f,0),.068f,.17f,0x395338);
            Ball(t,new(0,.17f,0),new(.068f,.055f,.068f),0x395338);
            Disc(t,new(0,.213f,0),.031f,.081f,0x395338);
            Disc(t,new(0,.091f,0),.069f,.079f,0xe3c07e);
            Disc(t,new(0,.093f,0),.07f,.031f,0xb4422c);
            if (trigger) Disc(t,new(0,.255f,0),.037f,.011f,0xb64529);
            return t;
        }

        internal static void Coffee(Transform t,HouseLayout d)
        {
            var rand=new System.Random(721);
            float Next() => (float)rand.NextDouble();
            var top=Root(t,"Sehpa",new(0,.45f,0));
            var litter=d.Worn(CareerGoods.Sofa,Root(top,"Dağınık"));
            for (int i=0;i<19;i++)
                Box(litter,new(Next()*.86f-.43f,.001f,Next()*.47f-.235f),new(.102f,.002f,.003f),Trim)
                    .localEulerAngles=new(0,Next()*35,0);
            d.Remote=Item(top,"Kumanda",new(-.31f,0,.12f),new(.058f,.032f,.19f),29);
            Box(d.Remote,new(0,.014f,0),new(.055f,.028f,.187f),0x211f22);
            for (int i=0;i<15;i++)
                Disc(d.Remote,new((i%3-1)*.015f,.031f,.071f-i/3*.025f),.011f,.005f,i==0?0xbe4128:Trim);
            d.SnackBox=Item(top,"Lokum kutusu",new(.31f,0,-.13f),new(.18f,.046f,.12f),-14);
            Box(d.SnackBox,new(0,.02f,0),new(.18f,.04f,.12f),0x973323);
            Box(d.SnackBox,new(0,.041f,0),new(.14f,.004f,.086f),Bone);
            d.SeedBowl=Item(top,"Çekirdek",new(.25f,0,.11f),new(.15f,.06f,.15f));
            Disc(d.SeedBowl,new(0,.026f,0),.15f,.052f,0x45716a);
            Disc(d.SeedBowl,new(0,.053f,0),.136f,.004f,Iron);
            Disc(litter,new(-.08f,.012f,-.04f),.235f,.023f,Bone);
            for (int i=0;i<55;i++)
            {
                Vector3 at=i<25 ? new(.25f+Next()*.08f-.04f,.06f,.07f+Next()*.08f)
                    : new(Next()*.43f-.2f,.006f,.11f+Next()*.13f);
                Ball(litter,at,new(.009f,.007f,.021f),i%3==0?Trim:Iron).localEulerAngles=new(0,Next()*180,0);
                if (i<22) Ball(litter,new(Next()*.14f-.15f,.027f,Next()*.14f-.11f),Vector3.one*.009f,Wood);
            }
            for (int i=0;i<2;i++)
            {
                var can=Group(litter,"Ezilmiş kutu",new(-.4f+i*.1f,0,-.14f),32);
                Disc(can,new(0,.035f,0),.066f,.07f,i==0?0xa34a2a:0x477a73);
                Disc(can,new(.012f,.071f,0),.063f,.018f,0xaaa69a).localEulerAngles=new(0,0,-22);
            }
        }

        internal static Transform Laundry(Transform t,Vector3 pos)
        {
            var pile=Root(t,"Çamaşır",pos);
            int[] colors={0x35485b,0x735953,0x877965,0x473844};
            for (int i=0;i<4;i++)
                Ball(pile,new(.06f*(i%2),.04f+i*.041f,0),new(.47f,.11f,.27f),colors[i])
                    .localEulerAngles=new(0,39*i,8);
            return pile;
        }

        public static void Build(Transform p,HouseLayout d)
        {
            // Salonun, mutfağın, yatak odasının ve tadilat görmemiş odaların dağınıklığı ayrı ayrı toplanır.
            Transform lounge=d.Worn(CareerGoods.Sofa,Root(p,"Salon dağınıklığı")), sleeping=d.Worn(CareerGoods.Bed,Root(p,"Yatak odası dağınıklığı"));
            var rand=new System.Random(6709);
            float Next() => (float)rand.NextDouble();
            Laundry(lounge,new(-1.72f,.45f,-2.17f));
            Laundry(sleeping,new(-2.59f,0,1.97f));
            d.Worn(CareerGoods.Walls,Laundry(p,new(4.21f,0,3.02f)));
            for (int i=0;i<8;i++)
                Box(sleeping,new(-3.72f+Next(),.015f+i*.0012f,1.69f+Next()*.53f),new(.074f,.026f,.22f),i%2==0?Iron:Bone)
                    .localEulerAngles=new(0,Next()*180,0);
            for (int i=0;i<16;i++)
            {
                float x=-5.66f+Next()*2.37f;
                float z=-3.13f+Next()*2.74f;
                if (i<5) Bottle(lounge,new(x,0,z));
                else if (i<11)
                {
                    var news=Group(lounge,"Gazete",new(x,.025f,z),Next()*180);
                    Box(news,Vector3.zero,new(.34f,.005f,.42f),Bone);
                    Box(news,new(-.069f,.004f,.055f),new(.124f,.003f,.14f),0x76706a);
                    for (int k=0;k<10;k++)
                        Box(news,new(.071f,.004f,.16f-.033f*k),new(.102f,.003f,.009f),Iron);
                }
                else Ball(lounge,new(x,.018f,z),new(.28f,.006f,.18f),0x513832);
            }
            for (int i=0;i<4;i++)
            {
                var pizza=Group(lounge,"Pizza kutusu",new(-4.23f,.036f+i*.066f,-.61f),Next()*35);
                Box(pizza,Vector3.zero,new(.42f,.063f,.42f),Trim);
                Disc(pizza,new(0,.033f,0),.24f,.004f,0x923826);
            }
            var shelf=Root(p,"Kitaplık",new(-5.14f,0,-.087f));
            Solid(shelf,new(0,.9f,.19f),new(1.23f,1.8f,.05f),Wood);
            for (int j=-1;j<=1;j+=2)
                Solid(shelf,new(j*.6f,.9f,0),new(.05f,1.8f,.38f),Wood);
            for (int i=0;i<5;i++)
            {
                Solid(shelf,new(0,.1f+i*.41f,0),new(1.19f,.045f,.38f),Wood);
                for (int j=0;j<7;j++)
                    Box(shelf,new(-.46f+j*.084f,.27f+i*.41f,0),new(.071f,.3f,.24f),j%2==0?0x75352a:0x364954)
                        .localEulerAngles=new(0,0,-j*4);
                d.Worn(CareerGoods.Sofa,Box(shelf,new(Next()-.5f,.023f,-.31f-Next()*.52f),new(.31f,.046f,.22f),0x384540))
                    .localEulerAngles=new(0,Next()*120,0);
            }
            var picture=Root(p,"Manzara",new(-3.66f,1.68f,.191f));
            picture.localEulerAngles=new(0,0,9);
            d.Goods.Add((CareerGoods.Walls,own=>picture.localEulerAngles=new(0,0,own ? 0 : 9)));
            Box(picture,Vector3.zero,new(.91f,.63f,.047f),Wood);
            Box(picture,new(0,0,-.028f),new(.81f,.54f,.015f),0x758587);
            Ball(picture,new(-.21f,.1f,-.04f),new(.17f,.17f,.009f),0xe5b966);
            Ball(picture,new(.06f,-.15f,-.048f),new(.66f,.21f,.012f),0x44543f);
            var clock=RoomArt.Place(p,"wall_clock",new(-5.89f,1.81f,-2.97f),90);
            if (!clock)
            {
                clock=Group(p,"Saat",new(-5.9f,1.92f,-2.97f),90);
                Disc(clock,Vector3.zero,.37f,.048f,Bone).localEulerAngles=new(90,0,0);
                Line(clock,new(0,0,.03f),new(.1f,.06f,.03f),.015f,Iron);
                Line(clock,new(0,0,.03f),new(0,-.15f,.03f),.013f,Iron);
            }
            clock.Rotate(0,0,14);
            d.Worn(CareerGoods.Walls,clock);
            var plant=Root(lounge,"Kurumuş bitki",new(-5.53f,0,-3.95f));
            if (!RoomArt.Place(plant,"potted_plant_02",Vector3.zero))
                Disc(plant,new(0,.16f,0),.35f,.32f,Wood);
            foreach (var renderer in plant.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial=Paint(0x746341);
            for (int i=0;i<9;i++) Line(plant,new(0,.27f,0),new(Next()*.52f-.26f,.45f+Next()*.46f,Next()*.41f-.2f),.014f,Wood);
            HouseFurniture.Chair(lounge,new(.68f,.24f,-3.33f),0).parent.Rotate(0,0,90);
            Line(lounge,new(-2.83f,.12f,-4.1f),new(-1.47f,.15f,-4.07f),.034f,Iron);
            Disc(lounge,new(-1.47f,.16f,-4.07f),.31f,.32f,Trim).localEulerAngles=new(0,0,90);
            var cable=d.Worn(CareerGoods.Wiring,Root(p,"Yerdeki kablo"));
            for (int i=0;i<15;i++)
                Line(cable,new(-5.69f+i*.08f,.013f,-2.92f+.12f*Mathf.Sin(i)),
                    new(-5.61f+i*.08f,.013f,-2.92f+.12f*Mathf.Sin(i+1)),.018f,0x171516);
            Storage(p,rand,d);
            Hall(p,d);
        }

        static void Storage(Transform room,System.Random rand,HouseLayout d)
        {
            Transform p=d.Worn(CareerGoods.Kitchen,Root(room,"Mutfak dağınıklığı")), works=d.Worn(CareerGoods.Walls,Root(room,"Koliler"));
            var bin=Solid(p,new(1.72f,.31f,-3.49f),new(.43f,.62f,.42f),0x455244);
            bin.localEulerAngles=new(0,12,0);
            for (int i=0;i<12;i++)
                Ball(p,new(1.61f+i%3*.11f,.65f+(float)rand.NextDouble()*.09f,-3.6f+i%4*.07f),
                    new(.16f,.14f,.13f),i%2==0?Trim:Bone);
            for (int i=0;i<3;i++)
            {
                var bag=Root(p,"Çöp",new(1.63f+i%2*.41f,i==2?.32f:0,-3.01f));
                Ball(bag,new(0,.25f,0),new(.52f,.52f,.49f),0x202125);
                Ball(bag,new(0,.51f,0),new(.12f,.14f,.13f),Iron);
            }
            for (int i=0;i<2;i++)
            {
                var crate=Group(p,"Kasa",new(2.23f,.13f+i*.264f,-.06f),i*7);
                Solid(crate,Vector3.zero,new(.61f,.26f,.39f),0x7c3426);
                for (int j=0;j<6;j++) Box(crate,new(-.24f+j*.095f,0,-.2f),new(.058f,.15f,.012f),0x412b21);
            }
            for (int i=0;i<5;i++)
            {
                var carton=Group(works,"Koli",new(.54f,i%3*.46f,3.99f-i/3*.77f),i*3);
                Solid(carton,new(0,.23f,0),new(.67f,.46f,.62f),0x99734a);
                if (i<4) Box(carton,new(0,.463f,0),new(.089f,.009f,.62f),Bone);
                else
                {
                    Box(carton,new(0,.463f,0),new(.63f,.008f,.59f),0x443022);
                    for (int j=-1;j<=1;j+=2)
                        Box(carton,new(.39f*j,.57f,0),new(.018f,.26f,.62f),Trim).localEulerAngles=new(0,0,-j*29);
                }
            }
            Solid(works,new(3.81f,.07f,1.86f),new(1.59f,.06f,.36f),Wood).localEulerAngles=new(0,6,4);
        }

        static void Hall(Transform p,HouseLayout d)
        {
            var litter=d.Worn(CareerGoods.Walls,Root(p,"Hol dağınıklığı"));
            var front=Group(p,"Çelik kapı",new(5.9f,0,.9f),-90);
            Solid(front,new(0,1.05f,0),new(.91f,2.1f,.075f),Iron);
            Box(front,new(0,1.05f,.041f),new(.82f,2.01f,.02f),0x674d3e);
            for (int i=0;i<3;i++)
                Box(front,new(0,.41f+i*.63f,.055f),new(.61f,.49f,.016f),0x584133);
            Ball(front,new(0,1.58f,.07f),new(.043f,.043f,.024f),Trim);
            Box(front,new(.32f,1,.092f),new(.13f,.033f,.08f),Trim);
            for (int i=0;i<13;i++)
                Ball(front,new(.22f+i*.018f,1.38f-.09f*Mathf.Sin(i*.26f),.081f),new(.027f,.023f,.016f),Trim);
            for (int i=0;i<7;i++)
                Ball(litter,new(4.79f+i%4*.26f,.062f,1.24f+i/4*.12f),new(.26f,.13f,.13f),i%2==0?Wood:Iron)
                    .localEulerAngles=new(0,i*19,0);
            Box(p,new(5.17f,1.89f,1.41f),new(1.19f,.13f,.046f),Wood);
            for (int i=0;i<3;i++)
            {
                float x=4.77f+i*.39f;
                Box(p,new(x,1.88f,1.36f),new(.03f,.08f,.13f),Trim);
                Box(p,new(x,1.37f,1.32f),new(.32f,.93f,.12f),i==1?0x4c3934:0x38424a);
                Line(p,new(x,1.79f,1.24f),new(x+.19f,1.14f,1.24f),.089f,Iron);
            }
            Box(p,new(2.75f,1.76f,.44f),new(.47f,.58f,.16f),0x857f70);
            Box(p,new(2.75f,1.83f,.53f),new(.31f,.17f,.025f),Iron);
            d.Fresh(CareerGoods.Wiring,Box(p,new(2.75f,1.76f,.53f),new(.44f,.55f,.03f),0xe9e5d8));
            var wires=d.Worn(CareerGoods.Wiring,Root(p,"Sarkan teller"));
            for (int i=0;i<3;i++)
                Line(wires,new(2.73f,1.54f,.47f),new(2.42f+i*.23f,1.15f+i*.08f,.44f),.016f,Iron);
            Box(p,new(-3.36f,1.35f,1.4f),new(.82f,1.64f,.038f),Wood);
            Box(p,new(-3.36f,1.35f,1.37f),new(.73f,1.55f,.031f),0x768688);
            Line(litter,new(-4.7f,.053f,.58f),new(-3.79f,.053f,.51f),.032f,Wood);
            Ball(litter,new(-4.34f,.08f,.55f),new(.66f,.16f,.17f),0x303547);
        }
    }
}
