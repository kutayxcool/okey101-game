using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Rakip patron, şehir şampiyonası ve nezarethane gecesi.
    public class TestCareerRival
    {
        static CareerState With(long money, int day = 3)
        {
            var c = new CareerState();
            c.Data.money = money;
            c.Data.day = day;
            c.Data.phase = (int)CareerPhase.Free;
            c.SeedLife(7);
            return c;
        }

        // ---------- Nezarethane ----------

        static CareerState Jailed(int fine = 8000, long money = 20000)
        {
            var c = With(money);
            c.Data.minute = 25 * 60;
            c.Arrest(fine);
            return c;
        }

        [Test]
        public void ArrestPutsThePlayerInTheCellUntilMorning()
        {
            var c = Jailed();
            Assert.IsTrue(c.InCell);
            Assert.AreEqual(25 * 60 + 30, c.Data.minute);
            Assert.IsFalse(c.Ride(CareerPlace.Home), "koğuştan otobüse binilmez");
            Assert.IsFalse(c.Cab(CareerPlace.Home));
            c.Morning(true);
            Assert.AreEqual(CareerPlace.Home, c.Place, "sabah evinde uyanır");
            Assert.IsFalse(c.SitBout(Bout.Cell));
            Assert.IsFalse(c.Ride(CareerPlace.Cell), "kendi isteğiyle gidilmez");
        }

        [Test]
        public void FirstCellWinReturnsHalfTheFineAndTheSecondGivesATip()
        {
            var c = Jailed(8000);
            long money = c.Money;
            int fame = c.Fame;
            Assert.IsTrue(c.CellHalf);
            Assert.IsTrue(c.SitBout(Bout.Cell));
            Assert.AreEqual(money - CareerState.CupToken, c.Money);
            c.Finish(-10);
            Assert.AreEqual(money, c.Money, "jeton geri döner");
            Assert.IsTrue(c.CellHalf);
            c.SitBout(Bout.Cell);
            Assert.AreEqual(CareerState.CellFame, c.Finish(30));
            Assert.AreEqual(money + 4000, c.Money);
            Assert.AreEqual(fame + CareerState.CellFame, c.Fame);
            Assert.IsFalse(c.CellHalf);
            float calm = c.EscapeFactor;
            c.SitBout(Bout.Cell);
            c.Finish(30);
            Assert.AreEqual(money + 4000, c.Money, "ceza bir kez paylaşılır");
            Assert.Greater(c.EscapeFactor, calm);
            c.RaidOver(false);
            Assert.AreEqual(calm, c.EscapeFactor, .001f, "tüyo bir baskınlıktır");
        }

        [Test]
        public void CellTableClosesBeforeMorningAndLeavingCostsNoFame()
        {
            var c = Jailed();
            int fame = c.Fame, matches = 0;
            while (c.SitBout(Bout.Cell)) { c.Forfeit(); matches++; }
            Assert.That(matches, Is.InRange(3, 12));
            Assert.Less(c.Data.minute, CareerState.DayEnd);
            Assert.AreEqual(fame, c.Fame);
            Assert.IsFalse(c.CanSitBout(Bout.Cell, out string why));
            Assert.IsNotEmpty(why);
        }

        [Test]
        public void BailBuysTheWayHome()
        {
            var c = Jailed(8000, 1000);
            Assert.IsFalse(c.PayBail());
            c.Data.money = 20000;
            Assert.IsTrue(c.PayBail());
            Assert.AreEqual(20000 - c.BailPrice, c.Money);
            Assert.AreEqual(CareerPlace.Home, c.Place);
            Assert.IsFalse(c.PayBail());
        }

        [Test]
        public void RefundedBoutGivesTimeAndTokenBack()
        {
            var c = Jailed();
            float at = c.Data.minute;
            long money = c.Money;
            c.SitBout(Bout.Cell);
            c.Refund(RoomRules.Okey);
            Assert.AreEqual(at, c.Data.minute);
            Assert.AreEqual(money, c.Money);
            Assert.AreEqual(Bout.None, c.Bouting);
            Assert.AreEqual(0, c.Cell.games);
        }

        // ---------- Şampiyona ----------

        static CareerState Champion(int seed = 3)
        {
            var c = With(50000, CareerState.TitleFirst - CareerState.TitleNotice - 1);
            c.SeedTitle(seed);
            c.Morning(true);
            Assert.IsTrue(c.TitleWeek, "pazartesi kayıt açılır");
            Assert.IsTrue(c.JoinTitle());
            Assert.IsFalse(c.JoinTitle());
            while (c.Data.day < CareerState.TitleFirst) c.Morning(true);
            Assert.AreEqual(5, c.Data.day % 7, "şampiyona cumartesidir");
            Assert.IsFalse(c.TitleTick(), "akşam yediden önce başlamaz");
            c.Data.minute = CareerState.TitleStart;
            Assert.IsTrue(c.TitleTick());
            return c;
        }

        [Test]
        public void SixteenPlayersAllDifferent()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var c = Champion(seed);
                Assert.AreEqual(CareerState.TitleSize, c.City.names.Distinct().Count());
                Assert.IsFalse(c.City.names.Any(string.IsNullOrEmpty));
                Assert.IsTrue(CareerState.TitleGames.All(g => c.BoutMinutes(Bout.Title) < CareerState.TitleWait || g != c.City.game));
            }
        }

        [Test]
        public void WinningFourRoundsTakesTheCityCup()
        {
            var c = Champion();
            long before = c.Money;
            int fame = c.Fame;
            for (int round = 0; round < 4; round++)
            {
                Assert.AreEqual(round, c.City.round);
                Assert.IsTrue(c.TitleReady);
                Assert.IsNotEmpty(c.TitleRival);
                Assert.AreNotEqual("Sen", c.TitleRival);
                Assert.IsTrue(c.SitBout(Bout.Title));
                c.Finish(round == 2 ? 0 : 10);
            }
            Assert.IsTrue(c.City.over);
            Assert.AreEqual("Sen", c.TitleChampion);
            Assert.AreEqual(1, c.City.titles);
            Assert.AreEqual(1, c.City.place);
            Assert.AreEqual(before + CareerState.TitleMoney[0], c.Money);
            Assert.AreEqual(fame + CareerState.TitleFameWon[0], c.Fame);
            Assert.IsFalse(c.TitleTick());
            Assert.IsTrue(c.City.wins.All(w => w >= 0));
        }

        [Test]
        public void SemiFinalistIsPaidOnlyWhenTheCupIsHandedOut()
        {
            var c = Champion();
            for (int round = 0; round < 2; round++) { c.SitBout(Bout.Title); c.Finish(10); }
            c.SitBout(Bout.Title);
            c.Forfeit();
            Assert.AreEqual(4, c.City.place);
            Assert.IsFalse(c.TitleReady);
            long money = c.Money;
            for (int i = 0; i < 300 && !c.City.over; i++) { c.Data.minute++; c.TitleTick(); }
            Assert.IsTrue(c.City.over);
            Assert.AreEqual(money + CareerState.TitleMoney[2], c.Money);
            Assert.AreNotEqual("Sen", c.TitleChampion);
        }

        [Test]
        public void MissingTheMatchLosesItAndSleepingThroughEndsTheCup()
        {
            var c = Champion();
            c.Data.minute += CareerState.TitleWait;
            Assert.IsTrue(c.TitleTick());
            Assert.AreEqual(-1, c.City.mine);
            var slept = Champion(5);
            slept.Morning(true);
            Assert.IsTrue(slept.City.over);
            Assert.AreEqual(16, slept.City.place);
            Assert.IsNotEmpty(slept.TitleChampion);
            Assert.IsFalse(slept.TitleWeek);
        }

        [Test]
        public void NextTitleIsAMonthLaterWithAnotherGame()
        {
            var c = Champion();
            int game = c.City.game;
            while (!c.TitleWeek || c.City.day == CareerState.TitleFirst) c.Morning(true);
            Assert.AreEqual(CareerState.TitleFirst + CareerState.TitleGap, c.City.day);
            Assert.AreNotEqual(game, c.City.game);
            Assert.IsFalse(c.City.joined);
            Assert.AreEqual(0, c.City.mine);
        }

        [Test]
        public void StrongerOpponentsWinMoreOften()
        {
            int strong = 0, weak = 0;
            for (int seed = 0; seed < 300; seed++)
            {
                var c = With(100, CareerState.TitleFirst - CareerState.TitleNotice - 1);
                c.SeedTitle(seed);
                while (c.Data.day <= CareerState.TitleFirst) c.Morning(true);
                int s = c.City.skill[c.City.wins[14]];
                if (s >= 4) strong++; else if (s <= 2) weak++;
            }
            Assert.Greater(strong, weak * 2);
        }

        // ---------- Rakip patron ----------

        static CareerState Owner(out Venue v, int days = CareerState.RivalAfter)
        {
            var c = With(400000);
            c.Data.phone = new PhoneData { model = 1 };
            v = c.BuyVenue(VenueKind.Kiraathane, 1, 0, out string why);
            Assert.IsNotNull(v, why);
            c.SeedRival(2);
            for (int i = 0; i < days; i++) c.Morning(true);
            return c;
        }

        [Test]
        public void KazimComesAFewDaysAfterTheShopAndTakesAnotherLot()
        {
            var none = With(5000);
            for (int i = 0; i < 12; i++) none.Morning(true);
            Assert.IsFalse(none.RivalHere, "dükkânı olmayanın rakibi olmaz");
            var c = Owner(out var v, CareerState.RivalAfter - 1);
            Assert.IsFalse(c.RivalHere);
            Assert.AreEqual(1, c.RivalDraw);
            c.Morning(true);
            Assert.IsTrue(c.RivalHere);
            Assert.AreNotEqual(v.D.shop, c.Rival.lot);
            Assert.AreEqual(50, c.RivalShare);
            Assert.AreEqual(1, c.RivalDraw, "baştan kimse müşteri kaybetmez");
        }

        [Test]
        public void ClosedShopLosesTheStreetSlowlyAndNeverAll()
        {
            var c = Owner(out _);
            for (int i = 0; i < 60; i++) c.Morning(true);
            Assert.AreEqual(CareerState.RivalFloor, c.RivalShare);
            Assert.That(c.RivalDraw, Is.InRange(.8f, .9f));
        }

        [Test]
        public void EveryMoveHasAnswersAndCheapOnesAreAlwaysThere()
        {
            foreach (RivalMove move in System.Enum.GetValues(typeof(RivalMove)))
            {
                if (move is RivalMove.None or RivalMove.Report) continue;
                var c = Owner(out var v);
                v.D.dirt = 0;
                v.D.staff.Add(new WorkerData { name = "Deneme", bond = 50 });
                c.StartMove(move, v);
                Assert.AreEqual(move, c.RivalPending);
                var answers = c.RivalAnswers();
                Assert.GreaterOrEqual(answers.Length, 2, move.ToString());
                Assert.IsTrue(answers.Any(a => a.Cost == 0), move + ": parasız da cevap verilir");
                float share = c.Rival.share;
                long money = c.Money;
                Assert.IsTrue(c.AnswerRival(0, out string reply));
                Assert.IsNotEmpty(reply);
                Assert.AreEqual(money - answers[0].Cost, c.Money);
                Assert.AreEqual(share + answers[0].Share, c.Rival.share, .01f);
                Assert.AreEqual(RivalMove.None, c.RivalPending);
            }
        }

        [Test]
        public void LoyalWorkerTurnsKazimAwayAndAHurtOneLeaves()
        {
            var c = Owner(out var v);
            var w = new WorkerData { name = "Bağlı", bond = Venue.LoyalBond };
            v.D.staff.Add(w);
            c.StartMove(RivalMove.Poach, v);
            Assert.AreEqual(RivalMove.None, c.RivalPending);
            Assert.Contains(w, v.D.staff);
            w.bond = 30;
            c.StartMove(RivalMove.Poach, v);
            Assert.IsTrue(c.AnswerRival(2, out _));
            Assert.IsFalse(v.D.staff.Contains(w));
        }

        [Test]
        public void FakeReviewsDragTheScoreAndDeletingThemRestoresIt()
        {
            var c = Owner(out var v);
            float score = v.ReviewScore;
            c.StartMove(RivalMove.FakeReviews, v);
            Assert.Less(v.ReviewScore, score);
            foreach (var r in v.Reviews) Assert.IsNotEmpty(v.ReviewText(r));
            c.AnswerRival(0, out _);
            Assert.AreEqual(score, v.ReviewScore, .001f);
        }

        [Test]
        public void ReportFinesOnlyADirtyShop()
        {
            var c = Owner(out var v);
            v.D.dirt = 10;
            long money = c.Money;
            c.StartMove(RivalMove.Report, v);
            Assert.AreEqual(money, c.Money);
            float share = c.Rival.share;
            v.D.dirt = 80;
            c.StartMove(RivalMove.Report, v);
            Assert.Less(c.Money, money);
            Assert.Less(c.Rival.share, share);
        }

        [Test]
        public void DuelIsPlayedForRealMoneyOnceADay()
        {
            var c = Owner(out _);
            Assert.IsFalse(c.SitBout(Bout.Duel), "ortada bahis yokken oturulmaz");
            Assert.IsFalse(c.Dare(777));
            Assert.IsTrue(c.Dare(5000));
            long money = c.Money;
            float share = c.Rival.share;
            Assert.IsTrue(c.SitBout(Bout.Duel));
            Assert.AreEqual(money - 5000, c.Money);
            Assert.Greater(c.Finish(5000), 0);
            Assert.AreEqual(money + 5000, c.Money);
            Assert.AreEqual(share + CareerState.DuelWin, c.Rival.share, .01f);
            Assert.IsFalse(c.Dare(5000), "günde bir düello");
            c.Morning(true);
            Assert.IsTrue(c.Dare(1000));
            money = c.Money;
            c.SitBout(Bout.Duel);
            c.Forfeit();
            Assert.AreEqual(money - 1000, c.Money, "kaçan parasını bırakır");
            Assert.AreEqual(1, c.Rival.lost);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void KazimGivesUpAndPaysOrBecomesAPartner(bool partner)
        {
            var c = Owner(out _);
            Assert.IsFalse(c.SettleRival(partner));
            c.Rival.share = 80;
            c.Dare(1000);
            c.SitBout(Bout.Duel);
            c.Finish(1000);
            Assert.IsTrue(c.Rival.ready);
            long money = c.Money;
            int fame = c.Fame;
            Assert.IsTrue(c.SettleRival(partner));
            Assert.IsFalse(c.RivalHere);
            Assert.AreEqual(fame + CareerState.RivalFameWon, c.Fame);
            Assert.AreEqual(money + (partner ? 0 : CareerState.RivalPayoff), c.Money);
            Assert.AreEqual(1, c.RivalDraw);
            Assert.IsFalse(c.SettleRival(partner), "bir kez");
            money = c.Money;
            c.Morning(true);
            Assert.AreEqual(partner, c.Money - money > c.DailyIncome);
            for (int i = 0; i < 10; i++) c.Morning(true);
            Assert.IsFalse(c.RivalHere, "geri gelmez");
        }

        [Test]
        public void GoodShopWinsTheStreetInAFewWeeks()
        {
            var c = Owner(out var v);
            int days = 0;
            while (!c.Rival.ready && days < 60)
            {
                v.D.rating = 88;
                v.D.today.guests = 40;
                if (c.RivalPending != RivalMove.None) c.AnswerRival(0, out _);
                if (c.Rival.stake > 0) c.Rival.stake = 0;
                c.Morning(true);
                v.D.last.guests = 40;
                days++;
            }
            Assert.That(days, Is.InRange(5, 30));
        }
    }
}
