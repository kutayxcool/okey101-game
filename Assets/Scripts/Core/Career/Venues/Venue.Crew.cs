using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    public enum CrewTrouble { SickMother, Wedding, Rent, Course, Heartache, Brother, Insult, Till }

    /// <summary>Bir derde verilebilecek karşılık.</summary>
    public readonly struct CrewAnswer
    {
        public readonly string Label, Reply;
        public readonly int Cost, Bond, Leave;             // cepten çıkan, bağlılığa etkisi, işe gelmeyeceği gün
        public CrewAnswer(string label, int cost, int bond, int leave, string reply) { Label = label; Cost = cost; Bond = bond; Leave = leave; Reply = reply; }
    }

    // Çalışanların derdi ve bağlılığı. Bağlı işçi hızlı çalışır, parasız kalınca da bırakıp gitmez; dinlenmeyen küser.
    public sealed partial class Venue
    {
        public const int LoyalBond = 75, HurtBond = 12, TroubleDays = 2;
        const int WorryOdds = 34;

        // Müşteri akışının zarını bozmasın diye dertlerin ve yorumların kendi şansı vardır.
        Random gossip;
        Random Gossip => gossip ??= new Random(D.boughtDay * 397 + D.kind * 31 + S.Data.day * 7919 + D.shop);
        public void SeedGossip(int seed) => gossip = new Random(seed);

        bool Away(WorkerData w) => w.backDay > S.Data.day;

        // İzindeki işçi salonda görünmez, işi de boş kalır.
        void SyncCrew()
        {
            crew.RemoveAll(w =>
            {
                if (D.staff.Contains(w.Data) && !Away(w.Data)) return false;
                Drop(w);
                return true;
            });
            foreach (var w in D.staff)
                if (!Away(w) && !crew.Exists(c => c.Data == w)) crew.Add(new Worker(w));
        }

        /// <summary>Bağlılığın işe etkisi: küs işçi yavaşlar, gönülden bağlı olan hızlanır; derdi olan dalgındır.</summary>
        static float Heart(WorkerData w) => 1 + (w.bond - 50) * .002f - (w.trouble >= 0 ? .12f : 0);

        public WorkerData Worried() { foreach (var w in D.staff) if (w.trouble >= 0) return w; return null; }

        void Bind(WorkerData w, int by) => w.bond = Math.Max(0, Math.Min(100, w.bond + by));

        void CrewMorning(DayBook book)
        {
            for (int i = D.staff.Count - 1; i >= 0; i--)
            {
                var w = D.staff[i];
                if (w.since == S.Data.day) continue;
                if (w.bond < 60) Bind(w, 1);
                if (w.trouble >= 0 && S.Data.day >= w.troubleDay + TroubleDays)
                {
                    w.trouble = -1;
                    Bind(w, -14);
                    book.notes.Add($"{w.name} derdini anlatamadı, içine attı.");
                }
                if (w.bond >= HurtBond) continue;
                book.notes.Add($"{w.name} kırgındı, önlüğünü bırakıp gitti.");
                Fire(w);
            }
            SyncCrew();
            if (Worried() != null || D.staff.Count == 0 || Gossip.Next(100) >= WorryOdds) return;
            var who = D.staff[Gossip.Next(D.staff.Count)];
            if (S.Data.day - who.since < 2 || Away(who)) return;
            int kind = Gossip.Next(8);
            if (kind == who.lastTrouble) kind = (kind + 1) % 8;
            if (kind == (int)CrewTrouble.Brother && D.staff.Count >= MaxStaff) kind = (int)CrewTrouble.Rent;
            Worry(who, (CrewTrouble)kind);
        }

        /// <summary>İşçinin bir derdi olur ve patrona haber verir.</summary>
        internal void Worry(WorkerData who, CrewTrouble kind)
        {
            who.trouble = who.lastTrouble = (int)kind;
            who.troubleDay = S.Data.day;
            S.Receive(who.name, "Patron, iki dakikan var mı? Bir derdim var, seninle konuşmak istiyorum.");
        }

        static readonly string[] crewLines =
        {
            "Annem hastaneye yatmış patron. Köy uzak, yol da para. İzin versen bir gidip görsem…",
            "Pazar günü evleniyoruz patron! Düğün mahallede, sen de baş köşedesin tabii.",
            "Ev sahibi kirayı birden artırdı. Bu ay denkleştiremiyorum, uykularım kaçıyor.",
            "Akşamları bir ustalık kursu var, çok istiyorum. Ama hem parası hem saati bana uymuyor.",
            "Nişan attık patron. Aklım başımda değil, dün iki masanın siparişini karıştırdım.",
            "Kardeşim memleketten geldi, eli işe benden yatkın. Yanımızda bir iş olur mu?",
            "Dün bir müşteri herkesin içinde bana bağırdı. Haklı olsa susarım, haklı değildi.",
            "Yüzüne bakamıyorum patron. Kasadan borç aldım, yerine koyacaktım, koyamadım."
        };
        public static string TroubleLine(WorkerData w) => crewLines[w.trouble];

        public CrewAnswer[] TroubleAnswers(WorkerData w) => (CrewTrouble)w.trouble switch
        {
            CrewTrouble.SickMother => new[]
            {
                new CrewAnswer("İki gün izin, yol parası benden", 600, 26, 2, "Allah razı olsun patron. Bunu ömrümce unutmam."),
                new CrewAnswer("Bir gün git gel", 0, 10, 1, "O da olur, sağ ol. Yarından sonra buradayım."),
                new CrewAnswer("Dükkân boş kalır, olmaz", 0, -24, 0, "Peki patron. Sen bilirsin.")
            },
            CrewTrouble.Wedding => new[]
            {
                new CrewAnswer("Çeyrek altın takarım", 2000, 26, 1, "Patron, sen bizim büyüğümüzsün. İlk oyunda karşımdasın!"),
                new CrewAnswer("Gelirim, bir gün de izinlisin", 0, 12, 1, "Gelmen yeter. Halayın başı senin."),
                new CrewAnswer("Hayırlı olsun, işin aksamasın", 0, -8, 0, "Aksamaz patron… Sağ ol.")
            },
            CrewTrouble.Rent => new[]
            {
                new CrewAnswer("Şu avansı al, geri isteme", w.wage * 3, 24, 0, "Bu gece ilk defa rahat uyuyacağım. Sağ ol patron."),
                new CrewAnswer("Yevmiyeni onda bir artırıyorum", 0, 18, 0, "Hak etmek için elimden geleni yaparım."),
                new CrewAnswer("Bu ay ben de sıkışığım", 0, -12, 0, "Anlıyorum. Bir çaresine bakarız.")
            },
            CrewTrouble.Course => new[]
            {
                new CrewAnswer("Kursun parası benden", 1800, 18, 0, "Göreceksin, öğrendiğimi ilk burada kullanacağım."),
                new CrewAnswer("Bugün erken çık, git yazıl", 0, 8, 1, "Taksit yaparım artık. Sağ ol patron."),
                new CrewAnswer("Ustalık iş başında öğrenilir", 0, -10, 0, "Olsun, bir sormak istedim.")
            },
            CrewTrouble.Heartache => new[]
            {
                new CrewAnswer("Otur, anlat. Çaylar benden", 50, 18, 0, "Anlatınca hafifledi vallahi. Hadi, masalar bekliyor."),
                new CrewAnswer("Yarın gelme, kafanı topla", 0, 9, 1, "Deniz kenarında bir yürürüm. Sağ ol."),
                new CrewAnswer("Geçer, işine bak", 0, -8, 0, "Geçer tabii… geçer.")
            },
            CrewTrouble.Brother => new[]
            {
                new CrewAnswer("Gelsin, yarın başlasın", 0, 20, 0, "Yüzünü kara çıkarmaz patron, kefilim."),
                new CrewAnswer("Şimdilik yer yok", 0, -3, 0, "Canın sağ olsun. Aklında olsun yeter.")
            },
            CrewTrouble.Insult => new[]
            {
                new CrewAnswer("Senin arkandayım, gelirse konuşurum", 0, 20, 0, "Bunu duymak yetti patron."),
                new CrewAnswer("Müşteri her zaman haklıdır", 0, -20, 0, "Demek öyle. Tamam.")
            },
            _ => new[]
            {
                new CrewAnswer("Söylemen yeter, kapandı bu iş", 500, 26, 0, "Bir daha asla. Söz veriyorum patron."),
                new CrewAnswer("Yevmiyenden azar azar keserim", 0, -4, 0, "Hakkın var. Kabul."),
                new CrewAnswer("Önlüğünü bırak", 0, 0, 0, "Haklısın. Hakkını helal et.")
            }
        };

        /// <summary>Derde verilen karşılık; parası yetmeyen karşılık verilemez.</summary>
        /// <returns>İşçinin cevabı ya da null.</returns>
        public string AnswerTrouble(WorkerData w, int pick)
        {
            if (w.trouble < 0 || !D.staff.Contains(w)) return null;
            var all = TroubleAnswers(w);
            if ((uint)pick >= all.Length || all[pick].Cost > S.Data.money) return null;
            var a = all[pick];
            var kind = (CrewTrouble)w.trouble;
            if (a.Cost > 0) Spend(a.Cost, w.name + " için");
            w.trouble = -1;
            Bind(w, a.Bond);
            if (a.Leave > 0) w.backDay = S.Data.day + a.Leave;
            switch (kind)
            {
                case CrewTrouble.Rent when pick == 1: w.wage = (w.wage * 11 / 10 + 5) / 10 * 10; break;
                case CrewTrouble.Course when pick == 0:
                    if (w.speed < VenueStaff.MaxSkill) w.speed++; else if (w.smile < VenueStaff.MaxSkill) w.smile++;
                    break;
                case CrewTrouble.Brother when pick == 0:
                    if (D.staff.Count >= MaxStaff) break;
                    var kin = Seeker((StaffJob)w.job, Gossip);
                    kin.name = VenueStaff.Names[Gossip.Next(VenueStaff.Names.Length)] + " " + w.name.Substring(w.name.LastIndexOf(' ') + 1);
                    if (kin.name == w.name || D.staff.Exists(o => o.name == kin.name)) kin.name = "Küçük " + w.name;
                    kin.speed = Math.Min(VenueStaff.MaxSkill, Math.Max(3, kin.speed));
                    kin.wage = WageFor((StaffJob)kin.job, kin.speed, kin.smile);
                    kin.bond = 60;
                    kin.since = S.Data.day;
                    D.staff.Add(kin);
                    break;
                case CrewTrouble.Insult: D.rating = Math.Max(0, Math.Min(100, D.rating + (pick == 0 ? -.5f : .5f))); break;
                case CrewTrouble.Till:
                    if (pick == 1) w.wage = Math.Max(100, w.wage * 95 / 100 / 10 * 10);
                    if (pick == 2) Fire(w);
                    break;
            }
            SyncCrew();
            return a.Reply;
        }

        public static string BondName(int bond) => bond >= LoyalBond ? "Gönülden bağlı" : bond >= 50 ? "Memnun" : bond >= 30 ? "Mesafeli" : "Kırgın";
    }
}
