using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Positions are in broadcast pixels, measured from the top left.
    internal sealed class HouseBroadcast
    {
        const int White=0xfff7e8, Red=0xd12034, Navy=0x081730, Gold=0xffce54;
        readonly Font font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        readonly RectTransform[] pages=new RectTransform[4];
        readonly RectTransform[] eyes=new RectTransform[2], clouds=new RectTransform[3];
        readonly RectTransform[] drops=new RectTransform[9];
        readonly RectTransform picture;
        readonly Text clock,live,ticker;
        readonly Texture2D disk,grain,sky;
        readonly Sprite circle;
        RectTransform mouth,ball,wipe;
        Text headline;
        RectTransform snow;
        /// <summary>Yeni televizyonda görüntü karlanmaz.</summary>
        internal bool Clear { set { snow.gameObject.SetActive(!value); } }
        /// <summary>Başka kanaldayken haberler gizlenir; karlanma her kanalın üstünde kalır.</summary>
        internal bool Shown { set { picture.gameObject.SetActive(value); snow.SetAsLastSibling(); } }
        int last=-1;
        float change;
        static readonly string[] Headlines={
            "MAHALLEDE SU KESİNTİSİ 3. GÜNÜNE GİRDİ",
            "KİRALAR YİNE ARTTI",
            "KAHVEHANEDE OKEY TURNUVASI HEYECANI",
            "BELEDİYE ÇUKURU BU SEFER KAPATACAĞINI AÇIKLADI"
        };

        static Color Ink(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        static RectTransform Rect(Transform parent,float x,float y,float w,float h)
        {
            var t=(RectTransform)new GameObject("Yayın",typeof(RectTransform)).transform;
            t.SetParent(parent,false);
            t.anchorMin=t.anchorMax=new Vector2(0,1);
            t.pivot=new Vector2(.5f,.5f);
            t.sizeDelta=new Vector2(w,h);
            t.anchoredPosition=new Vector2(x,-y);
            return t;
        }

        RectTransform Shape(Transform parent,float x,float y,float w,float h,int rgb,bool round=false,float tilt=0)
        {
            var t=Rect(parent,x,y,w,h);
            var image=t.gameObject.AddComponent<Image>();
            image.color=Ink(rgb);
            image.raycastTarget=false;
            if (round) image.sprite=circle;
            if (tilt!=0) t.localEulerAngles=new Vector3(0,0,tilt);
            return t;
        }

        Text Label(Transform parent,string value,float x,float y,float w,float h,int size,int rgb=White)
        {
            var t=Rect(parent,x,y,w,h).gameObject.AddComponent<Text>();
            t.raycastTarget=false;
            t.font=font;
            t.fontSize=size;
            t.fontStyle=FontStyle.Bold;
            t.alignment=TextAnchor.MiddleCenter;
            t.color=Ink(rgb);
            t.text=value;
            return t;
        }

        static RectTransform Layer(Transform parent,Texture texture)
        {
            var layer=Rect(parent,256,192,512,384).gameObject.AddComponent<RawImage>();
            layer.texture=texture;
            layer.raycastTarget=false;
            return (RectTransform)layer.transform;
        }

        internal HouseBroadcast(Transform canvas)
        {
            disk=new Texture2D(64,64,TextureFormat.RGBA32,false);
            for (int y=0;y<64;y++)
            for (int x=0;x<64;x++)
            {
                float r=new Vector2(x-31.5f,y-31.5f).magnitude;
                disk.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(31.5f-r)));
            }
            disk.Apply();
            circle=Sprite.Create(disk,new Rect(0,0,64,64),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            sky=new Texture2D(1,128,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for (int y=0;y<128;y++) sky.SetPixel(0,y,Color.Lerp(Ink(0x207ab1),Ink(Navy),y/127f));
            sky.Apply();
            grain=new Texture2D(512,384,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            for (int y=0;y<384;y++)
            for (int x=0;x<512;x++)
            {
                float u=(x-256)/256f, v=(y-192)/192f;
                float a=.14f*Mathf.Pow((u*u+v*v)*.7f,3)+(y%3==0 ? .13f : 0);
                grain.SetPixel(x,y,new Color(0,0,0,a));
            }
            grain.Apply(false,true);
            picture=Rect(canvas,256,192,512,384);
            Layer(picture,sky);
            for (int i=0;i<4;i++) pages[i]=Rect(picture,256,192,512,384);
            Studio(pages[0]);
            Weather(pages[1]);
            Prices(pages[2]);
            Sport(pages[3]);
            wipe=Shape(picture,256,192,512,384,0x386cb4);
            Shape(picture,98,29,174,34,Red);
            Label(picture,"KANAL 55 HABER",98,29,174,33,19);
            Shape(picture,454,29,94,34,Navy);
            clock=Label(picture,"",454,29,94,34,22);
            live=Label(picture,"● CANLI",357,29,99,32,20,0xff4553);
            Shape(picture,256,361,522,46,0xb7192e);
            ticker=Label(picture,string.Join("     •     ",Headlines),256,360,2200,38,18);
            ticker.rectTransform.sizeDelta=new Vector2(ticker.preferredWidth+10,38);
            Shape(picture,69,361,145,46,Red);
            Label(picture,"SON DAKİKA",70,360,137,37,18);
            snow=Layer(canvas,grain);
        }

        void Studio(Transform p)
        {
            var rng=new System.Random(55);
            for (int i=0;i<17;i++)
            {
                int h=rng.Next(43,163);
                Shape(p,15+i*31,251-h/2,32,h,0x102a49);
                for (int k=0;k<6;k++)
                    Shape(p,8+i*31+13*(k%2),245-rng.Next(5,h-4),6,4,k%2==0 ? 0xc7ab69 : 0x4686a4);
            }
            const int Skin=0xd69972;
            Shape(p,256,229,223,136,0x10182b,true);
            Shape(p,256,203,60,74,White);
            Shape(p,256,162,42,38,Skin);
            Shape(p,256,213,16,59,Red,false,-3);
            Shape(p,256,185,17,17,Red,false,45);
            Shape(p,256,115,104,119,0x211e23,true);
            Shape(p,256,124,96,110,Skin,true);
            Shape(p,250,76,92,35,0x211e23,true,9);
            for (int i=0;i<2;i++)
            {
                int x=236+i*40;
                Shape(p,x,107,24,5,0x39201a,false,i==0 ? 5 : -5);
                eyes[i]=Shape(p,x,118,10,10,Navy,true);
            }
            Shape(p,256,130,10,12,0xb47454,true);
            mouth=Shape(p,256,148,29,9,0x612530,true);
            Shape(p,256,256,520,39,0x263b58);
            Shape(p,256,237,520,6,0x8cb9cc);
            Shape(p,255,244,114,9,White,false,-2);
            Shape(p,144,261,262,28,Red);
            Label(p,"SPİKER: AHMET DURSUN",144,261,260,27,17);
            Shape(p,256,304,488,58,White);
            headline=Label(p,"",256,304,474,56,20,Navy);
        }

        void Weather(Transform p)
        {
            Label(p,"HAVA DURUMU",256,76,464,44,30);
            Shape(p,247,206,433,159,0x259582,true,-6);
            Shape(p,171,211,196,195,0x259582,true,28);
            Shape(p,379,200,170,128,0x259582,true,24);
            string[] cities={"Kıyıkent 18°","Çınarlı 12°","Taşova 21°"};
            for (int i=0;i<3;i++)
            {
                int x=106+i*149, y=191+i%2*48;
                Shape(p,x,y,13,13,Gold,true);
                Label(p,cities[i],x,y+24,156,33,19);
                var c=clouds[i]=Rect(p,x,y-45,80,50);
                Shape(c,40,27,78,29,White,true);
                Shape(c,32,19,37,34,White,true);
                Shape(c,54,21,27,27,White,true);
                for (int j=0;j<3;j++)
                    drops[3*i+j]=Shape(c,20+j*18,46,4,12,0x85deff,false,-23);
            }
        }

        void Prices(Transform p)
        {
            Label(p,"PİYASALAR",256,76,460,47,32);
            string[] names={"Çay","Simit","Ekmek","Kira"};
            string[] prices={"55 TL","2 çay","3 simit","42.000 simit"};
            for (int i=0;i<4;i++)
            {
                int y=132+53*i;
                Shape(p,256,y,446,49,i%2==0 ? 0x142740 : 0x20395b);
                Label(p,names[i],102,y,128,42,22);
                Label(p,prices[i],289,y,237,42,i==3 ? 17 : 22,Gold);
                int color=i==2 ? 0x52e6a1 : 0xff5361;
                int sign=i==2 ? -1 : 1;
                Shape(p,438,y,5,26,color);
                Shape(p,432,y-6*sign,18,5,color,false,45*sign);
                Shape(p,444,y-6*sign,18,5,color,false,-45*sign);
            }
        }

        void Sport(Transform p)
        {
            Label(p,"SPOR",256,74,344,45,32);
            Shape(p,256,209,468,212,0x167051);
            Shape(p,256,209,3,212,0x96c8ab);
            Shape(p,256,210,95,95,0x96c8ab,true);
            Shape(p,256,210,89,89,0x167051,true);
            Shape(p,256,145,467,58,Navy);
            Label(p,"Mahalle Gücü 2 - 1 Sanayi Spor",256,145,459,46,25);
            ball=Rect(p,256,242,46,46);
            Shape(ball,23,23,46,46,White,true);
            Shape(ball,23,23,16,16,Navy,true);
            for (int i=0;i<5;i++)
                Shape(ball,23+18*Mathf.Sin(i*1.257f),23+18*Mathf.Cos(i*1.257f),9,9,Navy,true);
        }

        internal void Draw(int section,float t)
        {
            if (last!=section)
            {
                for (int i=0;i<pages.Length;i++) pages[i].gameObject.SetActive(i==section);
                change=last<0 ? t-1 : t;
                last=section;
            }
            wipe.localScale=new Vector3(Mathf.Clamp01(1-(t-change)*6),1,1);
            clock.text=System.DateTime.Now.ToString("HH:mm");
            live.enabled=t%1.2f<.91f;
            float width=ticker.rectTransform.sizeDelta.x;
            ticker.rectTransform.anchoredPosition=new Vector2(510+width/2-(t*136)%(width+370),-360);
            picture.anchoredPosition=new Vector2(t%6.7f<.07f ? 258 : 256,-192);
            if (section==0)
            {
                headline.text=Headlines[Mathf.Min(3,(int)(t/4))];
                mouth.localScale=new Vector3(1,.19f+.96f*Mathf.Abs(Mathf.Sin(t*17.28f)),1);
                foreach (var eye in eyes) eye.localScale=new Vector3(1,t%3.55f<.12f ? .13f : 1,1);
            }
            else if (section==1)
            {
                for (int i=0;i<3;i++)
                    clouds[i].anchoredPosition=new Vector2(106+i*149+15*Mathf.Sin(t+i),-146-i%2*48);
                for (int i=0;i<drops.Length;i++)
                    drops[i].anchoredPosition=new Vector2(20+i%3*18,-45-(t*42+i*7)%17);
            }
            else if (section==3)
            {
                ball.anchoredPosition=new Vector2(256+153*Mathf.Sin(t*1.3f),-291+85*Mathf.Abs(Mathf.Sin(t*4)));
                ball.localEulerAngles=new Vector3(0,0,t*193);
            }
        }

        internal void Dispose()
        {
            Object.Destroy(circle);
            Object.Destroy(disk);
            Object.Destroy(sky);
            Object.Destroy(grain);
        }
    }
}
