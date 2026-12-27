using System;

namespace Okey.Core.Career
{
    // Saksıda yetişen bitkiler ve bakımı. Kayıt sırası sabittir, yeni türler sona eklenir.
    public enum Plant { Tea, Coffee, Mint, Sage, Saffron, Mushroom, Whisper, Snore, Tickle, Gossip, Tobacco }
    public enum GrowGear { Clay, Large, Self, Shears, Lamp, Drip, Soil, Feed }
    public readonly struct PlantInfo
    {
        public readonly string Name, Intro;
        public readonly int Price, Fame, Thirst, Low, High, Parts, Yield, Color;
        public readonly double Duration;
        public PlantInfo(string n,string i,int p,int f,double d,int t,int l,int h,int count,int y,int c)
        {
            Name=n; Intro=i; Price=p; Fame=f; Duration=d; Thirst=t;
            Low=l; High=h; Parts=count; Yield=y; Color=c;
        }
    }
    public readonly struct GrowTool
    {
        public readonly string Name, Effect;
        public readonly int Price, Fame;
        public GrowTool(string n,string e,int p,int f)
        { Name=n; Effect=e; Price=p; Fame=f; }
    }

    [Serializable]
    public sealed class PotData
    {
        public int Spot;                 // durduğu yer: 0 pencere, sonrası arka odanın tezgâhları
        public int Last=-1;              // son ekilen: bahçıvan aynısını eker
        public int Minute, PlantedAt, PlantId=-1, Tools, Skipped, Balanced, Elapsed;
        public bool Filled, Watered, Fed;
        public float Moisture, Growth, Health, Accuracy;
        public int[] Picked=Array.Empty<int>();

        public PotData Copy() { var p=(PotData)MemberwiseClone(); p.Picked=(int[])(Picked??Array.Empty<int>()).Clone(); return p; }
    }

    public static class Growing
    {
        public static readonly PlantInfo[] Plants = {
            new("Çay","Nemli toprağı sever.",8,0,1,38,40,75,10,8,0x538942),
            new("Kahve","Uzun süre dengeli nem ister.",15,10,1.3,44,45,70,12,12,0x854A31),
            new("Nane","Suyu hızla tüketir.",5,0,.6,60,45,85,8,6,0x61CD90),
            new("Adaçayı","Hafif kuru toprakta rahat eder.",10,5,.9,25,20,55,9,8,0x92B9A3),
            new("Safran","Az su ister, fazlası köklerini çürütür.",40,50,1.6,12,10,30,6,15,0xEF9824),
            new("Mantar","Loş ve nemli köşeleri sever.",18,15,.8,50,65,95,7,9,0xC8AB95),
            new("Fısıldayan Nane","Susadığını komşuya söyler.",20,20,.7,70,60,90,11,10,0x48AF84),
            new("Horlayan Kaktüs","Bir yudumla gün boyu uyur.",24,30,1.2,9,8,28,6,11,0x82A244),
            new("Gıdıklanan Fesleğen","Makas görünce kıkırdar.",30,40,1.1,55,35,60,14,13,0x87CA51),
            new("Dedikoducu Kekik","Penceredeki her şeyi anlatır.",50,60,1.5,30,25,45,13,18,0xB580CA),
            new("Tütün","Kurulukta güzel kokar, yaprağı ağırdır.",30,20,1.4,30,30,60,10,12,0xB8913A),
        };
        public static readonly GrowTool[] Tools = {
            new("Toprak saksı","Su kaybını yüzde 20 azaltır.",20,0),
            new("Büyük saksı","Verimi yüzde 25 artırır.",45,10),
            new("Kendinden sulamalı saksı","İlk sulamadan sonra nemi alt sınırda tutar.",90,30),
            new("Keskin makas","Kesim isabetine 0,1 ekler.",35,5),
            new("Büyütme lambası","Büyümeyi yüzde 25 hızlandırır, mantarı ise yavaşlatır.",55,15),
            new("Damlama sistemi","İlk sulamadan sonra nemi ideal ortaya kadar tamamlar.",80,25),
            new("İyi toprak","Su kaybını dörtte bir azaltır ve kaliteyi artırır.",30,5),
            new("Gübre","Bir kez uygulanınca verimi yüzde 20 artırır.",25,10),
        };
        public static readonly string[] Grades={"Sıradan","İyi","Usta işi","Efsane"};
        public const string SkipLabel="Geç";

