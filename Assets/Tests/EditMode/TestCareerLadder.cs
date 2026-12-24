using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Seviyeli rakipler ve bilardo salonunun hafta sonu turnuvası.
    public class TestCareerLadder
    {
        static CareerState With(int money, int day = 0, float minute = 15 * 60)
        {
            var c = new CareerState();
            c.Data.money = money;
            c.Data.day = day;
            c.Data.minute = minute;
            return c;
        }

        static CareerVenue Home(int game) => game is RoomRules.Bilardo or RoomRules.Dart ? CareerVenue.Salon : CareerVenue.Beylerbeyi;

        [Test]
        public void EverySkillGameHasFiveDifferentPeopleAndRisingStakes()
        {
            var names = new HashSet<string>();
            foreach (int game in Challengers.Games)
            {
                Assert.IsTrue(RoomRules.HasSkill(game));
                Assert.That(Challengers.StakeOf(game, 0), Is.InRange(CareerState.MinStake, 250), "En kolayı ucuzdur");
                for (int i = 0; i < Challengers.Levels; i++)
                {
                    Assert.IsTrue(names.Add(Challengers.Of(game, i).Name), "Her kişi bir kez");
                    if (i > 0) Assert.Greater(Challengers.StakeOf(game, i), Challengers.StakeOf(game, i - 1));
                    if (i > 0) Assert.Greater(Challengers.Skills[i], Challengers.Skills[i - 1]);
                }
            }
            for (int g = 0; g < RoomRules.GameNames.Length; g++) if (RoomRules.HasSkill(g)) Assert.GreaterOrEqual(Challengers.Row(g), 0, RoomRules.GameNames[g]);
            Assert.AreEqual(-1, Challengers.Row(RoomRules.Tavla), "Şans oyununda merdiven yok");
        }

        [Test]
        public void EachPersonPlaysOnlySoManyTimesADay()
        {
            var c = With(1000000);
            int game = RoomRules.Satranc, limit = Challengers.Daily[0];
            for (int i = 0; i < limit; i++)
            {
                Assert.AreEqual(limit - i, c.FacesLeft(game, 0));
                Assert.IsTrue(c.Face(game, 0, CareerVenue.Beylerbeyi));
                Assert.AreEqual((game, 0), c.Facing);
                Assert.AreEqual(Challengers.Skills[0], c.OpponentSkill(game, -1, false));
                c.Finish(-Challengers.StakeOf(game, 0));
                Assert.AreEqual(-1, c.Facing.level);
                c.Data.minute = 15 * 60;
            }
            Assert.IsFalse(c.CanFace(game, 0, out var why, CareerVenue.Beylerbeyi));
            StringAssert.Contains("Yarın", why);
            Assert.IsTrue(c.CanFace(game, 1, out _, CareerVenue.Beylerbeyi), "Öbürleri oynar");
            Assert.IsTrue(c.CanFace(RoomRules.Dama, 0, out _, CareerVenue.Beylerbeyi));
            c.Morning();
            Assert.AreEqual(limit, c.FacesLeft(game, 0));
        }

        [Test]
        public void FirstWinBringsExtraFameAndRefundGivesTheTurnBack()
        {
            var c = With(100000);
            int game = RoomRules.Bilardo, stake = Challengers.StakeOf(game, 2);
            Assert.IsTrue(c.Face(game, 2, Home(game)));
            Assert.AreEqual(100000 - stake, c.Money);
            c.Refund(game);
            Assert.AreEqual(100000, c.Money);
            Assert.AreEqual(Challengers.Daily[2], c.FacesLeft(game, 2));

            Assert.IsTrue(c.Face(game, 2, Home(game)));
            int first = c.Finish(stake);
            Assert.AreEqual(1, c.TamedCount(game, 2));
            Assert.IsTrue(c.Face(game, 2, Home(game)));
            int second = c.Finish(stake);
            Assert.AreEqual(Challengers.FirstFame[2], first - second);
            Assert.IsFalse(c.Face(game, 2, Home(game)));
        }

        [Test]
        public void LeavingEarlyStillUsesTheTurn()
        {
            var c = With(100000);
            Assert.IsTrue(c.Face(RoomRules.Dama, 4, CareerVenue.Beylerbeyi));
            c.Forfeit();
            Assert.AreEqual(0, c.FacesLeft(RoomRules.Dama, 4));
            Assert.AreEqual(0, c.TamedCount(RoomRules.Dama, 4));
        }

        // ---------- Hafta sonu turnuvası ----------

        static CareerState Weekend(int day, int money = 50000)
        {
            var c = With(money, day - 1);
            c.Data.owed = 0;
            c.Morning();
            c.Data.minute = 14 * 60;
            return c;
        }

        [Test]
        public void SaturdayIsPoolAndSundayIsDarts()
        {
            for (int day = 1; day < 7; day++)
            {
                var c = Weekend(day);
                Assert.AreEqual(day >= 5, c.OpenToday, "gün " + day);
                if (day == 5) Assert.AreEqual(RoomRules.Bilardo, c.OpenGame);
                if (day == 6) Assert.AreEqual(RoomRules.Dart, c.OpenGame);
                if (!c.OpenToday) Assert.IsFalse(c.CanJoinOpen(out _));
            }
            var s = Weekend(5);
            Assert.AreEqual(CareerState.OpenSize, s.Cup.names.Distinct().Count());
        }

        [Test]
        public void WinningThreeMatchesTakesTheCup()
        {
            var c = Weekend(5);
            long before = c.Money;
            Assert.IsFalse(c.CanSitBout(Bout.Open, out _), "Kayıt olmadan oynanmaz");
            Assert.IsTrue(c.JoinOpen());
            Assert.IsFalse(c.JoinOpen());
            Assert.AreEqual(before - CareerState.OpenFee, c.Money);
            int last = -1;
            for (int round = 0; round < 3; round++)
            {
                Assert.AreEqual(round, c.Cup.round);
                Assert.AreNotEqual("", c.OpenRival);
                Assert.GreaterOrEqual(c.OpenSkill, round == 0 ? 0 : 1);
                last = c.OpenSkill;
                Assert.IsTrue(c.SitBout(Bout.Open));
                Assert.AreEqual(RoomRules.Bilardo, c.BoutRules(Bout.Open).Game);
                c.Finish(100);
            }
            Assert.LessOrEqual(last, 4);
            Assert.IsTrue(c.Cup.over);
            Assert.AreEqual(1, c.Cup.place);
            Assert.AreEqual(1, c.Cup.poolCups);
            Assert.AreEqual("Sen", c.OpenChampion);
            Assert.AreEqual(before - CareerState.OpenFee + CareerState.OpenMoney[0], c.Money);
            Assert.IsFalse(c.CanSitBout(Bout.Open, out _));
        }

        [Test]
        public void LosingFinishesTheBracketAndPaysByPlace()
        {
            for (int wins = 0; wins < 3; wins++)
            {
                var c = Weekend(6);
                long before = c.Money;
                c.JoinOpen();
                for (int i = 0; i <= wins; i++)
                {
                    Assert.IsTrue(c.SitBout(Bout.Open), $"{wins}. deneme, {i}. maç");
                    c.Finish(i < wins ? 100 : -100);
                }
                Assert.IsTrue(c.Cup.over);
                Assert.AreEqual(8 >> wins, c.Cup.place);
                Assert.That(c.Cup.wins, Has.None.EqualTo(-1));
                Assert.AreNotEqual("Sen", c.OpenChampion);
                int prize = wins == 0 ? 0 : wins == 1 ? CareerState.OpenMoney[2] : CareerState.OpenMoney[1];
                Assert.AreEqual(before - CareerState.OpenFee + prize, c.Money);
            }
        }

        [Test]
        public void MissedMatchIsLostByMorning()
        {
            var c = Weekend(5);
            c.JoinOpen();
            c.SitBout(Bout.Open);
            c.Finish(100);
            c.Morning();
            Assert.IsTrue(c.OpenToday, "Ertesi gün dart");
            Assert.AreEqual(RoomRules.Dart, c.OpenGame);
            Assert.IsFalse(c.Cup.joined);
            Assert.AreEqual(0, c.Cup.poolCups);
        }
    }
}
