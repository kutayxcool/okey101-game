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

    /// <summary>Karenin bir öncekinden nasıl geldiği: olağan akış, jokerler yerindeyken yeniden çevirme, itilen dev simge, lazerin sildikleri, kazananlar dururken yenilenenler.</summary>
    public enum FrameMove { Flow, Respin, Nudge, Blast, Refill }

    /// <summary>Kareye gelirken ızgarada olan olay. Ekran bunları sırayla oynatır, sonra kareyi yerleştirir.</summary>
    public enum ActKind { Turn, Reveal, Gather, Multiply, Expand, Boost, Duel, Wilds, Roll, Roam, Merge, Charge, Shoot, Clover, Open, Surprise, Munch, Touch }

    public sealed class SlotAct
    {
        public ActKind Kind;
        public int Cell, Value, Extra;                     // Cell: olayın kaynağı
        public int[] Cells;                                // etkilenen hücreler
    }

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
        public int Meter;                  // karenin sonunda dolan sayaç (kitabın sayfaları)
        public int Block = -1, Size;       // dev simgenin sol üst hücresi ve kenarı (tek parça çizilir)
        public readonly List<SlotAct> Acts = new List<SlotAct>();

        internal void Act(ActKind kind, int cell, int value, int[] cells = null, int extra = 0)
        {
            if (Grid != null) Acts.Add(new SlotAct { Kind = kind, Cell = cell, Value = value, Cells = cells, Extra = extra });
        }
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
        public int Prize;                  // sandık, pinyata, tabanca ya da kart ödülü (bahsin katı)
        public int[] Columns;              // makaraların biriken çarpanları (Yılbaşı Hediyesi)
        public int[] Cards;                // açılış sırasıyla kartların takımı (Kırk Ateş Yonca)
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
        public int Choice;                 // oyuncunun seçtiği bedava dönüş paketi
        public int WheelSpins, WheelFactor; // kader çarkının verdiği dönüş sayısı ve çarpan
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
        /// <summary>Kapalı hücrenin simgesi: ödemez, düşmez, açılınca yerine simge gelir.</summary>
        public int Lock = -1;
        public int ScatterNeed = 4;
        /// <summary>
        /// Oranı tutturan üç ayar: ana oyun, bedava dönüş, süper bedava dönüş. Simge tekrarı (komşu hücreyi yineleme olasılığı)
        /// ya da oyunun kendi özel simgesinin gelme olasılığıdır.
        /// </summary>
        public double[] Knob;
        /// <summary>Bedava dönüşü oyuncunun seçtiği oyunlarda her paketin kendi {bedava, süper} ayarı.</summary>
        public double[][] Packs;
        /// <summary>Bedava dönüşten önce seçilecek paket sayısı; 1 ise seçim yoktur.</summary>
        public virtual int Choices => 1;
        protected double Echo(bool super, int pack) => Packs == null ? Knob[super ? 2 : 1] : Packs[pack][super ? 1 : 0];
        /// <summary>Ucuz simgelerin ne kadar çok geldiği (Odds.Tilted).</summary>
        public double Tilt = 1;
        public int Cells => Reels * Rows;
        /// <summary>Bedava dönüşte gelen joker sonuna kadar yerinde kalır.</summary>
        public virtual bool Sticky => false;
        /// <summary>Yapışan oyunda hangi simgeler yerinde kalır?</summary>
        public virtual bool Stays(int symbol) => symbol == Wild;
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

        public SlotRound Play(Luck luck, BuyKind buy = BuyKind.None, bool quiet = false, int choice = 0)
        {
            var r = Begin(luck, buy, quiet);
            Finish(r, luck, choice);
            return r;
        }

        /// <summary>Turun ana dönüşü. Seçmeli oyunda özellik, oyuncu paketini seçince Finish ile kurulur.</summary>
        public SlotRound Begin(Luck luck, BuyKind buy = BuyKind.None, bool quiet = false)
        {
            var r = new SlotRound(quiet, MaxWin * 100L) { Buy = buy };
            bool bought = buy >= BuyKind.Free;
            r.Feature = bought || luck.Chance(buy == BuyKind.Ante ? TriggerChance * 2 : TriggerChance);
            if (r.Feature) r.Scatters = FeatureScatters(luck);
            Main(r, luck, r.Scatters, bought);
            return r;
        }

        public void Finish(SlotRound r, Luck luck, int choice)
        {
            if (!r.Feature || r.Capped) return;
            r.Choice = Math.Max(0, Math.Min(choice, Choices - 1));
            Feature(r, luck, r.Buy == BuyKind.Super);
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

        /// <summary>Kazanan hücreleri boşaltır, üsttekileri düşürür, boşalan yerleri doldurur. Kapalı hücreler yerinden oynamaz.</summary>
        protected void Fall(int[] grid, int[] value, bool[] gone, Action<int> fill, int[] heights = null)
        {
            for (int c = 0; c < Reels; c++)
            {
                int height = heights == null ? Rows : heights[c], to = height - 1;
                int top = Lock >= 0 && grid[At(c, 0)] == Lock && !gone[At(c, 0)] ? 1 : 0;
                for (int row = height - 1; row >= top; row--)
                {
                    int at = At(c, row);
                    if (gone[at]) continue;
                    int dst = At(c, to--);
                    grid[dst] = grid[at];
                    if (value != null) value[dst] = value[at];
                }
                for (; to >= top; to--)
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

        /// <summary>
        /// Yol kazancı: soldan bitişik üç ve daha çok makarada görülen simge, geçtiği yol sayısı kadar öder. Kazanan hücreler gone'a
        /// yazılır. twice verilirse joker içeren kazanç ikiye katlanır; value verilirse kazanca giren jokerlerin çarpanları toplanır.
        /// </summary>
        protected long WaysScore(int[][] pays, int[] grid, int[] heights, bool[] gone, List<SlotWin> wins, bool quiet, bool twice = false, int[] value = null)
        {
            long total = 0;
            int done = 0;
            for (int first = 0; first < (heights == null ? Rows : heights[0]); first++)
            {
                int s = grid[first];
                if (s < 0 || s >= Regular || (done >> s & 1) != 0) continue;
                done |= 1 << s;
                long ways = 1;
                int reels = 0, sum = 0;
                bool wild = false;
                for (int c = 0; c < Reels; c++)
                {
                    int n = 0, height = heights == null ? Rows : heights[c];
                    for (int row = 0; row < height; row++) { int g = grid[c * Rows + row]; if (g == s) n++; else if (g == Wild) { n++; wild = true; if (value != null) sum += value[c * Rows + row]; } }
                    if (n == 0) break;
                    ways *= n;
                    reels++;
                }
                if (reels < 3) continue;
                long pay = pays[s][reels - 3] * ways;
                int factor = value != null ? Math.Max(1, sum) : twice && wild ? 2 : 1;
                total += pay * factor;
                List<int> cells = quiet ? null : new List<int>();
                for (int c = 0; c < reels; c++)
                    for (int row = 0; row < (heights == null ? Rows : heights[c]); row++)
                    {
                        int at = c * Rows + row;
                        if (grid[at] != s && grid[at] != Wild) continue;
                        gone[at] = true;
                        cells?.Add(at);
                    }
                if (!quiet) wins.Add(new SlotWin { Symbol = s, Count = reels, Pay = pay, Factor = factor, Cells = cells.ToArray() });
            }
            return total;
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

        /// <summary>Dört satırlı oyunların kırk çizgisi: ilk yirmisi Lines4, kalanı onların arasını doldurur.</summary>
        public static readonly int[][] Lines40 = Forty();
        static int[][] Forty()
        {
            var more = new[]
            {
                new[] { 0, 0, 1, 0, 0 }, new[] { 3, 3, 2, 3, 3 }, new[] { 1, 1, 2, 1, 1 }, new[] { 2, 2, 1, 2, 2 }, new[] { 1, 2, 2, 2, 1 },
                new[] { 2, 1, 1, 1, 2 }, new[] { 1, 2, 1, 2, 1 }, new[] { 2, 1, 2, 1, 2 }, new[] { 0, 1, 2, 1, 0 }, new[] { 3, 2, 1, 2, 3 },
                new[] { 0, 0, 2, 0, 0 }, new[] { 3, 3, 1, 3, 3 }, new[] { 1, 0, 1, 0, 1 }, new[] { 2, 3, 2, 3, 2 }, new[] { 0, 2, 2, 2, 0 },
                new[] { 3, 1, 1, 1, 3 }, new[] { 1, 1, 0, 0, 0 }, new[] { 2, 2, 3, 3, 3 }, new[] { 0, 0, 1, 1, 1 }, new[] { 3, 3, 2, 2, 2 }
            };
            var all = new int[40][];
            Array.Copy(Lines4, all, 20);
            Array.Copy(more, 0, all, 20, 20);
            return all;
        }

        /// <summary>Beş satırlı düello oyununun on beş çizgisi.</summary>
        public static readonly int[][] Lines5 =
        {
            new[] { 2, 2, 2, 2, 2 }, new[] { 1, 1, 1, 1, 1 }, new[] { 3, 3, 3, 3, 3 }, new[] { 0, 0, 0, 0, 0 }, new[] { 4, 4, 4, 4, 4 },
            new[] { 0, 1, 2, 1, 0 }, new[] { 4, 3, 2, 3, 4 }, new[] { 2, 1, 0, 1, 2 }, new[] { 2, 3, 4, 3, 2 }, new[] { 1, 2, 3, 2, 1 },
            new[] { 3, 2, 1, 2, 3 }, new[] { 0, 1, 1, 1, 0 }, new[] { 4, 3, 3, 3, 4 }, new[] { 1, 0, 1, 2, 1 }, new[] { 3, 4, 3, 2, 3 }
        };
    }
}
