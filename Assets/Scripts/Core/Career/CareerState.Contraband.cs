using System;

namespace Okey.Core.Career
{
    /// <summary>Kaçak malla ilgili kayıt.</summary>
    [Serializable]
    public sealed class ContrabandData
    {
        public int[] leaf = new int[0];     // kaçak ana malzeme, Brew sırasıyla
        public long dirty;                  // kayıt dışı para: kasadan geçmeden harcanmaz
        public int washDay = -1;
        public long washed, washedAll;      // bugün ve toplam kasadan geçen
        public int treat = -1;              // memura son ikram edilen gün
        public int searches, caught, slipped, escapes;
    }

    /// <summary>Üst aramasının sonu: Fined malı ve cezayı bırakıp yoluna gider, Caught geceyi nezarethanede geçirir.</summary>
    public enum SearchEnd { Clean, Hidden, Fined, Caught }

    // Evde elle yapılan her mal yasaktır: sokakta taşırken polisin gözüne batan aranır, çantası boşaltılır. Kaçak ana malzemeden yapılanı daha
    // da ağırdır: yarı fiyata mal olur, bir buçuk katına satılır, kazancı mekânın kasasından geçmeden harcanmaz, yakalanan içeri girer.
    public sealed partial class CareerState
    {
        public const int HotFame = 8, WashCut = 10, HotFineBase = 1500, HotFineEach = 90, HomeFineBase = 250, HomeFineEach = 25, TreatChance = 30;
        public const float HotWorth = 1.5f;

        ContrabandData Hot
        {
            get
            {
                var h = Data.contraband ??= new ContrabandData();
                Fill(ref h.leaf, BrewNames.Length);
                return h;
            }
        }

        public bool HotOpen => Data.fame >= HotFame;
        public long Dirty => Hot.dirty;
        public bool IsHot(int recipe) => Craft.book[recipe].hot;
        public int HotLeaves(Brew brew) => Hot.leaf[(int)brew];
        public static int HotCost(Brew brew) => BrewCost[(int)brew] / 2 / 5 * 5;
        /// <summary>Çantadaki kaçak paket.</summary>
        public int HotCarried { get { int n = 0; foreach (var p in Craft.bag) if (IsHot(p.recipe)) n += p.count; return n; } }

        /// <summary>Kaçak ana malzeme: önce kayıt dışı paradan, yetmezse cepten.</summary>
        public bool BuyHotLeaves(Brew brew)
        {
            int cost = HotCost(brew);
            if (!Running || GrownOnly(brew) || !HotOpen || !BrewOpen(brew) || Hot.dirty + Data.money < cost) return false;
            int under = (int)Math.Min(cost, Hot.dirty);
            Hot.dirty -= under;
            if (cost > under)
            {
                Note("Nakit");
                Data.money -= cost - under;
                Note("Malzeme");
            }
            Hot.leaf[(int)brew]++;
            return true;
        }

        // Elden satışın parası: kaçak malınki kayıt dışına yazılır.
        void Earn(int recipe, int pay)
        {
            if (IsHot(recipe)) { Hot.dirty += pay; return; }
            Note("Nakit");
            Data.money += pay;
            Note("El emeği");
            Pool(pay);
        }

        // ---------- Kasadan geçirme ----------

        /// <summary>Bir günde kasalardan geçebilecek para: her mekân ve işyeri kendi boyunca örter.</summary>
        public long WashLimit
        {
            get
            {
                long n = 0;
                if (HasSite(CraftPlace.Sweet)) n += 2000;
                if (HasSite(CraftPlace.Works)) n += 4000;
                foreach (var v in Venues) n += v.Kind switch { VenueKind.Kiraathane => 3000, VenueKind.Kahvehane => 6000, _ => 25000 };
                foreach (var f in OwnFirms) n += DailyOf((FirmKind)f.kind, f.level);
                return n;
            }
        }
        public long WashLeft => Math.Max(0, WashLimit - (Hot.washDay == Data.day ? Hot.washed : 0));

        /// <summary>Kayıt dışı parayı kasadan geçirir; yüzde onu vergiye gider. Dönen: cebe giren.</summary>
        public long Wash(long amount)
        {
            amount = Math.Min(amount, Math.Min(Hot.dirty, WashLeft));
            if (!Running || amount <= 0) return 0;
            if (Hot.washDay != Data.day) (Hot.washDay, Hot.washed) = (Data.day, 0);
            Hot.washed += amount;
            Hot.washedAll += amount;
            Hot.dirty -= amount;
            long clean = amount - amount * WashCut / 100;
            Note("Nakit");
            Data.money += clean;
            Note("Kasadan geçen");
            return clean;
        }

        // ---------- Polis ----------

