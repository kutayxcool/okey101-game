using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;
using Species = Okey.Core.Career.Plant;
using Okey.Core.Career;

namespace Okey.Game
{
    internal static partial class GrowKit
    {
        static readonly Dictionary<string, Mesh> models = new();
        static Mesh Cached(string key, System.Func<Mesh> create)
        {
            if (!models.TryGetValue(key, out var m) || !m)
                models[key] = m = create();
            return m;
        }

        static Mesh Build(List<Vector3> v, List<int> t)
        {
            var m = new Mesh { vertices = v.ToArray(), triangles = t.ToArray() };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // On kenarlı dönel kesit. Yüz için ön tarafta düz bir alan bırak.
        static Mesh Profile(bool face, params Vector2[] rings)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (var r in rings)
            {
                int start = v.Count;
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI / 5;
                    float z = Mathf.Cos(a);
                    v.Add(new(r.x*Mathf.Sin(a), r.y, r.x*(face ? Mathf.Max(-.8f,z) : z)));
                    if (start == 0) continue;
                    int b = start+i, c = start+(i+1)%10;
                    if (rings[start/10-1].x > 0) t.AddRange(new[]{b-10,c-10,b});
                    if (r.x > 0) t.AddRange(new[]{b,c-10,c});
                }
            }
            return Build(v,t);
        }

        static Mesh Oval => Cached("oval", () => Profile(false, new(0,-1),new(.72f,-.7f),
            new(1,0),new(.72f,.7f),new(0,1)));
        static Mesh Stem => Cached("sap", () => Profile(false,new(0,0),new(1,0),new(.42f,1),new(0,1)));

