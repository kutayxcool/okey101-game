using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    public enum Knock { Treat, Plate, Loan, Repay, Dues, Noise, Sugar, Help, News }

    [Serializable]
    public sealed class NeighbourData
    {
        public int planned = -1;                           // kapının en son planlandığı gün
        public float knockAt;                              // bugün çalacağı dakika (0: kimse gelmiyor)
        public int who, kind, amount, line;
        public bool ringing;                               // kapıda bekliyor
        public float leaveAt;
        public int[] favour = new int[Neighbours.Count];   // hatır, 0–10
        public int[] lent = new int[Neighbours.Count];     // verdiğin borç
        public int[] lentDay = new int[Neighbours.Count];  // geri getireceği gün
        public int plates;                                 // tabağı sende olanlar (bit)
        public int dues, duesDay;                          // birikmiş aidat; son istendiği gün
        public int chipped;                                // borç gününde imeceye katılanlar (bit)
        public int answered;                               // açılan kapı sayısı
    }

    public readonly struct Neighbour
    {
        public readonly string Name, Flat, Trait, Perk;
        public readonly int Style, Outfit, Hair;
        public readonly Knock[] Comes;
        public Neighbour(string name, string flat, string trait, string perk, int style, int outfit, int hair, params Knock[] comes)
        { Name = name; Flat = flat; Trait = trait; Perk = perk; Style = style; Outfit = outfit; Hair = hair; Comes = comes; }
    }

    public static class Neighbours
    {
        public const int Count = 4, Nermin = 0, Sukru = 1, Deniz = 2, Hayri = 3;

        /// <summary>Apartmandakiler. Sıra kayıt biçimidir. Perk: hatırı yerinde olunca gelen iyilik.</summary>
        public static readonly Neighbour[] All =
        {
            new Neighbour("Nermin Abla", "İkinci kat", "Tenceresi hiç boş durmaz", "Getirdiği tabak +5 ün verir", 2, 3, 2, Knock.Treat, Knock.Treat, Knock.Sugar, Knock.Help, Knock.News),
            new Neighbour("Yönetici Şükrü", "Birinci kat", "Emekli memur, defteri hep yanında", "Aidatı yarıya indirir", 6, 1, 0, Knock.Dues, Knock.Noise, Knock.News),
            new Neighbour("Öğrenci Deniz", "Giriş katı", "Ay sonunu zor getirir ama unutmaz", "Borcunu yüzde yirmi fazlasıyla getirir", 2, 5, 0, Knock.Loan, Knock.Sugar, Knock.News),
            new Neighbour("Tamirci Hayri", "İkinci kat", "Eli işe yatkın, cebi delik", "Evin tamiratı yüzde yirmi ucuza gelir", 3, 5, 0, Knock.Loan, Knock.Help, Knock.Sugar),
        };
    }

    /// <summary>Kapıdaki cevaplardan biri; Cost cepten çıkacak paradır.</summary>
    public readonly struct KnockAnswer
    {
        public readonly string Label;
        public readonly int Cost, Favour, Fame, Minutes;
        public KnockAnswer(string label, int cost, int favour, int fame = 0, int minutes = 0) { Label = label; Cost = cost; Favour = favour; Fame = fame; Minutes = minutes; }
    }

    // Komşular: evdeyken kapı çalınır. Verilen cevap hatırı değiştirir; hatırı yerinde olan komşu iyilik eder.
    public sealed partial class CareerState
    {
        public const int KnockWait = 45, KnockOdds = 65, GoodTerms = 5, MostFavour = 10, HouseDues = 400, TreatCost = 200, ChipIn = 2500;
        const int KnockFrom = 9 * 60, KnockUntil = 23 * 60 + 30;

        Random lifeLuck = new Random();
        /// <summary>Denemelerde aynı günü yeniden oynatmak için.</summary>
        public void SeedLife(int seed) => lifeLuck = new Random(seed);

        public NeighbourData Door
        {
            get
            {
                var d = Data.door ??= new NeighbourData();
                if (d.favour == null || d.favour.Length != Neighbours.Count) Array.Resize(ref d.favour, Neighbours.Count);
                if (d.lent == null || d.lent.Length != Neighbours.Count) Array.Resize(ref d.lent, Neighbours.Count);
                if (d.lentDay == null || d.lentDay.Length != Neighbours.Count) Array.Resize(ref d.lentDay, Neighbours.Count);
                return d;
            }
        }

        public int Favour(int who) => Door.favour[who];
        public bool GoodNeighbour(int who) => Door.favour[who] >= GoodTerms;
        void Please(int who, int by) => Door.favour[who] = Math.Max(0, Math.Min(MostFavour, Door.favour[who] + by));

        // ---------- Kapının çalması ----------

        /// <summary>Günün misafirini seçer. Borcunu getirecek olan her zaman gelir; ilk gün kimse uğramaz.</summary>
        void PlanKnock()
        {
            var d = Door;
            if (d.planned == Data.day) return;
            d.planned = Data.day;
            d.ringing = false;
            d.knockAt = 0;
            if (Data.day == 0) return;
            int who = -1;
            for (int i = 0; i < Neighbours.Count; i++) if (d.lent[i] > 0 && Data.day >= d.lentDay[i]) who = i;
            if (who >= 0) Set(who, Knock.Repay);
            else
            {
                if (lifeLuck.Next(100) >= KnockOdds) return;
                bool due = Data.day - d.duesDay >= 7;
                who = due ? Neighbours.Sukru : lifeLuck.Next(Neighbours.Count);
                var comes = Neighbours.All[who].Comes;
                var kind = due ? Knock.Dues : comes[lifeLuck.Next(comes.Length)];
                // Zaten borcu olan yeniden istemez; tabağı sende olan önce onu sorar; aidat haftada bir istenir.
                if (kind == Knock.Loan && d.lent[who] > 0) kind = Knock.Help;
                if (kind == Knock.Dues && !due) kind = Knock.News;
                if ((d.plates >> who & 1) != 0) kind = Knock.Plate;
                Set(who, kind);
            }
            // Ya uyanınca ya da akşam eve dönünce denk gelsin.
            d.knockAt = lifeLuck.Next(100) < 45 ? KnockFrom + lifeLuck.Next(60) : 18 * 60 + lifeLuck.Next(240);
        }

        void Set(int who, Knock kind)
        {
            var d = Door;
            d.who = who;
            d.kind = (int)kind;
            d.line = lifeLuck.Next(1000);
            d.amount = kind switch
            {
                Knock.Loan => (int)Math.Max(200, Math.Min(8000, Data.money / 12)) / 100 * 100,
                Knock.Repay => Returned(who),
                Knock.Dues => (GoodNeighbour(who) ? HouseDues / 2 : HouseDues) + d.dues,
                Knock.Help when who == Neighbours.Hayri => 400,
                _ => 0
            };
        }

        // Öğrenci borcunu unutmaz; tamirci üçte bir ihtimalle yarısını getirir.
        int Returned(int who)
        {
            int lent = Door.lent[who];
            return who == Neighbours.Deniz ? GoodNeighbour(who) ? lent * 12 / 10 : lent : who == Neighbours.Hayri && lifeLuck.Next(3) == 0 ? lent / 2 : lent;
        }

        /// <summary>
        /// Saat ilerledikçe çağrılır. Kapı yalnız oyuncu evdeyken çalar; vakti geçse de o gün eve gelince uğranır.
        /// Açılmayan kapıdan bir süre sonra gidilir.
        /// </summary>
        /// <returns>Kapı şimdi çalmaya başladı.</returns>
        public bool TickDoor(bool atHome)
        {
            var d = Door;
            if (!Running || Seated) return false;
            if (d.planned != Data.day)
            {
                if (Follows) return false; // misafiri kurucu seçer
                PlanKnock();
            }
            if (d.ringing)
            {
                if (Data.minute < d.leaveAt) return false;
                d.ringing = false;
                d.knockAt = 0;
                return false;
            }
            if (d.knockAt <= 0 || !atHome || Data.minute < d.knockAt || Data.minute >= KnockUntil) return false;
            d.ringing = true;
            d.leaveAt = Data.minute + KnockWait;
            return true;
        }

        public bool Ringing => Door.ringing;
        public int Visitor => Door.who;
        public Knock KnockKind => (Knock)Door.kind;

        static readonly string[][] knockLines =
        {
            new[]
            {
                "Aşure pişirdim canım, tencerenin yarısı senin. Sıcak sıcak ye, tarçını da üstünde.",
                "Börek açtım, kokusu merdivene inmiş zaten. Al bakalım, tabak sonra gelir.",
                "Mercimek çorbası yaptım, bir kâse de sana ayırdım. Yüzün solmuş senin, yemiyor musun?"
            },
            new[] { "Canım benim tabak sende kalmıştı, değil mi? Acelesi yok da… gelmişken alayım dedim." },
            new[]
            {
                "Abi kusura bakma, ay sonu yine bitmedi. Bana {0} versen, eline geçer geçmez getiririm.",
                "Komşu, bir maruzatım var. {0} lazım, iki güne kalmaz getiririm. Söz."
            },
            new[] { "Sözümü unuttum sanma. Al, bu senin paran: {0}. Sağ ol, beni dar günde bırakmadın." },
            new[] { "Hayırlı günler. Aidat zamanı geldi: {0}. Merdiven ışığı bedava yanmıyor, malum." },
            new[]
            {
                "Dün gece merdivenden biri çıktı, saat kaçtı biliyor musun? Ben biliyorum, defterime yazdım.",
                "Yukarıdan takır tukur ses geliyor. Okey taşı mı yuvarlıyorsun gece yarısı, ne yapıyorsun?"
            },
            new[]
            {
                "Çay demledim, bir baktım şeker bitmiş. Bir su bardağı şekerin var mı?",
                "Kusura bakma, ampul patladı da… Bir ampulün var mı? Yarın yerine koyarım."
            },
            new[]
            {
                "Şu dolabı odanın öbür ucuna çekeceğim, tek başıma gücüm yetmiyor. Bir el atar mısın?",
                "Aşağıda bir motor söktüm, iki kişilik iş. Yarım saat tut, hakkını da veririm."
            },
            new[] { "Kapıdan geçiyordum, bir selam vereyim dedim." },
        };

        static readonly System.Globalization.NumberFormatInfo dots = new System.Globalization.NumberFormatInfo { NumberGroupSeparator = "." };

        /// <summary>Kapıdakinin söylediği.</summary>
        public string KnockLine
        {
            get
            {
                var d = Door;
                if (KnockKind == Knock.News) return Gossip();
                var lines = knockLines[d.kind];
                int pick = KnockKind is Knock.Loan or Knock.Help ? d.who == Neighbours.Hayri ? 1 : 0 : d.line % lines.Length;
                string sum = "$" + d.amount.ToString("N0", dots);
                return KnockKind == Knock.Repay && d.amount < d.lent[d.who] ? $"Komşu, hepsini denkleştiremedim. Al {sum}, gerisini helal et, olur mu?" : string.Format(lines[pick], sum);
            }
        }

        // Dedikodu işe yarar: varsa bu geceki baskını, borsadaki havayı ya da borcu haber verir.
        string Gossip() =>
            CanEnterCellar && Data.raidDay == Data.day && Data.raidMinute > 0 ? "Beylerbeyi'nde bu gece bir hareket var diyorlar. Sokakta tanımadığım arabalar gördüm. Ben söylemiş olayım, sen karışma."
            : !Free && Owed > 0 && DaysLeft <= 3 ? $"Dün kapının önünde takım elbiseli biri zillere bakıyordu. Senin alacaklı olmasın? Pazartesiye {(DaysLeft == 1 ? "bir gün" : DaysLeft + " gün")} kaldı."
            : Fame >= TitleFame[1] ? "Çarşıda senden bahsediyorlar. “Bizim apartmanda oturuyor” dedim, göğsüm kabardı."
            : "Çiçek'te yeni biri varmış, iyi oynuyormuş diyorlar. Sen misin yoksa?";

        public KnockAnswer[] KnockAnswers()
        {
            var d = Door;
            int cost = d.amount;
            return KnockKind switch
            {
                Knock.Treat => new[]
                {
                    new KnockAnswer("Ellerine sağlık, alayım", 0, 1, GoodNeighbour(d.who) ? 5 : 2),
                    new KnockAnswer("Buyur, birer çay içelim", 0, 2, GoodNeighbour(d.who) ? 5 : 2, 30),
                    new KnockAnswer("Tokum, sağ ol", 0, -1)
                },
                Knock.Plate => new[]
                {
                    new KnockAnswer("Boş gitmesin, tatlı koydum", TreatCost, 3, 1),
                    new KnockAnswer("Yıkadım, buyur", 0, 0),
                    new KnockAnswer("Kırıldı galiba…", 0, -2)
                },
                Knock.Loan => new[]
                {
                    new KnockAnswer("Al, ne zaman olursa", cost, 2, 1),
                    new KnockAnswer("Yarısını vereyim", Math.Max(100, cost / 200 * 100), 1),
                    new KnockAnswer("Bende de yok", 0, -1)
                },
                Knock.Repay => new[] { new KnockAnswer("Eyvallah, sağ ol", 0, 1), new KnockAnswer("Kalsın, sende dursun", 0, 3, 3) },
                Knock.Dues => new[] { new KnockAnswer("Buyur, makbuzu da alayım", cost, 1), new KnockAnswer("Haftaya vereyim", 0, -1) },
                Knock.Noise => new[] { new KnockAnswer("Haklısın, dikkat ederim", 0, 1), new KnockAnswer("Gir, bir çay iç", 0, 2, 0, 30), new KnockAnswer("Kendi evimde de mi?", 0, -2, 1) },
                Knock.Sugar => new[] { new KnockAnswer("Var tabii, al", 0, 1), new KnockAnswer("Paketiyle götür", 50, 2), new KnockAnswer("Bende de bitti", 0, 0) },
                Knock.Help => new[] { new KnockAnswer("Hadi gidelim", 0, 2, 1, 45), new KnockAnswer("Şimdi çıkmam lazım", 0, -1) },
                _ => new[] { new KnockAnswer("Sağ ol, haberim olsun", 0, 1, 1), new KnockAnswer("Dedikodu sevmem", 0, -1) }
            };
        }

        /// <summary>Kapıya verilen cevap. Parası yetmeyen cevap seçilemez.</summary>
        /// <returns>Komşunun son sözü; cevap verilemediyse null.</returns>
        public string AnswerKnock(int pick)
        {
            var d = Door;
            var all = KnockAnswers();
            if (!d.ringing || (uint)pick >= all.Length || all[pick].Cost > Data.money) return null;
            var a = all[pick];
            int who = d.who;
            var kind = KnockKind;
            string name = Neighbours.All[who].Name, last;
            if (a.Cost > 0)
            {
                Note("Nakit");
                Data.money -= a.Cost;
                Note(kind switch { Knock.Loan => name + ", borç", Knock.Dues => "Apartman aidatı", _ => "Komşuya ikram" });
            }
            switch (kind)
            {
                case Knock.Treat:
                    if (pick < 2) d.plates |= 1 << who;
                    last = pick == 0 ? "Afiyet olsun. Tabağı sonra alırım." : pick == 1 ? "Ne güzel demlemişsin. Aklım sende kalmayacak artık." : "Tokum diyen aç kalır canım, sen bilirsin.";
                    break;
                case Knock.Plate:
                    d.plates &= ~(1 << who);
                    last = pick == 0 ? "Aman, ne zahmet ettin! Terbiyeli çocuk belli olur." : pick == 1 ? "Pırıl pırıl olmuş, eline sağlık." : "Takımın son tabağıydı… Neyse, canın sağ olsun.";
                    break;
                case Knock.Loan:
                    if (a.Cost > 0)
                    {
                        d.lent[who] = a.Cost;
                        d.lentDay[who] = Data.day + 2 + lifeLuck.Next(3);
                    }
                    last = a.Cost > 0 ? "Allah razı olsun. Unutmam bunu." : "Canın sağ olsun, bir yerden buluruz.";
                    break;
                case Knock.Repay:
                    if (pick == 0)
                    {
                        Note("Nakit");
                        Data.money += d.amount;
                        Note(name + ", geri ödeme");
                    }
                    d.lent[who] = 0;
                    last = pick == 0 ? "Hesap tamam. Bir çayımı içersin artık." : "Gerçekten mi? Bu iyiliğini unutmam.";
                    break;
                case Knock.Dues:
                    d.duesDay = Data.day;
                    d.dues = pick == 0 ? 0 : d.amount;
                    last = pick == 0 ? "Makbuzun burada, tarih atıp imzaladım." : "Yazdım deftere. Haftaya ikisini birden alırım.";
                    break;
                case Knock.Noise: last = pick == 0 ? "Hah, anlayışlı komşu dediğin böyle olur." : pick == 1 ? "Çayın iyiymiş. Bu seferlik defteri kapattım." : "Defterime bunu da yazıyorum!"; break;
                case Knock.Sugar: last = pick == 2 ? "Neyse, bakkala inerim." : "Komşu komşunun külüne muhtaç derler. Sağ ol."; break;
                case Knock.Help:
                    if (pick == 0 && d.amount > 0)
                    {
                        Note("Nakit");
                        Data.money += d.amount;
                        Note(name + ", yardım karşılığı");
                    }
                    last = pick != 0 ? "Peki, başkasına sorayım." : d.amount > 0 ? $"Tamamdır, eline sağlık. Al şu ${d.amount}, hakkındır." : "Belin ağrımasın yavrum. Dolap tam yerini buldu.";
                    break;
                default: last = pick == 0 ? "Hadi, iyi günler." : "Ben de konuşmam zaten, gördüğümü söylerim."; break;
            }
            Please(who, a.Favour);
            if (a.Fame != 0) AddFame(a.Fame);
            if (a.Minutes > 0) Spent(a.Minutes);
            d.ringing = false;
            d.knockAt = 0;
            d.answered++;
            return last;
        }

        // ---------- İmece ----------

        /// <summary>Borç günü parası yetmeyene, hatırı yerinde olan her komşu bir kez para koyar.</summary>
        long NeighboursHelp()
        {
            long sum = 0;
            var names = new List<string>();
            for (int i = 0; i < Neighbours.Count && sum < Data.owed; i++)
            {
                if (!GoodNeighbour(i) || (Door.chipped >> i & 1) != 0) continue;
                Door.chipped |= 1 << i;
                sum += Math.Min(ChipIn, Data.owed - sum);
                names.Add(Neighbours.All[i].Name);
            }
            if (sum == 0) return 0;
            Note("Nakit");
            Data.money += sum;
            Note("Komşuların imecesi");
            Receive(names[0], names.Count == 1 ? $"Borcunu duydum, kapıdaki adama {sum:N0} verdim. Komşu ne güne duruyor?" : $"{string.Join(", ", names)}: aramızda {sum:N0} topladık, kapıdaki adama verdik. Komşu ne güne duruyor?");
            return sum;
        }

        /// <summary>Evin tamiratı Hayri Usta'nın hatırıyla ucuza gelir.</summary>
        int Mended(int id, int price) => CareerGoods.All[id].Kind == GoodsKind.Repair && GoodNeighbour(Neighbours.Hayri) ? price * 8 / 10 : price;
    }
}
