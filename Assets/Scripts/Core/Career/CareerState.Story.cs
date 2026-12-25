using System;

namespace Okey.Core.Career
{
    /// <summary>Hikâyenin bölümleri; her bölümün tek bir işi vardır.</summary>
    public enum StoryStep { AskHamdi, BeatHoca, OpenHollow, FindHalit, LastHand }

    [Serializable]
    public sealed class StoryData
    {
        public int chapter;                                // biten bölüm sayısı
        public int step;                                   // 0 anlatılmadı, 1 iş verildi, 2 iş bitti, Cemal Dayı bekliyor
        public int day;                                    // sıradaki bölümün anlatılabileceği gün
        public bool paid;                                  // Halit'in kalan senedini oyuncu ödedi
    }

    /// <summary>Cemal Dayı'nın geçmişi, beş bölümde. Anlat: Cemal'in işi verirken dedikleri, Bitir: iş bitince dedikleri.</summary>
    public sealed class StoryChapter
    {
        public string Title, Goal, Place;                  // Goal: defterdeki tek satır
        public string[] Tell, Close;
        public string Memory, Brief;                       // bölüm bitince karttaki özet; defterde kalan kısası
        public int Money, Fame;

        public static readonly StoryChapter[] All =
        {
            new StoryChapter
            {
                Title = "Solmuş Fotoğraf", Goal = "Ocakçı Hamdi'ye fotoğrafı sor", Place = "Beylerbeyi Kahvehanesi", Money = 500, Fame = 10,
                Tell = new[]
                {
                    "Gel evlat, otur şöyle. Bugün ocağın arkasını topladım, bak ne çıktı.",
                    "Üç delikanlı, arkada Çınaraltı Kahvehanesi. Soldaki benim. Ortadaki Hoca Nazmi, o zaman saçı vardı.",
                    "Sağdaki… onu sorma. Kırk yıldır adını ağzıma almadım.",
                    "Hamdi'nin babası bizim çıraktı. Oğluna bir şey anlatmış mı, git bir ağzını ara."
                },
                Close = new[]
                {
                    "Demek Halit'in adını Hamdi söyledi. Söylemesin istemiştim aslında.",
                    "O kahvehane üçümüzündü. Bir sabah geldim, kasa boş, Halit yok. Kefil bendim. Dükkân gitti, ben çaycı oldum."
                },
                Memory = "Cemal Dayı, Hoca Nazmi ve Halit gençken Çınaraltı Kahvehanesi'ni birlikte işletiyordu. Bir sabah kasa boş çıktı, Halit kayboldu. Kefil olan Cemal her şeyini verdi, çaycı oldu.",
                Brief = "Kasa boş çıktı, Halit kayboldu. Kefil olan Cemal çaycı oldu."
            },
            new StoryChapter
            {
                Title = "Hoca'nın Şartı", Goal = "Hoca Nazmi'yi satrançta yen", Place = "Beylerbeyi Kahvehanesi", Money = 1500, Fame = 15,
                Tell = new[]
                {
                    "Gece uyumadım. Kırk yıl “Halit çaldı” dedim, Hoca her seferinde başını önüne eğdi.",
                    "Bir bildiği var. Ama Hoca'yı bilirsin, tahtada yenmeyene ağzını açmaz.",
                    "Git, bir satranç kazan. Sonra sor: o gece ne oldu?"
                },
                Close = new[]
                {
                    "Anahtar mı verdi? Göster… Bu bizim para kutusunun anahtarı! Kırk yıldır arıyordum.",
                    "Hoca “kutu çınarın içinde” dediyse doğrudur. Çocukken de bilyelerimizi oraya saklardık."
                },
                Memory = "Yenilen Hoca Nazmi söz verdiği gibi konuştu: Halit gitmeden önce ona bir anahtar bırakmış, “Cemal sormadan verme” demişti. Kutu, meydandaki ulu çınarın kovuğundaydı.",
                Brief = "Hoca, Halit'in bıraktığı anahtarı verdi. Kutu çınarın kovuğunda."
            },
            new StoryChapter
            {
                Title = "Çınarın Kovuğu", Goal = "Ulu çınarın kovuğundaki kutuyu aç", Place = "Çınaraltı Meydanı", Money = 2000, Fame = 15,
                Tell = new[]
                {
                    "Dizlerim o meydana gitmez benim. Kırk yıldır yolumu değiştiririm.",
                    "Sen git. Çınarın gövdesinde, bankın arkasında bir kovuk var. Elini korkmadan sok.",
                    "İçinde ne varsa getir. Para çıkarsa senin olsun, ben cevabını istiyorum."
                },
                Close = new[]
                {
                    "Oku… bir daha oku. “Kasayı ben almadım Cemal. Tefeci seni alacaktı, parayı ona verdim.”",
                    "Suçu üstüne almış. Ben de kırk yıl arkasından konuştum. Bir bardak ver bana evlat, elim titriyor."
                },
                Memory = "Kutudan bir mektup ve ödenmiş yarım senet çıktı. Tefeci o gece Cemal'in peşindeydi; Halit kasayı ona verip suçu üstüne almış, “feneri gördüğüm yerdeyim” diye yazmıştı.",
                Brief = "Halit hırsız değilmiş. Kasayı Cemal'i kurtarmak için vermiş."
            },
            new StoryChapter
            {
                Title = "Fenerdeki Adam", Goal = "Akşam Fener Burnu'nda Halit'i bul", Place = "Fener Burnu", Money = 0, Fame = 25,
                Tell = new[]
                {
                    "“Feneri gördüğüm yerdeyim” yazmış. Fener Burnu'ndan başka fener mi var bizim burada?",
                    "Akşam olunca rıhtımda biri olta atarmış, balıkçılar söylüyor. Kimseyle konuşmazmış.",
                    "Git bul. Kızgın değilim de. Yok, deme… Sadece çayı koydum, soğuyor de."
                },
                Close = new[]
                {
                    "Geliyor mu? Gerçekten geliyor mu? Dur, şu önlüğü değiştireyim.",
                    "Hoca'ya da haber saldım. Bizim eski masa hâlâ duruyor, dördüncü sandalye de senin."
                },
                Memory = "Halit kırk yıldır Fener Burnu'nda, uzaktan şehrin ışıklarına bakarak yaşıyordu. Cemal'in çay koyduğunu duyunca oltasını topladı.",
                Brief = "Halit Fener Burnu'ndaydı. Çayın koyulduğunu duyunca geldi."
            },
            new StoryChapter
            {
                Title = "Dördüncü Sandalye", Goal = "Çiçek Kıraathanesi'nde bir okey kazan", Place = "Çiçek Kıraathanesi", Money = 25000, Fame = 60,
                Tell = new[]
                {
                    "Bak şunlara. Kırk yıl sonra aynı masada, hâlâ taşın yerini tartışıyorlar.",
                    "Halit senin için “oynayabiliyorsa oynasın görelim” dedi. Laf mı bu şimdi?",
                    "Otur, bir okey kazan. Kazan ki bu masanın hatırına eski ıstakamı sana vereyim."
                },
                Close = new[]
                {
                    "Kazandın! Halit'in yüzünü gördün mü? Genç hâline döndü, valla.",
                    "Bu para üçümüzün kenarda duran son parası. Bize kahvehane lazım değil artık, bize sen lazımsın.",
                    "Fotoğrafı da al, vitrinine koy. Bundan sonra bu ocakta senin çayın hep hazır."
                },
                Memory = "Cemal, Hoca Nazmi ve Halit kırk yıl sonra aynı masaya oturdu, dördüncü sandalyede sen vardın. Fotoğraf artık senin vitrininde.",
                Brief = "Üç ortak kırk yıl sonra aynı masada. Dördüncü sandalye senin."
            }
        };
    }

