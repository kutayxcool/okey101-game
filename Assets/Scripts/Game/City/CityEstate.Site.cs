using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Emlak ofisinin durağan görünümü.
    internal sealed partial class CityEstate
    {
        static void Site(Transform g, Transform night, Transform lit, System.Random r)
        {
            const double ground = .12;
            int[] sides = { -1, 1 };
            Vector3 V(double x, double y, double z) => P((float)x, (float)y, (float)z);
            Transform B(double x,double y,double z,double w,double h,double d,int c,bool glow=false)
                => Box(g,V(x,y,z),V(w,h,d),c,glow);
            void S(double x,double y,double z,double w,double h,double d,int c)
                => Solid(g,V(x,y,z),V(w,h,d),c);
            Transform D(double x,double y,double z,double w,double h,int c,bool glow=false)
                => Disc(g,V(x,y,z),(float)w,(float)h,c,glow);
            void O(double x,double y,double z,double w,double h,double d,int c)
                => Ball(g,V(x,y,z),V(w,h,d),c);
            void Glass(double x,double y,double z,double w,double h)
            {
                Block(g,V(x,y,z),V(w,h,.018),Bootstrap.Current.glass,0x90b8cd);
                Blocker(g,V(x,y,z-.034),V(w,h,.05));
            }
            void Table(double x,double top,double z,double w,double d,int c)
            {
                B(x,top-.04,z,w,.08,d,c);
                foreach (int i in sides)
                foreach (int j in sides)
                    B(x+i*(w/2-.07),(top-.08+ground)/2,z+j*(d/2-.07),.08,top-.08-ground,.08,c);
                Blocker(g,V(x,(top+ground)/2,z),V(w,top-ground,d));
            }

            const int green=0x1f4a3c, cream=0xffedcb, gold=0xeac16a, wood=0x71412b;
            const int dark=0x24282b, white=0xfffaf0, leaf=0x508044, rust=0xb55234;
            void Title(string text,double x,double y,double z,float size,int c)
                => Sign(g,text,V(x,y,z),size,Rgb(c),180);
            // Eğik koordinatlarda birbirine kenetlenen kısa tahtalar.
            var oak = StreetKit.Lit(StreetKit.Tex(512,(x,y) =>
            {
                int u=(x+y+512)%512, v=(x-y+512)%512;
                bool across=((u/64+v/64)%4)<2;
                int a=across?u:v, b=across?v:u;
                int k=across?(a/64+b/64)%4:(a/64+b/64+2)%4;
                if (b%64<2 || (k==0 && a%64<2)) return Rgb(0x815235);
                return Color.Lerp(Rgb(0xb07849),Rgb(0xedc08b),
                    .46f+.15f*Mathf.Sin(b*.46f+Mathf.Sin(a*.06f))+.24f*Mathf.Cos(b/64*3+(across?1:0)));
            }));
            void Pad(double x,double z,double w,double d,Material mat)
                => Slab(g,V(x,.06,z),V(w,.12,d),mat,2,true);
            Pad(0,-.8,14,1.6,Pavers);
            Pad(0,-6.5,13.2,9.8,oak);
            Pad(0,-11.7,14,.6,Pavers);
            foreach(int s in sides) Pad(s*6.8,-6.5,.4,9.8,Pavers);
            CityStation.Backdrop(g,Half,Deep,r);

            var plaster=Plaster(0xe6d4b3);
            Slab(g,V(0,1.72,-11.3),V(13.2,3.2,.2),plaster,2,true);
            B(0,1.72,-11.19,12.8,3.2,.02,cream);
            B(0,.65,-11.165,12.76,1.06,.03,green);
            B(-4.49,1.2,-11.155,3.78,.04,.05,wood);
            B(3.59,1.2,-11.155,5.58,.04,.05,wood);
            B(0,.18,-11.135,12.64,.12,.03,wood);
            S(0,3.45,-6.5,13.2,.22,9.8,green);
            B(0,3.33,-6.5,13.2,.02,9.8,white);
            S(0,2.87,-1.7,13.2,.9,.2,green);
            B(0,2.87,-1.81,12.76,.9,.02,cream);
            B(0,2.47,-1.84,1.8,.1,.04,wood);
            foreach(int s in sides)
            {
                Slab(g,V(s*6.5,1.72,-6.5),V(.2,3.2,9.4),plaster,2,true);
                B(s*6.39,1.72,-6.5,.02,3.2,9.36,cream);
                B(s*6.365,.65,-6.49,.03,1.06,9.32,green);
                B(s*6.355,1.2,-6.49,.05,.04,9.32,wood);
                B(s*6.335,.18,-6.48,.03,.12,9.28,wood);
                for(int i=0;i<29;i++) B(s*6.342,.71,-2-i*.32,.016,.94,.021,0x336451);
                S(s*.89,1.27,-1.7,.18,2.3,.2,green);
                B(s*.85,1.27,-1.83,.1,2.3,.06,wood);
                S(s*6.39,1.27,-1.7,.42,2.3,.2,green);
                B(s*6.28,1.27,-1.81,.2,2.3,.02,cream);
                S(s*3.58,.29,-1.7,5.2,.34,.2,0xb5aa94);
                B(s*3.58,.29,-1.815,5.2,.34,.03,wood);
                B(s*3.58,.5,-1.7,5.2,.08,.2,green);
                B(s*3.58,1.48,-1.7,.06,1.88,.12,green);
                foreach(int j in sides) Glass(s*3.58+j*1.315,1.48,-1.7,2.57,1.88);

                // Dört ayrı askı, her kartta küçük bir sokak görünümü.
                for(int i=0;i<4;i++)
                {
                    double x=s*(1.63+1.3*i);
                    foreach(int j in sides) B(x+j*.34,2.56,-2,.012,1.52,.012,gold);
                    B(x,1.39,-2,.98,.82,.034,white);
                    B(x,1.51,-1.977,.88,.47,.012,0x9bccdf);
                    B(x,1.31,-1.965,.88,.07,.012,leaf);
                    B(x-.08,1.435,-1.96,.42,.18,.022,cream);
                    for(int k=0;k<5;k++) B(x-.08,1.54+.03*k,-1.96,.56-.09*k,.03,.022,i%2==0?rust:green);
                    foreach(int j in sides) B(x-.08+j*.1,1.44,-1.943,.08,.1,.012,green);
                    B(x+.3,1.415,-1.96,.036,.14,.022,wood);
                    O(x+.3,1.57,-1.95,.17,.24,.05,leaf);
                    Title("SATILIK",x,1.13,-1.974,.15f,green);
                }
                B(s*4,3.406,-1.2,.06,.06,.56,dark);
                B(s*4,3.341,-.94,.34,.07,.16,white,true);
                Lamp(night,V(s*4,3.25,-.91),3,Rgb(0xffdf99),6);
            }
            B(0,2.99,-1.54,12.6,.98,.12,green);
            foreach(int s in sides) B(0,2.99+s*.464,-1.47,12.5,.025,.02,gold);
            Title("RICHCITY EMLAK",0,3.14,-1.46,.55f,gold);
            Title("SATILIK · KİRALIK · DEVREN",0,2.699,-1.46,.20f,cream);
            for(int i=0;i<31;i++)
            {
                double x=(i-15)*.4;
                int c=i%2==0?green:white;
                var stripe=Group(g,"Tente",V(x,3.64,-1.15),11);
                Box(stripe,V(0,0,0),V(.4,.05,.96),c);
                Box(stripe,V(0,-.08,.46),V(.4,.11,.04),c);
            }
            foreach(int s in sides) Line(g,V(s*5.8,3.56,-1.71),V(s*5.8,3.695,-1.55),.055f,green);

            // Planın mavi kıyısı, ana yolları ve ilan iğneleri.
            B(-.9,1.92,-11.125,3.4,2,.05,wood);
            B(-.9,1.92,-11.09,3.29,1.89,.02,0xacca99);
            B(-.9,2.69,-11.07,3.29,.35,.02,green);
            Title("RichCity",-.9,2.69,-11.05,.24f,gold);
            for(int i=0;i<12;i++)
            {
                double h=.2+.13*Mathf.Sin(i*.7f);
                B(-2.385+i*.27,.98+h/2,-11.07,.27,h,.02,0x509dc6);
            }
            for(int i=0;i<6;i++) B(-2.31+i*.54,1.89,-11.05,.06,1.24,.02,white);
            for(int i=0;i<3;i++) B(-.9,1.4+i*.41,-11.03,3.28,.07,.02,white);
            for(int i=0;i<6;i++)
                O(-2.31+i*.54,1.4+(i*2%3)*.41,-10.986,.085,.085,.085,i%2==0?rust:green);

            // Kitaplar ve etiketli çekmeceler.
            for(int i=0;i<3;i++)
            {
                double z=-9.97+i*1.52;
                S(-6.035,.59,z,.55,.94,1.46,wood);
                for(int j=0;j<3;j++)
                {
                    B(-5.74,.3+j*.3,z,.04,.265,1.39,0x95643d);
                    B(-5.706,.3+j*.3,z,.028,.07,.24,gold);
                }
                B(-6.29,1.87,z,.04,1.62,1.46,wood);
                foreach(int s in sides) B(-6.015,1.87,z+s*.7,.51,1.62,.06,wood);
                for(int j=0;j<4;j++)
                {
                    B(-6.015,1.09+.52*j,z,.51,.06,1.34,wood);
                    if(j==3) break;
                    for(int k=0;k<11;k++)
                    {
                        double h=.31+r.NextDouble()*.12;
                        B(-6,1.12+.52*j+h/2,z-.59+k*.118,.36,h,.105,k%3==0?green:k%3==1?rust:cream);
                        B(-5.813,1.21+.52*j,z-.59+k*.118,.014,.03,.092,gold);
                    }
                }
            }
            Table(3.4,.91,-8.4,2,.92,wood);
            B(3.4,.916,-8.63,.79,.012,.4,green);
            B(3.36,.936,-8.56,.56,.028,.14,dark);
            for(int i=0;i<3;i++) B(3.36,.953,-8.61+.045*i,.52,.006,.02,0x646466);
            B(3.4,.93,-8.27,.34,.04,.2,dark);
            B(3.4,1.03,-8.27,.06,.16,.06,dark);
            B(3.4,1.33,-8.27,.72,.44,.055,dark);
            B(3.4,1.33,-8.303,.66,.38,.011,0x7294a1);
            B(4.09,.96,-8.58,.32,.1,.24,dark);
            B(4.09,1.045,-8.52,.36,.07,.085,0x454549);
            B(3.91,.983,-8.013,.82,.146,.058,gold);
            Title("PERİHAN HANIM",3.91,.983,-7.976,.081f,dark);
            D(2.66,.93,-8.45,.25,.04,gold);
            D(2.66,1.125,-8.45,.035,.35,gold);
            D(2.66,1.425,-8.45,.39,.25,0xffc447,true);
            foreach(int s in sides)
            {
                double x=3.4+s*.55;
                Table(x,.49,-6.6,.82,.72,wood);
                B(x,.56,-6.69,.82,.14,.54,green);
                S(x,.86,-6.33,.82,.74,.18,green);
                foreach(int j in sides) B(x+j*.36,.75,-6.69,.1,.24,.54,green);
            }

            Table(-2.2,.85,-6,2.2,1.4,wood);
            B(-2.2,.865,-6,2.1,.03,1.3,0x87a65b);
            B(-1.62,.891,-5.9,.56,.022,.89,cream);
            B(-1.62,.91,-5.9,.47,.016,.79,0x40b9d5);
            foreach(int s in sides)
            {
                double x=-2.51+s*.26, h=s==1?.52:.29;
                B(x,.88+h/2,-6.1,.52,h,.64,white);
                B(x,.9+h,-6.1,.52,.04,.69,rust);
                for(int i=0;i<(s==1?2:1);i++)
                    B(x,1.02+i*.24,-5.77,.39,.14,.02,green);
                foreach(int j in sides)
                {
                    double z=-6+j*.45;
                    D(-3.11,.95,z,.032,.14,wood);
                    O(-3.11,1.11,z,.19,.23,.19,leaf);
                }
            }

            // Bekleme takımı ve sebil.
            S(-5.2,.34,-3.4,2,.44,.84,wood);
            S(-5.2,.86,-3.08,2,.6,.2,0xb47843);
            foreach(int s in sides)
            {
                B(-5.2+s*.45,.65,-3.5,.89,.18,.64,0xd6a16e);
                B(-5.2+s*.95,.76,-3.5,.1,.4,.64,0xb47843);
            }
            Table(-5.2,.54,-4.98,1.32,.45,wood);
            for(int i=0;i<3;i++) B(-5.46+i*.034,.55+.02*i,-4.98,.28,.02,.36,i==1?rust:cream);
            D(-4.8,.64,-4.98,.17,.2,green);
            for(int i=-1;i<=1;i++)
            {
                Line(g,V(-4.8,.74,-4.98),V(-4.8+i*.09,.92,-4.98),.012f,leaf);
                O(-4.8+i*.09,.95,-4.98,.084,.085,.084,rust);
            }
            S(-6,.67,-5.9,.48,1.1,.47,white);
            D(-6,1.44,-5.9,.36,.44,0x74b5d0);
            B(-5.74,1,-5.9,.04,.22,.32,dark);
            foreach(int s in sides) B(-5.68,1,-5.9+s*.08,.08,.055,.05,s==1?rust:0x488ccb);

            B(0,.132,-1.13,1.55,.024,.8,wood);
            foreach(int s in sides)
            {
                double x=s*1.46;
                S(x,.36,-.89,.55,.48,.55,rust);
                B(x,.64,-.89,.61,.08,.61,cream);
                D(x,.91,-.89,.09,.46,wood);
                O(x,1.39,-.89,.78,.78,.78,leaf);
                S(2.4+s*.34,.55,-.7,.06,.86,.1,wood);
                B(2.4+s*.34,.15,-.53,.06,.06,.24,wood);
                B(2.4+s*.34,.15,-.87,.06,.06,.24,wood);
            }
            B(2.4,.72,-.7,.62,.52,.07,green);
            Title("AÇIK",2.4,.72,-.655,.19f,white);
            foreach(var p in new[]{V(3.4,3.27,-8),V(-2.2,3.27,-6),V(-5,3.27,-3.5)})
            {
                D(p.x,p.y,p.z,.62,.1,cream,true);
                Lamp(lit,p-Vector3.up*.23f,6,Rgb(0xffebcc),7);
            }
        }
    }
}

