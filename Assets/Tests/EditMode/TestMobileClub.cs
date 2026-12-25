using System.Linq;
using NUnit.Framework;
using Okey.Core.Mobile;

namespace Okey.Tests
{
    /// <summary>Uygulama kulübü: günlük görevler, sandık, haftalık turnuva, kazanç tekrarı, son oynananlar.</summary>
    public class TestMobileClub
    {
        static MobileWallet Fresh(int day = 0, long balance = 100000)
        {
            var w = new MobileWallet(new WalletData { balance = balance });
            w.NewDay(day);
            return w;
        }

        [Test]
        public void EveryDayBringsThreeDifferentTasksThatCanBeFinished()
        {
            for (int day = 0; day < 400; day++)
            {
                var tasks = MobileWallet.DayTasks(day);
                Assert.That(tasks.Count, Is.EqualTo(MobileWallet.TaskCount));
                Assert.That(tasks.Select(t => t.kind).Distinct().Count(), Is.EqualTo(MobileWallet.TaskCount), "aynı görev iki kez gelmez");
                Assert.That(tasks.All(t => t.goal > 0 && t.done == 0));
                foreach (var t in tasks.Where(t => t.kind == (int)TaskKind.Named)) Assert.That(SlotLibrary.Has(t.game));
                var again = MobileWallet.DayTasks(day);
                Assert.That(again.Select(t => (t.kind, t.goal, t.game)), Is.EqualTo(tasks.Select(t => (t.kind, t.goal, t.game))), "gün aynıysa görev aynı");
            }
        }

        [Test]
        public void PlayingFinishesTheTasksAndOpensOneChestADay([Values(0, 1, 2, 5, 9)] int day)
        {
            var w = Fresh(day);
            var luck = new Luck(7);
            Assert.That(w.ChestReady, Is.False);
            Assert.That(w.OpenChest(luck, out long none), Is.EqualTo(-1));
            Assert.That(none, Is.Zero);
            // Yirmi tur boyunca bütün oyunlar gezilir; her tur bahsin on katını kazanır.
            for (int i = 0; i < 20; i++) for (int g = 0; g < MobileWallet.Games; g++) { Assert.That(w.Bet(g, 100, 1)); w.Win(g, 1000, 1000); }
            Assert.That(w.TasksDone, Is.EqualTo(MobileWallet.TaskCount));
            Assert.That(w.ChestReady);
            long before = w.Cents;
            int step = w.OpenChest(luck, out long prize);
            Assert.That(step, Is.InRange(0, MobileWallet.ChestPrizes.Length - 1));
            Assert.That(prize, Is.EqualTo(w.ChestPrize(step)));
            Assert.That(w.Cents, Is.EqualTo(before + prize * 100));
            Assert.That(w.OpenChest(luck, out _), Is.EqualTo(-1), "günde bir sandık");
            w.NewDay(day + 1);
            Assert.That((w.TasksDone, w.ChestReady, w.Club.chest), Is.EqualTo((0, false, false)), "sabah görevler yenilenir");
        }

        [Test]
        public void TournamentPaysTheFirstTenWhenTheWeekEnds()
        {
            var w = Fresh();
            w.Win(0, 100000000, 100000000);
            Assert.That(w.Club.points, Is.EqualTo(MobileWallet.CupPointMost), "tek turun puanı sınırlı");
            for (int i = 0; i < 20; i++) w.Win(0, 100, 50000);
            Assert.That(w.CupRank, Is.EqualTo(1));
            Assert.That(w.CupTable().Count(r => r.Mine), Is.EqualTo(1));
            w.NewDay(6);
            Assert.That(w.Club.prize, Is.Zero, "hafta bitmeden ödül yok");
            w.NewDay(7);
            Assert.That((w.Club.lastRank, w.Club.prize, w.Club.points), Is.EqualTo((1, (long)MobileWallet.CupPrizes[0], 0L)));
            long before = w.Cents;
            Assert.That(w.TakeCup(), Is.EqualTo(MobileWallet.CupPrizes[0]));
            Assert.That(w.Cents, Is.EqualTo(before + MobileWallet.CupPrizes[0] * 100L));
            Assert.That(w.TakeCup(), Is.Zero, "ödül bir kez alınır");
            w.NewDay(14);
            Assert.That((w.Club.lastRank, w.Club.prize), Is.EqualTo((0, 0L)), "oynamayan sıralamaya girmez");
        }

