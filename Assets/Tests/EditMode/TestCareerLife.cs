using System;
using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Hikâye, komşular, işçilerin derdi ve müşteri yorumları.
    public class TestCareerLife
    {
        static CareerState With(long money, int day = 3)
        {
            var c = new CareerState();
            c.Data.money = money;
            c.Data.day = day;
            c.SeedLife(7);
            return c;
        }

        // ---------- Hikâye ----------

        static void Close(CareerState c)
        {
            Assert.IsTrue(c.StoryReady);
            Assert.IsTrue(c.CloseStory(out _, out _));
            c.Data.day++;
        }

        [Test]
        public void StoryOpensAfterTheFirstErrandAndRunsInOrder()
        {
            var c = With(50000);
            Assert.IsFalse(c.StoryOffered, "Cemal Dayı tanımadığına anlatmaz");
            c.Data.questsDone = 1;
            Assert.IsTrue(c.StoryOffered);
            Assert.IsFalse(c.StoryHit(StoryStep.AskHamdi), "iş verilmeden bitmez");
            Assert.IsTrue(c.TakeStory());
            Assert.IsFalse(c.StoryHit(StoryStep.BeatHoca), "sıradaki bölümün işi şimdiden sayılmaz");
            Assert.IsTrue(c.StoryHit(StoryStep.AskHamdi));
            long money = c.Money;
            int fame = c.Fame;
            Assert.IsTrue(c.CloseStory(out int got, out int famed));
            Assert.AreEqual(money + got, c.Money);
            Assert.AreEqual(fame + famed, c.Fame);
            Assert.IsFalse(c.StoryOffered, "yeni bölüm ertesi gün anlatılır");
            c.Data.day++;
            Assert.IsTrue(c.StoryOffered);
        }

        [Test]
        public void BeatingHocaAndWinningOkeyAtCicekFinishTheirChapters()
        {
            var c = With(50000);
            c.Data.questsDone = 1;
            c.Story.chapter = 1;
            c.TakeStory();
            c.MeetRegular(CareerRegulars.Hoca, 500, false, false);
            Assert.IsFalse(c.StoryReady, "yenilen dinlemez");
            c.MeetRegular(CareerRegulars.Hoca, 500, true, false);
            Close(c);
            c.TakeStory();
            Assert.IsTrue(c.StoryHit(StoryStep.OpenHollow));
            Close(c);
            c.TakeStory();
            c.Data.minute = 12 * 60;
            Assert.IsFalse(c.HalitThere, "Halit akşam gelir");
            c.Data.minute = CareerState.HalitFrom;
            Assert.IsTrue(c.HalitThere);
            long money = c.Money;
            Assert.IsTrue(c.PayOldBond());
            Assert.AreEqual(money - CareerState.OldBond, c.Money);
            Close(c);
            c.TakeStory();
            c.Data.minute = 12 * 60;
            Assert.IsTrue(c.Sit(RoomRules.Tavla, 500));
            c.Finish(500);
            Assert.IsFalse(c.StoryReady, "yalnız okey sayılır");
            Assert.IsTrue(c.Sit(RoomRules.Okey, 500));
            c.Finish(1000);
            Assert.IsTrue(c.StoryReady);
            Assert.AreEqual(StoryChapter.All[4].Money + CareerState.BondReward, c.StoryReward(4).money, "senedi ödeyene fazlası gelir");
            int errand = c.RewardOf(CareerQuest.Tea).money;
            Close(c);
            Assert.IsTrue(c.StoryDone);
            Assert.IsFalse(c.StoryOffered);
            Assert.AreEqual(errand * 2, c.RewardOf(CareerQuest.Tea).money);
        }

        // ---------- Komşular ----------

        [Test]
        public void NobodyKnocksOnTheFirstDayOrWhileAway()
        {
            var c = new CareerState();
            c.SeedLife(1);
            for (int m = 0; m < 900; m += 5) { c.Data.minute = 480 + m; Assert.IsFalse(c.TickDoor(true)); }
            c = With(5000);
            c.TickDoor(false);
            c.Door.knockAt = 600;
            c.Data.minute = 700;
            Assert.IsFalse(c.TickDoor(false), "evde olmayana kapı çalınmaz");
            Assert.IsTrue(c.TickDoor(true), "eve gelince uğrarlar");
            Assert.IsTrue(c.Ringing);
            c.Data.minute += CareerState.KnockWait;
            Assert.IsFalse(c.TickDoor(true));
            Assert.IsFalse(c.Ringing, "açılmayan kapıdan gidilir");
        }

        static void Ring(CareerState c, int who, Knock kind, int amount = 0)
        {
            c.TickDoor(true);
            var d = c.Door;
            (d.who, d.kind, d.amount, d.ringing, d.leaveAt) = (who, (int)kind, amount, true, c.Data.minute + 40);
        }

        [Test]
        public void EveryKnockHasALineAndAnswersThatFit()
        {
            foreach (Knock k in Enum.GetValues(typeof(Knock)))
                for (int who = 0; who < Neighbours.Count; who++)
                    for (int line = 0; line < 3; line++)
                    {
                        var c = With(5000);
                        Ring(c, who, k, 300);
                        c.Door.line = line;
                        Assert.IsNotEmpty(c.KnockLine);
                        StringAssert.DoesNotContain("{", c.KnockLine);
                        var answers = c.KnockAnswers();
                        Assert.That(answers.Length, Is.InRange(2, 3));
                        for (int i = 0; i < answers.Length; i++)
                        {
                            var d = With(5000);
                            Ring(d, who, k, 300);
                            Assert.IsNotNull(d.AnswerKnock(i), $"{k} {i}");
                            Assert.IsFalse(d.Ringing);
                            Assert.IsNull(d.AnswerKnock(i), "kapı bir kez cevaplanır");
                        }
                    }
        }

        [Test]
        public void LentMoneyComesBackAtTheDoor()
        {
            var c = With(5000);
            Ring(c, Neighbours.Deniz, Knock.Loan, 400);
            Assert.IsNotNull(c.AnswerKnock(0));
            Assert.AreEqual(4600, c.Money);
            Assert.AreEqual(400, c.Door.lent[Neighbours.Deniz]);
            c.Data.day = c.Door.lentDay[Neighbours.Deniz];
            c.Data.minute = 23 * 60;
            Assert.IsTrue(c.TickDoor(true), "borcunu getiren mutlaka uğrar");
            Assert.AreEqual(Knock.Repay, c.KnockKind);
            Assert.IsNotNull(c.AnswerKnock(0));
            Assert.AreEqual(5000, c.Money);
            Assert.AreEqual(0, c.Door.lent[Neighbours.Deniz]);
        }

        [Test]
        public void AnswerNeedsItsMoney()
        {
            var c = With(100);
            Ring(c, Neighbours.Sukru, Knock.Dues, CareerState.HouseDues);
            Assert.IsNull(c.AnswerKnock(0));
            Assert.AreEqual(100, c.Money);
            Assert.IsNotNull(c.AnswerKnock(1));
            Assert.AreEqual(CareerState.HouseDues, c.Door.dues, "ödenmeyen aidat birikir");
        }

        [Test]
        public void GoodNeighboursChipInOnDebtMorningOnce()
        {
            var c = With(CareerState.WeeklyDebt - CareerState.DailyMoney - 4000, 6);
            c.Door.favour[0] = c.Door.favour[2] = CareerState.GoodTerms;
            c.Data.minute = 26 * 60;
            var r = c.Morning();
            Assert.IsTrue(r.DebtDay);
            Assert.AreEqual(0, r.Missing);
            Assert.AreEqual(CareerPhase.Playing, r.Phase);
            Assert.AreEqual(0b101, c.Door.chipped);
            Assert.AreEqual(0, c.Money);

            var alone = With(CareerState.WeeklyDebt - CareerState.DailyMoney - 4000, 6);
            alone.Data.goods.Clear();
            Assert.Greater(alone.Morning().Missing, 0, "hatırı olmayana kimse el uzatmaz");
        }

        [Test]
        public void HayriMakesRepairsCheaper()
        {
            var c = With(5000);
            int repair = Array.FindIndex(CareerGoods.All, g => g.Kind == GoodsKind.Repair), sofa = Array.FindIndex(CareerGoods.All, g => g.Kind == GoodsKind.Furniture);
            int before = c.PriceOfGoods(repair), other = c.PriceOfGoods(sofa);
            c.Door.favour[Neighbours.Hayri] = CareerState.GoodTerms;
            Assert.AreEqual(before * 8 / 10, c.PriceOfGoods(repair));
            Assert.AreEqual(other, c.PriceOfGoods(sofa));
        }

        // ---------- İşçiler ----------

        static Venue Shop(out CareerState c, long money = 500000)
        {
            c = With(money + 250000, 8);
            c.SeedVenues(5);
            c.Data.phone.model = 1;
            var v = c.BuyVenue(VenueKind.Kiraathane, 0, 0, out var why);
            Assert.IsNotNull(v, why);
            v.SeedGossip(3);
            return v;
        }

        static WorkerData Hire(Venue v, StaffJob job, int bond = 50)
        {
            v.Seekers();
            var w = v.D.pool.First(p => p.job == (int)job);
            Assert.IsTrue(v.Hire(w, out _));
            w.bond = bond;
            return w;
        }

        [Test]
        public void EveryTroubleHasItsAnswers()
        {
            foreach (CrewTrouble k in Enum.GetValues(typeof(CrewTrouble)))
                for (int i = 0; i < 3; i++)
                {
                    var v = Shop(out var c);
                    var w = Hire(v, StaffJob.Waiter);
                    w.trouble = (int)k;
                    Assert.IsNotEmpty(Venue.TroubleLine(w));
                    var all = v.TroubleAnswers(w);
                    if (i >= all.Length) continue;
                    long money = c.Money;
                    int bond = w.bond;
                    Assert.AreEqual(all[i].Reply, v.AnswerTrouble(w, i));
                    Assert.AreEqual(money - all[i].Cost, c.Money);
                    Assert.AreEqual(bond + all[i].Bond, w.bond);
                    Assert.AreEqual(-1, w.trouble);
                    Assert.IsNull(v.AnswerTrouble(w, i));
                }
        }

        [Test]
        public void WorkerOnLeaveLeavesHisPostEmptyAndComesBack()
        {
            var v = Shop(out var c);
            Hire(v, StaffJob.Hearth);
            var w = Hire(v, StaffJob.Waiter);
            Assert.IsTrue(v.RunsAlone);
            w.trouble = (int)CrewTrouble.SickMother;
            v.AnswerTrouble(w, 0);
            Assert.IsFalse(v.RunsAlone, "garson izinde");
            Assert.AreEqual(2, v.D.staff.Count);
            c.Morning();
            Assert.IsFalse(v.RunsAlone);
            c.Morning();
            Assert.IsTrue(v.RunsAlone, "iki gün sonra döndü");
        }

        [Test]
        public void BrotherJoinsTheCrewAndUnheardTroubleHurts()
        {
            var v = Shop(out var c);
            var w = Hire(v, StaffJob.Waiter);
            w.trouble = (int)CrewTrouble.Brother;
            v.AnswerTrouble(w, 0);
            Assert.AreEqual(2, v.D.staff.Count);
            Assert.AreEqual(w.job, v.D.staff[1].job);
            Assert.AreEqual(w.name.Split(' ').Last(), v.D.staff[1].name.Split(' ').Last());
            v.Fire(v.D.staff[1]);
            w.trouble = (int)CrewTrouble.Rent;
            w.troubleDay = c.Data.day;
            int bond = w.bond;
            c.Morning();
            Assert.Greater(w.bond, bond - 5);
            c.Morning();
            Assert.Less(w.bond, bond - 5, "iki gün dinlenmeyen içine atar");
        }

        [Test]
        public void LoyalWorkerStaysUnpaidOthersLeave()
        {
            var v = Shop(out var c);
            var loyal = Hire(v, StaffJob.Waiter, 90);
            var other = Hire(v, StaffJob.Hearth);
            c.Data.day++;
            c.Data.money = 0;
            loyal.wage = other.wage = CareerState.DailyMoney + 5000;
            c.Morning();
            CollectionAssert.Contains(v.D.staff, loyal);
            CollectionAssert.DoesNotContain(v.D.staff, other);
        }

        // ---------- Yorumlar ----------

        [Test]
        public void ReviewsArriveWithTheCrowdAndMoveIt()
        {
            var v = Shop(out var c);
            Assert.AreEqual(1, v.ReviewDraw, 1e-4, "yorumsuz dükkânın kalabalığı değişmez");
            Hire(v, StaffJob.Hearth);
            Hire(v, StaffJob.Waiter);
            c.Data.minute = 8 * 60;
            Assert.IsTrue(v.Flip(out var why), why);
            for (int i = 0; i < v.D.stock.Length; i++) v.D.stock[i] = 300;
            v.Run(c.Data.day * 1440f + CareerState.CloseMinute);
            Assert.That(v.Reviews.Count, Is.InRange(2, Venue.MaxReviews));
            foreach (var r in v.Reviews)
            {
                Assert.That(r.stars, Is.InRange(1, 5));
                Assert.IsNotEmpty(v.ReviewText(r));
                StringAssert.DoesNotContain("{", v.ReviewText(r));
            }
            foreach (var r in v.D.reviews) r.stars = 5;
            Assert.Greater(v.ReviewDraw, 1);
            foreach (var r in v.D.reviews) r.stars = 1;
            Assert.Less(v.ReviewDraw, 1);
        }

        [Test]
        public void EachReviewIsAnsweredOnce()
        {
            var v = Shop(out var c);
            ReviewData Add(int stars) { var r = new ReviewData { who = "Ayşe K.", stars = stars, first = stars, cause = (int)ReviewCause.Slow, item = VenueMenu.Tea }; v.D.reviews.Add(r); return r; }
            var bad = Add(1);
            Assert.IsFalse(v.AnswerReview(bad, ReviewReply.Thank, out _));
            long money = c.Money;
            Assert.IsTrue(v.AnswerReview(bad, ReviewReply.Treat, out _));
            Assert.AreEqual(3, bad.stars);
            Assert.AreEqual(money - Venue.ReviewTreat, c.Money);
            Assert.IsFalse(v.AnswerReview(bad, ReviewReply.Scold, out _));
            Assert.IsNotEmpty(bad.reply);
            Assert.IsFalse(v.AnswerReview(Add(5), ReviewReply.Sorry, out _));
            Assert.IsTrue(v.AnswerReview(Add(5), ReviewReply.Thank, out _));
            var angry = Add(2);
            Assert.IsTrue(v.AnswerReview(angry, ReviewReply.Scold, out _));
            Assert.That(angry.stars, Is.LessThanOrEqualTo(2));
        }
    }
}
