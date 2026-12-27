using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>Bahçe işine tutulan yardımcılar; bit sırası kayıttadır.</summary>
    public enum GardenHand { Gardener, Packer, Runner }

    [Serializable]
    public sealed class GardenData
    {
        public List<PotData> pots = new List<PotData>();
        public int[] seeds, gear;   // tohumlar (Growing.Plants) ve boşta duran aletler (Growing.Tools)
        public int[] good;          // rafta duran, evde yetişmiş ana malzemenin kalite toplamı (Brew)
        public int[] wraps;         // boş kavanoz ve kutu
        public int hands;           // GardenHand bitleri
        public int grown, died, packed; // toplanan, kuruyan saksı; elle paketlenen kap
        public string said;         // yardımcıların bu sabahki sözü
        public bool started;
    }

    public readonly struct HandKind
    {
        public readonly string Name, Line;
        public readonly int Wage, Fame;
        public HandKind(string name, int wage, int fame, string line) => (Name, Wage, Fame, Line) = (name, wage, fame, line);
    }

    /// <summary>Bir saksıdan toplanan: ana malzeme partisi ya da katkı birimi.</summary>
    public readonly struct Reaped
    {
        public readonly int Plant, Count, Quality;
        public readonly bool Leaf;
        public Reaped(int plant, int count, int quality, bool leaf) => (Plant, Count, Quality, Leaf) = (plant, count, quality, leaf);
    }

    // Saksıda yetiştirme ve paketleme. Toplanan yaprak ocağın ana malzemesi, otlar katkı olur; mal kavanoza ya da kutuya girince pahalanır.
    // Nem ve büyüme kayda her dakika yazılmaz: saksının hâli, kayıttaki son andan bugüne hesaplanır (PotNow).
    public sealed partial class CareerState
    {
        /// <summary>0: evin penceresi, 1–9: arka odanın üç tezgâhı.</summary>
        public const int PotSpots = 10, PotPrice = 120;
        /// <summary>Bir kavanoza ya da kutuya giren paket.</summary>
        public const int WrapPacks = 4;
        /// <summary>Bir elde en çok hazırlanan kap ve geçen oyun dakikası.</summary>
        public const int WrapHand = 3, WrapMinutes = 15;
        public static readonly string[] WrapNames = { "Poşet", "Kavanoz", "Kutu" };
        public static readonly int[] WrapCost = { 0, 12, 26 };
        public static readonly int[] WrapFame = { 0, 0, 15 };
        public static readonly float[] WrapWorth = { 1, 1.15f, 1.3f };

        public static readonly HandKind[] GardenHands =
        {
            new HandKind("Bahçıvan", 140, 15, "Saksıları sular, olgunu toplar, aynısını yeniden eker."),
            new HandKind("Paketçi", 110, 20, "Her sabah eldeki kaplar yettiğince paketler."),
            new HandKind("Taşıyıcı", 160, 30, "Zuladaki malı semtlerdeki adamlarına dağıtır."),
        };

        /// <summary>Bitkinin üretimdeki karşılığı: ana malzemeyse Brew, katkıysa Extras sırası.</summary>
        static readonly (bool leaf, int index)[] plantGoods =
        {
            (true, (int)Brew.Tea), (true, (int)Brew.Coffee), (false, 0), (false, 18), (false, 16), (false, 19), (false, 20), (false, 21), (false, 22), (false, 23), (true, (int)Brew.Tobacco)
        };
        public static (bool leaf, int index) GoodsOf(Plant plant) => plantGoods[(int)plant];

        GardenData Garden
        {
            get
            {
                var g = Craft.garden ??= new GardenData();
                g.pots ??= new List<PotData>();
                Fill(ref g.seeds, Growing.Plants.Length);
                Fill(ref g.gear, Growing.Tools.Length);
                Fill(ref g.good, BrewNames.Length);
                Fill(ref g.wraps, 2);
                if (!g.started && !Follows)
                {
                    // Herkes pencerede tek saksı ve üç tohumla başlar.
                    g.started = true;
                    g.pots.Add(new PotData { Spot = 0, Minute = GardenClock });
                    g.seeds[(int)Plant.Tea] = 2;
                    g.seeds[(int)Plant.Mint] = 1;
                }
                return g;
            }
        }
        int GardenClock => Data.day * 1440 + (int)Data.minute;

        public int PotCount => Garden.pots.Count;
        public int Grown => Garden.grown;
        public int Seeds(Plant plant) => Garden.seeds[(int)plant];
        public int Gear(GrowGear tool) => Garden.gear[(int)tool];
        public int Wraps(Pack pack) => pack == Pack.Bag ? int.MaxValue : Garden.wraps[(int)pack - 1];
        public bool PlantOpen(Plant plant) => Data.fame >= Growing.Plants[(int)plant].Fame;
        public bool GearOpen(GrowGear tool) => Data.fame >= Growing.Tools[(int)tool].Fame;
        public string GardenSaid => string.IsNullOrEmpty(Garden.said) ? null : Garden.said;

        // ---------- Saksılar ----------

        PotData RawPot(int spot) => Garden.pots.Find(p => p.Spot == spot);
        public bool HasPot(int spot) => RawPot(spot) != null;

        /// <summary>Saksının şu anki hâli: kopyadır, üstünde oynanabilir. Saksı yoksa null.</summary>
        public PotData PotNow(int spot)
        {
            var raw = RawPot(spot);
            if (raw == null) return null;
            var p = raw.Copy();
            if (Garden.gear[(int)GrowGear.Shears] > 0) p.Tools |= 1 << (int)GrowGear.Shears; // makas elde durur, her saksıya yarar
            Growing.Advance(p, Math.Max(p.Minute, GardenClock), out _, HasHand(GardenHand.Gardener));
            return p;
        }

        /// <summary>Üstünde çalışılmış kopyayı yerine koyar; ekilen tohum ve dökülen iyi toprak bu sırada harcanır.</summary>
        public bool KeepPot(PotData p, out string why)
        {
            var g = Garden;
            var raw = p == null ? null : RawPot(p.Spot);
            why = null;
            if (!Running || raw == null) { why = "Saksı bulunamadı."; return false; }
            // Ortak dünyada iki kişi aynı saksıya uzanırsa önce bitiren geçerlidir.
            if (raw.PlantId >= 0 && p.PlantId >= 0 && raw.PlantedAt != p.PlantedAt || raw.PlantId < 0 && p.PlantId >= 0 && p.PlantedAt < raw.Minute)
            { why = "Bu saksıyla arkadaşın ilgilenmiş."; return false; }
            if (raw.PlantId < 0 && p.PlantId >= 0)
            {
                if (g.seeds[p.PlantId] < 1) { why = "Bu tohumdan kalmadı."; return false; }
                g.seeds[p.PlantId]--;
            }
            if (!raw.Filled && p.Filled && g.gear[(int)GrowGear.Soil] > 0 && (p.Tools >> (int)GrowGear.Soil & 1) == 0)
            {
                g.gear[(int)GrowGear.Soil]--;
                p.Tools |= 1 << (int)GrowGear.Soil;
            }
            var kept = p.Copy();
            kept.Tools &= ~(1 << (int)GrowGear.Shears);
            g.pots[g.pots.IndexOf(raw)] = kept;
            return true;
        }

        /// <summary>Yeni saksının konacağı ilk boş yer; doluysa −1.</summary>
        public int FreeSpot { get { for (int i = 0; i < PotSpots; i++) if (!HasPot(i)) return i; return -1; } }

        public bool BuyPot(out string why)
        {
            var g = Garden;
            why = !Running ? "Kariyer bitti." : g.pots.Count >= PotSpots ? "Bütün yerler dolu." : Data.money < PotPrice ? $"{PotPrice - Data.money:N0} daha lazım." : null;
            if (why != null) return false;
            GardenPay(PotPrice);
            g.pots.Add(new PotData { Spot = FreeSpot, Minute = GardenClock });
            return true;
        }

        public bool BuySeed(Plant plant, int count = 1)
        {
            long cost = (long)Growing.Plants[(int)plant].Price * count;
            if (!Running || count < 1 || !PlantOpen(plant) || Data.money < cost) return false;
            GardenPay(cost);
            Garden.seeds[(int)plant] += count;
            return true;
        }

        public bool BuyGear(GrowGear tool)
        {
            int cost = Growing.Tools[(int)tool].Price;
            if (!Running || !GearOpen(tool) || Data.money < cost || tool == GrowGear.Shears && Gear(tool) > 0) return false;
            GardenPay(cost);
            Garden.gear[(int)tool]++;
            return true;
        }

        public bool BuyWraps(Pack pack, int count = 1)
        {
            long cost = (long)WrapCost[(int)pack] * count;
            if (!Running || pack == Pack.Bag || count < 1 || Data.fame < WrapFame[(int)pack] || Data.money < cost) return false;
            GardenPay(cost);
            Garden.wraps[(int)pack - 1] += count;
            return true;
        }

        void GardenPay(long cost)
        {
            Note("Nakit");
            Data.money -= cost;
            Note("Bahçe");
        }

        /// <summary>Boş saksıya alet takar; saksının kendisi değişirse eskisi rafa döner. Gübre büyüyen bitkiye verilir.</summary>
        public bool FitGear(int spot, GrowGear tool, out string why)
        {
            var g = Garden;
            var p = PotNow(spot);
            why = "Elinde bu aletten yok.";
            if (p == null || g.gear[(int)tool] < 1 || tool is GrowGear.Shears or GrowGear.Soil) return false;
            if (tool == GrowGear.Feed)
            {
                if (p.Fed) { why = "Bu saksı gübrelendi."; return false; }
                p.Tools |= 1 << (int)GrowGear.Feed;
                if (!Growing.Feed(p, out why)) return false;
            }
            else
            {
                int old = p.Tools & 7;
                if (!Growing.Equip(p, tool, Data.fame, out why)) return false;
                if ((int)tool < 3) for (int i = 0; i < 3; i++) if ((old >> i & 1) == 1) g.gear[i]++;
            }
            g.gear[(int)tool]--;
            return KeepPot(p, out why);
        }

        /// <summary>Parçaları toplanmış saksıyı boşaltır; ürün rafa girer.</summary>
        public bool Reap(PotData p, out Reaped got, out string why)
        {
            got = default;
            var raw = p == null ? null : RawPot(p.Spot);
            if (raw == null) { why = "Saksı bulunamadı."; return false; }
            if (raw.PlantId != p.PlantId || raw.PlantedAt != p.PlantedAt) { why = "Bu saksıyla arkadaşın ilgilenmiş."; return false; }
            int plant = p.PlantId;
            if (!Growing.Harvest(p, out int amount, out int quality, out why)) return false;
            var g = Garden;
            var (leaf, index) = plantGoods[plant];
            int count = Math.Max(1, (int)Math.Round(amount / (leaf ? 4.0 : 2.0)));
            if (leaf)
            {
                Craft.leaf[index] += count;
                g.good[index] += count * quality;
            }
            else Craft.shelf[index] += count;
            g.grown++;
            got = new Reaped(plant, count, quality, leaf);
            return KeepPot(p, out why);
        }

        /// <summary>Kuruyan bitkiyi söker, saksıyı boşaltır.</summary>
        public bool ClearPot(int spot, out string why)
        {
            var p = PotNow(spot);
            if (!Growing.Clear(p, out why)) return false;
            Garden.died++;
            return KeepPot(p, out why);
        }

        /// <summary>Bitkinin olgunlaşmasına kalan oyun dakikası.</summary>
        public static int PotLeft(PotData p)
        {
            if (p == null || p.PlantId < 0 || p.Growth >= 1 || p.Health <= 0) return 0;
            return p.Elapsed == 0 ? Growing.Length(p) : (int)Math.Ceiling(p.Elapsed / p.Growth - p.Elapsed);
        }

        // ---------- Evde yetişen ana malzeme ----------

        /// <summary>Rafta bekleyen ana malzemenin ortalama kalitesi (0–3); satın alınan 0 sayılır.</summary>
        public int LeafGood(Brew brew)
        {
            int n = Craft.leaf[(int)brew];
            return n < 1 ? 0 : Math.Min(3, (int)Math.Round(Garden.good[(int)brew] / (double)n));
        }

        // Parti pişerken harcanan malzemenin payı kalite toplamından düşer.
        void UseLeaf(Brew brew)
        {
            var g = Garden;
            g.good[(int)brew] = Craft.leaf[(int)brew] <= 1 ? 0 : Math.Max(0, g.good[(int)brew] - LeafGood(brew));
        }

        // ---------- Paketleme ----------

        /// <summary>Defterdeki tarif sayısı; kavanozlu ve kutulu hâller ayrı sayılmaz.</summary>
        public int RecipeCount { get { int n = 0; foreach (var r in Craft.book) if (r.wrap == 0) n++; return n; } }

        public string PackName(int recipe)
        {
            var r = Craft.book[recipe];
            return r.wrap == 0 ? r.name : $"{r.name}  ·  {Lang.T(WrapNames[r.wrap])}";
        }

        /// <summary>Aynı tarifin kavanozlu ya da kutulu hâli deftere ayrı satır olarak yazılır, adı ortaktır.</summary>
        int Wrapped(int recipe, int wrap)
        {
            var r = Craft.book[recipe];
            int id = Craft.book.FindIndex(o => o.wrap == wrap && o.brew == r.brew && o.hot == r.hot && Same(o.mix, r.mix));
            if (id >= 0) return id;
            Craft.book.Add(new Recipe { name = r.name, brew = r.brew, mix = (int[])r.mix.Clone(), trips = r.trips, hot = r.hot, wrap = wrap });
            return Craft.book.Count - 1;
        }

        public bool CanWrap(int recipe, int grade, Pack pack, out string why)
        {
            var p = Craft.stock.Find(o => o.recipe == recipe && o.grade == grade);
            why = !Running || p == null || Craft.book[recipe].wrap != 0 ? "Paketlenecek açık mal yok."
                : p.count < WrapPacks ? $"Bir kaba {WrapPacks} paket gerekir."
                : pack == Pack.Bag ? "Kavanoz ya da kutu seç."
                : Wraps(pack) < 1 ? $"{WrapNames[(int)pack]} kalmadı." : null;
            return why == null;
        }

        /// <summary>Zuladaki dört açık paketi kaba koyar; baştan savma işte biri ziyan olur. Dönen: paketli tarif, olmadıysa −1.</summary>
        public int Wrap(int recipe, int grade, Pack pack, bool sloppy, out string why)
        {
            if (!CanWrap(recipe, grade, pack, out why)) return -1;
            Move(Craft.stock, recipe, grade, -WrapPacks);
            int id = Wrapped(recipe, (int)pack);
            Move(Craft.stock, id, grade, sloppy ? WrapPacks - 1 : WrapPacks);
            Garden.wraps[(int)pack - 1]--;
            Garden.packed++;
            return id;
        }

        // ---------- Yardımcılar ----------

        public bool HasHand(GardenHand hand) => (Garden.hands >> (int)hand & 1) == 1;
        public bool HandOpen(GardenHand hand) => Data.fame >= GardenHands[(int)hand].Fame;
        public bool SetHand(GardenHand hand, bool on)
        {
            if (!Running || on && !HandOpen(hand) || HasHand(hand) == on) return false;
            // Bahçıvan gelince ya da gidince nem o ana kadar eski hâliyle sayılır.
            if (hand == GardenHand.Gardener) foreach (var p in new List<PotData>(Garden.pots)) KeepPot(PotNow(p.Spot), out _);
            Garden.hands ^= 1 << (int)hand;
            return true;
        }

        // Sabah: yevmiyesini alan işini görür, alamayan o gün gelmez.
        void GardenMorning()
        {
            var g = Garden;
            g.said = "";
            var words = new List<string>();
            for (int i = 0; i < GardenHands.Length; i++)
            {
                if (!HasHand((GardenHand)i)) continue;
                if (Data.money < GardenHands[i].Wage) { words.Add($"{GardenHands[i].Name}: yevmiye yok, iş yok."); continue; }
                GardenPay(GardenHands[i].Wage);
                int n = i == 0 ? Tend() : i == 1 ? PackAll() : Deliveries();
                words.Add(i == 0 ? $"Bahçıvan {n} saksı topladı." : i == 1 ? $"Paketçi {n} kap hazırladı." : $"Taşıyıcı {n} paket dağıttı.");
            }
            g.said = string.Join("\n", words); // her satır ayrı çevrilir
        }

        // Bahçıvanın topladığı ürün bir kademe düşüktür; tohumu biterse kendi alır.
        int Tend()
        {
            int n = 0;
            for (int spot = 0; spot < PotSpots; spot++)
            {
                var p = PotNow(spot);
                if (p == null) continue;
                if (p.PlantId >= 0 && p.Health <= 0) { ClearPot(spot, out _); p = PotNow(spot); }
                else if (p.PlantId >= 0 && p.Growth >= 1)
                {
                    Growing.SkipClip(p, out _);
                    if (Reap(p, out _, out _)) n++;
                    p = PotNow(spot);
                }
                if (p.PlantId >= 0 || p.Last < 0) continue;
                if (Seeds((Plant)p.Last) < 1 && !BuySeed((Plant)p.Last)) continue;
                if (!p.Filled) Growing.Fill(p, out _);
                if (Growing.Sow(p, (Plant)p.Last, Data.fame, out _) && Growing.SkipPour(p, out _)) p.Skipped = 0;
                KeepPot(p, out _);
            }
            return n;
        }

        int PackAll()
        {
            int n = 0;
            foreach (var o in new List<Packs>(Craft.stock))
                for (; n < 8; n++)
                {
                    var pack = Wraps(Pack.Box) > 0 ? Pack.Box : Pack.Jar;
                    if (Wrap(o.recipe, o.grade, pack, false, out _) < 0) break;
                }
            return n;
        }

        int Deliveries()
        {
            int n = 0;
            for (int i = 0; i < Sellers.Length; i++)
            {
                if (!Works(i)) continue;
                int room = Math.Min(10, Sellers[i].Room - SellerStock(i));
                foreach (var o in new List<Packs>(Craft.stock))
                {
                    if (room < 1) break;
                    if (i == Counter && IsHot(o.recipe)) continue;
                    int take = Math.Min(room, o.count);
                    Move(Craft.stock, o.recipe, o.grade, -take);
                    Move(Turf.sellers[i].goods, o.recipe, o.grade, take);
                    Turf.sellers[i].told = false;
                    room -= take;
                    n += take;
                }
            }
            return n;
        }
    }
}