        static bool Has(PotData p, GrowGear t) => (p.Tools & (1 << (int)t)) != 0;
        static bool Check(bool ok,string reason,out string why)
        { why=ok ? "" : reason; return ok; }

        public static bool Equip(PotData p,GrowGear tool,int fame,out string why)
        {
            int i=(int)tool;
            if (!Check(p!=null && !p.Filled,"Önce boş bir saksı seç.",out why) ||
                !Check((uint)i<Tools.Length,"Alet bulunamadı.",out why) ||
                !Check(fame>=Tools[i].Fame,"Ünün yetmiyor.",out why) ||
                !Check(!Has(p,tool),"Alet zaten takılı.",out why)) return false;
            if(i<3) p.Tools &= ~7;
            p.Tools |= 1<<i;
            return true;
        }

        public static bool Fill(PotData p,out string why)
        {
            if(!Check(p!=null && !p.Filled,"Boş bir saksı gerekli.",out why)) return false;
            return p.Filled=true;
        }

        public static bool Sow(PotData p,Plant plant,int fame,out string why)
        {
            int i=(int)plant;
            if(!Check(p!=null && p.Filled && p.PlantId<0,"Tohum için boş toprak gerekli.",out why) ||
               !Check((uint)i<Plants.Length,"Tohum bulunamadı.",out why) ||
               !Check(fame>=Plants[i].Fame,"Ünün yetmiyor.",out why)) return false;
            p.PlantId=p.Last=i; p.PlantedAt=p.Minute; p.Health=1;
            p.Picked=new int[Plants[i].Parts];
            return true;
        }

        static bool Alive(PotData p,out string why) =>
            Check(p!=null && (uint)p.PlantId<Plants.Length,"Önce tohum ek.",out why) &&
            Check(p.Health>0,"Bitki öldü, saksıyı temizle.",out why);
        static bool Young(PotData p,out string why) => Alive(p,out why) &&
            Check(p.Growth<1,"Bitki hasada hazır.",out why);

        public static bool Pour(PotData p,float amount,out string why)
        {
            if(!Young(p,out why) || !Check(amount>0 && amount<=100,"Su miktarı 0'dan büyük ve en çok 100 olmalı.",out why)) return false;
            float sum=p.Moisture+amount;
            p.Health=Math.Max(0,p.Health-Math.Max(0,sum-100)/100);
            p.Moisture=Math.Min(100,sum);
            return p.Watered=true;
        }

        public static bool Feed(PotData p,out string why)
        {
            if(!Young(p,out why) || !Check(Has(p,GrowGear.Feed) && !p.Fed,"Gübre gerekli ve yalnız bir kez uygulanabilir.",out why)) return false;
            return p.Fed=true;
        }

        /// <summary>Bitkinin bu saksıda olgunlaşma süresi, dakika.</summary>
        public static int Length(PotData p) => (int)Math.Round(1440*Plants[p.PlantId].Duration/(!Has(p,GrowGear.Lamp)?1:p.PlantId==(int)Plant.Mushroom?.65:1.25));
        static float Mid(PlantInfo a) => (a.Low+a.High)/2f;
        /// <summary>tended: bahçıvan bakıyor, toprak kurumaz.</summary>
        public static bool Advance(PotData p,int toMinute,out string why,bool tended=false)
        {
            if(!Check(p!=null && toMinute>=p.Minute,"Saat geri alınamaz.",out why)) return false;
            int delta=toMinute-p.Minute;
            p.Minute=toMinute;
            if((uint)p.PlantId>=Plants.Length || p.Health<=0 || p.Growth>=1) return true;
            var a=Plants[p.PlantId];
            int duration=Length(p);
            float loss=a.Thirst/1440f*(Has(p,GrowGear.Clay)?.8f:1)*(Has(p,GrowGear.Soil)?.75f:1);
            float floor=tended?Mid(a):!p.Watered?0:Has(p,GrowGear.Drip)?Mid(a):Has(p,GrowGear.Self)?a.Low:0;
            // Her dakika aynı sırayla işlenir.
            while(delta-->0 && p.Health>0 && p.Growth<1)
            {
                p.Moisture=Math.Max(floor,p.Moisture-loss);
                if(p.Moisture>=a.Low && p.Moisture<=a.High) p.Balanced++;
                else p.Health=Math.Max(0,p.Health-1f/(p.Moisture==0?360:p.Moisture>a.High?720:1800));
                p.Growth=++p.Elapsed/(float)duration;
            }
            return true;
        }

