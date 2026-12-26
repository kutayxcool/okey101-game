using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    internal static partial class BackRoomKit
    {
        internal sealed class Room
        {
            public Transform Root, Door, Board;
            public readonly List<Transform> Spots = new();
            public readonly List<Transform> Benches = new();
            public readonly List<Transform> Seats = new();
            public readonly List<Light> Lamps = new();
        }

        const int Oak=0x985C39, Dark=0x56382E, Cream=0xFFE4B5, Sage=0xA4B69A,
                  Red=0xBC5140, Teal=0x327974, Gold=0xE5A442, Ink=0x263B39;

        static Transform B(Transform p,float x,float y,float z,float w,float h,float d,int c,bool solid=false)
        {
            Vector3 a=new(x,y,z), s=new(w,h,d);
            return solid ? HouseRoom.Solid(p,a,s,c) : Box(p,a,s,c);
        }

        static Transform At(Transform p,string name,float x,float y,float z,float yaw=0)
        {
            var t=Root(p,name,new(x,y,z));
            t.localRotation=Quaternion.Euler(0,yaw,0);
            return t;
        }

        internal static Room Build(Transform p)
        {
            Room r=new(){Root=Root(p,"Arka oda")};
            var t=r.Root;
            B(t,3.9f,-.07f,0,7.8f,.10f,9,Dark,true);
            var floor=t.gameObject.AddComponent<BoxCollider>();
            floor.center=new(3.9f,-.01f,0);
            floor.size=new(7.8f,.02f,9);
            int[] wood={0xBE8655,0xC78E60,0xB47A50,0xCF9869};
            for(int i=0;i<16;i++)
            {
                float a=0;
                for(int j=0;j<2;j++)
                {
                    float b=j==1?5.4f:2.31f+i%3*.39f;
                    B(t,(a+b)/2,-.01f,-4.21875f+i*.5625f,b-a-.005f,.02f,.5575f,wood[(i+3*j)%4]);
                    a=b;
                }
            }
            for(int i=0;i<4;i++)
                for(int j=0;j<10;j++)
                    B(t,5.7f+i*.6f,-.01f,-4.05f+j*.9f,.592f,.02f,.892f,(i+j)%2==0?0xD6D2B9:0xAEC3B6);
            B(t,3.9f,2.76f,0,7.8f,.12f,9,Cream,true);
            foreach(float x in new[]{1.55f,4.1f}) B(t,x+.075f,2.62f,0,.22f,.16f,8.92f,Oak);
            B(t,6,2.65f,0,.1f,.1f,8.92f,Ink);
            B(t,7.18f,2.64f,0,.12f,.12f,8.92f,0xB86A47);

            // Duvar boyunca yerel +X, odaya doğru -Z.
            Wall(At(t,"Kuzey",0,0,4.5f),7.8f,false,2.4f);
            Wall(At(t,"Güney",7.8f,0,-4.5f,180),7.8f,false,2.2f,5.8f);
            Wall(At(t,"Doğu",7.8f,0,4.5f,90),9,false);
            Wall(At(t,"Batı",0,0,-4.5f,-90),9,true,5.4f);
            B(t,.045f,1.05f,.37f,.09f,2.1f,.06f,Dark,true);
            B(t,.045f,1.05f,1.43f,.09f,2.1f,.06f,Dark,true);
            B(t,.045f,2.135f,.9f,.09f,.07f,1.12f,Dark,true);
            r.Door=At(t,"Kapı",.095f,0,.405f);
            B(r.Door,-.025f,1.047f,.495f,.05f,2.074f,.99f,Oak,true);
            for(int i=0;i<2;i++) B(r.Door,.009f,.56f+i,.495f,.018f,.78f,.74f,0xBA8052);
            B(r.Door,.04f,1,.89f,.08f,.04f,.04f,Gold);
            B(r.Door,.095f,1,.83f,.03f,.04f,.16f,Gold);

            void Spot(float x,float z,bool light)
            {
                r.Spots.Add(At(t,"Masa",x,0,z));
                B(t,x,.002f,z,1.82f,.004f,1.72f,Gold);
                B(t,x,.005f,z,1.74f,.002f,1.64f,z>1?Red:Teal);
                var lamp=At(t,"Sarkıt",x,2.18f,z);
                B(lamp,0,.25f,0,.022f,.22f,.022f,Ink);
                Disc(lamp,new(0,.07f,0),.46f,.14f,Red);
                Ball(lamp,new(0,-.055f,0),new(.17f,.11f,.17f),Cream,true);
                if(light) LightAt(r,x,2,z,false);
            }
            Spot(1.55f,-2.9f,true);
            Spot(4.1f,-2.9f,false);
            Spot(4.1f,.1f,true);
            Spot(1.7f,3.2f,true);
            Spot(4.2f,3.2f,false);
            foreach(float z in new[]{-3.2f,-1.2f,1f,3f})
                r.Benches.Add(At(t,"Atölye",7.35f,0,z,-90));
            Box(t,new(6.6f,2.65f,0),new(.28f,.1f,2),0xFFF6D8,true);
            LightAt(r,6.6f,2.45f,0,true);
            B(t,2.85f,2.525f,0,.018f,.35f,.018f,Dark);
            B(t,2.85f,2.34f,0,.02f,.02f,9f,Dark);
            for(int i=-5;i<=5;i++)
                Ball(t,new(2.85f,2.27f,i*.8f),new(.09f,.12f,.09f),0xFFD17B,true);
            Decor(r);
            return r;
        }

        /// <summary>Doğu duvarındaki iş tezgâhı; önü yerel -Z.</summary>
        internal static void Bench(Transform p,float width)
        {
            const int Pine=0xD79B61, Walnut=0x794630, Sea=0x267D78;
            for(int i=-1;i<=1;i+=2)
                for(int j=-1;j<=1;j+=2)
                    B(p,i*(width/2-.06f),.421f,j*.275f,.075f,.842f,.075f,Sea);
            B(p,0,.21f,0,width-.14f,.045f,.56f,Walnut);
            B(p,0,.871f,0,width,.058f,.72f,Pine,true);
            B(p,0,.775f,0,width-.098f,.138f,.647f,Walnut);
            HouseRoom.Solid(p,new(0,.42f,.3f),new(width-.1f,.84f,.04f),Walnut);
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*(width-.1f)/4;
                B(p,x,.774f,-.331f,(width-.118f)/2,.115f,.022f,Sea);
                B(p,x,.774f,-.352f,.126f,.022f,.024f,Gold);
            }
        }

        static void LightAt(Room r,float x,float y,float z,bool white)
        {
            var l=At(r.Root,"Işık",x,y,z).gameObject.AddLight();
            l.type=LightType.Point;
            l.shadows=LightShadows.None;
            l.range=5.6f;
            l.color=white?new Color(1,.93f,.81f):new Color(1,.74f,.46f);
            l.intensity=2;
            r.Lamps.Add(l);
        }

        static void Wall(Transform p,float length,bool door,params float[] gaps)
        {
            float start=length==9?-.11f:0;
            void Span(float end)
            {
                float x=(start+end)/2,w=end-start;
                float left=length<9 && start==0?.015f:0;
                float right=length<9 && end==length?.015f:0;
                B(p,x+(right-left)/2,1.35f,.06f,w+left+right,2.7f,.12f,Sage,true);
                float a=Mathf.Max(.04f,start+(door && start>0?.06f:0));
                float b=Mathf.Min(length-.04f,end-(door && end<length?.06f:0));
                int n=Mathf.CeilToInt((b-a)/.45f);
                float step=(b-a)/n;
                for(int i=0;i<n;i++)
                    B(p,a+(i+.5f)*step,.45f,-.01f,step-.004f,.9f,.02f,i%2==0?Oak:0xA56842);
                B(p,(a+b)/2,.92f,-.02f,b-a,.04f,.04f,Dark);
                B(p,(a+b)/2,.06f,-.03f,b-a,.12f,.02f,Dark);
            }
            foreach(float x in gaps)
            {
                float half=door?.5f:.8f;
                Span(x-half);
                start=x+half;
                if(door) B(p,x,2.4f,.06f,1,.6f,.12f,Sage,true);
                else
                {
                    B(p,x,.45f,.06f,1.6f,.9f,.12f,Oak,true);
                    B(p,x,2.45f,.06f,1.6f,.5f,.12f,Sage,true);
                    B(p,x,1.55f,.07f,1.6f,1.3f,.03f,0xF6C698,true);
                    B(p,x,1.55f,.025f,.05f,1.3f,.06f,Cream);
                    B(p,x,.87f,-.09f,1.6f,.06f,.18f,Cream);
                    B(p,x,2.24f,-.05f,1.84f,.06f,.1f,Dark);
                    foreach(int side in new[]{-1,1})
                    {
                        B(p,x+side*.69f,1.555f,-.065f,.21f,1.31f,.09f,Red);
                        B(p,x+side*.69f,1.42f,-.12f,.21f,.065f,.02f,Gold);
                    }
                }
            }
            Span(length+(length==9?.11f:0));
            B(p,length/2,2.64f,-.02f,length-.08f,.12f,.04f,Cream);
        }
        static void Decor(Room r)
        {
            var t=r.Root;
            B(t,.39f,.21f,3.71f,.38f,.42f,1.42f,Teal,true);
            B(t,.135f,.41f,3.71f,.13f,.82f,1.42f,Ink,true);
            B(t,.79f,.21f,4.28f,.42f,.42f,.28f,Teal,true);
            B(t,.6f,.61f,4.35f,.8f,.38f,.14f,Ink,true);
            foreach(float z in new[]{3.32f,3.94f})
                r.Seats.Add(At(t,"Oturma",.38f,1.12f,z,90));
            B(t,.40f,.16f,2.41f,.22f,.32f,.25f,Dark,true);
            B(t,.40f,.35f,2.41f,.56f,.06f,.48f,Oak,true);

            // Batı duvarında askılık ve kitaplık.
            B(t,.04f,1.68f,1.87f,.08f,.14f,.64f,Oak);
            for(int i=0;i<3;i++) B(t,.14f,1.69f,1.65f+i*.22f,.12f,.055f,.05f,Gold);
            B(t,.185f,.36f,-.66f,.29f,.72f,1.08f,Dark,true);
            B(t,.34f,.105f,-.66f,.02f,.21f,1.08f,Oak);
            int[] colors={Red,Gold,Teal,Cream};
            for(int i=0;i<10;i++)
            {
                float h=.25f+.045f*(i%4);
                B(t,.35f,.22f+h/2,-1.11f+.1f*i,.04f,h,.09f,colors[i%4]);
            }
            B(t,.35f,.215f,-.66f,.04f,.01f,1.08f,Dark);
            B(t,.18f,.86f,-.86f,.24f,.28f,.47f,Oak);
            B(t,.31f,.87f,-.94f,.02f,.21f,.25f,Ink);
            B(t,.31f,.87f,-.72f,.02f,.07f,.095f,Cream);
            Disc(t,new(.18f,.81f,-.33f),.19f,.18f,Red);
            B(t,.18f,.97175f,-.33f,.02f,.1435f,.02f,Teal);
            for(int i=0;i<5;i++)
            {
                float a=(i+.5f)*1.256637f;
                Ball(t,new(.18f,1.14f+.061f*Mathf.Cos(a),-.33f+.061f*Mathf.Sin(a)),new(.06f,.071f,.071f),Gold);
            }
            Ball(t,new(.209f,1.14f,-.33f),new(.072f,.08f,.08f),Red);

            B(t,5.6f,.4f,-4.41f,1.22f,.54f,.18f,Cream,true);
            for(int i=0;i<8;i++) B(t,5.11f+i*.14f,.4f,-4.3f,.08f,.54f,.04f,0xE0BB91);
            r.Board=At(t,"Skor",4.32f,1.63f,4.5f);
            B(r.Board,0,0,-.04f,1.58f,1.13f,.08f,Oak);
            B(r.Board,0,0,-.085f,1.46f,1.01f,.01f,Ink);
            Label(r.Board,"SKOR",.3f,.19f);
            Label(r.Board,"0   |   0",-.12f,.24f);
            var clock=At(t,"Saat",3.8f,1.8f,-4.5f,180);
            Disc(clock,new(0,0,-.04f),.54f,.08f,Cream).localRotation=Quaternion.Euler(90,0,0);
            B(clock,0,.1f,-.09f,.024f,.2f,.02f,Ink);
            B(clock,.08f,-.015f,-.09f,.16f,.03f,.02f,Red);
            for(int i=0;i<3;i++)
            {
                var f=At(t,"Karikatür",7.8f,1.93f,2.4f-i*2.4f,90);
                B(f,0,0,-.025f,.82f,.84f,.05f,Dark);
                B(f,0,0,-.055f,.74f,.76f,.01f,Cream);
                void Mark(float x,float y,float w,float h,int c,float angle=0,int layer=0)
                {
                    B(f,x,y,-.065f-.01f*layer,w,h,.01f,c).localRotation=Quaternion.Euler(0,0,angle);
                }
                if(i==0)
                {
                    Mark(0,.05f,.38f,.28f,Gold);
                    foreach(int s in new[]{-1,1})
                    {
                        Mark(s*.12f,.22f,.1f,.1f,Gold,45,1);
                        Mark(s*.08f,.07f,.035f,.065f,Ink,0,1);
                    }
                    Mark(0,-.17f,.085f,.16f,Red,0,1);
                    Mark(0,-.1f,.075f,.075f,Ink,45,2);
                }
                else if(i==1)
                {
                    Mark(0,0,.41f,.33f,Teal);
                    Mark(0,.19f,.32f,.05f,Ink);
                    Mark(0,.245f,.08f,.06f,Red);
                    Mark(-.25f,.07f,.09f,.24f,Red,35,1);
                    Mark(.25f,0,.16f,.22f,Red,0,1);
                    Mark(.25f,0,.09f,.14f,Cream,0,2);
                    Mark(-.25f,-.26f,.1f,.08f,Red);
                }
                else
                {
                    Mark(0,.225f,.55f,.09f,Red);
                    Mark(0,.3f,.31f,.06f,Red);
                    Mark(0,.06f,.025f,.24f,Ink);
                    Mark(-.13f,-.13f,.25f,.25f,Oak,45);
                    Mark(-.13f,-.13f,.13f,.13f,Cream,45,1);
                    Mark(-.02f,-.08f,.13f,.03f,Ink,35,1);
                    Mark(.025f,-.04f,.04f,.05f,Ink,0,2);
                }
            }
        }

        static void Label(Transform p,string value,float y,float size)
        {
            var m=At(p,value,0,y,-.095f).gameObject.AddComponent<TextMesh>();
            m.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            m.GetComponent<MeshRenderer>().sharedMaterial=TableText(m.font);
            m.anchor=TextAnchor.MiddleCenter;
            m.fontSize=64;
            m.characterSize=size*10/64;
            m.text=value;
        }
    }
}



