using System;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Açlık, susuzluk, sarhoşluk, çanta ve Kapıda siparişi.
    public class TestCareerNeeds
    {
        static CareerState With(int money, float minute = 10 * 60)
        {
            var c = new CareerState();
            c.Data.money = money;
            c.Data.minute = minute;
            _ = c.Food;
            return c;
        }

        [Test]
        public void HungerAndThirstFollowTheClock()
        {
            var c = With(1000);
            float food = c.Food, water = c.Thirst;
            c.Data.minute += 180;
            Assert.AreEqual(food - 180 * CareerState.FoodPerMinute, c.Food, .01f);
            Assert.AreEqual(water - 180 * CareerState.WaterPerMinute, c.Thirst, .01f);
            Assert.Greater(food - c.Food, 0);
            Assert.Greater(water - c.Thirst, food - c.Food, "Susuzluk açlıktan hızlıdır");
        }

        [Test]
        public void ALazyDayWithoutFoodDoesNotKnockYouOut()
        {
            // Hiçbir şey yemeyen, yalnız su içen biri günü bitirir; açlık onu yavaşlatır ama bayıltmaz.
            var c = With(1000, 8 * 60);
            for (; c.Data.minute < 25 * 60; c.Data.minute += 30)
            {
                if (c.Thirst < 30) c.DrinkTap();
                Assert.AreEqual(Trouble.None, c.InTrouble, c.Clock);
            }
            Assert.Less(c.WalkSpeed, 1);
        }

        [Test]
        public void ALongJumpCountsOnlyTheEmptyHours()
        {
            var c = With(1000, 9 * 60);
            c.Data.needs.water = 50;
            c.Data.minute += 9 * 60 + 100; // su dokuz saatte biter, yüz dakika kuru geçer
            Assert.AreEqual(0, c.Thirst, .01f);
            Assert.AreEqual(100, c.Data.needs.empty, 1);
            Assert.AreEqual(Trouble.None, c.InTrouble);
        }

        [Test]
        public void ANewDayNeverStartsEmpty()
        {
            var c = With(1000, 24 * 60);
            c.Data.needs.food = c.Data.needs.water = 0;
            c.Data.owed = 0;
            c.Morning();
            Assert.AreEqual(60, c.Food, 1);
            Assert.AreEqual(60, c.Thirst, 1);
            c.Data.minute = 18 * 60; // bütün gün hiçbir şey yiyip içmeyen akşama kadar ayaktadır
            Assert.AreEqual(Trouble.None, c.InTrouble);
        }

        [Test]
        public void StarvingLongEnoughFaints()
        {
            var c = With(5000);
            c.Data.needs.food = 0;
            Assert.AreEqual(Trouble.None, c.InTrouble);
            c.Data.minute += CareerState.FaintAfter + 1;
            Assert.AreEqual(Trouble.Faint, c.InTrouble);
            Assert.AreEqual(CareerState.FaintBill, c.Recover(Trouble.Faint));
            Assert.AreEqual(5000 - CareerState.FaintBill, c.Money);
            Assert.AreEqual(Trouble.None, c.InTrouble);
            Assert.GreaterOrEqual(c.Food, 50);
        }

        [Test]
        public void BeerMakesYouDrunkStepByStep()
        {
            var c = With(1000);
            c.Data.needs.food = 50;
            int stage = 0;
            Assert.AreEqual(0, c.DrunkStage);
            for (int beer = 1; beer <= 6; beer++)
            {
                for (int i = 0; i < 100; i++) c.DrinkBeer(.01f);
                Assert.GreaterOrEqual(c.DrunkStage, stage);
                Assert.LessOrEqual(c.DrunkStage, stage + 1, "Basamak atlamaz");
                stage = c.DrunkStage;
            }
            Assert.AreEqual(4, stage);
            Assert.AreEqual(Trouble.PassOut, c.InTrouble);
            c.Recover(Trouble.PassOut);
            Assert.Less(c.Drunk, 60);
            float drunk = c.Drunk;
            c.Data.minute += 60;
            Assert.AreEqual(drunk - 10, c.Drunk, .1f, "Saatte on puan ayılır");
        }

        [Test]
        public void HeavyNightLeavesAHangoverThePillCures()
        {
            var c = With(1000, 24 * 60);
            c.Data.needs.drunk = 70;
            c.Data.owed = 0;
            c.Morning();
            Assert.IsTrue(c.Hungover);
            Assert.AreEqual(0, c.Drunk);
            Assert.Less(c.WalkSpeed, 1);
            Assert.IsNotNull(c.BuyDish(Dishes.Pill));
            Assert.IsFalse(c.Hungover);
        }

        [Test]
        public void OrderArrivesLaterAndFillsTheBag()
        {
            var c = With(2000);
            var basket = new[] { Dishes.Simit, Dishes.Simit, Dishes.SixPack, Dishes.Cigarettes };
            int price = CareerState.BasketPrice(basket);
            Assert.AreEqual(30 * 2 + 600 + 150 + CareerState.CourierFee, price);
            Assert.IsTrue(c.SendFood(basket));
            Assert.AreEqual(2000 - price, c.Money);
            Assert.IsNull(c.ArrivedFood());
            c.Data.minute += 36;
            Assert.IsNotNull(c.ArrivedFood());
            Assert.IsNull(c.ArrivedFood());
            Assert.AreEqual(2, c.BagCount(Dishes.Simit));
            Assert.AreEqual(6, c.BagCount(Dishes.Beer));
            Assert.AreEqual(CareerState.SmokesPerPack, c.Smokes);
            _ = c.Food;
            c.Data.needs.food = 40;
            float before = c.Food;
            Assert.IsNotNull(c.Use(Dishes.Simit));
            Assert.AreEqual(before + 18, c.Food, .1f);
            Assert.IsTrue(c.TakeBeer());
            Assert.IsTrue(c.TakeSmoke());
            Assert.AreEqual(5, c.BagCount(Dishes.Beer));
        }

        [Test]
        public void OrdersHaveLimits()
        {
            var c = With(100000);
            Assert.IsFalse(c.CanSendFood(new int[0], out _));
            Assert.IsTrue(c.SendFood(new[] { Dishes.Water }));
            Assert.IsTrue(c.SendFood(new[] { Dishes.Baklava }));
            Assert.IsFalse(c.CanSendFood(new[] { Dishes.Water }, out _), "En çok iki sipariş");
            int fame = c.Fame;
            c.Data.minute += 40;
            Assert.IsNotNull(c.ArrivedFood());
            Assert.IsNotNull(c.ArrivedFood());
            Assert.AreEqual(fame + 2, c.Fame);
            Assert.IsFalse(c.CanSendFood(new[] { Dishes.Baklava }, out _), "Günde bir");
            var many = new int[CareerState.BagLimit];
            for (int i = 0; i < many.Length; i++) many[i] = Dishes.Water;
            Assert.IsFalse(c.CanSendFood(many, out _), "Çanta dolar");
            c.Data.money = 20;
            Assert.IsFalse(c.CanSendFood(new[] { Dishes.Simit }, out _));
        }

        [Test]
        public void LeftoversOnceADayAndOldSavesWork()
        {
            var c = With(1000);
            c.Data.needs.food = 20;
            Assert.IsTrue(c.EatLeftovers());
            Assert.IsFalse(c.EatLeftovers());
            Assert.AreEqual(55, c.Food, .1f);
            c.Data.owed = 0;
            c.Morning();
            Assert.IsTrue(c.LeftoversReady);
            c.Data.needs = null; // eski kayıt
            Assert.Greater(c.Food, 50);
            Assert.AreEqual(0, c.BagTotal);
        }

        [Test]
        public void EveryDishIsListedOnce()
        {
            Assert.AreEqual(Dishes.Menu.Length, new System.Collections.Generic.HashSet<int>(Dishes.Menu).Count);
            // Telefonda olmayan her yiyecek bir esnafın tezgâhındadır; çay ocaktadır.
            var sold = new System.Collections.Generic.HashSet<int>(Dishes.Menu) { Dishes.Tea };
            foreach (var shop in new[] { Dishes.Herbs, Dishes.Sweets, Dishes.Bakery, Dishes.Pickles, Dishes.SimitCart, Dishes.Mussels, Dishes.FishBread, Dishes.IceCream, Dishes.QuayTea }) sold.UnionWith(shop);
            Assert.AreEqual(Dishes.All.Length, sold.Count);
            foreach (var d in Dishes.All) Assert.Greater(d.Price, 0, d.Name);
            Assert.AreEqual(CareerState.DrunkNames.Length, 5);
        }
    }
}
