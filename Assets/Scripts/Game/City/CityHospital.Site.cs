using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Şehir hastanesinin durağan görünümü.
    internal sealed partial class CityHospital
    {
        static void Site(Transform g, Transform night, Transform lit, System.Random r)
        {
            const int white = 0xfffefa, teal = 0x109898, navy = 0x21445a, mint = 0xbde5d6;
            const int steel = 0x92aab3, wood = 0xd99b62, red = 0xd63545, blue = 0x439bd3;
            const int glass = 0x98d5ed, dark = 0x263441, gold = 0xffc552, green = 0x168756;
            const int orange = 0xff701c, ice = 0xedfaff;
            int[] colors = { teal, red, blue, gold, green };
            int[] sides = { -1, 1 };

            Vector3 V(double x, double y, double z) => P((float)x, (float)y, (float)z);
            Transform B(Transform t, double x, double y, double z, double w, double h, double d,
                        int c, bool glow = false) => Box(t, V(x,y,z), V(w,h,d), c, glow);
            void S(Transform t, double x, double y, double z, double w, double h, double d, int c)
                => Slab(t, V(x,y,z), V(w,h,d), Paint(c), solid:true);
            void T(Transform t, string label, double x, double y, double z, double h, int c, float yaw = 180)
                => Sign(t, label, V(x,y,z), (float)h, Rgb(c), yaw);
            Transform Face(double x, double z, float yaw) => Group(g, "Cephe", V(x,0,z), yaw);
            void Round(Transform t, double x, double y, double z, float dia, float depth, int c)
                => Disc(t, V(x,y,z), dia, depth, c).localEulerAngles = P(90,0,0);

            // Döşemenin üst yüzü her yerde aynı kotta.
            var tile = StreetKit.Lit(StreetKit.Tex(64, (x,y) =>
                Rgb(x < 2 || y < 2 ? 0xabc4bc : 0xe1eee9)), .63f);
            void Floor(double a, double b, double back, double front, Material mat, float scale = 2)
                => Slab(g, V((a+b)/2,.06,(back+front)/2), V(b-a,.12,front-back), mat, scale, true);
            var lawn = Paint(0x92c96c);
            Floor(-18,-5,-6,0,lawn);
            Floor(-5,-1,-6,0,Pavers);
            Floor(-1,9,-6,0,Pavers);
            Floor(-18,9,-6.4,-6,Pavers);
            Floor(-18,-16,-17.4,-6.4,lawn);
            Floor(-16,7.6,-17.4,-6.4,tile,.6f);
            Floor(7.6,9,-17.4,-6.4,Pavers);
            Floor(9,15,-14,0,Paint(0xcad1d0));
            Floor(9,15,-17.4,-14,lawn);
            Floor(15,18,-17.4,0,lawn);
            Floor(-18,18,-18,-17.4,lawn);
            CityStation.Apron(g,9,15);
            for (int i=0; i<28; i++)
                foreach (int s in sides)
                    if (s>0 || i<14 || i>=26)
                        B(g,12+s*3.09,.19,-.25-i*.5,.18,.14,.49,i%2==0 ? gold : dark);
            S(g,0,1.32,-17.88,36,2.4,.24,0xd6d9cb);
            CityStation.Backdrop(g,Half,Deep,r);
            Automobile(g,P(4,.12f,-2.8f),-90,0x557daa,CarStyle.Hatch);
            foreach (int s in sides) B(g,4+s*1.45,.125,-2.8,.08,.01,5,white);

            // Temiz dış sıva: sokağın lekeli sıvası hastaneye yakışmaz.
            var facade = StreetKit.Lit(StreetKit.Tex(128, (x, y) =>
            {
                float v = .955f + .035f * Mathf.PerlinNoise(x * .31f, y * .31f) + .010f * Mathf.PerlinNoise(x * .9f + 7, y * .9f);
                return new Color(v, v * .992f, v * .965f);
            }), .12f);
            // Duvar ekseni boyunca kesintisiz parçalar. Kapı üstlerinde kuşak yok.
            void Wall(bool alongX, double axis, double a, double b, double bottom=.12,
                      double top=3.44, int inside=0)
            {
                double m=(a+b)/2, len=b-a;
                Vector3 Pos(double y,double offset) => alongX ? V(m,y,axis+offset) : V(axis+offset,y,m);
                Vector3 Size(double h,double d,double cut) => alongX ? V(len-cut,h,d) : V(d,h,len-cut);
                Slab(g,Pos((top+bottom)/2,0),Size(top-bottom,.2,0),
                     inside==0 ? Paint(white) : facade,solid:true);
                if (bottom>.12) return;
                foreach (int s in sides)
                {
                    if (inside!=0 && s!=inside) continue;
                    if (inside!=0) Box(g,Pos(2.32,s*.105),Size(2.22,.01,.025),white);
                    Box(g,Pos(.665,s*.106),Size(1.08,.012,.03),mint);
                    Box(g,Pos(1.036,s*.135),Size(.08,.046,.12),wood);
                    Box(g,Pos(.18,s*.12),Size(.11,.016,.05),steel);
                }
            }
            Wall(true,-6.5,-16,-4.6,inside:-1);
            Wall(true,-6.5,-1.4,7.6,inside:-1);
            Wall(true,-6.5,-4.6,-1.4,2.7,inside:-1);
            Wall(true,-17.3,-16,7.6,inside:1);
            Wall(false,-15.9,-17.2,-6.6,inside:1);
            Wall(false,7.5,-17.2,-6.6,inside:-1);
            S(g,-4.2,3.5,-11.9,23.6,.12,11,white);
            Slab(g,V(-4.2,5.64,-11.9),V(23.6,4.16,11),facade,solid:true);
            Wall(false,-9.7,-17.18,-10.4);
            Wall(false,-9.7,-9,-6.62);
            Wall(false,-9.7,-10.4,-9,2.42);
            Wall(false,3.5,-11.7,-10.6);
            Wall(false,3.5,-8,-6.62);
            Wall(false,3.5,-10.6,-8,2.3);
            S(g,3.5,.505,-9.3,.2,.77,2.6,mint);
            S(g,3.5,.92,-9.3,.68,.06,2.6,wood);
            Wall(true,-11.8,-1.2,1.6);
            Wall(true,-11.8,3.4,7.38);
            Wall(true,-11.8,1.6,3.4,2.42);
            Wall(false,-1.1,-17.18,-11.9);
            Wall(true,-12.3,-9.6,-8.69);
            Wall(true,-12.3,-7.21,-1.2);
            S(g,-7.95,1.78,-12.3,1.48,3.32,.2,white);
            T(g,"DR. ODASI",-9.58,2.81,-9.7,.215,navy,-90);
            T(g,"HASTA ODASI",2.5,2.8,-11.68,.2,teal);
            B(g,-7.95,1.29,-12.11,1.48,2.34,.18,navy);
            B(g,-7.95,1.26,-12,1.34,2.28,.04,wood);
            B(g,-8.45,1.08,-11.95,.21,.05,.06,steel);
            T(g,"PERSONEL",-7.95,1.89,-11.96,.18,navy);

            // Pencere modülleri ve çatı kenarı.
            void Window(Transform f,double x,double y)
            {
                B(f,x,y,.04,1.68,1.6,.08,white);
                foreach (int s in sides)
                    B(f,x+s*.396,y,.095,.728,1.44,.03,glass);
                B(f,x,y+.34,.13,1.55,.06,.04,white);
                B(f,x,y-.845,.1,1.82,.09,.2,steel);
            }
            void Facade(Transform f,double span,int n,bool main=false,bool emergency=false)
            {
                B(f,0,4.01,.045,span,.88,.09,teal);
                B(f,0,7.5,.06,span,.17,.12,teal);
                S(f,0,7.91,-.1,span,.38,.2,white);
                for (int i=0;i<n;i++)
                {
                    double x=span*((i+.5)/n-.5);
                    Window(f,x,5.93);
                    if ((!main || x< -1.5 || x>4) && (!emergency || x< -3.2 || x>2.1))
                        Window(f,x,1.87);
                }
            }
            Facade(Face(-4.2,-6.4,0),23.6,10,true);
            Facade(Face(-4.2,-17.4,180),23.6,10);
            Facade(Face(-16,-11.9,-90),10.6,4);
            Facade(Face(7.6,-11.9,90),10.6,4,emergency:true);
            T(g,"ŞEHİR HASTANESİ",-3,4.03,-6.29,.75,white);
            foreach (int s in sides) B(g,-3+s*.48,8.19,-7,.12,.94,.12,steel);
            Round(g,-3,8.97,-6.78,2.1f,.32f,teal);
            Round(g,-3,8.97,-6.59,1.91f,.06f,white);
            T(g,"H",-3,8.99,-6.54,1.48,red);
            S(g,-12,7.89,-14,3,.34,3,steel);
            foreach(double y in new[]{8.1225,8.635,9.445,9.9775})
                Disc(g,V(-12,y,-14),2.44f,y<8.2 ? .125f : y>9.9 ? .165f : .72f,glass);
            foreach (double y in new[]{8.23,9.04,9.85}) Disc(g,V(-12,y,-14),2.5f,.09f,steel);
            Disc(g,V(-12,10.14,-14),.72f,.16f,navy);
            for(int i=0;i<3;i++)
            {
                double x=1+i*2;
                S(g,x,8.22,-13,1.6,1,2,steel);
                B(g,x,8.23,-11.97,1.4,.78,.06,navy);
                for(int j=0;j<5;j++) B(g,x,7.95+j*.14,-11.91,1.32,.045,.06,white);
                Disc(g,V(x,8.77,-13),1.25f,.1f,dark);
            }

            // Girişler ve dış aydınlatma.
            S(g,-3,3.12,-5.2,5.4,.24,2.4,teal);
            B(g,-3,2.85,-4.12,2.12,.3,.16,navy);
            T(g,"GİRİŞ",-3,2.85,-4.02,.26,white);
            S(g,10.9,3.3,-10.5,6.6,.26,5,white);
            B(g,10.9,3.29,-7.93,6.6,.49,.14,red);
            T(g,"ACİL",10.9,3.29,-7.84,.43,white);
            foreach (double z in new[]{-12.78,-8.22}) S(g,13.98,1.645,z,.22,3.05,.22,red);
            var er=Face(7.6,-10.5,90);
            foreach(int s in sides)
            {
                B(er,s*.69,1.39,.05,1.36,2.54,.1,navy);
                B(er,s*.69,1.53,.12,1.22,2.1,.04,glass);
                B(er,s*.69,1.27,.155,1.22,.14,.03,red);
            }
            B(er,0,2.91,.065,2.74,.4,.13,red);
            T(er,"ACİL",0,2.91,.15,.34,white);
            B(g,-3,2.97,-5.3,2,.06,.42,ice,true);
            B(g,9.4,3.14,-10.5,.52,.06,3,ice,true);
            Lamp(night,V(-3,2.77,-5.3),4,Rgb(ice),7);
            Lamp(night,V(9.4,2.94,-10.5),4,Rgb(ice),7);

            // Kutu kasalı ambulans. Yerel +Z aracın önü.
            var van=Group(g,"Ambulans",V(12,.12,-9.5));
            S(van,0,.47,0,1.62,.32,5.3,dark);
            S(van,0,1.59,-.94,2.16,1.92,3.52,white);
            S(van,0,1.04,1.76,2,.82,1.88,white);
            B(van,0,1.85,1.45,1.96,.8,1.24,white);
            B(van,0,1.86,2.09,1.78,.64,.04,navy);
            B(van,0,1.02,2.72,1.05,.39,.04,dark);
            B(van,0,.56,2.73,2.06,.24,.16,steel);
            B(van,0,2.3,1.55,1.55,.1,.35,dark);
            B(van,0,2.43,1.55,.5,.16,.32,white);
            for(int j=0;j<3;j++) B(van,0,.91+.11*j,2.75,.93,.035,.02,steel);
            foreach(int s in sides)
            {
                B(van,s*.74,1.13,2.73,.35,.22,.06,ice,true);
                B(van,s*.53,2.43,1.55,.53,.16,.32,blue,true);
                B(van,s,1.86,1.46,.04,.62,1.05,navy);
                B(van,s*1.02,1.09,1.76,.04,.24,1.86,orange);
                B(van,s*1.1,1.09,-.94,.04,.24,3.5,orange);
                B(van,s*1.1,2.36,-.94,.04,.09,3.5,orange);
                T(van,"AMBULANS",s*1.105,1.71,-.94,.39,orange,-90*s);
                B(van,s*.526,1.59,-2.72,1.03,1.84,.04,steel);
                B(van,s*.526,1.59,-2.76,.95,1.75,.04,white);
                B(van,s*.526,1.95,-2.8,.81,.62,.04,navy);
                B(van,s*.88,1,-2.8,.13,.34,.04,red);
                foreach(double z in new[]{-1.78,1.82})
                {
                    Disc(van,V(s*.96,.31,z),.62f,.26f,dark).localEulerAngles=P(0,0,90);
                    Disc(van,V(s*1.11,.31,z),.41f,.04f,steel).localEulerAngles=P(0,0,90);
                }
            }

            // Banklar, çit ve çiçeklik.
            foreach(float x in new[]{-16f,-12f,-8f}) Tree(g,P(x,.12f,-4.65f),r);
            foreach(double x in new[]{-14.1,-10.1})
            {
                foreach(int s in sides)
                {
                    S(g,x+s*.76,.335,-2.37,.11,.43,.55,navy);
                    B(g,x+s*.76,.76,-2.71,.09,.8,.09,navy);
                }
                S(g,x,.61,-2.37,2.12,.12,.58,wood);
                for(int i=0;i<2;i++) B(g,x,.84+i*.23,-2.61,2.12,.19,.11,wood);
            }
            for(int i=0;i<21;i++) B(g,-17+i*.45,.47,-.94,.09,.7,.09,white);
            foreach(double y in new[]{.35,.66}) B(g,-12.5,y,-.86,9.15,.09,.07,white);
            Blocker(g,V(-12.5,.47,-.9),V(9.15,.7,.17));
            S(g,-16.4,.25,-2.34,1.22,.26,1.94,wood);
            B(g,-16.4,.4,-2.34,1.12,.04,1.84,0x714839);
            for(int i=0;i<20;i++)
            {
                double x=-16.81+i%4*.27,z=-3.05+i/4*.35;
                Disc(g,V(x,.53,z),.035f,.22f,green);
                Ball(g,V(x,.69,z),V(.21,.15,.2),i%2==0 ? red : gold);
                Ball(g,V(x,.76,z),V(.09,.05,.09),white);
            }
            S(g,-6.63,.92,-.66,.16,1.6,.16,navy);
            S(g,-6.63,2.24,-.66,2.86,1.04,.14,white);
            T(g,"ŞEHİR HASTANESİ",-6.63,2.47,-.57,.252,navy);
            T(g,"‹ ACİL",-6.63,2.01,-.57,.34,red);
            S(g,-12,1.42,-1.55,.09,2.6,.09,navy);
            Ball(g,V(-12,2.92,-1.55),V(.4,.4,.4),0xffefbf,true);
            Lamp(night,V(-12,2.76,-1.27),3,Rgb(0xffedc7),6);

            // Tavan panelleri.
            void Panel(double x,double z,float power)
            {
                B(g,x,3.415,z,1.54,.05,.75,steel);
                Slab(g,V(x,3.38,z),V(1.44,.02,.65),Paint(ice,true));
                Lamp(lit,V(x,3.21,z),power,Rgb(ice),7.8f);
            }
            Panel(-6.6,-9,3.4f);
            Panel(.6,-9,3.4f);
            Panel(3.2,-14.1,4.5f);
            Panel(5.5,-9.3,3);
            Panel(-12.8,-10.6,5.5f);
            Panel(-12.8,-14.2,5.5f);

            // Banko ve çalışma masası için ortak ekran.
            void Computer(double x,double y,double z)
            {
                B(g,x,y+.02,z,.38,.04,.22,steel);
                B(g,x,y+.12,z,.08,.16,.07,dark);
                B(g,x,y+.41,z,.76,.42,.09,dark);
                B(g,x,y+.41,z-.055,.7,.36,.02,blue);
                B(g,x,y+.025,z-.25,.54,.05,.19,navy);
            }
            S(g,-3,.625,-10.8,5.12,1.01,.74,mint);
            S(g,-3,1.175,-10.8,5.2,.09,.8,wood);
            B(g,-3,.7,-10.41,5,.32,.04,teal);
            T(g,"DANIŞMA",-3,.7,-10.38,.25,white);
            Computer(-3.85,1.22,-10.79);
            B(g,-4.97,1.28,-10.83,.33,.12,.31,navy);
            B(g,-4.97,1.385,-10.83,.41,.09,.1,dark);
            Disc(g,V(-2.95,1.25,-10.63),.23f,.06f,dark);
            Ball(g,V(-2.95,1.35,-10.63),V(.2,.14,.2),gold);
            Disc(g,V(-2.95,1.44,-10.63),.05f,.04f,steel);
            for(int i=0;i<4;i++) B(g,-1.43,1.245+i*.052,-10.8,.42,.05,.55,colors[i]);
            T(g,"DANIŞMA",-3.75,2.48,-12.17,.46,teal);
            Round(g,-1.92,2.54,-12.14,.83f,.1f,navy);
            Round(g,-1.92,2.54,-12.07,.74f,.04f,white);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                B(g,-1.92+.31*Mathf.Sin(a),2.54+.31*Mathf.Cos(a),-12.04,.035,.035,.02,navy);
            }
            B(g,-1.92,2.67,-12.02,.032,.26,.02,dark);
            B(g,-1.82,2.54,-12,.2,.04,.02,dark);

            // Sıralar içe bakar.
            foreach(int s in sides)
            {
                var row=Face(s<0 ? -7.45 : .49,-8.58,-90*s);
                S(row,0,.435,0,2.85,.12,.15,steel);
                foreach(int k in sides) S(row,k*1.12,.2475,0,.09,.255,.48,navy);
                for(int i=0;i<4;i++)
                {
                    double x=(i-1.5)*.73;
                    S(row,x,.55,0,.66,.11,.56,i%2==0 ? teal : blue);
                    B(row,x,.868,-.235,.64,.526,.09,i%2==0 ? teal : blue);
                    B(row,x,1.035,-.18,.22,.043,.02,navy);
                }
            }
            S(g,-6.13,.33,-8.46,.45,.42,.63,steel);
            S(g,-6.13,.58,-8.46,.79,.08,1.04,wood);
            foreach(int s in sides)
            {
                B(g,-6.13,.64,-8.46+s*.215,.31,.04,.37,white);
                B(g,-6.13,.668,-8.46+s*.215,.31,.016,.37,s>0 ? red : blue);
            }
            S(g,-8.95,.66,-7.27,.59,1.08,.56,white);
            B(g,-8.95,.86,-7.57,.45,.36,.04,navy);
            foreach(int s in sides) B(g,-8.95+s*.106,.94,-7.64,.075,.1,.1,s>0 ? red : blue);
            Disc(g,V(-8.95,1.48,-7.27),.46f,.56f,glass);
            Disc(g,V(2.72,.37,-7.25),.55f,.5f,wood);
            Blocker(g,V(2.72,.37,-7.25),V(.52,.5,.52));
            for(int i=-2;i<=2;i++)
                Ball(g,V(2.72+i*.096,.94,-7.25),V(.16,.83,.19),i%2==0 ? green : teal)
                    .localEulerAngles=V(0,0,-i*19);
            B(g,-6.97,2.08,-6.67,2.63,1.39,.12,wood);
            foreach(int s in sides)
            {
                double x=-6.97+s*.63;
                B(g,x,2.08,-6.75,1.16,1.22,.04,white);
                T(g,s>0 ? "EL YIKAMA" : "AŞI",x,2.49,-6.79,.153,teal,0);
                Round(g,x,2.12,-6.8,.42f,.06f,s>0 ? blue : green);
                T(g,s>0 ? "20 sn" : "+",x,2.12,-6.85,.14,white,0);
                for(int j=0;j<3;j++) B(g,x,1.62+j*.09,-6.79,.85-j*.08,.028,.04,steel);
            }

            // Eczane penceresi ve raflar.
            var pharmacy=Face(3.4,-9.3,-90);
            B(pharmacy,0,2.79,.05,2.65,.62,.1,green);
            T(pharmacy,"ECZANE",-.22,2.79,.12,.34,white);
            B(pharmacy,.93,2.79,.115,.42,.13,.03,white);
            foreach(int s in sides) B(pharmacy,.93,2.79+s*.14,.115,.13,.15,.03,white);
            var shelf=Face(7.32,-9.14,-90);
            S(shelf,0,1.53,.05,4.38,2.82,.1,white);
            foreach(int s in sides) S(shelf,s*2.14,1.53,.31,.1,2.82,.42,wood);
            for(int i=0;i<6;i++)
            {
                double y=.32+i*.44;
                S(shelf,0,y,.31,4.18,.06,.42,wood);
                for(int j=0;j<17;j++)
                {
                    double x=(j-8)*.24,h=.19+.036*((i+j)%4);
                    B(shelf,x,y+.03+h/2,.32,.19,h,.29,ice);
                    B(shelf,x,y+.11,.475,.18,.072,.02,colors[(i+j/3)%5]);
                }
            }

            // Hasta yatakları ve başucu donanımı.
            for(int i=0;i<3;i++)
            {
                double x=.4+i*2.8;
                foreach(int s in sides)
                    foreach(int k in sides)
                    {
                        double leg=x+s*.39,z=-15.9+k*.81;
                        Round(g,leg,.21,z,.18f,.1f,dark);
                        B(g,leg,.37,z,.08,.14,.08,steel);
                    }
                S(g,x,.49,-15.9,1,.1,2,steel);
                S(g,x,.63,-15.9,1,.18,2,white);
                B(g,x,.75,-15.59,.98,.06,1.36,mint);
                B(g,x,.796,-16.18,.98,.032,.14,teal);
                Ball(g,V(x,.801,-16.6),V(.8,.162,.44),ice);
                S(g,x,.79,-16.95,1,.9,.1,teal);
                S(g,x,.645,-14.85,1,.56,.1,steel);
                S(g,x+.88,.53,-16.55,.57,.82,.67,white);
                B(g,x+.88,.98,-16.55,.61,.08,.71,wood);
                for(int j=0;j<3;j++)
                {
                    B(g,x+.88,.28+j*.255,-16.195,.51,.227,.04,mint);
                    B(g,x+.88,.29+j*.255,-16.15,.19,.034,.05,steel);
                }
                Disc(g,V(x-.85,.16,-16.11),.46f,.08f,steel);
                Disc(g,V(x-.85,1.25,-16.11),.037f,2.1f,steel);
                B(g,x-.85,2.32,-16.11,.47,.04,.045,steel);
                B(g,x-.68,2.25,-16.11,.02,.1,.02,navy);
                B(g,x-.68,2.03,-16.11,.18,.34,.095,glass);
                B(g,x-.68,1.96,-16.05,.16,.14,.025,blue);
                B(g,x,2.11,-17.115,1.14,.74,.15,steel);
                B(g,x,2.11,-17.02,1.04,.64,.04,dark);
                T(g,"72",x+.33,2.26,-16.98,.15,0x55ff94);
                double[] pulse={0,0,.055,0,-.08,.21,-.15,0,.046,0,0};
                for(int j=1;j<pulse.Length;j++)
                {
                    double dy=pulse[j]-pulse[j-1];
                    B(g,x-.45+(j-.5)*.09,2.06+(pulse[j]+pulse[j-1])/2,-16.99,
                      System.Math.Sqrt(.0081+dy*dy),.024,.02,0x52ff95,true)
                        .localEulerAngles=V(0,0,System.Math.Atan2(dy,.09)*Mathf.Rad2Deg);
                }
                if(i==2) continue;
                B(g,x+1.4,3.4,-15.37,.085,.08,3.54,steel);
                for(int j=0;j<14;j++)
                {
                    double z=-16.98+j*.128;
                    B(g,x+1.4,3.28,z,.026,.16,.035,steel);
                    B(g,x+1.4,1.79,z,.072,2.82,.126,j%2==0 ? teal : 0x49beba);
                }
            }

            // Doktor odası. Sandalye hekimin arkasında.
            S(g,-13.2,.925,-12.6,2.4,.09,1.04,wood);
            foreach(int s in sides) S(g,-13.2+s*1.04,.5,-12.6,.15,.76,.96,navy);
            Computer(-13.84,.97,-12.54);
            B(g,-12.55,.992,-12.54,.44,.044,.59,blue);
            B(g,-12.55,1.024,-12.54,.4,.02,.53,white);
            void Chair(double x,double z,float yaw,int c)
            {
                var chair=Face(x,z,yaw);
                Disc(chair,V(0,.16,0),.52f,.08f,steel);
                Disc(chair,V(0,.35,0),.1f,.3f,navy);
                S(chair,0,.57,0,.61,.14,.58,c);
                S(chair,0,.97,-.24,.59,.66,.1,c);
            }
            Chair(-13.2,-14.88,0,navy);
            foreach(int s in sides) Chair(-13.2+s*.77,-11.26,180,teal);
            foreach(int s in sides) S(g,-14.6,.45,-8.6+s*.82,.71,.66,.12,steel);
            S(g,-14.6,.84,-8.6,.92,.12,2.13,navy);
            S(g,-14.6,.976,-8.6,.9,.152,2.1,mint);
            Ball(g,V(-14.6,1.14,-7.86),V(.72,.176,.42),white);

            var charts=Face(-12.32,-6.61,180);
            B(charts,0,1.99,.05,1.32,1.49,.1,white);
            string[] letters={"E","F P","T O Z","L P E D","P E C F D"};
            for(int i=0;i<5;i++) T(charts,letters[i],0,2.48-i*.26,.12,.3-i*.041,navy);
            B(charts,1.18,1.25,.15,.23,2.26,.18,wood);
            B(charts,1.18,1.57,.03,.17,.35,.06,steel);
            for(int i=0;i<=40;i++) B(charts,1.24,.23+i*.05,.25,i%5==0?.11:.05,.012,.02,navy);
            B(charts,1.18,1.955,.41,.29,.05,.3,steel);
            B(charts,-1.56,2.02,.04,1.26,1.52,.08,navy);
            T(charts,"KEMİKLER",-1.56,2.58,.1,.16,white);
            for(int i=0;i<3;i++)
            {
                double x=-1.91+i*.35;
                B(charts,x,1.9,.097,.108,.64,.034,white);
                foreach(int s in sides)
                    foreach(int k in sides)
                        Round(charts,x+s*.06,1.9+k*.36,.11,.15f,.06f,white);
            }
            S(g,-14.4,1.36,-16.69,2.25,2.48,.68,steel);
            for(int i=0;i<5;i++)
                foreach(int s in sides)
                {
                    double x=-14.4+s*.55,y=.39+i*.48;
                    B(g,x,y,-16.32,1.05,.44,.06,ice);
                    B(g,x,y,-16.25,.3,.06,.08,navy);
                    B(g,x,y+.115,-16.28,.21,.09,.02,colors[i]);
                }
            S(g,-10.97,.55,-16.63,1.54,.86,.78,mint);
            S(g,-10.97,1.035,-16.63,1.65,.11,.86,white);
            Disc(g,V(-10.97,1.104,-16.54),.61f,.028f,glass);
            Disc(g,V(-10.97,1.245,-16.91),.065f,.31f,steel);
            B(g,-10.97,1.43,-16.77,.065,.06,.35,steel);
            B(g,-10.97,2.15,-17.15,1.27,1.12,.08,steel);
            B(g,-10.97,2.15,-17.09,1.17,1.02,.04,glass);
        }
    }
}
