using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    internal static class HouseFurniture
    {
        public static void Build(Transform root, HouseLayout d)
        {
            Lounge(root,d);
            Kitchen(root,d);
            Bedrooms(root,d);
        }

        internal static Transform Table(Transform p,Vector3 pos,float w,float h,float depth,float yaw=0)
        {
            var t=Group(p,"Masa",pos,yaw);
            Solid(t,new(0,h-.035f,0),new(w,.07f,depth),Wood);
            for (int i=-1;i<=1;i+=2)
            for (int j=-1;j<=1;j+=2)
                Solid(t,new(i*(w/2-.06f),h/2-.03f,j*(depth/2-.06f)),new(.061f,h-.06f,.061f),0x513326);
            return t;
        }

        internal static Transform Chair(Transform p,Vector3 pos,float yaw,bool broken=false)
        {
            var t=Group(p,"Sandalye",pos,yaw);
            var seat=Solid(t,new(0,.44f,0),new(.44f,.07f,.44f),Trim);
            Solid(t,new(0,.72f,-.2f),new(.43f,.52f,.05f),Wood);
            for (int i=-1;i<=1;i+=2)
            for (int j=-1;j<=1;j+=2)
                if (!broken || i+j!=2) Solid(t,new(i*.18f,.21f,j*.18f),new(.048f,.42f,.048f),Wood);
            if (broken) t.Rotate(0,0,14);
            return seat;
        }

        internal static HouseSpot SpotAt(Transform target,Vector3 eye,Vector3 toward,string text="Otur")
        {
            return new HouseSpot { Target=target, EyePos=eye, EyeEuler=Quaternion.LookRotation(toward-eye).eulerAngles, Prompt=text };
        }

        static void Lounge(Transform p,HouseLayout d)
        {
            var tv=Table(p,new(-5.54f,0,-2.2f),1.18f,.57f,.64f,90);
            Box(tv,new(0,.19f,0),new(1.1f,.04f,.57f),Wood).localEulerAngles=new(0,0,3);
            d.TvBody=Solid(tv,new(0,.88f,0),new(.74f,.59f,.5f),0x242221);
            Box(tv,new(-.047f,.91f,.253f),new(.598f,.462f,.027f),Iron);
            d.TvScreenSize=new(.55f,.4125f);
            Box(tv,new(-.047f,.91f,.268f),new(.55f,.4125f,.012f),0x243131);
            d.TvScreen=Root(tv,"Ekran",new(-.047f,.91f,.274f));
            for (int i=0;i<10;i++) Box(tv,new(.308f,.73f+i*.021f,.252f),new(.072f,.008f,.01f),0x101010);
            for (int i=0;i<2;i++) Ball(tv,new(.307f,1+i*.081f,.256f),new(.062f,.062f,.035f),Trim);
            Ball(tv,new(0,1.18f,0),new(.18f,.1f,.15f),Iron);
            Line(tv,new(0,1.2f,0),new(-.31f,1.62f,0),.012f,Trim);
            Line(tv,new(0,1.2f,0),new(.18f,1.44f,0),.012f,Trim);
            Line(tv,new(.18f,1.44f,0),new(.37f,1.48f,0),.011f,Trim);

            foreach (Transform part in tv) if (part!=d.TvScreen) d.Worn(CareerGoods.Tv,part);
            var sofa=d.Worn(CareerGoods.Sofa,Group(p,"Kanepe",new(-1.6f,0,-2.2f),-90));
            Solid(sofa,new(0,.19f,0),new(2.1f,.32f,.88f),Wood,Upholstery);
            Solid(sofa,new(0,.58f,-.37f),new(2.1f,.82f,.2f),Wood,Upholstery).localEulerAngles=new(-7,0,0);
            for (int i=-1;i<=1;i++)
            {
                var cushion=Solid(sofa,new(.6f*i,i==0?.37f:.42f,.082f),new(.597f,.16f,.72f),Trim,Upholstery);
                if (i==0) continue;
                Solid(sofa,new(.98f*i,.45f,0),new(.15f,.49f,.88f),Wood,Upholstery);
                d.Seats.Add(SpotAt(cushion,sofa.TransformPoint(i*.58f,1.05f,0),d.TvScreen.position));
            }
            Box(sofa,new(.57f,.425f,.447f),new(.26f,.06f,.01f),Iron);
            for (int i=0;i<6;i++)
                Ball(sofa,new(.48f+.037f*i,.42f+i%2*.022f,.46f),new(.066f,.065f,.08f),Bone);
            Box(sofa,new(-.61f,.528f,.06f),new(.48f,.058f,.8f),0x824738);
            Box(sofa,new(-.61f,.34f,.472f),new(.48f,.39f,.053f),0x824738);
            var arm=d.Worn(CareerGoods.Sofa,Group(p,"Berjer",new(-3.93f,0,-3.74f),-42));
            var pad=Solid(arm,new(0,.29f,0),new(.8f,.41f,.81f),0x724538);
            Solid(arm,new(0,.68f,-.35f),new(.84f,.81f,.19f),0x814f3d);
            Solid(arm,new(-.37f,.54f,0),new(.13f,.32f,.79f),Wood);
            Box(arm,new(.38f,.4f,0),new(.11f,.21f,.73f),Wood).localEulerAngles=new(38,0,0);
            d.Seats.Add(SpotAt(pad,arm.TransformPoint(0,1.05f,0),d.TvScreen.position));
            var carpet=d.Worn(CareerGoods.Rug,Group(p,"Halı",new(-3.23f,.008f,-2.15f),6));
            Block(carpet,Vector3.zero,new(1.93f,.015f,2.46f),Rug,Wood);
            for (int i=-24;i<=24;i++)
            for (int side=-1;side<=1;side+=2)
            {
                if (side>0 && i>6 && i<15) continue;
                Box(carpet,new(i*.039f,0,side*1.25f),new(.015f,.007f,.065f+.012f*(i%3)),Trim)
                    .localEulerAngles=new(0,i%5*5,0);
            }
            for (int i=0;i<5;i++)
                Line(carpet,new(.41f,.009f,1.23f),new(.36f+i*.014f,.009f,1.04f+i*.024f),.006f,Wood);
            var coffee=Table(p,new(-2.5f,0,-2.2f),1,.45f,.55f,90); // kanepeye yakın: oturunca sigara, çakmak, küllük kalkmadan alınır
            foreach (Transform part in coffee) d.Worn(CareerGoods.Sofa,part);
            HouseClutter.Coffee(coffee,d);
            var leaning=d.Worn(CareerGoods.Sofa,Solid(p,new(1,1,-2.42f),new(.055f,2,.86f),Trim));
            leaning.localEulerAngles=new(0,0,-7);
            leaning.name="Dayalı kapı";
        }

        // Cabinet fronts face local +Z. The left edge swings out at negative yaw.
        static Transform Hinge(Transform p,Vector3 edge,float width,float height,int side,int color,HouseLayout d)
        {
            var pivot=Root(p,"Menteşe",edge);
            Solid(pivot,new(side*width/2,0,0),new(width,height,.043f),color);
            Box(pivot,new(side*(width-.069f),0,.04f),new(.025f,.145f,.045f),Iron);
            if (d!=null)
            {
                d.CabinetDoors.Add(pivot);
                d.CabinetOpenAngles.Add(-side*105);
            }
            return pivot;
        }

        static void Fridge(Transform p,HouseLayout d)
        {
            var f=Group(p,"Buzdolabı",new(5.55f,0,-.35f),-90);
            Solid(f,new(0,.875f,-.3f),new(.65f,1.75f,.05f),Bone);
            for (int i=-1;i<=1;i+=2)
            {
                Solid(f,new(i*.306f,.875f,0),new(.038f,1.75f,.6f),Bone);
                Solid(f,new(0,.875f+i*.84f,0),new(.62f,.07f,.6f),Bone);
            }
            for (int i=0;i<3;i++) Solid(f,new(0,.4f+i*.42f,0),new(.58f,.026f,.55f),0xb8c4b4);
            d.FridgeDoor=Hinge(f,new(-.324f,.875f,.317f),.648f,1.73f,1,0xcac29e,null);
            Box(d.FridgeDoor,new(.22f,.39f,.025f),new(.19f,.23f,.006f),0xffe6ac).localEulerAngles=new(0,0,11);
            for (int i=0;i<3;i++)
                Ball(d.FridgeDoor,new(.2f+i*.094f,.48f-i*i*.052f,.039f),new(.053f,.051f,.024f),i==1?0x347477:0xad4733);
            d.FridgeLight=Lamp(f,new(0,1.57f,.15f),.78f,new Color(.86f,.92f,1),1.45f);
            d.FridgeLight.enabled=false;
            for (int i=0;i<6;i++)
                d.FridgeBeers.Add(HouseClutter.Bottle(f,new((i%3-1)*.152f,.413f+i/3*.42f,.16f),true));
            Box(f,new(-.16f,1.39f,0),new(.13f,.27f,.14f),0xd9dcd3);
            Box(f,new(-.16f,1.54f,0),new(.13f,.04f,.14f),0x427283);
            Disc(f,new(.13f,1.34f,.03f),.14f,.17f,0x6d733c);
            Disc(f,new(.13f,1.43f,.03f),.148f,.02f,Iron);
            Ball(f,new(0,.09f,.12f),new(.12f,.073f,.12f),Bone);
        }

        static void Kitchen(Transform p,HouseLayout d)
        {
            Fridge(p,d);
            var east=d.Worn(CareerGoods.Kitchen,Group(p,"Tezgâh",new(5.61f,0,-2.52f),-90));
            var south=d.Worn(CareerGoods.Kitchen,Root(p,"Evye",new(3.6f,0,-4.12f)));
            void Counter(Transform t,int count,float width)
            {
                Solid(t,new(0,.42f,-.045f),new(width,.84f,.49f),Wood);
                Solid(t,new(0,.87f,0),new(width,.06f,.62f),0x847b69);
                for (int i=0;i<count;i++)
                {
                    float x=width*((i+.5f)/count-.5f);
                    if (i==1)
                    {
                        Box(t,new(x,.45f,.202f),new(width/count-.03f,.66f,.012f),0x281f19);
                        Box(t,new(x,.43f,.24f),new(width/count,.03f,.11f),Wood);
                        continue;
                    }
                    Box(t,new(x,.45f,.229f),new(width/count-.018f,.76f,.048f),Trim);
                    Box(t,new(x,.45f,.26f),new(.09f,.025f,.026f),Iron);
                }
            }
            Counter(south,8,4.6f); Counter(east,5,2.6f);
            Solid(east,new(0,1.97f,-.15f),new(2.4f,.69f,.31f),Wood);
            for (int i=0;i<4;i++)
            {
                var door=Hinge(east,new(-1.2f+i*.6f,1.97f,.038f),.59f,.67f,1,Trim,d);
                if (i==2) door.localEulerAngles=new(0,-17,-13);
            }
            Box(south,new(0,.907f,0),new(.77f,.015f,.45f),Iron);
            for (int i=0;i<8;i++)
                Disc(south,new(i%2*.31f-.15f,.93f+i*.018f,0),.26f,.026f,i%3==0?Trim:Bone).localEulerAngles=new(0,0,i*2);
            HomeTap.Build(p,new(3.6f,.9f,-4.12f),d);
            Box(east,new(0,.921f,0),new(.72f,.04f,.58f),0x695e47);
            for (int i=-1;i<=1;i+=2)
            for (int j=-1;j<=1;j+=2)
                Disc(east,new(i*.17f,.955f,j*.135f),.21f,.035f,Iron);
            Disc(east,new(.17f,1.07f,.13f),.26f,.19f,Trim).localEulerAngles=new(0,0,6);
            Disc(east,new(.17f,1.17f,.13f),.24f,.02f,Iron);
            Box(east,new(.35f,1.09f,.13f),new(.24f,.034f,.04f),Iron);
            d.Worn(CareerGoods.Kitchen,Table(p,new(3.42f,0,-2.96f),1.09f,.76f,.66f));
            var chair=Chair(p,new(2.59f,0,-2.96f),90);
            d.Worn(CareerGoods.Kitchen,chair.parent);
            d.Seats.Add(SpotAt(chair,new(2.59f,1.05f,-2.96f),new(3.55f,.85f,-3.16f)));
            d.Worn(CareerGoods.Kitchen,Chair(p,new(4.28f,0,-2.99f),-79,true).parent);
        }

        static void Wardrobe(Transform p,HouseLayout d,Vector3 pos,float yaw,int count)
        {
            var t=Group(p,"Gardırop",pos,yaw);
            float w=.72f*count;
            Solid(t,new(0,1,-.26f),new(w,2,.055f),Wood);
            for (int s=-1;s<=1;s+=2)
            {
                Solid(t,new(s*(w/2-.025f),1,0),new(.05f,2,.56f),Wood);
                Solid(t,new(0,1+s*.97f,0),new(w,.06f,.56f),Wood);
            }
            Line(t,new(-w/2,1.69f,0),new(w/2,1.69f,0),.03f,Iron);
            for (int j=0;j<count;j++)
            {
                int side=j==0?1:-1;
                var pivot=Hinge(t,new(-side*w/2,1,.302f),.716f,1.96f,side,0x754c34,d);
                if (j==1) pivot.localEulerAngles=new(0,5,1);
                for (int k=0;k<5;k++)
                {
                    float x=-w/2+j*.72f+.13f+k*.11f;
                    Line(t,new(x,1.7f,0),new(x,1.53f,0),.013f,Trim);
                    Box(t,new(x,1.12f,0),new(.074f,.91f-k*.051f,.4f),k%2==0?0x364755:0x75443e)
                        .localEulerAngles=new(0,k*3,3);
                }
                Box(t,new(-w/2+j*.72f+.34f,.18f,0),new(.47f,.23f,.36f),Trim);
            }
            HouseClutter.Laundry(t,new(0,.31f,0));
        }

        static void Bedrooms(Transform p,HouseLayout d)
        {
            Wardrobe(p,d,new(-5.6f,0,2.61f),90,2);
            Wardrobe(p,d,new(5.59f,0,2.14f),-90,1);
            var bed=d.Worn(CareerGoods.Bed,Root(p,"Çift kişilik yatak",new(-3,0,3.4f)));
            bed.localEulerAngles=new(0,0,2);
            Solid(bed,new(0,.24f,0),new(1.65f,.2f,2),Wood);
            Solid(bed,new(0,.56f,.96f),new(1.69f,.99f,.08f),Wood);
            for (int i=-1;i<=1;i+=2)
            {
                Ball(bed,new(.4f*i,.59f,.63f),new(.72f,.14f,.41f),Bone);
                for (int j=-1;j<=1;j+=2)
                    if (i+j!=-2) Box(bed,new(i*.72f,.1f,j*.84f),new(.11f,.24f,.11f),Wood);
            }
            var mattress=Solid(bed,new(0,.43f,0),new(1.61f,.2f,1.94f),0xb9a780);
            Ball(bed,new(.42f,.53f,.22f),new(.41f,.013f,.33f),0x95805f);
            Box(bed,new(-.22f,.566f,-.32f),new(1.29f,.086f,1.17f),0x795951).localEulerAngles=new(1,-6,2);
            Ball(bed,new(-.18f,.61f,-.62f),new(1.48f,.17f,.75f),0x86665b).localEulerAngles=new(5,12,-3);
            Box(bed,new(-.41f,.637f,.02f),new(.96f,.092f,.61f),0x89695e).localEulerAngles=new(-6,17,-4);
            Ball(bed,new(-.72f,.581f,-.41f),new(.51f,.17f,1.15f),0x785650).localEulerAngles=new(-4,7,0);
            Box(bed,new(-.902f,.327f,-.46f),new(.12f,.615f,.82f),0x735553).localEulerAngles=new(4,6,-8);
            Ball(bed,new(-1.08f,.092f,-.43f),new(.58f,.14f,.97f),0x785952).localEulerAngles=new(0,-13,0);
            d.Beds.Add(SpotAt(mattress,new(-3,1.28f,4),new(-3,3,3),"Yatağa uzan"));
            var stand=d.Worn(CareerGoods.Bed,Table(p,new(-1.79f,0,3.93f),.57f,.57f,.52f));
            Disc(stand,new(0,.74f,0),.043f,.34f,Iron);
            Disc(stand,new(0,.94f,0),.28f,.23f,0xf2ad60,true).localEulerAngles=new(0,0,17);
            Lamp(stand,new(0,1.08f,0),.69f,new Color(1,.58f,.26f),2.5f);
            HouseClutter.Bottle(stand,new(.21f,.57f,.16f));
            var dresser=Group(p,"Şifonyer",new(-.37f,0,3.57f),-90);
            Solid(dresser,new(0,.47f,-.185f),new(1.16f,.94f,.16f),Wood);
            Solid(dresser,new(0,.96f,0),new(1.2f,.06f,.54f),Trim);
            for (int i=-1;i<=1;i+=2)
                Solid(dresser,new(.55f*i,.46f,0),new(.06f,.92f,.53f),Wood);
            for (int i=0;i<4;i++)
            {
                var drawer=i<3 ? Root(dresser,"Çekmece",new(0,.36f+.227f*i,i==1?.17f:0))
                    : Group(p,"Kırık çekmece",new(-4.3f,.12f,1.98f),24);
                Solid(drawer,new(0,0,.256f),new(1.03f,.21f,.044f),Trim);
                Solid(drawer,new(0,-.086f,.058f),new(1,.035f,.37f),Wood);
                Box(drawer,new(0,0,.29f),new(.15f,.037f,.046f),Iron);
                for (int s=-1;s<=1;s+=2)
                    Box(drawer,new(.49f*s,0,.058f),new(.024f,.18f,.37f),Wood);
                if (i==3) { d.Worn(CareerGoods.Bed,drawer); continue; }
                d.Drawers.Add(drawer);
                d.DrawerOpenOffsets.Add(new(0,0,.34f));
            }
            Box(dresser,new(0,1.56f,-.2f),new(.91f,1,.038f),Trim);
            Box(dresser,new(0,1.56f,-.17f),new(.83f,.92f,.027f),0x829395);
            for (int i=0;i<5;i++)
                d.Worn(CareerGoods.Glass,Line(dresser,new(0,1.54f,-.15f),new(.39f*Mathf.Sin(i*4),1.56f+.43f*Mathf.Cos(i*4),-.15f),.009f,Iron));

            var iron=Root(p,"Karyola",new(4.76f,0,3.82f));
            for (int i=-1;i<=1;i+=2)
            {
                for (int j=-1;j<=1;j+=2)
                    Solid(iron,new(i,.42f,j*.46f),new(.042f,.84f,.042f),Iron);
                Line(iron,new(i,.82f,-.46f),new(i,.82f,.46f),.043f,Iron);
                Line(iron,new(-1,.32f,i*.46f),new(1,.32f,i*.46f),.054f,Iron);
            }
            var thin=Solid(iron,new(0,.38f,0),new(2,.14f,.93f),Bone);
            Ball(iron,new(.73f,.51f,0),new(.44f,.13f,.71f),Trim);
            Ball(iron,new(-.19f,.54f,0),new(1.61f,.25f,.77f),0x334956);
            Line(iron,new(-.85f,.61f,0),new(.4f,.65f,0),.018f,Trim);
            d.Beds.Add(SpotAt(thin,new(5.45f,1.2f,3.8f),new(4.45f,2.93f,3.8f),"Yatağa uzan"));
            var desk=Table(p,new(2.59f,0,4),1.52f,.77f,.74f,180);
            // Bozuk televizyon, yenisi alınınca ya da masaya bilgisayar kurulunca kalkar.
            var dead=Root(desk,"Bozuk televizyon");
            foreach (int id in new[]{CareerGoods.Tv,CareerGoods.Computer})
                d.Goods.Add((id,_=>dead.gameObject.SetActive(!CareerMode.State.Owns(CareerGoods.Tv)&&!CareerMode.State.Owns(CareerGoods.Computer))));
            Solid(dead,new(0,1.04f,0),new(.63f,.52f,.47f),Trim);
            Box(dead,new(0,1.06f,.24f),new(.51f,.39f,.02f),Iron);
            Line(dead,new(-.21f,1.23f,.254f),new(.11f,.87f,.254f),.014f,0x858079);
            Line(desk,new(.55f,.77f,0),new(.66f,1.47f,0),.037f,Iron);
            Line(desk,new(.66f,1.47f,0),new(.46f,1.41f,.2f),.035f,Iron);
            Disc(desk,new(.46f,1.39f,.2f),.21f,.13f,0x355450);
            Ball(desk,new(.46f,1.31f,.2f),new(.14f,.075f,.14f),0xffeda6,true);
            Lamp(desk,new(.46f,1.26f,.39f),2.1f,new Color(1,.82f,.57f),5.9f);
            Chair(p,new(2.84f,0,3.13f),-15);
        }
    }
}
