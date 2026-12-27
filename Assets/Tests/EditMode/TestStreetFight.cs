using System;
using System.Linq;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Sokak kavgası: vuruşların süresi, gard, alet, nefes, bayılma; kavganın müşteriye, polise ve cebe etkisi; pusu.
    public class TestStreetFight
    {
        Fighter a, b;
        StreetFight fight;

        [SetUp]
        public void Begin() => fight = new StreetFight(a = new Fighter(0), b = new Fighter(1, 0, 1, 180));

        void Punch(float hold = 0)
        {
            fight.Press(0);
            fight.Tick(hold);
            fight.Release(0);
        }

        [Test]
        public void EveryMoveHasAVisibleWindUp()
        {
            Punch();
            fight.Tick(.13f);
            Assert.AreEqual(100, b.Health);
            fight.Tick(.01f);
            Assert.AreEqual(90, b.Health);
            Assert.IsFalse(a.Ready);
            fight.Tick(1);
            Assert.IsTrue(a.Ready);
            Assert.AreEqual(1, fight.Hits.Count, "tek yumruk bir kez vurur");
            foreach (var m in StreetFight.Moves) Assert.GreaterOrEqual(m.Prep, .14f);
        }

        [Test]
        public void HeldPunchHitsHarder()
        {
            Punch(.5f);
            fight.Tick(1);
            Assert.AreEqual(FightMove.Heavy, fight.Hits.Dequeue().Move);
            Assert.AreEqual(76, b.Health);
            Punch(2);
            fight.Tick(1);
            Assert.AreEqual(46, b.Health, "dolması bir saniyede biter");
        }

        [Test]
        public void GuardStopsWhatComesFromTheFront()
        {
            fight.Guard(1, true);
            fight.Tick(.3f);
            Punch();
            fight.Tick(.5f);
            var hit = fight.Hits.Dequeue();
            Assert.IsTrue(hit.Blocked);
            Assert.IsFalse(hit.Parry);
            Assert.AreEqual(100, b.Health);
            Assert.Less(b.Breath, 100);
            fight.Guard(1, false);
            fight.Tick(1);
            Punch();
            fight.Tick(.1f);
            fight.Guard(1, true);
            fight.Tick(.05f);
            Assert.IsTrue(fight.Hits.Dequeue().Parry, "tam vaktinde kalkan gard");
            Assert.Greater(a.Stun, 0);
            b.Yaw = 0;
            fight.Tick(1);
            Punch();
            fight.Tick(.5f);
            Assert.AreEqual(90, b.Health, "arkadan gelen gardı bilmez");
        }

        [Test]
        public void ReachesOnlyWhatIsInFront()
        {
            b.Z = -1;
            Punch();
            fight.Tick(1);
            b.Z = 1.9f;
            Punch();
            fight.Tick(1);
            Assert.AreEqual(100, b.Health);
            fight.Kick(0);
            fight.Tick(1);
            Assert.AreEqual(85, b.Health);
            fight.Pick(0, FightGear.Bat);
            fight.Press(0);
            fight.Tick(1);
            Assert.AreEqual(61, b.Health);
            fight.Clear = (x, y) => false;
            fight.Press(0);
            fight.Tick(1);
            Assert.AreEqual(61, b.Health, "duvarın arkasındakine değmez");
        }

        [Test]
        public void ThrownThingsRunOut([Values(FightGear.Slingshot, FightGear.Tomato, FightGear.Egg, FightGear.Slipper)] FightGear gear)
        {
            var info = StreetFight.Gears[(int)gear];
            fight.Pick(0, gear);
            b.Z = info.Range - 1;
            fight.Press(0);
            fight.Tick(.3f);
            var hit = fight.Hits.Dequeue();
            Assert.AreEqual(100 - info.Power, b.Health);
            Assert.AreEqual(info.Blind > 0, b.Blind > 0);
            Assert.AreEqual(info.Stun > 0, b.Stun > 0);
            // Ağın öbür ucunda da aynı sonuç çıkar.
            var far = new StreetFight(new Fighter(0), new Fighter(1));
            far.Take(hit);
            Assert.AreEqual((b.Health, b.Blind > 0, b.Stun > 0), (far.All[1].Health, far.All[1].Blind > 0, far.All[1].Stun > 0));
            fight.Tick(5);
            Assert.AreEqual(0, b.Stun + b.Blind);
            b.Z = 60;
            for (int i = 1; i < info.Shots; i++) { fight.Press(0); fight.Tick(1); }
            Assert.AreEqual((FightGear.Fists, 0), (a.Gear, a.Shots));
        }

        [Test]
        public void TiredArmsSlowDown()
        {
            b.Z = 10;
            for (int i = 0; i < 8; i++) { fight.Kick(0); fight.Tick(.76f); }
            Assert.Less(a.Pace, 1);
            fight.Tick(8);
            Assert.AreEqual(100, a.Breath);
        }

        [Test]
        public void KnockoutEndsIt()
        {
            for (int i = 0; i < 10; i++) { Punch(); fight.Tick(.6f); }
            Assert.IsTrue(fight.Over);
            Assert.AreEqual(0, fight.Winner);
            Assert.IsTrue(b.Out);
            Assert.IsTrue(fight.Hits.Last().Out);
            Assert.AreEqual(1, fight.Hits.Count(h => h.Out));
            fight.Take(new FightHit(1, 0, FightMove.Kick, FightGear.Fists, 90, false));
            Assert.AreEqual(100, a.Health, "biten kavgada vuruş işlemez");
            Begin();
            fight.Leave(1);
            Assert.AreEqual(0, fight.Winner);
        }

        [Test]
        public void AwayFighterAnswersForItself()
        {
            b.Away = true;
            Punch();
            fight.Tick(1);
            Assert.AreEqual(100, b.Health, "canını kendi oyunu bildirir");
            Assert.AreEqual(1, fight.Hits.Count);
            fight.Show(1, FightMove.Kick, FightGear.Fists);
            fight.Tick(.3f);
            Assert.AreEqual(FightMove.Kick, b.Now);
            fight.Tick(1);
            Assert.AreEqual((100, 1), (a.Health, fight.Hits.Count), "vuruşu bize ağdan gelir");
            fight.Report(1, 40, true);
            Assert.AreEqual((40, true), (b.Health, b.Guarding));
            fight.Report(1, 0, false);
            Assert.AreEqual((true, 0), (fight.Over, fight.Winner));
            Assert.AreEqual(35, new Fighter(0, health: 35).Health);
        }

        [Test]
        public void StepSizeDoesNotMatter()
        {
            StreetFight Four(bool small)
            {
                var all = new Fighter[4];
                for (int i = 0; i < 4; i++) all[i] = new Fighter(i % 2, i * 2) { Brain = new FightBrain(3, new Random(i)) };
                var f = new StreetFight(all);
                for (int i = 0; i < (small ? 12000 : 1); i++) f.Tick(small ? .01f : 120);
                return f;
            }
            var (x, y) = (Four(true), Four(false));
            Assert.IsTrue(x.Over && y.Over);
            Assert.AreEqual(x.Winner, y.Winner);
            CollectionAssert.AreEqual(x.Hits, y.Hits);
            foreach (var hit in x.Hits) Assert.AreNotEqual(hit.From % 2, hit.To % 2, "kendi takımına vurmaz");
        }

        [Test]
        public void HigherLevelsWinMoreButCanBeBeaten()
        {
            int last = -1;
            for (int level = 1; level <= 5; level++)
            {
                int lost = 0;
                for (int seed = 0; seed < 200; seed++)
                {
                    var bot = new Fighter(0) { Brain = new FightBrain(level, new Random(seed)) };
                    var me = new Fighter(1, 0, 1, 180);
                    var f = new StreetFight(bot, me);
                    var r = new Random(seed + 700);
                    // Ortalama bir oyuncu: arada bir yumruk ya da tekme, gard almayı bilmez.
                    for (int i = 0; i < 200 && !f.Over; i++)
                    {
                        me.Yaw = (float)(Math.Atan2(bot.X - me.X, bot.Z - me.Z) * 180 / Math.PI);
                        if (r.Next(2) == 0) f.Kick(1); else { f.Press(1); f.Release(1); }
                        f.Tick(r.Next(70, 170) / 100f);
                    }
                    if (f.Winner == 0) lost++;
                }
                Console.WriteLine($"seviye {level}: {lost}/200");
                Assert.Greater(lost, last);
                last = lost;
            }
            Assert.Less(last, 170, "en sert adam bile yenilebilir");
        }

        // ---------- Sokak ve cep ----------

        static CareerState Fresh(int money = 5000)
        {
            var s = new CareerState(new CareerData { introSeen = true, money = money, day = 5, minute = 12 * 60 });
            s.Data.fame = 200;
            return s;
        }

        [Test]
        public void RetreatIntoAWallDoesNotFreezeTheFoe([Values(1, 3, 5)] int level)
        {
            // Rakibin arkası duvar: geri adımı boşa gider ama vurmayı bırakmaz.
            for (int seed = 0; seed < 12; seed++)
            {
                Begin();
                b.Brain = new FightBrain(level, new System.Random(seed));
                for (int i = 0; i < 9000 && !fight.Over; i++) { fight.Tick(.01f); (b.X, b.Z) = (0, 1.2f); }
                Assert.That(fight.Over && a.Out, $"seviye {level} tohum {seed}: can {a.Health}");
            }
        }

        [Test]
        public void GearIsBoughtAndSpent()
        {
            var s = Fresh(100);
            Assert.IsTrue(s.BuyGear(FightGear.Bat));
            Assert.IsFalse(s.BuyGear(FightGear.Bat), "sopa bir kez alınır");
            Assert.AreEqual(20, s.Data.money);
            Assert.IsTrue(s.BuyGear(FightGear.Tomato));
            Assert.AreEqual(3, s.GearLeft(FightGear.Tomato));
            s.SpendGear(FightGear.Tomato);
            s.SpendGear(FightGear.Bat);
            Assert.AreEqual((2, 1), (s.GearLeft(FightGear.Tomato), s.GearLeft(FightGear.Bat)));
            Assert.IsFalse(s.BuyGear(FightGear.Slingshot));
            s.Data.money = 5000;
            while (s.BuyGear(FightGear.Tomato)) { }
            Assert.LessOrEqual(s.GearLeft(FightGear.Tomato), CareerState.GearMost);
        }

        [Test]
        public void StrikingPeopleHasAPrice()
        {
            var s = Fresh();
            s.Struck(FoeKind.Passer, 0, false);
            Assert.AreEqual(0, s.Wanted, "gören yoksa polis bilmez");
            s.Struck(FoeKind.Passer, 0, true);
            Assert.AreEqual(1, s.Wanted);
            s = Fresh();
            s.Struck(FoeKind.Officer, 0, true);
            Assert.GreaterOrEqual(s.Wanted, 2);
            s = Fresh();
            s.Struck(FoeKind.Buyer, 3, false);
            Assert.AreEqual((0, 0), (s.Regard(3), s.Patience(3)));
            s.Struck(FoeKind.Friend, 0, true);
            s.Struck(FoeKind.Ambush, 0, true);
            Assert.AreEqual(0, s.Wanted);
        }

        [Test]
        public void BeatenWakesInHospital()
        {
            var s = Fresh();
            Assert.AreEqual(CareerState.BeatenBill, s.Recover(Trouble.Beaten));
            Assert.AreEqual(5000 - CareerState.BeatenBill, s.Data.money);
            Assert.AreEqual((int)CareerPlace.Fener, s.Data.place);
            Assert.AreEqual(12 * 60 + CareerState.BeatenMinutes, s.Data.minute, .01f);
            s = Fresh(40);
            Assert.AreEqual(40, s.Recover(Trouble.Beaten), "olmayan para istenmez");
        }

        [Test]
        public void LosingToAnOfficerCostsTheBag()
        {
            var s = Fresh();
            s.Commit(Crime.Fist);
            int fine = s.Subdue();
            Assert.GreaterOrEqual(fine, CareerState.CopFine);
            Assert.AreEqual((0, 0), (s.Wanted, s.CarryCount));
            Assert.Less(s.Data.money, 5000);
        }

        [Test]
        public void PearlPocketsOncePerDay()
        {
            var s = Fresh();
            Assert.IsTrue(s.CanLoot(2));
            var (money, packs) = s.Loot(2, false, .5f);
            Assert.Greater(money, 0);
            Assert.AreEqual(5000 + money, s.Data.money);
            Assert.AreEqual(0, packs, "tarifimiz yokken mal tanınmaz");
            Assert.AreEqual((0, 0), s.Loot(2, false, .5f));
            Assert.IsTrue(s.CanLoot(1) && s.CanLoot(2, true), "pusuya gelen ayrı adamdır");
            s.Data.day++;
            Assert.IsTrue(s.CanLoot(2));
        }

        [Test]
        public void AmbushWantsAReason()
        {
            var s = Fresh(100);
            Assert.AreEqual(0, s.AmbushOdds);
            s = Fresh();
            s.Data.pearl = new PearlData { day = 1, grip = new[] { 40, 30, 20, 50, 30 }, shut = new int[5], grudge = 3 };
            Assert.IsTrue(s.PearlOn);
            float day = s.AmbushOdds;
            Assert.Greater(day, 0);
            Assert.AreEqual((int)Quarter.Altin, s.AmbushMan);
            s.Data.minute = 22 * 60;
            Assert.AreEqual(2 * day, s.AmbushOdds, .01f, "gece daha sık");
            s.Data.money = 100;
            Assert.AreEqual(0, s.AmbushOdds, "cebi ve çantası boş olana pusu yok");
            s.Data.money = 5000;
            int fame = s.Data.fame, wins = s.FightWins;
            s.FightDone(FoeKind.Ambush, true);
            Assert.AreEqual((2, fame + 1, wins + 1), (s.Grudge, s.Data.fame, s.FightWins));
            Assert.AreEqual(0, s.AmbushOdds, "iki gün ara verir");
            s.Data.day += CareerState.AmbushRest;
            Assert.Greater(s.AmbushOdds, 0);
            Assert.AreEqual(0, s.AmbushTakes(), "boş çantadan bir şey gitmez");
        }

        [Test]
        public void IncomingHitIsCappedAndGuardedOnlyFromTheFront()
        {
            var me = new Fighter(0, 0, 0, 0);
            var friend = new Fighter(1, 0, 1.2f, 180) { Away = true };
            var fight = new StreetFight(me, friend);
            Assert.AreEqual(StreetFight.Moves[(int)FightMove.Jab].Power, fight.Incoming(1, 0, FightMove.Jab, FightGear.Fists, 255).Power);
            Assert.AreEqual(StreetFight.Gears[(int)FightGear.Tomato].Power, fight.Incoming(1, 0, FightMove.Throw, FightGear.Tomato, 90).Power);
            fight.Guard(0, true);
            Assert.IsTrue(fight.Incoming(1, 0, FightMove.Kick, FightGear.Fists, 15, parry: true).Parry);
            me.Yaw = 180;
            var back = fight.Incoming(1, 0, FightMove.Kick, FightGear.Fists, 15, parry: true);
            Assert.IsFalse(back.Blocked);
            Assert.IsFalse(back.Parry);
        }

        [Test]
        public void FriendWhoGuardsInTimeStunsTheAttackerOnHisOwnScreen()
        {
            var me = new Fighter(0, 0, 0, 0);
            var friend = new Fighter(1, 0, 1.2f, 180) { Away = true };
            var fight = new StreetFight(me, friend);
            fight.Press(0);
            fight.Tick(.02f);
            fight.Release(0);
            fight.Tick(.08f);
            fight.Report(1, 100, true);
            fight.Tick(.10f);
            Assert.AreEqual(1, fight.Hits.Count);
            Assert.IsTrue(fight.Hits.Dequeue().Parry);
            Assert.Greater(me.Stun, .3f);
        }
    }
}
