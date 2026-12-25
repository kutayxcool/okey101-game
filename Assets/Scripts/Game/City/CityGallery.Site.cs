using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Araba galerisinin durağan görünümü.
    internal sealed partial class CityGallery
    {
        static void Site(Transform g, Transform night, Transform lit, System.Random r)
        {
            const int ink = 0x15171c, coal = 0x292e36, panel = 0x363c45, brass = 0xd5a556;
            const int ivory = 0xffefd0, amber = 0xffd68a, steel = 0xabb3bc, walnut = 0x79472f;
            const int red = 0xa31d36, leather = 0x99492b, black = 0x0c1016;
            const string title = "ALTIN GALERİ";
            var warm = Rgb(0xffe6c4);
            int[] sides = { -1, 1 };
            Vector3 V(double x, double y, double z) => P((float)x,(float)y,(float)z);
            Transform B(Transform t, double x, double y, double z, double w, double h, double d,
                        int c, bool glow = false) => Box(t,V(x,y,z),V(w,h,d),c,glow);
            void S(Transform t, double x, double y, double z, double w, double h, double d, int c)
                => Solid(t,V(x,y,z),V(w,h,d),c);
            Transform D(Transform t, double x, double y, double z, double dia, double h, int c, bool glow = false)
                => Disc(t,V(x,y,z),(float)dia,(float)h,c,glow);
            void Round(Transform t, double x, double y, double z, double dia, double d, int c)
                => D(t,x,y,z,dia,d,c).localEulerAngles = P(90,0,0);
            void Letter(Transform t, string text, double x, double y, double z, float h)
                => Sign(t,text,V(x,y,z),h,Rgb(amber),180);
            void Curve(Transform t, Vector3[] points, float radius, int c)
                => Put(t,"Kavis",Tube(points,radius),Paint(c));
            void Floor(double a, double b, double back, double front, Material m, float tile)
                => Slab(g,V((a+b)/2,.06,(back+front)/2),V(b-a,.12,front-back),m,tile,true);

            // Damarların ince kolları levha sınırında kesilir.
            var stone = StreetKit.Tex(512,(x,y) =>
            {
                float u = x / 512f, v = y / 512f;
                float f = v - .61f*u + .044f*Mathf.Sin(12*u+4*v) + .009f*Mathf.Sin(73*u+32*v)
                          + .003f*Mathf.Sin(186*u-59*v);
                float vein = Mathf.Abs(Mathf.Sin(5*f+1));
                float branch = Mathf.Abs(Mathf.Sin(5*f+1+.53f*Mathf.Sin(6*u)));
                float shade = .93f + .022f*Mathf.Sin(18*f) - .09f*Mathf.Exp(-12*vein)
                              - .17f*Mathf.Exp(-92*vein) - .09f*Mathf.Exp(-110*branch);
                if (x < 2 || y < 2) shade = .69f;
                return new Color(shade,shade*.988f,shade*.965f);
            });
            var marble = StreetKit.Lit(stone,.83f);
            var paving = StreetKit.Lit(StreetKit.Tex(256,(x,y) =>
                Rgb(x < 2 || y < 2 ? 0xb28d53 : 0x41454c)),.32f);
            var baseMat = Paint(coal);
            Floor(-Half,Half,-4.4,0,paving,1.466667f);
            Floor(-Half,Half,-Deep,-17.2,baseMat,2);
            Floor(-Half,-13.2,-17.2,-4.4,baseMat,2);
            Floor(13.2,Half,-17.2,-4.4,baseMat,2);
            Floor(-13.2,13.2,-17.2,-4.4,marble,2.65f);
            CityStation.Apron(g,8.4f,12.4f,2.6f);
            CityStation.Backdrop(g,Half,Deep,r);
            S(g,0,1.32,-17.93,28,2.4,.14,coal);
            foreach (int s in sides)
                S(g,s*13.93,1.32,-8.93,.14,2.4,17.86,coal);

            // Kaba duvar, iç kaplama ve çatı.
            S(g,0,2.56,-17.32,26.8,4.88,.16,ink);
            S(g,0,5.41,-11,26.8,.82,12.8,ink);
            B(g,0,6.01,-17.31,26.8,.38,.18,coal);
            B(g,0,2.56,-17.22,26.4,4.88,.04,walnut);
            for (int i = 0; i < 132; i++)
                B(g,-13.1+i*.2,2.56,-17.17,.095,4.88,.06,i%3 == 0 ? 0xb87a4d : 0xa56741);
            foreach (int s in sides)
            {
                S(g,s*13.32,2.56,-11.02,.16,4.88,12.44,ink);
                B(g,s*13.31,6.01,-10.91,.18,.38,12.62,coal);
                for (int i = 0; i < 8; i++)
                    B(g,s*13.22,2.56,-5.575-i*1.55,.04,4.88,1.54,panel);
                foreach (double y in new[] { .24,4.72 })
                    B(g,s*13.18,y,-11,.04,.05,12.4,brass);
                var side = Group(g,"Yan cephe",V(s*13.4,0,-11),s*90);
                B(side,0,3.85,.025,9.6,1.8,.05,coal);
                foreach (int k in sides)
                    B(side,0,3.85+k*.83,.065,9.45,.035,.03,brass);
                Letter(side,title,0,3.85,.065,1.03f);
                for (int i = 0; i < 4; i++)
                    D(side,5.36+i*.23,2.56,.045,.09,4.88,brass);
            }

            // Vitrinlerde yalnız sabit bölümler çarpışmalı.
            void Window(double a, double b, double bottom)
            {
                double mid = (a+b)/2, w = b-a;
                Blocker(g,V(mid,(bottom+4.3)/2,-4.7),V(w,4.3-bottom,.2));
                double low = bottom == .12 ? .3 : bottom+.12;
                B(g,mid,(bottom+low)/2,-4.7,w,low-bottom,.2,ink);
                B(g,mid,low-.025,-4.59,w,.034,.02,brass);
                int count = Mathf.Max(1,Mathf.RoundToInt((float)(w/2.2)));
                double step = (w-.07)/count;
                for (int i = 0; i <= count; i++)
                {
                    double x = a+.035+i*step;
                    B(g,x,(low+4.3)/2,-4.7,.07,4.3-low,.14,ink);
                    if (i == count) continue;
                    Block(g,V(x+step/2,(low+4.3)/2,-4.7),V(step-.07,4.3-low,.016),
                          Bootstrap.Current.glass,0x374a56);
                }
            }
            // Köşe dikmelerinin iki yüzünde yuvarlak pirinç fitiller.
            foreach (int s in sides)
            {
                S(g,s*13.24,2.21,-4.7,.32,4.18,.2,ink);
                for (int i = 0; i < 3; i++)
                {
                    double x = s*(13.14+i*.1);
                    D(g,x,2.21,-4.56,.08,4.18,brass);
                }
                D(g,s*13.44,2.21,-4.7,.08,4.18,brass);
            }
            Window(-13.08,-1.5,.12);
            Window(-1.5,1.5,2.8);
            Window(1.5,8.4,.12);
            Window(8.4,12.4,3.4);
            Window(12.4,13.08,.12);
            S(g,0,4.65,-4.7,26.8,.7,.2,ink);
            B(g,0,6.01,-4.69,26.44,.38,.18,ink);
            foreach (double y in new[] { 4.35,6.13 })
                B(g,0,y,-4.58,26.4,.045,.04,brass);
            Letter(g,title,0,5.48,-4.575,.8f);
            Letter(g,"LÜKS OTOMOBİL",0,4.78,-4.575,.29f);
            foreach (int s in sides)
            {
                B(g,s*8.5,5.42,-4.585,8,.035,.03,brass);
                D(g,s*3.9,5.885,-5.12,.10,.13,brass);
                var spot = Group(g,"Çatı spotu",V(s*3.9,6.094,-5.12),-s*25);
                D(spot,0,0,0,.26,.4,ink).localEulerAngles = P(115,0,0);
                D(spot,0,-.08875,.19032,.216,.02,ivory,true).localEulerAngles = P(115,0,0);
            }
            B(g,0,2.96,-4.615,2.96,.15,.03,ink);
            B(g,0,2.96,-3.95,3.9,.19,1.3,ink);
            B(g,0,2.96,-3.275,3.9,.065,.05,brass);
            B(g,0,2.85,-3.49,3.6,.03,.055,ivory,true);
            B(g,10.4,3.88,-4.615,3.96,.66,.03,ink);
            B(g,10.4,3.88,-4.49,4.18,.72,.22,coal);
            for (int i = 0; i < 7; i++)
                B(g,10.4,3.6+i*.094,-4.36,4.08,.072,.04,steel);
            Lamp(night,V(0,2.69,-3.55),3.6f,warm,7);
            Lamp(night,V(0,5.35,-3.7),4,warm,8);

            // Dikdörtgen ışık hatları.
            var lightStrip = Paint(ivory,true);
            for (int i = 0; i < 4; i++)
            for (int j = 0; j < 2; j++)
            {
                double x = -9.75+6.5*i, z = -8-6*j;
                foreach (int s in sides)
                {
                    Block(g,V(x,4.975,z+s*2.56),V(5.84,.05,.08),lightStrip,0);
                    Block(g,V(x+s*2.88,4.975,z),V(.08,.05,5.04),lightStrip,0);
                }
            }

            void Stage(float x, float z, float angle)
            {
                var t = Group(g,"Döner tabla",P(x,0,z),0);
                D(t,0,.136,0,4.91,.032,amber,true);
                D(t,0,.189,0,5,.074,brass);
                D(t,0,.243,0,4.91,.034,coal);
                // Birbirine bitişik dar şeritlerle yuvarlak çarpışma.
                for (int i = 0; i < 40; i++)
                {
                    float dz = (i-19.5f)*.125f;
                    Blocker(t,P(0,.19f,dz),P(2*Mathf.Sqrt(6.25f-dz*dz),.14f,.125f));
                }
                float a = angle*Mathf.Deg2Rad;
                var info = Group(t,"Bilgi ekranı",P(3*Mathf.Sin(a),0,3*Mathf.Cos(a)),angle);
                D(info,0,.15,0,.39,.06,ink);
                D(info,0,.575,0,.048,.79,brass);
                B(info,0,1.16,0,.55,.38,.065,brass);
                B(info,0,1.16,.04,.51,.34,.015,black);
                Blocker(info,V(0,.735,0),V(.38,1.23,.24));
                Lamp(lit,P(x,4.44f,z),9.5f,warm,11);
            }
            Stage(-9.4f,-8.6f,64);
            Stage(-3.6f,-11.6f,23);
            Stage(3.6f,-9.4f,-38);

            // Çerçevelerde ve masa maketinde aynı otomobil profili.
            void Coupe(Transform t, int color)
            {
                B(t,0,.38,0,3.6,.4,.22,color);
                B(t,.13,.64,0,1.96,.12,.18,color);
                B(t,.18,.84,0,1.48,.28,.16,coal);
                B(t,.18,1,0,1.5,.04,.18,color);
                B(t,.32,.84,.09,.065,.28,.02,color);
                foreach (int s in sides)
                {
                    Line(t,V(.18+s*.75,.99,.105),V(.18+s*1.12,.59,.105),.055f,color);
                    Round(t,s*1.12,.32,.15,.64,.08,black);
                    Round(t,s*1.12,.32,.205,.41,.03,steel);
                    Round(t,s*1.12,.32,.23,.19,.02,ink);
                    B(t,s*1.68,.49,.121,.21,.09,.022,s < 0 ? ivory : red,true);
                }
            }
            int[] finishes = { 0xd14934,brass,0x70b5bd };
            for (int i = 0; i < 3; i++)
            {
                var frame = Group(g,"Koleksiyon",V(-5.9+i*5.15,2.85,-17.14),0);
                B(frame,0,0,.04,4.66,2.36,.08,brass);
                B(frame,0,0,.095,4.53,2.23,.03,ink);
                B(frame,0,-.65,.12,4,.024,.02,steel);
                Coupe(Group(frame,"Profil",V(0,-.638,.22),0),finishes[i]);
            }

            // Jantlar yan duvardan salona bakar.
            var rack = Group(g,"Jant vitrini",V(13.2,0,-11),-90);
            foreach (int s in sides)
                S(rack,s*1.94,1.73,.31,.08,3.22,.52,ink);
            for (int row = 0; row < 3; row++)
            {
                double y = .38+row*1.07;
                S(rack,0,y,.29,3.8,.08,.58,coal);
                B(rack,0,y,.59,3.8,.04,.02,brass);
                for (int i = -1; i <= 1; i++)
                {
                    var w = Group(rack,"Jant",V(i*1.18,y+.46,.265),0);
                    Round(w,0,0,0,.84,.32,black);
                    Round(w,0,0,.175,.61,.03,row == 1 ? brass : steel);
                    Round(w,0,0,.2,.54,.02,coal);
                    int n = 5+row;
                    for (int k = 0; k < n; k++)
                    {
                        float a = k*2*Mathf.PI/n;
                        B(w,.16*Mathf.Sin(a),.16*Mathf.Cos(a),.225,.045,.21,.03,
                          row == 1 ? brass : steel).localEulerAngles = V(0,0,-360.0*k/n);
                    }
                    Round(w,0,0,.235,.11,.05,brass);
                }
            }
            Blocker(rack,V(0,1.73,.28),V(3.8,3.22,.56));

            var desk = Group(g,"Danışma",V(9.6,0,-14.4),0);
            var nero = new Material(marble);
            nero.SetColor("_BaseColor",Rgb(0x242632));
            S(desk,0,.19,0,2.58,.14,.71,brass);
            Slab(desk,V(0,.67,0),V(2.7,.82,.8),nero,1.25f,true);
            S(desk,0,1.095,0,2.8,.03,.9,brass);
            Slab(desk,V(0,1.14,0),V(2.8,.06,.9),nero,1.6f,true);
            for (int i = 0; i < 9; i++)
                B(desk,-1.24+i*.074,.67,.415,.026,.82,.03,brass);
            B(desk,.64,1.19,0,.44,.04,.24,ink);
            B(desk,.64,1.295,0,.065,.17,.065,steel);
            B(desk,.64,1.62,0,.86,.48,.065,ink);
            B(desk,.64,1.62,-.04,.8,.42,.015,0x416278,true);
            B(desk,.64,1.186,-.29,.65,.032,.21,coal);
            B(desk,-.08,1.195,.29,.28,.05,.11,brass);
            B(desk,-.08,1.268,.29,.23,.096,.04,ivory);
            B(desk,-.83,1.195,.05,.81,.05,.32,ink);
            var model = Group(desk,"Maket",V(-.83,1.22,.05),0);
            model.localScale = Vector3.one*.2f;
            Coupe(model,red);
            B(g,9.6,2.94,-17.08,5.3,2.4,.12,ink);
            foreach (int s in sides)
                B(g,9.6,2.94+s*1.05,-17,5,.035,.04,brass);
            Letter(g,title,9.6,2.64,-16.995,.53f);
            foreach (int s in sides)
            {
                var stroke = Line(g,V(9.6+s*.64,3.32,-16.9875),V(9.6+s*.035,3.75,-16.9875),.065f,amber);
                stroke.GetComponent<Renderer>().sharedMaterial = Paint(amber,true);
                for (int i = 0; i < 3; i++)
                {
                    double len = 1.24-i*.21;
                    B(g,9.6+s*(.78+len/2),3.62-i*.115,-17,len,.034,.04,brass);
                }
            }
            B(g,9.6,3.29,-17,.44,.048,.04,amber,true);
            Lamp(lit,V(9.6,4.25,-14.4),7,warm,9.5f);

            // Bekleme köşesi.
            B(g,-10.25,.128,-15.23,3.98,.016,3.02,0x623132);
            B(g,-10.25,.142,-15.23,3.92,.012,2.88,0x904638);
            foreach (int s in sides)
            {
                var chair = Group(g,"Deri koltuk",V(-10.4+s*1.18,0,-15.75),-s*32);
                foreach (int a in sides)
                foreach (int b in sides)
                    D(chair,a*.43,.224,b*.36,.07,.152,brass);
                S(chair,0,.395,0,1.18,.19,1.08,0x56291e);
                S(chair,0,.598,.12,.86,.216,.84,leather);
                S(chair,0,.856,-.42,1.18,.732,.24,leather);
                foreach (int k in sides)
                {
                    S(chair,k*.51,.672,.12,.16,.364,.84,0x803b26);
                    B(chair,k*.51,.88,.12,.16,.052,.84,leather);
                    Round(chair,k*.21,.98,-.289,.05,.022,0x602c21);
                }
            }
            var table = Group(g,"Sehpa",V(-10.4,0,-14.62),0);
            D(table,0,.173,0,.54,.05,ink);
            D(table,0,.35,0,.095,.304,brass);
            D(table,0,.532,0,1.02,.06,walnut);
            Blocker(table,V(0,.355,0),V(.83,.414,.83));
            B(table,-.17,.575,0,.33,.026,.43,ivory);
            B(table,-.17,.593,0,.33,.01,.43,0x214554);
            B(table,-.17,.604,.13,.27,.012,.05,brass);
            void Coffee(Transform t, double x, double y, double z)
            {
                D(t,x,y+.009,z,.212,.018,ivory);
                D(t,x,y+.079,z,.136,.122,ivory);
                D(t,x,y+.143,z,.115,.006,0x532e21);
                Curve(t,new[] { V(x+.067,y+.114,z),V(x+.115,y+.104,z),
                                 V(x+.115,y+.06,z),V(x+.067,y+.05,z) },.009f,ivory);
            }
            Coffee(table,.21,.562,.04);
            var bar = Group(g,"Kahve köşesi",V(-12.58,0,-14.35),90);
            S(bar,0,.565,0,1.22,.89,.44,walnut);
            S(bar,0,1.04,0,1.26,.06,.49,ink);
            foreach (int s in sides)
            {
                B(bar,s*.3,.57,.235,.58,.82,.03,coal);
                B(bar,s*.08,.79,.27,.04,.16,.04,brass);
            }
            B(bar,0,1.1,0,.52,.06,.42,steel);
            B(bar,0,1.31,-.13,.52,.36,.16,black);
            B(bar,0,1.57,0,.52,.16,.42,ink);
            D(bar,0,1.45,.095,.072,.08,steel);
            Round(bar,0,1.57,.225,.083,.03,brass);
            Coffee(bar,0,1.13,.09);
            var pot = Group(g,"Salon bitkisi",V(-12.59,0,-16.62),0);
            D(pot,0,.47,0,.63,.7,coal);
            D(pot,0,.85,0,.67,.06,brass);
            Blocker(pot,V(0,.5,0),V(.57,.76,.57));
            for (int i = 0; i < 11; i++)
            {
                var leaf = Group(pot,"Yaprak",V(0,.88,0),i*137);
                float h = .69f+i%4*.21f;
                Line(leaf,V(0,0,0),V(0,h,.21),.024f,0x385e32);
                Ball(leaf,V(0,h+.24,.29),V(.23,.67,.088),i%2 == 0 ? 0x447747 : 0x729349)
                    .localEulerAngles = V(19,0,0);
            }
            Lamp(lit,V(-10.4,4.1,-15),6.5f,warm,9);

            // Avlu ve kadife kordonlar.
            B(g,0,.123,-2.35,2.4,.006,4.1,red);
            foreach (int s in sides)
            {
                B(g,s*1.14,.129,-2.35,.022,.006,4.05,brass);
                double x = s*1.42;
                for (int i = 0; i < 3; i++)
                {
                    double z = -.48-1.68*i;
                    D(g,x,.15,z,.31,.06,ink);
                    D(g,x,.59,z,.052,.82,brass);
                    D(g,x,1.03,z,.096,.06,brass);
                    Ball(g,V(x,1.13,z),V(.14,.14,.14),brass);
                    if (i == 2) continue;
                    var path = new Vector3[13];
                    for (int k = 0; k <= 12; k++)
                    {
                        double u = k/12.0;
                        path[k] = V(x,1.03-1.12*u*(1-u),z-.048-1.584*u);
                    }
                    Curve(g,path,.026f,red);
                }
                var tree = Group(g,"Budanmış ağaç",V(s*5.8,0,-2.46),0);
                S(tree,0,.4,0,1.24,.56,1.24,ink);
                B(tree,0,.7,0,1.26,.04,1.26,brass);
                B(tree,0,.735,0,1.16,.03,1.16,0x42362d);
                D(tree,0,1.16,0,.135,.82,walnut);
                Ball(tree,V(0,2.25,0),V(1.41,1.36,1.41),0x397349);
                Lamp(night,V(s*5.8,1.23,-1.36),3.5f,warm,7);
                foreach (double z in new[] { -.62,-2.25,-3.88 })
                foreach (double dx in new[] { 2.14,7.46 })
                {
                    D(g,s*dx,.124,z,.21,.008,brass);
                    D(g,s*dx,.131,z,.158,.006,ivory,true);
                }
            }
            var board = Group(g,"Yol tabelası",V(-10.6,0,-.64),0);
            S(board,0,.18,0,2.26,.12,.53,ink);
            foreach (int s in sides)
                S(board,s*.86,.78,0,.07,1.08,.09,brass);
            S(board,0,1.78,0,3.25,.92,.135,ink);
            foreach (int s in sides)
                B(board,0,1.78+s*.39,.08,3.12,.025,.025,brass);
            Letter(board,title,0,1.78,.085,.355f);
        }
    }
}