    // Hikâye: her bölümü Cemal Dayı anlatır, iş bitince yine o kapatır. Bölümler arasında en az bir gece geçer.
    public sealed partial class CareerState
    {
        public const int OldBond = 10000, BondReward = 15000; // Halit'in kalan senedi; ödeyene son bölümde fazladan gelen
        public const int HalitFrom = 18 * 60;

        public StoryData Story => Data.story ??= new StoryData();
        public bool StoryDone => Story.chapter >= StoryChapter.All.Length;
        public StoryChapter Chapter => StoryDone ? null : StoryChapter.All[Story.chapter];
        /// <summary>Cemal Dayı'nın anlatacağı yeni bir bölüm var. İlki, ona bir iş yapmış olana açılır.</summary>
        public bool StoryOffered => Running && !StoryDone && Story.step == 0 && Data.day >= Story.day && Data.questsDone > 0;
        public bool StoryReady => Running && !StoryDone && Story.step == 2;
        public bool StoryWaits(StoryStep what) => Running && !StoryDone && Story.step == 1 && Story.chapter == (int)what;
        /// <summary>Halit akşamdan gece ikiye kadar rıhtımdadır.</summary>
        public bool HalitThere => StoryWaits(StoryStep.FindHalit) && Data.minute >= HalitFrom && Data.minute < CloseMinute;

        public bool TakeStory()
        {
            if (!StoryOffered) return false;
            Story.step = 1;
            return true;
        }

        /// <summary>Bölümün işi yapıldı; Cemal Dayı'ya dönülür.</summary>
        public bool StoryHit(StoryStep what)
        {
            if (!StoryWaits(what)) return false;
            Story.step = 2;
            return true;
        }

        /// <summary>Halit'in tefecide kalan eski senedini öder; ödemeden de çağrılabilir.</summary>
        public bool PayOldBond()
        {
            if (!StoryWaits(StoryStep.FindHalit) || Data.money < OldBond) return false;
            Note("Nakit");
            Data.money -= OldBond;
            Note("Halit'in senedi");
            Story.paid = true;
            return StoryHit(StoryStep.FindHalit);
        }

        public (int money, int fame) StoryReward(int chapter)
        {
            var c = StoryChapter.All[chapter];
            return (c.Money + (chapter == StoryChapter.All.Length - 1 && Story.paid ? BondReward : 0), c.Fame);
        }

        public bool CloseStory(out int money, out int fame)
        {
            (money, fame) = (0, 0);
            if (!StoryReady) return false;
            (money, fame) = StoryReward(Story.chapter);
            Note("Nakit");
            Data.money += money;
            Note("Cemal Dayı'nın emaneti");
            AddFame(fame);
            Story.chapter++;
            Story.step = 0;
            Story.day = Data.day + 1;
            return true;
        }
    }
}
