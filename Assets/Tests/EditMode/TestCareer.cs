using NUnit.Framework;
using Okey.Core;
using Okey.Core.Career;

namespace Okey.Tests
{
    public class TestCareer
    {
        static CareerState With(long money, int day = 0)
        {
            var c = new CareerState();
            c.Data.money = money;
            c.Data.day = day;
            return c;
        }

        [Test]
        public void StartsMondayMorningWithThousandAndFullDebt()
        {
            var c = new CareerState();
            Assert.AreEqual("Pazartesi", c.DayName);
            Assert.AreEqual("08:00", c.Clock);
            Assert.AreEqual(1000, c.Money);
            Assert.AreEqual(25000, c.Owed);
            Assert.AreEqual(1, c.Week);
            Assert.AreEqual(7, c.DaysLeft);
        }

        [Test]
        public void EveryMorningBringsThousandAndIdleWeekLoses()
        {
            var c = new CareerState();
            for (int i = 1; i <= 6; i++)
            {
                var m = c.Morning();
                Assert.AreEqual(1000, m.Allowance);
                Assert.IsFalse(m.DebtDay);
                Assert.AreEqual(1000 + i * 1000, c.Money);
            }
            Assert.AreEqual("Pazar", c.DayName);
            Assert.AreEqual(1, c.DaysLeft);
            var last = c.Morning(); // hiç oynamadan pazartesi: 8.000 yetmez
            Assert.IsTrue(last.DebtDay);
            Assert.AreEqual(CareerPhase.Lost, last.Phase);
            Assert.AreEqual(17000, last.Missing);
            Assert.AreEqual(CareerPhase.Lost, c.Phase);
        }

        [Test]
        public void MondayAllowanceCountsTowardsTheDebt()
        {
            var c = With(24000, 6);
            var m = c.Morning();
            Assert.AreEqual(CareerPhase.Playing, m.Phase);
            Assert.AreEqual(25000, m.Paid);
            Assert.AreEqual(0, c.Money);
            Assert.AreEqual(25000, c.Owed, "Yeni haftanın borcu");
            Assert.AreEqual(2, c.Week);

            Assert.AreEqual(CareerPhase.Lost, With(23999, 6).Morning().Phase);
        }

        [Test]
        public void EarlyPaymentIsKeptAndNeverExceedsDebtOrPocket()
        {
            var c = With(10000);
            Assert.AreEqual(4000, c.Pay(4000));
            Assert.AreEqual(21000, c.Owed);
            Assert.AreEqual(6000, c.Pay(50000));
            Assert.AreEqual(0, c.Money);
            Assert.AreEqual(15000, c.Owed);
            c.Data.money = 90000;
            Assert.AreEqual(15000, c.Pay(90000));
            Assert.AreEqual(75000, c.Money);
            c.Data.day = 6;
            var m = c.Morning();
            Assert.AreEqual(0, m.Paid);
            Assert.AreEqual(76000, c.Money);
            Assert.AreEqual(1, c.Data.paidWeeks);
        }

        [Test]
        public void FourPaidWeeksWinTheCareer()
        {
            var c = With(200000);
            for (int d = 0; d < 28; d++)
            {
                Assert.AreEqual(CareerPhase.Playing, c.Phase, $"gün {d}");
                c.Morning();
            }
            Assert.AreEqual(CareerPhase.Won, c.Phase);
            Assert.AreEqual(4, c.Data.paidWeeks);
            Assert.AreEqual(200000 + 28000 - 100000, c.Money);
            long before = c.Money;
            c.Morning();
            Assert.AreEqual(before, c.Money, "Biten kariyerde gün dönmez");
        }

        [Test]
        public void SittingTakesStakeAndTimeThenWinPaysNet()
        {
            var c = With(2000);
            Assert.IsTrue(c.Sit(RoomRules.Barbut, 500));
            Assert.AreEqual(1500, c.Money);
            Assert.AreEqual("08:15", c.Clock);
            Assert.IsFalse(c.Sit(RoomRules.Barbut, 500), "Aynı anda iki masa olmaz");
            c.Finish(1500); // 4 kişilik pot: net üç bahis
            Assert.AreEqual(3500, c.Money);
            Assert.AreEqual(1, c.Data.wins);
            c.Finish(1500);
            Assert.AreEqual(3500, c.Money, "Sonuç bir kez işlenir");
        }

