using UnityEngine;
using UnityEngine.UI;
using Cue = Okey.Game.HouseSounds.Cue;

namespace Okey.Game
{
    internal sealed class HouseTv : MonoBehaviour
    {
        public bool On { get; private set; }
        Camera viewer, studio;
        RenderTexture output;
        Material display;
        Transform screen;
        Vector3 size;
        Light spill;
        AudioSource effects, speech;
        HouseBroadcast programme;
        float power, elapsed, nextFrame;
        int segment=-1;
        bool paused;

        internal void Setup(HouseLayout layout,Camera main)
        {
            viewer=main;
            output=new RenderTexture(512,384,16,RenderTextureFormat.ARGB32)
            {
                name="Kanal 55", filterMode=FilterMode.Bilinear, wrapMode=TextureWrapMode.Clamp
            };
            output.Create();
            var rig=Shapes.Root(transform,"Yayın kamerası");
            rig.SetPositionAndRotation(new Vector3(0,-200,0),Quaternion.identity);
            studio=rig.gameObject.AddComponent<Camera>();
            studio.enabled=false;
            studio.orthographic=true;
            studio.orthographicSize=192;
            studio.nearClipPlane=.1f;
            studio.farClipPlane=5;
            studio.clearFlags=CameraClearFlags.SolidColor;
            studio.backgroundColor=Color.black;
            studio.targetTexture=output;
            studio.allowHDR=false;
            studio.allowMSAA=false;
            var canvas=new GameObject("Kanal 55 Haber",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(rig,false);
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=studio;
            canvas.planeDistance=1;
            programme=new HouseBroadcast(canvas.transform);
            size=new Vector3(layout.TvScreenSize.x,layout.TvScreenSize.y,1);
            screen=Shapes.Part(transform,PrimitiveType.Quad,new Vector3(0,0,.002f),size,0xffffff,true);
            // Unity's built-in quad faces -Z.
            screen.localRotation=Quaternion.Euler(0,180,0);
            display=new Material(Bootstrap.Current.unlit);
            display.SetColor("_BaseColor",Color.white);
            screen.GetComponent<Renderer>().sharedMaterial=display;
            spill=HouseRoom.Lamp(transform,new Vector3(0,0,.29f),0,Color.cyan,4);
            effects=HouseSounds.Source(transform);
            speech=HouseSounds.Source(transform);
            Toggle();
        }

        /// <summary>Görüntüyü başka bir televizyonun camına taşır; at boşsa eski televizyona döner. Yenisi karlanmaz.</summary>
        internal void Fit(Vector3? at,Vector2 glass)
        {
            place ??= transform.localPosition;
            if (at is { } spot) transform.position=HouseMode.Root.TransformPoint(spot);
            else transform.localPosition=place.Value;
            size=new Vector3(glass.x,glass.y,1);
            screen.localScale=size;
            programme.Clear=at!=null;
        }
        Vector3? place;

        internal void Toggle()
        {
            On=!On;
            screen.gameObject.SetActive(true);
            if (On && power==0) screen.localScale=new Vector3(size.x*.012f,size.y*.009f,1);
            display.SetTexture("_BaseMap",Texture2D.whiteTexture);
            spill.enabled=On;
            HouseSounds.Play(effects,Cue.Static,.21f);
            speech.Stop();
            segment=-1;
            if (On) elapsed=0;
        }

        void LateUpdate()
        {
            if (paused!=HouseHud.Paused)
            {
                paused=HouseHud.Paused;
                if (paused) { effects.Pause(); speech.Pause(); }
                else { effects.UnPause(); speech.UnPause(); }
            }
            if (paused) return;
            if (!On && power<=0)
            {
                screen.gameObject.SetActive(false);
                return;
            }
            power=Mathf.MoveTowards(power,On ? 1 : 0,Time.deltaTime/.3f);
            if (power<1)
            {
                float w=Mathf.SmoothStep(.012f,1,power*3);
                float h=Mathf.SmoothStep(.009f,1,(power-.32f)/.68f);
                screen.localScale=new Vector3(size.x*w,size.y*h,1);
                if (power==0) screen.gameObject.SetActive(false);
                return;
            }
            elapsed=(elapsed+Time.deltaTime)%40;
            bool near=(viewer.transform.position-transform.position).sqrMagnitude<=81;
            if (!near)
            {
                if (speech.isPlaying) speech.Stop();
                segment=-1;
                return;
            }
            if (Time.time<nextFrame) return;
            nextFrame=Time.time+1f/30;
            int section=elapsed<16 ? 0 : elapsed<24 ? 1 : elapsed<32 ? 2 : 3;
            if (section!=segment)
            {
                if (segment>=0) HouseSounds.Play(effects,Cue.Static,.19f);
                segment=section;
                HouseSounds.Play(effects,Cue.Jingle,.24f);
                if (section==0) HouseSounds.Loop(speech,Cue.Murmur,.32f);
                else speech.Stop();
            }
            programme.Draw(section,elapsed);
            Canvas.ForceUpdateCanvases();
            studio.Render();
            screen.localScale=size;
            display.SetTexture("_BaseMap",output);
            spill.color=section switch
            {
                0 => new Color(.46f,.68f,1), 1 => new Color(.38f,.94f,1),
                2 => new Color(1,.73f,.48f), _ => new Color(.48f,1,.66f)
            };
            spill.intensity=.8f+.055f*Mathf.Sin(31*elapsed)+.04f*Mathf.Sin(13*elapsed);
        }

        internal void Dispose()
        {
            enabled=false;
            speech.Stop();
            effects.Stop();
            studio.targetTexture=null;
            studio.gameObject.SetActive(false);
            programme.Dispose();
            output.Release();
            Destroy(output);
            Destroy(display);
            // Camera, canvas, screen and audio sources belong to the house hierarchy.
        }
    }
}
