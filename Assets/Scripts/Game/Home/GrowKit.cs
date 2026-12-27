using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Yetiştirme odasının eşyaları ve bitkileri. Ön taraf -Z.
    internal static partial class GrowKit
    {
        internal const float Soil=.26f;
        const int Pine=0xd79b61, Walnut=0x794630, Cream=0xffedca, Sea=0x267d78,
            Iron=0x324557, Steel=0xb6cdd1, Gold=0xf6ad38, Red=0xe05743;

        static Transform Turn(Transform p,string id,int color,params Vector2[] profile)
            => Vessel(p,id,Cached(id,()=>Lathe(profile)),Paint(color)).transform;

        static Transform Pipe(Transform p,string id,int color,float radius,params Vector3[] path)
            => Vessel(p,id,Cached(id,()=>PlaceKit.Tube(path,radius)),Paint(color)).transform;

        static TextMesh Text(Transform p,Vector3 at,string label,float size,int color)
        {
            var t=Root(p,"Yazı",at).gameObject.AddComponent<TextMesh>();
            t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.GetComponent<Renderer>().sharedMaterial=TableText(t.font);
            t.anchor=TextAnchor.MiddleCenter;
            t.alignment=TextAlignment.Center;
            t.fontSize=64;
            t.characterSize=size*10/64;
            t.color=Paint(color).GetColor("_BaseColor");
            t.text=label;
            return t;
        }

        internal static Transform Pot(Transform p,Vector3 at,int kind)
        {
            var r=Root(p,"Saksı",at);
            int c=kind switch {1=>0xc36540,2=>0x55728d,3=>Sea,_=>0xdd9250};
            var shell=Turn(r,"Saksı gövdesi",c,new(0,0),new(135,0),new(177,242),
                new(187,245),new(187,278),new(181,284),new(166,284),new(163,256),new(0,253));
            float k=kind==2?1.32f:1;
            shell.localScale=new(k,1,k);
            Disc(r,new(0,.256f,0),.327f*k,.008f,0x513329).name="Toprak";
            if (kind==3)
            {
                Disc(r,new(0,.044f,0),.304f,.086f,Iron);
                Box(r,new(0,.045f,-.152f),new(.035f,.065f,.006f),Cream);
                Box(r,new(0,.034f,-.156f),new(.022f,.036f,.003f),0x44bde1);
            }
            return r;
        }

        internal static Transform Lamp(Transform p,Vector3 at,float width)
        {
            var r=Root(p,"Fide lambası",at);
            var link=Cached("halka",()=>{
                var points=new Vector3[12];
                for (int i=0;i<12;i++)
                {
                    float a=i*Mathf.PI/6;
                    points[i]=new(.009f*Mathf.Cos(a),.017f*Mathf.Sin(a),0);
                }
                return PlaceKit.Tube(points,.0025f,6,true);
            });
            for (int s=-1;s<=1;s+=2)
            {
                float x=s*width*.38f;
                for (int i=0;i<12;i++)
                {
                    var t=Vessel(r,"Zincir",link,Paint(Iron)).transform;
                    t.localPosition=new(x,-.0195f-i*.028f,0);
                    t.localRotation=Quaternion.Euler(0,i%2*90,0);
                }
                Box(r,new(x,-.003f,0),new(.043f,.006f,.043f),Iron);
            }
            Box(r,new(0,-.369f,0),new(width,.05f,.21f),Sea);
            Box(r,new(0,-.397f,0),new(width+.016f,.012f,.226f),Gold);
            for (int i=-1;i<=1;i++)
                Box(r,new(0,-.415f,i*.068f),new(width-.04f,.024f,.047f),0xfff2c1,true);
            return r;
        }

        internal static Transform Drip(Transform p,Vector3 from,Vector3[] pots)
        {
            var r=Root(p,"Damla hattı",from);
            var a=Vector3.zero;
            void Hose(Vector3 b)
            {
                if ((a-b).sqrMagnitude<.000001f) return;
                var t=Disc(r,(a+b)/2,.012f,(a-b).magnitude,Iron);
                t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
                a=b;
            }
            foreach (var pot in pots)
            {
                var b=pot-from+new Vector3(0,Soil+.065f,.19f);
                Hose(b);
                Ball(r,b,Vector3.one*.021f,Sea);
                Pipe(r,"Dirsek",Iron,.005f,new(0,0,0),new(0,0,-.069f),
                    new(0,-.009f,-.078f),new(0,-.035f,-.078f)).localPosition=b;
                Disc(r,b+new Vector3(0,-.041f,-.078f),.019f,.017f,Gold);
            }
            return r;
        }

        internal static Transform Can(Transform p)
        {
            var r=Root(p,"Sulama kabı");
            Turn(r,"Kova",Sea,new(0,0),new(105,0),new(121,185),new(90,214),
                new(70,214),new(70,205),new(109,180),new(95,10),new(0,10));
            Pipe(r,"Kova sapı",Gold,.014f,new(0,.04f,-.105f),new(0,.045f,-.174f),
                new(0,.08f,-.203f),new(0,.21f,-.203f),new(0,.236f,-.164f),new(0,.195f,-.104f));
            Pipe(r,"İbrik",Sea,.019f,new(0,.048f,.099f),new(0,.068f,.16f),new(0,.214f,.32f));
            var rose=Disc(r,new(0,.22f,.327f),.076f,.024f,Gold);
            rose.localRotation=Quaternion.Euler(48,0,0);
            return r;
        }

        internal static Transform Shears(Transform p,out Transform left,out Transform right)
        {
            var r=Root(p,"Budama makası");
            Transform Wing(int s)
            {
                var w=Root(r,"Kanat",new(0,.014f+.004f*s,0));
                var blade=Vessel(w,"Bıçak",Stem,Paint(Steel)).transform;
                blade.localRotation=Quaternion.Euler(90,0,0);
                blade.localScale=new(.014f,.145f,.003f);
                Box(w,new(0,0,-.033f),new(.018f,.006f,.076f),Iron);
                var loop=Cached("Makas gözü",()=>{
                    var path=new Vector3[20];
                    for (int i=0;i<20;i++)
                        path[i]=new(.023f*Mathf.Cos(i*Mathf.PI/10),0,.043f*Mathf.Sin(i*Mathf.PI/10));
                    return PlaceKit.Tube(path,.008f,8,true);
                });
                Vessel(w,"Halka",loop,Paint(Red)).transform.localPosition=new(0,0,-.108f);
                w.localRotation=Quaternion.Euler(0,s*19,0);
                return w;
            }
            left=Wing(-1);
            right=Wing(1);
            Disc(r,new(0,.014f,0),.026f,.028f,Gold);
            return r;
        }

        internal static Transform Scoop(Transform p)
        {
            var r=Root(p,"Kürek");
            var grip=Disc(r,new(0,.022f,-.077f),.044f,.154f,Pine);
            grip.localRotation=Quaternion.Euler(90,0,0);
            var shank=Disc(r,new(0,.021f,.028f),.019f,.058f,Gold);
            shank.localRotation=grip.localRotation;
            var blade=Vessel(r,"Kürek ağzı",Blade(false,0),Paint(Steel)).transform;
            blade.localPosition=new(0,.019f,.042f);
            blade.localScale=new(.057f,.09f,.18f);
            return r;
        }

        internal static Transform Sack(Transform p,int color,string label)
        {
            var r=Root(p,"Çuval");
            var bag=Turn(r,"Keten",color,new(0,0),new(124,0),new(157,75),new(146,244),
                new(70,321),new(96,361),new(0,357));
            bag.localScale=new(1,1,.68f);
            Ball(r,new(0,.322f,0),new(.165f,.024f,.118f),Walnut);
            Box(r,new(0,.164f,-.102f),new(.204f,.086f,.014f),Cream);
            Text(r,new(0,.164f,-.11f),label,Mathf.Min(.043f,.18f/Mathf.Max(1,label.Length)),Walnut);
            return r;
        }

        static void Legs(Transform p,float w,float h,float d,int color)
        {
            for (int x=-1;x<=1;x+=2)
            for (int z=-1;z<=1;z+=2)
                Box(p,new(x*(w-.05f)/2,h/2,z*(d-.05f)/2),new(.05f,h,.05f),color);
        }

        internal static Transform Rack(Transform p,out Transform[] trays)
        {
            var r=Root(p,"Kurutmalık");
            Legs(r,.76f,1.24f,.48f,Walnut);
            trays=new Transform[4];
            for (int i=0;i<4;i++)
            {
                float y=.14f+.32f*i;
                var t=trays[i]=Root(r,"Elek",new(0,y,0));
                for (int s=-1;s<=1;s+=2)
                {
                    Box(r,new(s*.327f,y-.018f,0),new(.04f,.036f,.46f),Iron);
                    Box(t,new(0,.027f,s*.227f),new(.65f,.054f,.026f),Pine);
                    Box(t,new(s*.312f,.027f,0),new(.026f,.054f,.428f),Pine);
                }
                for (int j=-11;j<=11;j++)
                    Box(t,new(j*.026f,.012f,0),new(.019f,.009f,.431f),Cream);
                Box(t,new(0,.03f,-.251f),new(.142f,.028f,.024f),Sea);
            }
            return r;
        }

        internal static Transform Bowl(Transform p,out Transform spoon,out Transform fill)
        {
            var r=Root(p,"Karışım");
            Turn(r,"Çanak",Sea,new(0,0),new(74,0),new(135,57),new(157,127),
                new(144,127),new(124,64),new(68,13),new(0,13));
            fill=Root(r,"Harman",new(0,.014f,0));
            Turn(fill,"Karışım yüzeyi",0x8d9549,new(0,0),new(67,0),new(123,51),new(129,70),new(0,76));
            spoon=Root(r,"Kaşık",new(.056f,.084f,0));
            Ball(spoon,Vector3.zero,new(.069f,.023f,.047f),Pine);
            Pipe(spoon,"Kaşık sapı",Pine,.009f,new(.021f,.004f,0),new(.141f,.191f,0));
            return r;
        }

        internal static Transform Scale(Transform p,out Transform pan,out TextMesh screen)
        {
            var r=Root(p,"Terazi");
            Box(r,new(0,.039f,0),new(.322f,.078f,.304f),Cream);
            Box(r,new(0,.039f,-.154f),new(.182f,.056f,.009f),Iron);
            screen=Text(r,new(0,.039f,-.16f),"0 g",.04f,0x84ffce);
            for (int s=-1;s<=1;s+=2)
                Box(r,new(.121f*s,.039f,-.156f),new(.032f,.028f,.012f),s<0?Sea:Red);
            Disc(r,new(0,.091f,0),.105f,.027f,Iron);
            pan=Root(r,"Kefe",new(0,.104f,0));
            Turn(pan,"Kefe metali",Steel,new(0,0),new(115,0),new(148,30),new(144,34),
                new(112,7),new(0,7));
            return r;
        }

        internal static Transform Bench(Transform p,float width)
        {
            var r=Root(p,"Paketleme");
            Legs(r,width,.842f,.67f,Sea);
            Box(r,new(0,.871f,0),new(width,.058f,.72f),Pine);
            Box(r,new(0,.775f,0),new(width-.098f,.138f,.647f),Walnut);
            for (int s=-1;s<=1;s+=2)
            {
                float x=s*(width-.1f)/4;
                Box(r,new(x,.774f,-.331f),new((width-.118f)/2,.115f,.022f),Sea);
                Box(r,new(x,.774f,-.352f),new(.126f,.022f,.024f),Gold);
            }
            return r;
        }

        internal static Transform Pack(Transform p,int kind,int color,float fill,out Transform lid)
        {
            bool jar=kind==1, bag=kind==0;
            var r=Root(p,jar?"Kavanoz":bag?"Poşet":"Kutu");
            float h=jar ? .155f:bag ? .19f:.17f;
            lid=Root(r,"Kapak",new(0,h,0));
            if (jar)
            {
                Turn(r,"Sırlı kavanoz",color,new(0,0),new(55,0),new(64,10),new(64,132),
                    new(54,143),new(54,155),new(47,155),new(47,139),new(57,128),new(57,8),new(0,8));
                Disc(lid,new(0,.01f,0),.119f,.021f,Gold);
                if (fill>0) Disc(r,new(0,.008f+.059f*Mathf.Clamp01(fill),0),.113f,.118f*Mathf.Clamp01(fill),Walnut);
            }
            else if (bag)
            {
                var b=Turn(r,"Kraft",color,new(0,0),new(61,0),new(74,45),new(71,134),
                    new(66,190),new(0,190));
                b.localScale=new(1,1,.55f);
                Box(lid,new(0,.009f,0),new(.144f,.019f,.077f),Walnut);
            }
            else
            {
                Box(r,new(0,h/2,0),new(.14f,h,.096f),color);
                Box(lid,new(0,.012f,0),new(.146f,.025f,.102f),Gold);
            }
            float z=jar?-.064f:bag?-.04f:-.048f;
            Box(r,new(0,.081f,z),new(.105f,.079f,.009f),Cream);
            Text(r,new(0,.092f,z-.005f),"Filiz",.03f,Sea);
            Box(r,new(0,.061f,z-.005f),new(.084f,.01f,.002f),Walnut);
            float w=.084f*Mathf.Clamp01(fill);
            if (w>0) Box(r,new((w-.084f)/2,.061f,z-.0063f),new(w,.008f,.001f),Gold);
            return r;
        }

        internal static Transform Shelf(Transform p,float width,out Transform[] boards)
        {
            var r=Root(p,"Ürün rafı");
            boards=new Transform[4];
            for (int s=-1;s<=1;s+=2)
                Box(r,new(s*(width-.038f)/2,.78f,0),new(.038f,1.56f,.34f),Sea);
            for (int i=0;i<4;i++)
            {
                var t=boards[i]=Root(r,"Tabla",new(0,.08f+i*.45f,0));
                Box(t,new(0,.019f,0),new(width-.074f,.038f,.324f),Pine);
                Box(t,new(0,.067f,.151f),new(width-.076f,.06f,.017f),Walnut);
            }
            return r;
        }

        internal static Transform Sink(Transform p,out Transform tap)
        {
            var r=Root(p,"Lavabo");
            Box(r,new(0,.365f,0),new(.74f,.73f,.56f),Sea);
            for (int s=-1;s<=1;s+=2)
            {
                Box(r,new(s*.182f,.377f,-.287f),new(.354f,.664f,.018f),0x41958b);
                Ball(r,new(s*.047f,.566f,-.307f),Vector3.one*.034f,Gold);
                Box(r,new(s*.318f,.815f,-.04f),new(.164f,.17f,.44f),Cream);
            }
            Box(r,new(0,.815f,-.289f),new(.8f,.17f,.058f),Cream);
            Box(r,new(0,.815f,.249f),new(.8f,.17f,.138f),Cream);
            Box(r,new(0,.742f,-.04f),new(.472f,.024f,.44f),Steel);
            Disc(r,new(0,.755f,-.04f),.079f,.003f,Iron);
            tap=Root(r,"Musluk",new(0,.9f,.242f));
            Disc(tap,new(0,.018f,0),.084f,.036f,Steel);
            Pipe(tap,"Kuğu",Steel,.021f,new(0,.03f,0),new(0,.226f,0),
                new(0,.265f,-.028f),new(0,.273f,-.073f),new(0,.273f,-.178f),
                new(0,.251f,-.216f),new(0,.197f,-.216f));
            Box(tap,new(.047f,.089f,0),new(.07f,.022f,.025f),Gold);
            return r;
        }
    }
}