        [Test]
        public void LossMarsAndForfeitNeverGoBelowZero()
        {
            var c = With(1200);
            c.Sit(RoomRules.Tavla, 700);
            c.Finish(-1200); // mars: kalan 500 de gitti
            Assert.AreEqual(0, c.Money);
            Assert.AreEqual(1200, c.Data.lost);

            c = With(1000);
            c.Sit(RoomRules.Okey, 600);
            c.Forfeit();
            Assert.AreEqual(400, c.Money);
            Assert.IsFalse(c.Seated);

            c = With(1000);
            c.Sit(RoomRules.Okey, 600);
            c.Refund(RoomRules.Okey);
            Assert.AreEqual(1000, c.Money);
            Assert.AreEqual("08:00", c.Clock);
        }

        [Test]
        public void TableIsRefusedWhenPoorClosedOrOver()
        {
            Assert.IsFalse(With(499).CanPlay(RoomRules.Pisti, 500, out _));
            Assert.IsFalse(With(5000).CanPlay(RoomRules.Pisti, 99, out _));
            Assert.IsTrue(With(100).CanPlay(RoomRules.Pisti, 100, out _), "100 dolarla masaya oturulur");
            Assert.IsFalse(With(5000).CanPlay(RoomRules.Pisti, 5001, out _));
            Assert.IsFalse(With(5000).CanPlay(RoomRules.Poker, 500, out _), "Kıraathanede poker masası yok");
            Assert.IsTrue(With(5000).CanPlay(RoomRules.Pisti, 5000, out _));
            var late = With(5000);
            late.Data.minute = CareerState.CloseMinute;
            Assert.IsFalse(late.CanPlay(RoomRules.Pisti, 500, out var why));
            StringAssert.Contains("yeni masa açmaz", why);
        }

        [Test]
        public void ClockWrapsAfterMidnightAndStayingAwakeReachesMorning()
        {
            var c = new CareerState();
            c.Data.minute = 25 * 60 + 5;
            Assert.AreEqual("01:05", c.Clock);
            Assert.IsFalse(c.Pass(60));
            Assert.IsTrue(c.Pass(10000));
            c.Morning();
            Assert.AreEqual("08:00", c.Clock);
            Assert.AreEqual("Salı", c.DayName);
        }

        [Test]
        public void UnfinishedTableIsLostOnReloadAndRulesFitTheTeahouse()
        {
            var c = With(3000);
            c.Sit(RoomRules.Okey, 1000);
            var loaded = new CareerState(c.Data); // uygulama masadayken kapandı
            Assert.IsTrue(loaded.Seated);
            loaded.Forfeit();
            Assert.AreEqual(2000, loaded.Money);

            foreach (int game in new[] { RoomRules.Okey, RoomRules.Pisti, RoomRules.Batak, RoomRules.BuyukZar, RoomRules.Barbut, RoomRules.Tavla,
                RoomRules.Tombala, RoomRules.KizmaBirader, RoomRules.Blof, RoomRules.BilekGuresi, RoomRules.AmiralBatti })
            {
                Assert.Greater(CareerState.Duration(game), 0);
                var r = CareerState.RulesFor(game, 750);
                Assert.AreEqual(game, r.Game);
                Assert.AreEqual(750, r.Stake);
            }
        }