        [Test]
        public void RivalsOnlyMoveForwardAndCanBeBeaten()
        {
            for (int week = 0; week < 60; week++)
            {
                long[] last = null;
                for (int day = 0; day < 7; day++)
                {
                    var w = Fresh(week * 7 + day);
                    var points = w.CupTable().Select(r => r.Points).ToArray();
                    Assert.That(points.Length, Is.EqualTo(MobileWallet.CupRivals));
                    Assert.That(points, Is.Ordered.Descending);
                    Assert.That(w.CupTable().Select(r => r.Who).Distinct().Count(), Is.EqualTo(points.Length), "tabloda aynı ad iki kez geçmez");
                    if (last != null) for (int i = 0; i < points.Length; i++) Assert.That(points[i], Is.GreaterThanOrEqualTo(last[i]));
                    last = points;
                }
                Assert.That(last[MobileWallet.CupPaid - 1], Is.LessThan(40000), "ilk ona girmek 400 puandan azına yeter");
            }
        }

        [Test]
        public void ReplayRebuildsTheSameRound()
        {
            var w = Fresh();
            var luck = new Luck(99);
            int kept = 0;
            foreach (int id in SlotLibrary.Ids)
                for (int i = 0; i < 40; i++)
                {
                    ulong seed = luck.Seed();
                    var buy = (BuyKind)(i % 4);
                    var round = SlotLibrary.Get(id).Play(new Luck(seed), buy);
                    var record = new WinReplay { game = id, bet = 10, buy = (int)buy, seed = unchecked((long)seed), pay = round.Pay };
                    var again = MobileWallet.Rebuild(record);
                    Assert.That(again, Is.Not.Null);
                    Assert.That(again.Spins.Count, Is.EqualTo(round.Spins.Count));
                    for (int s = 0; s < round.Spins.Count; s++) Assert.That(again.Spins[s].Frames.Select(f => f.Pay), Is.EqualTo(round.Spins[s].Frames.Select(f => f.Pay)));
                    record.pay++;
                    Assert.That(MobileWallet.Rebuild(record), Is.Null, "ayarı değişen oyunun kaydı oynatılmaz");
                    w.Remember(id, 10, buy, seed, round.Pay);
                    if (round.Pay >= 1000) kept++;
                }
            Assert.That(kept, Is.GreaterThan(MobileWallet.ReplayMost));
            Assert.That(w.Club.replays.Count, Is.EqualTo(MobileWallet.ReplayMost));
            Assert.That(w.Club.replays.Select(r => r.Prize), Is.Ordered.Descending);
            Assert.That(w.Club.replays.All(r => MobileWallet.Rebuild(r) != null));
        }

        [Test]
        public void RecentGamesComeNewestFirstWithoutRepeats()
        {
            var w = Fresh();
            foreach (int g in new[] { 3, 5, 3, 8, 9, 10, 11, 12, 5 }) w.Bet(g, 100, 1);
            Assert.That(w.Club.recent, Is.EqualTo(new[] { 5, 12, 11, 10, 9, 8 }));
        }

        [Test]
        public void OldSavesGetAClub()
        {
            var w = new MobileWallet(new WalletData { club = null, day = 12, balance = 50 });
            w.NewDay(12);
            Assert.That(w.Club.tasks.Count, Is.EqualTo(MobileWallet.TaskCount), "aynı gün yüklenen eski kayda da görev gelir");
        }
    }
}
