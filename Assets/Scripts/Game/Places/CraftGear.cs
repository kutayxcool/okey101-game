using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // El emeği malların satıldığı eşyalar.
    internal static class CraftGear
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static readonly int[] sides = { -1, 1 };
        const int Cream = 0xffedc8, Ink = 0x191524, Plum = 0x612887, Silver = 0xc3b9da;
        static Mesh sidePane, straps, grip, wheel, handle, pan, stem, fold, arrow;
        static Material checks, warning;

        static void Row(List<Vector3> cells, int n, float pitch, float y, float z, float x = 0)
        {
            for (int i = 0; i < n; i++)
                cells.Add(P(x + (i - (n - 1) * .5f) * pitch, y, z));
        }

        static void Lace(Transform g, float y, float z)
        {
            Box(g, P(-.06f,y,z), P(.96f,.024f,.006f), Cream);
            for (int i = 0; i < 32; i++)
                Ball(g, P(-.525f+i*.03f,y-.012f,z), P(.029f,.018f,.005f), Cream);
            for (int i = 0; i < 3; i++)
            {
                float x = -.38f+i*.32f;
                Soft(g,P(x,y,z+.007f),P(.102f,.05f,.008f),.003f,Brass);
                Box(g,P(x,y,z+.013f),P(.092f,.04f,.004f),Cream);
            }
        }

        internal static void Showcase(Transform g, Material wood, Material metal, List<Vector3> cells)
        {
            Soft(g,P(0,.045f,0),P(1.11f,.09f,.42f),.012f,wood);
            Soft(g,P(0,.475f,-.012f),P(1.18f,.77f,.466f),.018f,wood);
            for (int i = -1; i <= 1; i++)
            {
                float x = i*.38f;
                Soft(g,P(x,.476f,.228f),P(.354f,.663f,.014f),.006f,wood);
                Soft(g,P(x,.476f,.237f),P(.31f,.61f,.004f),.002f,metal);
                Soft(g,P(x,.476f,.244f),P(.30f,.60f,.010f),.005f,wood);
                foreach (int s in sides)
                    Soft(g,P(x,.476f+s*.197f,.254f),P(.092f,.092f,.01f),.004f,metal)
                        .localEulerAngles = P(0,0,45);
            }
            Soft(g,P(0,.88f,0),P(1.2f,.04f,.5f),.009f,Finish(0xf5e5ce,.74f));
            var glass = Bootstrap.Current.glass;
            // Sağdaki servis payı fanusun dışında.
            var hood = Group(g,"Fanus",P(-.06f,.90f,0));
            sidePane ??= Prism(new Vector2[] {new(.20f,0),new(.20f,.44f),
                new(-.14f,.44f),new(-.222f,0)},.006f);
            foreach (int s in sides)
            {
                float x = s*.512f;
                Block(hood,P(x,.22f,-.21f),P(.016f,.44f,.02f),metal,0xdab057);
                Put(hood,"Yan cam",sidePane,glass,P(x-.003f,0,0))
                    .localRotation = Quaternion.LookRotation(Vector3.down,Vector3.right);
                Block(hood,P(x,.45f,-.03f),P(.016f,.02f,.34f),metal,0xdab057);
                Block(hood,P(s*.501f,.212f,-.08f),P(.016f,.012f,.24f),metal,0xdab057);
            }
            var front = Group(hood,"Eğimli cam",P(0,0,.232f));
            front.localEulerAngles = P(-10.56f,0,0);
            foreach (int s in sides)
                Block(front,P(s*.512f,.2235f,0),P(.016f,.447f,.02f),metal,0xdab057);
            Block(front,P(0,.2235f,0),P(1.008f,.447f,.006f),glass,0xaadddd);
            Block(hood,P(0,.45f,.15f),P(1.04f,.02f,.02f),metal,0xdab057);
            Block(hood,P(0,.456f,-.03f),P(1.008f,.008f,.34f),glass,0xaadddd);
            Block(hood,P(0,.224f,-.08f),P(1.008f,.012f,.24f),glass,0xaadddd);
            Soft(hood,P(0,.446f,.114f),P(.88f,.012f,.02f),.005f,Paint(0xffcf82,true));
            Lace(g,.888f,.253f);
            Lace(g,1.117f,.043f);
            Ball(g,P(-.06f,1.36f,.18f),P(.38f,.12f,.04f),0xe7b551);
            Sign(g,"EL EMEĞİ",P(-.06f,1.36f,.204f),.05f,Rgb(0x801c29),180);
            for (int i = 0; i < 6; i++)
                Box(g,P(.53f,.903f+i*.006f,-.103f+i*.004f),P(.10f,.006f,.16f),
                    i%2 == 0 ? 0xbb8448 : 0xd6a165);
            grip ??= Tube(new[]{P(-.024f,0,.09f),P(-.009f,0,-.078f),P(0,0,-.087f),
                P(.009f,0,-.078f),P(.024f,0,.09f)},.005f);
            Put(g,"Maşa",grip,Brass,P(.53f,.905f,.112f));
            foreach (int s in sides)
                Ball(g,P(.53f+s*.024f,.906f,.217f),P(.026f,.012f,.03f),0xc59647);
            Row(cells,6,.16f,.90f,.114f,-.06f);
            Row(cells,6,.16f,.90f,-.064f,-.06f);
            Row(cells,6,.16f,1.13f,-.08f,-.06f);
            Blocker(g,P(0,.71f,0),P(1.2f,1.42f,.5f));
        }

        internal static void Tray(Transform g, List<Vector3> cells)
        {
            var oak = Finish(0xa4592f,.42f);
            Soft(g,P(0,.008f,0),P(.62f,.016f,.36f),.005f,oak);
            if (!checks)
                checks = Lit(Tex(192,(x,y)=>Rgb(((x/12+y/24)&1)==0 ? Cream : 0xc33339)));
            Block(g,P(0,.019f,0),P(.58f,.006f,.32f),checks,Cream);
            foreach (int s in sides)
            {
                Soft(g,P(0,.043f,s*.17f),P(.58f,.054f,.02f),.004f,oak);
                Soft(g,P(s*.30f,.043f,0),P(.02f,.054f,.29f),.004f,oak);
                foreach (int t in sides)
                {
                    Soft(g,P(s*.30f,.043f,t*.1625f),P(.02f,.054f,.035f),.004f,Brass);
                    Ball(g,P(s*.30f,.043f,t*.183f),P(.01f,.01f,.006f),0xfad78e);
                }
            }
            Soft(g,P(0,.035f,.187f),P(.254f,.07f,.014f),.006f,oak);
            Sign(g,"EL EMEĞİ",P(0,.035f,.198f),.039f,Rgb(Cream),180);
            straps ??= Tube(new[]{P(-.22f,.07f,-.17f),P(-.10f,.52f,-.20f),
                P(0,.60f,-.36f),P(.10f,.52f,-.20f),P(.22f,.07f,-.17f)},.01f);
            Put(g,"Deri askı",straps,Finish(0x593324,.36f));
            Row(cells,4,.156f,.022f,.072f);
            Row(cells,4,.156f,.022f,-.072f);
        }

        static Mesh outer, inner;

        // Dört yüzü aynı köşe halkalarından çıkar.
        static Mesh Shell(float inset)
        {
            var v = new List<Vector3>();
            var indices = new List<int>();
            Vector3 Corner(int i, bool top)
            {
                float x = (top ? .875f : .795f) - inset;
                float z = (top ? .525f : .445f) - inset;
                return P((i%4 == 0 || i%4 == 3) ? -x : x,top ? 1.15f : .18f,i%4 < 2 ? z : -z);
            }
            for (int i = 0; i < 4; i++)
            {
                int a = v.Count;
                v.Add(Corner(i,false));
                v.Add(Corner(i+1,false));
                v.Add(Corner(i+1,true));
                v.Add(Corner(i,true));
                indices.AddRange(new[]{a,a+1,a+2,a,a+2,a+3});
            }
            if (inset > 0) indices.Reverse();
            var m = new Mesh { vertices = v.ToArray(), triangles = indices.ToArray() };
            m.RecalculateNormals();
            return m;
        }

        internal static Transform[] Dumpster(Transform g)
        {
            var green = Finish(0x30735b,.46f,.25f);
            var rim = Finish(0x205146,.53f,.3f);
            var steel = Finish(0x657375,.52f,.45f);
            var plastic = Finish(0x203637,.41f);
            Box(g,P(0,.17f,0),P(1.59f,.02f,.89f),0x142928);
            Put(g,"Sac kasa",outer ??= Shell(0),green);
            Put(g,"İç yüz",inner ??= Shell(.026f),Paint(0x152e2b));
            wheel ??= Turned(new(0,32),new(53,32),new(65,20),new(65,-20),new(53,-32),new(0,-32));
            handle ??= Tube(new[]{P(0,0,-.17f),P(.09f,0,-.17f),P(.11f,0,-.15f),
                P(.11f,0,.15f),P(.09f,0,.17f),P(0,0,.17f)},.019f);
            if (!warning)
                warning = Lit(Tex(256,(x,y)=>Rgb(((x+y/12)/16&1)==0 ? 0xfac634 : Ink)));
            var lids = new Transform[2];
            foreach (int s in sides)
            {
                Soft(g,P(0,1.165f,s*.505f),P(1.75f,.03f,.04f),.007f,rim);
                Soft(g,P(s*.855f,1.165f,0),P(.04f,.03f,.97f),.007f,rim);
                Put(g,"Kaldırma kolu",handle,steel,P(s*.854f,.895f,0),s<0 ? 180 : 0);
                foreach (int t in sides)
                {
                    var caster = Group(g,"Teker",P(s*.68f,0,t*.335f));
                    Put(caster,"Lastik",wheel,Paint(0x25292e),P(0,.065f,0))
                        .localEulerAngles = P(0,0,90);
                    Box(caster,P(0,.145f,0),P(.104f,.03f,.08f),0x738183);
                    foreach (int k in sides)
                    {
                        Box(caster,P(k*.042f,.094f,0),P(.02f,.072f,.048f),0x738183);
                        Ball(caster,P(k*.056f,.067f,0),P(.008f,.023f,.023f),0xbabfb9);
                    }
                    Soft(g,P(s*.84937f,.675f,t*.326f),P(.027f,.79f,.05f),.012f,rim)
                        .localEulerAngles = P(0,0,-s*4.715f);
                }
                var face = Group(g,"Kabartma",P(0,.18f,s*.445f),s<0 ? 180 : 0);
                face.localRotation *= Quaternion.Euler(4.715f,0,0);
                foreach (int t in sides)
                {
                    for (int i = 0; i < 3; i++)
                        Soft(face,P(t*(.39f+.145f*i),.55f,.014f),P(.054f,.69f,.028f),.013f,green);
                    for (int j = 0; j < 4; j++)
                    {
                        float y = .055f+j*.018f;
                        Ball(face,P(t*(.765f-.009f*j),y,.003f),P(.042f-j*.007f,.026f,.006f),0x98512e);
                        Box(face,P(t*.76f,.73f+j*.028f,.003f),P(.075f-j*.01f,.005f,.006f),0xb6b39a)
                            .localEulerAngles = P(0,0,t*21);
                    }
                }
                if (s > 0)
                {
                    Block(face,P(0,.11f,.004f),P(1.36f,.086f,.008f),warning,Ink);
                    arrow ??= Tube(new[]{P(-.142f,0,0),P(.118f,0,0),P(.063f,.058f,0)},.019f);
                    for (int j = 0; j < 3; j++)
                    {
                        var mark = Group(face,"Dönüş oku",P(0,.55f,0));
                        mark.localEulerAngles = P(0,0,120*j);
                        Put(mark,"Ok",arrow,Paint(0xf1f5de),P(0,-.126f,.019f));
                    }
                }
                var hinge = Group(g,"Menteşe",P(s*.432f,1.2188f,-.50f));
                lids[(s+1)/2] = hinge;
                var lid = Group(hinge,"Kapak",Vector3.zero);
                lid.localEulerAngles = P(2.24f,0,0);
                Soft(lid,P(0,.025f,.525f),P(.85f,.05f,.99f),.018f,plastic);
                for (int i = -2; i <= 2; i++)
                    Soft(lid,P(i*.144f,.066f,.46f),P(.056f,.032f,.72f),.015f,plastic);
                foreach (int t in sides)
                {
                    Box(g,P(s*.432f+t*.28f,1.2f,-.5f),P(.104f,.04f,.038f),0x455557);
                    Box(lid,P(t*.28f,.016f,.024f),P(.08f,.022f,.048f),0x203637);
                    Disc(hinge,P(t*.28f,0,0),.06f,.132f,0x566465).localEulerAngles = P(0,0,90);
                }
                Soft(lid,P(0,.068f,.943f),P(.232f,.036f,.063f),.014f,rim);
            }
            var bag = Group(g,"Çöp torbası",P(1.07573f,0,.27f));
            Ball(bag,P(0,.24f,0),P(.55f,.48f,.46f),0x30303e);
            Ball(bag,P(0,.498f,0),P(.104f,.052f,.081f),0x191b24);
            foreach (int s in sides)
                Ball(bag,P(s*.035f,.55f,0),P(.072f,.085f,.06f),0x393944)
                    .localEulerAngles = P(0,0,-s*29);
            Soft(g,P(-1.00822f,.158f,0),P(.404f,.316f,.39f),.009f,Paint(0xb18252));
            Box(g,P(-1.00822f,.319f,0),P(.065f,.006f,.39f),0xe3be85);
            Box(g,P(-1.00822f,.265f,.198f),P(.065f,.102f,.006f),0xe3be85);
            Blocker(g,P(0,.59f,0),P(1.75f,1.18f,1.05f));
            return lids;
        }

        static void Pearl(Transform g, Vector3 at, float scale)
        {
            var shell = Group(g,"Siyah inci",at);
            shell.localScale = Vector3.one*scale;
            for (int i = -4; i <= 4; i++)
            {
                var fan = Group(shell,"Sedef",Vector3.zero);
                fan.localEulerAngles = P(0,0,i*16);
                Ball(fan,P(0,.105f,.026f),P(.082f,.208f,.052f),
                    i%2==0 ? 0xe5cdf3 : 0xb280d5);
            }
            Ball(shell,P(0,.077f,.128f),P(.156f,.156f,.156f),0x100e1c)
                .GetComponent<Renderer>().sharedMaterial = Finish(0x100e1c,.96f,.37f);
            Ball(shell,P(.031f,.112f,.19f),P(.027f,.022f,.013f),0xe6d5ff);
            Ball(shell,P(0,-.012f,.132f),P(.355f,.054f,.19f),0xc495e2);
        }

        static void Scale(Transform g)
        {
            var b = Group(g,"Terazi",P(-.842f,.92f,.159f));
            Soft(b,P(0,.026f,0),P(.284f,.052f,.226f),.016f,Finish(Ink,.72f));
            stem ??= Turned(new(0,162),new(34,162),new(15,139),new(16,83),new(64,62),
                new(64,52),new(0,52));
            Put(b,"Ayak",stem,Brass);
            pan ??= Turned(new(0,176),new(47,176),new(107,192),new(138,211),new(145,211),new(108,186),new(47,170),
                new(0,170));
            // Çanağın dışı ve içi.
            Put(b,"Kefe",pan,Brass);
            Disc(b,P(0,.166f,0),.092f,.008f,Silver);
            Box(b,P(0,.078f,.088f),P(.04f,.036f,.048f),Ink);
            Disc(b,P(0,.078f,.125f),.112f,.026f,0xcc9c56).localEulerAngles = P(90,0,0);
            Disc(b,P(0,.078f,.141f),.094f,.006f,Cream).localEulerAngles = P(90,0,0);
            Box(b,P(.009f,.089f,.147f),P(.005f,.039f,.006f),0xac2545).localEulerAngles = P(0,0,-38);
        }

        internal static void PearlStand(Transform g, List<Vector3> cells)
        {
            var lacquer = Finish(Ink,.88f,.16f);
            var velvet = Finish(0x46185d,.09f);
            var trim = Finish(0x9250bf,.64f,.34f);
            var neon = Paint(0xc354ff,true);
            Soft(g,P(0,.055f,0),P(2.10f,.11f,.85f),.019f,lacquer);
            Soft(g,P(0,.475f,0),P(2.20f,.73f,1),.032f,lacquer);
            Soft(g,P(0,.85f,0),P(2.27f,.02f,1.07f),.009f,neon);
            Soft(g,P(0,.89f,0),P(2.30f,.06f,1.10f),.018f,lacquer);
            Blocker(g,P(0,.46f,0),P(2.3f,.92f,1.1f));
            for (int i = -3; i <= 3; i++)
            {
                float h = .154f-.022f*Mathf.Abs(i);
                Soft(g,P(i*.26f,.475f,.51f),P(h,h,.02f),.008f,trim)
                    .localEulerAngles = P(0,0,45);
            }
            for (int j = 0; j < 2; j++)
            {
                float z = .26f-j*.29f, h = .10f+j*.135f;
                Soft(g,P(0,.92f+h/2,z),P(1.22f,h,.29f),.018f,velvet);
                Soft(g,P(0,.89f+h,z+.15f),P(1.19f,.012f,.01f),.005f,trim);
                Row(cells,7,.17f,.92f+h,z);
            }
            Scale(g);
            Soft(g,P(.836f,.988f,.106f),P(.32f,.136f,.25f),.016f,lacquer);
            Soft(g,P(.836f,1.068f,.106f),P(.33f,.024f,.26f),.008f,trim);
            Box(g,P(.836f,1.083f,.106f),P(.135f,.006f,.015f),Ink);
            Soft(g,P(.836f,1.039f,.239f),P(.053f,.063f,.016f),.007f,Brass);
            Ball(g,P(.836f,1.032f,.25f),P(.012f,.018f,.006f),Ink);

            foreach (int s in sides)
            {
                foreach (int t in sides)
                {
                    float x = s*1.06f, z = t*.46f;
                    Disc(g,P(x,1.62f,z),.044f,1.40f,Ink);
                    foreach (float y in new[]{.96f,2.28f})
                        Disc(g,P(x,y,z),.062f,.08f,Plum);
                }
                Soft(g,P(0,2.305f,s*.46f),P(2.076f,.03f,.032f),.007f,lacquer);
            }
            for (int i = 0; i < 15; i++)
            {
                float x = (i-7)*(2.3f/15);
                int c = i%2==0 ? Ink : Plum;
                Box(g,P(x,2.35f,0),P(2.3f/15,.06f,1.1f),c);
                Soft(g,P(x,2.257f,.527f),P(2.3f/15,.126f,.046f),.017f,Paint(c));
                Ball(g,P(x,2.194f,.527f),P(.151f,.11f,.042f),c);
            }
            Soft(g,P(0,2.265f,.568f),P(1.04f,.39f,.036f),.017f,trim);
            Soft(g,P(0,2.265f,.598f),P(1.014f,.364f,.024f),.011f,lacquer);
            Pearl(g,P(0,2.264f,.61f),.83f);
            Sign(g,"SİYAH İNCİ",P(0,2.155f,.615f),.112f,Rgb(0xd582ff),180);

            var crates = Group(g,"Sandıklar",P(.842f,0,-.805f));
            for (int i = 0; i < 3; i++)
            {
                float y = .142f+i*.284f;
                Soft(crates,P(0,y,0),P(.512f,.284f,.444f),.016f,lacquer);
                foreach (int s in sides)
                    Box(crates,P(s*.204f,y,-.228f),P(.036f,.26f,.012f),Plum);
                Pearl(Group(crates,"Mühür",P(0,y-.045f,-.222f),180),Vector3.zero,.56f);
            }
            Blocker(crates,P(0,.426f,0),P(.512f,.852f,.444f));
            var seat = Group(g,"Katlanır tabure",P(-.82f,0,-.798f));
            Soft(seat,P(0,.422f,0),P(.438f,.044f,.392f),.016f,velvet);
            fold ??= Tube(new[]{P(0,.01061f,-.163f),P(0,.38139f,.163f)},.016f);
            foreach (int s in sides)
            {
                Put(seat,"Dış ayak",fold,trim,P(s*.184f,0,0));
                Put(seat,"İç ayak",fold,trim,P(s*.15f,0,0),180);
                Disc(seat,P(s*.173f,.196f,0),.03f,.073f,Silver).localEulerAngles = P(0,0,90);
                Box(seat,P(0,.392f,s*.163f),P(.398f,.016f,.038f),Ink);
            }
        }
    }
}
