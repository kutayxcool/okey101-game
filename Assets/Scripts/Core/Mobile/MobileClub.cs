using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    /// <summary>Günlük görevin türü (kayda sayı olarak yazılır, sıra değişmez).</summary>
    public enum TaskKind { Rounds, Wins, Factor, Games, Named, Quick, Total }

    [Serializable]
    public sealed class DayTask
    {
        public int kind, goal, done, game = -1;
        public List<int> seen = new List<int>();          // farklı oyun görevinde oynananlar
        public bool Full => done >= goal;
    }

    /// <summary>Yeniden izlenebilen kazanç: tohum aynı turu birebir kurar.</summary>
    [Serializable]
    public sealed class WinReplay
    {
        public int game, bet, buy, day, choice;            // choice: seçmeli oyunda oyuncunun istediği paket
        public long seed, pay;                             // pay: bahsin yüzde biri; oyunun ayarı değiştiyse tutmaz
        public long Prize => pay * bet;
    }

    [Serializable]
    public sealed class ClubData
    {
        public int day = -1;
        public List<DayTask> tasks = new List<DayTask>();
        public bool chest;                                 // bugünün sandığı açıldı
        public WinReplay open = new WinReplay();           // paket seçimi bekleyen tur; bahsi 0 ise yoktur
        public int nights;                                 // Gece Konağı'nda girilen bonus sayısı
        public int week = -1;
        public long points;                                // bu haftanın turnuva puanı (yüzde bir)
        public int lastRank;                               // geçen haftanın sırası, 0: katılmadı
        public long prize;                                 // alınmayı bekleyen turnuva ödülü
        public List<int> recent = new List<int>();         // son oynananlar, en yeni önde
        public List<WinReplay> replays = new List<WinReplay>();
    }

    /// <summary>Turnuva tablosunun satırı.</summary>
    public readonly struct CupRow
    {
        public readonly string Who;
        public readonly long Points;                       // yüzde bir
        public readonly bool Mine;
        public CupRow(string who, long points, bool mine) { Who = who; Points = points; Mine = mine; }
    }

    // Mobil kumarın kulübü: günlük görevler ve sandık, haftalık turnuva, kazanç tekrarı, son oynananlar.
    public sealed partial class MobileWallet
    {
        public const int TaskCount = 3, RecentMost = 6, ReplayMost = 6, CupRivals = 24, CupPaid = 10;
        public const int CupPointMost = 50000;             // tek turdan en çok 500 puan
        public static readonly int[] ChestPrizes = { 150, 300, 600, 1500, 5000 };
        static readonly Odds chestOdds = new Odds(36, 32, 20, 9, 3);
        public static readonly int[] CupPrizes = { 5000, 2500, 1500, 1000, 1000, 500, 500, 500, 500, 500 };

        public ClubData Club => Data.club;
        static bool Live(int game) => game is 22 or 23;

        void ClubDay(int day)
        {
            var c = Data.club;
            if (c.day == day) return;
            c.day = day;
            c.chest = false;
            c.tasks = DayTasks(day);
            int week = day / 7;
            if (c.week == week) return;
            // Hafta bitti: tablo son haliyle okunur, ödül beklemeye alınır.
            if (c.week >= 0 && c.points > 0)
            {
                c.lastRank = Rank(Table(c.week, 6, c.points));
                if (c.lastRank <= CupPaid) c.prize += CupPrizes[c.lastRank - 1];
            }
            else c.lastRank = 0;
            c.week = week;
            c.points = 0;
        }

        /// <summary>O günün üç görevi. Bahsin büyüklüğü hiçbirinde önemli değildir.</summary>
        public static List<DayTask> DayTasks(int day)
        {
            var luck = new Luck((ulong)(day + 401) * 15485863);
            var kinds = new[] { TaskKind.Rounds, TaskKind.Wins, TaskKind.Factor, TaskKind.Games, TaskKind.Named, TaskKind.Quick, TaskKind.Total };
            luck.Shuffle(kinds);
            var list = new List<DayTask>();
            for (int i = 0; i < TaskCount; i++)
            {
                int pick = luck.Next(3);
                var t = new DayTask { kind = (int)kinds[i] };
                t.goal = kinds[i] switch
                {
                    TaskKind.Rounds => new[] { 25, 40, 60 }[pick], TaskKind.Wins => new[] { 8, 12, 18 }[pick], TaskKind.Factor => new[] { 5, 8, 10 }[pick],
                    TaskKind.Games => 3 + pick, TaskKind.Named => new[] { 10, 15, 20 }[pick], TaskKind.Quick => new[] { 6, 8, 12 }[pick], _ => new[] { 20, 35, 50 }[pick]
                };
                if (kinds[i] == TaskKind.Named) t.game = SlotLibrary.Ids[luck.Next(SlotLibrary.Ids.Length)];
                if (kinds[i] == TaskKind.Factor || kinds[i] == TaskKind.Total) t.goal *= 100; // yüzde bir kat
                list.Add(t);
            }
            return list;
        }

        // Bir tur başladı.
        void ClubBet(int game)
        {
            var c = Data.club;
            c.recent.Remove(game);
            c.recent.Insert(0, game);
            if (c.recent.Count > RecentMost) c.recent.RemoveAt(RecentMost);
            foreach (var t in c.tasks)
            {
                if (t.Full) continue;
                switch ((TaskKind)t.kind)
                {
                    case TaskKind.Rounds: t.done++; break;
                    case TaskKind.Named: if (game == t.game) t.done++; break;
                    case TaskKind.Quick: if (!SlotLibrary.Has(game) && !Live(game)) t.done++; break;
                    case TaskKind.Games: if (!t.seen.Contains(game)) { t.seen.Add(game); t.done++; } break;
                }
            }
        }

        // Bir tur kazandı. factor: bahsin yüzde bir katı.
        void ClubWin(int factor)
        {
            var c = Data.club;
            c.points += Math.Min(factor, CupPointMost);
            foreach (var t in c.tasks)
            {
                if (t.Full) continue;
                switch ((TaskKind)t.kind)
                {
                    case TaskKind.Wins: if (factor >= 100) t.done++; break;
                    case TaskKind.Factor: t.done = Math.Max(t.done, Math.Min(factor, t.goal)); break;
                    case TaskKind.Total: t.done = Math.Min(t.goal, t.done + factor); break;
                }
            }
        }

        public int TasksDone { get { int n = 0; foreach (var t in Data.club.tasks) if (t.Full) n++; return n; } }
        public bool ChestReady => !Data.club.chest && Data.club.tasks.Count == TaskCount && TasksDone == TaskCount;
        public long ChestPrize(int step) => ChestPrizes[step] * (long)WheelBoost[Level] / 100;

        /// <summary>Üç görev bitince açılan sandık. Çıkan basamağı verir, ödülü hesaba yatırır.</summary>
        public int OpenChest(Luck luck, out long prize)
        {
            prize = 0;
            if (!ChestReady) return -1;
            Data.club.chest = true;
            int step = chestOdds.Pick(luck);
            prize = ChestPrize(step);
            Move(prize * 100);
            return step;
        }

        // ---------- Haftalık turnuva ----------

        /// <summary>Haftanın kaçıncı günü (0-6).</summary>
        public int CupDay => Math.Max(0, Data.club.day) % 7;
        public List<CupRow> CupTable() => Table(Math.Max(0, Data.club.week), CupDay, Data.club.points);
        public int CupRank => Rank(CupTable());

        static int Rank(List<CupRow> table) { for (int i = 0; i < table.Count; i++) if (table[i].Mine) return i + 1; return table.Count + 1; }

        // Kurgu rakiplerin hafta sonu puanı baştan bellidir; gün geçtikçe kendi hızlarıyla ona yürürler.
        static List<CupRow> Table(int week, int day, long mine)
        {
            var luck = new Luck((ulong)(week + 77) * 32452843);
            var list = new List<CupRow>();
            int first = luck.Next(names.Length);
            for (int i = 0; i < CupRivals; i++)
            {
                double end = 9000 * Math.Pow(1 - luck.Unit() * .985, -.80);  // 90 ile 2.600 puan arası, çoğu düşük
                double pace = .6 + luck.Unit() * 1.1, part = Math.Pow((day + 1) / 7.0, pace);
                list.Add(new CupRow(Rival(first + i, i < names.Length), (long)(end * part), false));
            }
            if (mine > 0) list.Add(new CupRow("Sen", mine, true));
            list.Sort((a, b) => b.Points != a.Points ? b.Points.CompareTo(a.Points) : b.Mine.CompareTo(a.Mine));
            return list;
        }

        // Adlar bitince aynı ad başka yerinden gizlenir: tabloda iki kişi aynı görünmez.
        static string Rival(int i, bool plain)
        {
            string who = names[i % names.Length];
            return plain ? who.Substring(0, 3) + "***" + who.Substring(who.Length - 2) : who.Substring(0, 2) + "***" + who.Substring(who.Length - 3);
        }

        public long TakeCup()
        {
            long prize = Data.club.prize;
            Data.club.prize = 0;
            if (prize > 0) Move(prize * 100);
            return prize;
        }

        // ---------- Kazanç tekrarı ----------

        /// <summary>Kazancın tohumunu saklar; en büyük altı kazanç tutulur. Bahsin on katının altı saklanmaz.</summary>
        public void Remember(int game, int bet, BuyKind buy, ulong seed, long pay, int choice = 0)
        {
            if (pay < 1000) return;
            var list = Data.club.replays;
            list.Add(new WinReplay { game = game, bet = bet, buy = (int)buy, seed = unchecked((long)seed), pay = pay, day = Data.day, choice = choice });
            list.Sort((a, b) => b.Prize.CompareTo(a.Prize));
            if (list.Count > ReplayMost) list.RemoveAt(ReplayMost);
        }

        /// <summary>Saklanan turu yeniden kurar; oyunun ayarı o günden beri değiştiyse null.</summary>
        public static SlotRound Rebuild(WinReplay r)
        {
            if (!SlotLibrary.Has(r.game)) return null;
            var round = SlotLibrary.Get(r.game).Play(new Luck(unchecked((ulong)r.seed)), (BuyKind)r.buy, false, r.choice);
            return round.Pay == r.pay ? round : null;
        }

        // ---------- Seçim bekleyen tur ----------

        /// <summary>Bonusu gelen seçmeli tur, oyuncu paketini seçene kadar hesapta açık durur: oyun kapansa da kaybolmaz.</summary>
        public void Hold(int game, int bet, BuyKind buy, ulong seed) =>
            Data.club.open = new WinReplay { game = game, bet = bet, buy = (int)buy, seed = unchecked((long)seed), day = Data.day };

        /// <summary>Paket seçilebilir mi? Gece Konağı'nın ev sahipleri bonusa girdikçe açılır.</summary>
        public bool PackOpen(int game, int pack) => pack >= 0 && pack < SlotLibrary.Get(game).Choices && (SlotLibrary.Get(game) is not ManorSlot || Data.club.nights >= ManorSlot.OpensAt[pack]);

        /// <summary>Açık turu seçilen paketle bitirir ve öder; açık tur yoksa null.</summary>
        public SlotRound Settle(int choice)
        {
            var o = Data.club.open;
            if (o == null || o.bet <= 0) return null;
            Data.club.open = new WinReplay();
            if (!SlotLibrary.Has(o.game)) return null;
            if (!PackOpen(o.game, choice)) choice = 0;
            var g = SlotLibrary.Get(o.game);
            ulong seed = unchecked((ulong)o.seed);
            var round = g.Play(new Luck(seed), (BuyKind)o.buy, false, choice);
            if (g is ManorSlot) Data.club.nights++;
            Remember(o.game, o.bet, (BuyKind)o.buy, seed, round.Pay, choice);
            Win(o.game, round.Prize(o.bet), (int)round.Pay);
            return round;
        }
    }
}
