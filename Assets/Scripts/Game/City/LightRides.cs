using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>Hareketli parçalar ve gövde yerelindeki temas noktaları.</summary>
    internal sealed class LightRide
    {
        internal Transform Steer, Front, Rear, Crank, PedalL, PedalR, Stand;
        internal Vector3 Pivot, Rake, GripL, GripR, Seat;
        internal Renderer Lens;
        internal float Radius;
    }

    internal static class LightRides
    {
        const int Rubber = 0x19191c, Steel = 0x95999e, Silver = 0xcdd1d5;
        static readonly int[] Sides = { -1, 1 };
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static Material Chrome => Finish(Silver, .84f, .76f);
        static Material Black => Finish(Rubber, .29f);
        static Material Metal => Finish(Steel, .56f, .48f);

        // Dört enkesitli, kenarları yuvarlatılmış plaka.
        static Transform Plate(Transform p, Vector3 at, Vector3 size, float bevel, Material m, string name)
        {
            float x = size.x / 2, y = size.y / 2, z = size.z / 2;
            float b = Mathf.Min(bevel, Mathf.Min(x, Mathf.Min(y, z)) * .85f);
            return Put(p, name, Loft((-x, z-b, b-y, y-b, 6), (b-x, z, -y, y, 8),
                (x-b, z, -y, y, 8), (x, z-b, b-y, y-b, 6)), m, at);
        }

        static void Rod(Transform p, string name, Material m, float r, params Vector3[] path) =>
            Put(p, name, Tube(path, r, r < .006f ? 6 : 12), m);

        static void Bend(Transform p, string name, Material m, float r, params Vector3[] path) =>
            Put(p, name, Tube(Smooth(5, path), r, 10), m);

        static Transform Axle(Transform p, Vector3 at, float diameter, float width, int color)
        {
            var t = Disc(p, at, diameter, width, color);
            t.localEulerAngles = P(0, 0, 90);
            return t;
        }

        static Vector3 Radial(float r, float a) => P(0, r * Mathf.Cos(a), r * Mathf.Sin(a));
        static List<Vector3> Arc(float r, float start, float end, int count)
        {
            var path = new List<Vector3>();
            float steps = end - start == 360 ? count : count - 1;
            for (int i = 0; i < count; i++)
                path.Add(Radial(r, Mathf.Lerp(start, end, i / steps) * Mathf.Deg2Rad));
            return path;
        }

        static Transform Wheel(Transform p, Vector3 at, bool bike, Material stripe)
        {
            var w = Root(p, "Teker", at);
            float fat = bike ? .026f : .038f, rim = bike ? .272f : .055f;
            Put(w, "Lastik", Tube(Arc(bike ? .304f : .087f, 0, 360, 48), fat, 16, true), Black);
            Put(w, "Jant", Tube(Arc(rim, 0, 360, 48), bike ? .012f : .017f, 12, true), Chrome);
            Axle(w, default, bike ? .039f : .098f, .067f, Steel);
            foreach (int s in Sides)
            {
                Put(w, "Jant şeridi", Tube(Arc(rim, 0, 360, 48), .0035f, 6, true), stripe,
                    P(s * (bike ? .012f : .017f), 0, 0));
                Axle(w, P(s*.033f, 0, 0), bike ? .049f : .076f, .009f, Rubber);
                Axle(w, P(s*.038f, 0, 0), .027f, .012f, Silver);
            }
            if (bike)
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI / 8;
                    int s = Sides[i % 2];
                    Rod(w, "Jant teli", Chrome, .0018f, Radial(.019f, a+s*.65f) + P(s*.031f,0,0), Radial(rim,a));
                }
            return w;
        }

        static void Fender(Transform p, Vector3 center, bool front, bool bike, Material coat)
        {
            float r = bike ? .351f : .145f;
            var path = Arc(r, front ? -67 : -96, front ? 48 : 64, 32);
            var shell = Put(p, "Çamurluk", Tube(path, .009f, 12), coat, center);
            shell.localScale = P(bike ? 4 : 5.3f, 1, 1);
            foreach (int s in Sides)
            {
                float x = s * (bike ? .048f : .061f);
                Rod(p, "Çamurluk teli", Metal, .004f, center + P(x,0,0),
                    center + path[3] + P(x,0,0), center + path[3] + P(x*.63f,0,0));
            }
        }

        static void Label(Transform p, Vector3 a, Vector3 b, float radius, int paint, string text)
        {
            var t = Root(p, "Yazı ekseni", (a+b)/2);
            t.localRotation = Quaternion.FromToRotation(Vector3.forward, b-a);
            float light = .3f*(paint >> 16) + .59f*((paint >> 8)&255) + .11f*(paint&255);
            foreach (int s in Sides)
                StreetKit.Sign(t, text, P(s*(radius+.003f),0,0), .032f,
                    light > 145 ? Color.black : Color.white, s > 0 ? 270 : 90);
        }

        static void Stand(LightRide ride, Transform body, Vector3 joint, Vector3 foot)
        {
            var t = ride.Stand = Root(body, "Yan ayak", joint);
            Axle(body, joint, .032f, .026f, Steel);
            Rod(t, "Destek", Metal, .009f, default(Vector3), foot-joint);
            Plate(t, foot-joint, P(.037f,.018f,.064f), .006f, Black, "Pabuç");
        }

        static void LampFront(LightRide ride, Vector3 face)
        {
            var p = ride.Steer;
            Put(p, "Far gövdesi", Turned(new(38,0), new(41,-6), new(38,-25),
                new(24,-49), new(0,-55)), Chrome, face).localEulerAngles = P(90,0,0);
            var glass = Disc(p, face, .068f, .011f, 0xe9edef);
            glass.localEulerAngles = P(90,0,0);
            ride.Lens = glass.GetComponent<Renderer>();
        }

        static void Bars(LightRide ride, Vector3 stem, int band, bool bike)
        {
            var p = ride.Steer;
            foreach (int s in Sides)
            {
                Vector3 g = (s < 0 ? ride.GripL : ride.GripR) - ride.Pivot;
                Vector3 clamp = g - P(s*.071f,0,0);
                if (bike)
                    Bend(p, "Gidon", Chrome, .013f, stem, stem+P(s*.12f,.006f,-.012f),
                        clamp+P(-s*.052f,-.01f,.04f), clamp, g);
                else Rod(p, "Gidon", Black, .015f, stem, g);
                Axle(p,g,.038f,.126f,band);
                for (int i = -3; i <= 3; i++)
                    Axle(p,g+P(i*.017f,0,0),.041f,.004f,Rubber);
                Axle(p,g+P(s*.064f,0,0),.042f,.012f,Steel);
                Axle(p,clamp,.044f,.025f,Rubber);
                if (!bike && s > 0)
                {
                    Rod(p,"Gaz kolu",Black,.011f,clamp,clamp+P(.015f,-.037f,-.019f));
                    continue;
                }
                var hinge = clamp+P(0,-.014f,.041f);
                Rod(p,"Fren yatağı",Black,.012f,clamp,hinge);
                Bend(p,"Fren kolu",Chrome,.006f,hinge,hinge+P(s*.038f,0,.022f),hinge+P(s*.111f,0,.013f));
                Bend(p,"Fren teli",Black,.003f,hinge,hinge+P(-s*.045f,-.061f,.043f),
                    stem+P(s*.075f,-.145f,.044f),stem+P(0,-.105f,.02f));
            }
        }

        static void Wheels(LightRide ride, Transform body, Vector3 rear, Vector3 front, bool bike, int band)
        {
            var stripe = Finish(band,.68f);
            ride.Rear = Wheel(body,rear,bike,stripe);
            ride.Front = Wheel(ride.Steer,front-ride.Pivot,bike,stripe);
        }

        static void ClearColliders(Transform body)
        {
            foreach (var c in body.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);
        }

        static void Gear(Transform p, Vector3 at, float r, int teeth)
        {
            Axle(p,at,2*r,.009f,Steel);
            for (int i = 0; i < teeth; i++)
            {
                float a = i*2*Mathf.PI/teeth;
                Plate(p,at+Radial(r+.002f,a),P(.007f,.012f,.009f),.002f,Chrome,"Diş")
                    .localEulerAngles = P(a*Mathf.Rad2Deg,0,0);
            }
        }

        static void Drive(LightRide ride, Transform body, Vector3 bb, Vector3 rear, Material coat, Material stripe)
        {
            var c = ride.Crank = Root(body,"Aynakol",bb);
            Axle(body,bb,.054f,.125f,Steel);
            Axle(c,default,.032f,.237f,Silver);
            Vector3 offset = P(.077f,0,0);
            Gear(c,offset,.087f,32);
            Gear(ride.Rear,offset,.044f,16);
            Axle(ride.Rear,P(.06f,0,0),.023f,.054f,Steel);
            Axle(c,offset,.137f,.016f,Rubber);
            foreach (int s in Sides)
            {
                Vector3 n = P(0,s,0) + P(0,0,s*.065f-.094f);
                n.Normalize();
                Rod(body,"Zincir",Black,.003f,bb+offset+n*.092f,rear+offset+n*.049f);
                var tip = P(s*.116f,s*.165f,0);
                Rod(c,"Kol",Chrome,.012f,P(tip.x,0,0),tip);
                Axle(c,tip+P(s*.017f,0,0),.024f,.054f,Steel);
                var pedal = Root(c,"Pedal",P(s*.17f,tip.y,0));
                if (s < 0) ride.PedalL = pedal;
                else ride.PedalR = pedal;
                Plate(pedal,default,P(.084f,.021f,.074f),.006f,Black,"Pedal tablası");
                for (int i = -1; i <= 1; i++)
                    Plate(pedal,P(0,0,i*.022f),P(.075f,.029f,.008f),.003f,stripe,"Diş");
            }
            Plate(body,P(.093f,.398f,-.284f),P(.009f,.043f,.494f),.009f,coat,"Zincir siperi")
                .localEulerAngles = P(1.6f,0,0);
            Rod(body,"Siper bağı",Metal,.006f,P(.083f,.33f,-.52f),P(.095f,.33f,-.52f),P(.095f,.39f,-.51f));
        }

        static void Saddle(Transform body, Material stripe)
        {
            Rod(body,"Sele rayı",Chrome,.009f,P(0,.827f,-.32f),P(0,.831f,-.17f),P(0,.884f,-.15f));
            foreach (int s in Sides)
            {
                Rod(body,"Yay yatağı",Metal,.008f,P(0,.827f,-.30f),P(s*.064f,.827f,-.30f));
                var spring = new List<Vector3>();
                for (int i = 0; i <= 48; i++)
                {
                    float a = i*Mathf.PI/6;
                    spring.Add(P(s*(.049f+.015f*Mathf.Cos(a)),.827f+i*.00125f,-.30f+.015f*Mathf.Sin(a)));
                }
                Rod(body,"Sele yayı",Chrome,.0035f,spring.ToArray());
            }
            Put(body,"Deri sele",Loft((-.375f,.052f,.884f,.907f,3),(-.34f,.098f,.873f,.919f,3),
                (-.24f,.084f,.876f,.92f,3),(-.17f,.038f,.877f,.911f,3),(-.112f,.025f,.884f,.91f,2)),
                Finish(0x302e30,.34f)).localEulerAngles = P(0,-90,0);
            Plate(body,P(0,.895f,-.376f),P(.071f,.012f,.009f),.003f,stripe,"Sele arması");
        }

        static void Basket(Transform p, Vector3 pivot, Material stripe)
        {
            var t = Root(p,"Sepet",P(0,.777f,.595f)-pivot);
            for (int i = 0; i <= 5; i++)
            {
                float y = i*.042f, x = .144f+i*.005f, z = .105f+i*.003f;
                Put(t,"Sepet halkası",Tube(new[]{P(-x,y,-z),P(x,y,-z),P(x,y,z),P(-x,y,z)},
                    i==5 ? .006f : .003f,8,true),i==5 ? stripe : Metal);
            }
            for (int i = -5; i <= 5; i++)
            {
                float u = i/5f;
                Rod(t,"Sepet teli",Metal,.0026f,P(.169f*u,.21f,-.12f),P(.144f*u,0,-.105f),
                    P(.144f*u,0,.105f),P(.169f*u,.21f,.12f));
                if (Mathf.Abs(i)==5) continue;
                Rod(t,"Sepet teli",Metal,.0026f,P(-.169f,.21f,.12f*u),P(-.144f,0,.105f*u),
                    P(.144f,0,.105f*u),P(.169f,.21f,.12f*u));
            }
            foreach (int s in Sides)
                Rod(t,"Sepet desteği",Chrome,.006f,P(s*.052f,-.447f,-.045f),P(s*.058f,0,.063f),
                    P(s*.058f,0,-.105f),P(0,.165f,-.216f));
        }

        internal static LightRide Bicycle(Transform lean, int paint, int band)
        {
            var r = new LightRide {
                Radius=.33f, Pivot=P(0,.80f,.42f), Rake=P(0,1,-.30f).normalized,
                GripL=P(-.29f,1.06f,.20f), GripR=P(.29f,1.06f,.20f), Seat=P(0,.92f,-.24f)
            };
            var body = Root(lean,"Kırlangıç");
            var p = r.Steer = Root(body,"Ön takım",r.Pivot);
            var coat = Finish(paint,.8f,.12f);
            var stripe = Finish(band,.68f);
            Vector3 rear=P(0,.33f,-.52f), front=P(0,.33f,.55f), bb=P(0,.30f,-.06f);
            Vector3 low=P(0,.74f,.438f), high=P(0,.89f,.393f), collar=P(0,.75f,-.195f);
            Vector3 f=front-r.Pivot, stem=P(0,1.04f,.348f)-r.Pivot;
            Rod(body,"Alın borusu",coat,.033f,low,high);
            Rod(body,"Alt boru",coat,.026f,bb,low);
            Label(body,bb,low,.026f,paint,"KIRLANGIÇ");
            Rod(body,"Sele borusu",coat,.021f,bb,collar);
            Rod(body,"Sele mili",Chrome,.014f,collar,P(0,.828f,-.218f));
            Disc(body,collar,.05f,.023f,band);
            Bend(body,"Üst boru",coat,.018f,collar,P(0,.729f,.048f),P(0,.85f,.405f));
            Rod(p,"Boğaz",Chrome,.017f,low-r.Pivot-r.Rake*.035f,stem);
            Rod(p,"Bilezik",stripe,.026f,high-r.Pivot,high-r.Pivot+r.Rake*.027f);
            foreach (int s in Sides)
            {
                Vector3 end=rear+P(s*.05f,0,0), crown=P(s*.052f,.712f,.446f)-r.Pivot;
                Rod(body,"Arka çatal",coat,.011f,bb+P(s*.045f,0,0),end,P(s*.045f,.68f,-.245f),collar);
                Bend(p,"Maşa",coat,.014f,f+P(s*.052f,0,0),f+P(s*.052f,.09f,-.035f),crown);
                Rod(p,"Maşa tacı",Chrome,.015f,crown,P(0,crown.y,crown.z));
                Rod(body,"Bagaj ayağı",Metal,.006f,end,P(s*.067f,.726f,-.68f),P(s*.067f,.726f,-.33f),collar);
                Axle(p,f+P(s*.054f,0,0),.036f,.035f,Steel);
            }
            Axle(body,rear,.022f,.129f,Silver);
            for (int i=0; i<6; i++)
                Rod(body,"Bagaj traversi",Chrome,.005f,P(-.067f,.726f,-.68f+i*.07f),P(.067f,.726f,-.68f+i*.07f));
            Plate(body,P(0,.719f,-.692f),P(.092f,.044f,.024f),.009f,Black,"Reflektör yatağı");
            Plate(body,P(0,.719f,-.706f),P(.077f,.032f,.013f),.005f,Paint(0xbc2025),"Reflektör");
            Fender(body,rear,false,true,coat);
            Fender(p,f,true,true,coat);
            Saddle(body,stripe);
            Bars(r,stem,band,true);
            Disc(p,stem+P(-.119f,.018f,-.012f),.035f,.033f,Rubber);
            Ball(p,stem+P(-.119f,.037f,-.012f),P(.057f,.034f,.057f),Silver);
            Basket(p,r.Pivot,stripe);
            Rod(p,"Far bağı",Black,.009f,P(0,.777f,.70f)-r.Pivot,P(0,.737f,.712f)-r.Pivot);
            LampFront(r,P(0,.737f,.749f)-r.Pivot);
            Stand(r,body,P(-.057f,.322f,-.39f),P(-.205f,.009f,-.48f));
            Wheels(r,body,rear,front,true,band);
            Drive(r,body,bb,rear,coat,stripe);
            ClearColliders(body);
            return r;
        }

        internal static LightRide Scooter(Transform lean, int paint, int band)
        {
            Vector3 rear=P(0,.125f,-.46f), front=P(0,.125f,.46f), top=P(0,1.10f,.30f);
            var r = new LightRide {
                Radius=.125f, Pivot=Vector3.Lerp(front,top,.25f), Rake=(top-front).normalized,
                GripL=P(-.24f,1.10f,.30f), GripR=P(.24f,1.10f,.30f), Seat=P(0,.20f,-.05f)
            };
            var body = Root(lean,"Çekirge");
            var p = r.Steer = Root(body,"Ön takım",r.Pivot);
            var coat = Finish(paint,.77f,.14f);
            var stripe = Finish(band,.66f);
            Vector3 f=front-r.Pivot, stem=top-r.Pivot;
            // Arka teker boşluğunun iki yanında tablanın kenarları uzar.
            Plate(body,P(0,.151f,-.028f),P(.163f,.072f,.568f),.014f,coat,"Batarya kutusu");
            Plate(body,P(0,.186f,-.029f),P(.151f,.02f,.55f),.006f,Black,"Kauçuk");
            for (int i=0; i<22; i++)
                Plate(body,P(0,.196f,-.28f+i*.023f),P(.134f,.008f,.009f),.003f,
                    i%7==0 ? Finish(0x38383a,.32f) : Black,"Tırtıl");
            Bend(body,"Boyun",coat,.036f,P(0,.151f,.194f),P(0,.168f,.267f),
                P(0,.301f,.352f),r.Pivot);
            Rod(body,"Yatak",Black,.041f,r.Pivot-r.Rake*.047f,r.Pivot+r.Rake*.047f);
            Rod(p,"Direksiyon mili",Chrome,.023f,f+r.Rake*.16f,r.Rake*.126f);
            Rod(p,"Gidon borusu",coat,.029f,r.Rake*.105f,stem);
            Label(p,r.Rake*.105f,stem,.029f,paint,"ÇEKİRGE");
            Rod(p,"Katlama bileziği",Black,.039f,r.Rake*.066f,r.Rake*.14f);
            Axle(p,r.Rake*.091f,.037f,.096f,Steel);
            Plate(p,r.Rake*.134f+P(0,0,.038f),P(.039f,.108f,.021f),.008f,stripe,"Mandal")
                .localRotation = Quaternion.FromToRotation(Vector3.up,r.Rake);
            Bend(p,"Kanca",Black,.009f,stem+P(0,-.185f,.03f),stem+P(0,-.193f,-.023f),
                stem+P(0,-.18f,-.043f),stem+P(0,-.156f,-.043f));
            foreach (int s in Sides)
            {
                Plate(body,P(s*.076f,.155f,-.05f),P(.038f,.07f,.62f),.009f,coat,"Kenar");
                Plate(body,P(s*.095f,.155f,-.05f),P(.008f,.011f,.57f),.003f,Paint(band,true),"Işık şeridi");
                Rod(body,"Salıncak",Black,.018f,rear+P(s*.065f,0,0),P(s*.071f,.154f,-.295f));
                Vector3 crown=f+r.Rake*.168f;
                Rod(p,"Maşa",coat,.019f,f+P(s*.065f,0,0),crown+P(s*.065f,0,0),crown);
                foreach (var t in new[]{body,p})
                {
                    Vector3 center=t==body ? rear : f;
                    Axle(t,center+P(s*.061f,0,0),.037f,.054f,Steel);
                    Axle(t,center+P(s*.088f,0,0),.024f,.01f,Rubber);
                }
            }
            Fender(body,rear,false,false,coat);
            Plate(body,P(0,.216f,-.578f),P(.087f,.045f,.032f),.012f,Black,"Stop yuvası");
            Plate(body,P(0,.216f,-.596f),P(.069f,.029f,.014f),.006f,Paint(0xd51b22,true),"Stop");
            Stand(r,body,P(-.086f,.133f,-.236f),P(-.174f,.009f,-.295f));
            Bars(r,stem,band,false);
            LampFront(r,stem+P(0,-.075f,.079f));
            var dash = Root(p,"Gösterge",stem+P(0,.019f,-.012f));
            dash.localEulerAngles = P(-24,0,0);
            Plate(dash,default,P(.112f,.039f,.085f),.013f,Black,"Ekran kasası");
            Plate(dash,P(0,.02f,0),P(.094f,.009f,.067f),.004f,Paint(0x15181a,true),"Cam");
            for (int i=0; i<4; i++)
                Plate(dash,P(-.027f+i*.017f,.025f,0),P(.012f,.007f,.026f),.002f,Paint(band,true),"Pil");
            Plate(dash,P(.036f,.025f,0),P(.006f,.007f,.012f),.002f,Chrome,"Pil ucu");
            Wheels(r,body,rear,front,false,band);
            ClearColliders(body);
            return r;
        }
    }
}