        // Her iki yüz ayrı normal taşır. Uçtaki eğim sekiz adımda değişir.
        static Mesh Blade(bool teeth, int bend) => Cached($"yaprak{teeth}{bend}", () =>
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int side=0; side<2; side++)
            for (int i=0; i<=10; i++)
            {
                float u=i*.1f, w=i==10 ? 0 : Mathf.Sin(Mathf.PI*u);
                if (teeth && i%2==0) w*=.76f;
                int k=v.Count;
                for (int j=-1;j<=1;j++)
                    v.Add(new(j*w, .42f*u*(1-u)+.07f*w*j*j-.035f*bend*u*u*u,u));
                if (i==0) continue;
                for (int j=k;j<k+2;j++)
                {
                    if (i>1) t.AddRange(side==0 ? new[]{j-3,j,j-2} : new[]{j-3,j-2,j});
                    if (i<10) t.AddRange(side==0 ? new[]{j,j+1,j-2} : new[]{j,j-2,j+1});
                }
            }
            return Build(v,t);
        });

        internal sealed class PlantView
        {
            public Transform Root;
            public List<Transform> Parts = new();
            readonly MaterialPropertyBlock block = new();
            readonly List<(MeshFilter mesh, Renderer skin, Color color, float start,
                bool leaf, bool teeth, Quaternion angle)> items = new();
            readonly Mesh[,] blades = new Mesh[2,9];
            float previous=-1;

            internal Transform Add(Mesh model, Vector3 pos, Vector3 size, int rgb,
                float start=0, bool leaf=false, bool teeth=false, float yaw=0, float lift=0)
            {
                var f=Vessel(Root,"Bitki parçası",model,Paint(rgb));
                var tr=f.transform;
                tr.localPosition=pos;
                tr.localScale=size;
                tr.localRotation=Quaternion.Euler(-lift,yaw,0);
                if (leaf && !blades[teeth?1:0,0])
                    for (int i=0;i<=8;i++) blades[teeth?1:0,i]=Blade(teeth,i);
                items.Add((f,f.GetComponent<Renderer>(),Paint(rgb).GetColor("_BaseColor"),
                    start,leaf,teeth,tr.localRotation));
                return tr;
            }

            public void Grow(float growth,float health,float thirst)
            {
                float g=Mathf.Clamp01(growth), sick=1-Mathf.Clamp01(health);
                int bend=Mathf.RoundToInt(8*Mathf.Clamp01(thirst));
                Root.localScale=Vector3.one*Mathf.Max(.075f,g);
                foreach (var a in items)
                {
                    bool show=a.start==0 || g>a.start;
                    if (previous<0 || (a.start>0 && (previous>a.start)!=show))
                        a.mesh.gameObject.SetActive(show);
                    if (!show) continue;
                    if (a.leaf)
                    {
                        a.mesh.sharedMesh=blades[a.teeth?1:0,bend];
                        a.mesh.transform.localRotation=a.angle*Quaternion.Euler(22*sick,0,0);
                    }
                    block.SetColor("_BaseColor",Color.Lerp(a.color,new Color(.94f,.71f,.16f),
                        sick*(a.leaf ? .82f:.42f)));
                    if (a.leaf) block.SetFloat("_Smoothness",.43f);
                    a.skin.SetPropertyBlock(block);
                    block.Clear();
                }
                previous=g;
            }
        }

        internal static void Leaf(PlantView v, Vector3 basePoint, float yaw, float lift,
            float length, float width, int color, float start, bool teeth=false, bool pick=false)
        {
            var tr=v.Add(Blade(teeth,0),basePoint,new(width/2,length,length),color,start,true,teeth,yaw,lift);
            if (pick) v.Parts.Add(tr);
        }

        internal static PlantView Plant(Transform p, Species kind,int seed)
        {
            var v=new PlantView { Root=Root(p,kind.ToString(),Vector3.up*Soil) };
            int n=Growing.Plants[(int)kind].Parts;
            float phase=new System.Random(seed).Next(360);
            if (kind==Species.Mushroom) Mushrooms(v,n,phase);
            else if (kind==Species.Saffron) Crocus(v,n,phase);
            else if (kind==Species.Tobacco) Broad(v,n,phase);
            else
            {
                bool tea=kind==Species.Tea, coffee=kind==Species.Coffee, sage=kind==Species.Sage;
                bool comic=(int)kind>=(int)Species.Whisper;
                bool cactus=kind==Species.Snore;
                float h=comic ? .36f:coffee ? .62f:tea ? .39f:sage ? .34f:.43f;
                int green=kind switch {
                    Species.Tea=>0x2c7f45, Species.Coffee=>0x2b7a4e, Species.Sage=>0xa8c4b4,
                    Species.Whisper=>0x36b790, Species.Snore=>0x609848,
                    Species.Gossip=>0x67955a, _=>0x75cf56 };
                v.Add(Stem,Vector3.zero,new(cactus ? .06f:.013f,h,cactus ? .06f:.013f),green);
                int count=tea?30:coffee?16:comic?n:2*n;
                for (int i=0;i<count;i++)
                {
                    float u=(i/2)/(float)((count-1)/2);
                    float angle=phase+90*(i/2)+180*(i%2)+(tea?i*11:0);
                    float len=(tea ? .21f:coffee ? .21f:sage ? .17f:cactus ? .09f:.135f)*(1-.27f*u);
                    float y=Mathf.Lerp(.105f,comic ? .19f:h-.012f,u);
                    Leaf(v,new(0,y,0),angle,cactus?49:18+u*19,len,
                        len*(sage ? .28f:kind==Species.Tickle ? .85f:.56f),
                        i%3==0?green+0x080909:green,i<2 ? .06f:.26f+.52f*u,
                        kind==Species.Mint||kind==Species.Whisper,comic||(tea ? i%3==0 : !coffee && i%2==0));
                }
                if (tea)
                    for (int s=-1;s<=1;s+=2)
                        Leaf(v,new(0,h,0),phase+s*90,53,.093f,.037f,0xb4e450,.85f);
                if (tea) v.Add(Oval,new(0,h+.021f,0),new(.011f,.026f,.011f),0xdfef8d,.85f);
                if (coffee)
                    for (int i=0;i<n;i++)
                    {
                        float a=(phase+i*120+25*(i/3))*Mathf.Deg2Rad;
                        v.Parts.Add(v.Add(Oval,new(.020f*Mathf.Sin(a),.26f+.071f*(i/3),
                            .020f*Mathf.Cos(a)),new(.016f,.021f,.016f),i%2==0?0xde3035:0xac1431,.85f));
                    }
                if (comic) Face(v,kind,green,h);
            }
            v.Grow(0,1,0);
            return v;
        }

        // Tütün: dipten uca küçülen geniş yapraklar, tepede pembe borular.
        static void Broad(PlantView v,int n,float phase)
        {
            const float h=.50f;
            v.Add(Stem,Vector3.zero,new(.017f,h,.017f),0x8aa858);
            for (int i=0;i<n;i++)
            {
                float u=i/(n-1f), len=Mathf.Lerp(.30f,.15f,u);
                Leaf(v,new(0,Mathf.Lerp(.06f,h-.06f,u),0),phase+i*137.5f,14+u*30,len,len*.60f,
                    i%2==0?0x86a83e:0x9ab84a,i<2?.06f:.24f+.5f*u,false,true);
            }
            for (int i=0;i<5;i++)
            {
                float a=(phase+i*72)*Mathf.Deg2Rad;
                v.Add(Stem,new(0,h-.015f,0),new(.006f,.075f,.006f),0xe89ab4,.85f);
                v.Add(Oval,new(.022f*Mathf.Sin(a),h+.047f+.004f*i,.022f*Mathf.Cos(a)),new(.017f,.013f,.017f),0xf4b8cc,.85f);
            }
        }

        static void Crocus(PlantView v,int n,float phase)
        {
            for (int i=0;i<12;i++)
                Leaf(v,new(0,.018f,0),phase+i*30,42+i%3*10,.23f,.016f,0x487940,i<2 ? .05f:.27f+i*.034f);
            v.Add(Stem,Vector3.zero,new(.009f,.225f,.009f),0x799938);
            for (int i=0;i<n;i++)
                Leaf(v,new(0,.225f,0),phase+i*60,48+i%2*13,.115f,.062f,
                    i%2==0?0x9752cd:0xc284f1,.85f,false,true);
            for (int i=0;i<3;i++)
                v.Add(Stem,new(0,.225f,0),new(.004f,.105f,.004f),0xff7210,.85f,
                    yaw:phase+i*120,lift:-10);
        }

        static void Mushrooms(PlantView v,int n,float phase)
        {
            var wood=Cached("kütük",()=>Profile(false,new(0,0),new(1,0),new(1,1),new(0,1)));
            var log=v.Add(wood,new(-.144f,.069f,0),new(.07255f,.288f,.069f),0x75452e);
            log.localRotation=Quaternion.Euler(0,0,-90);
            for (int i=0;i<n;i++)
            {
                float x=(i-3)*.04f, z=i%2==0 ? .019f:-.019f;
                float y=.136f;
                float h=.054f+.027f*Mathf.Sin(phase+i*2);
                float start=i==3?0:.28f+.06f*i;
                var cluster=Root(v.Root,"Mantar",new(x,y,z));
                v.Parts.Add(cluster);
                var stalk=v.Add(Stem,new(0,-.005f,0),new(.014f,h+.005f,.014f),0xffe4bb,start);
                var cap=v.Add(Oval,new(0,h,0),new(.026f,.018f,.026f),i%2==0?0xbc603c:0xe39453,start);
                stalk.SetParent(cluster,false);
                cap.SetParent(cluster,false);
            }
        }

        static void Face(PlantView v,Species kind,int green,float h)
        {
            bool sleep=kind==Species.Snore, gossip=kind==Species.Gossip;
            bool laugh=kind==Species.Tickle, whisper=kind==Species.Whisper;
            const int ink=0x35213c;
            var head=Cached("baş",()=>Profile(true,new(0,-1),new(.78f,-.78f),new(1,-.5f),
                new(1,.5f),new(.78f,.78f),new(0,1)));
            v.Add(head,new(0,h,0),new(.109f,.115f,.1f),green,.29f);
            // Düz yanak z=-.080. Yüz ayrıntılarının arka sınırı z=-.084.
            void Mark(float x,float y,float rx,float ry,int c,float depth=0)
                => v.Add(Oval,new(x,h+y,-.086f-depth),new(rx,ry,.002f),c,.29f);
            for (int s=-1;s<=1;s+=2)
            {
                float x=s*.033f;
                if (sleep)
                    Mark(x,.013f,.016f,.004f,ink);
                else
                {
                    Mark(x,.015f,.013f,.018f,ink);
                    Mark(x-.004f,.022f,.004f,.004f,0xfffced,.003f);
                }
                Mark(s*.049f,-.009f,.009f,.005f,0xff957e);
                if (whisper)
                    Leaf(v,new(s*.093f,h+.026f,0),s*90,-14,.122f,.088f,0x56d9a6,.29f,true);
                if (gossip)
                {
                    var ring=Cached("küpe",()=>{
                        var path=new Vector3[12];
                        for (int j=0;j<12;j++)
                            path[j]=Quaternion.Euler(0,0,j*30)*Vector3.up*.024f;
                        return PlaceKit.Tube(path,.005f,6,true);
                    });
                    v.Add(ring,new(s*.103f,h-.067f,-.017f),Vector3.one,0xffbd32,.29f);
                }
            }
            Mark(0,-.026f,gossip ? .043f:laugh ? .029f:.009f,gossip ? .022f:laugh ? .019f:.011f,
                gossip?0xf24168:ink);
            if (gossip) Mark(0,-.026f,.023f,.005f,ink,.003f);
            if (laugh)
            {
                Mark(0,-.035f,.016f,.007f,0xff797a,.003f);
                Mark(0,-.015f,.018f,.004f,0xfff9de,.003f);
            }
            if (sleep)
            {
                v.Add(Stem,new(0,h+.081f,0),new(.094f,.112f,.094f),0x5654aa,.29f);
                v.Add(Oval,new(0,h+.084f,0),new(.103f,.018f,.103f),0xffeed3,.29f);
                v.Add(Oval,new(0,h+.202f,0),new(.04f,.032f,.04f),0xffeed3,.29f);
            }
        }
    }
}

