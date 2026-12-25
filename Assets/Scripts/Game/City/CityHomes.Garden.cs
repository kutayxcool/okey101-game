using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    internal static partial class CityHomes
    {
        // İki evde de ölçüler bitmiş yüzlerden alınır.
        sealed class HomeSite
        {
            public readonly Transform g;
            public readonly double top;
            public const int oak=0x764732, ink=0x242731, milk=0xfff4df, gold=0xc79951, leaf=0x387653;
            public HomeSite(Transform root,double ceiling) { g=root; top=ceiling; }
            public static Vector3 V(double x,double y,double z) => P((float)x,(float)y,(float)z);
            public Transform B(double x,double y,double z,double w,double h,double d,int c,bool solid=false,Material m=null)
            {
                var p=V(x,y,z);
                var s=V(w,h,d);
                if(solid) Blocker(g,p,s);
                return m ? Block(g,p,s,m,c) : Box(g,p,s,c);
            }
            public void Glass(double x,double y,double z,double w,double h,double d)
                => B(x,y,z,w,h,d,ink,true,Bootstrap.Current.glass);
            public void Orb(double x,double y,double z,double w,double h,double d,int c,bool glow=false)
                => Ball(g,V(x,y,z),V(w,h,d),c,glow);
            public void D(double x,double y,double z,double w,double h,int c)
                => Disc(g,V(x,y,z),(float)w,(float)h,c);
            public void Pad(double a,double b,double l,double u,double y,Material m)
                => Floor(g,(float)a,(float)b,(float)l,(float)u,(float)y,(float)y,m,2,"Döşeme");
            public void LightAt(Transform t,double x,double z)
            {
                Pendant(g,V(x,top,z),.32f,gold);
                Lamp(t,V(x,top-.51,z),5,Rgb(0xffe8ca),8);
            }

            // Ön ve arka yüzde eksen X, yanlarda Z. Sıfır kotlu açıklık kapıdır.
            public void Face(bool front,double at,double a,double b,int outward,
                             params (double l,double u,double low,double high)[] holes)
            {
                var cuts=new (float,float,float,float)[holes.Length];
                for(int i=0;i<holes.Length;i++)
                {
                    var (l,u,lo,hi)=holes[i];
                    cuts[i]=((float)l,(float)u,(float)System.Math.Max(lo,.24),(float)hi);
                }
                void Layer(double offset,double thick,Material m)
                    => PlaceKit.Wall(g,front,(float)(at+offset),(float)a,(float)b,.24f,(float)top,
                                     (float)thick,m,2,"Duvar",cuts);
                if(outward==0) Layer(0,.2,Paint(0xefe5d4));
                else
                {
                    Layer(outward*.02,.16,Clean(0xf6efe0));
                    Layer(-outward*.08,.04,Paint(0xf4eada));
                }
                void Strip(double l,double u,double y,double h,double offset,double d,int c,Material m=null)
                {
                    if(u<=l) return;
                    double mid=(l+u)/2, p=at+offset;
                    B(front?mid:p,y,front?p:mid,front?u-l:d,h,front?d:u-l,c,m!=null,m);
                }
                void Base(double l,double u)
                {
                    foreach(int s in new[]{-1,1})
                        if(s!=outward) Strip(l,u,.295,.11,s*.111,.022,0xb99977);
                }
                double start=a;
                foreach(var (l,u,lo,hi) in holes)
                {
                    if(lo<=.24) { Base(start,l); start=u; }
                    if(lo==0)
                    {
                        foreach(int s in new[]{-1,1})
                        {
                            Strip(l-.08,l,(hi+.24)/2,hi-.24,s*.122,.044,oak);
                            Strip(u,u+.08,(hi+.24)/2,hi-.24,s*.122,.044,oak);
                            Strip(l-.08,u+.08,hi+.045,.09,s*.122,.044,oak);
                        }
                        continue;
                    }
                    int n=Mathf.CeilToInt((float)((u-l)/1.42));
                    double step=(u-l)/n;
                    foreach(double y in new[]{lo+.03,hi-.03}) Strip(l,u,y,.06,0,.15,ink);
                    for(int i=0;i<=n;i++)
                    {
                        double p=l+i*step;
                        Strip(System.Math.Max(l,p-.03),System.Math.Min(u,p+.03),(lo+hi)/2,hi-lo-.12,0,.12,ink);
                        if(i<n) Strip(p+.03,p+step-.03,(lo+hi)/2,hi-lo-.12,0,.032,ink,Bootstrap.Current.glass);
                    }
                }
                Base(start,b);
            }

            public void RugAt(double x,double z,double w,double d,int c)
            {
                B(x,.248,z,w,.016,d,c);
                B(x,.26,z,w-.16,.008,d-.16,0xe9c994);
                B(x,.268,z,w-.23,.008,d-.23,c);
                for(int i=-2;i<=2;i++)
                    GroupDiamond(x+i*w*.15);
                void GroupDiamond(double px)
                {
                    var t=Group(g,"Baklava",V(px,.276,z),45);
                    Box(t,Vector3.zero,V(.27,.008,.27),0xe1c190);
                }
            }

            public void Sofa(double x,double z,float yaw,int c,bool corner=false)
            {
                var t=Group(g,"Kanepe",V(x,.24,z),yaw);
                Solid(t,V(0,.21,0),V(2.82,.42,.94),c);
                Solid(t,V(0,.69,-.36),V(2.82,.54,.22),c);
                for(int i=-1;i<=1;i++)
                {
                    bool end=corner && i==1;
                    if(end) Solid(t,V(.81,.21,.92),V(.8,.42,.9),c);
                    Box(t,V(.81*i,.49,end?.56:.11),V(.8,.14,end?1.62:.72),0xffefd4);
                    Ball(t,V(.81*i,.755,-.145),V(.78,.39,.21),c);
                }
                foreach(int s in new[]{-1,1})
                {
                    Box(t,V(s*1.315,.58,.11),V(.19,.32,.72),c);
                    Ball(t,V(s*1.02,.76,.13),V(.37,.4,.32),s<0?0xbe7049:0x488483);
                }
            }

            public void Bed(double wall,double z,bool grand)
            {
                double x=wall+1.48;
                B(wall+.15,1,z,.22,1.52,2.48,oak,true,grand?Velvet:Planks);
                for(int i=-4;i<=4;i++) Orb(wall+.26,1.38,z+i*.25,.036,.038,.038,gold);
                B(x,.445,z,2.4,.41,2.24,oak,true);
                B(x,.79,z,2.36,.28,2.2,milk,true);
                B(x+.34,.99,z,1.72,.12,2.26,grand?0x365369:0x749486);
                B(x+.88,1.075,z,.36,.05,2.28,0xd59963);
                foreach(int s in new[]{-1,1})
                    Orb(x-.83,1.05,z+s*.54,.56,.24,.95,milk);
            }

            public void Cabinet(double x,double z,double w,double h,double d,int n,int c,int dir=1)
            {
                B(x,.24+h/2,z,w,h,d,c,true);
                double face=z+dir*d/2;
                for(int i=0;i<n;i++)
                {
                    double p=x-w/2+(i+.5)*w/n;
                    B(p,.24+h/2,face+dir*.018,w/n-.018,h-.06,.036,c);
                    B(p,.24+h*.65,face+dir*.053,.15,.025,.034,gold);
                }
            }

            public void Dining(double x,double z,int pairs)
            {
                double w=pairs==2?1.36:3.08;
                B(x,.965,z,w,.09,.88,oak,true,Planks);
                foreach(int s in new[]{-1,1})
                {
                    foreach(int k in new[]{-1,1}) B(x+s*(w/2-.1),.58,z+k*.34,.09,.68,.09,oak,true);
                    for(int i=0;i<pairs;i++)
                    {
                        double px=x+w*((i+.5)/pairs-.5);
                        Thonet(g,V(px,.24,z+s*.67),s<0?0:180);
                        Blocker(g,V(px,.55,z+s*.67),V(.42,.62,.45));
                        D(px,1.021,z+s*.25,.28,.022,milk);
                        D(px,1.037,z+s*.25,.21,.01,0xaccac4);
                    }
                }
            }

            public void Basin(double x,double z)
            {
                B(x,1.125,z,.63,.13,.4,milk);
                B(x,1.195,z,.51,.01,.29,0xb1d7da);
                D(x,1.2,z-.27,.042,.28,0xa1abb4);
                B(x,1.36,z-.18,.042,.04,.22,0xa1abb4);
                B(x,1.88,z-.393,.78,.92,.054,gold);
                B(x,1.88,z-.361,.71,.85,.01,ink,false,Finish(0xacc6d2,.95f,.6f));
            }

            public void Tub(double x,double z,double w,double d)
            {
                foreach(int s in new[]{-1,1})
                    foreach(int k in new[]{-1,1}) D(x+s*w*.31,.32,z+k*d*.3,.12,.16,gold);
                B(x,.475,z,w,.15,d,milk);
                B(x,.555,z,w-.2,.01,d-.2,0x88d1d6);
                foreach(int s in new[]{-1,1})
                {
                    B(x,.72,z+s*(d-.1)/2,w,.34,.1,milk);
                    B(x+s*(w-.1)/2,.72,z,.1,.34,d-.2,milk);
                }
                Blocker(g,V(x,.565,z),V(w,.65,d));
            }
        }

        static void Garden(Transform g,Transform night,Transform lit,System.Random r)
        {
            var h=new HomeSite(g,3);
            const int wood=0x583627, white=0xfffaec, iron=0x283039, blue=0x193954, stone=0xaa9984;
            var grass=Plaster(0x72a756);
            h.Pad(-11,11,-20,-17.6,.12,grass);
            h.Pad(-11,-10.4,-17.6,0,.12,grass);
            h.Pad(-10.4,-.8,-5.8,0,.12,grass);
            h.Pad(-.8,.8,-5.8,0,.12,Pavers);
            h.Pad(.8,4.6,-5.8,0,.12,grass);
            h.Pad(4.6,5.4,-17.6,0,.12,grass);
            h.Pad(5.4,10.4,-12,0,.12,Pavers);
            h.Pad(5.4,10.4,-17.6,-12,.12,grass);
            h.Pad(10.4,11,-17.6,0,.12,grass);
            foreach(int s in new[]{-1,1})
            {
                h.B(s*10.9,1.12,-10,.2,2,20,stone,true);
                h.D(s*1.36,.66,-1.22,.09,1.08,iron);
                h.Orb(s*1.36,1.35,-1.22,.3,.3,.3,white,true);
                Lamp(night,HomeSite.V(s*1.36,1.55,-1.22),2.4f,Rgb(0xffda99),5);
                for(int i=-3;i<=3;i++)
                {
                    double x=s*3.65+i*.36,z=-1.56+r.NextDouble()*.34;
                    h.Orb(x,.48,z,.54,.72,.62,0x256545);
                    for(int j=-1;j<=1;j++) h.Orb(x+j*.127,.82-j*j*.06,z,.14,.15,.16,j==0?0xff8990:0xbc2745);
                }
            }
            foreach(var (a,b) in new[]{(-10.8,-1.1),(1.1,5.4),(10.4,10.8)})
            {
                double w=b-a,x=(a+b)/2;
                h.B(x,.32,-.3,w,.4,.32,stone,true);
                h.B(x,.55,-.3,w,.06,.37,white);
                for(double p=a+.1;p<b-.06;p+=.19)
                {
                    h.B(p,1,-.3,.03,.84,.03,iron);
                    h.Orb(p,1.47,-.3,.066,.1,.066,iron);
                }
                foreach(double y in new[]{.69,1.3}) h.B(x,y,-.34,w,.044,.05,iron);
                Blocker(g,HomeSite.V(x,1,-.3),HomeSite.V(w,.94,.1));
            }

            // Sarkık kanvas ve askı ipleri.
            foreach(int s in new[]{-1,1})
            {
                h.B(-7.5+s*2,1.02,-2.8,.16,1.8,.16,wood,true);
                for(int j=-3;j<=3;j++)
                    Line(g,HomeSite.V(-7.5+s*1.92,1.68,-2.8),HomeSite.V(-7.5+s*1.46,1.28,-2.8+j*.13),.018f,white);
            }
            for(int j=-3;j<=3;j++)
                for(int i=-8;i<8;i++)
                {
                    Vector3 Point(int k)=>HomeSite.V(-7.5+1.46*k/8,.68+.6*k*k/64,-2.8+j*.13);
                    Line(g,Point(i),Point(i+1),.124f,j%2==0?white:0xca5c42);
                }
            Blocker(g,HomeSite.V(-7.5,.77,-2.8),HomeSite.V(3,.74,.9));

            // Garajın arka duvarına asılı takım ve raf.
            foreach(double x in new[]{5.3,10.5})
                h.B(x,1.46,-9.4,.2,2.68,6,white,true);
            h.B(7.9,1.46,-12.5,5.4,2.68,.2,white,true);
            Slant(g,5.12f,10.68f,-12.6f,2.8f,-6.4f,3.11f,.14f,Siding);
            foreach(double x in new[]{5.3,10.5})
                {
                    var wedge=Group(g,"Garaj alınlığı",HomeSite.V(x-.1,2.8,-12.6));
                    wedge.localRotation=Quaternion.Euler(0,0,-90);
                    Put(wedge,"Eğim",Prism(new Vector2[]{new(0,0),new(0,6.2f),new(-.31f,6.2f)},.2f),Paint(wood));
                }
            h.B(6.8,1.68,-12.35,2.12,1.05,.1,wood);
            for(int i=0;i<6;i++)
            {
                double x=6+i*.32;
                h.B(x,1.63,-12.26,.065,.52,.08,i%2==0?iron:0xd96338);
                h.B(x,1.95,-12.26,.2,.12,.08,stone);
            }
            foreach(double y in new[]{.68,1.32,1.96})
            {
                h.B(9.15,y,-12.21,1.95,.08,.38,wood,true);
                for(int i=0;i<4;i++) h.D(8.5+i*.42,y+.2,-12.2,.23,.32,i%2==0?blue:stone);
            }

            // Tek eşik, kesintisiz salon ve mutfak.
            h.Pad(-10.4,-3.7,-17.6,-11.9,.24,Tiles(0xf4f1e8, 0x8fb4c8));
            h.Pad(-10.4,-3.7,-11.9,-5.8,.24,Planks);
            h.Pad(-3.7,4.6,-17.6,-5.8,.24,Planks);
            h.Face(true,-5.9,-10.4,4.6,1,(-9.3,-5,.88,2.62),(-2.85,-1.15,.86,2.56),(-.6,.6,0,2.54),(1.15,3.9,.86,2.56));
            h.Face(true,-17.5,-10.4,4.6,-1,(-9.6,-7.6,1.87,2.65),(-2.8,-.7,1.42,2.55));
            h.Face(false,-10.3,-17.4,-6,-1);
            h.Face(false,4.5,-17.4,-6,1,(-15.55,-13.38,1,2.5));
            h.Face(false,-3.7,-17.4,-6,0,(-14.6,-13.6,0,2.48),(-8.4,-7.4,0,2.48));
            h.Face(true,-11.9,-10.2,-3.8,0);
            h.B(-2.9,3.1,-11.7,15,.2,11.8,white,true);
            h.B(-2.9,4.56,-11.8,15,2.72,11.6,white,true,Clean(0xf6efe0));
            // Yalnız üst cephenin pencereleri derin nişlere açılır.
            for(int i=0;i<5;i++)
            {
                double x=-8.9+3*i;
                PlaceKit.Wall(g,true,-5.9f,(float)x-1.5f,(float)x+1.5f,3.2f,5.92f,.2f,Paint(white),2,
                              "Üst cephe",((float)x-1,(float)x+1,3.72f,5.38f));
                h.B(x,4.55,-5.99,2,1.66,.02,blue);
                foreach(int s in new[]{-1,1})
                {
                    h.Glass(x+s*.52,4.55,-5.89,.96,1.66,.038);
                    h.B(x+s*1.04,4.55,-5.74,.08,1.66,.12,wood);
                }
                h.B(x,4.55,-5.87,.08,1.66,.14,wood);
                h.B(x,3.675,-5.66,2.28,.09,.28,stone);
            }
            foreach(double x in new[]{-10.28,-3.7,4.48}) h.B(x,1.62,-5.74,.18,2.76,.12,wood);
            h.B(-2.9,3.1,-5.71,15.18,.2,.18,wood);
            h.B(-2.9,5.99,-11.7,15.18,.14,12.16,wood);
            foreach(var (a,b) in new[]{(-10.4,-3.0),(3.0,4.6)})
                h.B((a+b)/2,.18,-5.74,b-a,.12,.12,stone);
            foreach(double x in new[]{-10.45,4.65}) h.B(x,.37,-11.7,.1,.5,11.8,stone);
            var tiles=StreetKit.Lit(StreetKit.Tex(256,(x,y)=>{
                int u=(x+((y/64)%2)*16)%32;
                return Rgb(y%64<4||u<2?0x863b2c:u<10?0xe78758:0xbf5736);
            }));
            foreach(int s in new[]{-1,1})
            {
                float edge=-11.7f+s*6.25f;
                Slant(g,-10.72f,4.92f,Mathf.Min(edge,-11.7f),s<0?6.06f:7.76f,
                      Mathf.Max(edge,-11.7f),s<0?7.76f:6.06f,.15f,tiles);
            }
            var end=Group(g,"Çatı arası",HomeSite.V(-10.4,6.06,-11.7));
            end.localRotation=Quaternion.Euler(0,0,-90);
            Put(end,"Alın",Prism(new Vector2[]{new(0,-6.25f),new(0,6.25f),new(-1.7f,0)},15),Paint(white));
            h.B(0,.18,-5,6,.12,1.6,wood,true,Planks);
            foreach(int s in new[]{-1,1}) h.B(s*2.74,1.47,-4.43,.2,2.46,.2,wood,true);
            h.B(0,2.79,-4.98,6.1,.18,1.64,wood,false,Planks);

            h.RugAt(.89,-9.55,3.62,3.37,0x964836);
            h.Sofa(-2.38,-9.76,90,0xb17c55,true);
            h.B(4.12,.9,-9,.46,1.32,1.84,stone,true);
            h.B(4.375,.96,-9,.05,1.2,1.76,stone);
            h.B(3.86,.77,-9,.06,.97,1.34,iron);
            for(int i=-2;i<=2;i++) h.Orb(3.81,.57,-9+i*.18,.04,.37+(i%2==0?.15:0),.18,0xff8939,true);
            h.B(4,1.62,-9,.8,.12,2,wood);
            h.B(4.35,2.24,-9,.1,.97,1.46,wood);
            h.B(4.29,2.24,-9,.02,.87,1.36,iron,false,Finish(0xb5ccd0,.97f,.6f));
            h.B(4.34,1.65,-10.99,.12,1.1,1.82,iron);
            h.B(4.27,1.65,-10.99,.02,1,1.72,iron,false,Finish(0x172939,.85f));
            h.B(-3.5,1.47,-10.72,.14,2.46,1.69,wood,true);
            h.B(-3.585,1.55,-10.72,.03,2.24,1.62,wood);
            for(int i=0;i<5;i++)
            {
                double y=.41+i*.47;
                h.B(-3.27,y,-10.72,.32,.05,1.69,wood,true);
                for(int k=0;k<12;k++)
                {
                    double size=.24+.14*r.NextDouble();
                    h.B(-3.29,y+.025+size/2,-11.46+k*.134,.24,size,.12,new[]{blue,stone,0xa54536,0x527756}[k%4]);
                }
            }

            h.Cabinet(.3,-12.4,3.72,1,.78,6,blue);
            h.B(.3,1.29,-12.4,3.8,.1,.92,white,true,Marble);
            h.Cabinet(-.16,-17.04,6.64,.82,.60,10,blue);
            h.B(-.16,1.11,-17.04,6.7,.1,.72,white,true,Marble);
            h.B(1.35,1.18,-17,.86,.04,.56,iron);
            foreach(int s in new[]{-1,1})
            {
                foreach(int k in new[]{-1,1}) h.D(1.35+s*.22,1.21,-17+k*.135,.2,.02,stone);
                h.B(3.9+s*.065,1.4,-16.27,.04,.68,.08,iron);
            }
            h.B(3.9,1.29,-16.8,.84,2.1,.98,white,true,Steel);
            h.B(1.35,2.22,-17.07,1.16,.16,.66,white,false,Steel);
            h.B(1.35,2.65,-17.15,.55,.7,.4,white,false,Steel);
            h.Dining(-1.6,-14.8,2);
            h.Bed(-10.2,-9,false);
            h.RugAt(-6.21,-8.54,2,2.67,0x487472);
            h.Cabinet(-5.5,-11.42,3.18,2.65,.64,5,wood);
            h.B(-4.4,.7,-6.57,.98,.92,.6,stone,true);
            for(int i=0;i<3;i++)
            {
                h.B(-4.4,.4+i*.3,-6.888,.94,.28,.036,wood);
                h.B(-4.4,.4+i*.3,-6.928,.14,.025,.044,stone);
            }
            foreach(int s in new[]{-1,1})
            {
                h.Cabinet(-9.7,-9+s*1.65,.78,.63,.59,1,wood);
                for(int i=0;i<7;i++) h.B(-7.15+s*(1.55+i*.086),1.64,-6.12-i%2*.04,.08,2.24,.035,white);
            }
            h.B(-7.15,2.8,-6.1,4.8,.08,.2,wood);
            h.Tub(-8.89,-16.24,2.38,2);
            h.B(-9.34,.29,-12.88,1.58,.1,1.58,white,true);
            h.Glass(-9.34,1.44,-13.65,1.58,2.2,.04);
            h.Glass(-8.57,1.44,-12.39,.04,2.2,.6);
            h.B(-9.9,2.42,-12.8,.6,.04,.04,iron);
            h.D(-9.6,2.36,-12.8,.24,.08,iron);
            h.Cabinet(-5.6,-16.98,2.65,.82,.72,4,blue);
            foreach(double x in new[]{-6.23,-4.97}) h.Basin(x,-16.98);
            h.B(-6,1.58,-12.09,1.25,.045,.18,iron);
            h.B(-6,1.1975,-12.16,.72,.72,.06,0x569798);
            h.LightAt(lit,0,-8);
            h.LightAt(lit,2,-11);
            h.LightAt(lit,.3,-14.8);
            h.LightAt(lit,-7,-9);
            h.LightAt(lit,-7,-14);
            CityStation.Backdrop(g,GardenHalf,GardenDeep,r);
        }
    }
}
