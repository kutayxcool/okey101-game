using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    internal static class HouseRoom
    {
        internal const int Wood = 0x684331, Trim = 0xa38b65, Iron = 0x393636, Bone = 0xd1c6a6;
        const int Paint2 = 0xf1ebdc; // tamirattan sonraki süpürgelik ve kartonpiyer
        static Material paper, parquet, lino, cloth, rug;
        static Texture wallpaper, plaster;
        static HouseLayout made; // kurulmakta olan daire
        internal static Material Upholstery => cloth;
        internal static Material Rug => rug;

        internal static Transform Group(Transform p,string name,Vector3 pos,float yaw = 0)
        {
            var t = Root(p,name,pos);
            t.localRotation = Quaternion.Euler(0,yaw,0);
            return t;
        }

        internal static Transform Solid(Transform p,Vector3 pos,Vector3 size,int color,Material mat = null)
        {
            var t = Block(p,pos,size,mat,color);
            t.GetComponent<Collider>().enabled = true;
            return t;
        }

        internal static Transform Line(Transform p,Vector3 a,Vector3 b,float width,int color)
        {
            var t = Box(p,(a+b)/2,new(width,width,Vector3.Distance(a,b)),color);
            t.localRotation = Quaternion.LookRotation(b-a,Mathf.Abs((b-a).normalized.y) > .99f ? Vector3.right : Vector3.up);
            return t;
        }

        internal static Light Lamp(Transform p,Vector3 pos,float power,Color color,float range = 5.6f)
        {
            var light = Root(p,"Işık",pos).gameObject.AddLight();
            light.type = LightType.Point;
            light.range = range;
            light.color = color;
            light.intensity = power;
            return light;
        }

        enum Pattern { Flowers, Oak, Tiles, Fabric, Carpet }
        static Material Surface(Pattern style)
        {
            const int n = 256;
            var tex = new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Repeat};
            for (int y=0;y<n;y++)
            for (int x=0;x<n;x++)
            {
                float u=x/256f, v=y/256f;
                float noise = Mathf.PerlinNoise(6*u,6*v);
                float grain = Mathf.PerlinNoise(120*u,120*v);
                float fade = .64f+.38f*noise+.18f*grain;
                Color c;
                if (style == Pattern.Flowers)
                {
                    c = new Color(.79f,.72f,.56f);
                    float dx = x%32-16+4*Mathf.Sin(y*.098175f), dy = y%64-32;
                    float r = Mathf.Sqrt(dx*dx+dy*dy);
                    if (r<6+3*Mathf.Cos(5*Mathf.Atan2(dy,dx)) || Mathf.Abs(dx)<.9f)
                        c = new Color(.57f,.51f,.36f);
                    if (noise+.1f*grain > .78f) fade *= .72f;
                    if (Mathf.Abs(v-.5f) > .55f-.19f*noise && grain+noise>1.04f) fade *= .43f;
                }
                else if (style == Pattern.Oak)
                {
                    c = new Color(.49f,.32f,.21f);
                    fade *= .72f+.5f*Mathf.PerlinNoise(3*u,65*v);
                    if (y%20==0 || (x+y/20*43)%128==0) fade *= .38f;
                }
                else if (style == Pattern.Tiles)
                {
                    c = (x/32+y/32)%2==0 ? new Color(.74f,.66f,.45f) : new Color(.42f,.43f,.32f);
                    if (x%32==0 || y%32==0 || Mathf.Abs(x-84-25*noise-5*grain)<.65f && y<104) fade *= .44f;
                }
                else
                {
                    c = new Color(.55f,.47f,.30f);
                    if ((x+y)%4==0) fade *= .7f;
                    if (style==Pattern.Carpet)
                    {
                        float edge = Mathf.Min(Mathf.Min(x,255-x),Mathf.Min(y,255-y));
                        float diamond = Mathf.Abs(u-.5f)+Mathf.Abs(v-.5f);
                        c = new Color(.53f,.19f,.14f);
                        if (edge<24 || diamond<.33f) c = new Color(.19f,.28f,.27f);
                        if (edge%19<2 && edge<25 || diamond%.12f<.014f || (edge<22 && (x+y)%16<4))
                            c = new Color(.81f,.62f,.37f);
                    }
                }
                c *= fade;
                c.a=1;
                tex.SetPixel(x,y,c);
            }
            var tone = tex.GetPixels();
            tex.Apply(true,true);
            var m = new Material(Bootstrap.Current.lit);
            m.SetTexture("_BaseMap",tex);
            m.SetColor("_BaseColor",Color.white);
            m.SetFloat("_Smoothness",.15f);
            // Kabartma: tahtanın derzi, halının ilmeği, karonun arası; duvar kâğıdında yalnız hafif bir baskı izi.
            Relief.Emboss(m,tone,n,style switch { Pattern.Flowers => .5f, Pattern.Oak => 2.4f, Pattern.Tiles => 2.0f, Pattern.Carpet => 2.2f, _ => 2.6f });
            return m;
        }

        static void Materials()
        {
            if (paper) return;
            paper = Surface(Pattern.Flowers);
            wallpaper = paper.GetTexture("_BaseMap");
            lino = Surface(Pattern.Tiles);
            cloth = Surface(Pattern.Fabric);
            rug = Surface(Pattern.Carpet);
            parquet = Surface(Pattern.Oak);
            parquet.SetTextureScale("_BaseMap",new Vector2(3,2));
        }

        // Duvar kâğıdı sökülüp duvarlar kırık beyaza boyanır.
        static void Repaint(bool done)
        {
            if (done && !plaster)
            {
                var tex = new Texture2D(128,128,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Repeat};
                for (int y=0;y<128;y++)
                for (int x=0;x<128;x++)
                    tex.SetPixel(x,y,new Color(.86f,.80f,.68f)*(.965f+.035f*Mathf.PerlinNoise(x*.21f,y*.21f)+.02f*Mathf.PerlinNoise(x*.9f,y*.9f)));
                tex.Apply(true,true);
                plaster=tex;
            }
            paper.SetTexture("_BaseMap",done ? plaster : wallpaper);
            paper.SetFloat("_BumpScale",done ? 0 : 1);
        }

        public static HouseLayout Build(Transform root)
        {
            Materials();
            Repaint(false);
            var d = made = new HouseLayout { CeilingRoot = Root(root,"Tavan") };
            d.Goods.Add((CareerGoods.Walls,Repaint));
            var stain = d.Worn(CareerGoods.Walls,Root(d.CeilingRoot,"Tavan lekesi"));
            d.Fresh(CareerGoods.Walls,Box(d.CeilingRoot,new(0,2.697f,0),new(11.9f,.006f,8.9f),0xeee8da));
            d.Grounds.Add(Solid(root,new(-2.4f,-.06f,-2.1f),new(7.2f,.12f,4.8f),Wood,parquet).GetComponent<Renderer>());
            d.Grounds.Add(Solid(root,new(3.6f,-.06f,-2.1f),new(4.8f,.12f,4.8f),Wood,lino).GetComponent<Renderer>());
            d.Grounds.Add(Solid(root,new(0,-.06f,2.4f),new(12,.12f,4.2f),Wood,parquet).GetComponent<Renderer>());
            Solid(d.CeilingRoot,new(0,2.76f,0),new(12,.12f,9),0xbab093);
            var rand = new System.Random(41);
            // Adjacent strips trace a single irregular tide mark on the plaster.
            for (int i=-22;i<=22;i++)
            {
                float u=i/23f;
                float width=Mathf.Sqrt(1-u*u)*(.99f+.19f*Mathf.PerlinNoise(i*.23f+6,4));
                float x=-2.55f+.075f*Mathf.Sin(i*.39f);
                float z=-2.5f+i*.02f;
                Box(stain,new(x,2.696f,z),new(width,.002f,.02f),0x51483e);
                if (Mathf.Abs(i)<21)
                    Box(stain,new(x,2.694f,z),new(width-.104f,.002f,.02f),0x74695a);
            }
            Line(stain,new(-2,2.697f,-2),new(-1,2.697f,-3),.009f,Iron);
            Line(stain,new(-1,2.697f,-3),new(.4f,2.697f,-3.3f),.009f,Iron);

            // All wall intervals use local X. A -90 degree rotation maps X to world Z.
            var south = Root(root,"Güney",new(0,0,-4.5f));
            var north = Root(root,"Kuzey",new(0,0,4.5f));
            var hall = Root(root,"Hol",new(0,0,.3f));
            var rooms = Root(root,"Odalar",new(0,0,1.5f));
            var divide = Group(root,"Bölme",new(1.2f,0,0),-90);
            // Batı duvarı sokağa bakar: koridorun ucunda dış kapı (z .40–1.40).
            var west = Group(root,"Batı",new(-6,0,0),-90);
            Wall(west,-4.5f,.4f); Frame(west,.4f,1.4f); Wall(west,1.4f,4.5f);
            // Doğu duvarında, koridorun öbür ucunda arka odanın kapısı.
            var east = Group(root,"Doğu",new(6,0,0),-90);
            Wall(east,-4.5f,.4f); Frame(east,.4f,1.4f); Wall(east,1.4f,4.5f);
            Wall(Group(root,"Ara",Vector3.zero,-90),1.5f,4.5f);
            Wall(divide,-4.5f,-1.7f); Frame(divide,-1.7f,-.7f); Wall(divide,-.7f,.3f);
            Wall(hall,-6,-2.6f); Frame(hall,-2.6f,-1.3f); Wall(hall,-1.3f,3.6f);
            Frame(hall,3.6f,4.5f); Wall(hall,4.5f,6);
            Wall(rooms,-6,-1.6f); Frame(rooms,-1.6f,-.7f); Wall(rooms,-.7f,1);
            Frame(rooms,1,1.9f); Wall(rooms,1.9f,6);
            Door(rooms,d,-.73f,false); Door(rooms,d,1.03f,true);
            FrontDoor(root,d);
            Wall(south,-6,-4.6f); Wall(south,-2.6f,3); Wall(south,4.4f,6);
            Wall(north,-6,-4.2f); Wall(north,-2.6f,2.4f); Wall(north,3.8f,6);
            Window(south,-3.6f,2,0); Window(south,3.7f,1.4f,1);
            Window(north,-3.4f,1.6f,2); Window(north,3.1f,1.4f,3);
            Damage(south,-5.27f,0,rand);
            Damage(north,4.83f,180,rand);
            Damage(north,-1.76f,180,rand);
            Damage(hall,2.14f,180,rand);
            Damage(hall,-4.22f,0,rand);
            d.WindowLight=Lighting(root,d.CeilingRoot);
            HouseFurniture.Build(root,d);
            HouseClutter.Build(root,d);
            StreetBuilder.Build(root,d);
            BackRoom.Build(root,d);
            return d;
        }

        static void Damage(Transform wall,float x,float yaw,System.Random random)
        {
            var patch=made.Worn(CareerGoods.Walls,Group(wall,"Rutubet",new(x,0,0),yaw));
            float Next() => (float)random.NextDouble();
            for (int i=0;i<19;i++)
            {
                float w=.045f+Next()*.23f;
                Ball(patch,new(Next()*.82f-.41f,2.6f-Next()*.22f,.059f),
                    new(w,w*1.42f,.007f),i%3==0 ? 0x46472e : 0x64573d);
            }
            for (int i=0;i<5;i++)
            {
                float h=.18f+Next()*.43f;
                float u=i*.056f-.13f;
                Box(patch,new(u,2.31f-h/2,.062f),new(.057f,h,.003f),0x8a795e);
                Box(patch,new(u,2.31f-h+.076f,.094f),new(.055f,.166f,.004f),0xcbb892)
                    .localEulerAngles=new(23,0,0);
            }
        }

        static void Wall(Transform p,float a,float b,float bottom=0,float top=2.7f)
        {
            int count = Mathf.CeilToInt((b-a)/2.75f);
            float w=(b-a)/count;
            for (int i=0;i<count;i++)
                Solid(p,new(a+w*(i+.5f),(top+bottom)/2,0),new(w,top-bottom,.12f),Bone,paper);
            if (bottom==0)
            {
                Box(p,new((a+b)/2,.05f,0),new(b-a,.1f,.15f),Wood);
                made.Fresh(CareerGoods.Walls,Box(p,new((a+b)/2,.065f,0),new(b-a,.13f,.158f),Paint2));
            }
            if (top>2.6f) made.Fresh(CareerGoods.Walls,Box(p,new((a+b)/2,2.665f,0),new(b-a,.07f,.17f),Paint2));
        }

        static void Frame(Transform p,float a,float b)
        {
            Wall(p,a,b,2.1f);
            foreach (float x in new[]{a,b}) Solid(p,new(x,1.05f,0),new(.052f,2.1f,.17f),Trim);
            Solid(p,new((a+b)/2,2.12f,0),new(b-a,.05f,.17f),Trim);
        }

        static void Door(Transform p,HouseLayout d,float x,bool hole)
        {
            int s=hole ? 1 : -1;
            var pivot=Group(p,"Oda kapısı",new(x,0,.03f),-s*65);
            d.RoomDoors.Add(pivot);
            d.RoomDoorOpenAngles.Add(-s*96);
            var leaf=Root(pivot,"Kanat",new(.415f*s,0,0));
            if (!hole) Solid(leaf,new(0,1.05f,0),new(.83f,2.06f,.045f),Trim);
            else
            {
                Solid(leaf,new(0,1.48f,0),new(.83f,1.2f,.045f),Trim);
                Solid(leaf,new(0,.25f,0),new(.83f,.46f,.045f),Trim);
                for (int i=-1;i<=1;i+=2)
                {
                    Solid(leaf,new(i*.28f,.68f,0),new(.27f,.4f,.045f),Trim);
                    for (int j=0;j<6;j++)
                        d.Worn(CareerGoods.Walls,Box(leaf,new(i*.12f,.51f+j*.065f,0),new(.12f,.055f,.037f),Wood)).localEulerAngles=new(0,0,j*31);
                }
                d.Fresh(CareerGoods.Walls,Solid(leaf,new(0,.68f,0),new(.83f,.42f,.046f),Trim));
            }
            Box(leaf,new(.32f*s,1,0),new(.1f,.035f,.16f),Iron);
            Box(leaf,new(0,1.52f,0),new(.61f,.81f,.052f),0x917451);
        }

        // Apartman dairesinin eski dış kapısı: içeri, koridora doğru açılır.
        // Menteşe tarafı z=.44; kapı grubu dünya +X'e (içeri) bakar ki kapı yerel +Z'ye açılsın.
        static void FrontDoor(Transform root,HouseLayout d)
        {
            var frame=Group(root,"Dış kapı",new(-6.02f,0,.44f),90);
            var pivot=Root(frame,"Menteşe");
            d.RoomDoors.Add(pivot);
            d.RoomDoorOpenAngles.Add(92);
            var leaf=Root(pivot,"Kanat",new(-.47f,0,0));
            Solid(leaf,new(0,1.04f,0),new(.94f,2.06f,.05f),0x5b3a24);
            for (int i=0;i<2;i++)
            {
                Box(leaf,new(0,.6f+i*.92f,.03f),new(.7f,.7f,.012f),0x4e3220);
                Box(leaf,new(0,.6f+i*.92f,-.03f),new(.7f,.7f,.012f),0x4e3220);
            }
            Box(leaf,new(-.38f,1.02f,.05f),new(.12f,.035f,.05f),0xb89a50);
            Box(leaf,new(-.38f,1.02f,-.05f),new(.12f,.035f,.05f),0xb89a50);
            Disc(leaf,new(0,1.5f,-.03f),.03f,.012f,0xb89a50).localEulerAngles=new(90,0,0); // dürbün
            Box(leaf,new(0,1.72f,-.032f),new(.2f,.08f,.005f),0xd8d0b8); // isimlik
            Box(leaf,new(-.2f,.25f,.03f),new(.3f,.2f,.004f),0x3a2a1a); // tekme izi
            // Kapının dış yüzüne yapıştırılmış borç ihtarı.
            Box(leaf,new(.02f,1.32f,-.0395f),new(.21f,.28f,.005f),0xe8e1cc).localEulerAngles=new(0,0,4);
            Box(leaf,new(.02f,1.4f,-.0425f),new(.15f,.035f,.004f),0xa8281e).localEulerAngles=new(0,0,4);
            for (int i=0;i<4;i++) Box(leaf,new(.02f,1.34f-i*.032f,-.0425f),new(.15f-i%2*.03f,.008f,.004f),0x4a4640).localEulerAngles=new(0,0,4);
            Box(root,new(-5.99f,.008f,.9f),new(.2f,.02f,.94f),0x6e5a46); // eşik
        }

        static void Window(Transform p,float x,float w,int id)
        {
            Wall(p,x-w/2,x+w/2,0,.9f);
            Wall(p,x-w/2,x+w/2,2.2f);
            var t=Group(p,"Pencere",new(x,0,0),id<2 ? 0 : 180);
            made.Windows.Add((t,w));
            var rags=made.Worn(CareerGoods.Rug,Root(t,"Eski perde"));
            var peel=made.Worn(CareerGoods.Glass,Root(t,"Dökülen boya"));
            foreach (float h in new[]{.9f,2.2f})
                Solid(t,new(0,h,0),new(w,.07f,.21f),Bone);
            for (int i=-1;i<=1;i++)
            {
                Solid(t,new(i*w*.48f,1.55f,0),new(.056f,1.3f,.1f),Bone);
                for (int j=0;j<4;j++)
                    Box(peel,new(i*w*.48f,1.03f+j*.31f,.051f),new(.032f,.087f,.003f),Trim);
                if (i==0) continue;
                var pane=Root(t,"Cam",new(i*w*.24f,1.55f,0));
                if (id==3 && i==1)
                {
                    var boards=made.Worn(CareerGoods.Glass,Root(pane,"Tahta"));
                    Box(boards,Vector3.zero,new(w*.46f,1.24f,.023f),0x896340);
                    if (Bootstrap.Current.glass)
                        made.Fresh(CareerGoods.Glass,Block(pane,Vector3.zero,new(w*.46f,1.24f,.008f),Bootstrap.Current.glass,0x293246));
                    for (int k=-1;k<=1;k+=2)
                        Box(boards,new(0,k*.42f,.021f),new(w*.51f,.065f,.01f),Bone).localEulerAngles=new(0,0,k*12);
                }
                else if (Bootstrap.Current.glass)
                    Block(pane,Vector3.zero,new(w*.46f,1.24f,.008f),Bootstrap.Current.glass,0x293246);
                else
                {
                    // Keep a clear sightline to the skyline even without transparent glass.
                    for (int j=-1;j<=1;j+=2)
                        Box(pane,new(j*w*.21f,0,0),new(.021f,1.24f,.008f),0x293246);
                }
                if (id==0 && i==-1)
                    for (int j=0;j<5;j++)
                        Line(peel,new(i*w*.24f,1.55f,.012f),new(i*w*.24f+.35f*Mathf.Sin(5*j),1.55f+.48f*Mathf.Cos(5*j),.012f),.006f,Iron);
                for (int k=0;k<6;k++)
                {
                    float h=1.65f-.09f*((k+id)%3)-(k==4 ? .41f : 0);
                    Box(rags,new(i*(w*.55f-k*.063f),2.34f-h/2,.145f+k%2*.03f),new(.084f,h,.048f),
                        k%2==0 ? 0x947963 : 0xb69878).localEulerAngles=new(0,0,i*4);
                }
            }
            Line(rags,new(-w*.63f,2.4f,.15f),new(w*.63f,2.32f,.15f),.028f,Wood);
            if (id!=0) return;
            Solid(t,new(0,.44f,.14f),new(1.51f,.58f,.13f),Trim);
            for (int j=-9;j<=9;j++)
                Box(t,new(j*.078f,.44f,.21f),new(.058f,.6f,.075f),j%4==0 ? 0x915031 : 0xb39e82);
        }

        static Light Lighting(Transform root,Transform ceiling)
        {
            var warm=new Color(1,.78f,.5f);
            void Bulb(float x,float z,float power,bool shadow=false)
            {
                var p=Root(ceiling,"Ampul",new(x,2.7f,z));
                Disc(p,new(0,-.17f,0),.012f,.34f,Iron);
                Disc(p,new(0,-.35f,0),.076f,.086f,Wood);
                var glow=Ball(p,new(0,-.43f,0),new(.106f,.13f,.106f),power>0 ? 0xffdda0 : Trim,power>0);
                made.Bulbs.Add(p);
                if (power<=0)
                {
                    // Yanık ampul: tesisat yenilenince bu oda da aydınlanır.
                    made.Worn(CareerGoods.Wiring,glow);
                    made.Fresh(CareerGoods.Wiring,Ball(p,new(0,-.43f,0),new(.106f,.13f,.106f),0xffdda0,true));
                    made.Fresh(CareerGoods.Wiring,Lamp(root,new(x,2.16f,z),1.7f,warm).transform);
                }
                if (power>0)
                {
                    var l=Lamp(root,new(x,2.16f,z),power,warm);
                    if (shadow) l.shadows=LightShadows.Soft;
                }
            }
            Bulb(-3,-2,1.85f,true);
            Bulb(0,.92f,1.5f);
            for (int side=-1;side<=1;side+=2)
                Lamp(root,new(4.23f*side,2.29f,.91f),.91f,warm,3.9f);
            Bulb(-2.8f,3,1.6f);
            Bulb(3,3,0);
            var window=Lamp(root,new(-3.6f,1.55f,-5.2f),1.5f,new Color(1,.62f,.34f));
            Box(ceiling,new(3.6f,2.63f,-2),new(1.32f,.11f,.22f),Iron);
            var tube=Box(ceiling,new(3.6f,2.55f,-2),new(1.22f,.06f,.12f),0xe8ffe7,true);
            var light=Lamp(root,new(3.6f,2.39f,-2),2,new Color(.86f,1,.9f));
            var flicker=light.gameObject.AddComponent<HouseFlicker>();
            flicker.Tube=tube;
            made.Goods.Add((CareerGoods.Wiring,own =>
            {
                flicker.enabled=!own;
                tube.gameObject.SetActive(true);
                light.intensity=own ? 2.7f : 2;
                light.color=own ? new Color(1,.97f,.9f) : new Color(.86f,1,.9f);
            }));
            return window;
        }
    }

    internal sealed class HouseFlicker : MonoBehaviour
    {
        internal Transform Tube;
        internal float Power=2;
        Light source;
        void Awake() => source=GetComponent<Light>();
        void Update()
        {
            float t=Time.time%11.3f;
            bool dim=t<.06f || t>.14f && t<.19f;
            source.intensity=dim ? Power*.22f : Power;
            if (Tube && Tube.gameObject.activeSelf==dim) Tube.gameObject.SetActive(!dim);
        }
    }
}
