using System;

namespace Okey.Core.Career
{
    [Serializable]
    public sealed class TvData
    {
        public int channel;                 // son izlenen kanal
        public int quizDay = -1;            // yarışmaya son katılınan gün
        public int step;                    // o gün kaç soru bilindi
        public bool quizOver;               // o günkü yarışma bitti
        public int best, games, champion;   // en çok bilinen soru, katılınan gün, sona kadar gidilen gün
        public long quizWon;                // toplam kazanılan
    }

    public readonly struct QuizQuestion
    {
        public readonly string Text;
        public readonly string[] Options;   // doğru cevap yazılışta hep ilk sıradadır, ekranda karışır
        public QuizQuestion(string text, params string[] options) { Text = text; Options = options; }
    }

    // Televizyondaki bilgi yarışması: günde bir kez evden katılınır. Her doğru cevap ödülü büyütür; isteyen parasını alıp
    // çekilir, yanlış yapan ikinci soruyu geçtiyse yalnız güvenceli ödülü alır.
    public sealed partial class CareerState
    {
        public const int QuizSafe = 2;      // bu kadar soru bilen eli boş dönmez
        public static readonly int[] QuizMoney = { 100, 250, 500, 1000, 2500 };

        public TvData Tv => Data.tv ??= new TvData();
        public bool QuizToday => Tv.quizDay == Data.day;
        public bool QuizOpen => QuizToday && !Tv.quizOver;
        public bool CanQuiz => !QuizToday && Running;
        /// <summary>Çekilirse alacağı para.</summary>
        public int QuizHeld => Tv.step == 0 ? 0 : QuizMoney[Tv.step - 1];

        public bool StartQuiz()
        {
            if (!CanQuiz) return false;
            var t = Tv;
            t.quizDay = Data.day;
            t.step = 0;
            t.quizOver = false;
            t.games++;
            return true;
        }

        /// <summary>Günün sıradaki sorusu ve şıkların ekrandaki sırası; gün ve basamak aynıysa hep aynıdır.</summary>
        public QuizQuestion QuizNow(out int[] order)
        {
            int n = Quiz.All.Length, day = Math.Max(0, Tv.quizDay);
            // Art arda günlerde soru yinelenmez: liste her turda başka bir sırayla dolaşılır.
            int at = day * QuizMoney.Length + Math.Min(Tv.step, QuizMoney.Length - 1), round = at / n;
            int pick = (int)((at % n * 37L + round * 11) % n);
            order = new[] { 0, 1, 2, 3 };
            var r = new Random(day * 131 + Tv.step * 17 + 5);
            for (int i = 3; i > 0; i--) { int k = r.Next(i + 1); (order[i], order[k]) = (order[k], order[i]); }
            return Quiz.All[pick];
        }

        /// <summary>slot: ekrandaki şıkkın sırası. Doğruysa true; son soru da bilinirse yarışma büyük ödülle biter.</summary>
        public bool AnswerQuiz(int slot, out int correct)
        {
            QuizNow(out var order);
            correct = Array.IndexOf(order, 0);
            if (!QuizOpen || (uint)slot > 3) return false;
            var t = Tv;
            if (slot != correct)
            {
                int safe = t.step >= QuizSafe ? QuizMoney[QuizSafe - 1] : 0;
                EndQuiz(safe);
                return false;
            }
            t.step++;
            t.best = Math.Max(t.best, t.step);
            if (t.step == QuizMoney.Length) { t.champion++; EndQuiz(QuizMoney[^1]); AddFame(3); }
            return true;
        }

        /// <summary>Parasını alıp çekilir.</summary>
        public bool LeaveQuiz()
        {
            if (!QuizOpen || Tv.step == 0) return false;
            EndQuiz(QuizHeld);
            return true;
        }

        void EndQuiz(int prize)
        {
            Tv.quizOver = true;
            if (prize == 0) return;
            Tv.quizWon += prize;
            Note("Nakit");
            Data.money += prize;
            Note("Bilgi yarışması");
        }
    }