        static bool Ready(PotData p,out string why) => Alive(p,out why) &&
            Check(p.Growth>=1,"Bitki henüz büyümedi.",out why);
        public static bool Clip(PotData p,int part,float precision,out string why)
        {
            if(!Ready(p,out why) ||
               !Check((uint)part<p.Picked.Length && p.Picked[part]==0,"Toplanmamış bir parça seç.",out why) ||
               !Check(precision>=0 && precision<=1,"İsabet 0 ile 1 arasında olmalı.",out why)) return false;
            p.Picked[part]=1;
            p.Accuracy+=Math.Min(1,precision+(Has(p,GrowGear.Shears)?.1f:0));
            return true;
        }

        static bool Mark(PotData p,bool ok,int bit)
        { if(ok) p.Skipped|=bit; return ok; }
        public static bool SkipFill(PotData p,out string why) => Mark(p,Fill(p,out why),1);
        public static bool SkipSow(PotData p,Plant plant,int fame,out string why) =>
            Mark(p,Sow(p,plant,fame,out why),2);
        public static bool SkipPour(PotData p,out string why)
        {
            if(!Young(p,out why)) return false;
            float need=Mid(Plants[p.PlantId])-p.Moisture;
            return Check(need>0,"Şimdilik su yeterli.",out why) &&
                Mark(p,Pour(p,need,out why),4);
        }
        public static bool SkipClip(PotData p,out string why)
        {
            if(!Ready(p,out why) || !Check(Array.IndexOf(p.Picked,0)>=0,"Tüm parçalar toplandı.",out why)) return false;
            Array.Fill(p.Picked,1);
            p.Skipped|=8;
            return true;
        }

        public static bool Harvest(PotData p,out int amount,out int quality,out string why)
        {
            amount=quality=0;
            if(!Ready(p,out why) || !Check(Array.IndexOf(p.Picked,0)<0,"Kalan parçaları topla.",out why)) return false;
            float score=(p.Health+p.Balanced/(float)p.Elapsed+p.Accuracy/p.Picked.Length)/3;
            bool rich=Has(p,GrowGear.Soil);
            quality=score>=.95f && rich && Has(p,GrowGear.Shears)?3:
                score+(rich?.05f:0)>=.9f && (rich || Has(p,GrowGear.Shears))?2:score>=.7f?1:0;
            double yieldCount=Plants[p.PlantId].Yield*p.Health*(Has(p,GrowGear.Large)?1.25:1)*(p.Fed?1.2:1);
            for(int bits=p.Skipped;bits>0;bits>>=1)
                if((bits&1)!=0) { yieldCount*=.75; quality=Math.Max(0,quality-1); }
            amount=Math.Max(1,(int)Math.Round(yieldCount));
            return Clear(p,out why);
        }

        public static bool Clear(PotData p,out string why)
        {
            if(!Check(p!=null && p.Filled,"Saksı zaten boş.",out why)) return false;
            p.Filled=p.Fed=p.Watered=false;
            p.Tools &= ~(1<<(int)GrowGear.Soil | 1<<(int)GrowGear.Feed); // toprak ve gübre bir ekimliktir
            p.PlantId=-1;
            p.Balanced=p.Elapsed=p.Skipped=p.PlantedAt=0;
            p.Health=p.Growth=p.Moisture=p.Accuracy=0;
            p.Picked=Array.Empty<int>();
            return true;
        }
        public static string Say(PotData p)
        {
            if(p==null || !p.Filled) return "Saksıya toprak doldur.";
            if(!Alive(p,out string why)) return why;
            if(p.Growth>=1) return "Bitki hasada hazır.";
            var a=Plants[p.PlantId];
            return p.Moisture<a.Low?"Toprağı kurumuş, su istiyor.":
                p.Moisture>a.High?"Toprak çok ıslak, biraz bekle.":
                "Bitki keyifle büyüyor.";
        }
    }
}
