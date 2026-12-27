using System;

namespace Okey.Core.Career
{
    /// <summary>Kavga kaydı: cepteki aletler ve son pusu. Kişiye aittir, ortak dünyaya girmez.</summary>
    [Serializable]
    public sealed class FightData
    {
        public int[] gear = new int[0];     // FightGear sırasıyla: sopada 1, ötekilerde kalan atım
        public int fights, wins;
        public int ambush = -1;             // son pusunun günü
        public int looted = -1, lootedBy;   // bugün cebi boşaltılan İnci adamları, bit bit
    }

    /// <summary>Kavganın kiminle olduğu: sonuçları değiştirir.</summary>
    public enum FoeKind { Passer, Buyer, Pearl, Ambush, Officer, Friend, Coach }

    // Sokak kavgasının sokağa ve cebe etkisi. Vuruşların kuralı StreetFight.cs'tedir.
    public sealed partial class CareerState
    {
        public const int BeatenBill = 900, BeatenMinutes = 120, StruckRegard = 25, GearMost = 24, AmbushRest = 2;

        FightData Fights
        {
            get
            {
                var f = Data.fight ??= new FightData();
                Fill(ref f.gear, StreetFight.Gears.Length);
                return f;
            }
        }

        // ---------- Aletler ----------

        /// <summary>Cepteki atım; sopada 1, çıplak elde hep 1.</summary>
        public int GearLeft(FightGear g) => g == FightGear.Fists ? 1 : Fights.gear[(int)g];
        public bool GearFull(FightGear g) => g == FightGear.Bat ? GearLeft(g) > 0 : GearLeft(g) + StreetFight.Gears[(int)g].Shots > GearMost;
        /// <summary>Sopa bir kez alınır; ötekiler atımlarıyla birikir.</summary>
        public bool BuyGear(FightGear g)
        {
            var info = StreetFight.Gears[(int)g];
            if (!Running || g == FightGear.Fists || GearFull(g) || Data.money < info.Price) return false;
            Note("Nakit");
            Data.money -= info.Price;
            Note("Kavga aleti");
            Fights.gear[(int)g] += Math.Max(1, info.Shots);
            return true;
        }
        /// <summary>Kavgada harcanan atım cepten düşer.</summary>
        public void SpendGear(FightGear g) { if (g is not (FightGear.Fists or FightGear.Bat)) Fights.gear[(int)g] = Math.Max(0, Fights.gear[(int)g] - 1); }

        // ---------- Sonuç ----------

        public int FightWins => Fights.wins;
        public int FightCount => Fights.fights;

        /// <summary>
        /// Sokaktaki birine el kalktı. Müşteri darılır ve o gün mal almaz, memura vurmak doğrudan ikinci kademeden aratır. seen: polis gördü.
        /// </summary>
        public void Struck(FoeKind kind, int who, bool seen)
        {
            if (kind is FoeKind.Coach or FoeKind.Friend) return;
            if (kind == FoeKind.Buyer)
            {
                BuyerDay(who);
                Warm(who, -StruckRegard);
                Shoppers.tries[who] = 0;
            }
            if (kind == FoeKind.Officer) { Commit(Crime.Fist); Commit(Crime.Fist); }
            else if (seen && kind != FoeKind.Ambush) Commit(Crime.Fist);
        }

        /// <summary>Kavga bitti. Kazanana ün yalnız İnci'nin adamından gelir; pusu savuşturulunca hınç azalır.</summary>
        public void FightDone(FoeKind kind, bool won)
        {
            if (kind == FoeKind.Coach) return;
            Fights.fights++;
            if (won) Fights.wins++;
            if (kind != FoeKind.Ambush) return;
            Fights.ambush = Data.day;
            Pearls.grudge = Math.Max(0, Pearls.grudge - 1);
            if (won) AddFame(1);
        }

        /// <summary>Bayılan İnci adamının cebi: günde bir kez biraz para, çantada yer varsa birkaç paket. thug: pusuya gelen adam. roll 0–1.</summary>
        public (int money, int packs) Loot(int man, bool thug, float roll)
        {
            var f = Fights;
            if (f.looted != Data.day) (f.looted, f.lootedBy) = (Data.day, 0);
            if (!CanLoot(man, thug)) return default;
            f.lootedBy |= 1 << (thug ? QuarterCount : man);
            int money = (int)(30 + 25 * PearlMen[man].Level + 90 * roll) / 5 * 5, packs = 0;
            Note("Nakit");
            Data.money += money;
            Note("Siyah İnci'nin cebinden");
            // Onların malı bizim ilk tarifin taklidi gibidir: en düşük kalite.
            if (Craft.book.Count > 0) packs = Math.Min(2 + (int)(roll * 2.99f), CarryRoom - CarryCount);
            if (packs > 0) Pocket(0, 0, packs);
            return (money, Math.Max(0, packs));
        }
        public bool CanLoot(int man, bool thug = false) => Fights.looted != Data.day || (Fights.lootedBy >> (thug ? QuarterCount : man) & 1) == 0;

        void Pocket(int recipe, int grade, int count)
        {
            var p = Carried(recipe, grade);
            if (p == null) Craft.bag.Add(p = new Packs { recipe = recipe, grade = grade });
            p.count += count;
        }

        // ---------- Pusu ----------

        /// <summary>
        /// Siyah İnci'nin pusu kurma olasılığı, oyun saatinde yüzde: ihbarın hıncı varken, çanta ya da cep doluyken. Tek kişi gelir, iki gün ara
        /// verir; anlaşma varken gelmez.
        /// </summary>
        public float AmbushOdds
        {
            get
            {
                if (!PearlOn || Dealt || InCell || Fights.ambush >= 0 && Data.day < Fights.ambush + AmbushRest) return 0;
                if (CarryCount < TollLeast && Data.money < 500) return 0;
                int most = 0;
                foreach (int g in Pearls.grip) most = Math.Max(most, g);
                float h = Data.minute / 60 % 24, night = h is >= 20 or < 5 ? 2 : 1;
                return night * (Pearls.grudge * 9 + (most >= PearlLure ? 4 : 0));
            }
        }
        /// <summary>Pusuya gelen adam: en güçlü olduğu semtinki; hınç büyüdükçe sertleşir.</summary>
        public int AmbushMan
        {
            get
            {
                int best = 0;
                for (int q = 1; q < QuarterCount; q++) if (Pearls.grip[q] > Pearls.grip[best]) best = q;
                return best;
            }
        }
        public int AmbushLevel => Math.Min(5, 1 + Pearls.grudge + Title / 3);

        /// <summary>Pusudan kaçıldı: bu iki gün yeniden gelmezler ama hınçları sürer.</summary>
        public void AmbushMissed() => Fights.ambush = Data.day;

        /// <summary>Pusuda yenilenin çantasının üçte biri gider. Dönen: giden paket.</summary>
        public int AmbushTakes()
        {
            int left = TollPacks, gone = left;
            while (left > 0 && Craft.bag.Count > 0)
            {
                var p = Craft.bag[0];
                int n = Math.Min(left, p.count);
                TakeCarried(p.recipe, p.grade, n);
                left -= n;
            }
            return gone - left;
        }
    }
}
