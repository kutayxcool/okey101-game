using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Okey.Core.Career;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// Kamerayı işe yaklaştırır, fare hareketlerini kurallara aktarır.
    internal sealed partial class GrowPlay : MonoBehaviour
    {
        internal enum Act { Fill, Sow, Pour, Clip, Stir, Weigh, Seal, Label }
        internal static GrowPlay Current { get; private set; }
        internal string Hint { get; private set; }
        internal float Meter { get; private set; }
        internal (float from,float to) Zone { get; private set; } = (1,1);
        internal string Word { get; private set; }
        internal string Name = "İsimsiz";
        /// <summary>Tartılan ve karıştırılan malın rengi; işten önce verilir.</summary>
        internal static int Tone = 0x889743;
        internal Act Doing => act;
        /// <summary>Şu an akan tane ya da su (0–1): sesi bundan ayarlanır.</summary>
        internal float Flow { get; private set; }

        Act act;
        Camera eye;
        Transform stage, tool, surface, left, right, armL, armR, bladeL, bladeR;
        Vector3 start, view, cursor, velocity, previous, press, gripL, gripR;
        Quaternion angle, look;
        Action<bool> closed;
        Action undo;
        PotData pot;
        GrowKit.PlantView plant;
        int seed, fame, id;
        float dt, time, blend, wait, wordTime, height, tilt, spring, rate, emission;
        bool ending, success, disposed, held, down, released, taking, lifted, tracking;
        /// <summary>Resim turunun eli: hedef (sahne yerelinde), sol ve sağ tuş. Oyunda boştur.</summary>
        internal static Func<GrowPlay,(Vector3 to,bool left,bool right)> Self;
        const int Skin=0xf2b583, Green=0x287b73, Sleeve=0x3a5f96, Cuff=0x7d9cc8;
        static Vector3 V(float x,float y,float z=0) => new(x,y,z);
        static Vector3 Flat(Vector3 p) => V(p.x,0,p.z);

        internal static GrowPlay Pot(Act act,Transform at,Camera eye,PotData pot,
            GrowKit.PlantView plant,int seedKind,int fame,Action<bool> closed)
        {
            var g=Begin(act,at,eye,closed);
            g.pot=pot; g.plant=plant; g.seed=seedKind; g.fame=fame;
            g.SetupPot();
            return g;
        }

        static GrowPlay Begin(Act act,Transform at,Camera eye,Action<bool> closed)
        {
            if(Current) Current.Dispose();
            var root=Root(at,"El işi");
            root.localRotation=Quaternion.Euler(0,180,0);
            var g=Current=root.gameObject.AddComponent<GrowPlay>();
            g.stage=root; g.act=act; g.eye=eye; g.closed=closed;
            g.start=eye.transform.position; g.angle=eye.transform.rotation;
            bool close=act==Act.Seal || act==Act.Label;
            float focus=act switch { Act.Clip=>.46f, Act.Fill or Act.Pour=>.39f,
                Act.Sow=>.26f, Act.Label=>.1f, Act.Seal=>.17f, _=>.12f };
            float pitch=act==Act.Label?19:act==Act.Clip?32:act==Act.Weigh?39:57;
            g.look=root.rotation*Quaternion.Euler(pitch,0,0);
            float radius=close?.25f:act==Act.Stir || act==Act.Sow?.37f:.63f;
            float distance=radius/Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad/2)/Mathf.Min(1,eye.aspect);
            g.view=root.TransformPoint(V(0,focus))-g.look*Vector3.forward*distance;
            g.left=g.Hand(-1,out g.armL);
            g.right=g.Hand(1,out g.armR);
            g.Pool();
            // Akşam da iş görülsün: tezgâhın üstünde sıcak bir çalışma ışığı.
            var lamp=Root(root,"Çalışma ışığı",V(-.40f,1.15f,-.55f)).gameObject.AddLight();
            (lamp.type,lamp.range,lamp.intensity,lamp.color,lamp.shadows)=(LightType.Point,2.8f,1.5f,new Color(1,.92f,.80f),LightShadows.None);
            return g;
        }

        Transform Hand(int side,out Transform arm)
        {
            arm=Disc(stage,Vector3.zero,.08f,.1f,Sleeve);
            var h=Root(stage,"El");
            bool point=side>0 && (act==Act.Sow || act==Act.Seal || act==Act.Label);
            if(!point && !(side<0 && act==Act.Sow))
            {
                var fist=Root(h,"Kavrama",V(0,0,-.077f));
                BrawlGear.Fist(fist,side,Skin,Sleeve,false);
            }
            else
            {
                Ball(h,V(0,0,-.075f),V(.085f,.041f,.09f),Skin);
                for(int i=0;i<4;i++)
                    Ball(h,V((i-1)*.019f,0,point && i==1?-.032f:-.052f),
                        V(.019f,.021f,point && i==1?.084f:.052f),Skin);
                Ball(h,V(-side*.038f,.01f,-.061f),V(.029f,.026f,.059f),Skin);
            }
            // Yenin ucu: manşet bileği sarar, içindeki yuvarlak kolla elin arasındaki kırığı örter.
            var cuff=Disc(h,V(0,0,-.128f),.112f,.030f,Cuff);
            cuff.localEulerAngles=V(90,0,0);
            Ball(h,V(0,0,-.146f),V(.090f,.090f,.090f),Sleeve);
            h.localPosition=V(side*.22f,.15f,-.25f);
            return h;
        }

        void Pose(Transform hand,Transform arm,Vector3 target,int side)
        {
            hand.localPosition=Vector3.SmoothDamp(hand.localPosition,target,
                ref (side<0?ref gripL:ref gripR),.035f,20,dt);
            Link(arm,stage.TransformPoint(V(side*.40f,-.22f,-1.06f)),
                hand.TransformPoint(V(0,0,-.146f)),.088f);
        }

        void Say(string s) { Word=s; wordTime=1.3f; }
        void Finish(bool ok,string why=null)
        {
            success=ok; ending=true;
            wait=ok?.48f:1.35f;
            Say(ok?Word??"Tamam!":why??"İşlem yapılamadı. Tezgâhı ve malzemeyi kontrol et.");
        }
        internal void Cancel()
        {
            if(disposed) return;
            success=false; ending=true; wait=0;
        }
        internal void Skip()
        {
            if(ending || disposed) return;
            string why=null;
            bool ok=act switch {
                Act.Fill=>Growing.SkipFill(pot,out why),
                Act.Sow=>Growing.SkipSow(pot,(Plant)seed,fame,out why),
                Act.Pour=>Growing.SkipPour(pot,out why),
                Act.Clip=>Growing.SkipClip(pot,out why),
                Act.Stir=>Packing.SkipStir(bowl,id),
                Act.Weigh=>Packing.SkipWeigh(bench,id),
                Act.Seal=>Packing.SkipSeal(bench,id),
                _=>Packing.SkipLabel(bench,id)
            };
            if(ok && act==Act.Clip)
                foreach(var part in plant.Parts) if(part) part.gameObject.SetActive(false);
            Finish(ok,why);
        }

        void OnDestroy() => Dispose();
        void Dispose()
        {
            if(disposed) return;
            disposed=true;
            if(Current==this) Current=null;
            if(eye) eye.transform.SetPositionAndRotation(start,angle);
            Highlight(-1);
            if(!success) undo?.Invoke();
            acquired?.Release(id);
            if(stage) { stage.gameObject.SetActive(false); Destroy(stage.gameObject); }
            closed?.Invoke(success);
        }

        void LateUpdate()
        {
            if(disposed) return;
            if(!eye) { Cancel(); Dispose(); return; }
            dt=Time.unscaledDeltaTime;
            if(dt<=0) return;
            time+=dt;
            Flow=0;
            if((wordTime-=dt)<=0) Word=null;
            wait-=dt;
            bool back=ending && wait<=0;
            blend=Mathf.MoveTowards(blend,back?0:1,dt/.35f);
            float t=Mathf.SmoothStep(0,1,blend);
            eye.transform.SetPositionAndRotation(Vector3.Lerp(start,view,t),Quaternion.Slerp(angle,look,t));
            if(back && blend==0) { Dispose(); return; }
            Animate();
            if(ending) return;
            dt=Mathf.Min(dt,.08f);
            var mouse=Mouse.current;
            bool press1, press2;
            Ray ray;
            if(Self!=null)
            {
                // Turda fareyi değil kendi elini izler.
                Vector3 to;
                (to,press1,press2)=Self(this);
                ray=new Ray(eye.transform.position,stage.TransformPoint(to)-eye.transform.position);
            }
            else
            {
                if(mouse==null) { tracking=false; return; }
                ray=eye.ScreenPointToRay(mouse.position.ReadValue());
                (press1,press2)=(mouse.leftButton.isPressed,mouse.rightButton.isPressed);
            }
            Vector3 normal=act==Act.Label?stage.forward:stage.up;
            var plane=new Plane(normal,stage.TransformPoint(act==Act.Label?V(0,0,height):V(0,height)));
            if(!plane.Raycast(ray,out float d)) return;
            var p=stage.InverseTransformPoint(ray.GetPoint(d));
            previous=cursor;
            cursor=Vector3.SmoothDamp(cursor,p,ref velocity,.038f,4,dt);
            press1&=blend>=1; press2&=blend>=1;
            (down,released,held)=(press1 && !held,!press1 && held,press1);
            (lifted,taking)=(!press2 && taking,press2);
            if(down || !tracking || blend<1) press=previous=cursor;
            tracking=true;
            gripTargetL=V(-.23f,height,-.13f);
            gripTargetR=cursor;
            switch(act)
            {
                case Act.Fill: Fill(); break;
                case Act.Sow: Sow(); break;
                case Act.Pour: Pour(); break;
                case Act.Clip: Clip(ray); break;
                default: Package(); break;
            }
            Pose(left,armL,gripTargetL,-1);
            Pose(right,armR,gripTargetR,1);
        }
        Vector3 gripTargetL,gripTargetR;
        Vector3 Local(Transform tr,Vector3 p) => stage.InverseTransformPoint(tr.TransformPoint(p));

        // Aynı kırk taneyi sırayla yeniden kullan.
        readonly Transform[] grains=new Transform[40];
        readonly Vector3[] origin=new Vector3[40], destination=new Vector3[40];
        readonly float[] age=new float[40];
        int next;
        void Pool()
        {
            int color=act==Act.Pour?0x54caff:act==Act.Fill?0x855034:0x9bad42;
            for(int i=0;i<40;i++)
            {
                grains[i]=Ball(stage,Vector3.zero,Vector3.one*.012f,color);
                grains[i].gameObject.SetActive(false);
            }
        }
        void Stream(Vector3 a,Vector3 b,float flow,float spread)
        {
            emission+=dt*65*flow;
            Flow=Mathf.Max(Flow,Mathf.Clamp01(flow));
            while(emission>=1)
            {
                emission--;
                int i=next++%40;
                var r=UnityEngine.Random.insideUnitCircle*spread;
                origin[i]=grains[i].localPosition=a;
                destination[i]=b+V(r.x,0,r.y);
                age[i]=0;
                grains[i].gameObject.SetActive(true);
            }
        }
        void Animate()
        {
            for(int i=0;i<40;i++)
            {
                if(!grains[i].gameObject.activeSelf) continue;
                float t=age[i]+=dt/.32f;
                if(t>=1) grains[i].gameObject.SetActive(false);
                else grains[i].localPosition=Vector3.Lerp(origin[i],destination[i],t)+V(0,.38f*t*(1-t));
            }
            Fly();
        }

        readonly Transform[] holes=new Transform[3], seeds=new Transform[3];
        int count, selected=-1;
        float cover, drop, water;
        Transform[] leaves;
        float[] flights;
        Vector3[] bases;
        Quaternion rest;
        Transform glow;
        Renderer[][] skins;
        MaterialPropertyBlock[][] colors;
        MaterialPropertyBlock lightBlock;
        readonly Vector3 basket=V(-.34f,.12f,-.05f);

        void SetupPot()
        {
            height=GrowKit.Soil;
            if(pot==null) { Finish(false,"Saksı bulunamadı."); return; }
            bool filled=pot.Filled, watered=pot.Watered;
            int kind=pot.PlantId, planted=pot.PlantedAt, skipped=pot.Skipped;
            float health=pot.Health, moisture=pot.Moisture, accuracy=pot.Accuracy;
            var picked=pot.Picked;
            var copy=(int[])picked.Clone();
            undo=()=>{
                pot.Filled=filled; pot.Watered=watered; pot.PlantId=kind;
                pot.PlantedAt=planted; pot.Skipped=skipped; pot.Health=health;
                pot.Moisture=moisture; pot.Accuracy=accuracy;
                pot.Picked=picked; copy.CopyTo(picked,0);
            };
            switch(act)
            {
                case Act.Fill:
                    Hint="Sol tuşu basılı tut, çuvalı aşağı çek.";
                    tool=GrowKit.Sack(stage,0xc49462,"Toprak");
                    surface=Disc(stage,V(0,height),.32f,.004f,0x72412a);
                    break;
                case Act.Sow:
                    Hint="Toprağın üç ayrı yerine tıkla.";
                    for(int i=0;i<3;i++)
                    {
                        holes[i]=Disc(stage,Vector3.zero,.037f,.003f,0x28140c);
                        holes[i].gameObject.SetActive(false);
                        seeds[i]=Ball(stage,Vector3.zero,V(.013f,.009f,.018f),0xffcb67);
                    }
                    break;
                case Act.Pour:
                    Hint="Suyu toprağa dök, iyi aralıkta bırak.";
                    tool=GrowKit.Can(stage);
                    Meter=moisture/100;
                    if((uint)kind<Growing.Plants.Length)
                    {
                        var a=Growing.Plants[kind];
                        Zone=(a.Low/100f,a.High/100f);
                    }
                    rate=Mathf.Max(2,((Zone.from+Zone.to)*50-moisture)/5);
                    break;
                case Act.Clip:
                    Hint="Parlayan parçayı sapının dibinden kes.";
                    if(plant==null || plant.Parts.Count!=picked.Length || picked.Length==0)
                    { Finish(false,"Toplanacak parçalar bulunamadı."); return; }
                    tool=GrowKit.Shears(stage,out bladeL,out bladeR);
                    Disc(stage,basket-V(0,.06f),.21f,.12f,0xbd753d);
                    Disc(stage,basket,.184f,.004f,0x69432a);
                    glow=Ball(stage,Vector3.zero,Vector3.one*.017f,0xffdd72,true);
                    glow.gameObject.SetActive(false);
                    leaves=new Transform[picked.Length];
                    skins=new Renderer[picked.Length][];
                    colors=new MaterialPropertyBlock[picked.Length][];
                    lightBlock=new MaterialPropertyBlock();
                    flights=new float[picked.Length];
                    bases=new Vector3[picked.Length];
                    var active=new bool[picked.Length];
                    for(int i=0;i<picked.Length;i++)
                    {
                        var part=plant.Parts[i];
                        active[i]=part.gameObject.activeSelf;
                        skins[i]=part.GetComponentsInChildren<Renderer>(true);
                        colors[i]=new MaterialPropertyBlock[skins[i].Length];
                        for(int j=0;j<skins[i].Length;j++) colors[i][j]=new MaterialPropertyBlock();
                        leaves[i]=Instantiate(part,stage,true);
                        leaves[i].gameObject.SetActive(false);
                        if(picked[i]!=0) count++;
                    }
                    undo+=()=>{
                        for(int i=0;i<active.Length;i++)
                            if(plant.Parts[i]) plant.Parts[i].gameObject.SetActive(active[i]);
                    };
                    Meter=(float)count/picked.Length;
                    if(count==picked.Length) Finish(false,"Tüm parçalar toplandı.");
                    break;
            }
        }

        void Fill()
        {
            tilt=Mathf.SmoothDamp(tilt,held?GrowMath.Tilt(press.z-cursor.z):0,ref spring,.14f,10,dt);
            tool.localRotation=Quaternion.Euler(0,0,-25-103*tilt);
            var lip=V(-.04f,.62f,-.02f);
            tool.localPosition=lip-tool.localRotation*V(0,.36f);
            gripTargetL=Local(tool,V(-.127f,.14f,-.079f));
            gripTargetR=Local(tool,V(.127f,.14f,-.079f));
            float flow=Mathf.InverseLerp(.48f,1,tilt);
            Meter=Mathf.Clamp01(Meter+dt*flow/5);
            surface.localPosition=V(0,height+.016f*Meter);
            Stream(lip,surface.localPosition,flow,.135f);
            if(spring>3) Stream(lip,V(0,.01f),.6f,.42f);
            if(Meter>=1) Finish(Growing.Fill(pot,out string why),why);
        }

        void Sow()
        {
            gripTargetL=V(-.18f,.36f,.035f);
            gripTargetR=Flat(cursor)+V(0,height+(held?.009f:.05f));
            if(count<3 && down && Flat(cursor).magnitude<.14f)
            {
                for(int i=0;i<count;i++)
                    if(Flat(cursor-holes[i].localPosition).magnitude<.042f) return;
                holes[count].localPosition=Flat(cursor)+V(0,height+.003f);
                holes[count++].gameObject.SetActive(true);
                if(count==3) Hint="Tohumlar düşünce toprağı sağa sola sıvazla.";
            }
            if(count==3) drop+=dt;
            for(int i=0;i<3;i++)
            {
                float t=Mathf.Clamp01((drop-i*.32f)/.55f);
                seeds[i].localPosition=Vector3.Lerp(gripTargetL+V((i-1)*.018f,.024f,-.065f),
                    holes[i].localPosition+V(0,.006f),t)+V(0,.18f*t*(1-t));
            }
            if(drop>1.2f && held && Flat(cursor).magnitude<.17f)
            {
                cover=Mathf.Clamp01(cover+Mathf.Min(Mathf.Abs(cursor.x-previous.x),dt*.45f)/1.35f);
                for(int i=0;i<3;i++)
                {
                    holes[i].localScale=V(.037f,.0015f,.037f)*(1-cover);
                    seeds[i].localScale=V(.013f,.009f,.018f)*(1-cover);
                }
            }
            Meter=count*.15f+.15f*Mathf.Clamp01(drop/1.2f)+cover*.4f;
            if(cover>=1) Finish(Growing.Sow(pot,(Plant)seed,fame,out string why),why);
        }

        void Pour()
        {
            tilt=Mathf.SmoothDamp(tilt,held?1:0,ref spring,.18f,8,dt);
            tool.localRotation=Quaternion.Euler(0,-90,0)*Quaternion.Euler(tilt*54,0,0);
            var target=Vector3.ClampMagnitude(Flat(cursor),.32f);
            var lip=target+V(0,.55f);
            tool.localPosition=lip-tool.localRotation*V(0,.22f,.327f);
            gripTargetR=Local(tool,V(0,.13f,-.203f));
            gripTargetL=Local(tool,V(0,0,.08f));
            if(held && tilt>.25f)
            {
                bool inside=target.magnitude<.16f;
                Stream(lip,target+V(0,inside?height:0),tilt,.025f);
                if(!inside) return;
                float amount=rate*tilt*dt;
                if(!Growing.Pour(pot,amount,out string why)) { Finish(false,why); return; }
                water+=amount;
                Meter=pot.Moisture/100;
                if(Meter>=1)
                {
                    Say("Taştı!");
                    Stream(V(.16f,height),V(.22f,0),8,.045f);
                    Finish(true);
                }
                else if(Meter>Zone.to) Say("Biraz fazla!");
                else if(Meter>=Zone.from) Say("Tam kıvamında!");
            }
            if(!held && water>0 && Meter>=Zone.from) Finish(true);
        }

        void Highlight(int index)
        {
            if(selected==index) return;
            if(selected>=0 && plant.Parts[selected])
            {
                plant.Parts[selected].localRotation=rest;
                for(int j=0;j<skins[selected].Length;j++)
                    if(skins[selected][j]) skins[selected][j].SetPropertyBlock(colors[selected][j]);
            }
            selected=index;
            if(glow) glow.gameObject.SetActive(index>=0);
            if(index<0) return;
            rest=plant.Parts[index].localRotation;
            for(int j=0;j<skins[index].Length;j++)
            {
                var skin=skins[index][j];
                skin.GetPropertyBlock(colors[index][j]);
                skin.GetPropertyBlock(lightBlock);
                var color=skin.sharedMaterial.GetColor("_BaseColor");
                lightBlock.SetColor("_BaseColor",Color.Lerp(color,Color.yellow,.34f));
                skin.SetPropertyBlock(lightBlock);
            }
        }

        void Clip(Ray ray)
        {
            int best=-1;
            float distance=.065f, nearest=float.PositiveInfinity;
            for(int i=0;i<leaves.Length;i++)
            {
                if(pot.Picked[i]!=0) continue;
                float d=Vector3.Cross(plant.Parts[i].position-ray.origin,ray.direction).magnitude;
                if(d>=.065f) continue;
                // Ortak saplarda yaprağın merkezine daha yakın olanı seç.
                float middle=Vector3.Cross(skins[i][0].bounds.center-ray.origin,ray.direction).magnitude;
                if(d<distance || (d==distance && middle<nearest))
                { best=i; distance=d; nearest=middle; }
            }
            Highlight(best);
            var aim=cursor;
            if(best>=0)
            {
                var part=plant.Parts[best];
                part.localRotation=rest*Quaternion.Euler(0,5*Mathf.Sin(time*11),0);
                glow.position=part.position;
                aim=stage.InverseTransformPoint(ray.GetPoint(Vector3.Dot(part.position-ray.origin,ray.direction)));
            }
            tool.localPosition=Vector3.SmoothDamp(tool.localPosition,aim-V(0,.014f,.087f),ref shearSpeed,.035f,8,dt);
            gripTargetR=Local(tool,V(0,.017f,-.106f));
            tilt=Mathf.SmoothDamp(tilt,held?0:19,ref spring,.04f,900,dt);
            bladeL.localRotation=Quaternion.Euler(0,-tilt,0);
            bladeR.localRotation=Quaternion.Euler(0,tilt,0);
            if(!down || best<0) return;
            float score=GrowMath.Accuracy(distance);
            if(!Growing.Clip(pot,best,score,out string why)) { Finish(false,why); return; }
            Highlight(-1);
            plant.Parts[best].gameObject.SetActive(false);
            leaves[best].gameObject.SetActive(true);
            bases[best]=leaves[best].localPosition;
            flights[best]=.001f;
            Say(score>.8f?"Tam dibinden!":"Kesildi!");
            Meter=(float)++count/leaves.Length;
            if(count==leaves.Length) Finish(true);
        }
        Vector3 shearSpeed;
        void Fly()
        {
            if(leaves==null) return;
            for(int i=0;i<leaves.Length;i++)
            {
                if(flights[i]<=0 || flights[i]>=1) continue;
                float t=Mathf.Min(1,flights[i]+=dt/.43f);
                leaves[i].localPosition=Vector3.Lerp(bases[i],basket,t)+V(0,.68f*t*(1-t));
            }
        }
    }
}


