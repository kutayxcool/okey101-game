using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    internal static partial class CityHomes
    {
        static void Villa(Transform g,Transform night,Transform lit,System.Random r)
        {
            var h=new HomeSite(g,3.4);
            const int white=0xfffcf3, cream=0xead8be, brass=0xc69952, wood=0x633d30, black=0x20252b;
            const int green=0x306848, aqua=0x39afbe, coral=0xcf6847;
            var lawn=Plaster(0x75a852);
            Vector3 V(double x,double y,double z)=>HomeSite.V(x,y,z);

            // Avlu, park cebi ve sınırlar.
            h.Pad(-17,7,-10,0,.12,Pavers);
            h.Pad(7,16.6,-9,0,.12,lawn);
            h.Pad(-17,-15.6,-24,-10,.12,lawn);
            h.Pad(-17,7,-30,-24,.12,lawn);
            h.Pad(7,16.6,-30,-28,.12,lawn);
            h.Pad(16.6,17,-30,0,.12,Marble);
            h.B(-16.88,1.22,-15,.24,2.2,30,white,true);
            h.B(.1,1.22,-29.6,33.72,2.2,.24,white,true);
            foreach(var (a,b) in new[]{(-16.76,-9.32),(-4.08,-1.32),(1.32,16.76)})
            {
                h.B((a+b)/2,1.17,-.4,b-a,2.1,.25,white,true);
                h.B((a+b)/2,2.27,-.4,b-a,.1,.33,cream);
            }
            foreach(double x in new[]{-9.16,-4.24,-1.16,1.16})
            {
                h.B(x,1.31,-.4,.32,2.38,.5,white,true);
                h.D(x,2.55,-.4,.31,.1,black);
                h.Orb(x,2.8,-.4,.4,.4,.4,0xffedba,true);
            }
            h.B(2.31,1.48,-.242,1.34,.6,.066,brass,false,Brass);
            Sign(g,"NO: 1",V(2.31,1.48,-.2),.26f,Rgb(black),180);
            h.D(-1,.127,-5,7.98,.014,cream);
            Disc(g,V(-1,.141,-5),7.62f,.014f,black).GetComponent<Renderer>().sharedMaterial=Pavers;
            h.D(-1,.321,-5,3.2,.346,cream);
            h.D(-1,.512,-5,2.91,.036,aqua);
            Blocker(g,V(-1,.5,-5),V(2.88,.8,2.88));
            h.D(-1,.92,-5,.38,.78,white);
            h.D(-1,1.37,-5,1.32,.12,cream);
            h.D(-1,1.45,-5,1.18,.04,aqua);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                Vector3 Jet(float t)=>V(-1+( .19+t)*Mathf.Cos(a),1.47+2.06*t-3*t*t,-5+(.19+t)*Mathf.Sin(a));
                var path=new Vector3[13];
                for(int j=0;j<=12;j++) path[j]=Jet(j/12f);
                Put(g,"Fıskiye",Tube(path,.019f),Paint(0x9de4e6));
            }
            void Plant(double x,double z,bool tall,bool glow=false)
            {
                h.D(x,.41,z,.72,.58,glow?brass:cream);
                h.D(x,.73,z,.8,.06,black);
                if(glow) Disc(g,V(x,.785,z),.72f,.05f,0xffde98,true);
                h.D(x,glow?1:.975,z,.11,glow?.38:.43,wood);
                h.Orb(x,tall?2.88:1.66,z,.98,tall?3.38:.94,.98,green);
                Blocker(g,V(x,.83,z),V(.75,1.42,.75));
            }
            foreach(double x in new[]{5,8,11,14}) Plant(x,-1.65,true);
            foreach(double z in new[]{-3.8,-6.6}) Plant(5.72,z,false);
            foreach(int s in new[]{-1,1}) Plant(s*1.86,-9.17,false,true);
            h.B(0,3.16,-8.91,5.46,.22,2.18,white);
            h.B(0,3.01,-8.91,5.25,.08,2.18,wood,false,Planks);
            Lamp(night,V(0,2.86,-8.72),4,Rgb(0xffdfa6),7);

            // Cam cephedeki tek geçiş doğrudan güverteye çıkar.
            h.Pad(-15.6,7,-24,-10,.24,Marble);
            h.Face(true,-10.1,-15.6,7,1,(-14.7,-7.6,.24,3.27),(-4.5,-2.8,.46,2.95),
                   (-1,1,0,2.84),(2.8,6.5,.24,3.25));
            h.Face(false,6.9,-23.8,-10.2,1,(-23.74,-18.14,.24,3.3),(-18,-16.4,0,2.98),(-16.26,-10.26,.24,3.3));
            h.Face(true,-23.9,-15.6,7,-1,(-9.7,-6.1,1.18,3.1),(-3.2,2,.24,3.15));
            h.Face(false,-15.5,-23.8,-10.2,-1,(-22.58,-19.68,1.4,2.88));
            h.Face(false,-5.1,-23.8,-10.2,0,(-21.6,-18.6,0,3.02),(-13.8,-12.7,0,2.68));
            h.Face(true,-17.1,-15.4,-5.2,0);
            h.B(-4.3,3.55,-17,23.16,.3,14.62,white,true);
            for(int i=0;i<9;i++)
                h.B(-6.92+i*.157,1.82,-9.946,.125,3.16,.108,wood);
            h.B(-4,5.3,-16.72,16,3.2,10.56,white,true,Clean(white));
            h.B(-4,5.3,-11.41,16,3.2,.06,black);
            h.B(-4,6.82,-11.19,16,.16,.38,white);
            for(int i=0;i<8;i++)
            {
                double x=-11+2*i;
                if(i==0||i==4||i==7)
                    h.B(x,5.22,-11.19,2,3.04,.38,wood,false,Siding);
                else
                {
                    h.Glass(x,5.22,-11.08,1.92,3.04,.04);
                    foreach(int s in new[]{-1,1}) h.B(x+s*.98,5.22,-11.13,.04,3.04,.26,black);
                }
            }
            h.B(-4,7.01,-16.5,16.72,.22,11.76,white);
            h.B(-4,3.81,-10.21,16,.22,1.58,cream,true);
            h.Glass(-4,4.4,-9.48,15.92,.96,.04);
            foreach(double x in new[]{-11.98,3.98}) h.Glass(x,4.4,-10.24,.04,.96,1.52);
            h.B(-4,4.91,-9.48,16,.06,.07,black);

            // Salon ve çıtalı medya duvarı.
            h.Sofa(-.12,-13.83,90,cream);
            h.Sofa(3.12,-13.83,-90,cream);
            h.RugAt(1.5,-13.83,2.18,3.64,0x3e6770);
            foreach(int s in new[]{-1,1})
                h.B(1.5,.466,-13.83+s*.61,.69,.372,.066,brass,true);
            h.Glass(1.5,.68,-13.83,.82,.056,1.58);
            for(int i=0;i<29;i++)
                h.B(-4.94,1.88,-14.12-i*.144,.12,3.04,.098,wood);
            h.B(-4.81,1.87,-16.14,.14,1.88,3.46,black,true);
            h.B(-4.73,1.87,-16.14,.02,1.77,3.35,black,false,Finish(0x132538,.92f));
            h.B(-4.56,.47,-16.14,.64,.46,3.76,wood,true);
            foreach(double x in new[]{3.28,5.31})
            {
                h.B(x,1.99,-23.76,1.65,1.81,.08,brass);
                h.B(x,1.99,-23.707,1.54,1.7,.026,cream);
                h.Orb(x-.23,2.27,-23.677,.79,.79,.034,coral);
                for(int j=0;j<5;j++) h.B(x-.56+j*.28,1.57,-23.643,.22,.4+.12*j,.034,green);
            }
            for(int i=0;i<9;i++)
            {
                double x=1.5+.83*Mathf.Cos(i*2*Mathf.PI/9),z=-13.83+.83*Mathf.Sin(i*2*Mathf.PI/9);
                double drop=.25+.115*(i%3);
                h.D(x,3.4-drop/2,z,.018,drop,brass);
                h.Orb(x,3.28-drop,z,.24,.24,.24,white,true);
            }
            Lamp(lit,V(1.5,2.55,-13.83),7,Rgb(0xffeacc),10);
            h.LightAt(lit,.5,-20.53);

            // Kapalı kuyruklu piyano, klavye ve tabure.
            var piano=Group(g,"Kuyruklu piyano",V(4.6,.24,-21.6));
            var outline=new Vector2[]{new(-.8f,.6f),new(-.8f,-1.1f),new(-.7f,-1.42f),new(-.45f,-1.56f),
                new(-.12f,-1.55f),new(.13f,-1.37f),new(.23f,-.94f),new(.39f,-.65f),new(.71f,-.48f),new(.8f,-.24f),new(.8f,.6f)};
            Put(piano,"Kasa",Prism(outline,.34f),Finish(0x13141a,.83f),V(0,.67,0));
            Put(piano,"Kapak",Prism(outline,.04f),Finish(black,.91f),V(0,1.01,0));
            foreach(var p in new[]{V(-.65,.335,.46),V(.65,.335,.46),V(-.32,.335,-1.28)})
                Box(piano,p,V(.105,.67,.105),black);
            Box(piano,V(0,.72,.73),V(1.6,.1,.26),black);
            for(int i=0;i<52;i++)
            {
                double x=(i-25.5)*.029;
                Box(piano,V(x,.784,.73),V(.027,.028,.25),white);
                if(i<51 && i%7!=1 && i%7!=4) Box(piano,V(x+.0145,.818,.68),V(.016,.04,.15),black);
            }
            Blocker(piano,V(0,.55,-.35),V(1.6,1.1,2.42));
            h.B(4.6,.48,-20.25,.82,.48,.39,black,true,Velvet);

            // Ayrı dolaşım alanları olan ada ve yemek bölümü.
            h.Cabinet(-12.52,-23.32,5.42,.86,.8,8,black);
            h.B(-12.52,1.15,-23.32,5.53,.1,.92,white,true,Marble);
            h.B(-11.94,.725,-20.59,1.02,.97,3.12,black,true);
            h.B(-11.85,1.27,-20.59,1.4,.12,3.26,white,true,Marble);
            for(int i=0;i<4;i++)
            {
                double z=-21.76+.78*i;
                h.D(-10.78,.27,z,.42,.06,black);
                h.D(-10.78,.61,z,.068,.62,brass);
                h.D(-10.78,.98,z,.43,.12,cream);
                Blocker(g,V(-10.78,.64,z),V(.43,.8,.43));
            }
            h.B(-14.8,1.38,-18.4,1,2.28,1.52,black,true);
            foreach(int s in new[]{-1,1})
            {
                h.B(-14.25,1.38,-18.4+s*.38,.1,2.25,.748,white,true,Steel);
                h.B(-14.16,1.46,-18.4+s*.09,.08,.83,.04,black);
            }
            h.Dining(-8.03,-21.81,4);
            h.LightAt(lit,-10,-20.15);

            h.Bed(-15.4,-13.4,true);
            h.Cabinet(-8.28,-16.57,5.66,2.87,.74,8,wood);
            h.Cabinet(-6.41,-10.6,1.91,.79,.68,3,cream,-1);
            h.B(-6.41,1.81,-10.25,1.42,1.39,.1,brass);
            h.B(-6.41,1.81,-10.31,1.33,1.3,.02,white,false,Finish(0xb6d3d4,.95f,.6f));
            h.D(-6.41,.5,-11.45,.53,.52,coral);
            Blocker(g,V(-6.41,.5,-11.45),V(.5,.52,.5));
            h.Glass(-13.4,1.62,-14.92,3.6,2.76,.04);
            h.Glass(-11.62,1.62,-16.49,.04,2.76,.94);
            h.Tub(-14.08,-15.99,2.02,1.03);
            h.Cabinet(-12.35,-16.58,1.06,.82,.72,2,cream);
            h.Basin(-12.35,-16.58);
            h.LightAt(lit,-10,-13.5);
            h.LightAt(lit,-13.6,-15.98);

            // Havuzun altından güverte geçmez.
            h.Pad(7,9.4,-28,-9,.24,Planks);
            h.Pad(15,16.6,-28,-9,.24,Planks);
            h.Pad(9.4,15,-12,-9,.24,Planks);
            h.Pad(9.4,15,-28,-22,.24,Planks);
            var mosaic=StreetKit.Lit(StreetKit.Tex(256,(x,y)=>
                Rgb(x%16<2||y%16<2?0xb8e4e6:((x/16+3*(y/16))%5==0?0x267ba6:0x309ac3))));
            foreach(int s in new[]{-1,1})
            {
                h.B(12.2,.12,-17+s*4.95,5.6,.24,.1,aqua,true,mosaic);
                h.B(12.2,.26,-17+s*5.05,6,.04,.3,cream,false,Marble);
                h.B(12.2+s*2.75,.12,-17,.1,.24,9.8,aqua,true,mosaic);
                h.B(12.2+s*2.85,.26,-17,.3,.04,9.8,cream,false,Marble);
            }
            h.B(12.2,.01,-17,5.4,.02,9.8,aqua,false,Finish(0x35b9cb,.88f));
            Blocker(g,V(12.2,1,-17),V(5.6,2,10));
            for(int i=0;i<16;i++)
            {
                double z=-21.5+.59*i;
                double x=10.24+3.5*r.NextDouble();
                h.B(x,.025,z,.36+r.NextDouble()*.53,.01,.028,0x89dfe0);
            }
            Lamp(night,V(12.2,1.14,-17),5,Rgb(0x83eeff),8);
            for(int i=0;i<15;i++)
            {
                double z=-1-i*2;
                h.Glass(16.91,.595,z,.036,.95,1.98);
                h.B(16.91,1.09,z,.06,.04,2,black);
            }
            Blocker(g,V(16.91,1.12,-15),V(.08,2,30));

            foreach(double x in new[]{9.54,11.32,12.94,14.72})
            {
                var chair=Group(g,"Şezlong",V(x,.24,-10.55),180);
                foreach(int k in new[]{-1,1})
                    Box(chair,V(0,.125,k*.66),V(.67,.25,.084),wood);
                Box(chair,V(0,.295,0),V(.74,.09,1.94),wood);
                Box(chair,V(0,.4,.35),V(.71,.12,1.24),cream);
                Line(chair,V(0,.397,-.3),V(0,.749,-.91),.1f,cream).localScale=V(.71,.1,.704);
                Box(chair,V(0,.47,.61),V(.7,.02,.34),coral);
                Blocker(chair,V(0,.39,0),V(.74,.78,1.94));
            }
            foreach(double x in new[]{10.43,13.83})
            {
                h.D(x,.3,-10,.61,.12,cream);
                h.D(x,1.355,-10,.065,1.99,wood);
                Blocker(g,V(x,1.29,-10),V(.25,2.1,.25));
                Put(g,"Şemsiye",Turned(new(0,490),new(150,455),new(1330,70),new(1330,0),
                    new(150,375),new(0,400)),Paint(0xf3cc8b),V(x,1.95,-10));
            }
            h.D(11,.46,-25.6,1.56,.44,black);
            h.D(11,.7,-25.6,1.38,.04,0x5d3726);
            Blocker(g,V(11,.64,-25.6),V(1.52,.8,1.52));
            for(int i=-2;i<=2;i++)
            {
                double size=.32+.36*r.NextDouble();
                h.Orb(11+i*.2,.72+size/2,-25.6,.22,size,.27,0xff9d45,true);
            }
            h.Sofa(8.62,-25.6,90,cream);
            h.Sofa(13.38,-25.6,-90,cream);
            Lamp(night,V(11,1.47,-25.6),4,Rgb(0xffa853),6);

            foreach(double x in new[]{-14.28,-10.82,-7.36,4.74})
            {
                h.D(x,1.17,-26.9,.29,2.1,wood);
                Blocker(g,V(x,1.17,-26.9),V(.32,2.1,.32));
                h.Orb(x,3.12,-26.9,2.58,2.22,2.58,green);
                for(int j=0;j<15;j++)
                {
                    float a=j*2*Mathf.PI/15;
                    double y=.62*(r.NextDouble()*2-1);
                    double radius=1.29*System.Math.Sqrt(1-y*y/1.2321);
                    h.Orb(x+radius*Mathf.Cos(a),3.12+y,-26.9+radius*Mathf.Sin(a),.18,.18,.18,0xffad36);
                }
            }
            foreach(int s in new[]{-1,1})
            {
                foreach(int k in new[]{-1,1}) h.B(-1.4+s*2.79,1.49,-26.88+k*1.56,.18,2.74,.18,wood,true);
                h.B(-1.4,2.96,-26.88+s*1.56,6.32,.2,.19,wood);
            }
            for(int i=-7;i<=7;i++) h.B(-1.4+i*.4,3.13,-26.88,.14,.14,3.98,wood);
        }
    }
}