        [Test]
        public void SideGamesOpenOnlyWhereTheyAreOfferedAndSaturdayTombalaPaysExtra()
        {
            var c = With(3000);
            foreach (int game in CareerState.SideGames(CareerVenue.Cicek)) Assert.IsTrue(c.CanPlay(game, 500, out var why), why);
            Assert.IsFalse(c.CanPlay(RoomRules.BilekGuresi, 500, out _), "Kıraathanede bilek güreşi yok");

            c.Data.day = 5;
            c.Data.minute = CareerState.NightFrom - 60;
            Assert.IsFalse(c.TombalaNight);
            c.Sit(RoomRules.Tombala, 500);
            Assert.GreaterOrEqual(c.Data.minute, CareerState.NightFrom - 60);
            c.Finish(1000);
            Assert.AreEqual(0, c.LastPrize, "Akşamdan önce oturana ödül yok");

            c.Data.minute = CareerState.NightFrom;
            Assert.IsTrue(c.TombalaNight);
            long before = c.Money;
            c.Sit(RoomRules.Tombala, 500);
            c.Finish(1000);
            Assert.AreEqual(500, c.LastPrize);
            Assert.AreEqual(before + 1500, c.Money);

            before = c.Money;
            c.Sit(RoomRules.Tombala, 500);
            c.Finish(-500);
            Assert.AreEqual(0, c.LastPrize);
            Assert.AreEqual(before - 500, c.Money);
        }

        // ---------- Ün, zar sınırı, haciz, yolculuk, müdavimler ----------

        [Test]
        public void WinsBringFameAndOnlyFleeingTakesItAway()
        {
            var c = With(50000);
            c.Sit(RoomRules.Okey, 500);
            Assert.AreEqual(CareerState.WinFame, c.Finish(1500));
            c.Sit(RoomRules.Okey, 10000);
            Assert.AreEqual(CareerState.WinFame + 7, c.Finish(30000));
            c.Sit(RoomRules.Okey, 500);
            Assert.AreEqual(CareerState.WinFame + CareerState.StreakFame, c.Finish(1500), "Üçüncü üst üste galibiyet seri ünü getirir");
            int fame = c.Fame;
            c.Sit(RoomRules.Okey, 500);
            Assert.AreEqual(0, c.Finish(-500));
            Assert.AreEqual(fame, c.Fame, "Kaybetmek ünü düşürmez");
            Assert.AreEqual(0, c.Data.streak);
            c.Sit(RoomRules.Okey, 500);
            c.Forfeit();
            Assert.AreEqual(fame - CareerState.FleePenalty, c.Fame);
            var poor = With(1000);
            poor.Sit(RoomRules.Okey, 500);
            poor.Forfeit();
            Assert.AreEqual(0, poor.Fame, "Ün sıfırın altına inmez");
        }

        [Test]
        public void TitlesFollowFame()
        {
            var c = new CareerState();
            foreach (var (fame, title) in new[] { (0, "Çaylak"), (99, "Çaylak"), (100, "Tanıdık"), (300, "Usta"), (700, "Kurt"), (1500, "Efsane"), (9000, "Efsane") })
            {
                c.Data.fame = fame;
                Assert.AreEqual(title, c.TitleName, fame.ToString());
            }
            Assert.AreEqual(0, c.NextTitleFame);
        }

        [Test]
        public void DiceHaveAStakeCapAndADailyLimit()
        {
            var c = With(100000);
            Assert.IsFalse(c.CanPlay(RoomRules.Barbut, 2001, out _));
            Assert.IsTrue(c.CanPlay(RoomRules.Barbut, 2000, out _));
            Assert.IsTrue(c.CanPlay(RoomRules.Tavla, 50000, out _), "Tavla zar sınırına girmez");
            c.Data.fame = 300;
            Assert.IsTrue(c.CanPlay(RoomRules.BuyukZar, 8000, out _));
            for (int i = 0; i < CareerState.DicePerDay; i++)
            {
                Assert.IsTrue(c.Sit(i % 2 == 0 ? RoomRules.Barbut : RoomRules.BuyukZar, 500));
                c.Finish(-500);
            }
            Assert.IsFalse(c.Sit(RoomRules.Barbut, 500));
            Assert.IsTrue(c.CanPlay(RoomRules.Okey, 500, out _));
            c.Morning();
            Assert.AreEqual(CareerState.DicePerDay, c.DiceLeft);
            c.Sit(RoomRules.Barbut, 500);
            c.Refund(RoomRules.Barbut);
            Assert.AreEqual(CareerState.DicePerDay, c.DiceLeft, "Açılamayan masa hak yemez");
        }

