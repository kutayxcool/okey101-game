using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    /// <summary>Turun nasıl alındığı: düz bahis, artırılmış şans (bahsin %125'i), bedava dönüş (100 kat), süper bedava dönüş (500 kat).</summary>
    public enum BuyKind { None, Ante, Free, Super }

    /// <summary>Bir kazanan küme ya da çizgi. Pay çarpansız kazançtır; bütün kazançlar bahsin yüzde biri cinsindendir.</summary>
    public sealed class SlotWin
    {
        public int Symbol, Count, Line = -1, Factor = 1;
        public long Pay;
        public int[] Cells;
    }

    /// <summary>Karenin bir öncekinden nasıl geldiği: olağan akış, jokerler yerindeyken yeniden çevirme, itilen dev simge, lazerin sildikleri.</summary>
    public enum FrameMove { Flow, Respin, Nudge, Blast }

    /// <summary>Ekranda görülen tek kare: ızgara, üstündeki değerler ve o karede ödenenler. Kazananlar patlarsa sonraki kare yeni dizilimdir.</summary>
    public sealed class SlotFrame
    {
        public int[] Grid;                 // hücre = sütun * Rows + satır, 0 en üst; -1 boş
        public int[] Value;                // çarpan küresi, balık ya da altının değeri (0: yok)
        public int[] Spots;                // jöle izleri: 0 yok, 1 iz, 2 ve üstü çarpan
        public int[] Heights;              // satır sayısı değişen oyunda sütun boyları
        public readonly List<SlotWin> Wins = new List<SlotWin>();
        public long Pay;                   // bu karenin kazancı (kendi çarpanlarıyla)
        public int Factor = 1;             // bu karede geçerli genel çarpan
        public FrameMove Move;
    }

    /// <summary>Tek dönüş: bir ya da daha çok kare. Factor, kareler bittikten sonra toplam kazanca uygulanan çarpandır.</summary>
    public sealed class SlotSpin
    {
        public bool Free;
        public int Index, Of;              // kaçıncı bedava dönüş ve o andaki toplam
        public readonly List<SlotFrame> Frames = new List<SlotFrame>();
        public int Factor = 1, Meter;      // Meter: oyunun biriken sayacı (toplam çarpan, balıkçı sayısı…)
        public long Pay;                   // dönüşün son kazancı
        public int Added;                  // bu dönüşün eklediği bedava dönüş
        public int Collectors;             // balıkçı oyununda bu dönüşte gelen balıkçı
        public int Prize;                  // korsan oyununda açılan sandığın ödülü (bahsin katı)
    }

    /// <summary>Tek bahisle oynanan bütün tur. Sonuç baştan bellidir, ekran kareleri sırayla canlandırır.</summary>
    public sealed class SlotRound
    {
        public readonly bool Quiet;        // yalnız kazanç hesaplanır, kare tutulmaz (oran ölçümü)
        public readonly long Cap;
        public readonly List<SlotSpin> Spins = new List<SlotSpin>();
        public BuyKind Buy;
        public bool Feature, Capped;
        public int Scatters, FreeSpins, Chosen = -1;
        public long Pay;                   // bahsin yüzde biri
        internal int[] Carry;              // ana dönüşten özelliğe taşınan değerler

        public SlotRound(bool quiet, long cap) { Quiet = quiet; Cap = cap; }

        /// <summary>Dönüşü tura işler. Tavana ulaşıldıysa kazanç orada kesilir ve false döner.</summary>
        internal bool Close(SlotSpin spin, long pay)
        {
            if (Pay + pay >= Cap) { pay = Cap - Pay; Capped = true; }
            spin.Pay = pay;
            Pay += pay;
            return !Capped;
        }

        internal SlotSpin Open(bool free, int index = 0, int of = 0)
        {
            var spin = new SlotSpin { Free = free, Index = index, Of = of };
            if (!Quiet) Spins.Add(spin);
            return spin;
        }

        /// <summary>Kazanç, sent olarak: ödeme bahsin yüzde biri cinsinden olduğu için küsurat kaybolmaz.</summary>
        public long Prize(long bet) => Pay * bet;
    }

    /// <summary>
    /// Mobil slotların ortak düzeni. Özellik (bedava dönüş) her turda TriggerChance ile gelir, artırılmış bahiste iki katı
    /// olasılıkla. Kazanç payı 72,4 ana oyun + 24,1 özellik = 96,5'tir; satın alınan özellik de bedelinin %96,5'ini geri verir.
    /// Bu eşitlikleri Knob ayarları sağlar; ayarlar milyonlarca turla ölçülmüştür (testler doğrular).
    /// </summary>
    public abstract class SlotGame
    {
        public const double Return = .965, TriggerChance = 1 / 400.0;
        public const int FreePrice = 100, SuperPrice = 500, MinBet = 1, MaxBet = 50000;

        public string Name, Tagline;
        public int Id, Reels, Rows, MaxWin, Volatility;   // MaxWin: bahsin katı; Volatility: 1-5
        public string[] Symbols;                          // en değerliden ucuza; özel simgeler sonda
        public int Regular;                               // ödeyen sıradan simge sayısı
        public int Scatter = -1, Wild = -1, Special = -1;
        public int ScatterNeed = 4;
        /// <summary>
        /// Oranı tutturan üç ayar: ana oyun, bedava dönüş, süper bedava dönüş. Simge tekrarı (komşu hücreyi yineleme olasılığı)
        /// ya da oyunun kendi özel simgesinin gelme olasılığıdır.
        /// </summary>
        public double[] Knob;
        /// <summary>Ucuz simgelerin ne kadar çok geldiği (Odds.Tilted).</summary>
        public double Tilt = 1;
        public int Cells => Reels * Rows;
        /// <summary>Bedava dönüşte gelen joker sonuna kadar yerinde kalır.</summary>
        public virtual bool Sticky => false;
        /// <summary>Simgenin üstünde değeri yazılır mı?</summary>
        public virtual bool Shows(int symbol, int value) => symbol == Special ? value > 0 : value > 1;

        /// <summary>Ayarlar değişince ağırlıkları yeniden kurar.</summary>
        public abstract void Tune();
        protected abstract int FeatureScatters(Luck luck);
        /// <summary>Ana dönüş. scatters > 0 ise o kadar saçılım yerleşir; silent ise dönüş kazançsızdır (satın alma).</summary>
        protected abstract void Main(SlotRound r, Luck luck, int scatters, bool silent);
        protected abstract void Feature(SlotRound r, Luck luck, bool super);
        /// <summary>Saçılımların kendi ödemesi (yüzde bir).</summary>
        public virtual int ScatterPay(int count) => 0;
        /// <summary>Simgenin ödeme kademeleri: (en az adet, yüzde bir kat).</summary>
        public abstract IEnumerable<(string Count, int Pay)> PayTable(int symbol);

        /// <summary>Turun bedeli, sent olarak.</summary>
        public static long Cost(BuyKind buy, int bet) => buy switch
        {
            BuyKind.Ante => bet * 125L, BuyKind.Free => bet * 100L * FreePrice, BuyKind.Super => bet * 100L * SuperPrice, _ => bet * 100L
        };

        public SlotRound Play(Luck luck, BuyKind buy = BuyKind.None, bool quiet = false)
        {
            var r = new SlotRound(quiet, MaxWin * 100L) { Buy = buy };
            bool bought = buy >= BuyKind.Free;
            r.Feature = bought || luck.Chance(buy == BuyKind.Ante ? TriggerChance * 2 : TriggerChance);
            if (r.Feature) r.Scatters = FeatureScatters(luck);
            Main(r, luck, r.Scatters, bought);
            if (r.Feature && !r.Capped) Feature(r, luck, buy == BuyKind.Super);
            return r;
        }

        /// <summary>Yalnız ana dönüşün kazancı, özellik gelmeden (oran ölçümü).</summary>
        public long MeasureMain(Luck luck)
        {
            var r = new SlotRound(true, MaxWin * 100L);
            Main(r, luck, 0, false);
            return r.Pay;
        }

        // ---------- Ortak parçalar ----------

        protected int At(int reel, int row) => reel * Rows + row;

        /// <summary>Saçılımları ayrı sütunlara rastgele koyar.</summary>
        protected void Scatters(int[] grid, int count, Luck luck, int[] heights = null)
        {
            var order = new int[Reels];
            for (int i = 0; i < Reels; i++) order[i] = i;
            luck.Shuffle(order);
            for (int i = 0; i < count; i++) grid[At(order[i % Reels], luck.Next(heights == null ? Rows : heights[order[i % Reels]]))] = Scatter;
        }

        /// <summary>Kazanan hücreleri boşaltır, üsttekileri düşürür, boşalan yerleri doldurur.</summary>
        protected void Fall(int[] grid, int[] value, bool[] gone, Action<int> fill, int[] heights = null)
        {
            for (int c = 0; c < Reels; c++)
            {
                int height = heights == null ? Rows : heights[c], to = height - 1;
                for (int row = height - 1; row >= 0; row--)
                {
                    int at = At(c, row);
                    if (gone[at]) continue;
                    int dst = At(c, to--);
                    grid[dst] = grid[at];
                    if (value != null) value[dst] = value[at];
                }
                for (; to >= 0; to--)
                {
                    int at = At(c, to);
                    if (value != null) value[at] = 0;
                    fill(at);
                }
            }
            Array.Clear(gone, 0, gone.Length);
        }

        protected static SlotFrame Shot(SlotRound r, SlotSpin spin, int[] grid, int[] value = null, int[] spots = null, int[] heights = null)
        {
            var f = new SlotFrame();
            if (r.Quiet) return f;
            f.Grid = (int[])grid.Clone();
            f.Value = (int[])value?.Clone();
            f.Spots = (int[])spots?.Clone();
            f.Heights = (int[])heights?.Clone();
            spin.Frames.Add(f);
            return f;
        }

        // ---------- Çizgiler (beş makaralı oyunlar) ----------

        /// <summary>Üç satırlı oyunların yirmi çizgisi; on çizgili oyunlar ilk onunu kullanır.</summary>
        public static readonly int[][] Lines3 =
        {
            new[] { 1, 1, 1, 1, 1 }, new[] { 0, 0, 0, 0, 0 }, new[] { 2, 2, 2, 2, 2 }, new[] { 0, 1, 2, 1, 0 }, new[] { 2, 1, 0, 1, 2 },
            new[] { 1, 0, 0, 0, 1 }, new[] { 1, 2, 2, 2, 1 }, new[] { 0, 0, 1, 2, 2 }, new[] { 2, 2, 1, 0, 0 }, new[] { 1, 2, 1, 0, 1 },
            new[] { 1, 0, 1, 2, 1 }, new[] { 0, 1, 1, 1, 0 }, new[] { 2, 1, 1, 1, 2 }, new[] { 0, 1, 0, 1, 0 }, new[] { 2, 1, 2, 1, 2 },
            new[] { 1, 1, 0, 1, 1 }, new[] { 1, 1, 2, 1, 1 }, new[] { 0, 0, 2, 0, 0 }, new[] { 2, 2, 0, 2, 2 }, new[] { 0, 2, 2, 2, 0 }
        };

        /// <summary>Dört satırlı oyunların yirmi çizgisi.</summary>
        public static readonly int[][] Lines4 =
        {
            new[] { 1, 1, 1, 1, 1 }, new[] { 2, 2, 2, 2, 2 }, new[] { 0, 0, 0, 0, 0 }, new[] { 3, 3, 3, 3, 3 }, new[] { 1, 2, 3, 2, 1 },
            new[] { 2, 1, 0, 1, 2 }, new[] { 0, 0, 1, 2, 3 }, new[] { 3, 3, 2, 1, 0 }, new[] { 1, 0, 0, 0, 1 }, new[] { 2, 3, 3, 3, 2 },
            new[] { 0, 1, 2, 3, 3 }, new[] { 3, 2, 1, 0, 0 }, new[] { 1, 0, 1, 2, 1 }, new[] { 2, 3, 2, 1, 2 }, new[] { 0, 1, 0, 1, 0 },
            new[] { 3, 2, 3, 2, 3 }, new[] { 0, 1, 1, 1, 0 }, new[] { 3, 2, 2, 2, 3 }, new[] { 1, 1, 0, 1, 1 }, new[] { 2, 2, 3, 2, 2 }
        };

        /// <summary>Beş satırlı düello oyununun on beş çizgisi.</summary>
        public static readonly int[][] Lines5 =
        {
            new[] { 2, 2, 2, 2, 2 }, new[] { 1, 1, 1, 1, 1 }, new[] { 3, 3, 3, 3, 3 }, new[] { 0, 0, 0, 0, 0 }, new[] { 4, 4, 4, 4, 4 },
            new[] { 0, 1, 2, 1, 0 }, new[] { 4, 3, 2, 3, 4 }, new[] { 2, 1, 0, 1, 2 }, new[] { 2, 3, 4, 3, 2 }, new[] { 1, 2, 3, 2, 1 },
            new[] { 3, 2, 1, 2, 3 }, new[] { 0, 1, 1, 1, 0 }, new[] { 4, 3, 3, 3, 4 }, new[] { 1, 0, 1, 2, 1 }, new[] { 3, 4, 3, 2, 3 }
        };
    }
}
