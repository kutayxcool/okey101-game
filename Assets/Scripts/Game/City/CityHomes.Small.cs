using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Küçük ev: tek katlı, bir oda bir salon.
    internal static partial class CityHomes
    {
        const float SmallHalf = 8, SmallDeep = 14;

        static void Small(Transform g, Transform night, Transform lit, System.Random r)
        {
            const double ground = .24;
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
                double foot=z > -9 ? .252 : ground;
                B(x,top-.04,z,w,.08,d,c);
                foreach (int i in sides)
                foreach (int j in sides)
                    B(x+i*(w/2-.07),(top-.08+foot)/2,z+j*(d/2-.07),.08,top-.08-foot,.08,c);
                Blocker(g,V(x,(top+ground)/2,z),V(w,top-ground,d));
            }

            const int milk=0xfff2d7, blue=0x386b94, wood=0x804c30, red=0xb74936;
            const int iron=0x353538, brass=0xd29e56, leaf=0x53783a, white=0xfffcf1;
            var grass=StreetKit.Lit(StreetKit.Tex(128,(x,y)=>
                Color.Lerp(Rgb(0x7a9a4c),Rgb(0x92b05c),Mathf.PerlinNoise(x*.055f,y*.055f)*.75f+Hash(x,y)*.25f)));
            Slab(g,V(0,.06,-7),V(16,.12,14),grass,2,true);
            CityStation.Backdrop(g,SmallHalf,SmallDeep,r);
            foreach(int s in sides)
            {
                S(s*7.92,1.02,-7.07,.16,1.8,13.66,0xd9c9ac);
                B(s*7.92,1.95,-7.07,.16,.06,13.66,red);
                B(5.9+s*.78,.135,-4,.54,.03,8,0xc0b8a9);
            }
            S(0,1.02,-13.95,16,1.8,.1,0xd9c9ac);
            B(0,1.95,-13.95,16,.06,.1,red);
            for(int i=0;i<10;i++)
                B(0,.132,-.23-i*.46,1.3,.024,.445,i%2==0?0xd1c3ac:0xc6bba7);
            void Fence(double a,double b,int count)
            {
                foreach(double y in new[]{.34,.76}) B((a+b)/2,y,-.37,b-a,.09,.06,white);
                for(int i=0;i<count;i++)
                {
                    double x=a+(i+.5)*(b-a)/count;
                    B(x,.55,-.3,.13,.86,.08,white);
                    B(x,1.01,-.3,.09,.06,.08,milk);
                }
                Blocker(g,V((a+b)/2,.55,-.3),V(b-a,.86,.2));
            }
            Fence(-7.84,-1,31);
            Fence(1,4.2,15);
            Fence(7.6,7.84,1);
            S(1.29,.66,-.82,.115,1.08,.115,wood);
            B(1.29,1.36,-.82,.46,.32,.28,blue);
            B(1.29,1.55,-.82,.52,.06,.34,red);
            B(1.29,1.42,-.671,.31,.045,.018,iron);
            B(1.29,1.305,-.671,.18,.06,.018,milk);
            foreach(double x in new[]{-3.6,-1.31,1.31,2.38})
            {
                D(x,.29,-3.84,.4,.34,red);
                D(x,.49,-3.84,.45,.06,wood);
                Blocker(g,V(x,.32,-3.84),V(.4,.4,.4));
                for(int i=-1;i<=1;i++)
                {
                    O(x+i*.136,.61,-3.84,.19,.24,.22,leaf);
                    O(x+i*.136,.74,-3.84,.14,.15,.15,i==0?0xf88786:0xc32d43);
                }
            }
            D(-5.6,1.06,-2.4,.32,1.88,wood);
            Blocker(g,V(-5.6,1.06,-2.4),V(.32,1.88,.32));
            for(int i=0;i<6;i++)
            {
                float a=i*Mathf.PI/3;
                double x=-5.6+.79*Mathf.Sin(a), z=-2.4+.79*Mathf.Cos(a);
                Line(g,V(-5.6,1.43,-2.4),V(x,2.35,z),.135f,wood);
                O(x,2.84,z,1.63,1.67,1.6,i%2==0?leaf:0x789947);
                for(int j=-1;j<=1;j++) O(x+j*.22,2.08+.062*j*j,z,.115,.14,.115,0x723754);
            }
            O(-5.6,3.56,-2.4,2.1,1.72,2,0x699344);

            // Döşeme ve iç bölmeler. Net geçişler kasaların arasında kalır.
            Slab(g,V(-1.9,.175,-8.8),V(11,.11,8.4),Planks,2,true);
            Slab(g,V(.75,.235,-8.8),V(5.3,.01,8),Planks,2,true);
            Slab(g,V(-4.65,.235,-7.1),V(5.1,.01,4.6),Planks,2,true);
            Slab(g,V(-4.65,.235,-11.2),V(5.1,.01,3.2),Tiles(0xf6f2e6, 0x7fb0a4),1,true);
            B(0,.235,-4.7,1.1,.01,.2,wood);
            const int sand=0xf3ddb3, peach=0xf7dfcb;
            var render=Clean(0xf3d68c);
            foreach(int s in sides)
            {
                double x=-1.9+s*5.4;
                Slab(g,V(x,1.59,-8.8),V(.2,2.72,8),render,2,true);
                B(x-s*.11,1.59,-7.11,.02,2.72,4.58,s==1?sand:peach);
                B(x-s*.13,.3,-7.12,.02,.12,4.56,wood);
                if(s==1)
                {
                    B(3.39,1.59,-11.09,.02,2.72,3.38,sand);
                    B(3.37,.3,-11.08,.02,.12,3.36,wood);
                }
            }
            void Tile(double x,double z,double w,double d)
                => Slab(g,V(x,1.59,z),V(w,2.72,d),Tiles(0xf7f3e8, 0xf7f3e8),1);
            Tile(-7.19,-11.2,.02,3.2);
            Slab(g,V(-1.9,1.59,-12.9),V(11,2.72,.2),render,2,true);
            Tile(-4.64,-12.79,5.08,.02);
            B(.74,1.59,-12.79,5.28,2.72,.02,sand);
            B(.74,.3,-12.77,5.24,.12,.02,wood);
            S(-4.65,1.59,-9.5,5.1,2.72,.2,peach);
            Tile(-4.64,-9.61,5.08,.02);
            B(-4.64,.3,-9.39,5.04,.12,.02,wood);
            void Partition(double a,double b,bool bath)
            {
                double z=(a+b)/2;
                S(-2,1.59,z,.2,2.72,b-a,sand);
                B(-1.89,.3,z,.02,.12,b-a,wood);
                if(bath) Tile(-2.11,z,.02,b-a);
                else B(-2.11,.3,z,.02,.12,b-a,wood);
            }
            Partition(-6.52,-4.82,false);
            Partition(-9.6,-7.68,false);
            Partition(-10.72,-9.6,true);
            Partition(-12.78,-11.88,true);
            foreach(double z in new[]{-7.1,-11.3})
            {
                B(-2,.235,z,.2,.01,1,wood);
                foreach(int s in sides) S(-2,1.34,z+s*.54,.26,2.2,.08,wood);
                B(-2,2.48,z,.26,.08,1.16,wood);
                S(-2,2.735,z,.2,.43,1.16,sand);
            }
            S(-1.9,3,-8.8,11,.1,8.4,milk);
            B(-1.9,3.075,-8.8,11.5,.05,8.9,wood);

            // İki cephenin iç sıvası pencere boşluklarında kesilir.
            void Front(double a,double b,double low,double high,int c)
            {
                double x=(a+b)/2,y=(low+high)/2;
                Slab(g,V(x,y,-4.7),V(b-a,high-low,.2),render,2,true);
                double left=System.Math.Max(a,-7.2), right=System.Math.Min(b,3.4);
                B((left+right)/2,y,-4.81,right-left,high-low,.02,c);
                if(low<.24)
                {
                    left=System.Math.Max(left,-7.16);
                    right=System.Math.Min(right,3.36);
                    if(left==-2) left=-1.88;
                    if(right==-2) right=-2.12;
                    B((left+right)/2,.3,-4.83,right-left,.12,.02,wood);
                }
            }
            Front(-7.4,-5.55,.23,2.95,peach);
            Front(-3.75,-2,.23,2.95,peach);
            Front(-2,-.63,.23,2.95,sand);
            Front(.63,1.05,.23,2.95,sand);
            Front(2.65,3.6,.23,2.95,sand);
            Front(-.63,.63,2.52,2.95,sand);
            foreach(int s in sides) S(s*.59,1.34,-4.7,.08,2.2,.28,blue);
            B(0,2.48,-4.7,1.26,.08,.28,blue);
            foreach(double x in new[]{-4.65,1.85})
            {
                double w=x<0?1.8:1.6;
                int c=x<0?peach:sand;
                Front(x-w/2,x+w/2,.23,1.06,c);
                Front(x-w/2,x+w/2,2.46,2.95,c);
                B(x,1.76,-4.7,.06,1.26,.1,white);
                foreach(int s in sides)
                {
                    B(x,1.76+s*.665,-4.7,w,.07,.2,white);
                    B(x+s*(w/2-.035),1.76,-4.7,.07,1.26,.2,white);
                    Glass(x+s*(w/4-.02),1.76,-4.7,w/2-.1,1.26);
                    double px=x+s*(w/2+.195);
                    B(px,1.76,-4.56,.39,1.4,.08,blue);
                    for(int j=0;j<12;j++) B(px,1.16+.108*j,-4.51,.31,.055,.02,0x598caf);
                }
                B(x,1.014,-4.51,w+.15,.092,.18,white);
            }
            B(0,2.69,-4.49,.35,.21,.22,iron);
            B(0,2.69,-4.365,.26,.14,.03,milk,true);
            Lamp(night,V(0,2.65,-4.16),3,Rgb(0xffdfae),5);

            // Mahya ve dört kırma yüz. Her yüzün kiremit sıraları saçağa paralel.
            var clay=StreetKit.Lit(StreetKit.Tex(256,(x,y)=>
            {
                int u=(x+(y/64%2)*16)%32;
                if(y%64<4 || u<2) return Rgb(0x823c2a);
                return Color.Lerp(Rgb(0xa64630),Rgb(0xe68352),.35f+.31f*Mathf.Sin(u*.19635f)+.005f*(y%64));
            }));
            void Roof(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                float w=Vector3.Distance(a,b), h=Mathf.Sqrt(4.45f*4.45f+1.8f*1.8f);
                float inset=(w-Vector3.Distance(c,d))/2;
                bool end=c==d;
                var mesh=new Mesh();
                mesh.vertices=new[]{a,b,c,d};
                mesh.uv=new[]{Vector2.zero,new Vector2(w/2,0),new Vector2((w-inset)/2,h/2),new Vector2(inset/2,h/2)};
                mesh.triangles=end?new[]{0,1,2}:new[]{0,1,2,0,2,3};
                mesh.RecalculateNormals();
                Put(g,"Kiremit",mesh,clay);
                Line(g,a,d,.105f,red);
            }
            var fl=V(-7.65,3.1,-4.35);
            var fr=V(3.85,3.1,-4.35);
            var bl=V(-7.65,3.1,-13.25);
            var br=V(3.85,3.1,-13.25);
            var l=V(-3.2,4.9,-8.8);
            var m=V(-.6,4.9,-8.8);
            Roof(fl,fr,m,l);
            Roof(fr,br,m,m);
            Roof(br,bl,l,m);
            Roof(bl,fl,l,l);
            Line(g,l,m,.13f,red);
            // Baca tabanını arka eğime uydur.
            var chimney=new Mesh();
            var vertices=new Vector3[8];
            for(int i=0;i<4;i++)
            {
                double x=-1.9+(i==0||i==3?-.29:.29), z=i<2?-10.4:-11;
                vertices[i]=V(x,4.9+(z+8.8)*1.8/4.45,z);
                vertices[i+4]=V(x,5.32,z);
            }
            chimney.vertices=vertices;
            chimney.triangles=new[]{0,1,5,0,5,4,1,2,6,1,6,5,2,3,7,2,7,6,3,0,4,3,4,7};
            chimney.RecalculateNormals();
            Put(g,"Baca",chimney,Paint(0xa24d34));
            B(-1.9,5.38,-10.7,.74,.12,.76,milk);
            D(-1.9,5.51,-10.7,.36,.14,iron);

            // Salon. Kilimin bordürü ve basamaklı baklavalar.
            B(.48,.246,-7.58,2.97,.012,2.68,red);
            foreach(int s in sides)
            {
                B(.48+s*1.39,.256,-7.58,.075,.008,2.56,brass);
                B(.48,.256,-7.58+s*1.24,2.69,.008,.075,brass);
            }
            for(int i=-1;i<=1;i++)
            for(int j=-4;j<=4;j++)
                B(.48+.83*i,.257,-7.58+j*.22,.78-.16*Mathf.Abs(j),.01,.22,j%2==0?milk:blue);
            S(2.6,.455,-7.62,1.16,.43,2.16,wood);
            S(3.16,.88,-7.62,.4,1.28,2.16,0x54726a);
            foreach(int s in sides)
            {
                B(2.49,.77,-7.62+s*.45,.94,.2,.89,0x839a77);
                B(2.49,.88,-7.62+s*.99,.94,.42,.18,0x54726a);
                O(2.78,1.11,-7.62+s*.59,.38,.49,.49,0xd7aa63);
            }
            Table(.86,.69,-7.59,.48,1.02,wood);
            D(.86,.71,-7.59,.32,.04,brass);
            foreach(int s in sides) O(.86,.79,-7.59+s*.067,.13,.13,.13,s==1?red:leaf);
            S(-1.44,.53,-8.51,.76,.58,1.33,wood);
            foreach(int s in sides)
            {
                B(-1.04,.54,-8.51+s*.32,.04,.46,.6,0x99603d);
                O(-.993,.54,-8.51+s*.1,.065,.065,.065,brass);
            }
            S(-1.4,1.16,-8.51,.6,.68,.99,iron);
            B(-1.075,1.16,-8.59,.05,.56,.71,0x566565);
            foreach(int s in sides) D(-1.074,1.16+s*.118,-8.12,.1,.052,brass).localEulerAngles=V(0,0,90);
            // Aile portreleri.
            for(int i=-1;i<=1;i++)
            {
                double z=-7.61+i*.72;
                B(3.35,2.17,z,.06,.64,.55,wood);
                B(3.313,2.17,z,.014,.55,.46,i==0?0x8ea9ae:0xdac9a6);
                foreach(int s in sides)
                {
                    O(3.293,2.028,z+s*.102,.04,.24,.19,s==1?blue:red);
                    O(3.293,2.222+s*.028,z+s*.102,.04,.191,.164,0xe4ac81);
                    O(3.289,2.296+s*.028,z+s*.102,.046,.086,.165,wood);
                }
            }
            D(3.34,2.18,-9.55,.58,.08,wood).localEulerAngles=V(0,0,90);
            D(3.289,2.18,-9.55,.5,.022,milk).localEulerAngles=V(0,0,90);
            Line(g,V(3.266,2.18,-9.55),V(3.266,2.36,-9.55),.022f,iron);
            Line(g,V(3.241,2.18,-9.55),V(3.241,2.11,-9.44),.028f,iron);
            D(3.254,2.18,-9.55,.05,.048,brass).localEulerAngles=V(0,0,90);

            // Mutfak.
            S(.79,.635,-12.4,2.6,.79,.68,0xa2b3a0);
            S(.79,1.07,-12.4,2.6,.08,.74,milk);
            for(int i=0;i<4;i++)
            {
                double x=-.185+.65*i;
                B(x,.635,-12.04,.61,.71,.04,0xc5cfb6);
                B(x,.886,-12,.19,.035,.04,wood);
            }
            B(.07,1.125,-12.39,.77,.03,.56,iron);
            foreach(int s in sides)
            foreach(int j in sides) D(.07+s*.177,1.15,-12.39+j*.133,.2,.02,0x787673);
            B(1.46,1.124,-12.33,.78,.028,.44,0xb0babe);
            B(1.46,1.143,-12.33,.68,.01,.35,0x687c84);
            D(1.46,1.265,-12.66,.045,.31,0x969b9f);
            B(1.46,1.445,-12.53,.05,.05,.31,0x969b9f);
            B(.79,1.98,-12.62,2.6,.065,.32,wood);
            for(int i=0;i<6;i++)
                D(-.2+.36*i,2.1625,-12.61,.3,.045,i%2==0?blue:milk).localEulerAngles=V(90,0,0);
            S(2.92,1.14,-12.2,.85,1.8,.85,milk);
            for(int i=0;i<2;i++)
            {
                double y=i==0?.86:1.77;
                B(2.92,y,-11.73,.84,i==0?1.19:.55,.09,0xf4e6bf);
                B(2.62,y,-11.65,.054,.32,.07,0x989996);
            }
            Table(1.2,1,-10.18,.98,.86,wood);
            B(1.2,1.006,-10.18,.32,.012,.86,milk);
            D(1.2,1.1,-10.18,.16,.176,blue);
            foreach(int s in sides)
            {
                double x=1.2+s*.85;
                Table(x,.7,-10.18,.46,.47,wood);
                B(x,.74,-10.18,.46,.08,.47,0xc79558);
                B(x+s*.2,1.015,-10.18,.06,.47,.47,wood);
            }

            // Karyola, kapitone yorgan ve başucu.
            S(-5.94,.58,-7.2,2.14,.19,1.46,iron);
            B(-5.94,.775,-7.2,2.1,.2,1.42,milk);
            B(-5.66,.943,-7.2,1.53,.136,1.44,0x779bad);
            for(int i=0;i<6;i++) B(-6.32+i*.25,1.017,-7.2,.04,.012,1.43,0xadc2bc);
            O(-6.691,.968,-7.2,.39,.21,1.1,white);
            foreach(int s in sides)
            {
                double x=-5.94+s*1.11;
                foreach(int j in sides)
                {
                    D(x,.775,-7.2+j*.7,.08,1.07,iron);
                    O(x,1.35,-7.2+j*.7,.105,.105,.105,brass);
                }
                B(x,1.239,-7.2,.056,.062,1.33,iron);
                B(x,.58,-7.2,.08,.08,1.33,iron);
                for(int i=-3;i<=3;i++) D(x,.914,-7.2+i*.18,.03,.588,iron);
            }
            S(-6.74,.55,-6,.56,.62,.61,wood);
            B(-6.44,.65,-6,.04,.24,.53,0xb77c4f);
            O(-6.4,.66,-6,.06,.06,.06,brass);
            D(-6.74,.885,-6,.24,.05,brass);
            D(-6.74,1.044,-6,.034,.268,brass);
            D(-6.74,1.317,-6,.39,.278,0xffce80,true);
            S(-2.99,1.32,-5.22,1.46,2.16,.66,wood);
            foreach(int s in sides)
            {
                B(-2.99+s*.36,1.32,-5.58,.697,2.04,.06,0xa36542);
                B(-2.99+s*.096,1.24,-5.64,.034,.28,.06,brass);
                for(int i=0;i<6;i++)
                    B(-4.65+s*(.66+i*.075),1.745,-4.992+i%2*.032,.075,1.76,.069,i%2==0?milk:0xe3b692);
                B(-4.65+s*1.09,2.65,-4.89,.04,.052,.14,wood);
            }
            B(-4.65,2.65,-4.98,2.31,.05,.04,wood);

            // Banyo. Küvetin içi açık, kısa kenarında batarya var.
            B(-6.59,.324,-11.2,.93,.168,1.98,white);
            foreach(int s in sides)
            {
                B(-6.59+s*.411,.592,-11.2,.108,.368,1.98,white);
                B(-6.59,.592,-11.2+s*.935,.714,.368,.11,white);
            }
            Blocker(g,V(-6.59,.508,-11.2),V(.93,.536,1.98));
            D(-6.59,.88,-12.135,.052,.208,iron);
            B(-6.59,1.01,-12.02,.052,.052,.28,iron);
            D(-6.59,.415,-11.89,.095,.014,iron);
            S(-4.57,.612,-12.42,.68,.744,.55,blue);
            B(-4.57,1.044,-12.42,.79,.12,.616,white);
            O(-4.57,1.108,-12.37,.61,.028,.39,0xb9d3d5);
            D(-4.57,1.2,-12.67,.045,.192,iron);
            B(-4.57,1.321,-12.585,.05,.05,.22,iron);
            B(-4.57,1.91,-12.74,.82,.91,.08,white);
            B(-4.57,1.91,-12.69,.74,.83,.02,0x92acb8);
            O(-3.36,.441,-10.22,.39,.402,.48,white);
            O(-3.36,.653,-10.22,.51,.186,.655,white);
            O(-3.36,.747,-10.22,.391,.044,.507,0x96acb1);
            B(-3.36,.824,-9.778,.52,.64,.224,white);
            D(-3.36,1.154,-9.778,.076,.02,iron);
            Blocker(g,V(-3.36,.69,-10.11),V(.52,.9,.89));
            foreach(int s in sides)
            {
                B(-4.65,.302,-11.2+s*1.555,5.06,.124,.05,blue);
            }
            B(-2.145,.302,-10.185,.05,.124,1.03,blue);
            B(-2.145,.302,-12.315,.05,.124,.83,blue);
            B(-7.155,.302,-11.2,.05,.124,3.06,blue);
            foreach(var p in new[]{V(.81,2.89,-7.38),V(1,2.89,-10.87),
                                    V(-4.52,2.89,-7.33),V(-4.6,2.89,-11.11)})
            {
                D(p.x,2.93,p.z,.46,.04,brass);
                D(p.x,2.854,p.z,.39,.112,milk,true);
                Lamp(lit,p-Vector3.up*.21f,4.6f,Rgb(0xffe8ca),6);
            }
        }
    }
}