        [Test]
        public void MissingDebtIsTakenFromGoodsAtHalfPrice()
        {
            var c = With(20000, 6); // sabah 21.000: 4.000 eksik
            c.Data.goods.AddRange(new[] { CareerGoods.Car, CareerGoods.Tv, CareerGoods.Sofa, CareerGoods.Walls, CareerGoods.Cat });
            var m = c.Morning();
            Assert.AreEqual(CareerPhase.Playing, m.Phase);
            CollectionAssert.AreEqual(new[] { CareerGoods.Tv }, m.Seized, "Eksiği tek başına kapatan en ucuz eşya");
            Assert.AreEqual(0, c.Money);
            Assert.IsTrue(c.Owns(CareerGoods.Car));

            c = With(0, 6); // 24.000 eksik, araba 30.000 sayılır, 6.000 geri kalır
            c.Data.goods.AddRange(new[] { CareerGoods.Car, CareerGoods.Tv });
            m = c.Morning();
            CollectionAssert.AreEqual(new[] { CareerGoods.Car }, m.Seized);
            Assert.AreEqual(6000, c.Money);

            c = With(0, 6);
            c.Data.goods.AddRange(new[] { CareerGoods.Tv, CareerGoods.Walls, CareerGoods.Suit });
            m = c.Morning();
            Assert.AreEqual(CareerPhase.Lost, m.Phase);
            Assert.AreEqual(0, m.Seized.Count, "Yetmeyen eşya boşuna alınmaz; tamirat ve takım elbise sayılmaz");
            Assert.AreEqual(24000, m.Missing);
        }

        [Test]
        public void WonCareerContinuesWithoutDebt()
        {
            var c = With(200000);
            for (int d = 0; d < 28; d++) c.Morning();
            Assert.AreEqual(CareerPhase.Won, c.Phase);
            Assert.AreEqual(c.Score, c.Data.bestScore);
            c.Continue();
            Assert.IsTrue(c.Running);
            long money = c.Money;
            for (int d = 0; d < 14; d++) Assert.IsFalse(c.Morning().DebtDay);
            Assert.AreEqual(money + 14000, c.Money);
            Assert.AreEqual(0, c.Pay(5000));
            Assert.IsTrue(c.Sit(RoomRules.Okey, 500));
        }

        [Test]
        public void HardCareerDebtGrowsEveryWeek()
        {
            var c = CareerState.New(1);
            c.Data.money = 1000000;
            foreach (int debt in CareerState.HardDebts)
            {
                Assert.AreEqual(debt, c.Owed);
                for (int d = 0; d < 7; d++) c.Morning();
            }
            Assert.AreEqual(CareerPhase.Won, c.Phase);
            Assert.AreEqual(1000000 + 28000 - 225000, c.Money);
        }

        [Test]
        public void BusStopsAtMidnightAndNobodyIsStranded()
        {
            var c = With(1000);
            Assert.IsTrue(c.Ride(CareerPlace.Beylerbeyi));
            Assert.AreEqual(950, c.Money);
            Assert.AreEqual("08:20", c.Clock);
            Assert.IsFalse(c.Ride(CareerPlace.Beylerbeyi), "Zaten orada");
            c.Data.minute = CareerState.NightStart;
            Assert.IsFalse(c.BusRuns);
            Assert.IsTrue(c.Ride(CareerPlace.RiskRich));
            Assert.AreEqual(450, c.Money);
            Assert.AreEqual("00:22", c.Clock);
            Assert.IsTrue(c.Ride(CareerPlace.Home));
            Assert.AreEqual(0, c.Money, "Parası yetmeyenden cebindeki alınır");
            c.Data.goods.Add(CareerGoods.Car);
            c.Data.money = 1000;
            c.Ride(CareerPlace.RiskRich);
            Assert.AreEqual(1000, c.Money, "Araba bedava");
        }

