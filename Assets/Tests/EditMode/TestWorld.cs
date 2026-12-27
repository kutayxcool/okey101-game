using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Ortak dünya: kurucunun kariyerine katılan arkadaşlar aynı evi, dükkânları ve borcu paylaşır; cepleri ayrıdır.
    public class TestWorld
    {
        sealed class World
        {
            public readonly CareerState Host;
            public readonly List<CareerState> Guests = new List<CareerState>();
            readonly TreeSync hub;
            readonly List<TreeSync> ends = new List<TreeSync>();
            readonly string id;

            public World(CareerState host)
            {
                Host = host;
                id = host.OpenWorld();
                hub = new TreeSync(host.Data, CareerState.WorldFields, false);
            }

            public CareerState Join(CareerData card = null)
            {
                Go();
                var all = Enumerable.Range(0, hub.Count).SelectMany(hub.Whole).ToList();
                var s = CareerState.Enter(card, id, all, Host.Data.day, Host.Data.minute, out var sync, out _);
                Guests.Add(s);
                ends.Add(sync);
                Go();
                return s;
            }

            void Spread(List<string> ops, int from)
            {
                if (ops.Count == 0) return;
                for (int i = 0; i < ends.Count; i++)
                {
                    if (i == from) { ends[i].Acked(); continue; }
                    Guests[i].ExportLive();
                    ends[i].Apply(ops);
                    Guests[i].Synced();
                    Guests[i].ImportLive();
                }
            }

            /// <summary>Herkesin değişikliği kurucuya, oradan ötekilere gider.</summary>
            public void Go()
            {
                Host.ExportLive();
                Spread(hub.Take(), -1);
                for (int i = 0; i < ends.Count; i++)
                {
                    Guests[i].ExportLive();
                    var ops = ends[i].Take();
                    if (ops.Count == 0) continue;
                    Host.ExportLive();
                    Spread(hub.Take(), -1);
                    hub.Apply(ops);
                    Host.Synced();
                    Host.ImportLive();
                    Spread(ops, i);
                }
            }

            public void Same()
            {
                Go();
                Go();
                for (int f = 0; f < hub.Count; f++)
                    for (int i = 0; i < ends.Count; i++)
                        if (hub.Hash(f) != ends[i].Hash(f)) Assert.AreEqual(hub.Dump(), ends[i].Dump(), CareerState.WorldFields[f]);
            }

            public void Clock(float minute)
            {
                Host.SetClock(minute);
                foreach (var g in Guests) g.SetClock(minute);
            }

            public void Dawn()
            {
                int day = Host.Data.day + 1;
                Host.WorldMorning(day);
                Go();
                Host.Morning();
                foreach (var g in Guests) g.Morning();
                Go();
            }
        }

        static CareerState Rich(long money = 200000)
        {
            var s = CareerState.New(0);
            s.Data.money = money;
            s.Data.fame = 400;
            s.Data.phone.model = 2;
            s.SeedVenues(5);
            s.SeedLife(5);
            return s;
        }

        [Test]
        public void ArkadasAyniDunyayaKendiCebiyleGelir()
        {
            var host = Rich();
            host.Data.goods.Add(CareerGoods.Sofa);
            host.Data.day = 9;
            var w = new World(host);
            var g = w.Join();
            Assert.AreEqual(CareerState.StartMoney, g.Money);
            Assert.True(g.Owns(CareerGoods.Sofa), "ev ortak");
            Assert.AreEqual(400, g.Fame);
            Assert.AreEqual(9, g.Data.day);
            g.Data.goods.Add(CareerGoods.Tv);
            g.AddFame(12);
            w.Same();
            Assert.True(host.Owns(CareerGoods.Tv));
            Assert.AreEqual(412, host.Fame);
            // Ayrılıp üç gün sonra dönünce cebi durur, harçlığı birikir.
            g.Data.money = 5000;
            var card = g.Data;
            w = new World(host);
            host.Data.day = 12;
            var back = w.Join(card);
            Assert.AreEqual(8000, back.Money);
            Assert.AreEqual(12, back.Data.day);
            // Başka bir dünyada cebi sıfırdan başlar.
            Assert.AreEqual(CareerState.StartMoney, new World(Rich()).Join(card).Money);
        }

        [Test]
        public void OrtakHesapVeBorc()
        {
            var host = Rich(1000);
            host.Data.day = 6;
            var w = new World(host);
            var g = w.Join();
            g.Data.money = 40000;
            Assert.False(g.Deposit(50000, "Ali"));
            Assert.True(g.Deposit(30000, "Ali"));
            Assert.False(g.Withdraw(30001, "Ali"));
            w.Same();
            Assert.AreEqual(30000, host.Data.kasa);
            Assert.AreEqual("Ali", host.Data.kasaBook[0].who);
            Assert.True(host.Withdraw(1000, "Veli"));
            w.Dawn(); // pazartesi: borç ortak hesaptan
            w.Same();
            Assert.AreEqual(1, g.Data.paidWeeks);
            Assert.AreEqual(4000, g.Data.kasa);
            Assert.AreEqual(1000 + 1000 + CareerState.DailyMoney, host.Money);
            Assert.AreEqual(10000 + CareerState.DailyMoney, g.Money);
            Assert.AreEqual(CareerState.WeeklyDebt, g.Owed);
            Assert.True(host.Shouts.Exists(x => x.from == "Alacaklı"));
            // Aynı sabah iki kez işlemez.
            long kasa = host.Data.kasa;
            host.WorldMorning(host.Data.day);
            Assert.AreEqual(kasa, host.Data.kasa);
        }

        [Test]
        public void BorcOdenemezseKariyerHerkesIcinBiter()
        {
            var host = Rich(100);
            host.Data.day = 6;
            var w = new World(host);
            var g = w.Join();
            w.Dawn();
            Assert.AreEqual(CareerPhase.Lost, host.Phase);
            Assert.AreEqual(CareerPhase.Lost, g.Phase);
        }

        [Test]
        public void KurucuTekBasinaSurdururkenHesapKorunur()
        {
            var host = Rich(50000);
            host.OpenWorld();
            host.Deposit(20000, "Ali");
            host.LeaveTown();
            Assert.False(host.InWorld);
            long money = host.Money;
            var r = host.Morning();
            Assert.AreEqual(1, host.Data.day);
            Assert.AreEqual(1, host.Data.worldDay);
            Assert.AreEqual(money + CareerState.DailyMoney, host.Money);
            Assert.AreEqual(20000, host.Data.kasa);
            Assert.AreEqual(CareerState.DailyMoney, r.Allowance);
            Assert.True(host.Pass(1) == false && host.Data.minute > CareerState.RestedMinute, "saat yine yürür");
        }

        // Dükkânı bir gün boyunca iki bilgisayar birlikte işletir: biri yürütür, öteki servis yapar; ortada iş kalmaz.
        [Test]
        public void DukkanIkiEldenIsler([Values(0, 1)] int runner)
        {
            var host = Rich(3000000);
            var w = new World(host);
            var shop = host.BuyVenue(VenueKind.Kahvehane, 0, 0, out var why);
            Assert.NotNull(shop, why);
            Assert.True(shop.Order(Enumerable.Range(0, VenueMenu.Count).Where(shop.OnMenu).Select(i => (i, 60)).ToList(), out why), why);
            var g = w.Join();
            var his = g.VenueOf(VenueKind.Kahvehane);
            Assert.NotNull(his);
            var (runs, helps) = runner == 0 ? (shop, his) : (his, shop);
            (runs.Runs, helps.Runs) = (true, false);
            runs.Company = true;
            helps.Present = true;
            w.Clock(CareerState.WakeMinute + 60);
            Assert.True(helps.Flip(out why), why);
            w.Go();
            Assert.True(runs.D.open);
            long till = shop.D.till;
            int served = 0, cleared = 0, most = 0;
            for (float m = CareerState.WakeMinute + 60; m < CareerState.WakeMinute + 400; m += .5f)
            {
                w.Clock(m);
                host.RunVenues();
                g.RunVenues();
                w.Go();
                most = Math.Max(most, helps.Parties.Count);
                Assert.AreEqual(runs.Parties.Count, helps.Parties.Count);
                if (!helps.PotReady && !helps.Brewing) helps.Brew(out _);
                foreach (var t in helps.Tables)
                {
                    if (t.Dirty) { helps.Clear(t); cleared++; }
                    if (t.Guests == null) continue;
                    foreach (var o in t.Guests.Guests) if (o.Waits && !helps.Tray.Contains(o.Item)) helps.Fill(o.Item);
                    served += helps.Serve(t);
                    helps.Spill();
                }
                w.Go();
            }
            w.Same();
            Assert.Greater(most, 1);
            Assert.Greater(served, 20);
            Assert.Greater(cleared, 3);
            Assert.AreEqual(served, shop.D.today.served);
            Assert.AreEqual(shop.D.today.sales, his.D.today.sales);
            Assert.Greater(shop.D.till, till);
            long cash = shop.D.till, had = g.Money;
            Assert.AreEqual(cash, his.EmptyTill());
            w.Same();
            Assert.AreEqual(0, shop.D.till);
            Assert.AreEqual(had + cash, g.Money, "kasayı boşaltan cebine koyar");
        }

        [Test]
        public void DukkanDevredilinceMusteriKalir()
        {
            var host = Rich(3000000);
            var w = new World(host);
            var shop = host.BuyVenue(VenueKind.Kiraathane, 0, 0, out _);
            var g = w.Join();
            var his = g.VenueOf(VenueKind.Kiraathane);
            his.Runs = false;
            shop.Company = his.Company = true;
            w.Clock(700);
            host.RunVenues(); // kapalı geçen sabah işlensin, müşteri açıldıktan sonra gelsin
            Assert.True(shop.Flip(out var why), why);
            float m = 700;
            for (; m < 900 && !shop.Parties.Any(p => p.Guests.Any(x => x.Step != GuestStep.Walking)); m += .5f) { w.Clock(m); host.RunVenues(); g.RunVenues(); w.Go(); }
            int inside = shop.Parties.Count;
            Assert.Greater(inside, 0, $"açık={shop.D.open} saat={shop.Minute} masa={shop.Tables.Count} gelen={shop.D.today.guests} yoğunluk={shop.Traffic}");
            (shop.Runs, his.Runs) = (false, true);
            CollectionAssert.AreEquivalent(shop.Parties.Select(p => p.Id), his.Parties.Select(p => p.Id));
            for (float end = m + 60; m < end; m += .5f) { w.Clock(m); host.RunVenues(); g.RunVenues(); w.Go(); }
            Assert.AreEqual(his.Parties.Select(p => p.Id).Distinct().Count(), his.Parties.Count);
            Assert.Greater(his.D.today.guests, 0);
            w.Same();
        }

        // Üç kişi haftalarca aynı dünyada rastgele iş yapar: kopyalar hep aynı kalır, para yoktan var olmaz.
        [Test]
        public void HaftalarcaRastgeleOyun([Range(1, 4)] int seed)
        {
            var dice = new Random(seed * 31);
            var host = Rich(600000);
            host.SeedVenues(seed);
            var w = new World(host);
            host.BuyVenue(VenueKind.Kiraathane, 0, 0, out _);
            w.Join().Data.money = 80000;
            w.Join().Data.money = 80000;
            var all = new[] { host, w.Guests[0], w.Guests[1] };
            foreach (var g in w.Guests) foreach (var v in g.Venues) v.Runs = false;
            for (int day = 0; day < 9 && host.Running; day++)
            {
                for (float m = CareerState.WakeMinute; m < 1500; m += 45)
                {
                    w.Clock(m);
                    foreach (var s in all)
                    {
                        s.RunVenues();
                        s.SellersRun();
                        switch (dice.Next(9))
                        {
                            case 0: s.Data.goods.Add(dice.Next(6)); break;
                            case 1: s.BuyExtra(dice.Next(3), 1 + dice.Next(3)); break;
                            case 2: s.Cook((Brew)dice.Next(2), new[] { dice.Next(3) }, .8f, out _); break;
                            case 3: s.Deposit(dice.Next(3000), "a"); break;
                            case 4: s.Withdraw(dice.Next(2000), "b"); break;
                            case 5: if (s.VenueOf(VenueKind.Kiraathane) is { } v && !v.D.open) v.Flip(out _); break;
                            case 6: s.VenueOf(VenueKind.Kiraathane)?.EmptyTill(); break;
                            case 7: s.AddFame(dice.Next(4)); break;
                            case 8: s.VenueOf(VenueKind.Kiraathane)?.SetPrice(VenueMenu.Tea, 5 + dice.Next(20)); break;
                        }
                        if (dice.Next(2) == 0) w.Go();
                    }
                }
                w.Dawn();
                w.Same();
                Assert.GreaterOrEqual(host.Data.kasa, 0);
                foreach (var s in all) Assert.GreaterOrEqual(s.Money, 0);
            }
            Assert.AreEqual(all[1].Data.craft?.stock.Sum(p => p.count), host.Data.craft?.stock.Sum(p => p.count));
        }

        [Test]
        public void PotsAndPacksAreShared()
        {
            var w = new World(new CareerState(new CareerData { introSeen = true, money = 5000, fame = 40, minute = 9 * 60 }));
            Assert.IsNotNull(w.Host.PotNow(0));
            var guest = w.Join(new CareerData { introSeen = true, money = 5000 });
            Assert.IsNotNull(guest.PotNow(0), "arkadaş pencere saksısını görür");
            w.Go();
            Assert.IsNotNull(w.Host.PotNow(0), "kurucunun saksısı yerinde");
            var p = w.Host.PotNow(0);
            Assert.IsTrue(Growing.SkipFill(p, out var why) && Growing.SkipSow(p, Plant.Tea, 40, out why) && w.Host.KeepPot(p, out why), why);
            w.Go();
            Assert.AreEqual((int)Plant.Tea, guest.PotNow(0).PlantId);
            Assert.AreEqual(1, guest.Seeds(Plant.Tea));
            // Aynı anda: biri saksı ve kavanoz alır, öbürü sular ve tohum alır.
            Assert.IsTrue(w.Host.BuyPot(out why), why);
            Assert.IsTrue(w.Host.BuyWraps(Pack.Jar, 5));
            Assert.IsTrue(w.Host.BuySeed(Plant.Tea));
            p = guest.PotNow(0);
            Assert.IsTrue(Growing.SkipPour(p, out why) && guest.KeepPot(p, out why), why);
            Assert.IsTrue(guest.BuySeed(Plant.Tea, 2) && guest.BuyWraps(Pack.Jar, 5));
            w.Go();
            foreach (var s in new[] { w.Host, guest })
            {
                Assert.IsTrue(s.PotNow(0).Watered && s.HasPot(1));
                Assert.AreEqual(4, s.Seeds(Plant.Tea));
                Assert.AreEqual(10, s.Wraps(Pack.Jar));
            }
            var raw = w.Host.Data.craft.garden.pots.Find(o => o.Spot == 0);
            (raw.Growth, raw.Elapsed, raw.Balanced) = (1, 1440, 1440);
            w.Go();
            int had = w.Host.Leaves(Brew.Tea);
            p = guest.PotNow(0);
            Assert.IsTrue(Growing.SkipClip(p, out why) && guest.Reap(p, out _, out why), why);
            w.Go();
            Assert.Greater(w.Host.Leaves(Brew.Tea), had);
            Assert.AreEqual(-1, w.Host.PotNow(0).PlantId);
            w.Same();
        }
    }
}
