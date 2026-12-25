using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    public class TestHill
    {
        static CareerState New(int money = 50000)
        {
            var s = new CareerState();
            s.Data.money = money;
            return s;
        }

        [Test]
        public void ShaveOnceADayRaisesFame()
        {
            var s = New();
            int fame = s.Data.fame;
            Assert.IsTrue(s.Shave());
            Assert.AreEqual(fame + 1, s.Data.fame);
            Assert.AreEqual(50000 - CareerState.ShavePrice, s.Money);
            Assert.IsFalse(s.Shave(), "aynı gün ikinci tıraş");
            s.Data.day++;
            Assert.IsTrue(s.Shave());
            Assert.IsFalse(New(CareerState.ShavePrice - 1).Shave(), "parası yetmeyen");
        }

        [Test]
        public void BooksAreBoughtOnce()
        {
            var s = New();
            int spent = 0;
            for (int i = 0; i < CareerState.Books.Length; i++)
            {
                Assert.IsFalse(s.HasBook(i));
                Assert.IsTrue(s.BuyBook(i));
                Assert.IsFalse(s.BuyBook(i));
                spent += CareerState.Books[i].Price;
            }
            Assert.AreEqual(CareerState.Books.Length, s.BooksRead);
            Assert.AreEqual(50000 - spent, s.Money);
            Assert.IsFalse(s.BuyBook(-1));
            Assert.IsFalse(s.BuyBook(CareerState.Books.Length));
        }

        [Test]
        public void BooksChangeTheRules()
        {
            CareerState plain = New(), read = New();
            for (int i = 0; i < CareerState.Books.Length; i++) read.BuyBook(i);
            float a = plain.Food, b = read.Food;
            plain.Data.minute += 300; read.Data.minute += 300;
            Assert.AreEqual((a - plain.Food) * .8f, b - read.Food, .01f);
            Assert.AreEqual(100, plain.JobPay(JobKind.Courier, 100));
            Assert.AreEqual(110, read.JobPay(JobKind.Courier, 100));
            Assert.Greater(read.WalkSpeed, plain.WalkSpeed);
            Assert.AreEqual(CareerState.HintPrice, plain.HintCost);
            Assert.AreEqual(0, read.HintCost);
            Assert.AreEqual(.75f, read.RideThirst);
        }

        [Test]
        public void HillIsReachedFromAllThreeStreets()
        {
            foreach (var (x, z) in new[] { (RichCity.HillX, RichCity.South), (RichCity.West, RichCity.HillZ), (RichCity.Home, RichCity.HillZ) })
            {
                float way = RichCity.Length(RichCity.Route(x, z, RichCity.HillX, RichCity.HillZ - 4));
                Assert.Less(way, 90, $"{x} {z}");
            }
            Assert.AreEqual("Halka Sokağı", RichCity.NameAt(RichCity.HillX + 30, RichCity.HillZ - 20));
        }

        [Test]
        public void FeedingStreetPetsTakesFoodAndRaisesFameOnceADay()
        {
            var s = New();
            Assert.AreEqual(-1, s.PetFood());
            Assert.AreEqual(-1, s.FeedPet(0));
            s.BuyDish(Dishes.Ayran, pack: true);
            Assert.AreEqual(-1, s.PetFood(), "içecek verilmez");
            s.BuyDish(Dishes.Tost, pack: true);
            s.BuyDish(Dishes.Simit, pack: true);
            int fame = s.Data.fame;
            Assert.AreEqual(Dishes.Simit, s.FeedPet(3), "önce ucuzu");
            Assert.AreEqual(fame + 1, s.Data.fame);
            Assert.AreEqual(Dishes.Tost, s.FeedPet(4));
            Assert.AreEqual(fame + 1, s.Data.fame);
            Assert.IsTrue(s.PetFriend(3) && s.PetFriend(4) && !s.PetFriend(5));
            Assert.AreEqual(2, s.PetFriends);
            s.Data.day++;
            s.BuyDish(Dishes.Simit, pack: true);
            s.FeedPet(3);
            Assert.AreEqual(fame + 2, s.Data.fame);
            Assert.AreEqual(2, s.PetFriends);
        }

        [Test]
        public void FifthGreetingOfTheDayRaisesFame()
        {
            var s = New();
            int fame = s.Data.fame;
            for (int d = 0; d < 2; d++, s.Data.day++)
                for (int i = 1; i <= 12; i++) Assert.AreEqual(i == CareerState.GreetsForFame, s.Greet());
            Assert.AreEqual(fame + 2, s.Data.fame);
            Assert.AreEqual(0, s.Greeted);
        }
    }
}