        [Test]
        public void CellarAsksForFameAndCasinoForSuitAndMoneyOnce()
        {
            var c = With(99999);
            c.Data.minute = 21 * 60;
            Assert.IsFalse(c.CanEnterCellar);
            c.EnterCellar(new System.Random(1));
            Assert.IsFalse(c.Data.cellarSeen);
            c.Data.fame = 300;
            c.EnterCellar(new System.Random(1));
            c.Data.fame = 0;
            Assert.IsTrue(c.CanEnterCellar, "Bir kez giren hep girer");

            Assert.IsFalse(c.EnterCasino(), "Takım elbise yok");
            c.Data.goods.Add(CareerGoods.Suit);
            Assert.IsFalse(c.EnterCasino(), "100.000 görünmüyor");
            c.Data.money = 100000;
            Assert.IsTrue(c.EnterCasino());
            Assert.AreEqual(100000, c.Money, "Para alınmaz");
            c.Data.money = 5;
            Assert.IsTrue(c.EnterCasino(), "İkinci girişte para sorulmaz");
            c.Data.minute = 12 * 60;
            Assert.IsFalse(c.EnterCasino(), "Gündüz kapalı");
        }

        [Test]
        public void BeatenRegularWantsADoubleRematchTomorrow()
        {
            var c = With(50000);
            Assert.AreEqual(0, c.MeetRegular(2, 1000, false, false));
            Assert.AreEqual(CareerState.RegularFame, c.MeetRegular(2, 1000, true, false));
            Assert.IsFalse(c.WantsRematch(2, out _));
            c.Morning();
            Assert.IsTrue(c.WantsRematch(2, out int stake));
            Assert.AreEqual(2000, stake);
            Assert.AreEqual(CareerState.RematchFame, c.MeetRegular(2, stake, true, true));
            c.Morning();
            Assert.IsFalse(c.WantsRematch(2, out _), "Rövanş bir maçtır");
            Assert.AreEqual(1, c.RegularsBeaten);
            c.MeetRegular(5, 2000, true, false); // barbut: rövanş da zar tavanına uyar
            Assert.AreEqual(2000, c.Data.rematchStake[5]);
        }

        [Test]
        public void CemalGivesOneJobADay()
        {
            var c = With(1000);
            var kinds = new System.Collections.Generic.HashSet<CareerQuest>();
            for (int day = 0; day < 3; day++)
            {
                Assert.IsTrue(c.QuestOffered);
                c.TakeQuest();
                kinds.Add(c.Quest);
                Assert.IsFalse(c.FinishQuest(out _, out _), "Bitmeden ödül yok");
                if (c.Quest == CareerQuest.Beat) c.MeetRegular(c.Data.questTarget, 500, true, false);
                for (int i = 0; i < CareerState.TeaCups; i++)
                {
                    c.StepQuest(CareerQuest.Tea);
                    if (i == 0) c.StepQuest(CareerQuest.Parcel);
                }
                long before = c.Money;
                Assert.IsTrue(c.FinishQuest(out int money, out _));
                Assert.AreEqual(before + money, c.Money);
                Assert.IsFalse(c.QuestOffered, "Aynı gün ikinci iş yok");
                c.Morning();
            }
            Assert.AreEqual(3, kinds.Count);
        }

        [Test]
        public void MorningAlwaysStartsAtHome()
        {
            var c = With(1000);
            Assert.IsTrue(c.Ride(CareerPlace.Beylerbeyi));
            Assert.AreEqual(CareerPlace.Beylerbeyi, c.Place);
            c.Morning(false);
            Assert.AreEqual(CareerPlace.Home, c.Place);
        }

        [Test]
        public void BoardOpponentStrengthFollowsThePerson()
        {
            var c = With(1000);
            Assert.AreEqual(-1, c.OpponentSkill(RoomRules.Tavla, 1, false), "Yalnızca satranç ve damada");
            foreach (int game in new[] { RoomRules.Satranc, RoomRules.Dama })
            {
                Assert.AreEqual(3, c.OpponentSkill(game, 0, false));
                Assert.AreEqual(4, c.OpponentSkill(game, 0, true), "Rövanşa çalışıp gelir");
            }
            var seen = new System.Collections.Generic.HashSet<int>();
            for (c.Data.day = 0; c.Data.day < 6; c.Data.day++) seen.Add(c.OpponentSkill(RoomRules.Satranc, -1, false));
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, seen);
            Assert.AreEqual(4, CareerState.RulesFor(RoomRules.Satranc, 500, 4).Skill);
            Assert.AreEqual(-1, CareerState.RulesFor(RoomRules.Okey, 500).Skill);
        }

