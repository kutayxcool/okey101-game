using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Ortak dünyanın eşitlenmesi: kurucu ve arkadaşların kopyaları, iletiler gecikse de aynı yerde buluşur.
    public class TestTreeSync
    {
        // Kurucu 0. sıradadır; iletiler her hatta sırayla ama gecikerek gider.
        sealed class Net
        {
            public readonly CareerData[] Data;
            public readonly TreeSync[] Sync;
            readonly Queue<List<string>>[] up, down;     // down: null, kendi gönderimizin sıraya girdiği an

            public Net(int n)
            {
                Data = Enumerable.Range(0, n).Select(_ => new CareerData()).ToArray();
                Sync = Data.Select((d, i) => new TreeSync(d, CareerState.WorldFields, i > 0)).ToArray();
                up = Data.Select(_ => new Queue<List<string>>()).ToArray();
                down = Data.Select(_ => new Queue<List<string>>()).ToArray();
            }

            void Spread(List<string> ops, int from)
            {
                for (int i = 1; i < Data.Length; i++) down[i].Enqueue(i == from ? null : ops);
            }

            public void Push(int i)
            {
                var ops = Sync[i].Take();
                if (ops.Count == 0) return;
                if (i == 0) Spread(ops, 0); else up[i].Enqueue(ops);
            }

            public bool Carry(int i, bool rising)
            {
                var q = rising ? up[i] : down[i];
                if (i == 0 || q.Count == 0) return false;
                var ops = q.Dequeue();
                if (rising) { Push(0); Sync[0].Apply(ops); Spread(ops, i); }
                else if (ops == null) Sync[i].Acked();
                else Sync[i].Apply(ops);
                return true;
            }

            public void Settle()
            {
                for (int round = 0; round < 4; round++)
                {
                    for (int i = 0; i < Data.Length; i++) Push(i);
                    bool any = true;
                    while (any)
                    {
                        any = false;
                        for (int i = 1; i < Data.Length; i++) { while (Carry(i, true)) any = true; }
                        for (int i = 1; i < Data.Length; i++) { while (Carry(i, false)) any = true; }
                    }
                }
            }

            public void Same()
            {
                string all = Sync[0].Dump();
                for (int i = 1; i < Data.Length; i++) Assert.AreEqual(all, Sync[i].Dump(), "kopya " + i);
            }
        }

        [Test]
        public void SayaclarToplanirKisiselOlanGitmez()
        {
            var n = new Net(3);
            n.Data[1].fame += 5;
            n.Data[2].fame += 7;
            n.Data[1].money = 99;
            n.Data[1].craft = new CraftData { shelf = new[] { 1, 0, 4 }, trips = 9 };
            n.Data[2].goods.Add(3);
            n.Settle();
            n.Same();
            Assert.AreEqual(12, n.Data[0].fame);
            Assert.AreEqual(new[] { 1, 0, 4 }, n.Data[2].craft.shelf);
            Assert.AreEqual(0, n.Data[0].craft.trips, "hâl kişiseldir");
            Assert.AreEqual(CareerState.StartMoney, n.Data[0].money, "nakit kişiseldir");
            CollectionAssert.AreEqual(new[] { 3 }, n.Data[1].goods);
        }

        [Test]
        public void AyniAndaKonanVeSatilanMalKaybolmaz()
        {
            var n = new Net(3);
            n.Data[0].craft = new CraftData();
            n.Data[0].craft.stock.Add(new Packs { recipe = 0, grade = 1, count = 4 });
            n.Settle();
            n.Data[1].craft.stock[0].count += 3;
            n.Data[2].craft.stock[0].count -= 2;
            n.Settle();
            n.Same();
            Assert.AreEqual(5, n.Data[0].craft.stock.Single().count);
            // Biri sonuncuyu satarken öteki yeni mal koyar.
            n.Data[1].craft.stock.Clear();
            n.Data[2].craft.stock[0].count += 6;
            n.Settle();
            n.Same();
            Assert.AreEqual(6, n.Data[1].craft.stock.Single().count);
        }

        [Test]
        public void AyniYereYazanlardanKurucununSirasindaSonraGelenKalir()
        {
            var n = new Net(3);
            n.Data[0].rides.Add(new RideData { model = 2, x = 1 });
            n.Settle();
            var bike = n.Data[2].rides[0];
            n.Data[1].rides[0].x = 5;
            n.Data[2].rides[0].x = 8;
            n.Push(2);
            n.Push(1);
            while (n.Carry(2, true)) { }
            n.Settle();
            n.Same();
            Assert.AreEqual(5, n.Data[0].rides[0].x);
            Assert.AreSame(bike, n.Data[2].rides[0], "araç yerinde güncellenir, yeniden yaratılmaz");
        }

        [Test]
        public void MetinKacislariVeBosDegerler()
        {
            var n = new Net(2);
            n.Data[1].craft = new CraftData { foremanStop = "a/b;c\\d\n\te" };
            n.Data[1].craft.book.Add(new Recipe { name = "Dayı/nın; harmanı", mix = new[] { 3, 1 } });
            n.Data[1].rides.Add(new RideData { model = 1, plate = "34 / A" });
            n.Data[1].venues.Add(new VenueData { kind = 1, troubleWho = null });
            n.Data[1].venues[0].staff.Add(new WorkerData { name = "Ali/Veli", bond = 61 });
            n.Data[1].venues[0].decor.items.Add(new DecorItem { id = 4, x = 1.25f, z = -3.5f, hue = 0x102030 });
            n.Data[1].venues[0].today.notes.Add("not/1;2");
            n.Settle();
            n.Same();
            Assert.AreEqual("a/b;c\\d\n\te", n.Data[0].craft.foremanStop);
            Assert.AreEqual("Dayı/nın; harmanı", n.Data[0].craft.book[0].name);
            Assert.AreEqual(61, n.Data[0].venues[0].staff[0].bond);
            Assert.AreEqual(-3.5f, n.Data[0].venues[0].decor.items[0].z);
            Assert.AreEqual("not/1;2", n.Data[0].venues[0].today.notes[0]);
            n.Data[0].craft = null;
            n.Settle();
            n.Same();
            Assert.IsNull(n.Data[1].craft);
        }

        [Test]
        public void BozukSatirlarDuzeniBozmaz()
        {
            var d = new CareerData();
            var s = new TreeSync(d, CareerState.WorldFields, false);
            string before = s.Dump();
            s.Apply(new[] { "", "=", "=yok/x\t1", "=fame", "~fame\tabc", "=money\t5", "#goods\t9", "+venues", "=venues/1/title\t3", "~craft/stock/x\t2", "=craft/shelf/zz\t1", "=craft/shelf/-4\t1", "?fame\t1" });
            d.craft = null;
            Assert.AreEqual(before, s.Dump());
            Assert.AreEqual(CareerState.StartMoney, d.money);
        }

        // Dört oyuncu aynı anda rastgele iş yapar, iletiler karışık sırayla varır: sonunda herkes aynı dünyayı görür.
        [Test]
        public void RastgeleIslerdeKopyalarBulusur([Range(1, 12)] int seed)
        {
            var dice = new Random(seed * 7919);
            var n = new Net(4);
            n.Data[0].craft = new CraftData();
            n.Data[0].venues.Add(new VenueData { kind = 0, stock = new int[6] });
            n.Data[0].home = new DecorData();
            for (int i = 0; i < 4; i++) n.Data[0].rides.Add(new RideData { model = i });
            n.Settle();
            for (int step = 0; step < 900; step++)
            {
                int who = dice.Next(4);
                var d = n.Data[who];
                switch (dice.Next(13))
                {
                    case 0: d.fame += dice.Next(-3, 6); break;
                    case 1: d.craft.stock.Add(new Packs { recipe = dice.Next(3), grade = dice.Next(3), count = 1 + dice.Next(9) }); break;
                    case 2: d.rides[dice.Next(d.rides.Count)].x = dice.Next(100); break;
                    case 3: d.home.items.Add(new DecorItem { id = dice.Next(5), x = dice.Next(9) }); break;
                    case 4: if (d.home.items.Count > 0) d.home.items[dice.Next(d.home.items.Count)].z = dice.Next(9); break;
                    case 5: if (d.home.items.Count > 0) d.home.items.RemoveAt(dice.Next(d.home.items.Count)); break;
                    case 6: d.venues[0].stock[dice.Next(6)] += dice.Next(1, 5); break;
                    case 7: d.venues[0].till += dice.Next(50); d.venues[0].price = new[] { dice.Next(9), dice.Next(9) }; break;
                    case 8: d.venues[0].open = !d.venues[0].open; break;
                    case 9: if (!d.venues[0].staff.Exists(w => w.name == "İşçi " + who)) d.venues[0].staff.Add(new WorkerData { name = "İşçi " + who, wage = step }); break;
                    case 10: d.venues[0].staff.RemoveAll(w => w.name == "İşçi " + who); break;
                    case 11: d.owed = Math.Max(0, d.owed - dice.Next(100)); break;
                    case 12: d.stones |= 1 << dice.Next(30); break;
                }
                for (int k = 0; k < 3; k++)
                {
                    int i = dice.Next(4);
                    if (dice.Next(3) == 0) n.Push(i); else n.Carry(i, dice.Next(2) == 0);
                }
            }
            n.Settle();
            // Aynı parçaya üç kişi birden dokunursa kopya ayrılabilir: özet farkı görülür, yalnız o alan onarılır.
            int torn = 0;
            for (int i = 1; i < 4; i++)
            {
                Assert.True(n.Sync[i].Quiet);
                for (int f = 0; f < n.Sync[i].Count; f++)
                {
                    if (n.Sync[i].Hash(f) == n.Sync[0].Hash(f)) continue;
                    torn++;
                    n.Sync[i].Repair(f, n.Sync[0].Whole(f));
                }
            }
            Assert.LessOrEqual(torn, 3, "onarım seyrek olmalı");
            n.Same();
            n.Data[2].fame += 4;
            n.Settle();
            n.Same();
        }

        // Yerinde değişen bir sınıf kimliksiz kalırsa iki kişi aynı anda dokununca parça kaybolur. Buraya yalnız hiç değişmeyen kayıtlar girer.
        [Test]
        public void ListsThatChangeInPlaceHaveKeys()
        {
            Assert.AreEqual("DecorItem KasaLine ReviewData SupplyData", string.Join(" ", TreeSync.Loose(CareerState.WorldFields)));
        }
    }
}