    public static class Quiz
    {
        public static readonly QuizQuestion[] All =
        {
            new("Türkiye'nin başkenti neresidir?", "Ankara", "İstanbul", "İzmir", "Bursa"),
            new("Bir okey takımında kaç taş vardır?", "106", "104", "100", "112"),
            new("Tavlada her oyuncunun kaç pulu olur?", "15", "12", "16", "18"),
            new("Satrançta yalnız çapraz giden taş hangisidir?", "Fil", "Kale", "At", "Şah"),
            new("Dünyanın en büyük okyanusu hangisidir?", "Büyük Okyanus", "Atlas Okyanusu", "Hint Okyanusu", "Arktik Okyanusu"),
            new("Güneş'e en yakın gezegen hangisidir?", "Merkür", "Venüs", "Mars", "Jüpiter"),
            new("Suyun kimyasal formülü nedir?", "H₂O", "CO₂", "NaCl", "O₂"),
            new("İnsan vücudunun en büyük organı hangisidir?", "Deri", "Karaciğer", "Akciğer", "Beyin"),
            new("İstiklal Marşı'nın şairi kimdir?", "Mehmet Âkif Ersoy", "Yahya Kemal Beyatlı", "Tevfik Fikret", "Namık Kemal"),
            new("Cumhuriyet hangi yıl ilan edildi?", "1923", "1920", "1919", "1938"),
            new("Bir düzinede kaç tane vardır?", "12", "10", "6", "24"),
            new("Van Gölü hangi bölgemizdedir?", "Doğu Anadolu", "İç Anadolu", "Karadeniz", "Akdeniz"),
            new("Türkiye'nin en uzun nehri hangisidir?", "Kızılırmak", "Sakarya", "Fırat", "Dicle"),
            new("Türkiye'nin en yüksek dağı hangisidir?", "Ağrı Dağı", "Erciyes", "Uludağ", "Kaçkar"),
            new("Çay en çok hangi ilimizde yetişir?", "Rize", "Adana", "Konya", "Edirne"),
            new("Bir futbol takımı sahaya kaç kişi çıkar?", "11", "10", "9", "12"),
            new("Basketbolda çizgi gerisinden atılan sayı kaç puandır?", "3", "2", "1", "4"),
            new("Bir voleybol takımı sahada kaç kişidir?", "6", "5", "7", "11"),
            new("Hangi hayvan uyurken bir gözünü açık tutabilir?", "Yunus", "Kedi", "At", "Tavşan"),
            new("Arıların bal yaparken topladığı şey nedir?", "Nektar", "Reçine", "Yaprak", "Tohum"),
            new("Bir yılda kaç hafta vardır?", "52", "48", "50", "54"),
            new("Dünya'nın uydusu hangisidir?", "Ay", "Titan", "Europa", "Phobos"),
            new("Işık saniyede yaklaşık kaç kilometre yol alır?", "300 bin", "30 bin", "3 milyon", "3 bin"),
            new("Altının simgesi hangisidir?", "Au", "Ag", "Cu", "At"),
            new("Demirin simgesi hangisidir?", "Fe", "De", "Ir", "Dm"),
            new("Hangi gezegenin belirgin halkaları vardır?", "Satürn", "Mars", "Venüs", "Merkür"),
            new("Eyfel Kulesi hangi şehirdedir?", "Paris", "Roma", "Londra", "Viyana"),
            new("Piramitleriyle ünlü ülke hangisidir?", "Mısır", "Fas", "Yunanistan", "İran"),
            new("Çin Seddi hangi kıtadadır?", "Asya", "Avrupa", "Afrika", "Avustralya"),
            new("Kangurunun anavatanı neresidir?", "Avustralya", "Brezilya", "Güney Afrika", "Hindistan"),
            new("Dünyanın en kalabalık şehirlerinden Tokyo hangi ülkededir?", "Japonya", "Güney Kore", "Tayland", "Vietnam"),
            new("Mona Lisa tablosunu kim yaptı?", "Leonardo da Vinci", "Van Gogh", "Picasso", "Rembrandt"),
            new("Süleymaniye Camii'nin mimarı kimdir?", "Mimar Sinan", "Mimar Kemaleddin", "Sedefkâr Mehmed Ağa", "Vedat Tek"),
            new("Nasreddin Hoca'nın göle çaldığı şey nedir?", "Yoğurt mayası", "Şeker", "Tuz", "Kaşık"),
            new("Karagöz'ün sahnedeki arkadaşı kimdir?", "Hacivat", "Beberuhi", "Kavuklu", "Pişekâr"),
            new("Bir üçgenin iç açıları toplamı kaç derecedir?", "180", "360", "90", "270"),
            new("Yedi kere sekiz kaçtır?", "56", "54", "63", "48"),
            new("Yüzün çeyreği kaçtır?", "25", "20", "40", "50"),
            new("Romen rakamıyla X kaçtır?", "10", "5", "50", "100"),
            new("Bir kilometre kaç metredir?", "1.000", "100", "10.000", "500"),
            new("Kedigillerin en büyüğü hangisidir?", "Kaplan", "Aslan", "Leopar", "Puma"),
            new("Dünyanın en büyük hayvanı hangisidir?", "Mavi balina", "Fil", "Zürafa", "Köpek balığı"),
            new("Uçamayan kuş hangisidir?", "Penguen", "Leylek", "Kartal", "Martı"),
            new("Örümceğin kaç bacağı vardır?", "8", "6", "10", "12"),
            new("Ahtapotun kaç kolu vardır?", "8", "6", "10", "5"),
            new("Kalbin görevi nedir?", "Kan pompalamak", "Sindirmek", "Süzmek", "Düşünmek"),
            new("Gökkuşağında kaç renk sayılır?", "7", "5", "6", "9"),
            new("Sarı ile mavi karışınca hangi renk olur?", "Yeşil", "Mor", "Turuncu", "Kahverengi"),
            new("Gitarın genellikle kaç teli vardır?", "6", "4", "8", "5"),
            new("Bağlama ne tür bir çalgıdır?", "Telli", "Üflemeli", "Vurmalı", "Tuşlu"),
            new("Ney hangi malzemeden yapılır?", "Kamış", "Meşe", "Bakır", "Cam"),
            new("İstanbul'un iki yakasını ayıran su hangisidir?", "Boğaz", "Haliç", "Marmara", "Ege"),
            new("Kapadokya'da gezilen ünlü araç hangisidir?", "Balon", "Gondol", "Teleferik", "Denizaltı"),
            new("Pamukkale'nin beyaz basamakları neden oluşur?", "Kireç taşı", "Kar", "Tuz", "Mermer tozu"),
            new("Türkiye kaç denize kıyıdaştır?", "4", "3", "2", "5"),
            new("Türk alfabesinde kaç harf vardır?", "29", "26", "28", "32"),
            new("Alfabemizdeki ünlü harf sayısı kaçtır?", "8", "5", "6", "10"),
            new("Tavlada iki zarın da altı gelmesine ne denir?", "Düşeş", "Dörtcihar", "Hepyek", "Dubara"),
            new("Tavlada iki zarın da bir gelmesine ne denir?", "Hepyek", "Düşeş", "Dübeş", "Dubara"),
            new("Pişti oyununda desteyle kaç kart dağıtılır?", "52", "54", "48", "32"),
            new("Satranç tahtasında kaç kare vardır?", "64", "81", "49", "100"),
            new("Türk kahvesinin yanında geleneksel olarak ne verilir?", "Su", "Süt", "Ayran", "Gazoz"),
            new("Baklavanın en ünlü olduğu ilimiz hangisidir?", "Gaziantep", "Trabzon", "Muğla", "Kars"),
            new("Mantı en çok hangi ilimizle anılır?", "Kayseri", "Antalya", "Rize", "Çanakkale"),
            new("Meddah ne yapar?", "Hikâye anlatır", "Ayakkabı onarır", "Balık tutar", "Yorgan diker"),
            new("23 Nisan hangi bayramdır?", "Ulusal Egemenlik ve Çocuk", "Zafer", "Cumhuriyet", "Gençlik ve Spor"),
            new("30 Ağustos hangi bayramdır?", "Zafer", "Cumhuriyet", "Gençlik ve Spor", "Ulusal Egemenlik ve Çocuk"),
            new("Telefonu icat ettiği kabul edilen kişi kimdir?", "Graham Bell", "Edison", "Tesla", "Newton"),
            new("Yer çekimini anlatırken hangi meyve anılır?", "Elma", "Armut", "Kiraz", "Karpuz"),
            new("Bir günde kaç saniye vardır?", "86.400", "3.600", "43.200", "100.000")
        };
    }
}