        [Test]
        public void GoodBedWakesAnHourEarlierOnlyAfterSleep()
        {
            var c = With(6000);
            Assert.IsTrue(c.Buy(CareerGoods.Bed, out _));
            Assert.IsFalse(c.Buy(CareerGoods.Bed, out _), "İki kez alınmaz");
            Assert.AreEqual(1000, c.Money);
            c.Morning();
            Assert.AreEqual("07:00", c.Clock);
            Assert.AreEqual(1, c.Fame, "Evin günlük ünü");
            c.Morning(false);
            Assert.AreEqual("08:00", c.Clock);
        }

        [Test]
        public void OrdersComeFromTheHomePhoneUntilTenAndTakeTime()
        {
            var c = With(30000);
            Assert.IsTrue(c.Order(CareerGoods.Walls, out _));
            Assert.AreEqual(26000, c.Money);
            Assert.AreEqual("10:00", c.Clock, "Tamirat iki saat sürer");
            Assert.IsTrue(c.Order(CareerGoods.Sofa, out _));
            Assert.AreEqual("11:00", c.Clock);
            Assert.IsFalse(c.Order(CareerGoods.Sofa, out _), "Aynı eşya iki kez alınmaz");
            Assert.IsFalse(c.Order(CareerGoods.Car, out _), "Para yetmez");
            Assert.IsFalse(c.CanOrder(-1, out _));
            Assert.IsFalse(c.CanOrder(CareerGoods.All.Length, out _));
            Assert.AreEqual("11:00", c.Clock, "Olmayan sipariş vakit almaz");
            Assert.AreEqual(20000, c.Money);

            c.Data.minute = CareerState.OrderUntil - 1;
            Assert.IsTrue(c.CanOrder(CareerGoods.Tv, out _));
            c.Data.minute = CareerState.OrderUntil;
            Assert.IsFalse(c.CanOrder(CareerGoods.Tv, out _), "22:00'de dükkânlar kapanır");
            c.Data.minute = 25 * 60;
            Assert.IsFalse(c.CanOrder(CareerGoods.Tv, out _), "Gece yarısından sonra da kapalıdır");
        }

        [Test]
        public void GoodsAreOrderedOnlyFromHome()
        {
            var c = With(30000);
            Assert.IsTrue(c.Ride(CareerPlace.Beylerbeyi));
            Assert.IsFalse(c.CanOrder(CareerGoods.Tv, out var why));
            Assert.IsNotEmpty(why);
        }

        [Test]
        public void FirstStrokeOfTheDayGivesOneFame()
        {
            var c = With(5000);
            Assert.AreEqual(0, c.StrokePet(), "Hayvan yokken sevilmez");
            Assert.IsTrue(c.Buy(CareerGoods.Cat, out _));
            Assert.AreEqual(1, c.StrokePet());
            Assert.AreEqual(0, c.StrokePet(), "Aynı gün ikinci kez ün vermez");
            Assert.IsTrue(c.Buy(CareerGoods.Dog, out _));
            Assert.AreEqual(0, c.StrokePet(), "Hak iki hayvana ortaktır");
            Assert.AreEqual(1, c.Fame);
            c.Morning();
            Assert.AreEqual(1, c.StrokePet());
        }

        [Test]
        public void PetsAndClothesAndRepairsAreNeverSeized()
        {
            foreach (int id in new[] { CareerGoods.Cat, CareerGoods.Dog, CareerGoods.Suit, CareerGoods.Walls, CareerGoods.Glass })
                Assert.AreEqual(0, CareerGoods.SeizeValue(id), CareerGoods.All[id].Name);
            foreach (int id in new[] { CareerGoods.Sofa, CareerGoods.Tv, CareerGoods.Watch, CareerGoods.Car })
                Assert.AreEqual(CareerGoods.All[id].Price / 2, CareerGoods.SeizeValue(id), CareerGoods.All[id].Name);
        }
    }
}
