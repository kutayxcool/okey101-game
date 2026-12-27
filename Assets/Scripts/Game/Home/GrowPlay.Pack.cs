using System;
using UnityEngine;
using Okey.Core.Career;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    internal sealed partial class GrowPlay
    {
        WorkSpot acquired;
        MixBowl bowl;
        PackBench bench;
        Transform lid, strip, sticker;
        TextMesh screen, print;
        string[] grams;
        float sample, turns, roundness, alignment;
        bool grabbed;
        readonly Vector3 slot=V(-.157f,.081f);
        bool Jar => bench.Package==Pack.Jar;
        bool Carton => bench.Package==Pack.Box;

        internal static GrowPlay Table(Act act,Transform at,Camera eye,MixBowl bowl,PackBench bench,int id,Action<bool> closed)
        {
            var g=Begin(act,at,eye,closed);
            g.bowl=bowl; g.bench=bench; g.id=id;
            g.SetupTable();
            return g;
        }

        void SetupTable()
        {
            WorkSpot station=act==Act.Stir?(WorkSpot)bowl:bench;
            bool free=station!=null && station.Owner==0;
            if(station==null || !station.Hold(id))
            { Finish(false,"Tezgâh kullanılamıyor."); return; }
            if(free) acquired=station;
            if(act==Act.Stir)
            {
                Hint="Sol tuşla kâsede düzenli daireler çiz.";
                height=.09f;
                GrowKit.Bowl(stage,out tool,out surface);
                float progress=bowl.Progress, spilled=bowl.Spilled, speed=bowl.LastSpeed;
                Meter=progress;
                undo=()=>{ bowl.Progress=progress; bowl.Spilled=spilled; bowl.LastSpeed=speed; };
                for(int i=0;i<8;i++)
                    Ball(surface,Quaternion.Euler(0,i*45,0)*V(.082f,.075f),V(.022f,.009f,.015f),0xcbd464);
                foreach(var skin in surface.GetComponentsInChildren<Renderer>()) if(skin.name=="Karışım yüzeyi") skin.sharedMaterial=Paint(Tone);
                return;
            }
            float weight=bench.Grams, pull=bench.Pull;
            bool seal=bench.Closed, label=bench.Labeled, skipped=bench.Skipped;
            undo=()=>{
                bench.Grams=weight; bench.Pull=pull; bench.Closed=seal; bench.Labeled=label; bench.Skipped=skipped;
            };
            if(act==Act.Weigh)
            {
                height=.14f;
                Hint="Kefeye sol tuşla dök, sağ tuşla azalt. Hedefte bırak.";
                GrowKit.Scale(stage,out var pan,out screen);
                surface=Ball(pan,V(0,.016f),Vector3.one,Tone);
                tool=GrowKit.Scoop(stage);
                grams=new string[2*bench.Target+1];
                for(int i=0;i<grams.Length;i++) grams[i]=i+" g";
                Zone=(.485f,.515f);
                Display();
                return;
            }
            var body=GrowKit.Pack(stage,(int)bench.Package,Tone,weight/bench.Target,out lid);
            print=body.GetComponentInChildren<TextMesh>();
            print.text="";
            (print.color,print.fontStyle)=(new Color(.20f,.11f,.07f),FontStyle.Bold);
            if(act==Act.Seal)
            {
                Meter=pull;
                height=lid.localPosition.y+.025f;
                strip=Box(lid,V(0,.026f),V(.14f,.004f,.022f),Green);
                if(Jar) Box(lid,V(.036f,.022f),V(.028f,.004f,.009f),Green);
                ShowSeal();
            }
            else
            {
                Hint="Etiketi soldan çek, çerçevede düz tutup bırak.";
                height=Jar?-.075f:Carton?-.059f:-.051f;
                Box(stage,slot+V(-.025f,0,.044f),V(.102f,.146f,.08f),Green);
                Box(stage,slot+V(0,0,.002f),V(.094f,.064f,.004f),0x323d46);
                sticker=Root(stage,"Etiket",slot+V(0,0,height));
                Box(sticker,Vector3.zero,V(.1f,.064f,.003f),0xffefae);
                print.transform.SetParent(sticker,false);
                print.transform.localPosition=V(0,0,-.003f);
            }
        }

        void Package()
        {
            switch(act)
            {
                case Act.Stir: Stir(); break;
                case Act.Weigh: Weigh(); break;
                case Act.Seal: Seal(); break;
                case Act.Label: Label(); break;
            }
        }

        void Stir()
        {
            var a=Flat(previous);
            var b=Flat(cursor);
            tool.localPosition=Vector3.ClampMagnitude(b,.099f)+V(0,height);
            gripTargetR=Local(tool,V(.122f,.161f));
            gripTargetL=V(-.162f,.11f);
            if(!held || b.magnitude>.15f || b.magnitude<.025f)
            { sample=turns=roundness=0; return; }
            float turn=GrowMath.Turn(a.x,a.z,b.x,b.z);
            float arc=Mathf.Abs(turn)*2*Mathf.PI*b.magnitude;
            turns+=turn;
            roundness+=dt*GrowMath.Circle(b.magnitude,.095f,Mathf.Abs(b.magnitude-a.magnitude),arc);
            surface.Rotate(0,turn*360,0);
            sample+=dt;
            if(sample<.24f) return;
            float speed=GrowMath.Speed(turns,sample);
            bool ok=Packing.Stir(bowl,id,speed,Mathf.Clamp01(roundness/sample),sample);
            sample=turns=roundness=0;
            if(!ok) { Finish(false); return; }
            Meter=bowl.Progress;
            if(speed>2)
            {
                Say("Çok hızlı, sıçradı!");
                Stream(tool.localPosition,Vector3.zero,12,.28f);
            }
            if(Meter>=1) Finish(true);
        }

        void Display()
        {
            Meter=Mathf.Clamp01(bench.Grams/(2*bench.Target));
            screen.text=grams[Mathf.RoundToInt(Meter*(grams.Length-1))];
            surface.localScale=V(.21f,.103f,.21f)*Mathf.Sqrt(Meter);
        }

        void Weigh()
        {
            var target=Vector3.ClampMagnitude(Flat(cursor),.29f);
            tilt=Mathf.SmoothDamp(tilt,held?1:0,ref spring,.13f,12,dt);
            tool.localRotation=Quaternion.Euler(0,-65,0)*Quaternion.Euler(56*tilt,0,0);
            var tip=target+V(0,.27f);
            tool.localPosition=tip-tool.localRotation*V(0,.019f,.222f);
            gripTargetR=Local(tool,V(0,.022f,-.085f));
            if(blend<1) return;
            if((held || taking) && target.magnitude<.145f)
            {
                float delta=bench.Target*dt*(taking?-.12f:.18f*tilt);
                delta=Mathf.Clamp(delta,-bench.Grams,2*bench.Target-bench.Grams);
                if(delta!=0 && !Packing.Weigh(bench,id,delta)) { Finish(false); return; }
                if(delta>0) Stream(tip,target+V(0,.14f),tilt,.036f);
                Display();
            }
            if(!released && !lifted) return;
            if(bench.Perfect) { Say("Tam kıvamında!"); Finish(true); }
            else Say(bench.Grams<bench.Target?"Biraz daha ekle.":"Sağ tuşla biraz azalt.");
        }

        void ShowSeal()
        {
            float progress=Carton?Mathf.InverseLerp(.35f,1,Meter):Meter;
            float lift=Carton?.09f*(1-Mathf.Clamp01(Meter/.35f)):0;
            lid.localPosition=V(0,height-.025f+lift);
            lid.localRotation=Quaternion.Euler(0,Jar?Meter*1080:0,0);
            strip.gameObject.SetActive(!Jar);
            strip.localScale=V(.14f*progress,.004f,.021f);
            strip.localPosition=V(.07f*(progress-1),Carton?.027f:.021f);
            Hint=Jar?"Kapağı saat yönünde üç tur çevir.":
                lift>0?"Kapağı basılı tutarak indir.":
                Carton?"Bandın ucundan sağa çek, basılı tut.":"Kilidi soldan sağa çek, basılı tut.";
        }

        void Seal()
        {
            var a=Flat(previous);
            var b=Flat(cursor);
            gripTargetL=V(-.095f,.09f);
            gripTargetR=b+V(0,lid.localPosition.y+.036f);
            if(!held) { grabbed=false; return; }
            float delta=0;
            if(Jar)
            {
                if(b.magnitude>.022f && b.magnitude<.078f && a.magnitude>.022f)
                    delta=GrowMath.Pull(-GrowMath.Turn(a.x,a.z,b.x,b.z),3);
            }
            else if(Carton && Meter<.35f)
            {
                if(b.magnitude<.074f) delta=Mathf.Min(.35f-Meter,dt*.2f);
            }
            else
            {
                float start=Carton?.35f:0;
                float edge=-.07f+.14f*(Meter-start)/(1-start);
                if(down) grabbed=Mathf.Abs(b.x-edge)<.027f && Mathf.Abs(b.z)<.04f;
                if(Mathf.Abs(b.z)>.055f) grabbed=false;
                if(grabbed)
                {
                    delta=Mathf.Min(dt*.21f,GrowMath.Pull(b.x-edge,.14f)*(1-start));
                    gripTargetR.x=edge;
                }
            }
            if(delta<=0) return;
            if(!Packing.Seal(bench,id,delta)) { Finish(false); return; }
            Meter=bench.Pull;
            ShowSeal();
            if(bench.Closed) Finish(true);
        }

        void Label()
        {
            var target=V(0,.081f,height);
            var home=slot+V(0,0,height);
            if(down && Vector3.Distance(cursor,home)<.055f)
            {
                grabbed=true;
                print.text=Name;
                print.characterSize=.004f*Mathf.Min(1,6f/Mathf.Max(1,print.text.Length));
            }
            if(grabbed)
            {
                sticker.localPosition=Vector3.MoveTowards(sticker.localPosition,cursor,dt*.065f);
                float error=Vector3.Distance(sticker.localPosition,target);
                float roll=Mathf.Clamp((cursor.y-target.y)*550,-32,32);
                sticker.localRotation=Quaternion.Euler(0,0,roll);
                alignment=error<.009f && Mathf.Abs(roll)<3?alignment+dt:0;
                Meter=.65f*(1-Mathf.Clamp01(error/.157f))+.35f*Mathf.Clamp01(alignment/1.65f);
                if(released)
                {
                    if(alignment>=1.65f)
                    {
                        sticker.localPosition=target;
                        sticker.localRotation=Quaternion.identity;
                        Finish(Packing.Label(bench,id));
                    }
                    else
                    {
                        grabbed=false; alignment=Meter=0;
                        sticker.localPosition=home;
                        sticker.localRotation=Quaternion.identity;
                        Say("Düz tut, gösterge dolunca bırak.");
                    }
                }
            }
            gripTargetL=V(-.205f,.069f,height);
            gripTargetR=(grabbed?sticker.localPosition:cursor)+V(.04f,-.022f,-.012f);
        }
    }
}