        /// <summary>
        /// Mal taşıyanın devriyeyi saniyede ne kadar şüphelendirdiği; 1'e varınca durdurulur. Yakında, koşarken, üstünde tuhaf bir hâl
        /// varken ve çanta doluyken hızlanır; kaçak malzemeden yapılmamış mal daha az göze batar. 14 metreden uzakta, çanta boşken 0'dır.
        /// </summary>
        public float Suspicion(float metres, bool running)
        {
            int packs = CarryCount;
            if (packs == 0 || metres > 14) return 0;
            float k = .05f + .30f * (1 - metres / 14);
            if (HotCarried == 0) k *= .6f;
            if (running) k *= 1.7f;
            if ((TripsNow & LoudTrips) != 0) k *= 1.6f;
            return k * (1 + Math.Min(1, packs / 60f)) * (1 + Police.heat * .25f);
        }
        const int LoudTrips = 1 << (int)Trip.Tiny | 1 << (int)Trip.Giant | 1 << (int)Trip.Giggle | 1 << (int)Trip.Meow | 1 << (int)Trip.Glitter | 1 << (int)Trip.Disco | 1 << (int)Trip.Bouncy | 1 << (int)Trip.Dragon | 1 << (int)Trip.Bubble | 1 << (int)Trip.Snore | 1 << (int)Trip.Tickle;

        /// <summary>Çantadaki malın cezası; aranma kademesi ve polisteki iz artırır.</summary>
        public int HotFine
        {
            get
            {
                int hot = HotCarried;
                float sum = (hot > 0 ? HotFineBase + HotFineEach * hot : HomeFineBase) + HomeFineEach * (CarryCount - hot);
                return (int)Math.Round(sum * (1 + Police.heat * .4f + .25f * Math.Max(0, Wanted - 1)) / 50) * 50;
            }
        }
        /// <summary>Yakalanan içeri girer mi? Kaçak malzemeli mal ya da ikinci kademeden aranmak yeter.</summary>
        public bool Jailable => HotCarried > 0 || Wanted >= 2;
        /// <summary>Gizli gözlü bavulda malın aramada görünmeme olasılığı.</summary>
        public float HideChance => Satchel == Satchels.Length - 1 ? .5f : 0;

        /// <summary>Üst araması. Bulunan bütün mal gider, ceza kesilir; ağırsa gecesi nezarethanededir. roll 0–1 arası zardır.</summary>
        public SearchEnd Search(float roll, out int taken, out int fine)
        {
            (taken, fine) = (CarryCount, 0);
            Hot.searches++;
            // Boş çantayla ama koşarak kaçan da ifadeye götürülür.
            if (taken == 0) { ClearWanted(); return SearchEnd.Clean; }
            if (roll < HideChance) { Hot.slipped++; taken = 0; ClearWanted(); return SearchEnd.Hidden; }
            bool jail = Jailable;
            fine = HotFine;
            Craft.bag.Clear();
            Hot.caught++;
            Police.towed = jail;
            PayStop(fine, "Kaçak mal cezası");
            Police.heat = Math.Min(3, Police.heat + (jail ? .5f : .25f));
            ClearWanted();
            return jail ? SearchEnd.Caught : SearchEnd.Fined;
        }

        /// <summary>Memura yenilen: çantadaki mal gider, cezası kesilir, geceyi içeride geçirir. Dönen: ceza.</summary>
        public int Subdue()
        {
            int fine = CopFine + HotFine;
            Craft.bag.Clear();
            Hot.caught++;
            Police.towed = true;
            PayStop(fine, "Memura mukavemet cezası");
            Police.heat = Math.Min(3, Police.heat + .5f);
            ClearWanted();
            return fine;
        }
        public const int CopFine = 1200;

        /// <summary>Sokağın ortasında yapılan satışı birinin görüp polise haber verme olasılığı; gece yarıya iner.</summary>
        public float WitnessChance { get { float h = Data.minute / 60 % 24; return (h is >= 22 or < 6 ? .16f : .32f) + .04f * Police.heat; } }

        /// <summary>İkram: çantadaki, kaçak malzeme girmemiş bir paketle memurun gönlü alınır. Günde bir kez; ikinci kademeden aranana sökmez.</summary>
        public Packs Treat { get { foreach (var p in Craft.bag) if (!IsHot(p.recipe)) return p; return null; } }
        public bool CanTreat => Hot.treat != Data.day && Treat != null && Wanted < 2;
        public int TreatOdds => Math.Min(75, TreatChance + 7 * Title);
        public bool GiveTreat(float roll)
        {
            if (!CanTreat) return false;
            var p = Treat;
            Hot.treat = Data.day;
            TakeCarried(p.recipe, p.grade, 1);
            if (roll * 100 >= TreatOdds) return false;
            ClearWanted();
            return true;
        }

        /// <summary>Peşindekiler vazgeçti: ceza yazılmaz ama polis yüzünü unutmaz.</summary>
        public void Slipped()
        {
            Hot.escapes++;
            Police.heat = Math.Min(3, Police.heat + .5f);
        }
        public int HotEscapes => Hot.escapes;
    }
}
