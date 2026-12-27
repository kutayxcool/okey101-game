using System;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    public class TestGarden
    {
        static CareerState New(int fame = 60)
        {
            var s = new CareerState();
            s.Data.money = 100000;
            s.Data.fame = fame;
            s.Data.day = 1;
            s.Data.minute = 600;
            return s;
        }

        static void Later(CareerState s, int minutes)
        {
            s.Data.minute += minutes;
            while (s.Data.minute >= 1440) { s.Data.minute -= 1440; s.Data.day++; }
        }

        // Toprak, tohum, su: hepsi elle yapılmış sayılır.
        static void Plant(CareerState s, int spot, Plant plant)
        {
            var p = s.PotNow(spot);
            Assert.IsTrue(Growing.Fill(p, out string why), why);
            Assert.IsTrue(s.KeepPot(p, out why), why);
            p = s.PotNow(spot);
            Assert.IsTrue(Growing.Sow(p, plant, s.Data.fame, out why), why);
            Assert.IsTrue(s.KeepPot(p, out why), why);
            Water(s, spot);
        }

        static void Water(CareerState s, int spot)
        {
            var p = s.PotNow(spot);
            var a = Growing.Plants[p.PlantId];
            Assert.IsTrue(Growing.Pour(p, (a.Low + a.High) / 2f + (a.High - a.Low) * .3f - p.Moisture, out string why), why);
            Assert.IsTrue(s.KeepPot(p, out why), why);
        }

        static Reaped Reap(CareerState s, int spot)
        {
            var p = s.PotNow(spot);
            for (int i = 0; i < p.Picked.Length; i++) Assert.IsTrue(Growing.Clip(p, i, 1, out string no), no);
            Assert.IsTrue(s.Reap(p, out var got, out string why), why);
            return got;
        }

        [Test]
        public void EveryoneStartsWithOnePotByTheWindow()
        {
            var s = New(0);
            Assert.AreEqual(1, s.PotCount);
            Assert.IsTrue(s.HasPot(0));
            Assert.AreEqual(2, s.Seeds(Okey.Core.Career.Plant.Tea));
            Assert.AreEqual(1, s.Seeds(Okey.Core.Career.Plant.Mint));
            Assert.AreEqual(1, s.FreeSpot);
            Assert.AreEqual(Growing.Plants.Length, Enum.GetValues(typeof(Plant)).Length);
            foreach (Plant p in Enum.GetValues(typeof(Plant)))
            {
                var (leaf, index) = CareerState.GoodsOf(p);
                Assert.Less(index, leaf ? CareerState.BrewNames.Length : CareerState.Extras.Length, p.ToString());
            }
        }

        [Test]
        public void TeaGrowsInADayAndMakesBetterGoods()
        {
            var s = New(0);
            Plant(s, 0, Okey.Core.Career.Plant.Tea);
            Assert.AreEqual(1, s.Seeds(Okey.Core.Career.Plant.Tea), "tohum harcanır");
            Later(s, 700);
            var half = s.PotNow(0);
            Assert.That(half.Growth, Is.InRange(.45f, .55f));
            Assert.That(CareerState.PotLeft(half), Is.InRange(700, 780));
            Water(s, 0);
            Later(s, 760);
            Assert.GreaterOrEqual(s.PotNow(0).Growth, 1);
            int had = s.Leaves(Brew.Tea);
            var got = Reap(s, 0);
            Assert.IsTrue(got.Leaf);
            Assert.AreEqual(had + 2, s.Leaves(Brew.Tea));
            Assert.GreaterOrEqual(got.Quality, 1);
            Assert.AreEqual(got.Quality, s.LeafGood(Brew.Tea));
            Assert.AreEqual(-1, s.PotNow(0).PlantId);
            // Özenle yetişen yaprak aynı puanla daha iyi mal verir; harcanınca etkisi biter.
            Assert.GreaterOrEqual(s.GradeOf(Brew.Tea, .55f), New(0).GradeOf(Brew.Tea, .55f));
            for (int i = 0; i < 2; i++) Assert.GreaterOrEqual(s.Cook(Brew.Tea, new int[0], .5f, out _), 0);
            Assert.AreEqual(0, s.LeafGood(Brew.Tea));
        }

        [Test]
        public void LookingAtAPotDoesNotChangeTheRecord()
        {
            var s = New(0);
            Plant(s, 0, Okey.Core.Career.Plant.Tea);
            Later(s, 300);
            float once = s.PotNow(0).Moisture;
            for (int i = 0; i < 20; i++) s.PotNow(0);
            Assert.AreEqual(once, s.PotNow(0).Moisture);
            var a = New(0);
            Plant(a, 0, Okey.Core.Career.Plant.Tea);
            for (int i = 0; i < 30; i++) { Later(a, 10); a.KeepPot(a.PotNow(0), out _); }
            Assert.AreEqual(once, a.PotNow(0).Moisture, .01f, "adım adım da aynı yere varır");
            Assert.AreEqual(s.PotNow(0).Elapsed, a.PotNow(0).Elapsed);
        }

        [Test]
        public void NeglectedPlantDriesAndIsCleared()
        {
            var s = New(0);
            Plant(s, 0, Okey.Core.Career.Plant.Mint);
            var p = s.PotNow(0);
            Assert.AreEqual(Growing.Length(p), 864);
            s.Data.craft.garden.pots[0].Moisture = 2;
            Later(s, 600);
            Assert.AreEqual(0, s.PotNow(0).Health);
            Assert.IsFalse(s.Reap(s.PotNow(0), out _, out _));
            Assert.IsTrue(s.ClearPot(0, out _));
            Assert.IsFalse(s.PotNow(0).Filled);
        }

        [Test]
        public void HerbsGoToTheExtrasShelf()
        {
            var s = New(0);
            Plant(s, 0, Okey.Core.Career.Plant.Mint);
            Later(s, 430);
            Water(s, 0);
            Later(s, 440);
            int had = s.Shelf(0);
            var got = Reap(s, 0);
            Assert.IsFalse(got.Leaf);
            Assert.AreEqual(had + got.Count, s.Shelf(0));
            Assert.AreEqual(3, got.Count);
        }

        [Test]
        public void GrownGoodsAreNotSold()
        {
            var s = New();
            Assert.IsFalse(s.BuyLeaves(Brew.Tobacco));
            Assert.IsFalse(s.BuyHotLeaves(Brew.Tobacco));
            for (int i = CareerState.FirstGrown; i < CareerState.Extras.Length; i++) Assert.IsFalse(s.BuyExtra(i), CareerState.Extras[i].Name);
            Assert.AreEqual(0, s.Leaves(Brew.Tobacco));
            s.Data.craft.leaf[(int)Brew.Tobacco] = 1;
            int id = s.Cook(Brew.Tobacco, new int[0], .7f, out _);
            Assert.GreaterOrEqual(id, 0);
            Assert.IsFalse(s.ForemanCan(id), "usta saksıda yetişeni bulamaz");
        }

        [Test]
        public void GearFitsOnlyAnEmptyPotAndOldPotComesBack()
        {
            var s = New();
            Assert.IsTrue(s.BuyGear(GrowGear.Clay));
            Assert.IsTrue(s.BuyGear(GrowGear.Self));
            Assert.IsTrue(s.FitGear(0, GrowGear.Clay, out _));
            Assert.AreEqual(0, s.Gear(GrowGear.Clay));
            Assert.IsTrue(s.FitGear(0, GrowGear.Self, out _));
            Assert.AreEqual(1, s.Gear(GrowGear.Clay), "eski saksı rafa döner");
            Plant(s, 0, Okey.Core.Career.Plant.Tea);
            Assert.IsFalse(s.FitGear(0, GrowGear.Clay, out _));
            Assert.AreEqual(1, s.Gear(GrowGear.Clay));
            // Kendinden sulamalı saksı alt sınırın altına inmez.
            Later(s, 1500);
            Assert.GreaterOrEqual(s.PotNow(0).Moisture, Growing.Plants[0].Low);
            Assert.AreEqual(1, s.PotNow(0).Health, .001f);
        }

        [Test]
        public void GoodSoilIsUsedOnceAndFeedRaisesYield()
        {
            var s = New();
            s.BuyGear(GrowGear.Soil);
            s.BuyGear(GrowGear.Feed);
            Plant(s, 0, Okey.Core.Career.Plant.Tea);
            Assert.AreEqual(0, s.Gear(GrowGear.Soil));
            Assert.IsTrue(s.FitGear(0, GrowGear.Feed, out string why), why);
            Assert.IsTrue(s.PotNow(0).Fed);
            Assert.AreEqual(0, s.Gear(GrowGear.Feed));
            Later(s, 700); Water(s, 0); Later(s, 760);
            Reap(s, 0);
            Assert.AreEqual(0, s.PotNow(0).Tools & (1 << (int)GrowGear.Soil | 1 << (int)GrowGear.Feed), "toprak ve gübre bir ekimliktir");
        }

        [Test]
        public void WrappingRaisesThePriceUnderTheSameName()
        {
            var s = New();
            s.BuyLeaves(Brew.Tea, 3);
            s.BuyExtra(0, 3);
            int id = s.Cook(Brew.Tea, new[] { 0 }, .9f, out _);
            Assert.AreEqual(id, s.Cook(Brew.Tea, new[] { 0 }, .9f, out _));
            int grade = s.Stock[0].grade, count = s.StockCount, book = s.RecipeCount;
            Assert.IsFalse(s.CanWrap(id, grade, Pack.Jar, out _), "kavanoz yok");
            Assert.IsTrue(s.BuyWraps(Pack.Jar, 5));
            Assert.IsTrue(s.BuyWraps(Pack.Box, 5));
            int jar = s.Wrap(id, grade, Pack.Jar, false, out string why), box = s.Wrap(id, grade, Pack.Box, true, out _);
            Assert.GreaterOrEqual(jar, 0, why);
            Assert.AreEqual(count - 1, s.StockCount, "acele işte biri ziyan olur");
            Assert.AreEqual(book, s.RecipeCount);
            int bag = s.PackPrice(new Packs { recipe = id, grade = grade }), inJar = s.PackPrice(new Packs { recipe = jar, grade = grade }), inBox = s.PackPrice(new Packs { recipe = box, grade = grade });
            Assert.That(inJar, Is.GreaterThan(bag));
            Assert.That(inBox, Is.GreaterThan(inJar));
            Assert.IsTrue(s.NameRecipe(id, "Kutay'ın Çayı"));
            StringAssert.StartsWith("Kutay'ın Çayı", s.PackName(box));
            Assert.IsFalse(s.CanWrap(jar, grade, Pack.Box, out _), "paketli mal yeniden paketlenmez");
            Assert.IsFalse(s.ForemanCan(jar));
            // Aynı tarif yeniden pişince açık mal olarak girer.
            Assert.AreEqual(id, s.Cook(Brew.Tea, new[] { 0 }, .9f, out bool fresh));
            Assert.IsFalse(fresh);
        }

        [Test]
        public void HelpersWorkEveryMorningForTheirWage()
        {
            var s = New();
            s.Data.money = 1000000;
            Assert.IsTrue(s.SetHand(GardenHand.Gardener, true));
            Assert.IsTrue(s.SetHand(GardenHand.Packer, true));
            Plant(s, 0, Okey.Core.Career.Plant.Tea);
            s.BuyLeaves(Brew.Tea, 1);
            int id = s.Cook(Brew.Tea, new int[0], .5f, out _);
            s.BuyWraps(Pack.Jar, 5);
            int leaves = s.Leaves(Brew.Tea);
            Later(s, 200);
            for (int d = 0; d < 2; d++) s.Morning();
            Assert.Greater(s.Leaves(Brew.Tea), leaves, "bahçıvan topladı");
            Assert.AreEqual((int)Okey.Core.Career.Plant.Tea, s.PotNow(0).PlantId, "yeniden ekti");
            Assert.AreEqual(1, s.PotNow(0).Health, .001f);
            Assert.AreEqual(3, s.Wraps(Pack.Jar), "sekiz paketten iki kavanoz çıktı");
            Assert.IsNotNull(s.GardenSaid);
            s.Data.money = 0;
            Assert.IsTrue(s.HasHand(GardenHand.Packer));
        }

        [Test]
        public void TwoFriendsCannotReapTheSamePotTwice()
        {
            var s = New(0);
            Plant(s, 0, Okey.Core.Career.Plant.Tea);
            Later(s, 700); Water(s, 0); Later(s, 760);
            var mine = s.PotNow(0);
            var his = s.PotNow(0);
            Assert.IsTrue(Growing.SkipClip(mine, out _) && Growing.SkipClip(his, out _));
            Assert.IsTrue(s.Reap(mine, out _, out _));
            int have = s.Leaves(Brew.Tea);
            Later(s, 5);
            Assert.IsFalse(s.Reap(his, out _, out string why));
            Assert.IsNotNull(why);
            Assert.IsFalse(s.KeepPot(his, out _));
            Assert.AreEqual(have, s.Leaves(Brew.Tea));
        }

        [Test]
        public void HandWorkMeasuresSteadinessAndSkips()
        {
            var bowl = new MixBowl();
            Assert.IsFalse(Packing.Stir(bowl, 1, 1, 1, .25f), "önce tezgâhı tut");
            Assert.IsTrue(bowl.Hold(1));
            Assert.IsFalse(bowl.Hold(2));
            for (int i = 0; i < 40 && bowl.Progress < 1; i++) Packing.Stir(bowl, 1, 1, 1, .25f);
            Assert.AreEqual(1, bowl.Progress);
            Assert.AreEqual(1, bowl.Score);
            var fast = new MixBowl();
            fast.Hold(1);
            Packing.Stir(fast, 1, 3, 1, 1);
            Assert.AreEqual(0, fast.Progress);
            Assert.AreEqual(.5f, fast.Score, .001f);
            Packing.SkipStir(fast, 1);
            Assert.Less(fast.Score, .2f);

            var w = new PackBench { Package = Pack.Jar };
            w.Hold(1);
            Assert.IsFalse(Packing.Seal(w, 1, .5f), "boş kap kapanmaz");
            Assert.IsTrue(Packing.Weigh(w, 1, 98));
            Assert.IsTrue(w.Perfect);
            Assert.IsTrue(Packing.Seal(w, 1, .6f) && !w.Closed && Packing.Seal(w, 1, .6f) && w.Closed);
            Assert.IsTrue(Packing.Label(w, 1) && w.Labeled && !w.Skipped);
        }
    }
}
