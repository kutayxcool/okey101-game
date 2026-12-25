using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;
using static System.Math;

namespace Okey.Game
{
    internal static partial class CityBazaar
    {
        static void Site(Transform g, Transform night, Transform lit, System.Random r)
        {
            const int gold=0xe4af49, brass=0xb47a33, copper=0xc56a42, cream=0xffedc8,
                blue=0x193457, red=0xa1392e, green=0x105549, wood=0x713a25, oak=0xad673a,
                ink=0x302329, lead=0x636f7b, pink=0xf1adc0, warm=0xffda87, marble=0xebe3d6;
            int[] sides={-1,1}, colors={red,blue,0x1da8a5,gold,0x8e4073,green,pink,0xee7532};
            int Hue(int i)=>colors[i%colors.Length];
            Vector3 V(double x,double y,double z)=>P((float)x,(float)y,(float)z);
            Transform G(Transform t,string n,double x,double y,double z,double a=0)
                =>Group(t,n,V(x,y,z),(float)a);
            Transform B(Transform t,double x,double y,double z,double w,double h,double d,int c,bool glow=false)
                =>Box(t,V(x,y,z),V(w,h,d),c,glow);
            Transform S(Transform t,double x,double y,double z,double w,double h,double d,Material m,double tile=1,bool solid=true)
                =>Slab(t,V(x,y,z),V(w,h,d),m,(float)tile,solid);
            void K(Transform t,double x,double y,double z,double w,double h,double d)
                =>Blocker(t,V(x,y,z),V(w,h,d));
            Transform D(Transform t,double x,double y,double z,double w,double h,int c)
                =>Disc(t,V(x,y,z),(float)w,(float)h,c);
            void Orb(Transform t,double x,double y,double z,double w,double h,int c,bool glow=false)
                =>Ball(t,V(x,y,z),V(w,h,w),c,glow);
            void Line(Transform t,Vector3 a,Vector3 b,double rad,int c)
                =>Put(t,"Çubuk",Tube(new[]{a,b},(float)rad),Paint(c));
            void Text(Transform t,string s,double x,double y,double z,double h,bool outside=false)
                =>Sign(t,s,V(x,y,z),(float)h,Rgb(0xffda80),outside?180:0);
            var glass=Bootstrap.Current.glass;
            var stone=Lit(Tex(256,(x,y)=>{
                int u=(x+64*(y/64%2))%128;
                return Rgb(u<3||y%64<3?0x847665:0xcbb799)*(.95f+.04f*Mathf.Sin(x*17+y*31)+.04f*Mathf.Cos(y/64*4+u/32));
            }),.24f);
            var floor=Lit(Tex(256,(x,y)=>Rgb(x%128<2||y%128<2?0x575450:0xaba9a3)*
                (.96f+.04f*Mathf.Cos(.074f*x+.049f*y)+.024f*Mathf.Sin(x*19+y*13))),.76f);
            var parquet=Lit(Tex(256,(x,y)=>Rgb(y%32<2||(x+y/32*73)%256<2?0x603420:0xb87748)*
                (.94f+.06f*Mathf.Sin(y*4+.9f*Mathf.Sin(x*.074f))+.05f*Mathf.Cos(y/32*6))),.46f);
            var motif=Lit(Tex(128,(x,y)=>{
                int a=Abs(x-64)+Abs(y-64);
                return Rgb(a<15||Abs(a-46)<6||a>108?gold:a<46?red:blue);
            }));
            var candy=Lit(Tex(128,(x,y)=>Rgb(Abs(x-64)+Abs(y-64)<38||x<4||y<4?pink:cream)),.55f);

            // Eğri yüzeyler için sıralı dörtgen ağı.
            void Skin(Transform t,string name,int nx,int ny,System.Func<int,int,Vector3> point,
                      Material mat,bool flip=false,double repeat=1)
            {
                var v=new Vector3[(nx+1)*(ny+1)];
                var uv=new Vector2[v.Length];
                var tri=new int[nx*ny*6];
                int k=0;
                for(int j=0;j<=ny;j++)
                for(int i=0;i<=nx;i++)
                {
                    int a=j*(nx+1)+i;
                    v[a]=point(i,j);
                    uv[a]=new Vector2((float)(repeat*i/nx),(float)j/ny);
                    if(i==nx||j==ny) continue;
                    int b=a+1,c=a+nx+1,d=c+1;
                    tri[k++]=a; tri[k++]=flip?c:b; tri[k++]=flip?b:c;
                    tri[k++]=d; tri[k++]=flip?b:c; tri[k++]=flip?c:b;
                }
                var mesh=new Mesh{vertices=v,uv=uv,triangles=tri};
                mesh.RecalculateNormals();
                Put(t,name,mesh,mat);
            }
            void Pane(Transform t,double x,double y,double z,double w,double h)
            {
                S(t,x,y,z,w,h,.024,glass,1,false);
                K(t,x,y,z+.03,w,h,.036);
            }
            void RingAt(Transform t,double x,double y,double z,double radius,double thick,int c,bool vertical=false)
            {
                var path=new Vector3[24];
                for(int i=0;i<24;i++){
                    double a=i*PI/12,b=radius*Sin(a);
                    path[i]=V(x+radius*Cos(a),y+(vertical?b:0),z+(vertical?0:b));
                }
                Put(t,"Halka",Tube(path,(float)thick,6,true),Paint(c));
            }
            void Rug(Transform t,double x,double y,double z,double w,double d,int c,bool hanging=false)
            {
                var q=G(t,"Kilim",x,y,z);
                if(hanging) q.localRotation=Quaternion.Euler(-90,0,0);
                B(q,0,0,0,w,.016,d,c);
                S(q,0,.012,0,w-.12,.008,d-.12,motif,.44,false);
                foreach(int s in sides)
                for(int i=0;i<14;i++) B(q,w*((i+.5)/14-.5),0,s*(d/2+.032),.022,.01,.064,cream);
            }
            void Tray(Transform t,double x,double y,double z,double w,int c=copper)
            {
                D(t,x,y+.015,z,w,.03,c);
                RingAt(t,x,y+.043,z,w/2-.015,.014,gold);
            }
            void Sack(Transform t,double x,double y,double z,int c)
            {
                D(t,x,y+.29,z,.52,.58,0xc89f69);
                RingAt(t,x,y+.58,z,.26,.026,cream);
                Put(t,"Baharat",Lathe(new Vector2(248,580),new Vector2(10,825),new Vector2(0,826)),Paint(c),V(x,y,z));
                K(t,x,y+.3,z,.51,.6,.51);
            }
            void Plate(Transform t,double x,double y,double z,int c)
            {
                for(int i=0;i<4;i++)
                    D(t,x,y,z-.016*i,.34-.084*i,.016,new[]{cream,c,cream,blue}[i]).localEulerAngles=P(90,0,0);
            }
            void Lantern(Transform t,double x,double top,double z,double y,int c)
            {
                if(top>y+.212) D(t,x,(top+y+.212)/2,z,.016,top-y-.212,brass);
                Orb(t,x,y,z,.28,.36,c,true);
                foreach(int s in sides) D(t,x,y+s*.196,z,.15,.032,gold);
                RingAt(t,x,y,z,.146,.009,brass);
            }
            void Roll(Transform t,double x,double y,double z,double h,int c)
            {
                D(t,x,y+h/2,z,.24,h,c);
                D(t,x,y+h+.008,z,.146,.016,cream);
                foreach(double f in new[]{.18,.82}) RingAt(t,x,y+h*f,z,.13,.01,gold);
            }
            void Jar(Transform t,double x,double y,double z,int c)
            {
                Disc(t,V(x,y+.16,z),.22f,.32f,cream).GetComponent<Renderer>().sharedMaterial=glass;
                D(t,x,y+.137,z,.196,.264,c);
                D(t,x,y+.34,z,.23,.04,brass);
            }
            void Bag(Transform t,double x,double y,double z,int c)
            {
                B(t,x,y+.14,z,.37,.28,.17,c);
                B(t,x,y+.2,z-.096,.35,.13,.022,wood);
                B(t,x,y+.14,z-.119,.048,.05,.024,gold);
                Line(t,V(x-.11,y+.28,z),V(x,y+.4,z),.014,wood);
                Line(t,V(x,y+.4,z),V(x+.11,y+.28,z),.014,wood);
            }
            void Toy(Transform t,double x,double y,double z,int c)
            {
                B(t,x,y+.14,z,.36,.12,.18,c);
                B(t,x+.04,y+.25,z,.19,.10,.16,cream);
                foreach(int s in sides) foreach(int u in sides)
                    D(t,x+s*.11,y+.067,z+u*.107,.134,.034,ink).localEulerAngles=P(90,0,0);
            }


            // Yerel +Z dükkânın içine gider.
            string[] names={
                "Kilimci Meral","Bakırcı Remzi","Çinici Ceren","Fenerci İlyas","Şalcı Nevin","Çantacı Ferit","Pipocu Rıza","Takıcı Lale","Sabuncu Ayşe","Oyuncakçı Cem",
                "Halıcı Vefa","Pirinççi Saim","Çinici Seda","Fenerci Akın","Kumaşçı Duru","Derici Naci","Nargileci Ali","Boncukçu Ece","Sabuncu İnci","Oyuncakçı Efe",
                "Kilimci Özlem","Bakırcı Kaya","Çinici Oya","Fenerci Tuna","Şalcı Aslı","Çantacı Arif","Pipocu Zeki","Takıcı Yıldız","Sabuncu Elif","Oyuncakçı Can"};
            void Arch(Transform t,double w,double baseY,double rise,double top,double depth,int c,bool pointed)
            {
                double Y(int i){
                    double f=Abs(i/12.0-1);
                    return baseY+rise*(pointed?Sqrt(Max(0,1-f)) : Sqrt(Max(0,1-f*f)));
                }
                double X(int i)=>w*(i/24.0-.5);
                foreach(int s in new[]{0,1})
                    Skin(t,"Kemer alınlığı",24,1,(i,j)=>V(X(i),j==0?Y(i):top,s*depth),Paint(c),s==0);
                Skin(t,"Kemer içi",24,1,(i,j)=>V(X(i),Y(i),j*depth),Paint(oak));
                Skin(t,"Kilit taşı",24,1,(i,j)=>V(X(i),Y(i)+j*.106,-.012),Paint(pointed?gold:oak),true);
                K(t,0,(top+baseY+rise)/2,depth/2,w,top-baseY-rise,depth);
            }
            void Board(Transform t,string label,double width,double y)
            {
                B(t,0,y,-.055,width,.45,.11,brass);
                B(t,0,y,-.12,width-.07,.38,.02,green);
                Text(t,label,0,y,-.14,.205);
            }
            void Stall(Transform t,double w,int n,bool window)
            {
                foreach(int s in sides){
                    S(t,s*(w+2.9)/4,1.76,.1,(w-2.9)/2,3.28,.2,Paint(wood));
                    B(t,s*1.517,1.29,-.036,.134,2.34,.072,oak);
                    B(t,s*1.517,2.42,-.05,.18,.08,.1,gold);
                    S(t,s*(w/2-.05),1.76,.75,.1,3.28,1.1,Paint(oak));
                }
                Arch(t,2.9,2.14,.68,3.4,.2,wood,false);
                Board(t,names[n],2.65,3.11);
                K(t,0,1.47,.04,2.9,2.7,.08);
                if(window){
                    foreach(int s in sides) S(t,s*(w+1)/4,1.76,1.35,(w-1)/2,3.28,.1,Paint(wood));
                    S(t,0,1.06,1.35,1,1.88,.1,Paint(wood));
                    S(t,0,3.14,1.35,1,.52,.1,Paint(wood));
                    B(t,0,1.963,1.235,1.16,.074,.13,oak);
                }else S(t,0,1.76,1.35,w,3.28,.1,Paint(wood));
                B(t,0,.19,1.28,w-.22,.14,.04,oak);
                if(n%10==3) B(t,0,3.36,1.04,2.62,.08,.08,brass);
                S(t,0,.56,.36,2.84,.88,.86,Paint(oak));
                B(t,0,1.04,.36,2.88,.08,.9,wood);
                S(t,0,.6,-.079,2.67,.58,.018,motif,.55,false);
                for(int j=0;j<3;j++){
                    double y=1.08+j*.52,z=j==0?.22:1.04;
                    if(j>0) B(t,0,y-.035,1.06,2.72,.07,.48,oak);
                    for(int i=0;i<5;i++){
                        double x=(i-2)*.525;
                        int c=Hue(n+i+j*3);
                        switch(n%10){
                            case 0:
                                for(int a=0;a<3;a++) Rug(t,x,y+.008+a*.024,z,.45,.34,Hue(i+j+a));
                                break;
                            case 1:
                                for(int a=0;a<=i%3;a++) Tray(t,x,y+a*.057,z,.42-a*.035,a==1?brass:copper);
                                break;
                            case 2:
                                B(t,x,y+.085,z+.03,.09,.17,.044,oak);
                                Plate(t,x,y+.17,z,c);
                                break;
                            case 3:
                                if(j==0) D(t,x,y+.013,z,.19,.026,brass);
                                Lantern(t,x,j==0?y+.45:j==1?y+.45:3.32,z,y+(j==0?.238:.213),c);
                                break;
                            case 4:
                                foreach(int s in sides) Roll(t,x+s*.123,y,z,.29+r.NextDouble()*.12,Hue(i+j+s+1));
                                break;
                            case 5: Bag(t,x,y,z,i%2==0?oak:0x562c21); break;
                            case 6:
                                if(i%2==1){
                                    D(t,x-.124,y+.075,z,.124,.15,wood);
                                    Line(t,V(x-.062,y+.064,z),V(x+.19,y+.17,z),.018,ink);
                                    break;
                                }
                                D(t,x,y+.035,z,.22,.07,brass);
                                Orb(t,x,y+.15,z,.16,.16,c);
                                D(t,x,y+.31,z,.035,.16,gold);
                                D(t,x,y+.41,z,.09,.04,copper);
                                Put(t,"Hortum",Tube(new[]{V(x+.018,y+.28,z),V(x+.17,y+.35,z),V(x+.2,y+.1,z),V(x+.12,y+.06,z-.12)},.012f),Paint(ink));
                                break;
                            case 7:
                                B(t,x,y+.095,z,.39,.19,.15,blue);
                                RingAt(t,x,y+.122,z-.09,.095,.013,gold,true);
                                break;
                            case 8:
                                for(int a=0;a<4;a++) B(t,x,y+.041+a*.082,z,.33-a*.024,.082,.21,Hue(a+i+j));
                                break;
                            default: Toy(t,x,y,z,c); break;
                        }
                    }
                }
            }
            void Showcase(Transform t,double x,double z,double w,double h)
            {
                foreach(int s in sides){
                    S(t,x,h+.16,z+s*.385,w,.32,.018,glass,1,false);
                    S(t,x+s*(w/2-.009),h+.16,z,.018,.32,.752,glass,1,false);
                }
                S(t,x,h+.33,z,w,.02,.788,glass,1,false);
                K(t,x,h+.17,z,w,.34,.788);
            }
            void Shop(Transform t,double w,int kind)
            {
                string[] labels={"KUYUMCU NARİN","HALICI ŞEVKET","AKTAR SAFİYE","LOKUMCU HAMDİ","ANTİKACI YAKUP"};
                Material inside=kind==3?candy:Paint(kind==0?blue:kind==4?0x654635:cream);
                S(t,0,.06,3.25,w,.12,6.5,parquet,1.4);
                S(t,0,3.47,3.13,w-.14,.14,6.26,Paint(kind==4?wood:cream),1,false);
                foreach(int s in sides){
                    double span=w/2-1.23;
                    S(t,s*(w/2-.035),2.47,3.13,.07,4.7,6.26,stone,1.6);
                    S(t,s*(w/2-.10),1.76,3.10,.06,3.28,6.20,inside,.42);
                    B(t,s*(w/2-.15),.195,3.18,.04,.15,6.0,wood);
                    double x=s*(1.1+span/2);
                    S(t,x,.37,.09,span,.5,.18,Paint(wood));
                    S(t,x,2.99,.09,span,.82,.18,Paint(wood));
                    foreach(int u in sides)
                        S(t,x+u*(span/2-.05),1.6,.09,.1,1.96,.18,Paint(oak));
                    Pane(t,x,1.6,.075,span-.2,1.96);
                    S(t,x,.48,.49,span-.26,.72,.62,Paint(oak));
                    for(int i=-1;i<=1;i++){
                        double a=x+i*.55;
                        if(kind==0){
                            B(t,a,1.02,.5,.43,.36,.15,blue);
                            RingAt(t,a,1.04,.404,.14,.014,gold,true);
                        }else if(kind==1) Roll(t,a,.84,.5,.84+.13*i,Hue(i+2));
                        else if(kind==2) Jar(t,a,.84,.5,Hue(i+4));
                        else if(kind==3) B(t,a,.99,.5,.45,.3,.4,i==0?pink:cream);
                        else Tray(t,a,.84,.5,.47);
                    }
                }
                S(t,0,3.05,.09,2.2,.7,.18,Paint(wood));
                Board(t,labels[kind],3.7,3.05);
                S(t,0,1.76,6.23,w-.14,3.28,.06,inside,.42);
                B(t,0,.19,6.18,w-.35,.14,.04,wood);
                bool carpet=kind==1;
                double cx=carpet?-2:0,cz=carpet?5.2:kind==4?4.6:4.4;
                double cw=carpet?1.8:kind==4?3.8:5,cd=carpet?.32:.8;
                S(t,cx,.57,cz,cw,.9,cd,Paint(kind==0?blue:wood));
                B(t,cx,.99,cz-cd/2-.012,cw,.045,.024,gold);
                if(kind==0||kind==3){
                    for(int j=-1;j<=1;j++){
                        double x=j*1.66;
                        Showcase(t,x,cz,1.64,1.02);
                        if(kind==0){
                            foreach(int s in sides){
                                D(t,x,1.132,cz+s*.17,.16,1.38,blue).localEulerAngles=P(0,0,90);
                                for(int i=-5;i<=5;i++){
                                    var q=G(t,"Bilezik",x+i*.117,1.132,cz+s*.17,90);
                                    RingAt(q,0,0,0,.095,.015,gold,true);
                                }
                            }
                            B(t,x,1.94,6.14,1.48,1.44,.12,brass);
                            B(t,x,1.94,6.068,1.38,1.34,.024,blue);
                            B(t,x,2.54,6.035,1.28,.045,.042,warm,true);
                            for(int i=-1;i<=1;i++){
                                RingAt(t,x+.43*i,1.97,6.03,.18,.014,gold,true);
                                Orb(t,x+.43*i,1.735,6.03,.084,.08,Hue(i+2));
                            }
                        }else{
                            foreach(int s in sides){
                                double a=x+s*.384;
                                Tray(t,a,1.02,cz,.71);
                                for(int i=-1;i<=1;i++) for(int k=-1;k<=1;k++)
                                    B(t,a+.144*i,1.117,cz+.144*k,.136,.134,.136,new[]{cream,pink,red}[j+1]);
                            }
                            B(t,x,1.68,5.98,1.61,.08,.44,oak);
                            for(int i=-2;i<=2;i++) Jar(t,x+i*.29,1.72,6,Hue(i+3));
                            for(int i=0;i<4;i++) B(t,x,.22+i*.2,5.92,.72,.2,.46,i%2==0?pink:cream);
                            K(t,x,.52,5.92,.72,.8,.46);
                        }
                    }
                    if(kind==0){
                        S(t,2.9,.58,5.7,.78,.92,.83,Paint(ink));
                        D(t,2.9,.61,5.25,.23,.07,brass).localEulerAngles=P(90,0,0);
                    }else{
                        D(t,2.8,.31,3,.69,.38,ink);
                        Put(t,"Kazan",Lathe(new Vector2(300,0),new Vector2(490,400),new Vector2(450,450),new Vector2(420,450),new Vector2(280,30),new Vector2(0,30)),Paint(copper),V(2.8,.5,3));
                        K(t,2.8,.73,3,.94,.46,.94);
                    }
                }


                if(carpet){
                    for(int i=-1;i<=1;i++) Rug(t,2.14*i,1.85,6.192,1.92,2.38,Hue(i+1),true);
                    var wallRug=G(t,"Sedir üstü",3.362,1.94,3.28,90);
                    Rug(wallRug,0,0,0,2.8,1.84,red,true);
                    Rug(t,0,.128,2.68,3.12,2.44,red);
                    Rug(t,.32,.152,2.91,2.36,1.86,blue);
                    S(t,2.83,.35,3.28,.87,.46,3.42,Paint(wood));
                    for(int i=-1;i<=1;i++) B(t,2.83,.66,3.28+i*1.13,.86,.16,1.12,red);
                    S(t,1.91,.37,3,.66,.5,.82,Paint(oak));
                    Tray(t,1.91,.62,3,.52);
                    for(int i=0;i<7;i++){
                        Roll(t,-3.1,.12,1.24+i*.35,1+r.NextDouble()*.8,Hue(i));
                        B(t,-2.42,.185+i*.13,2.36,.94,.13,1.32,Hue(i+2));
                    }
                    K(t,-2.65,.62,2.34,1.4,1,2.62);
                }
                if(kind==2){
                    foreach(int s in sides) for(int i=0;i<3;i++){
                        Sack(t,s*(1.41+i*.65),.12,1.17,Hue(i+(s+1)*2));
                        double a=s*(1.43+i*.61);
                        D(t,a,3.14,.91,.012,.52,wood);
                        for(int j=0;j<8;j++) Orb(t,a,2.81-j*.14,.91,.085,.14,s>0?red:green);
                    }
                    S(t,0,1.36,6.04,5.9,2.48,.24,Paint(wood));
                    for(int i=-5;i<=5;i++){
                        for(int j=0;j<6;j++){
                            B(t,i*.52,.35+j*.4,5.88,.49,.375,.08,oak);
                            Orb(t,i*.52,.35+j*.4,5.81,.06,.06,brass);
                        }
                        Jar(t,i*.52,2.6,6.04,Hue(i+6));
                    }
                    D(t,-1.55,1.06,4.4,.4,.08,brass);
                    D(t,-1.55,1.47,4.4,.054,.74,gold);
                    B(t,-1.55,1.87,4.4,1.24,.06,.06,brass);
                    foreach(int s in sides){
                        Tray(t,-1.55+s*.57,1.29,4.4,.46,brass);
                        foreach(int u in sides) Line(t,V(-1.55+s*.57,1.84,4.4),V(-1.55+s*.57+.2*u,1.347,4.4),.009,gold);
                    }
                    foreach(int s in sides) B(t,-1.56+s*.97,4.18,-.21,.05,.04,.42,brass);
                    B(t,-1.56,4.18,-.45,2,.04,.06,brass);
                    for(int i=0;i<5;i++) Lantern(t,-2.4+i*.42,4.16,-.45,3.06+.19*(i%3),Hue(i));
                }
                if(kind==4){
                    foreach(int s in sides){
                        double x=s*2.43;
                        B(t,x,1.88,6.07,.74,2.12,.26,wood);
                        D(t,x,2.47,5.906,.59,.068,cream).localEulerAngles=P(90,0,0);
                        Line(t,V(x,2.47,5.865),V(x+.14,2.6,5.865),.018,ink);
                        Line(t,V(x,2.47,5.865),V(x-.06,2.27,5.865),.014,ink);
                        D(t,x,1.771,5.86,.024,.802,brass);
                        Orb(t,x,1.24,5.86,.26,.26,gold);
                        B(t,s*.82,2.28,6.145,1.32,1.06,.11,brass);
                        B(t,s*.82,2.28,6.08,1.17,.91,.02,green);
                    }
                    B(t,-1.36,1.14,4.6,.71,.24,.58,oak);
                    D(t,-1.36,1.28,4.6,.47,.04,ink);
                    var horn=G(t,"Gramofon",-1.62,1.26,4.82);
                    D(horn,0,.2,0,.055,.4,brass);
                    var bell=G(horn,"Ses hunisi",0,.4,0);
                    bell.localRotation=Quaternion.Euler(-48,0,0);
                    Put(bell,"Pirinç",Lathe(new Vector2(30,0),new Vector2(90,270),new Vector2(360,560),new Vector2(335,560),new Vector2(65,270),new Vector2(0,0)),Paint(gold));
                    D(t,1.37,1.09,4.6,.42,.14,brass);
                    Orb(t,1.37,1.5,4.6,.68,.68,green);
                    RingAt(t,1.37,1.5,4.6,.36,.019,brass,true);
                    for(int i=0;i<5;i++) B(t,.35,1.06+i*.08,4.6,.55,.08,.4,Hue(i));
                    S(t,-2.92,.52,2,1.16,.8,.76,Paint(oak));
                    foreach(int s in sides) B(t,-2.92+s*.39,.52,1.603,.068,.8,.034,brass);
                    D(t,-2.92,1,2,.51,.16,marble);
                    B(t,-2.92,1.22,2,.6,.28,.32,marble);
                    D(t,-2.92,1.44,2,.19,.16,marble);
                    Orb(t,-2.92,1.75,2,.39,.46,marble);
                    Line(t,V(-.98,1.19,6.13),V(.93,1.62,6.13),.039,marble);
                    Line(t,V(-1.36,1.104,6.13),V(-.98,1.19,6.13),.052,wood);
                    Line(t,V(-1.02,1.36,6.13),V(-.94,1.02,6.13),.033,gold);
                    var cabinet=G(t,"Okey takımı",3,0,2.12,-90);
                    S(cabinet,0,.56,0,1.78,.88,.8,Paint(wood));
                    Showcase(cabinet,0,0,1.78,1);
                    B(cabinet,0,1.05,0,1.54,.1,.27,oak);
                    B(cabinet,0,1.18,.1,1.54,.16,.06,oak);
                    for(int i=0;i<14;i++){
                        double x=(i-6.5)*.104;
                        B(cabinet,x,1.17,.04,.096,.14,.06,cream);
                        B(cabinet,x,1.18,.004,.032,.056,.012,Hue(i));
                    }
                }
            }


            void Rear(Transform t,double w,double depth,bool window)
            {
                double z=depth-.12;
                if(!window) S(t,0,2.56,z,w,4.88,.24,stone,1.6);
                else{
                    foreach(int s in sides)
                        S(t,s*(w+1)/4,2.56,z,(w-1)/2,4.88,.24,stone,1.6);
                    S(t,0,1.06,z,1,1.88,.24,stone,1.6);
                    S(t,0,3.94,z,1,2.12,.24,stone,1.6);
                    Pane(t,0,2.44,z,1,.88);
                    for(int i=-2;i<=2;i++) D(t,i*.19,2.44,z+.08,.033,.88,ink);
                    B(t,0,2.44,z+.104,1,.035,.028,ink);
                    B(t,0,1.945,depth+.06,1.16,.11,.12,cream);
                }
            }
            var cap=Lathe(new Vector2(1510,0),new Vector2(1480,240),new Vector2(1340,470),
                new Vector2(1080,690),new Vector2(720,860),new Vector2(310,960),new Vector2(0,980));
            int stall=0;
            foreach(bool main in new[]{true,false})
            foreach(int side in sides)
            foreach(int dir in sides){
                double pitch=main?3.5:3.75;
                int count=main?6:4;
                for(int i=0;i<count;){
                    int kind=main&&i==0?(dir>0?0:2)+(side<0?1:0):
                        !main&&side<0&&dir>0&&i==1?4:-1;
                    int bays=kind<0?1:2;
                    double w=bays*pitch,a=dir*(7+i*pitch+w/2),depth=kind>=0?6.5:!main&&i==0?4:5;
                    var t=G(g,kind<0?"Esnaf":"Mağaza",main?a:side*3,0,main?side*3:a,
                        main?(side>0?0:180):side*90);
                    bool window=kind<0&&i>=2&&i%2==1;
                    if(kind>=0) Shop(t,w,kind);
                    else{
                        S(t,0,.06,depth/2,w,.12,depth,floor,1.5);
                        S(t,0,3.47,(depth-.24)/2,w,.14,depth-.24,Paint(cream),1,false);
                        Stall(t,w,stall++,window);
                    }
                    Rear(t,w,depth,window);
                    S(t,0,3.87,.09,w,.66,.18,Paint(cream));
                    B(t,0,3.68,-.06,w,.105,.12,oak);
                    S(t,0,4.6,.09,w,.8,.18,Paint(cream));
                    S(t,0,4.91,depth/2,w,.18,depth-.48,Paint(lead),1,false);
                    B(t,0,4.91,.21,w,.18,.06,lead);
                    for(int j=0;j<bays;j++){
                        double x=(j+.5)*pitch-w/2;
                        Put(t,"Kurşun kubbecik",cap,Paint(lead),V(x,5,depth/2));
                        Orb(t,x,6.07,depth/2,.14,.18,brass);
                    }
                    int sign=dir*side*(main?1:-1);
                    if(i+bays==count){
                        S(t,sign*(w/2-.09),2.47,(depth+1.16)/2,.18,4.7,depth-1.64,stone,1.6);
                    }
                    i+=bays;
                }
            }
            // Gövde çıkmalarının açıkta kalan yanları.
            foreach(int s in sides) foreach(int u in sides){
                S(g,s*6.86,2.47,u*5.13,.28,4.7,3.74,stone,1.6);

                if(s>0||u<0) S(g,s*7.38,2.47,u*10.85,.76,4.7,.2,stone,1.6);
                S(g,s*5.13,2.47,u*6.86,3.18,4.7,.28,stone,1.6);

                S(g,s*6.325,3.16,u*3.14,1.35,6.08,.28,Paint(cream));
                S(g,s*3.14,3.16,u*6.325,.28,6.08,1.35,Paint(cream));
            }

            void Portal(Transform arm,double end)
            {
                var t=G(arm,"Taç kapı",0,0,end-.44);
                foreach(int s in sides){
                    S(t,2.5*s,2.56,.22,1,4.88,.44,stone,1.6);
                    B(t,s*2.12,1.51,.5,.24,2.78,.12,cream);
                    B(t,s*2.61,3.24,.69,.065,.07,.50,brass);
                    Lantern(t,s*2.61,3.205,.88,2.66,warm);
                }
                Arch(t,4,2.90,1.02,5,.44,0xb49a76,true);
                B(t,0,4.57,.5,4.92,.94,.12,brass);
                B(t,0,4.57,.58,4.8,.83,.04,green);
                Text(t,"KAPALI ÇARŞI",0,4.71,.61,.36,true);
                Text(t,"RICHCITY",0,4.34,.61,.17,true);
                Skin(t,"Taş alınlık",32,1,(i,j)=>{
                    double a=i*PI/32;
                    return V(3*Cos(a),j==0?Min(5,4.2+2.4*Sin(a)):4.2+2.4*Sin(a),.44);
                },stone,true,4);
            }
            void Vault(Transform t,double end,int count)
            {
                double Height(double z)=>2+Min(1,(z-5.65)/1.35)*.4;
                Vector3 Curve(int i,double z,double offset){
                    double a=i*PI/32;
                    return V(3*Cos(a),4.2+(Height(z)+offset)*Sin(a),z);
                }
                void Strip(double start,double stop,int left,int right,bool light){
                    Skin(t,"Tonoz",right-left,1,(i,j)=>Curve(left+i,j==0?start:stop,0),
                        light?glass:Paint(0xffe4ab),true);
                    if(!light) Skin(t,"Kurşun",right-left,1,(i,j)=>Curve(left+i,j==0?start:stop,.124),Paint(lead));
                }
                Strip(5.65,7,0,32,false);
                for(int i=0;i<count;i++){
                    double a=7+i*3.5,b=Min(end,a+3.5);
                    Strip(a,a+1.12,0,32,false);
                    Strip(a+1.12,a+2.38,0,14,false);
                    Strip(a+1.12,a+2.38,14,18,true);
                    Strip(a+1.12,a+2.38,18,32,false);
                    Strip(a+2.38,b,0,32,false);
                    foreach(int s in sides)
                        for(int j=14;j<18;j++){
                            double z=a+1.75+s*.63;
                            Put(t,"Işıklık çıtası",Tube(new[]{Curve(j,z,-.02),Curve(j+1,z,-.02)},.028f),Paint(warm,true));
                        }
                    Skin(t,"Boyalı kuşak",32,1,(k,j)=>Curve(k,a+j*.31,-.034),motif,true,22);
                }
                if(end>7+count*3.5) Strip(7+count*3.5,end,0,32,false);
            }


            // Dört kolun yerel +Z yönü kapıya bakar.
            const double joint=.023;
            var grout=Paint(0x524943);
            foreach(int s in sides) foreach(int u in sides)
                S(g,s*(7+joint)/2,.06,u*(7+joint)/2,7-joint,.12,7-joint,floor,1.5);
            S(g,0,.06,0,2*joint,.12,2*joint,grout);
            var lightColor=Rgb(0xffce88);
            for(int k=0;k<4;k++){
                double end=k%2==0?22:28;
                var arm=G(g,"Çarşı yolu",0,0,0,k*90);
                foreach(int s in sides)
                    S(arm,s*(3+joint)/2,.06,(end+7)/2,3-joint,.12,end-7,floor,1.5);
                S(arm,0,.06,(end+joint)/2,2*joint,.12,end-joint,grout);
                Vault(arm,end,k%2==0?4:6);
                Portal(arm,end);
                Lamp(night,night.InverseTransformPoint(arm.TransformPoint(V(0,3,end+.88))),2.4f,lightColor,8);
                for(int i=0;i<2;i++){
                    double z=i==0?7.65:end-4.35;
                    Lantern(arm,0,6.6,z,4.18,warm);
                    Lamp(lit,lit.InverseTransformPoint(arm.TransformPoint(V(0,3.8,z))),2.45f,lightColor,8.8f);
                }
                foreach(int s in sides){

                    B(arm,s*3.14,6.23,6.325,.28,.06,1.35,lead);
                }
                Skin(arm,"Tonoz geçişi",32,1,(i,j)=>V(3*Cos(i*PI/32),j==0?4.2+2*Sin(i*PI/32):6.2,5.65),Paint(cream));
                var corner=G(arm,"Köşe ayağı",4.325,0,4.325,45);
                Skin(arm,"Köşe çatısı",1,1,(i,j)=>V(i==0?3.28:5.37,5,j==0?(i==0?5.37:3.28):7),Paint(lead),true);
                B(arm,6.045,4.91,5.14,1.35,.18,3.72,lead);
                S(corner,0,3.16,.24,3.748,6.08,.48,stone,1.6);
                B(corner,0,3.16,-.025,3.74,6.08,.05,cream);
                B(corner,0,.27,-.104,3.74,.3,.108,oak);
                B(corner,0,5.89,-.115,3.74,.34,.13,gold);
                if(k!=2){
                    B(corner,0,2.39,-.108,3.36,.58,.116,brass);
                    B(corner,0,2.39,-.177,3.27,.49,.022,blue);
                    Text(corner,k==0?"DOĞU KAPI  ›  FENER YOLU":k==1?"GÜNEY KAPI  DEPOLAR":"‹  BATI KAPI  BİZİM SOKAK",0,2.39,-.198,.181);
                }
                if(k%2==0){
                    var tea=G(arm,"Çay molası",2.74,0,8.85);
                    D(tea,0,.46,0,.47,.68,wood);
                    Tray(tea,0,.8,0,.57);
                    foreach(int s in sides){
                        D(tea,0,.913,s*.114,.116,.166,red);
                        S(tea,0,.32,s*.72,.36,.4,.36,Paint(oak));
                        B(tea,0,.56,s*.72,.42,.08,.42,wood);
                    }
                    K(tea,0,.46,0,.48,.68,.48);
                }
            }
            // Sekizgen etekten dairesel tepeye geçiş.
            Vector3 Dome(int i,int j,double lift){
                double angle=Atan2(3,5.65);
                int step=i%24;
                double a=i/24*(PI/2)+(step<16?(step-8)*angle/8:angle+(step-16)*(PI/2-2*angle)/8);
                double phi=j*PI/32;
                double x=Sin(a),z=Cos(a);
                double edge=Min(5.65/Max(Abs(x),Abs(z)),8.65/(Abs(x)+Abs(z)));
                double radius=(edge+(6.4-edge)*Sin(phi))*Cos(phi);
                return V(radius*x,6.2+(3.8+lift)*Sin(phi),radius*z);
            }
            for(int n=0;n<12;n++){
                int m=n*8;
                void Panel(int left,int bottom,int w,int h,int c,bool window=false){
                    Skin(g,"Kubbe içi",w,h,(i,j)=>Dome(m+left+i,bottom+j,0),window?glass:Paint(c),true);
                    if(!window) Skin(g,"Kubbe dışı",w,h,(i,j)=>Dome(m+left+i,bottom+j,.14),Paint(lead));
                }
                Panel(0,0,8,1,gold);
                Panel(0,1,3,2,cream);
                Panel(3,1,2,2,cream,true);
                Panel(5,1,3,2,cream);
                Panel(0,3,8,1,red);
                Panel(0,4,1,11,n%2==0?blue:red);
                Panel(1,4,6,11,cream);
                Panel(7,4,1,11,gold);
                Panel(0,15,8,1,blue);
                var sill=Dome(m+4,1,0);
                var left=Dome(m+3,1,0);
                var right=Dome(m+5,1,0);
                Put(g,"Pencere eşiği",Tube(new[]{left,sill,right},.036f),Paint(warm,true));
                foreach(int s in sides){
                    int index=m+4+s;
                    for(int j=1;j<3;j++) Line(g,Dome(index,j,0),Dome(index,j+1,0),.032,gold);
                }
            }
            D(g,0,10.37,0,.112,.46,brass);
            Orb(g,0,10.77,0,.34,.34,gold);
            Put(g,"Alem",Lathe(new Vector2(100,0),new Vector2(0,410)),Paint(gold),V(0,10.94,0));
            D(g,0,7.82,0,.071,4.36,brass);
            Orb(g,0,5.38,0,.52,.52,gold);
            D(g,0,4.91,0,.084,.42,brass);
            Orb(g,0,4.55,0,.25,.3,brass);
            RingAt(g,0,5,0,1.73,.055,brass);
            for(int i=0;i<16;i++){
                var q=G(g,"Avize",0,0,0,i*22.5);
                if(i%2==0) Line(q,V(0,5.38,.26),V(0,5.055,1.73),.026,gold);
                Lantern(q,0,4.945,1.73,4.66,i%3==0?Hue(i):warm);
            }
            Lamp(lit,lit.InverseTransformPoint(g.TransformPoint(V(0,4.3,0))),3.2f,lightColor,9);
            foreach(int s in sides){
                var cluster=G(g,"Cam fenerler",0,0,0,s*90);
                for(int i=-1;i<=1;i++){
                    double x=i*.42;
                    double y=7.5-Abs(i)*.26;
                    Line(cluster,V(0,7.86,0),V(x,y,3.28),.015,brass);
                    Lantern(cluster,x,y,3.28,4.33+.26*(i+1),Hue(i+3+s));
                }
            }
            var flags=G(g,"Bayram",0,0,-12);
            for(int i=0;i<16;i++){
                Vector3 Cord(int j)=>V(-3+j*.375,3.58+.008*j*j-.128*j,0);
                Line(flags,Cord(i),Cord(i+1),.012,wood);
                foreach(bool reverse in new[]{false,true})
                    Skin(flags,"Flama",1,1,(u,v)=>v==0?Cord(i+u):(Cord(i)+Cord(i+1))*.5f-V(0,.32,0),Paint(Hue(i)),reverse);
            }
            // Sekiz yüzlü mermer tekne.
            for(int i=0;i<8;i++){
                var q=G(g,"Şadırvan",0,0,0,i*45);
                Vector3 Edge(int u,double radius,double y)=>V((2*u-1)*radius*Sin(PI/8),y,radius*Cos(PI/8));
                Skin(q,"Tekne",1,1,(u,j)=>Edge(u,1.1,.12+.5*j),Paint(marble));
                Skin(q,"Dudak",1,1,(u,j)=>Edge(u,1.1-.14*j,.62),Paint(cream));
                Skin(q,"Hazne",1,1,(u,j)=>Edge(u,.96,.54+.08*j),Paint(blue),true);
                Skin(q,"Su",1,1,(u,j)=>Edge(u,.96*(1-j),.54),Paint(0x429eac));
                K(q,0,.37,.758,.84,.5,.516);
            }
            K(g,0,.37,0,1.28,.5,1.28);
        }
    }
}
