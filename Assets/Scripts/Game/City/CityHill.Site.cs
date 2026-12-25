using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    internal static partial class CityHill
    {
        static void OldHouse(Transform s, Transform night, Vector3 at, float yaw, float wide, float deep, int floors, int look, System.Random r)
        {
            var g = Group(s, "Eski Yokuş evi", at, yaw);
            new HillArt(g,r).House(wide,deep,floors,look,false);
        }

        static void Shop(Transform s, Transform night, Transform lit, int kind, Vector3 at, float yaw, System.Random r)
        {
            var g = Group(s, new[]{"Taş fırın","Berber","Turşucu","Sahaf"}[kind], at, yaw);
            var art = new HillArt(g,r);
            art.House(7,7,2,new[]{1,2,3,0}[kind],true);
            art.Store(kind,night,lit);
        }

        static void Summit(Transform s, Transform night, Vector3 at, System.Random r)
        {
            var g = Group(s, "Yokuş meydanı", at, 0);
            new HillArt(g,r).Square(night);
        }

        sealed class HillArt
        {
            readonly Transform g;
            readonly System.Random r;
            public HillArt(Transform root,System.Random random) { g=root; r=random; }
            const int ivory=0xffedcc, oak=0xad673a, walnut=0x613627, ink=0x292830,
                brass=0xce9441, red=0xa43828, pine=0x185746, blue=0x28567a,
                warm=0xffd489, steel=0xabb9bd, clay=0xbf5a38;
            static readonly int[] sides={-1,1}, hues={red,blue,brass,pine,0x915076,clay,0x388f91};
            static readonly int[] colors={0xa84630,0xdaa433,0x92b6c6,0x7db89a,0xeee6d5,0xe59c96};
            static readonly Material[] coats=new Material[6];
            static Material stone,tiles,checks;
            static Vector3 V(double x,double y,double z)=>P((float)x,(float)y,(float)z);
            static Transform G(Transform p,string name,double x,double y,double z,double angle=0)
                =>Group(p,name,V(x,y,z),(float)angle);
            static Transform B(Transform p,double x,double y,double z,double w,double h,double d,int c,bool glow=false)
                =>Box(p,V(x,y,z),V(w,h,d),c,glow);
            static void S(Transform p,double x,double y,double z,double w,double h,double d,Material m,bool solid=false)
                =>Slab(p,V(x,y,z),V(w,h,d),m,1.6f,solid);
            static void K(Transform p,double x,double y,double z,double w,double h,double d)
                =>Blocker(p,V(x,y,z),V(w,h,d));
            static Transform D(Transform p,double x,double y,double z,double w,double h,int c)
                =>Disc(p,V(x,y,z),(float)w,(float)h,c);
            static void O(Transform p,double x,double y,double z,double w,double h,double d,int c,bool glow=false)
                =>Ball(p,V(x,y,z),V(w,h,d),c,glow);
            static void Rod(Transform p,double radius,int c,params Vector3[] path)
                =>Put(p,"Çubuk",Tube(path,(float)radius),Paint(c));
            static void Loop(Transform p,double x,double y,double z,double radius,double tube,int c)
            {
                var path=new Vector3[24];
                for(int i=0;i<24;i++){
                    float a=i*Mathf.PI/12;
                    path[i]=V(x+radius*Mathf.Cos(a),y+radius*Mathf.Sin(a),z);
                }
                Put(p,"Halka",Tube(path,(float)tube,8,true),Paint(c));
            }
            void LightAt(Transform lights,double x,double y,double z,float power)
                =>Lamp(lights,lights.InverseTransformPoint(g.TransformPoint(V(x,y,z))),power,Rgb(0xffdfaa),7);
            static void Pot(Transform p,double x,double z)
            {
                D(p,x,.19,z,.43,.38,clay);
                D(p,x,.42,z,.52,.08,0x973f2a);
                O(p,x,.64,z,.57,.45,.56,pine);
                for(int i=-1;i<=1;i++) O(p,x+i*.16,.85-.08*i*i,z,.14,.14,.14,i==0?ivory:red);
            }

            static Material Coat(int k)
            {
                if(!stone) stone=Lit(Tex(128,(x,y)=>Rgb(y%32<2||(x+y/32*32)%64<2?0x786e64:0xb3a394)*
                    (.94f+.045f*Mathf.Sin(13*x+37*y)+.05f*Mathf.Cos(y/32*7+(x+y/32*32)/64))));
                if(!tiles) tiles=Lit(Tex(128,(x,y)=>Rgb(y%16<2?0x843a28:0xc95934)*
                    (.9f+.15f*Mathf.Cos(x*Mathf.PI/8)+.04f*Mathf.Sin(y*17+x))));
                if(!coats[k]){
                    int tone=colors[k];
                    coats[k]=k==2||k==5?Plaster(tone):Lit(Tex(128,(x,y)=>
                        Rgb(y%16==0?Darker(tone,.61f):tone)*(.95f+.04f*Mathf.Sin(y*7+Mathf.Sin(x*.15f))+.05f*Mathf.Cos(y/16*3))));
                }
                return coats[k];
            }

            // Dört eğimi aynı mahyada birleştir.
            void Roof(double w,double d,double h)
            {
                double a=w/2+.48,b=d/2+.48, ridge=a*.34;
                var roof=G(g,"Kırma çatı",0,h+.16,-d/2);
                B(roof,0,-.08,0,2*a,.16,2*b,ivory);
                var l=V(-ridge,1.32,0); var u=V(ridge,1.32,0);
                var A=V(-a,0,b); var C=V(a,0,b); var E=V(a,0,-b); var F=V(-a,0,-b);
                var v=new[]{A,C,u,l,C,E,u,E,F,l,u,F,A,l};
                var uv=new Vector2[v.Length];
                for(int i=0;i<v.Length;i++){
                    bool side=i>=4&&i<=6||i>=11;
                    uv[i]=new Vector2(side?v[i].z:v[i].x,v[i].y*(float)(side?a-ridge:b)/1.32f)*.58f;
                }
                var mesh=new Mesh { vertices=v,uv=uv,triangles=new[]{0,1,2,0,2,3,4,5,6,7,8,9,7,9,10,11,12,13} };
                mesh.RecalculateNormals();
                Put(roof,"Kiremit",mesh,tiles);
                Rod(roof,.09,clay,A,l,F);
                Rod(roof,.09,clay,C,u,E);
                Rod(roof,.1,clay,l,u);
                S(roof,a*.55,1.21,-b*.48,.56,1.38,.55,Brick);
                B(roof,a*.55,1.98,-b*.48,.7,.16,.69,walnut);
            }

            // Camın gerisindeki perde, girilmeyen odanın içini örter.
            void Pane(Transform p,double x,double y,double z,double w,double h,bool bright,bool small=false)
            {
                Block(p,V(x,y,z-.035),V(w,h,.025),Bootstrap.Current.glass,0x78939c);
                B(p,x,y,z-.09,w,h,.04,bright?warm:0x526172,bright);
                if(small) return;
                B(p,x,y,z+.018,.055,h,.07,ivory);
                B(p,x,y+h*.22,z+.064,w,.055,.035,ivory);
                B(p,x,y-h/2-.055,z+.065,w+.18,.11,.17,ivory);
            }

            void Bay(double y,Material coat,int shutter,bool shop)
            {
                var t=G(g,"Cumba",0,y,0);
                S(t,0,.38,.4,3.9,.76,.8,coat);
                S(t,0,2.69,.4,3.9,.62,.8,coat);
                B(t,0,-.075,.5,4.08,.15,.78,ivory);
                B(t,0,2.91,.865,4.16,.15,.13,walnut);
                foreach(int j in sides){
                    B(t,j*1.68,1.57,.4,.54,1.62,.8,ivory);
                    B(t,j*1.67,1.57,.86,.44,1.66,.12,shutter);
                    if(!shop) Rod(t,.085,walnut,V(j*1.57,-.95,0),V(j*1.57,-.55,.18),
                        V(j*1.57,-.31,.43),V(j*1.57,-.19,.72));
                }
                for(int i=-1;i<=1;i++){
                    Pane(t,i*.96,1.57,.8,.9,1.62,r.Next(3)==0);
                    if(i!=1) B(t,i*.96+.48,1.57,.72,.06,1.62,.16,ivory);
                }
            }

            public void House(double w,double d,int floors,int look,bool shop)
            {
                var coat=Coat(look);
                var lower=look==4?stone:coat;
                double y=shop?3.3:3,h=y+3*(floors-1),a=w/2;
                S(g,0,-1.6,-d/2,w+.12,3.2,d+.12,stone);
                if(!shop) K(g,0,(h-3.2)/2,-d/2,w,h+3.2,d);
                // Yan ve arka cephelerde tek sıra pencere boşluğu.
                double bottom=shop?y:0;
                for(int i=-1;i<=1;i++){
                    var t=G(g,"Dış duvar",i*a,0,i==0?-d:-d/2,i==0?180:i*90);
                    double span=i==0?w-.4:d;
                    if(!shop) S(t,0,1.5,-.1,span,3,.2,lower);
                    S(t,0,y+.5,-.1,span,1,.2,coat);
                    S(t,0,(h+y+2.2)/2,-.1,span,h-y-2.2,.2,coat);
                    foreach(int j in sides){
                        S(t,j*(span/4+.25),y+1.6,-.1,span/2-.5,1.2,.2,coat);
                    }
                    Pane(t,0,y+1.6,0,1,1.2,r.Next(4)==0,true);
                    B(t,0,y+.95,.08,1.16,.1,.16,ivory);
                }
                S(g,0,y+1.5,-.1,w-.4,3,.2,coat);
                for(double f=y;f<h;f+=3){
                    B(g,0,f,.055,w+.14,.14,.11,ivory);
                    foreach(int j in sides) B(g,j*(a+.055),f,-d/2,.11,.14,d,ivory);
                    B(g,0,f,-d-.055,w,.14,.11,ivory);
                }
                foreach(int j in sides) B(g,j*(a-.1),(bottom+h)/2,.066,.2,h-bottom,.132,ivory);
                Bay(y,coat,new[]{pine,red,blue,walnut,blue,pine}[look],shop);
                Roof(w,d,h);
                if(shop) return;
                if(floors==3){
                    S(g,0,6.5,-.1,w-.4,1,.2,coat);
                    S(g,0,8.7,-.1,w-.4,.6,.2,coat);
                    foreach(int j in sides)
                        S(g,j*(w/4+.55),7.7,-.1,w/2-1.5,1.4,.2,coat);
                    Pane(g,0,7.7,0,2.6,1.4,r.Next(2)==0);
                }
                double door=-a+.99, left=door+.58, right=a-.2, cx=(left+right)/2;
                S(g,(-a+.2+door-.58)/2,1.5,-.1,.21,3,.2,lower);
                S(g,door,2.79,-.1,1.16,.42,.2,lower);
                S(g,door,1.3,-.11,1.16,2.04,.16,Planks);
                Pane(g,door,2.45,0,1.16,.26,false,true);
                foreach(int j in sides) B(g,door+j*.54,1.3,.043,.08,2.04,.086,oak);
                for(int i=0;i<2;i++) S(g,door,.07+i*.14,.39-i*.17,1.4,.14,.78-i*.34,stone);
                double width=right-left;
                S(g,cx,.52,-.1,width,1.04,.2,lower);
                S(g,cx,2.67,-.1,width,.66,.2,lower);
                int n=w>=7?2:1;
                for(int i=0;i<n;i++){
                    double cell=width/n,x=left+(i+.5)*cell;
                    foreach(int j in sides) S(g,x+j*(cell+1.34)/4,1.69,-.1,(cell-1.34)/2,1.3,.2,lower);
                    Pane(g,x,1.69,0,1.34,1.3,false);
                    // Tek parça kıvrılmış demir ızgara.
                    var bars=new Vector3[12];
                    bars[0]=V(x-.5,.99,0);
                    for(int j=0;j<5;j++){
                        double u=x-.5+j*.25;
                        bars[1+2*j]=V(u,j%2==0?.99:2.39,.196);
                        bars[2+2*j]=V(u,j%2==0?2.39:.99,.196);
                    }
                    bars[11]=V(x+.5,2.39,0);
                    Rod(g,.022,ink,bars);
                }
                B(g,left+.21,1.96,.03,.33,.24,.06,blue);
                Sign(g,r.Next(1,99).ToString(),V(left+.21,1.96,.07),.15f,Rgb(ivory),180);
                if(look%2==0) Pot(g,a-.55,.43);
                else {
                    B(g,left+.2,1.3,.11,.35,.37,.22,red);
                    B(g,left+.2,1.39,.23,.26,.04,.02,ink);
                }
                if(look==5||look==2){
                    for(int i=0;i<3;i++) S(g,cx+i*.09,.32+.18*i,.012,1.22-.28*i,.18,.024,look==5?Brick:stone);
                }
                if(look==3||look==0)
                    for(int i=0;i<3;i++) O(g,a-.27+.11*Mathf.Sin(i*2),1.26+i*.76,.122,.36,.91,.27,i%2==0?pine:0x659544);
            }

            public void Store(int k,Transform night,Transform lit)
            {
                int accent=new[]{red,blue,pine,walnut}[k];
                int lining=new[]{0xf0cf9e,0xbcd5d5,0xf6f2d9,0xd4ad7e}[k];
                if(!checks) checks=Lit(Tex(128,(x,y)=>Rgb(x%32<2||y%32<2?0x979e91:
                    (x/32+y/32)%2==0?0x388573:0xf5f1d8)));
                var inside=k==2?checks:Plaster(lining);
                var outside=Plaster(colors[new[]{1,2,3,0}[k]]);
                S(g,0,.01,-3.5,7,.02,7,k==2?checks:k==3?Planks:TileFloor,true);
                S(g,0,3.35,-3.5,6.6,.1,6.6,Paint(ivory),true);
                void Panel(Transform p,double x,double w,double low,double high){
                    double mid=(low+high)/2;
                    S(p,x,mid,-.06,w,high-low,.12,outside,true);
                    S(p,x,mid,-.16,w,high-low,.08,inside,true);
                    if(low==.02) B(p,x,.105,-.22,w,.17,.04,walnut);
                }
                Panel(G(g,"Arka",0,0,-7,180),0,6.6,.02,3.3);
                foreach(int j in sides){
                    Panel(G(g,"Yan",3.5*j,0,-3.5,j*90),0,7,.02,3.3);
                    Panel(g,j*.91,.22,.02,2.3);
                    Panel(g,j*3.17,.26,.02,2.3);
                    Panel(g,j*2.03,2.02,.02,.52);
                    Block(g,V(j*2.03,1.41,-.065),V(2.02,1.78,.025),Bootstrap.Current.glass,0x91b3bb);
                    K(g,j*2.03,1.41,-.14,2.02,1.78,.09);
                    B(g,j*2.03,.49,.065,2.16,.1,.13,accent);
                    B(g,j*.89,1.16,.055,.18,2.28,.11,accent);
                    B(g,j*2.03,1.42,.025,.06,1.76,.05,accent);
                    Rod(g,.025,ink,V(j*2.94,2.36,0),V(j*2.94,2.48,1.04));
                }
                Panel(g,0,6.6,2.3,3.3);
                B(g,0,2.35,.055,2,.1,.11,accent);
                for(int i=0;i<16;i++){
                    int c=i%2==0?accent:ivory;
                    B(g,-3+i*.4,2.55,.55,.4,.1,1.1,c);
                    B(g,-3+i*.4,2.42,1.05,.4,.16,.1,c);
                }
                B(g,0,2.875,.09,5.36,.51,.18,walnut);
                B(g,0,2.875,.2,5.18,.43,.04,accent);
                Sign(g,new[]{"TAŞ FIRIN EMİNE","BERBER RIFAT","TURŞUCU NURİ","SAHAF MÜNİR"}[k],
                    V(0,2.875,.23),.35f,Rgb(ivory),180);
                LightAt(night,0,2.25,.74,1.5f);
                for(int i=0;i<2;i++){
                    double z=-1.7-2.6*i;
                    D(g,0,3.17,z,.04,.26,ink);
                    D(g,0,3,z,.45,.08,accent);
                    O(g,0,2.93,z,.26,.15,.26,warm,true);
                    LightAt(lit,0,2.74,z,2.2f);
                }
                // Kasa ve sağdaki kapalı dolap.
                S(g,-.3,.47,-5,3.8,.9,.8,k==2?checks:Planks,true);
                S(g,-.3,.97,-5,3.8,.1,.8,k==3?Planks:Marble,true);
                S(g,2.45,.52,-5,1.7,1,.74,Paint(accent),true);
                foreach(int j in sides){
                    B(g,2.45+j*.41,.52,-4.61,.78,.88,.04,oak);
                    O(g,2.45+j*.1,.63,-4.56,.07,.07,.07,brass);
                }
                B(g,1.05,1.13,-5,.48,.22,.35,ink);
                B(g,1.05,1.31,-5.08,.4,.14,.14,steel);
                for(int i=0;i<5;i++) B(g,.89+.08*i,1.26,-4.91,.05,.04,.05,i==4?red:ivory);
                if(k==0) Bakery();
                if(k==1) Barber();
                if(k==2) Pickles();
                if(k==3) Books();
            }

            // Rafların yerel önü koridora bakar.
            Transform Shelf(int side,double z,double width,int rows,double pitch)
            {
                var p=G(g,"Raf",side*3.3,0,z,-90*side);
                double h=.4+(rows-1)*pitch+.38;
                K(p,0,h/2,.24,width,h,.48);
                foreach(int j in sides) B(p,j*(width/2-.04),h/2+.02,.24,.08,h,.48,walnut);
                for(int i=0;i<rows;i++) S(p,0,.36+pitch*i,.24,width-.16,.08,.48,Planks);
                return p;
            }

            void Bakery()
            {
                S(g,0,1.42,-6.69,3.56,2.8,.22,Brick,true);
                B(g,0,1.12,-6.56,1.72,.58,.04,ink);
                O(g,0,1.41,-6.515,1.72,1.53,.04,ink);
                for(int i=0;i<=14;i++){
                    float a=Mathf.PI*i/14;
                    B(g,.98*Mathf.Cos(a),1.41+.98*Mathf.Sin(a),-6.505,.23,.19,.15,i%2==0?clay:0xdf8750)
                        .localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg);
                }
                for(int i=-4;i<=4;i++){
                    double h=.28+r.NextDouble()*.49;
                    O(g,i*.18,.87+h/2,-6.46,.18,h,.1,i%2==0?0xff832b:warm,true);
                }
                for(int i=0;i<4;i++) for(int j=0;j<5-i;j++)
                    Rod(g,.103,oak,V(1.97+j*.22+i*.11,.13+.2*i,-6.77),V(1.97+j*.22+i*.11,.13+.2*i,-5.61));
                K(g,2.42,.45,-6.19,1.12,.86,1.16);
                Rod(g,.036,oak,V(-2.13,.02,-6.2),V(-2.13,2,-6.5));
                O(g,-2.13,2.29,-6.5,.51,.64,.09,oak);
                var rack=Shelf(-1,-2.53,3.46,4,.54);
                for(int i=0;i<4;i++) for(int j=-3;j<=3;j++){
                    double x=j*.45,y=.53+i*.54;
                    O(rack,x,y,.25,.39,.26,.42,0xd88934);
                    for(int m=-1;m<=1;m++) O(rack,x+m*.082,y+.105,.25,.036,.057,.21,0xffd488);
                }
                for(int j=0;j<2;j++){
                    double x=-1.61+j*.9;
                    B(g,x,1.045,-5,.84,.05,.66,steel);
                    for(int i=0;i<6;i++) O(g,x-.26+i%3*.26,1.15,-5.15+i/3*.3,.24,.16,.26,0xe39742);
                    O(g,2.68,.49,-2.4-j*.95,.84,.94,.87,ivory);
                    D(g,2.68,.98,-2.4-j*.95,.31,.13,oak);
                }
                K(g,2.68,.49,-2.875,.84,.94,1.82);
                D(g,.24,1.46,-5,.04,.88,brass);
                D(g,.24,1.05,-5,.42,.06,walnut);
                var rings=G(g,"Simit",.24,1.12,-5);
                rings.localRotation=Quaternion.Euler(90,0,0);
                for(int i=0;i<7;i++) Loop(rings,0,0,-i*.08,.16,.04,oak);
            }

            void Barber()
            {
                for(int i=0;i<2;i++){
                    var t=G(g,"Berber koltuğu",-3.3,0,-1.42-i*2.07,90);
                    B(t,0,1.86,.045,1.76,1.92,.09,walnut);
                    S(t,0,1.86,.105,1.61,1.77,.03,Finish(0xabbcc3,.91f,.46f));
                    B(t,0,.94,.32,1.86,.08,.4,oak);
                    K(t,0,.5,.26,1.86,.96,.52);
                    for(int j=0;j<4;j++){
                        D(t,-.69+j*.21,1.11,.31,.145,.26,hues[j]);
                        D(t,-.69+j*.21,1.28,.31,.07,.08,brass);
                        B(t,.55,1.02+j*.08,.33,.54,.08,.31,j%2==0?ivory:blue);
                    }
                    D(t,0,.08,1.56,.81,.12,steel);
                    D(t,0,.36,1.56,.21,.44,steel);
                    B(t,0,.69,1.56,.86,.22,.82,red);
                    B(t,0,1.11,2.07,.86,.92,.2,red);
                    B(t,0,1.68,2.07,.52,.22,.19,walnut);
                    foreach(int j in sides) Rod(t,.05,steel,V(j*.38,.8,1.28),V(j*.38,1,1.28),V(j*.38,1,1.95));
                    B(t,0,.27,.91,.59,.06,.34,steel);
                    Rod(t,.04,steel,V(0,.3,.98),V(0,.58,1.32));
                    K(t,0,.78,1.57,.92,1.52,1.23);
                }
                S(g,2.86,.24,-2.46,.78,.44,3.32,Planks,true);
                B(g,2.86,.54,-2.46,.78,.16,3.32,pine);
                B(g,3.18,.97,-2.46,.2,.7,3.32,pine);
                for(int i=0;i<4;i++) B(g,2.81,.64+i*.04,-1.32,.43,.04,.54,hues[i]);
                B(g,1.075,1.63,.215,.34,.15,.21,ink);
                var pole=G(g,"Berber direği",1.19,1.63,.44);
                D(pole,0,0,0,.22,1.08,ivory);
                foreach(int j in sides){
                    D(pole,0,j*.59,0,.32,.1,steel);
                    var path=new Vector3[65];
                    for(int i=0;i<=64;i++){
                        float a=i*Mathf.PI/8;
                        path[i]=V(j*.112*Mathf.Cos(a),-.5+i/64.0,j*.112*Mathf.Sin(a));
                    }
                    Rod(pole,.034,j==1?red:blue,path);
                }
            }

            void Pickles()
            {
                int[] food={0x679634,0xd83a21,0xffcf36,0x812458};
                foreach(int side in sides){
                    var t=Shelf(side,-2.45,3.65,5,.52);
                    for(int i=0;i<5;i++) for(int j=0;j<8;j++){
                        double x=(j-3.5)*.425,y=.4+i*.52;
                        int c=food[(j+i+(side+1))%4];
                        D(t,x,y+.19,.26,.34,.38,Darker(c,.78f));
                        D(t,x,y+.405,.26,.31,.05,brass);
                        for(int m=-1;m<=1;m++)
                            O(t,x+m*.08,y+.19,.412-.02*m*m,.073,.24,.06,c);
                        B(t,x,y+.19,.45,.18,.085,.015,ivory);
                    }
                    double xx=side*2.31;
                    O(g,xx,.56,-3.6,.87,1.08,.87,side==1?clay:pine);
                    D(g,xx,1.11,-3.6,.51,.15,oak);
                    D(g,xx,1.21,-3.6,.61,.05,walnut);
                    K(g,xx,.61,-3.6,.86,1.18,.86);
                }
                void Barrel(double x,double y,double z){
                    D(g,x,y+.53,z,.84,1.06,oak);
                    for(int i=0;i<3;i++) D(g,x,y+.11+i*.42,z,.88,.074,ink);
                    D(g,x,y+1.09,z,.86,.06,walnut);
                }
                Barrel(2.3,.02,-1.34);
                K(g,2.3,.58,-1.34,.89,1.12,.89);
                Barrel(-1.57,1.02,-5);
                Rod(g,.047,brass,V(-1.57,1.36,-4.58),V(-1.57,1.36,-4.39),V(-1.57,1.26,-4.39));
                Rod(g,.025,brass,V(-1.57,1.4,-4.46),V(-1.57,1.52,-4.46));
                B(g,-1.57,1.54,-4.46,.19,.04,.055,brass);
                Sign(g,"ŞALGAM",V(-1.57,1.76,-4.56),.136f,Rgb(ivory),180);
                for(int i=0;i<6;i++){
                    double x=-.73+.28*(i%3),z=-4.82-i/3*.31;
                    D(g,x,1.12,z,.155,.2,0xcad9d8);
                    D(g,x,1.224,z,.13,.008,0x872041);
                }
            }

            void Books()
            {
                void Stack(double x,double y,double z,int n){
                    for(int i=0;i<n;i++){
                        var book=G(g,"Cilt",x,y+.043+i*.086,z,r.Next(-11,12));
                        B(book,0,0,0,.5,.086,.36,hues[r.Next(7)]);
                        B(book,0,0,.185,.45,.055,.01,ivory);
                    }
                }
                foreach(int j in sides){
                    var t=Shelf(j,j==1?-3.23:-2.43,j==1?2.45:3.88,7,.412);
                    for(int i=0;i<7;i++){
                        double x=j==1?-1.11:-1.83;
                        double end=-x;
                        while(x<end-.18){
                            double w=.09+r.NextDouble()*.095,h=.22+r.NextDouble()*.105;
                            int c=hues[r.Next(7)];
                            B(t,x+w/2,.4+.412*i+h/2,.267,w-.006,h,.345,c);
                            B(t,x+w/2,.45+.412*i,.445,w-.02,.021,.011,brass);
                            x+=w;
                        }
                    }
                    Stack(j*2.44,.02,-3.82,11);
                    Stack(j*2.42,.02,-3.24,6);
                    K(g,j*2.44,.48,-3.55,.58,.92,1.04);
                }
                foreach(int j in sides)
                    Rod(g,.042,oak,V(-1.81,.02,-1.74+j*.31),V(-2.82,3.09,-1.74+j*.31));
                for(int i=0;i<9;i++) B(g,-1.91-.107*i,.32+.325*i,-1.74,.093,.063,.54,oak);
                K(g,-2.3,1.55,-1.74,1,3.06,.72);
                Stack(-1.74,1.02,-5,5);
                Stack(-1.06,1.02,-5,3);
                var chair=G(g,"Okuma köşesi",2.21,0,-1.2,-115);
                S(chair,0,.31,0,1,.58,.89,Velvet,true);
                B(chair,0,.93,-.52,1.12,1.06,.15,pine);
                foreach(int j in sides) B(chair,j*.54,.48,0,.17,.92,.88,pine);
                D(g,1.28,.067,-1,.43,.094,walnut);
                D(g,1.28,.93,-1,.046,1.632,brass);
                D(g,1.28,1.9,-1,.55,.31,warm);
                O(g,1.28,1.7,-1,.16,.16,.16,warm,true);
                O(g,1.52,.14,-2.38,.95,.28,.72,red);
                D(g,2.44,1.08,-5,.52,.12,walnut);
                D(g,2.44,1.23,-5,.08,.18,brass);
                O(g,2.44,1.72,-5,.8,.8,.8,0x478698);
                Loop(g,2.44,1.72,-5,.44,.021,brass);
                for(int i=0;i<6;i++){
                    float a=i*1.65f;
                    O(g,2.44+.36*Mathf.Cos(a),1.78+.095*Mathf.Sin(3*a),-5+.36*Mathf.Sin(a),.16,.24,.16,0xb4ab68);
                }
                for(int i=-1;i<=1;i++){
                    var frame=G(g,"Eski harita",i*2,1.98,-6.8);
                    B(frame,0,0,.04,1.69,1.32,.08,walnut);
                    B(frame,0,0,.09,1.53,1.16,.02,0xe4c68c);
                    for(int m=0;m<5;m++){
                        double y=r.NextDouble()*.62-.31;
                        O(frame,-.55+.27*m,y,.111,.34,.44,.018,hues[(m+3)%7]);
                    }
                    Rod(frame,.012,walnut,V(-.69,-.37,.13),V(-.27,.13,.13),V(.24,-.18,.13),V(.67,.4,.13));
                    Sign(frame,new[]{"Haliç","Boğaziçi","Adalar"}[i+1],V(0,.45,.14),.14f,Rgb(walnut),180);
                }
            }

            void Garland(Vector3 a,Vector3 b,int count,float sag)
            {
                var points=new Vector3[count+1];
                for(int i=0;i<=count;i++){
                    float t=(float)i/count;
                    var v=Vector3.Lerp(a,b,t)-Vector3.up*(4*sag*t*(1-t));
                    points[i]=v;
                    if(i==0||i==count) continue;
                    D(g,v.x,v.y-.054,v.z,.076,.108,ink);
                    O(g,v.x,v.y-.18,v.z,.17,.2,.17,new[]{0xff7347,warm,0x66eee1,0xff95b8}[i%4],true);
                }
                Rod(g,.018,ink,points);
            }

            void PlaneTree()
            {
                var t=G(g,"Ulu çınar",0,0,1);
                Rod(t,.66,0x745139,V(0,0,0),V(.06,2,0),V(-.14,4.3,0),V(0,6.4,0));
                K(t,0,2.14,0,1.32,4.28,1.32);
                for(int i=0;i<16;i++){
                    var p=G(t,"Oturak",0,0,0,i*22.5);
                    B(p,0,.48,1.24,.39,.12,.52,oak);
                    B(p,0,.21,1.24,.18,.42,.31,walnut);
                    K(p,0,.27,1.24,.46,.54,.52);
                    if(i%2==1) continue;
                    double y=6.1+r.NextDouble();
                    Rod(p,.22,0x79523b,V(0,4.42,.28),V(0,5.12,1.46),V(0,y,3.35));
                    O(p,0,y+.62,3,3.96,3.51,4,i%4==0?0x53833d:0x779b3f);
                    O(p,.91,y+1.67,2,3.4,3.42,3.4,0x8bab48);
                }
                O(t,0,8.44,0,5.75,4.68,5.75,0x638f36);
                Rod(t,.077,walnut,V(0,5.12,1.46),V(.66,4.87,2.58),V(.92,4.89,3.35));
                var kite=G(t,"Uçurtma",.92,4.89,3.35,24);
                B(kite,0,0,.09,.72,.72,.046,red).localRotation=Quaternion.Euler(0,0,45);
                B(kite,0,0,.13,.034,1,.034,ivory);
                B(kite,0,0,.16,1,.034,.026,brass);
                Rod(kite,.013,ivory,V(0,-.5,.1),V(.32,-.92,.1),V(.16,-1.37,.1),V(.5,-1.72,.1));
                O(kite,.32,-.92,.1,.21,.09,.07,blue);
                O(kite,.16,-1.37,.1,.21,.09,.07,red);
                foreach(int j in sides){
                    Garland(V(j*.49,4.42,.62),V(j*5.2,3.32,-11),14,.73f);
                    Garland(V(j*.6,4.54,1),V(j*13,3.32,-1.2),15,.76f);
                }
            }

            void Terrace()
            {
                // Yangın Kulesi'nin kapısı önünde korkuluk kesilir.
                foreach(var (x0,x1) in new[]{(-13.0,-6.7),(-5.1,13.0)}){
                    S(g,(x0+x1)/2,.47,10.6,x1-x0,.94,.38,stone);
                    S(g,(x0+x1)/2,.995,10.6,x1-x0,.11,.54,Marble);
                    K(g,(x0+x1)/2,.525,10.6,x1-x0,1.05,.54);
                }
                for(int i=-1;i<=1;i++){
                    var t=G(g,"Seyir bankı",i*3.74,0,8.47);
                    foreach(int j in sides){
                        B(t,j*.88,.21,0,.14,.42,.56,ink);
                        B(t,j*.88,.77,-.35,.084,.7,.084,ink);
                    }
                    for(int m=-1;m<=1;m++){
                        B(t,0,.47,.193*m,2.28,.1,.18,oak);
                        B(t,0,.84+.17*m,-.43,2.28,.15,.076,oak);
                    }
                    K(t,0,.54,-.09,2.3,1.08,.77);
                }
                foreach(int j in sides){
                    var t=G(g,"Seyir dürbünü",j*2.23,0,9.65,j*14);
                    D(t,0,.06,0,.49,.12,ink);
                    D(t,0,.71,0,.13,1.18,steel);
                    B(t,0,1.36,0,.44,.34,.34,blue);
                    B(t,0,1.32,-.184,.13,.026,.028,brass);
                    foreach(int m in sides){
                        Rod(t,.091,steel,V(m*.104,1.49,-.34),V(m*.104,1.53,.37));
                        Rod(t,.069,ink,V(m*.104,1.49,-.39),V(m*.104,1.49,-.34));
                    }
                    K(t,0,.8,0,.48,1.6,.61);
                }
                D(g,-6.68,1.4,8,.12,2.8,pine);
                K(g,-6.68,1.4,8,.15,2.8,.15);
                for(int i=0;i<2;i++){
                    var t=G(g,"Yön levhası",-6.68,2.58-i*.46,8,180+i*32);
                    B(t,0,0,.117,1.96,.36,.11,pine);
                    Sign(t,i==0?"ÇARŞI  →":"←  İSKELE",V(0,0,.18),.215f,Rgb(ivory),180);
                }
            }

            void Fountain()
            {
                var t=G(g,"Yokuş Çeşmesi",-9,0,7,180);
                S(t,0,1.58,-.34,2.94,3.16,.68,stone,true);
                S(t,0,1.46,.06,2.36,2.92,.12,Marble);
                S(t,0,3.26,-.32,3.2,.2,.94,Marble);
                foreach(int j in sides){
                    S(t,j*1.06,.86,.205,.21,1.72,.17,Marble);
                    D(t,j*1.06,1.76,.21,.33,.08,brass);
                    O(t,j*1.17,3.54,-.32,.37,.36,.37,ivory);
                }
                for(int i=0;i<17;i++){
                    float a=(i+.5f)*Mathf.PI/17;
                    B(t,1.06*Mathf.Cos(a),1.8+1.06*Mathf.Sin(a),.21,.22,.187,.18,i%2==0?ivory:0xbaac91)
                        .localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg);
                }
                B(t,0,2.12,.15,1.56,.36,.06,pine);
                Sign(t,"YOKUŞ ÇEŞMESİ",V(0,2.12,.19),.17f,Rgb(ivory),180);
                Loop(t,0,1.34,.16,.24,.037,brass);
                Rod(t,.058,brass,V(0,1.34,.12),V(0,1.34,.61),V(0,1.2,.61));
                D(t,0,1.48,.43,.055,.18,brass);
                B(t,0,1.59,.43,.26,.04,.065,brass);
                S(t,0,.18,.58,1.58,.36,.92,Marble,true);
                S(t,0,.49,.975,1.58,.26,.13,Marble,true);
                foreach(int j in sides) S(t,j*.725,.49,.515,.13,.26,.79,Marble,true);
                B(t,0,.428,.515,1.32,.136,.79,0x6eb7b9);
            }

            void Garden()
            {
                foreach(int j in sides){
                    foreach(int m in sides){
                        var t=G(g,"Çay masası",8+j*1.53,0,6.5+m*1.25,30*j);
                        D(t,0,.06,0,.51,.12,ink);
                        D(t,0,.4,0,.1,.56,ink);
                        D(t,0,.72,0,1.02,.08,walnut);
                        K(t,0,.38,0,1,.76,1);
                        for(int i=0;i<3;i++){
                            var p=G(t,"Hasır tabure",0,0,0,120*i);
                            foreach(int u in sides) foreach(int v in sides)
                                B(p,u*.14,.185,.91+v*.14,.055,.37,.055,oak);
                            for(int q=-3;q<=3;q++) B(p,.059*q,.41,.91,.056,.08,.43,q%2==0?0xe7b963:0xc98d41);
                            K(p,0,.225,.91,.43,.45,.43);
                            D(p,0,.775,.29,.21,.03,ivory);
                            O(p,0,.84,.29,.109,.11,.109,0x8f321d);
                            D(p,0,.914,.29,.083,.065,0xb4441b);
                            D(p,0,.954,.29,.108,.015,ivory);
                        }
                    }
                    double x=8+j*3;
                    D(g,x,1.78,6.5,.092,3.56,pine);
                    K(g,x,1.78,6.5,.11,3.56,.11);
                    foreach(int m in sides){
                        D(g,x,1.78,6.5+m*2.24,.092,3.56,pine);
                        K(g,x,1.78,6.5+m*2.24,.11,3.56,.11);
                    }
                    Garland(V(x,3.51,4.26),V(x,3.51,6.5),4,.19f);
                    Garland(V(x,3.51,6.5),V(x,3.51,8.74),4,.19f);
                }
                for(int i=-1;i<=1;i++) Garland(V(5,3.5,6.5+i*2.24),V(11,3.5,6.5+i*2.24),10,.44f);
                var cart=G(g,"Çay ocağı",8,0,9.2,180);
                S(cart,0,.64,0,2,.8,.83,Paint(red),true);
                S(cart,0,1.09,0,2.16,.1,.92,Steel);
                foreach(int j in sides) foreach(int m in sides)
                    Rod(cart,.2,ink,V(j*.78,.2,m*.42),V(j*.78,.2,m*.51));
                Sign(cart,"ÇAY OCAĞI",V(0,.72,.426),.24f,Rgb(ivory),180);
                D(cart,0,1.22,0,.48,.16,walnut);
                O(cart,0,1.64,0,.68,.7,.66,brass);
                D(cart,0,2,0,.5,.09,walnut);
                D(cart,0,2.18,0,.16,.27,brass);
                Rod(cart,.032,brass,V(0,1.57,.31),V(0,1.57,.5),V(0,1.44,.5));
                foreach(int j in sides){
                    Loop(cart,j*.37,1.77,0,.114,.025,walnut);
                    D(cart,j*.76,1.23,0,.23,.18,ivory);
                }
            }

            void Bicycle()
            {
                var t=G(g,"Bisiklet",-10.76,0,10.05,0);
                foreach(int j in sides){
                    Loop(t,j*.68,.38,0,.35,.03,ink);
                    for(int i=0;i<6;i++){
                        float a=i*Mathf.PI/6;
                        var h=V(.33*Mathf.Cos(a),.33*Mathf.Sin(a),0);
                        var c=V(j*.68,.38,0);
                        Rod(t,.007,steel,c-h,c+h);
                    }
                }
                var hub=V(-.11,.34,.049);
                var seat=V(-.26,.91,.049);
                var fork=V(.48,.94,.049);
                Rod(t,.032,red,V(-.68,.38,.049),seat,hub,V(-.68,.38,.049));
                Rod(t,.032,red,seat,fork,hub);
                Rod(t,.027,steel,V(.68,.38,.049),fork,V(.43,1.16,.049));
                B(t,.43,1.18,.049,.04,.04,.46,ink);
                B(t,-.26,.97,.049,.33,.09,.17,walnut);
                Loop(t,-.11,.34,.092,.116,.019,steel);
                K(t,0,.55,0,2.1,1.1,.39);
            }

            public void Square(Transform night)
            {
                Coat(0);
                PlaneTree();
                Terrace();
                Fountain();
                Garden();
                Bicycle();
                LightAt(night,-1.4,4.51,1,3);
                LightAt(night,1.4,4.51,1,3);
                LightAt(night,-9,2.6,5.95,2);
                LightAt(night,8,2.88,6.5,2.6f);
                foreach(int j in sides){
                    Pot(g,j*4.15,-7.8);
                    Pot(g,j*11.87,8.74);
                    var t=G(g,"Boyacı sandığı",j*3.35,0,-2.55,j*32);
                    S(t,0,.22,0,1.08,.44,.59,Planks,true);
                    B(t,0,.52,0,.24,.16,.21,brass);
                    B(t,0,.64,0,.26,.08,.44,walnut);
                    foreach(int m in sides){
                        D(t,m*.35,.51,.1,.19,.14,ink);
                        D(t,m*.35,.6,.1,.2,.04,brass);
                        B(t,m*.35,.5,-.143,.25,.12,.12,oak);
                    }
                }
                var chalk=G(g,"Seksek",-7,0,-7.8,13);
                int number=1;
                for(int i=0;i<7;i++){
                    int n=i==1||i==4||i==6?2:1;
                    for(int j=0;j<n;j++){
                        double x=(j-(n-1)*.5)*.64,z=i*.64;
                        foreach(int m in sides){
                            B(chalk,x+m*.303,.009,z,.024,.01,.63,ivory);
                            B(chalk,x,.009,z+m*.303,.58,.01,.024,ivory);
                        }
                        Sign(chalk,(number++).ToString(),V(x,.018,z),.34f,Rgb(ivory))
                            .transform.localRotation=Quaternion.Euler(90,0,0);
                    }
                }
            }
        }
    }
}
